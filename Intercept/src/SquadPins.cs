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
        if(!MapCanvas||mapView.Level>1||LargeBattle&&!direct)return null;
        bool east=Side<0;
        var headquarters=Strongholds.Position(east);
        var focus=mapView.Plot(headquarters);
        var bay=mapView.Plot(Strongholds.Bay(east));
        var core=mapView.Plot(Strongholds.Core(east));
        var air=mapView.Plot(Strongholds.FlightPad(east));
        var depot=mapView.Plot(Depot(east));
        var staging=Strongholds.Rear(east);
        var rear=mapView.Plot(staging);
        var gate=mapView.Plot(Sector.Location(Strongholds.Gate(east)));
        var tag=mapView.BaseTag(east);
        var self=mapView.Plot(lastEye);
        int direction=east?-1:1;
        Span<V> occupied=stackalloc V[BattleSize.TeamLimit+8];
        int used=0;
        var visible=Squad().Skip(squadPage*9).Take(9).ToArray();
        bool AtRear(Bot b)=>LargeBattle&&Across(b.Eye,staging)<=480;
        bool CanPlace(Bot b)=>b.Alive&&!b.Enemy&&b!=seat&&!b.Pilot&&
            (Strongholds.InCompound(b.Eye,east)||AtRear(b)||LargeBattle&&
             Across(b.Eye,b.Home)<155&&Across(b.Home,headquarters)<1750)&&
            (!LargeBattle||visible.Contains(b));
        foreach(var b in Bots)
            if(!b.Enemy&&b.Alive&&b!=seat&&!CanPlace(b))occupied[used++]=mapView.Plot(b.Eye);
        foreach(var v in home.Vehicles)
            if(v.Unit>0)occupied[used++]=mapView.Vehicle(v.View(east,Time),sectors);

        static bool Near(V a,V b,double r)=>Math.Abs(a.Y-b.Y)<r&&Math.Abs(a.X-b.X)<r;
        bool Free(V icon,ReadOnlySpan<V> others)
        {
            if(icon.X<TacticalView.Left+13||icon.X>TacticalView.Right-13||
               icon.Y<TacticalView.Bottom+13||icon.Y>TacticalView.Top-13)return false;
            if(Near(icon,focus,29)||Near(icon,bay,24)||Near(icon,core,24)||Near(icon,air,23)||Near(icon,gate,30)||Near(icon,depot,23)||
               Near(icon,rear,32)||(!Dead&&!Driving&&Near(icon,self,23)))return false;
            if(tag is {} t&&Math.Abs(t.X-icon.X)<TacticalView.TagHalfWidth+13&&
               Math.Abs(t.Y-icon.Y)<TacticalView.TagHalfHeight+13)return false;
            foreach(var pos in others)if(Near(icon,pos,26))return false;
            foreach(var cell in grid)if(Near(icon,mapView.Plot(cell.Point),23))return false;
            return true;
        }

        UnitPin[]? pins=null;
        int n=0;
        foreach(var b in visible)
        {
            if(!CanPlace(b))continue;
            var anchor=mapView.Plot(b.Eye);
            if(!TacticalView.Contains(anchor))continue;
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
