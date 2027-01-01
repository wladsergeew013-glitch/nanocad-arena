namespace CadDustLab;
public sealed partial class Combat
{
    // One side cannot fill every slot, even if nobody uses its emplacements.
    private bool StationSpace(bool east)=>postsInPlay.Count<8&&postsInPlay.Count(x=>x.East==east)<4;

    private bool CanMan(Bot b,Emplacement p)=>b.Alive&&!b.IsCt&&!p.East&&b!=seat&&
        b.Id!=builder&&!EnRoute(b)&&!b.FallingBack&&b.Tasks.Count==0&&b.Priority==null&&
        b.Helping<0&&(b.Project==null||b.Role==3&&b.Project.Directed==false)&&
        (b.Eye-p.Eye).Length<=69&&FireTrace(b.Eye,p.Eye)>.999;
    private void AbandonSeat(Bot b)
    {
        b.StationRetry=Time+3.4;b.DecideAt=b.RepathAt=0;b.Path.Clear();b.Waypoint=0;
    }
    private bool TryMount(Bot b,Emplacement p)
    {
        if(!scene.CanOccupy(p.Eye)||!SpaceFor(b,p.Eye,true))return false;
        if(b.Project!=null)StopWork(b,"защита позиции");
        b.Eye=p.Eye;b.Speed=0;return true;
    }

    private void Retire(int index)
    {
        var p=postsInPlay[index];
        if(p.Fold>0)return;
        if(p.Driver==0)
        {
            chair=null;latchFire=true;nextShot=Math.Max(nextShot,Time+.35);
            if(p.Hull<=0)Show("Станция разрушена","Station destroyed");
            else Show("Нет зарядов   /   Демонтаж","Empty   /   Folding");
        }
        postsInPlay[index]=p with{Driver=-1,Claimant=-1,Fold=Time};
        if(p.Hull<=0)
        {
            Remember(new(p.Eye-new V(0,0,63),new V(0,0,1),2,-1,Time+18));
            AddImpact(new(p.Eye,Time,false){Spark=true});
        }
        if(p.Driver==0)Cue(p.Hull==0?Sound.Pulse:Sound.Fold);
        else WorldSound(p.Hull==0?Sound.Pulse:Sound.Fold,p.Eye,p.Hull==0);
        JournalEvent((p.East?"Автотурель":"Станция")+"   /   "+
            (p.Hull<=0?"разрушена":p.Charge==0?"заряды исчерпаны":"срок службы"));
    }
    private void SpendPulse(int index,double yaw)
    {
        var p=postsInPlay[index];
        p=p with{Charge=p.Charge-1,Heading=yaw,Next=Time+.25,VacateAt=Time+7};
        postsInPlay[index]=p;
        if(p.Driver==0)chair=p;
        if(p.Charge==0)Retire(index);
    }
    private void HitStation(int index,double amount,bool local)
    {
        var p=postsInPlay[index];
        if(!p.Active(Time)||amount<=0)return;
        int taken=Math.Min(p.Hull,(int)Math.Ceiling(amount));
        p=p with{Hull=p.Hull-taken,Blink=Time+.19};
        postsInPlay[index]=p;
        if(p.Driver==0){chair=p;Cue(Sound.Hit);}
        AddImpact(new(p.Eye,Time,false){Spark=true});
        if(local){Hits++;Confirm(taken,false);}
        if(p.Hull==0)Retire(index);
    }
    private bool Covered(int driver,V source,double amount,bool local)
    {
        for(int i=0;i<postsInPlay.Count;i++)
        {
            var p=postsInPlay[i];
            if(p.Driver!=driver||!p.Active(Time)||!p.Covers(source))continue;
            HitStation(i,amount,local);return true;
        }
        return false;
    }
    private int TraceStation(V from,V end,ref double limit)
    {
        int found=-1;
        for(int i=0;i<postsInPlay.Count;i++)
        {
            var p=postsInPlay[i];
            if(p.East!=(Side>0)||!p.Active(Time))continue;
            double f=p.Intersect(from,end);
            if(f>=limit||f>=1)continue;
            found=i;limit=f;
        }
        return found;
    }
    private void SentryTick(Player player)
    {
        for(int i=0;i<postsInPlay.Count;i++)
        {
            var p=postsInPlay[i];
            if(!p.East||!p.Active(Time)||Time<p.Next)continue;
            V origin=p.Eye+new V(0,0,6),goal=default;
            double best=675;
            Bot? victim=null;
            bool found=false;
            void Spot(V pos,Bot? b)
            {
                double d=(pos-origin).Length;
                if(d>=best||FireTrace(origin,pos)<.999)return;
                best=d;goal=pos;victim=b;found=true;
            }
            if(Side>0&&!Dead&&!Driving&&!landingPlayer)Spot(player.Eye,null);
            foreach(var b in Bots)if(!b.IsCt&&b.Alive)Spot(b.Eye,b);
            if(!found){postsInPlay[i]=p with{Next=Time+.19};continue;}
            V to=goal-origin;
            double yaw=Math.Atan2(to.X,to.Y);
            double diff=Math.IEEERemainder(yaw-p.Heading,Math.Tau);
            if(Math.Abs(diff)>.35)
            {
                if(Time-p.Turned>=.29)
                {
                    WorldSound(Sound.Slew,p.Eye,false,.66f);
                    p=p with{Turned=Time};
                }
                postsInPlay[i]=p with{Heading=p.Heading+Math.Clamp(diff,-.46,.46),Next=Time+.07};
                continue;
            }
            SpendPulse(i,yaw);
            EmplacedTrace(origin+(goal-origin).Unit*23,goal,true);
            if(victim!=null)Damage(victim,17,false,goal,item:"SENTRY",source:origin);
            else
            {
                HurtPlayer(17,player,origin);
                if(Dead)Record(-1,0,true,"SENTRY");
            }
        }
    }

    private bool AttackStation(Bot b)
    {
        if(Time<b.NextShot||b.Magazine<=0||b.ReloadUntil>Time)return false;
        int index=-1;
        double best=Math.Min(600,Discharge.Engage(Kits[b.WeaponId]));
        for(int i=0;i<postsInPlay.Count;i++)
        {
            var p=postsInPlay[i];
            if(!p.Active(Time)||p.East==b.IsCt||p.Driver>=0)continue;
            V d=p.Eye-b.Eye;
            if(d.Length>=best||FireTrace(b.Eye,p.Eye)<.999)continue;
            best=d.Length;index=i;
        }
        if(index<0)return false;
        var target=postsInPlay[index].Eye;
        b.Heading=Math.Atan2(target.X-b.Eye.X,target.Y-b.Eye.Y);
        b.Magazine--;b.NextShot=Time+.34;
        StructureShot(b,target);
        HitStation(index,15,false);
        return true;
    }
}
