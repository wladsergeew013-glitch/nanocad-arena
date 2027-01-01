namespace CadDustLab;
public sealed partial class Combat
{
    private const double AssemblyTime=8;
    internal sealed record Work(Purchase Kind,int Slot,V Site,bool Directed=false,int Level=0)
    {
        public bool Campus=>Kind is Purchase.Lab or Purchase.Works;
        public double Duration=>Kind switch
        {
            Purchase.Reclaim=>3.2,Purchase.Cover=>4,Purchase.Grid=>6,Purchase.Station=>6,
            Purchase.Bunker or Purchase.Tower=>10,Purchase.Upgrade or Purchase.Embrasure=>7,_=>AssemblyTime
        };
    }
    private Work? payingProject;
    // The foundation belongs to a faction and site, not to the worker.
    // Machines and Dominion can never inherit each other's partially built structures.
    private readonly Dictionary<(bool East,Purchase Kind,int Id),(int Level,double Built)> construction=new();
    // One cooldown per faction and fixed foundation, shared by every
    // automatic crew. Player orders can still place a cleared pad at once.
    private readonly Dictionary<(bool East,Purchase Kind,int Id),(double Until,int Delay)> blockedProjects=new();
    private bool WaitingForSite(bool east,Work job)=>!job.Directed&&
        blockedProjects.TryGetValue((east,job.Kind,job.Slot),out var lockout)&&lockout.Until>Time;
    private void DelaySite(bool east,Work job)
    {
        if(job.Kind is not (Purchase.Cover or Purchase.Bunker or Purchase.Station or Purchase.Embrasure or Purchase.Flag or Purchase.Grid))return;
        var key=(east,job.Kind,job.Slot);
        int delay=blockedProjects.TryGetValue(key,out var last)&&Time-last.Until<65?Math.Min(last.Delay*2,60):12;
        blockedProjects[key]=(Time+delay,delay);
    }
    private double ProgressAt(bool east,Work job)=>construction.TryGetValue((east,job.Kind,job.Slot),out var saved)&&
        saved.Level==job.Level?saved.Built:0;
    private double AssembleSite(bool east,Work job,double dt)
    {
        double before=ProgressAt(east,job);
        if(before==0&&dt>0)ClearRuins(StructureSite.Key(job.Kind,job.Slot,east),job.Site);
        double seconds=Math.Min(job.Duration,before+dt);
        WorkSound(JobTarget(job.Kind,job.Slot,east),before,seconds,job.Duration);
        construction[(east,job.Kind,job.Slot)]=(job.Level,seconds);
        return seconds;
    }
    private (int Cash,int Energy,int Metal) MaterialsHeld()
    {
        int credits=0,power=0,metal=0;
        foreach(var b in Bots)
        {
            if(b.Enemy||!b.Alive||b.Project is not {Directed:true} w||w.Campus||ReferenceEquals(w,payingProject))continue;
            var spec=WorkSpecs.Price(w.Kind,w.Level);
            credits+=spec.Cash;power+=spec.Energy;metal+=WorkSpecs.Metal(w.Kind);
        }
        return (credits,power,metal);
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
        if(bot.Alive&&!bot.Enemy&&bot.FallingBack)
            return bot.Resting?(bot.IsCt?L("Ремонт","Repairing"):L("Лечение","Healing")):L("Отход","Retreat");
        if(bot.Alive&&!bot.Enemy&&bot.Helping>=0)
            return (bot.IsCt?L("Мех. ","Mech. "):L("Мед. ","Med. "))+(bot.Helping==0?L("к вам","to you"):"#"+bot.Helping);
        if(Scout(bot))return L("Призма","Prism");
        if(bot.Pilot)return L("Пилот","Pilot");
        if(!bot.Enemy&&RepairOf(bot) is {} vehicle)
            return (vehicle.Service!.Point!=null?L("Ремонт #","Repair #"):L("К машине #","To vehicle #"))+vehicle.VehicleId;
        if(bot.Alive&&!bot.Enemy&&bot.Id==builder)return L("Инж. завод","Eng. factory");
        if(bot.Alive&&!bot.Enemy&&bot.Project is {} job)
        {
            string target=job.Kind switch {
                Purchase.Reclaim=>job.Slot<0?"M"+(-job.Slot):L("разбор","salvage"),
                Purchase.Lab=>L("лаборатория","lab"),Purchase.Works=>L("завод","factory"),
                Purchase.Grid=>"E"+(job.Slot+1),Purchase.Tower=>L("база","HQ"),
                Purchase.Bunker=>L("бунк. ","bunk. ")+(char)('A'+job.Slot),
                Purchase.Upgrade=>L("мод. ","mod. ")+(char)('A'+job.Slot),
                Purchase.Station=>L("снаб. ","aid ")+(char)('A'+job.Slot),
                Purchase.Embrasure=>L("огонь ","gun ")+(char)('A'+job.Slot),
                Purchase.Cover=>L("укр. ","cover ")+(char)('A'+job.Slot),_=>L("пост ","post ")+(char)('A'+job.Slot)};
            return L("Инж. ","Eng. ")+target;
        }
        if(Demolition)return FoundryJob(bot);
        if(Progression&&!bot.Alive&&!bot.Taken&&bot.DeadAt>=0&&Time>=bot.DeadAt+bot.WaveDelay)
            return L("Ждёт штаб","Pending HQ");
        return Army.Name(Deployed(bot),bot.IsCt,Language);
    }
    private bool OnSite(Bot bot)=>bot.Alive&&(bot.Id==builder&&AssemblingPlant||bot.WorkTime>0&&bot.Project!=null);
    private int WorkProgress(Bot bot,bool world=false)
    {
        if(bot.Enemy&&!world||!bot.Alive)return -1;
        if(RepairOf(bot) is {} vehicle)return 100*vehicle.Hull/HullCapacity(vehicle.Unit);
        if(bot.Project is {Campus:true})
        {
            var h=BaseFor(bot.IsCt).HQ;
            return (int)(100*h.Built/h.Duration);
        }
        if(bot.Id==builder)return Math.Clamp((int)(100*building/PlantSeconds),0,99);
        if(bot.Project is {Kind:Purchase.Reclaim,Slot:<0} site)
        {
            double progress=yards[-site.Slot-1].Lift*(bot.IsCt?-1:1);
            return bot.WorkTime==0?0:Math.Clamp((int)(100*progress),1,100);
        }
        if(bot.Project is not {} work)return -1;
        double built=work.Kind==Purchase.Reclaim?bot.WorkTime:ProgressAt(bot.IsCt,work);
        return Math.Clamp((int)(built*100/work.Duration),0,99);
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
        if(work.Campus)
        {
            var h=BaseFor(bot.IsCt).HQ;
            if(h.Builder==bot.Id)h.Builder=0;
            return;
        }
        if(!bot.Enemy&&work.Directed)
            Show("Инженер #"+bot.Id+"   /   "+reason+". Ресурсы сохранены","Engineer #"+bot.Id+"   /   Interrupted. No charge");
    }
    private void StartJob(Bot b,Work work)
    {
        if(work.Directed)LeaveRecovery(b);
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
        if(kind==Purchase.Reclaim)return SalvageJob(b,slot,ordered);
        if(kind==Purchase.Tower)return new(kind,slot,Strongholds.Core(b.IsCt)+new V(b.IsCt?-125:125,0,64.03),ordered,targetLevel);
        V center=JobTarget(kind,slot,b.IsCt);
        double radius=kind switch{Purchase.Lab=>147,Purchase.Works=>181,Purchase.Bunker or Purchase.Upgrade=>148,Purchase.Flag=>136,Purchase.Grid=>115,_=>106};
        double baseAngle=Math.Atan2(b.Eye.Y-center.Y,b.Eye.X-center.X);
        for(int i=0;i<12;i++)
        {
            double angle=baseAngle+((i+1)/2)*(i%2==1?-1:1)*Math.PI/6;
            V spot=center+new V(Math.Cos(angle),Math.Sin(angle),0)*radius;
            if(!scene.TryGroundAt(spot,out var floor)||!scene.CanOccupy(floor)||Math.Abs(floor.Z-center.Z)>46)continue;
            if((kind is Purchase.Cover or Purchase.Embrasure)&&Math.Abs(floor.X-center.X)<42)continue;
            if(kind is not (Purchase.Upgrade or Purchase.Lab or Purchase.Works)&&scene.Trace(floor,center+(floor-center).Unit*52)<.99)continue;
            return new(kind,slot,floor,ordered,targetLevel);
        }
        return null;
    }
    private bool SiteValid(Bot bot,Work work)
    {
        int side=bot.IsCt?-1:1;
        var b=BaseFor(bot.IsCt);
        if(work.Campus)return bot.Alive&&bot.Role==3&&bot.Priority==null&&bot!=seat&&bot.Id!=builder&&
            b.HQ.Builder==bot.Id&&b.HQ.Expansion==work.Kind&&Time>=damagedUntil[work.Slot]&&!EnRoute(bot);
        if(!bot.Alive||bot.Id==builder||bot.Priority.HasValue&&!bot.Enemy||bot==seat||EnRoute(bot)||
           !work.Directed&&!bot.Enemy&&(!b.HQ.Engineers||RallyFor(bot)!=null)||!bot.Enemy&&!b.Funds.Permits(work.Kind))return false;
        int n=work.Slot;
        if(WaitingForSite(bot.IsCt,work)||!bot.Enemy&&!work.Directed&&SiteReserved(work.Kind,n))return false;
        if(work.Level>0&&ExpectedLevel(work.Kind,n,bot.IsCt)!=work.Level)return false;
        if(work.Kind==Purchase.Tower)
            return Time>=b.Rebuild&&b.TowerTier<1+Math.Min(2,Tech.Level(b.Mask,0));
        if(work.Kind==Purchase.Grid)
            return Time>=damagedUntil[Sector.GridStart+n]&&(grid[n].Tier==0?Intel(grid[n].Point,bot.IsCt):
                grid[n].Owner==side&&grid[n].Tier<3&&grid[n].Tier<b.Research);
        if(work.Kind!=Purchase.Reclaim&&(sectors[n].Owner!=side||sectors[n].Contested))return false;
        if(!work.Directed)
            foreach(var peer in Bots)
                if(peer!=bot&&peer.Alive&&peer.IsCt==bot.IsCt&&peer.Project is {} job&&
                    job.Kind==work.Kind&&job.Slot==n)return false;
        return work.Kind switch
        {
            Purchase.Reclaim=>CanSalvage(n,side),
            Purchase.Flag=>sectors[n].Hull==0&&sectors[n].Rebuild<=Time,
            Purchase.Bunker=>endurance[n]==0&&damagedUntil[n]<=Time&&(work.Directed||AutoPost(bot,n)),
            Purchase.Upgrade=>endurance[n]>0&&(improved&(1<<n))==0&&scene.Shelters.Any(w=>w.Slot==n&&w.Side==side)&&
                (work.Directed||Sector.IncomePoint(n)&&sectors[n].Hull>0),
            Purchase.Cover=>endurance[n+Sector.Count]==0&&damagedUntil[n+Sector.Count]<=Time,
            Purchase.Station=>endurance[n+Sector.StationStart]==0&&damagedUntil[n+Sector.StationStart]<=Time,
            Purchase.Embrasure=>HasWall(n+Sector.Count,side)&&(improved&(1<<(n+Sector.Count)))==0,
            _=>false
        };
    }
    // Holding E signals that the engineering reserve can join a late push.
    // It never locks the gate or blocks capture by infantry already there.
    private bool JoiningAssault(Bot bot)=>Siege(bot)&&
        (sectors[Sector.Control].Owner==(bot.IsCt?-1:1)||Strongholds.Open(sectors,!bot.IsCt));
    private bool AutoPost(Bot bot,int slot)
    {
        if(!Sector.IncomePoint(slot)||sectors[slot].Hull<=0)return false;
        foreach(var other in Bots)
            if(other!=bot&&other.IsCt==bot.IsCt&&other.Alive&&other.Project is {Kind:Purchase.Bunker} work&&work.Slot==slot)return false;
        return true;
    }
    // Every neutral site is assigned to an engineer, including the first one.
    private void DispatchCoreDefense(bool east)
    {
        foreach(var b in Bots)
        {
            if(b.IsCt!=east||b.Role!=3||RallyFor(b)!=null||!b.Alive||NeedsRecovery(b)||b.Project!=null||b==seat||
               b.Id==builder||EnRoute(b)||b.Priority.HasValue||!b.Enemy&&!home.HQ.Engineers)continue;
            if(NewSite(b,Purchase.Tower,0,false) is not {} work)continue;
            StartJob(b,work);return;
        }
    }
    private void ExpandGrid(bool local)
    {
        bool east=local?Side<0:Side>0;
        if(local&&(!home.HQ.Engineers||!WithinLimits(home,Purchase.Grid,600)))return;
        Bot? worker=null;
        foreach(var b in Bots)
        {
            if(b.IsCt!=east||b.Role!=3||RallyFor(b)!=null)continue;
            if(!b.Alive||NeedsRecovery(b)||b.Project!=null||b==seat||b.Id==builder||EnRoute(b)||local&&b.Priority.HasValue||JoiningAssault(b)&&BaseFor(east).Generator!=0)continue;
            worker=b;break;
        }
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
        Work? best=null;double rank=double.PositiveInfinity;
        void Offer(Work job,int cost,int power,double penalty)
        {
            if(cost>0&&spare<cost||power>0&&b.Power-power<powerReserve||!SiteValid(bot,job)||!WithinLimits(b,job.Kind,cost,power))return;
            double distance=Across(bot.Eye,job.Site)+penalty;
            // A blocked pad must not prevent a different reachable job.
            if(distance<rank&&NewSite(bot,job.Kind,job.Slot,false) is {} site){best=site;rank=distance;}
        }
        // Clear captured pads first. Prefer nearby, visible wrecks to a
        // long round trip. No knowledge of unseen hulls or an opponent's queue.
        bool low=b.HQ.Metal<68;
        foreach(var hull in salvage)
            if(hull.Age>=CoolHull&&Across(hull.Point,bot.Eye)<(low?1180:680)&&Intel(hull.Point,bot.IsCt))
                Offer(new(Purchase.Reclaim,hull.Key,hull.Point),0,0,low?-580:-140);
        for(int i=0;i<yards.Length;i++)
            if(low||b.HQ.Metal<112&&Across(yards[i].Point,bot.Eye)<850)
                Offer(new(Purchase.Reclaim,-1-i,yards[i].Point),0,0,low?-310:155);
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
            if(s.Owner!=(bot.IsCt?-1:1)||s.Contested)continue;
            for(int j=0;j<3;j++)
            {
                int k=Sector.Slot(s.Id,j);
                if(HasWall(k,bot.IsCt?1:-1))Offer(new(Purchase.Reclaim,k,RecoverySpot(k)),0,0,-485);
            }
            // A forward relay becomes a foothold for the next attack. Build
            // only on held ground. Stabilise injured squads before upgrading.
            bool front=s.Id==Sector.Control||s.Id==Strongholds.Gate(!bot.IsCt);
            bool need=false;
            foreach(var peer in Bots)
                if(peer.IsCt==bot.IsCt&&peer.Alive&&Across(peer.Eye,s.Center)<730&&
                   (peer.Health<=RatedHealth(peer,50)||!Scout(peer)&&peer.ReserveAmmo<=0)){need=true;break;}
            void OfferAt(Purchase kind,int delay)
            {
                var price=WorkSpecs.Price(kind,1);
                Offer(new(kind,s.Id,JobTarget(kind,s.Id,bot.IsCt)),price.Cash,price.Energy,delay);
            }
            OfferAt(Purchase.Station,need?-405:front?90:305);
            OfferAt(Purchase.Cover,front?50:360);
            OfferAt(Purchase.Embrasure,front?-30:260);
        }
        if(b.Tower>0)Offer(new(Purchase.Tower,0,Strongholds.Approach(bot.IsCt)),800,10,470);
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
    // A low barricade can split the last few portals on the way to a
    // service post. Both ends of the route still look clear at eye height.
    // If the builder stalls at the end cap, walk around the outside edge,
    // away from the flag tower, then rejoin the original work order.
    private void BypassStationCover(Bot bot,Work work)
    {
        if(bot.StuckTime<.2&&bot.MarchTime<.6)return;
        if(!HasWall(Sector.Count+work.Slot,bot.IsCt?-1:1))return;
        var wall=Facility(work.Slot,1)+SocketHeight;
        var from=bot.Eye-wall;
        if(Math.Abs(from.X)>43||Math.Abs(from.Y) is <77 or >126||
           from.Y*(work.Site.Y-wall.Y)>=0)return;
        int outward=Math.Sign(wall.X-sectors[work.Slot].Center.X);
        V corner=wall+new V(84*outward,101*Math.Sign(from.Y),0);
        var probe=bot.Eye;
        bool Clear(V aim,out V foot)
        {
            V delta=(aim-probe) with{Z=0};
            int n=Math.Max(1,(int)Math.Ceiling(delta.Length/7));
            for(int j=0;j<n;j++)
            {
                if(!scene.TryWalk(probe,delta*(1d/n),out var next,22)||FootBlocked(probe,next))
                {foot=default;return false;}
                probe=next;
            }
            foot=probe;
            return Math.Abs(foot.Z-aim.Z)<24;
        }
        if(!Clear(corner,out var first)||!Clear(corner with{Y=2*wall.Y-corner.Y},out var second))return;
        bot.Path.Clear();bot.Path.Add(first);bot.Path.Add(second);bot.Path.Add(work.Site);
        bot.Waypoint=0;bot.StuckTime=bot.MarchTime=0;
        bot.RepathAt=Time+2.6;
    }

    private bool BuildAsEngineer(Bot bot,double dt)
    {
        if(bot.Role!=3||!Progression)return false;
        if(bot.Project is { Kind:Purchase.Reclaim,Slot:<0 } claim&&yards[-1-claim.Slot].Owner==(bot.IsCt?-1:1))
        {
            FinishWork(bot,claim);
            return false;
        }
        if(bot.Project is {} current&&(Time>bot.WorkLimit||!SiteValid(bot,current)))
        {
            StopWork(bot,Time>bot.WorkLimit?"истекло время":!bot.Enemy&&!current.Directed&&!home.HQ.Engineers?"стройка отключена":
                !bot.Enemy&&!home.Funds.Permits(current.Kind)?"лимит штаба":!bot.Enemy&&(bot.Priority.HasValue||!current.Directed&&RallyFor(bot)!=null)?
                "новый приказ":current.Kind==Purchase.Grid&&!Intel(grid[current.Slot].Point,bot.IsCt)?"потерян обзор узла":
                !current.Campus&&current.Kind is not (Purchase.Grid or Purchase.Tower or Purchase.Reclaim)&&sectors[current.Slot].Contested?"сектор оспаривается":"площадка изменилась");
        }
        if(bot.Project==null&&Time>=bot.WorkAfter&&Time>=freezeEnds+4&&BaseFor(bot.IsCt).HQ.Expansion==null)
        {
            bot.WorkAfter=Time+4;
            if(PlanWork(bot) is {} task)StartJob(bot,task);
        }
        if(bot.Project is not {} work)return false;
        V offset=work.Site-bot.Eye;
        var target=JobTarget(work.Kind,work.Slot,bot.IsCt);
        bool inFootprint=work.Kind switch
        {
            Purchase.Works=>Math.Abs(bot.Eye.X-target.X)<120&&Math.Abs(bot.Eye.Y-target.Y)<103,
            Purchase.Lab=>Math.Abs(bot.Eye.X-target.X)<90&&Math.Abs(bot.Eye.Y-target.Y)<89,
            Purchase.Flag=>Scene.OverTower(bot.Eye,target),
            Purchase.Grid=>Across(bot.Eye,target)<68,
            Purchase.Bunker or Purchase.Upgrade=>Across(bot.Eye,target)<100,
            Purchase.Cover or Purchase.Embrasure=>Math.Abs(bot.Eye.X-target.X)<34&&Math.Abs(bot.Eye.Y-target.Y)<86,
            Purchase.Station=>Across(bot.Eye,target)<62,
            _=>false
        };
        if(inFootprint||offset.Length>65||scene.Trace(bot.Eye,work.Site)<.995||
           work.Kind==Purchase.Reclaim&&!ToolReach(bot.Eye,work.Slot))
        {
            if(work.Kind==Purchase.Station)BypassStationCover(bot,work);
            bot.WorkTime=0;return false;
        }
        if(bot.HitUntil>Time)
        {
            if(bot.WorkTime>0)WorkEvent(bot,work,"монтаж прерван попаданием");
            bot.WorkTime=0;return false;
        }
        if(bot.WorkTime==0)WorkEvent(bot,work,"начат монтаж");
        bot.Heading=Math.Atan2(target.X-bot.Eye.X,target.Y-bot.Eye.Y);bot.Speed=0;
        bot.WorkTime=work.Campus||work.Kind==Purchase.Reclaim?bot.WorkTime+dt:AssembleSite(bot.IsCt,work,dt);
        if(work.Campus)
        {
            BuildCampus(BaseFor(bot.IsCt),bot,dt);
            return true;
        }
        if(work.Kind==Purchase.Reclaim)
        {
            // A yard must really change hands through infantry presence.
            if(work.Slot<0||bot.WorkTime<work.Duration)return true;
            if(Recycle(bot,work.Slot))FinishWork(bot,work);
            else StopWork(bot,"объект недоступен");
            return true;
        }
        if(bot.WorkTime<work.Duration)return true;
        CompleteProject(work,bot);
        return true;
    }
    private bool CompleteProject(Work work,Bot? bot)
    {
        bool local=bot?.Enemy!=true;var b=local?home:rival;
        int worker=bot?.Id??0;bool oldPlan=planning;
        int n=work.Slot;V prev=cursor;
        int balance=local?TeamCredits:enemyCredits;
        int metalBefore=b.HQ.Metal;
        planning=bot!=null;payingProject=work;
        bool blocked=false;
        try
        {
            if(work.Kind==Purchase.Tower)BuildDefense(local,worker);
            else if(work.Kind==Purchase.Grid){cursor=grid[n].Point;BuildGrid(local,true,worker);}
            else if(work.Kind==Purchase.Upgrade)UpgradeOutpost(n,local,worker);
            else if(work.Kind==Purchase.Embrasure)MountGunport(n,bot!);
            else if(work.Kind==Purchase.Station){cursor=sectors[n].Center;BuildShelter(2,local,worker);}
            else if(work.Kind==Purchase.Cover||work.Kind==Purchase.Bunker)
            {cursor=sectors[n].Center;BuildShelter(work.Kind==Purchase.Cover?1:0,local,worker);}
            else if(!(blocked=!FoundationClear(n))&&Pay(b,Purchase.Flag,800,15,item:n,worker:worker))
                TowerState(n,true);
        }
        finally{payingProject=null;planning=oldPlan;cursor=prev;}
        if((local?TeamCredits:enemyCredits)==balance&&b.HQ.Metal==metalBefore)
        {
            var price=WorkSpecs.Price(work.Kind,work.Level);
            if(bot!=null)
            {
                bool shortfall=balance<price.Cash||b.Power<price.Energy||b.HQ.Metal<WorkSpecs.Metal(work.Kind);
                bool reserved=!WithinLimits(b,work.Kind,price.Cash,price.Energy);
                if(blocked||!shortfall&&!reserved)DelaySite(bot.IsCt,work);
                StopWork(bot,blocked?"площадка занята":shortfall?"не хватает ресурсов":
                    reserved?"резерв штаба":"нет места для постройки");
            }
            return false;
        }
        bool east=bot?.IsCt??(Side<0);
        blockedProjects.Remove((east,work.Kind,n));
        construction.Remove((east,work.Kind,n));
        StartFacility(StructureSite.Key(work.Kind,n,east),JobTarget(work.Kind,n,east),east,work.Kind);
        ObserveBuild(east,work.Kind,n);
        if(bot!=null)FinishWork(bot,work);
        return true;
    }
    private void FinishWork(Bot bot,Work work)
    {
        WorkEvent(bot,work,"завершено");
        bot.Project=null;bot.WorkTime=0;bot.WorkAfter=Time+6;bot.DecideAt=0;
        if(!bot.Enemy&&work.Directed)
        {
            string label="#"+bot.Id+"   /   "+WorkSpecs.Title(work.Kind,work.Slot,work.Level,Language,bot.IsCt);
            Show("Готово   "+label,"Completed   "+label);Cue(Sound.Order);
        }
    }
}
