namespace CadDustLab;
public sealed partial class Combat
{
    // Totals stay with the chassis design even after production of a replacement.
    private sealed class FleetLog
    {
        public double Empty,Crewed,Automatic,Delayed,Traffic,Shield,OnSite;
        public int Bypasses;
        internal void Step(Base b,double dt,bool player,bool east,Sector[] flags)
        {
            if(b.Unit==0||b.AirUntil>0)return;
            if(b.Autonomous)Automatic+=dt;
            if(player||b.Driver==null&&!b.Autonomous)
            {
                if(player)Crewed+=dt;else Empty+=dt;
                return;
            }
            Crewed+=dt;
            if(b.YieldSince>=0||b.Stalled)
            {
                Delayed+=dt;
                if(b.YieldSince>=0&&b.Encounter)Traffic+=dt;
            }
            if(AtStop(b)&&!Strongholds.Open(flags,!east)&&Across(b.Position,Strongholds.Position(!east))<430)Shield+=dt;
            foreach(var sector in flags)if(sector.Contains(b.Position)){OnSite+=dt;break;}
        }
        public string Row()=>FormattableString.Invariant($"{Empty:F2}\t{Crewed:F2}\t{Delayed:F2}\t{Traffic:F2}\t{Bypasses}\t{Shield:F2}\t{OnSite:F2}\t{Automatic:F2}");
    }
    private static bool AtStop(Base b)=>b.Route.Count>0&&b.Waypoint==b.Route.Count-1&&Across(b.Position,b.Route[^1])<2;
}
