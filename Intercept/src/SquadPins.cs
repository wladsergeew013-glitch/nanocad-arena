namespace CadDustLab;

// World coordinates stay authoritative. Only the overview can fan out a
// crowded landing. Close zoom and all orders keep the exact world location.
internal readonly record struct UnitPin(int Id,V Anchor,V Point)
{
    internal static V Locate(UnitPin[]? pins,int id,V actual)
    {
        if(pins!=null)foreach(var pin in pins)
            if(pin.Id==id&&pin.Anchor==actual)return pin.Point;
        return actual;
    }
}

public sealed partial class Combat
{
    private UnitPin[]? LandingPins()
    {
        if(!MapCanvas||Demolition||mapView.Level>1)return null;
        var view=mapView;
        var pins=LargeBattle&&!direct?null:StagingPins(view);
        // Keep site letters and the current spawn clickable even as a column
        // arrives. Only friendly marks participate, never hidden enemies.
        Span<V> flags=stackalloc V[Sector.Count];
        for(int i=0;i<flags.Length;i++)flags[i]=view.Plot(sectors[i].Center);
        Span<V> points=stackalloc V[Bots.Count+home.Vehicles.Count];
        int used=0;
        foreach(var v in home.Vehicles)
            if(v.Unit>0)points[used++]=view.Vehicle(v.View(Side<0,Time),sectors);
        int start=used,n=pins==null?0:Array.FindIndex(pins,p=>p.Id==0);
        if(n<0)n=pins!.Length;
        foreach(var bot in Bots)
        {
            if(bot.Enemy||!bot.Alive||bot==seat||bot.Pilot)continue;
            var anchor=view.Plot(bot.Eye);
            if(!view.Inside(anchor))continue;
            var at=UnitPin.Locate(pins,bot.Id,anchor);
            if(at!=anchor){points[used++]=at;continue;}
            int gap=LargeBattle&&!direct?11:24;
            bool small=gap==11;
            double radius=small?25:32;
            foreach(var flag in flags)
            {
                var d=at-flag;
                if(Math.Abs(d.X)>=radius||Math.Abs(d.Y)>=radius)continue;
                // Find the closest free slot on a square ring. Reject outer
                // slots that would be clipped or overlap a pilot.
                double best=double.MaxValue;
                int steps=small?4:2;
                for(int side=0;side<4;side++)
                for(int j=0;j<steps;j++)
                {
                    double w=radius*(2.0*j/steps-1);
                    var p=flag+(side switch{0=>new V(w,radius,0),1=>new V(radius,-w,0),
                        2=>new V(-w,-radius,0),_=>new V(-radius,w,0)});
                    if(p.X<view.XMin+8||p.X>view.XMax-8||p.Y<view.YMin+8||p.Y>view.YMax-8)continue;
                    double cost=(p-anchor).Dot(p-anchor);
                    if(cost>=best)continue;
                    for(int k=0;k<used;k++)
                    {
                        var delta=p-points[k];double margin=k<start?24:gap;
                        if(delta.Dot(delta)<margin*margin)cost+=10000;
                    }
                    if(cost>=best)continue;
                    at=p;best=cost;
                }
                if(at==anchor)break;
                if(pins==null)pins=new UnitPin[8];
                else if(n==pins.Length)Array.Resize(ref pins,n*2);
                pins[n++]=new(bot.Id,anchor,at);
                break;
            }
            points[used++]=at;
        }
        return pins;
    }

    private UnitPin[]? StagingPins(TacticalView view)
    {
        bool east=Side<0;
        var headquarters=Strongholds.Position(east);
        var focus=view.Plot(headquarters);
        var bay=view.Plot(Strongholds.Bay(east));
        var core=view.Plot(Strongholds.Core(east));
        var air=view.Plot(Strongholds.FlightPad(east));
        var depot=view.Plot(Depot(east));
        var staging=Strongholds.Rear(east);
        var rear=view.Plot(staging);
        var gate=view.Plot(Sector.Location(Strongholds.Gate(east)));
        var tag=view.BaseTag(east);
        var self=view.Plot(lastEye);
        int direction=east?-1:1;
        Span<V> occupied=stackalloc V[Bots.Count+home.Vehicles.Count];
        int used=0;
        var visible=Squad().Skip(squadPage*9).Take(9).ToArray();
        bool AtRear(Bot b)=>LargeBattle&&Across(b.Eye,staging)<=480;
        bool CanPlace(Bot b)=>b.Alive&&!b.Enemy&&b!=seat&&!b.Pilot&&
            (Strongholds.InCompound(b.Eye,east)||AtRear(b)||LargeBattle&&
             Across(b.Eye,b.Home)<155&&Across(b.Home,headquarters)<1750)&&
            (!LargeBattle||visible.Contains(b));
        foreach(var b in Bots)
            if(!b.Enemy&&b.Alive&&b!=seat&&!CanPlace(b))occupied[used++]=view.Plot(b.Eye);
        foreach(var v in home.Vehicles)
            if(v.Unit>0)occupied[used++]=view.Vehicle(v.View(east,Time),sectors);

        static bool Near(V a,V b,double r)=>Math.Abs(a.Y-b.Y)<r&&Math.Abs(a.X-b.X)<r;
        bool Free(V icon,ReadOnlySpan<V> others)
        {
            if(icon.X<view.XMin+13||icon.X>view.XMax-13||
               icon.Y<view.YMin+13||icon.Y>view.YMax-13)return false;
            if(Near(icon,focus,29)||Near(icon,bay,24)||Near(icon,core,24)||Near(icon,air,23)||Near(icon,gate,30)||Near(icon,depot,23)||
               Near(icon,rear,32)||(!Dead&&!Driving&&Near(icon,self,23)))return false;
            if(tag is {} t&&Math.Abs(t.X-icon.X)<TacticalView.TagHalfWidth+13&&
               Math.Abs(t.Y-icon.Y)<TacticalView.TagHalfHeight+13)return false;
            foreach(var pos in others)if(Near(icon,pos,26))return false;
            foreach(var cell in grid)if(Near(icon,view.Plot(cell.Point),23))return false;
            return true;
        }

        UnitPin[]? pins=null;
        int n=0;
        foreach(var b in visible)
        {
            if(!CanPlace(b))continue;
            var anchor=view.Plot(b.Eye);
            if(!view.Inside(anchor))continue;
            var point=anchor;
            if(!Free(anchor,occupied[..used]))
            {
                // Battalion entries now start on several exit lanes. Fan out
                // the active page around each unit, not around the old dock.
                var center=LargeBattle||!Near(focus,anchor,52)?anchor:focus;
                double best=LargeBattle?120*120:90*90;
                int extent=LargeBattle?4:3;
                for(int row=-extent;row<=extent;row++)
                for(int col=LargeBattle?-4:-2;col<=4;col++)
                {
                    var p=center+new V(direction*27*col,27*row,0);
                    var d=p-anchor;
                    double cost=d.Dot(d);
                    if(cost>=best||!Free(p,occupied[..used]))continue;
                    best=cost;point=p;
                }
            }
            occupied[used++]=point;
            if(point==anchor)continue;
            pins??=new UnitPin[9];
            pins[n++]=new(b.Id,anchor,point);
        }
        return pins;
    }
}
