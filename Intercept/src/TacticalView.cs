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
    public bool Expanded {get;init;}=false;
    // Fit the whole battlefield by height. The spare width becomes usable as
    // soon as we zoom. There is no horizontal stretch or targetable gutter.
    internal double Scale=>(Expanded?704/Height:Sector.MapScale)*Zoom;
    internal double XMin=>Expanded?-Math.Min(772,Width*Scale/2):Left;
    internal double XMax=>Expanded?-XMin:Right;
    internal double YMin=>Expanded?-404:Bottom;
    internal double YMax=>Expanded?300:Top;
    internal V Origin=>Expanded?new V(0,-52,0):Mid;
    private double LimitX=>Expanded?Math.Max(0,(Width-(XMax-XMin)/Scale)/2):Width*(1-1/Zoom)/2;
    private double LimitY=>Height*(1-1/Zoom)/2;
    internal V Center=>WorldMid+new V(Expanded?Math.Clamp(OffsetX,-LimitX,LimitX):OffsetX,OffsetY,0);
    internal static bool Contains(V p)=>p.X>=Left&&p.X<=Right&&p.Y>=Bottom&&p.Y<=Top;
    internal bool Inside(V p)=>p.X>=XMin&&p.X<=XMax&&p.Y>=YMin&&p.Y<=YMax;
    public V Plot(V p)
    {
        var c=Center;var mid=Origin;double scale=Scale;
        return new(mid.X+(p.X-c.X)*scale,mid.Y+(p.Y-c.Y)*scale,0);
    }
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
        if(!Inside(anchor))return null;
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
            if(p.X-TagHalfWidth<XMin+2||p.X+TagHalfWidth>XMax-2||
               p.Y-TagHalfHeight<YMin+2||p.Y+TagHalfHeight>YMax-2)continue;
            bool Over(V v,double r)=>Math.Abs(p.X-v.X)<TagHalfWidth+r&&Math.Abs(p.Y-v.Y)<TagHalfHeight+r;
            if(!Over(depot,13)&&!Over(bay,14)&&!Over(flag,26)&&!Over(rear,24)&&!Over(lab,12)&&!Over(factory,12)
               &&!Over(core,14)&&!Over(flight,13)&&!Over(grid,12))return p;
        }
        return null;
    }
    internal bool OverBaseTag(V pointer,bool east)=>BaseTag(east) is {} tag&&
        Math.Abs(pointer.X-tag.X)<=TagHalfWidth&&Math.Abs(pointer.Y-tag.Y)<=TagHalfHeight;
    public V Vehicle(BaseView b,Sector[] flags)
    {
        var anchor=Plot(b.Position);
        if(!Inside(anchor))return anchor;
        // A vehicle can be between the garage, the HQ and a gate. Solving
        // these offsets consecutively pushed a parked buggy onto the HQ.
        // Test candidates against all controls at once. Otherwise a parked
        // vehicle may intercept clicks on a generator after moving off HQ.
        var view=this;
        var hq=Plot(Strongholds.Position(b.East));
        var bay=Plot(Strongholds.Bay(b.East));
        var rear=Plot(Strongholds.Rear(b.East));
        var tag=(hq-anchor).Length<265?BaseTag(b.East):null;
        static bool Near(V a,V b,double r)=>Math.Abs(a.X-b.X)<r&&Math.Abs(a.Y-b.Y)<r;
        Span<V> fixedSites=stackalloc V[flags.Length+Combat.GridSize];
        for(int i=0;i<flags.Length;i++)fixedSites[i]=Plot(flags[i].Center);
        for(int i=0;i<Combat.GridSize;i++)fixedSites[flags.Length+i]=Plot(Combat.GeneratorSite(i));
        bool Clear(V p,ReadOnlySpan<V> sites)
        {
            if(p.X<view.XMin+16||p.X>view.XMax-16||p.Y<view.YMin+16||p.Y>view.YMax-16)return false;
            if(Near(p,hq,32)||Near(p,bay,30)||Near(p,rear,33))return false;
            if(tag is {} label&&Math.Abs(label.X-p.X)<TagHalfWidth+17&&Math.Abs(label.Y-p.Y)<TagHalfHeight+17)return false;
            for(int i=0;i<sites.Length;i++)if(Near(p,sites[i],i<flags.Length?35:30))return false;
            return true;
        }
        if(Clear(anchor,fixedSites))return anchor;
        int direction=b.East?-1:1;
        V best=anchor;
        double distance=double.MaxValue;
        for(int r=36;r<=84;r+=12)
        {
            if(r*r>=distance)break;
            for(int j=0;j<=6;j++)
            for(int k=0;k<4;k++)
            {
                double offset=((j+1)/2)*(j%2==0?1:-1)*r/3.0;
                V d=k switch{0=>new(r,offset,0),1=>new(offset,-r,0),2=>new(-r,offset,0),_=>new(offset,r,0)};
                var trial=anchor+d*direction;
                double cost=d.Dot(d);
                if(cost>=distance||!Clear(trial,fixedSites))continue;
                best=trial;distance=cost;
            }
        }
        return best;
    }
    internal V At(V p)=>new(Math.Clamp(Center.X+(p.X-Origin.X)/Scale,West+38,East-38),
                              Math.Clamp(Center.Y+(p.Y-Origin.Y)/Scale,South+38,North-38),64.03);
    internal TacticalView CenterAt(V point)
    {
        return this with {OffsetX=Math.Clamp(point.X-WorldMid.X,-LimitX,LimitX),
                          OffsetY=Math.Clamp(point.Y-WorldMid.Y,-LimitY,LimitY)};
    }
    internal TacticalView Resize(int step,V pivot)
    {
        int next=Math.Clamp(Level+step,0,MaxLevel);
        if(next==Level)return this;
        if(next==0)return new(){Expanded=Expanded};
        var view=new TacticalView(next,0,0){Expanded=Expanded};
        V anchor=Inside(pivot)?pivot:Origin;
        // Don't use At here. Its small playable-area inset would cause drift on the outer border.
        return view.CenterAt(Center+(anchor-Origin)*(1/Scale-1/view.Scale));
    }
}

public sealed partial class Combat
{
    // Store zoom and focus independently of the visible panel. Construction,
    // support strikes and the garage always use their own regular layouts.
    private TacticalView mapState;
    private bool mapExpanded;
    private TacticalView mapView
    {
        get=>mapState with {Expanded=mapExpanded&&MapCanvas&&buildMode==0};
        set=>mapState=value;
    }
    internal int MapScaleLevel=>mapView.Level;
    private bool mapPanning;
    private bool MapCanvas=>MapOpen&&!fundOpen&&!garageOpen&&!treeOpen&&!inventoryOpen;
    private void LocatePointer()
    {
        if(MapCanvas&&mapView.Inside(pointer))cursor=mapView.At(pointer);
    }
    private void NavigateMap(GameInput input,double dt)
    {
        double scale=input.PointerScale>0?input.PointerScale:1;
        V move=new(input.Dx*scale,-input.Dy*scale,0);
        if(garageOpen&&(!factoryVisit||!AtGarage||Dead||Driving)){CloseMenu();return;}
        if(DragTool(input,move))return;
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
        bool newDrag=MapCanvas&&!mouseHeld&&input.Fire&&input.SpaceHeld&&mapView.Inside(pointer);
        if(newDrag)mapPanning=true;
        if(mapPanning&&input.Fire&&MapCanvas)
        {
            mapView=mapView.CenterAt(mapView.Center-move*(1/mapView.Scale));
            LocatePointer();return;
        }
        var keys=new V(input.Strafe,input.Forward,0)*(dt*450);
        if(!zoom)move+=keys;
        else if(dragOrigin==null&&dragTask==null)
            mapView=mapView.CenterAt(mapView.Center+keys*(1/mapView.Scale));
        pointer=new(Math.Clamp(pointer.X+move.X,-775,775),Math.Clamp(pointer.Y+move.Y,-432,438),0);
        LocatePointer();
    }
    private bool MapNavigation(int key)
    {
        if(!MapCanvas)return false;
        if(key=='P'&&buildMode!=OfficePage)
        {
            if(dragTask==null&&dragOrigin==null&&!mapPanning)Ping();
            return true;
        }
        if(key is not (KeyActions.NextWeapon or KeyActions.PreviousWeapon or 8 or 'F'))return false;
        if(dragOrigin!=null||dragTask!=null||mapPanning)return true;
        if(key=='F'&&buildMode>0){LocateJob();return true;}
        if(key==8)mapView=default;
        else if(key=='F')
        {
            V target=Driving?home.Position:Dead?FrontView().Target??BaseSpawn:lastEye;
            if(direct&&selection!=0&&Squad().FirstOrDefault(b=>b.Id==selection) is {} ally)
            {
                if(!ally.Alive&&!ally.Pilot){Show("Боец ждёт высадки","Unit awaiting deployment");return true;}
                target=RideOf(ally)?.Position??ally.Eye;
            }
            mapView=(mapView with {Level=Math.Max(2,mapView.Level)}).CenterAt(target);
            pointer=mapView.Plot(target);
        }
        else mapView=mapView.Resize(key==KeyActions.PreviousWeapon?1:-1,pointer);
        LocatePointer();
        return true;
    }
    private bool NavigationClick(GameInput input)
    {
        if(!MapCanvas){mapPanning=false;return false;}
        if(mapPanning){mapPanning=input.Fire;return true;}
        return false;
    }
}
