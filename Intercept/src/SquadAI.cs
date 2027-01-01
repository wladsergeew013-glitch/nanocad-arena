namespace CadDustLab;
public sealed partial class Combat
{
    // Keep a slot for the life of a match. Orders and respawns must not turn
    // the last recruit into a guard or change a specialist's job when IDs move.
    private void JoinSquad(Bot member,bool opening=true)
    {
        if(!Progression)return;
        ulong occupied=0;int others=0;
        Bot? lead=null;
        foreach(var b in Bots)
        {
            if(b==member||b.IsCt!=member.IsCt||b.SquadSlot<0)continue;
            occupied|=1UL<<b.SquadSlot;others++;
            if(b.SquadSlot==0)lead=b;
        }
        int slot=0;
        while(slot<BattleSize.TeamLimit&&(occupied&(1UL<<slot))!=0)slot++;
        if(slot==BattleSize.TeamLimit)throw new InvalidOperationException("Infantry roster is full");
        member.SquadSlot=slot;
        member.Commission=Troop.Line;
        member.Role=(slot%10) switch{1 or 5=>2,2 or 8=>3,3 or 7=>1,_=>0};
        bool scout=others>=3;
#if STRATEGY_LAB
        if(trialKeepGunner&&member.IsCt)scout=others>=4;
#endif
        member.ScoutFrame=(slot==0||slot>=10&&slot%10==0)&&scout;
        if(opening&&lead!=null)lead.ScoutFrame=scout;
    }

    private void AssignTask(Bot bot)
    {
        LeaveRecovery(bot);
        if(Demolition)return;
        int index=Math.Max(0,bot.SquadSlot);
        bot.Escort=bot.Covering=bot.ApproachSite=-1;
        StopWork(bot,"смена роли");bot.WorkTime=0;bot.WorkAfter=Time+5;
        bot.Lane=(index+bot.Deaths+(bot.IsCt?2:0))%4;
        bot.Watch=-1;bot.StableSince=-1;bot.Claim=-1;bot.Stage=0;bot.DecideAt=0;bot.LastSeen=-100;bot.Goal=bot.Eye;
        bot.Path.Clear();bot.Waypoint=0;bot.RepathAt=0;bot.Avoid.Clear();
        Decide(bot);
    }
    private bool Siege(Bot b)=>Progression&&!Assaulting(b)&&!b.FallingBack&&Time-freezeEnds>690&&b.Role is not (1 or 2)&&b.Project==null&&
        (!LargeBattle||Column(b.SquadSlot) is 0 or 3 or 7)&&
        b.Id!=builder&&(b.Enemy||!b.Priority.HasValue&&RallyFor(b)==null);
    private void Decide(Bot b)
    {
        b.DecideAt=Time+.5+(LargeBattle?.005*(b.Id*13%59):.07*(b.Id%4));
        var ours=BaseFor(b.IsCt);
        int sign=b.IsCt?-1:1;
        V anchor=Strongholds.Approach(b.IsCt),opposite=Strongholds.Approach(!b.IsCt);
        double along=(b.Eye.X-864)*sign;
        V target;
        b.Watch=-1;
        if(b.Claim>=0&&sectors[b.Claim].Owner==sign)b.Claim=-1;
        if(b.Id==builder&&buildSite is {} construction)
            target=construction;
        else if(!b.Enemy&&b.Priority is {} personal)
        {
            target=personal;
            if(b.Tasks.Count>0)b.Watch=b.Tasks[0].Window;
        }
        else if(b.Project is {Directed:true} ordered)target=ordered.Site;
        else if(RallyFor(b) is {} mark)
            target=!b.Pilot&&YardNearOrder(mark) is >=0 and var yard?YardPost(yard,b.Id%8,8):
                mark+new V(Math.Sin(b.Id*2.39),Math.Cos(b.Id*2.39),0)*(holdRally?77:42);
        else if(b.Project is {} task)target=task.Site;
#if STRATEGY_LAB
        else if(trialGateRelief&&RelieveGuard(b))
            target=sectors[Strongholds.Gate(b.IsCt)].Center;
#endif
        else if(AutoSupport(b))target=EscortGoal(b);
        else if(Assaulting(b)||SplitFront&&!Siege(b))target=FrontGoal(b);
        // Resolve an open objective before taking a job at a distant factory.
        // Leave the guard on duty and keep engineers working on assigned sites.
        else if(Strongholds.Open(sectors,!b.IsCt)&&(b.Role==0||b.Role!=1&&along>825))
            target=AssaultLane(!b.IsCt,b.Id);
        else if(Siege(b))
        {
            // Commit the mobile squad together. Personal orders, the rear guard and jobs take precedence.
            var gate=sectors[Strongholds.Objective(sectors,b.IsCt)];
            target=Strongholds.Open(sectors,!b.IsCt)?opposite:gate.Center+new V(0,(b.Id%3-1)*40,0);
        }
        else if(RaidIndustry(b) is {} raid)target=raid;
        else if(HomeDuty(b))
            target=sectors[Strongholds.Gate(b.IsCt)].Center;
        else if(GuardHouse(b) is {} watch)
            target=watch;
        else if(b.Role==0&&along>=-90&&!Strongholds.Open(sectors,!b.IsCt))
            target=sectors[Strongholds.Objective(sectors,b.IsCt)].Center+new V(0,(b.Id%3-1)*65,0);
        else if(b.Claim>=0)
            target=sectors[b.Claim].Center+new V(0,(b.Id%3-1)*47,0);
        else if(b.Role==0&&RaidGoal(b) is {} structure)
            target=structure;
        else if(b.Role==1||ours.AlertUntil>Time&&b.Role==2&&along<0)
        {
            // Patrol a pair of different positions and return to the base on alarm.
            V pos=anchor+new V(sign*305,Math.Sin(Time*.2+b.Id)>0?340:-340,0);
            target=ours.AlertUntil>Time?anchor:pos;
        }
        else if(!b.IsCt&&factory is {} plant&&(b.Eye-plant).Length<810&&
                (b.Role==2||scene.Trace(b.Eye,plant)>.999))
            target=plant;
        else if(b.Role!=1&&SelectSector(b) is {} site&&(b.Role==2||(site-b.Eye).Length<355))target=site;
        else
        {
            // Use intermediate goals so a shortest path never merges all squads at mid.
            if(along>=-885)b.Stage=Math.Max(b.Stage,1);
            if(along>=-90)b.Stage=Math.Max(b.Stage,2);
            if(along>=975)b.Stage=3;
            double lane=b.Lane switch{0=>-475,1=>336,2=>1008,_=>1815};
            double offset=32*(b.Id%3-1);
            target=b.Stage switch{
                0=>new V(864-sign*758,lane+offset,64),
                1=>new V(864+sign*115,lane+offset,64),
                2=>new V(864+sign*1195,lane+offset,64),
                _=>opposite+new V(-sign*74,offset*4,0)};
            if(Time-b.LastSeen<1.6&&b.TargetId==0&&(b.LastKnown-b.Eye).Length<390)target=b.LastKnown;
        }
        if(Scout(b)&&Strongholds.Open(sectors,false)&&b.Priority==null&&(b.Enemy||RallyFor(b)==null)&&
            Across(target,opposite)<170)target=Strongholds.Core(false)+new V(111,0,64.03);
        target=FlagApproach(b,target);
        if((target-b.Goal).Length<(AutoSupport(b)?42:10))return;
        b.Goal=target;b.RepathAt=0;b.Avoid.Clear();b.Path.Clear();b.Waypoint=0;
    }
    private V? RaidGoal(Bot b)
    {
        V? goal=null;double nearest=double.MaxValue;
        foreach(var s in sectors)
        {
            if(s.Hull<=0||(s.Owner<0)==b.IsCt)continue;
            double distance=(s.Center-b.Eye).Length;
            if(distance<nearest){nearest=distance;goal=s.Center;}
        }
        if(!b.IsCt&&factory is {} plant&&(b.Eye-plant).Length<nearest)goal=plant;
        if(b.IsCt)foreach(var p in posts)if(p.Hull>0&&(b.Eye-p.Position).Length<nearest){nearest=(b.Eye-p.Position).Length;goal=p.Position;}
        return goal;
    }
    private V? SelectSector(Bot b)
    {
        double best=double.MaxValue;V? result=null;
        foreach(var s in sectors)
        {
            if(s.Owner==(b.IsCt?-1:1)&&!s.Contested)continue;
            double cost=(s.Center-b.Eye).Length;
            if(s.Id==Sector.Control&&b.Role==2)cost*=1.6;
            if(s.Contested)cost*=.66;
            if(s.Id==1+(b.Id/4)%2)cost*=.72;
            // Prefer a free flank. A second pair can still reinforce under fire.
            if(Sector.IncomePoint(s.Id)&&!s.Contested&&!s.Contains(b.Eye))
                foreach(var ally in Bots)
                    if(ally!=b&&ally.IsCt==b.IsCt&&ally.Alive&&!ally.FallingBack&&ally.Project==null&&
                        (s.Contains(ally.Goal)||ally.Covering==s.Id))cost+=620;
            if(cost>=best)continue;
            best=cost;result=s.Center+new V(0,(b.Id%3-1)*48,0);
        }
        return result;
    }
    private bool SecureFlag(Bot b)
    {
        if(Demolition||builder==b.Id)return false;
        foreach(var s in sectors)
            if(s.Contains(b.Goal)&&!s.Contains(b.Eye)&&(s.Center-b.Eye).Length<440&&
                (s.Owner!=(b.IsCt?-1:1)||s.Contested))return true;
        return false;
    }
    // At full capture a late arrival may be squeezed between the squad and
    // the commander. Step out towards the open road when a teammate is
    // already holding the pad. A lone capturer must stay inside the circle.
    private bool ClearExtractorSite(Bot b,Player player,double dt)
    {
        for(int i=0;i<yards.Length;i++)
        {
            if(!yards[i].Waiting)continue;
            var yard=yards[i];
            if((yard.Lift<0)!=b.IsCt||!yard.Housing.Overlaps(b.Eye,false))continue;
            bool held=(Side<0)==b.IsCt&&!Dead&&!Driving&&!landingPlayer&&
                !yard.Housing.Overlaps(player.Eye,player.Crouched)&&InYard(player.Eye,yard);
            if(!held)
                foreach(var mate in Bots)
                    if(mate!=b&&mate.Alive&&mate.IsCt==b.IsCt&&!yard.Housing.Overlaps(mate.Eye,false)&&InYard(mate.Eye,yard))
                    {held=true;break;}
            // A second squad arriving diagonally can seal the straight exit.
            V exit=new(held?1:-1,0,0);
            bool Open(V d)=>!BodyBlocked(b,b.Eye+d*4)&&!BodyBlocked(b,b.Eye+d*12);
            if(!Open(exit))
            {
                var side=new V(0,b.Eye.Y<yard.Point.Y?-1:1,0);
                if(Open(exit+side))exit+=side;
                else if(Open(exit-side))exit-=side;
                else if(Open(side))exit=side;
                else if(Open(side*(-1)))exit=side*(-1);
            }
            WalkBot(b,player,dt,exit.Unit,185);
            return true;
        }
        return false;
    }

    // Ordinary move orders allow stopping 64 units early. At a metal yard
    // that can leave a guard outside the circle or inside the future housing.
    private bool YardArrival(Bot b)
    {
        if(!Progression||b.Enemy||b.Pilot||b.Project!=null)return true;
        int id=b.Priority.HasValue?(b.Tasks.Count>0?b.Tasks[0].Yard:-1):
            RallyFor(b) is {} mark?YardNearOrder(mark):-1;
        if(id<0)return true;
        var yard=yards[id];
        return !yard.Housing.Overlaps(b.Eye,false)&&(yard.Owner==Side||Across(b.Eye,yard.Point)<=YardRadius);
    }
    private bool AtGoal(Bot b)=>Demolition?(b.Goal-b.Eye).Length<42:
        b.FallingBack?b.Resting:
        (b.Goal-b.Eye).Length<(Scout(b)&&b.Covering<0&&(Across(b.Goal,Strongholds.Core(false))<170||
            scene.TowerMask!=0&&sectors.Any(s=>s.Hull>0&&s.Owner>0&&s.Contains(b.Goal)))?23:b.Watch>=0?21:b.Project!=null?18:builder==b.Id?58:!b.Enemy&&b.Tasks.Count>0&&b.Tasks[0].Node>=0?30:64)&&YardArrival(b);
}
