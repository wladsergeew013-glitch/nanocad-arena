namespace CadDustLab;

public sealed partial class Combat
{
    // One centre pellet, then the same radial pattern for all operators.
    private static V Fan(WeaponSpec gun,V aim,double yaw,int sequence,int pellet)
    {
        if(pellet==0||gun.Pellets<2)return aim;
        double angle=pellet*Math.Tau/(gun.Pellets-1)+sequence*1.31;
        var side=new V(Math.Cos(yaw),-Math.Sin(yaw),0);
        double radius=(gun.Id=="xm1014"?.041:.049)+.008*(pellet%3);
        return (aim+(side*Math.Cos(angle)+side.Cross(aim)*Math.Sin(angle))*radius).Unit;
    }

    private static bool AntiVehicle(WeaponSpec gun)=>Balance.AgainstHull(gun,Plating.Tank)>0;

    // A knife or a short-range jet is not a reason to run into a tank.
    // Probe reachable lateral routes infrequently, preferring real cover
    // over a direction in open ground. No enemy knowledge outside sight.
    private V BreakLine(Bot bot,V threat)
    {
        if(Time<bot.BreakawayAt)return bot.Breakaway;
        bot.BreakawayAt=Time+.55+(bot.Id%5)*.064;
        V back=((bot.Eye-threat) with{Z=0}).Unit;
        V side=new V(-back.Y,back.X,0)*(bot.Id%2==0?1:-1);
        var shooter=TrackedVehicle(bot);
        V chosen=back;
        double best=-1;
        for(int i=0;i<5;i++)
        {
            var step=(i switch{0=>side,1=>side*-1,2=>side+back,3=>back-side,_=>back}).Unit;
            V from=bot.Eye;
            for(int j=0;j<4;j++)
            {
                if(!scene.TryWalk(from,step*38,out var next,32)||FootBlocked(from,next))break;
                if(FireTrace(threat,next,shooter)<.998)return bot.Breakaway=step;
                if(j>best){best=j;chosen=step;}
                from=next;
            }
        }
        return bot.Breakaway=chosen;
    }

    private void BotBurst(Bot b,BotSkill skill,Player player,Base? occupied,double nearest,double speed)
    {
        var gun=Kits[b.WeaponId];
        double limitDistance=Discharge.Engage(gun);
        if(nearest>limitDistance||(b.AimPoint-b.Eye).Length>limitDistance)return;
        int limit=gun.Shape=="rotor"?skill.Burst*3:gun.Shape=="machinegun"?skill.Burst*2:skill.Burst;
        b.Burst++;
        bool pause=b.Burst>=limit;
        b.NextShot=Time+Math.Max(gun.Interval,pause?skill.Pause+random.NextDouble()*.4:0);
        if(pause)b.Burst=0;
        if((Rounds&&(b.Magazine<=0||b.ReloadUntil>Time))||FireTrace(b.Eye,b.AimPoint,target:occupied)<=.999)return;
        if(Rounds){b.VeilEnd=0;b.Magazine--;}
        // Aim is the previously sampled sight line, not the current target.
        // Climb and lateral error are sampled once for a whole shell.
        var d=b.AimPoint-b.Eye;
        double chance=skill.Accuracy*Compat.Clamp(650/nearest,.3,1);
        double deviation=14/Math.Max(.12,chance)*(1+.11*b.Burst+.24*Math.Min(1,speed/220));
        if(b.DisruptedUntil>Time)deviation*=1.8;
        double gap=Across(b.Eye,b.AimPoint);
        double delta=(random.NextDouble()*2-1)*deviation;
        V unit=new(Math.Sin(b.Heading),Math.Cos(b.Heading),0);
        V error=new(unit.Y*delta,-unit.X*delta,(random.NextDouble()-.5)*deviation*.82+b.Burst*1.25);
        var aim=unit*gap+error+new V(0,0,d.Z-(occupied!=null?0:18));
        b.FireAxis=aim.Unit;
        double power=(skill.Damage+BaseFor(b.IsCt).Gear*2+b.Rank*2)*gun.Damage/30;
        if(gun.Shape=="acid"){LaunchMoss(b,b.Eye,aim,power);return;}
        if(gun.Id is "comet" or "salvo"){LaunchRound(b,b.Eye,aim.Unit,null,gun,power);return;}
        // A missed shot may reach a different target further down the lane.
        // Resolve pellets together per target, once all paths have been sampled.
        int side=b.IsCt?-1:1;
        double reach=Discharge.Reach(gun);
        var groups=gun.Pellets==1?null:new List<(ProjectileContact Contact,V Point,double Damage)>(gun.Pellets);
        for(int pellet=0;pellet<gun.Pellets;pellet++)
        {
            var direction=Fan(gun,aim.Unit,b.Heading,b.Magazine,pellet);
            var hit=FirstContact(b.Eye,b.Eye+direction*reach,side,b,b.Eye,player,1,1,true);
            double distance=reach*hit.Fraction;
            V shot=b.Eye+direction*distance;
            GunLight(b,b.Eye,shot,gun,pellet,contact:hit.Fraction<1);
            if(hit.Fraction>=1||hit.Kind is MossTarget.Surface or MossTarget.Breach or MossTarget.Ally or MossTarget.Cruiser)continue;
            double amount=power*Discharge.Retained(gun,distance);
            if(groups==null){b.FireAxis=direction;Resolve(hit,shot,amount);return;}
            int index=0;
            while(index<groups.Count)
            {
                var old=groups[index];
                if(old.Contact.Kind==hit.Kind&&old.Contact.Id==hit.Id&&old.Contact.Vehicle==hit.Vehicle)break;
                index++;
            }
            if(index==groups.Count)groups.Add((hit,shot,amount));
            else groups[index]=(hit,shot,groups[index].Damage+amount);
        }
        if(groups!=null)foreach(var group in groups)Resolve(group.Contact,group.Point,group.Damage);
        void Resolve(ProjectileContact hit,V shot,double total)
        {
            if(hit.Kind!=MossTarget.Actor)
            {
                StrikeSolid(hit.Kind,hit.Id,hit.Vehicle,side,gun,total,false);
                return;
            }
            if(hit.Victim is {} other)
            {
                if(!other.Alive)return;
                Damage(other,total,false,shot,b,source:b.Eye);
                if(other.Alive)return;
            }
            else
            {
                if(Dead)return;
                HurtPlayer(total,player,b.Eye,Balance.Impact(gun),FinishEffect(gun.Shape),shooter:b);
                if(!Dead)return;
                Earn(b);Record(b.Id,0,b.IsCt,Armory.Name(gun,!Demolition&&b.IsCt));
            }
            b.Kills++;PayBot(b,Demolition?EliminationPay:280);
        }
    }
}
