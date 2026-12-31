namespace CadDustLab;

public sealed partial class Combat
{
    // One meaningful report for the entire trigger pull. A pellet stopped
    // by a nearby wall cannot replace a confirmed hit by the rest of the fan.
    private struct ShotReport
    {
        public double Distance;
        public MossTarget Kind;
        public bool Guard;
        public bool Stopped,Destroyed;
        public int Loss,Remaining;
        private int rank;
        public bool Any=>rank!=0;
        public void Add(double distance,MossTarget kind,bool guard,int loss=0,bool destroyed=false,bool stopped=false,int remaining=-1)
        {
            Loss+=loss;Destroyed|=destroyed;
            int value=kind switch
            {
                MossTarget.Range=>1,MossTarget.Surface or MossTarget.Breach=>2,MossTarget.Ally=>3,
                MossTarget.Shield=>4,MossTarget.Actor=>6,_=>5
            };
            if(value<rank||value==rank&&distance>Distance)return;
            Stopped=stopped;Remaining=remaining;
            Distance=distance;Kind=kind;Guard=guard;rank=value;
        }
    }

    private double impactAt,boltAt;
    private void ContactSound(MossTarget kind,bool shield,double distance,bool acid=false)
    {
        if(planning||!SoundOn||Time<impactAt||kind is MossTarget.Range or MossTarget.Ally or MossTarget.Detonation)return;
        // Quiet confirmations at the listener. Delay a surface response by the
        // travel time of sound, and don't broadcast missed shots across the map.
        bool wall=kind is MossTarget.Surface or MossTarget.Breach;
        if(wall&&distance>565)return;
        var cue=shield||kind==MossTarget.Shield?Sound.Ground:
            acid?Sound.AcidHit:wall?Sound.Chips:kind==MossTarget.Actor?Sound.PulseHit:Sound.Kinetic;
        double level=wall?.54*(1-distance/600):cue==Sound.PulseHit?.29:.48;
        impactAt=Time+(wall?.112:.068);
        if(Stepped==null){Cue(cue);return;}
        Stepped(new(cue,(float)level,0,.92f,false,(int)(22050*(.028+Math.Min(.079,distance/12348))),
            (float)(1+.057*Math.Sin(47*Time))));
    }

    // Only advance at real events. Equipping, death or entering a seat cancels
    // the reload, including any unplayed cue. Research can shorten its duration.
    private void ReloadTick()
    {
        if(reloadEnds<=0)return;
        if(Time>=boltAt&&boltAt>0)
        {
            boltAt=0;
            Cue(!Demolition&&Side<0?Sound.FluxReady:
                Weapon.Shape=="sniper"||Weapon.Id is "salvo" or "cyclone"?Sound.Breech:Sound.Chamber);
        }
        if(Time<reloadEnds)return;
        int amount=Math.Clamp(MagazineCapacity-Ammo,0,Reserve);
        magazines[Weapon.Id]+=amount;
        reserves[Weapon.Rule.Ammo.Id]-=amount;
        reloadEnds=0;
        if(amount>0)Cue(!Demolition&&Side<0?Sound.Seal:Sound.Ready);
    }
}
