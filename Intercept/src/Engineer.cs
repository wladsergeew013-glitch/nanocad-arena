namespace CadDustLab;
public sealed partial class Combat
{
    internal sealed record Work(Purchase Kind,int Slot,V Site);
    private string JobName(Bot bot)
    {
        string L(string a,string b)=>Language.Pick(a,b);
        if(Scout(bot))return L("Призма","Prism");
        if(bot.Pilot)return L("Пилот","Pilot");
        if(Demolition)return bot.IsCt?L("Защита","Defense"):L("Атака","Attack");
        return bot.Role switch{3=>L("Инженер","Engineer"),2=>bot.IsCt?L("Механик","Mechanic"):L("Медик","Medic"),
            1=>L("Защитник","Guard"),_=>L("Штурмовик","Assault")};
    }
    private bool OnSite(Bot bot)=>bot.Alive&&(bot.Id==builder&&building>0||bot.WorkTime>0&&bot.Project!=null);
    private bool SiteValid(Bot bot,Work work)
    {
        int side=bot.IsCt?-1:1;
        var b=BaseFor(bot.IsCt);
        if(bot.Id==builder||bot.Priority.HasValue&&!bot.Enemy||bot==seat||EnRoute(bot)||
           !bot.Enemy&&(!autoEconomy||home.Order>0||rally!=null)||!b.Funds.Permits(work.Kind))return false;
        int n=work.Slot;
        return work.Kind switch{
            Purchase.Tower=>b.Tower>0&&b.TowerTier<1+Math.Min(2,Tech.Level(b.Mask,0)),
            Purchase.Grid=>grid[n].Owner==side&&grid[n].Tier<b.Research,
            _=>sectors[n].Owner==side&&!sectors[n].Contested&&
                (work.Kind==Purchase.Flag?sectors[n].Hull==0&&sectors[n].Rebuild<=Time:
                 endurance[n+4]==0&&damagedUntil[n+4]<=Time)};
    }
    private Work? PlanWork(Bot bot)
    {
        if(!bot.Enemy&&(!autoEconomy||home.Order!=0))return null;
        var b=BaseFor(bot.IsCt);
        int spare=(bot.Enemy?enemyCredits:TeamCredits)-b.Funds.Cash;
        if(spare<250)return null;
        Work? best=null;double rank=double.PositiveInfinity;
        void Offer(Work job,int cost,int power,double penalty)
        {
            if(spare<cost||b.Power-power<b.Funds.Energy||!SiteValid(bot,job))return;
            double distance=Across(bot.Eye,job.Site)+penalty;
            if(distance<rank){best=job;rank=distance;}
        }
        foreach(var s in sectors)
        {
            V offset=(bot.Eye-s.Center) with{Z=0};
            var edge=s.Center+(offset.Length>1?offset.Unit:new V(1,0,0))*112;
            Offer(new(Purchase.Flag,s.Id,edge),800,15,0);
            Offer(new(Purchase.Cover,s.Id,s.Center),250,5,320);
        }
        Offer(new(Purchase.Tower,0,Strongholds.Approach(bot.IsCt)),800,10,470);
        for(int i=0;i<grid.Length;i++)
        {
            V target=grid[i].Point;
            V d=bot.Eye-target;
            if(d.Length>1)target+=d.Unit*88;
            Offer(new(Purchase.Grid,i,target),600,0,200);
        }
        return best;
    }
    private bool BuildAsEngineer(Bot bot,double dt)
    {
        if(bot.Role!=3||!Progression)return false;
        if(bot.Project is {} current&&(Time>bot.WorkLimit||!SiteValid(bot,current)))
        {bot.Project=null;bot.WorkTime=0;bot.WorkAfter=Time+2;bot.DecideAt=0;}
        if(bot.Project==null&&Time>=bot.WorkAfter)
        {
            bot.Project=PlanWork(bot);bot.WorkAfter=Time+4;bot.WorkLimit=Time+38;bot.WorkTime=0;
            if(bot.Project!=null)bot.DecideAt=0;
        }
        if(bot.Project is not {} work)return false;
        V offset=work.Site-bot.Eye;
        if(offset.Length>96||scene.Trace(bot.Eye,work.Site)<.995){bot.WorkTime=0;return false;}
        if(bot.HitUntil>Time){bot.WorkTime=0;return false;}
        bot.Heading=Math.Atan2(offset.X,offset.Y);bot.Speed=0;bot.WorkTime+=dt;
        if(bot.WorkTime<3.2)return true;
        bool local=!bot.Enemy;var b=BaseFor(bot.IsCt);
        int n=work.Slot;V prev=cursor;
        planning=true;
        try
        {
            if(work.Kind==Purchase.Tower)BuildDefense(local);
            else if(work.Kind==Purchase.Grid){cursor=grid[n].Point;BuildGrid(local,true);}
            else if(work.Kind==Purchase.Cover){cursor=sectors[n].Center;BuildShelter(1,local);}
            else if(FoundationClear(n)&&Pay(b,Purchase.Flag,800,15,item:n))TowerState(n,true);
        }
        finally
        {
            planning=false;cursor=prev;bot.Project=null;bot.WorkTime=0;bot.WorkAfter=Time+6;bot.DecideAt=0;
        }
        return true;
    }
}
