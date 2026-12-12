namespace CadDustLab;
public sealed partial class Combat
{
    private double careAt;
    internal static bool Ward(V eye)
    {
        if(eye.Z>134||eye.Z<32)return false;
        // The two field hospitals are mirrored around the central canal.
        return eye.X is >212 and <620&&eye.Y is >1556 and <1836||
               eye.X is >1108 and <1516&&eye.Y is >-492 and <-212;
    }
    private void FacilitiesTick()
    {
        if(Time<careAt)return;
        careAt=Time+1;
        bool NearFlag(V p,int side)
        {
            foreach(var s in sectors)
                if(!s.Contested&&s.Owner==side&&(s.Center-p).Length<155)return true;
            return false;
        }
        int Aid(V p,int side)
        {
            if(scene.Arena.Snow&&Ward(p))return 10;
            return Tech.Has(BaseFor(side<0).Mask,15)&&NearFlag(p,side)?3:0;
        }
        if(!Dead&&!Driving&&Health<100)Health=Math.Min(100,Health+Aid(lastEye,Side));
        foreach(var b in Bots)
            if(b.Alive&&!b.Pilot&&b.Health<100)b.Health=Math.Min(100,b.Health+Aid(b.Eye,b.IsCt?-1:1));
        void Heal(Base b,int side)
        {
            if(Tech.Has(b.Mask,17)&&b.Integrity>0&&b.Integrity<b.MaxIntegrity/3&&b.AlertUntil<=Time&&!Strongholds.Open(sectors,side<0))
                b.Integrity=Math.Min(b.MaxIntegrity,b.Integrity+8);
            if(!Tech.Has(b.Mask,16))return;
            bool Serviced(V p)=>(Strongholds.Bay(side<0)-p).Length<370||NearFlag(p,side);
            if(b.Unit>0&&Serviced(b.Position))b.Hull=Math.Min(Combat.HullCapacity(b.Unit),b.Hull+5);
            for(int i=0;i<b.Parked.Count;i++)
            {
                var old=b.Parked[i];var v=old.View;
                if(Serviced(v.Position))b.Parked[i]=old with{View=v with{Hull=Math.Min(Combat.HullCapacity(v.Unit),v.Hull+5)}};
            }
        }
        Heal(home,Side);Heal(rival,-Side);
    }
}
