namespace CadDustLab;
public sealed partial class Combat
{
    private const double AssemblyTime=3.2;
    internal sealed record Work(Purchase Kind,int Slot,V Site,bool Directed=false,int Level=0);
    private Work? payingProject;
    private (int Cash,int Energy) MaterialsHeld()
    {
        int credits=0,power=0;
        foreach(var b in Bots)
        {
            if(b.Enemy||!b.Alive||b.Project is not {Directed:true} w||ReferenceEquals(w,payingProject))continue;
            var spec=WorkSpecs.Price(w.Kind,w.Level);
            credits+=spec.Cash;power+=spec.Energy;
        }
        return (credits,power);
    }
    private bool SiteReserved(Purchase kind,int index)
    {
        foreach(var b in Bots)
            if(!b.Enemy&&b.Alive&&b.Project is {Directed:true} w&&!ReferenceEquals(w,payingProject)&&
               w.Kind==kind&&w.Slot==index)return true;
        return false;
    }
    private string JobName(Bot bot)
    {
        string L(string a,string b)=>Language.Pick(a,b);
        if(bot.Alive&&!bot.Enemy&&bot.Helping>=0)
            return (bot.IsCt?L("Мех. ","Mech. "):L("Мед. ","Med. "))+(bot.Helping==0?L("к вам","to you"):"#"+bot.Helping);
        if(Scout(bot))return L("Призма","Prism");
        if(bot.Pilot)return L("Пилот","Pilot");
        if(bot.Alive&&!bot.Enemy&&bot.Id==builder)return L("Инж. завод","Eng. factory");
        if(bot.Alive&&!bot.Enemy&&bot.Project is {} job)
        {
            string target=job.Kind switch {
                Purchase.Grid=>"E"+(job.Slot+1),Purchase.Tower=>L("база","HQ"),
                Purchase.Bunker=>L("бунк. ","bunk. ")+(char)('A'+job.Slot),
                Purchase.Upgrade=>L("мод. ","mod. ")+(char)('A'+job.Slot),
                Purchase.Cover=>L("укр. ","cover ")+(char)('A'+job.Slot),_=>L("пост ","post ")+(char)('A'+job.Slot)};
            return L("Инж. ","Eng. ")+target;
        }
        if(Demolition)return FoundryJob(bot);
        return bot.Role switch{3=>L("Инженер","Engineer"),2=>bot.IsCt?L("Механик","Mechanic"):L("Медик","Medic"),
            1=>L("Защитник","Guard"),_=>L("Штурмовик","Assault")};
    }
    private bool OnSite(Bot bot)=>bot.Alive&&(bot.Id==builder&&building>0||bot.WorkTime>0&&bot.Project!=null);
    private int WorkProgress(Bot bot)
    {
        if(bot.Enemy||!bot.Alive)return -1;
        if(bot.Id==builder)return Math.Clamp((int)(building*20),0,100);
        return bot.Project==null?-1:Math.Clamp((int)(bot.WorkTime*100/AssemblyTime),0,100);
    }
    private void WorkEvent(Bot bot,Work work,string stage)
    {
        if(reviewHost==null)return;
        string place=WorkSpecs.Title(work.Kind,work.Slot,work.Level,UiLanguage.Russian,bot.IsCt);
        JournalEvent(UiLanguage.Russian.Faction(bot.IsCt)+" · Инженер #"+bot.Id+" · "+place+
            (work.Directed?" · приказ · ":" · авто · ")+stage);
    }
    private void StopWork(Bot bot,string reason)
    {
        if(bot.Project is not {} work)return;
        WorkEvent(bot,work,"прервано / "+reason);
        bot.Project=null;bot.WorkTime=0;bot.WorkAfter=Time+2;bot.DecideAt=0;
        if(!bot.Enemy&&work.Directed)
            Show("Инженер #"+bot.Id+"   /   "+reason+". Ресурсы сохранены","Engineer #"+bot.Id+"   /   Interrupted. No charge");
    }
    private void StartJob(Bot b,Work work)
    {
        b.Project=work;b.WorkLimit=Time+Math.Max(38,Across(b.Eye,work.Site)/48+12);
        b.WorkTime=0;b.DecideAt=0;b.Path.Clear();b.Waypoint=0;b.RepathAt=0;b.Avoid.Clear();
        WorkEvent(b,work,"в пути");
        Decide(b);
    }
    // A work point is beside the future structure, outside its collision hull.
    // Probe other sides when a building, slope or existing flag blocks the approach.
    private Work? NewSite(Bot b,Purchase kind,int slot,bool ordered)
    {
        int targetLevel=ExpectedLevel(kind,slot,b.IsCt);
        if(kind==Purchase.Tower)return new(kind,slot,Strongholds.Approach(b.IsCt),ordered,targetLevel);
        V center=JobTarget(kind,slot,b.IsCt);
        double radius=kind switch{Purchase.Bunker or Purchase.Upgrade=>148,Purchase.Flag=>136,Purchase.Grid=>115,_=>106};
        double baseAngle=Math.Atan2(b.Eye.Y-center.Y,b.Eye.X-center.X);
        for(int i=0;i<12;i++)
        {
            double angle=baseAngle+((i+1)/2)*(i%2==1?-1:1)*Math.PI/6;
            V spot=center+new V(Math.Cos(angle),Math.Sin(angle),0)*radius;
            if(!scene.TryGroundAt(spot,out var floor)||!scene.CanOccupy(floor)||Math.Abs(floor.Z-center.Z)>46)continue;
            if(kind==Purchase.Cover&&Math.Abs(floor.X-center.X)<42)continue;
            if(kind!=Purchase.Upgrade&&scene.Trace(floor,center+(floor-center).Unit*52)<.99)continue;
            return new(kind,slot,floor,ordered,targetLevel);
        }
        return null;
    }
    private bool SiteValid(Bot bot,Work work)
    {
        int side=bot.IsCt?-1:1;
        var b=BaseFor(bot.IsCt);
        if(!bot.Alive||bot.Id==builder||bot.Priority.HasValue&&!bot.Enemy||bot==seat||EnRoute(bot)||
           !work.Directed&&!bot.Enemy&&(!b.HQ.Engineers||rally!=null)||!bot.Enemy&&!b.Funds.Permits(work.Kind))return false;
        int n=work.Slot;
        if(!bot.Enemy&&!work.Directed&&SiteReserved(work.Kind,n))return false;
        if(work.Level>0&&ExpectedLevel(work.Kind,n,bot.IsCt)!=work.Level)return false;
        if(work.Kind==Purchase.Tower)
            return (b.Tower>0||work.Directed)&&Time>=b.Rebuild&&b.TowerTier<1+Math.Min(2,Tech.Level(b.Mask,0));
        if(work.Kind==Purchase.Grid)
            return Time>=damagedUntil[Sector.GridStart+n]&&(grid[n].Tier==0?b.Generator<3&&Intel(grid[n].Point,bot.IsCt):
                grid[n].Owner==side&&grid[n].Tier<3&&grid[n].Tier<b.Research);
        if(sectors[n].Owner!=side||sectors[n].Contested)return false;
        return work.Kind switch
        {
            Purchase.Flag=>sectors[n].Hull==0&&sectors[n].Rebuild<=Time,
            Purchase.Bunker=>endurance[n]==0&&damagedUntil[n]<=Time&&(work.Directed||AutoPost(bot,n)),
            Purchase.Upgrade=>endurance[n]>0&&(improved&(1<<n))==0&&scene.Shelters.Any(w=>w.Slot==n&&w.Side==side)&&
                (work.Directed||Sector.IncomePoint(n)&&sectors[n].Hull>0),
            Purchase.Cover=>endurance[n+Sector.Count]==0&&damagedUntil[n+Sector.Count]<=Time,
            _=>false
        };
    }
    // Keep the worker free for the push through the enemy gate during the
    // short relay window. Existing work and the commander's orders survive.
    private bool JoiningAssault(Bot bot)=>Siege(bot)&&Strongholds.Objective(sectors,bot.IsCt)!=Sector.Control;
    private bool AutoPost(Bot bot,int slot)
    {
        if(!Sector.IncomePoint(slot)||sectors[slot].Hull<=0)return false;
        foreach(var other in Bots)
            if(other!=bot&&other.IsCt==bot.IsCt&&other.Alive&&other.Project is {Kind:Purchase.Bunker} work&&work.Slot==slot)return false;
        return true;
    }
    // HQ seeds the first generator so both teams can start production.
    // Additional neutral sites are assigned to a real worker when one exists.
    private void ExpandGrid(bool local)
    {
        bool east=local?Side<0:Side>0;
        if(local&&(!home.HQ.Engineers||rally!=null||!WithinLimits(home,Purchase.Grid,600)))return;
        Bot? worker=null;bool staffed=false;
        foreach(var b in Bots)
        {
            if(b.IsCt!=east||b.Role!=3)continue;
            staffed=true;
            if(!b.Alive||b.Project!=null||b==seat||b.Id==builder||EnRoute(b)||local&&b.Priority.HasValue||JoiningAssault(b))continue;
            worker=b;break;
        }
        if(!staffed){Invest(4,local);return;}
        if(worker==null)return;
        Work? best=null;
        double distance=double.MaxValue;
        for(int i=0;i<grid.Length;i++)
        {
            var node=grid[i];double d=Across(worker.Eye,node.Point);
            if(d>=distance||node.Owner!=0||Time<damagedUntil[Sector.GridStart+i]||!Intel(node.Point,east))continue;
            if(NewSite(worker,Purchase.Grid,i,false) is not {} site)continue;
            best=site;distance=d;
        }
        if(best!=null)StartJob(worker,best);
    }
    private Work? PlanWork(Bot bot)
    {
        if(!bot.Enemy&&!home.HQ.Engineers||JoiningAssault(bot))return null;
        var b=BaseFor(bot.IsCt);
        int spare=bot.Enemy?enemyCredits:TeamCredits-b.Funds.Cash;
        double powerReserve=bot.Enemy?0:b.Funds.Energy;
        if(!bot.Enemy&&b.Order>0)
        {
            spare-=Prices[b.Order+6];powerReserve+=Energy[b.Order+6];
        }
        if(spare<250)return null;
        Work? best=null;double rank=double.PositiveInfinity;
        void Offer(Work job,int cost,int power,double penalty)
        {
            if(spare<cost||b.Power-power<powerReserve||!SiteValid(bot,job)||!WithinLimits(b,job.Kind,cost,power))return;
            double distance=Across(bot.Eye,job.Site)+penalty;
            // A blocked pad must not prevent a different reachable job.
            if(distance<rank&&NewSite(bot,job.Kind,job.Slot,false) is {} site){best=site;rank=distance;}
        }
        foreach(var s in sectors)
        {
            V offset=(bot.Eye-s.Center) with{Z=0};
            var edge=s.Center+(offset.Length>1?offset.Unit:new V(1,0,0))*112;
            Offer(new(Purchase.Flag,s.Id,edge),800,15,0);
            // Reserve automatic bunkers for protected income points. A commander
            // can still order one at the relay or the approaches to either base.
            if(Sector.IncomePoint(s.Id)&&s.Hull>0&&s.Owner==(bot.IsCt?-1:1)&&!s.Contested)
            {
                var kind=endurance[s.Id]>0?Purchase.Upgrade:Purchase.Bunker;
                var price=WorkSpecs.Price(kind,ExpectedLevel(kind,s.Id,bot.IsCt));
                Offer(new(kind,s.Id,JobTarget(kind,s.Id,bot.IsCt)),price.Cash,price.Energy,
                    kind==Purchase.Upgrade?40:225);
            }
            Offer(new(Purchase.Cover,s.Id,edge),250,5,320);
        }
        Offer(new(Purchase.Tower,0,Strongholds.Approach(bot.IsCt)),800,10,470);
        for(int i=0;i<grid.Length;i++)
        {
            if(grid[i].Tier==0)continue; // HQ dispatches expansion when the economy is ready.
            V target=grid[i].Point;
            V d=bot.Eye-target;
            if(d.Length>1)target+=d.Unit*88;
            Offer(new(Purchase.Grid,i,target),600,0,200);
        }
        return best;
    }
    partial void ObserveBuild(bool east,Purchase kind,int slot);
    private bool BuildAsEngineer(Bot bot,double dt)
    {
        if(bot.Role!=3||!Progression)return false;
        if(bot.Project is {} current&&(Time>bot.WorkLimit||!SiteValid(bot,current)))
        {
            StopWork(bot,Time>bot.WorkLimit?"истекло время":!bot.Enemy&&!current.Directed&&!home.HQ.Engineers?"стройка отключена":
                !bot.Enemy&&!home.Funds.Permits(current.Kind)?"лимит штаба":!bot.Enemy&&(bot.Priority.HasValue||!current.Directed&&rally!=null)?
                "новый приказ":current.Kind==Purchase.Grid&&!Intel(grid[current.Slot].Point,bot.IsCt)?"потерян обзор узла":
                current.Kind is not (Purchase.Grid or Purchase.Tower)&&sectors[current.Slot].Contested?"сектор оспаривается":"площадка изменилась");
        }
        if(bot.Project==null&&Time>=bot.WorkAfter)
        {
            bot.WorkAfter=Time+4;
            if(PlanWork(bot) is {} task)StartJob(bot,task);
        }
        if(bot.Project is not {} work)return false;
        V offset=work.Site-bot.Eye;
        var target=JobTarget(work.Kind,work.Slot,bot.IsCt);
        bool inFootprint=work.Kind switch
        {
            Purchase.Flag=>Scene.OverTower(bot.Eye,target),
            Purchase.Grid=>Across(bot.Eye,target)<68,
            Purchase.Bunker or Purchase.Upgrade=>Across(bot.Eye,target)<100,
            Purchase.Cover=>Math.Abs(bot.Eye.X-target.X)<34&&Math.Abs(bot.Eye.Y-target.Y)<86,
            _=>false
        };
        if(inFootprint||offset.Length>65||scene.Trace(bot.Eye,work.Site)<.995)
        {bot.WorkTime=0;return false;}
        if(bot.HitUntil>Time)
        {
            if(bot.WorkTime>0)WorkEvent(bot,work,"монтаж прерван попаданием");
            bot.WorkTime=0;return false;
        }
        if(bot.WorkTime==0)WorkEvent(bot,work,"начат монтаж");
        bot.Heading=Math.Atan2(target.X-bot.Eye.X,target.Y-bot.Eye.Y);bot.Speed=0;bot.WorkTime+=dt;
        if(bot.WorkTime<AssemblyTime)return true;
        bool local=!bot.Enemy;var b=BaseFor(bot.IsCt);
        int n=work.Slot;V prev=cursor;
        int balance=local?TeamCredits:enemyCredits;
        planning=true;payingProject=work;
        bool blocked=false;
        try
        {
            if(work.Kind==Purchase.Tower)BuildDefense(local,bot.Id);
            else if(work.Kind==Purchase.Grid){cursor=grid[n].Point;BuildGrid(local,true,bot.Id);}
            else if(work.Kind==Purchase.Upgrade)UpgradeOutpost(n,local,bot.Id);
            else if(work.Kind==Purchase.Cover||work.Kind==Purchase.Bunker)
            {cursor=sectors[n].Center;BuildShelter(work.Kind==Purchase.Cover?1:0,local,bot.Id);}
            else if(!(blocked=!FoundationClear(n))&&Pay(b,Purchase.Flag,800,15,item:n,worker:bot.Id))
                TowerState(n,true);
        }
        finally{payingProject=null;planning=false;cursor=prev;}
        if((local?TeamCredits:enemyCredits)==balance)
        {
            var price=WorkSpecs.Price(work.Kind,work.Level);
            StopWork(bot,blocked?"площадка занята":balance<price.Cash||b.Power<price.Energy?"не хватает ресурсов":
                !WithinLimits(b,work.Kind,price.Cash,price.Energy)?"резерв штаба":"нет места для постройки");
            return true;
        }
        ObserveBuild(bot.IsCt,work.Kind,n);
        WorkEvent(bot,work,"завершено");
        bot.Project=null;bot.WorkTime=0;bot.WorkAfter=Time+6;bot.DecideAt=0;
        if(local&&work.Directed)
        {
            string label="#"+bot.Id+"   /   "+WorkSpecs.Title(work.Kind,n,work.Level,Language,bot.IsCt);
            Show("Готово   "+label,"Completed   "+label);Cue(Sound.Order);
        }
        return true;
    }
}
