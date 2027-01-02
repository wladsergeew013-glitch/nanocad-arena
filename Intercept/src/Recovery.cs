namespace CadDustLab;
public sealed partial class Combat
{
    private double careAt;
    private enum AidSource { Ward, Flag, Crate, Relay, Revive, Service, RelayRepair, Station, Depot, Medic }
    partial void ObserveAid(bool east,AidSource source,int id,double amount);

    private void HealFoot(Bot bot,int points,int limit,AidSource source)
    {
        double before=bot.Health;
        bot.Health=Math.Max(before,Math.Min(RatedHealth(bot,limit),before+points));
        ObserveAid(bot.IsCt,source,bot.Id,bot.Health-before);
    }

    private bool RepairHull(Base vehicle,bool east,int points,AidSource source)
    {
        int before=vehicle.Hull;
        vehicle.Hull=Math.Min(HullCapacity(vehicle.Unit),before+points);
        ObserveAid(east,source,0,vehicle.Hull-before);
        return vehicle.Hull>before;
    }

    internal static bool Ward(V eye)
    {
        if(eye.Z>134||eye.Z<32)return false;
        // The two field hospitals are mirrored around the central canal.
        return eye.X is >212 and <620&&eye.Y is >1556 and <1836||
               eye.X is >1108 and <1516&&eye.Y is >-492 and <-212;
    }
    private static bool BayInReach(V position,bool east)=>(Strongholds.Bay(east)-position).Length<370;
    private void FacilitiesTick()
    {
        if(Time<careAt)return;
        careAt=Time+1;
        SupportStations();
        bool NearFlag(V p,int side)
        {
            foreach(var s in sectors)
                if(!s.Contested&&s.Owner==side&&(s.Center-p).Length<155)return true;
            return false;
        }
        int Aid(V p,int side,out AidSource source)
        {
            if(scene.Arena.Snow&&Ward(p)){source=AidSource.Ward;return 10;}
            source=AidSource.Flag;
            return Tech.Has(BaseFor(side<0).Mask,15)&&NearFlag(p,side)&&StationAt(p,side)<0?3:0;
        }
        if(!Dead&&!Driving&&Health<LifeLimit)Health=Math.Min(LifeLimit,Health+Aid(lastEye,Side,out _));
        foreach(var b in Bots)
            if(b.Alive&&!b.Pilot&&b.Health<RatedHealth(b))
            {
                if(b.RefugeKind==Refuge.Depot&&AtDepot(b)&&Time>=b.HitUntil+2.82&&StationAt(b.Eye,b.IsCt?-1:1)<0)
                {
                    HealFoot(b,6,100,AidSource.Depot);
                    if(!Scout(b))b.ReserveAmmo=SupplyRound(b.ReserveAmmo,Kits[b.WeaponId]);
                    continue;
                }
                int points=Aid(b.Eye,b.IsCt?-1:1,out var source);
                if(points>0)HealFoot(b,points,100,source);
            }
        void Heal(Base b,int side)
        {
            if(Tech.Has(b.Mask,17)&&b.Integrity>0&&b.Integrity<b.MaxIntegrity/3&&b.AlertUntil<=Time&&!Strongholds.Open(sectors,side<0))
                b.Integrity=Math.Min(b.MaxIntegrity,b.Integrity+8);
            bool trained=Tech.Has(b.Mask,16);
            if(!trained&&b.HQ.Works==0)return;
            V shop=CampusPad(CampusSlot(side<0,false));
            foreach(var v in b.Vehicles)
            {
                if(v.Unit<=0||v.Hull<=0||v.Hull>=HullCapacity(v.Unit)||v.AirUntil>0||v.Glide!=null||
                   Time<v.RepairAfter||Time-v.Burst<.8)continue;
                bool production=b.HQ.Works>0&&(BayInReach(v.Position,side<0)||Across(v.Position,shop)<282)&&
                    (v.Unit!=3||v.Position.Z<=FlightRules.Service+18);
                if(production)RepairHull(v,side<0,trained?8:5,AidSource.Service);
                else if(trained&&NearFlag(v.Position,side))RepairHull(v,side<0,5,AidSource.Service);
            }
        }
        Heal(home,Side);Heal(rival,-Side);
    }
}
