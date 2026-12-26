namespace CadDustLab;

// The map used for drawing, targeting and dragging is an immutable part of each
// snapshot. Two render workers may be drawing different frames at the same time.
public readonly record struct TacticalView(int Level,double OffsetX,double OffsetY)
{
    internal const int MaxLevel=4;
    internal const double West=-3456,South=-2016,East=5184,North=3360;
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
        for(int i=0;i<10;i++)
        {
            double x=side*(i<2?63:i<6?-63:-116);
            double y=side*(i%2==0?-1:1)*(i<2?43:i<4||i is 6 or 7?48:86);
            var p=anchor+new V(x,y,0);
            if(p.X-TagHalfWidth<Left+2||p.X+TagHalfWidth>Right-2||
               p.Y-TagHalfHeight<Bottom+2||p.Y+TagHalfHeight>Top-2)continue;
            bool Over(V v,double r)=>Math.Abs(p.X-v.X)<TagHalfWidth+r&&Math.Abs(p.Y-v.Y)<TagHalfHeight+r;
            if(!Over(depot,13)&&!Over(bay,14)&&!Over(flag,26)&&!Over(rear,24)&&!Over(lab,12)&&!Over(factory,12))return p;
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
    internal static readonly V OverviewCenter=new(-375,367,0);
    internal const double SmallScale=.01775;
    internal static V Small(V point)=>new(OverviewCenter.X+(point.X-864)*SmallScale,OverviewCenter.Y+(point.Y-672)*SmallScale,0);
    internal static bool OverMini(V p)=>Math.Abs(p.X-OverviewCenter.X)<=65&&Math.Abs(p.Y-OverviewCenter.Y)<=41;
    internal static V MiniWorld(V p)=>WorldMid+(p-OverviewCenter)*(1/SmallScale);
    internal static int Control(V p)
    {
        if(p.X< -297||p.X> -195)return 0;
        if(p.Y>=326&&p.Y<=363)return 8;
        if(p.Y>=371&&p.Y<=408)return p.X< -249?KeyActions.NextWeapon:p.X>=-243?KeyActions.PreviousWeapon:0;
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
        pointer=new(Math.Clamp(pointer.X+move.X,-775,775),Math.Clamp(pointer.Y+move.Y,-420,420),0);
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
