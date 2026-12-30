namespace CadDustLab;

// The map used for drawing, targeting and dragging is an immutable part of each
// snapshot. Two render workers may be drawing different frames at the same time.
public readonly record struct TacticalView(int Level,double OffsetX,double OffsetY)
{
    internal const int MaxLevel=4;
    internal const double West=-5184,South=-3168,East=6912,North=4512;
    internal const double Width=East-West,Height=North-South;
    internal const double Left=-733,Right=-7,Bottom=-247,Top=211;
    internal static readonly V Mid=new(-370,-18,0),WorldMid=new(864,672,0);
    private static readonly double[] Levels={1,1.5,2.25,3.5,5};
    internal double Zoom=>Levels[Math.Clamp(Level,0,MaxLevel)];
    internal double Scale=>Sector.MapScale*Zoom;
    internal V Center=>WorldMid+new V(OffsetX,OffsetY,0);
    internal static bool Contains(V p)=>p.X>=Left&&p.X<=Right&&p.Y>=Bottom&&p.Y<=Top;
    internal V Plot(V p)=>new(Mid.X+(p.X-Center.X)*Scale,Mid.Y+(p.Y-Center.Y)*Scale,0);
    internal const double TagHalfWidth=31,TagHalfHeight=14;
    // Try the outside of the compound first. When a zoomed HQ is close to
    // the frame corner the inner two diagonals can be busy with the factory.
    private static readonly (int X,int Y)[] TagOffsets={
        (63,43),(-63,48),(-63,86),(-116,48),(-116,86),(63,88),
        (0,115),(-63,123),(-120,123),(120,80),(-169,43),(-169,97)};
    internal V? BaseTag(bool east)
    {
        // Labels used to land on the two starting generators. Keep the tag
        // clear of the separate landing site, depot, bay and gate as we pan.
        var anchor=Plot(Strongholds.Position(east));
        if(!Contains(anchor))return null;
        int side=east?1:-1;
        var depot=Plot(Combat.Depot(east));
        var bay=Plot(Strongholds.Bay(east));
        var flag=Plot(Sector.Location(Strongholds.Gate(east)));
        var rear=Plot(Strongholds.Rear(east));
        var lab=Plot(Combat.CampusPad(Combat.CampusSlot(east,true)));
        var factory=Plot(Combat.CampusPad(Combat.CampusSlot(east,false)));
        var core=Plot(Strongholds.Core(east));
        var flight=Plot(Strongholds.FlightPad(east));
        var grid=Plot(Combat.BaseGenerator(east));
        foreach(var (x,y) in TagOffsets)
        for(int dir=-1;dir<=1;dir+=2)
        {
            var p=anchor+new V(side*x,side*y*dir,0);
            if(p.X-TagHalfWidth<Left+2||p.X+TagHalfWidth>Right-2||
               p.Y-TagHalfHeight<Bottom+2||p.Y+TagHalfHeight>Top-2)continue;
            bool Over(V v,double r)=>Math.Abs(p.X-v.X)<TagHalfWidth+r&&Math.Abs(p.Y-v.Y)<TagHalfHeight+r;
            if(!Over(depot,13)&&!Over(bay,14)&&!Over(flag,26)&&!Over(rear,24)&&!Over(lab,12)&&!Over(factory,12)
               &&!Over(core,14)&&!Over(flight,13)&&!Over(grid,12))return p;
        }
        return null;
    }
    internal bool OverBaseTag(V pointer,bool east)=>BaseTag(east) is {} tag&&
        Math.Abs(pointer.X-tag.X)<=TagHalfWidth&&Math.Abs(pointer.Y-tag.Y)<=TagHalfHeight;
    public V Vehicle(BaseView b,Sector[] flags)=>Plot(b.Position)+MapIcons.Offset(b,flags)*(1/Zoom);
    internal V At(V p)=>new(Math.Clamp(Center.X+(p.X-Mid.X)/Scale,West+38,East-38),
                              Math.Clamp(Center.Y+(p.Y-Mid.Y)/Scale,South+38,North-38),64.03);
    internal TacticalView CenterAt(V point)
    {
        double shift=(1-1/Zoom)*.5;
        return new(Level,Math.Clamp(point.X-WorldMid.X,-Width*shift,Width*shift),
                         Math.Clamp(point.Y-WorldMid.Y,-Height*shift,Height*shift));
    }
    internal TacticalView Resize(int step,V pivot)
    {
        int next=Math.Clamp(Level+step,0,MaxLevel);
        if(next==Level)return this;
        if(next==0)return default;
        var view=new TacticalView(next,0,0);
        V anchor=Contains(pivot)?pivot:Mid;
        // Don't use At here. Its small playable-area inset would cause drift on the outer border.
        return view.CenterAt(Center+(anchor-Mid)*(1/Scale-1/view.Scale));
    }
    internal static readonly V OverviewCenter=new(-730,337,0);
    internal const double SmallScale=50/Height;
    internal static V Small(V point)=>OverviewCenter+((point-WorldMid) with {Z=0})*SmallScale;
    internal static bool OverMini(V p)=>Math.Abs(p.X-OverviewCenter.X)<=40&&Math.Abs(p.Y-OverviewCenter.Y)<=25;
    internal static V MiniWorld(V p)=>WorldMid+(p-OverviewCenter)*(1/SmallScale);
    internal static int Control(V p)
    {
        if(p.Y<318||p.Y>=362)return 0;
        if(p.X>=-574&&p.X< -492)return 8;
        if(p.X>=-683&&p.X< -581)return p.X< -635?KeyActions.NextWeapon:p.X>=-629?KeyActions.PreviousWeapon:0;
        return 0;
    }
}

public sealed partial class Combat
{
    private TacticalView mapView;
    internal int MapScaleLevel=>mapView.Level;
    private bool miniHeld,mapPanning;
    private bool MapCanvas=>MapOpen&&!fundOpen&&!garageOpen&&!treeOpen;
    private void LocatePointer()
    {
        if(MapCanvas&&TacticalView.Contains(pointer))cursor=mapView.At(pointer);
    }
    private void NavigateMap(GameInput input,double dt)
    {
        double scale=input.PointerScale>0?input.PointerScale:1;
        V move=new(input.Dx*scale,-input.Dy*scale,0);
        if(garageOpen&&bench!=0&&!fundOpen)
        {
            if(input.Aim){rotatingRig=false;ClearFittings();}
            if(rotatingRig&&mouseHeld)
            {
                rigTravel+=move;
                if(rigClick!=0&&rigTravel.Length>=5)
                {
                    rigClick=0;
                    move=rigTravel;
                }
                if(rigClick==0)
                {
                    angle=Math.IEEERemainder(angle+move.X*.009,Math.Tau);
                    workshopTilt=Math.Clamp(workshopTilt-move.Y*.006,-1.2,1.2);
                }
                if(!input.Fire)
                {
                    rotatingRig=false;
                    if(rigClick!=0){WorkshopKey(rigClick);Cue(Sound.Panel);}
                }
                return;
            }
        }
        rotatingRig=false;
        bool zoom=MapCanvas&&mapView.Level>0;
        bool newDrag=MapCanvas&&!mouseHeld&&input.Fire&&input.SpaceHeld&&TacticalView.Contains(pointer);
        if(newDrag)mapPanning=true;
        if(mapPanning&&input.Fire&&MapCanvas)
        {
            mapView=mapView.CenterAt(mapView.Center-move*(1/mapView.Scale));
            LocatePointer();return;
        }
        var keys=new V(input.Strafe,input.Forward,0)*(dt*450);
        if(!zoom)move+=keys;
        else if(dragOrigin==null&&dragTask==null&&!miniHeld)
            mapView=mapView.CenterAt(mapView.Center+keys*(1/mapView.Scale));
        pointer=new(Math.Clamp(pointer.X+move.X,-775,775),Math.Clamp(pointer.Y+move.Y,-432,438),0);
        LocatePointer();
    }
    private bool MapNavigation(int key)
    {
        if(!MapCanvas)return false;
        if(key=='P')
        {
            if(dragTask==null&&dragOrigin==null&&!mapPanning&&!miniHeld)Ping();
            return true;
        }
        if(key is not (KeyActions.NextWeapon or KeyActions.PreviousWeapon or 8 or 'F'))return false;
        if(dragOrigin!=null||dragTask!=null||miniHeld||mapPanning)return true;
        if(key=='F'&&buildMode>0){LocateJob();return true;}
        if(key==8)mapView=default;
        else if(key=='F')
        {
            V target=Driving?home.Position:Dead?Strongholds.Position(Side<0):lastEye;
            if(direct&&selection!=0&&Squad().FirstOrDefault(b=>b.Id==selection) is {} ally)
            {
                if(!ally.Alive&&!ally.Pilot){Show("Боец ждёт высадки","Unit awaiting deployment");return true;}
                target=RideOf(ally)?.Position??ally.Eye;
            }
            mapView=new TacticalView(Math.Max(2,mapView.Level),0,0).CenterAt(target);
            pointer=mapView.Plot(target);
        }
        else mapView=mapView.Resize(key==KeyActions.PreviousWeapon?1:-1,pointer);
        LocatePointer();
        return true;
    }
    private bool NavigationClick(GameInput input)
    {
        if(!MapCanvas){mapPanning=miniHeld=false;return false;}
        if(mapPanning){mapPanning=input.Fire;return true;}
        if(miniHeld)
        {
            miniHeld=input.Fire;
            if(miniHeld)mapView=mapView.CenterAt(TacticalView.MiniWorld(pointer));
            return true;
        }
        if(!input.Fire||mouseHeld||dragOrigin!=null||dragTask!=null)return false;
        int key=TacticalView.Control(pointer);
        if(key!=0)return MapNavigation(key);
        if(!TacticalView.OverMini(pointer))return false;
        miniHeld=true;
        mapView=new TacticalView(Math.Max(2,mapView.Level),0,0).CenterAt(TacticalView.MiniWorld(pointer));
        return true;
    }
}
