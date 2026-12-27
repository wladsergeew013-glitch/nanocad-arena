namespace CadDustLab;

public sealed partial class Combat
{
    private static void CheckOutpost(Scene scene,bool east,bool local)
    {
        void Check(bool ok,string part)
        {
            if(!ok)throw new InvalidOperationException($"Fort / {(scene.Arena.Snow?"Winter":"Port")} / {(east?"E":"W")} local={local} / {part}");
        }
        var g=new Combat(scene,true,new CombatPreferences(9,1,4,10,east==local?Team.CT:Team.T,UiLanguage.English,false),16044);
        var player=new Player(scene);
        g.RestartRound(player,true);
        g.Time=g.freezeEnds+1;
        g.Health=0;
        var worker=g.Bots.First(b=>b.IsCt==east&&b.Role==3);
        var team=g.BaseFor(east);
        var other=g.BaseFor(!east);
        int Cash()=>local?g.TeamCredits:g.enemyCredits;
        int id=east?6:5;
        int side=east?-1:1;
        foreach(var b in g.Bots)b.Eye=Strongholds.Rear(b.IsCt);
        g.ResetSectors();
        g.sectors[id]=new(id,side,side,false);
        g.TowerState(id,true);
        worker.Eye=Pad(id)+new V(148,0,64.03);
        var saved=g.Time;
        var center=Sector.Control;
        g.Time=g.freezeEnds+700;
        g.sectors[center]=new(center,side,side,false);
        Check(g.JoiningAssault(worker)&&g.PlanWork(worker)==null,"no new detour while the gate is open to assault");
        var direct=g.NewSite(worker,Purchase.Bunker,center,true);
        Check(direct!=null&&g.SiteValid(worker,direct)&&!g.SiteValid(worker,direct with {Directed=false}),"manual relay fortification");
        var inProgress=g.NewSite(worker,Purchase.Bunker,id,false);
        Check(inProgress!=null&&g.SiteValid(worker,inProgress),"existing job survives relay capture");
        worker.Project=inProgress;
        Check(!g.JoiningAssault(worker)&&g.SiteValid(worker,inProgress!),"no interruption of assembly");
        var helper=g.Bots.First(b=>b.IsCt==east&&b!=worker);
        Check(!g.AutoPost(helper,id),"no duplicate bunker assignment");
        worker.Project=null;
        g.sectors[center]=new(center,0,0,false);
        Check(!g.JoiningAssault(worker)&&g.PlanWork(worker)?.Kind==Purchase.Bunker,"resume work after losing relay");
        g.Time=saved;
        if(local)
        {
            team.Funds.Cash=Cash();
            Check(g.PlanWork(worker)?.Kind==Purchase.Bunker,"metal-only bunker leaves reserved influence intact");
            team.Funds.Cash=0;
            team.Funds.Blocked=1<<(int)Purchase.Tower;
            Check(g.PlanWork(worker)==null,"HQ veto");
            team.Funds.Blocked=0;
        }
        int before=Cash();
        double energy=team.Power,untouched=other.Power;
        void WorkOn(Purchase kind,bool interrupt=false)
        {
            var job=g.PlanWork(worker);
            Check(job?.Kind==kind&&job.Slot==id,$"expected {kind}, got {job}");
            g.StartJob(worker,job!);
            worker.Eye=job!.Site;
            int current=Cash();
            for(int i=0;i<20;i++){g.Time+=.08;g.BuildAsEngineer(worker,.08);}
            Check(worker.WorkTime>0&&Cash()==current,"montage must take time");
            if(interrupt)g.sectors[id]=g.sectors[id] with{Contested=true};
            for(int i=0;i<130&&worker.Project!=null;i++){g.Time+=.08;g.BuildAsEngineer(worker,.08);}
            Check(worker.Project==null,"project closed");
            if(interrupt)
            {
                Check(Cash()==current&&(g.improved&(1<<id))==0,"interrupted upgrade");
                g.sectors[id]=g.sectors[id] with{Contested=false};
            }
        }
        int metal=team.HQ.Metal;
        WorkOn(Purchase.Bunker);
        Check(g.endurance[id]==520&&before==Cash()&&energy==team.Power&&metal-team.HQ.Metal==52,"bunker payment");
        var passenger=g.Bots.First(b=>b.IsCt==east&&b!=worker);
        var shelter=Pad(id)+new V(0,0,64.03);
        var origin=passenger.Eye;
        Check(scene.CanOccupy(shelter)&&g.Fortified(shelter),"walkable bunker is not a through route");
        foreach(int flank in new[]{-1,1})
        {
            passenger.Eye=shelter+new V(21*side,24*flank,0);
            passenger.Goal=shelter+new V(194*side,105*flank,0);
            bool door=false;
            for(int i=0;i<180&&Across(passenger.Eye,passenger.Goal)>14;i++)
            {
                var heading=(passenger.Goal-passenger.Eye) with{Z=0};
                g.WalkBot(passenger,player,.025,heading.Unit,146);
                var relative=passenger.Eye-shelter;
                if(relative.X*side< -60&&Math.Abs(relative.Y)<12)door=true;
                Check(scene.CanOccupy(passenger.Eye),"physical bunker walls");
            }
            Check(door&&(passenger.Eye.X-shelter.X)*side>105,"exit via rear and skirt bunker "+passenger.Eye+" / "+shelter);
        }
        passenger.Eye=origin;
        WorkOn(Purchase.Upgrade,true);
        WorkOn(Purchase.Upgrade);
        Check(g.endurance[id]==690&&before-Cash()==550&&energy-team.Power==10&&metal-team.HQ.Metal==92,"upgrade payment");
        Check(other.Power==untouched&&other.Funds.Entries.Count==0&&team.Funds.Entries.Count==2&&
            team.Funds.Entries.All(p=>p.Worker==worker.Id&&p.Staff),"wrong team or missing worker");
        Check(scene.Shelters.Where(w=>w.Slot==id).All(w=>w.Side==side),"mixed owners");
        var patient=g.Bots.First(b=>b.IsCt==east&&b!=worker);
        var enemy=g.Bots.First(b=>b.IsCt!=east);
        patient.Health=enemy.Health=40;
        patient.Eye=Pad(id)+new V(96,0,64);
        enemy.Eye=Pad(id)+new V(150,0,64);
        var second=new Base(team.HQ){Unit=2,Position=Pad(id)+new V(-170,0,64),Hull=50};
        if(!east)
        {
            second.Position=Pad(id)+new V(105,0,64);
            g.OutpostTick(player);
            Check(enemy.Health==40,"turret shooting through a tank");
            g.Time+=.6;
            second.Position=Pad(id)+new V(-170,0,64);
        }
        var previousTips=g.sentryTips;
        var walls=scene.Shelters;
        g.OutpostTick(player);
        Check(east?patient.Health==44&&enemy.Health==40&&second.Hull==53:
            patient.Health==40&&enemy.Health<40&&second.Hull==50,
            "post effect or owner");
        if(east)Check(g.trails.Any(t=>t.Kind==TrailKind.Service&&t.End==second.Position)&&
            g.trails.Any(t=>t.Kind==TrailKind.Service&&t.End==patient.Eye-new V(0,0,14)),"missing service links");
        if(!east)
        {
            Check(g.sentryTips[id]==SentryMuzzle(SentryPivot(id),enemy.Eye)&&
                previousTips[id]!=g.sentryTips[id]&&scene.Shelters==walls,"snapshot or turret aim");
            g.DamageFacility(id,-side,700);
            Check(g.sentryTips[id]==default&&g.improved==0,"destroyed gun still present");
        }
        g.RestartRound(player,true);
    }

    private static void CheckSites(Scene scene,bool east)
    {
        var g=new Combat(scene,true,new CombatPreferences(9,1,4,10,east?Team.CT:Team.T,UiLanguage.English,false),16044);
        g.RestartRound(new Player(scene),true);
        g.Time=g.freezeEnds+1;
        var worker=g.Squad().First(b=>b.Role==3);
        var missing=new List<string>();
        void Probe(Purchase kind,int n)
        {
            if(g.NewSite(worker,kind,n,true) is not {} work||!scene.CanOccupy(work.Site))
                missing.Add($"{kind}-{n}");
        }
        foreach(var s in g.sectors)
        {
            Probe(Purchase.Flag,s.Id);
            Probe(Purchase.Cover,s.Id);
            Probe(Purchase.Station,s.Id);
            Probe(Purchase.Embrasure,s.Id);
            Probe(Purchase.Bunker,s.Id);
            Probe(Purchase.Upgrade,s.Id);
        }
        for(int i=0;i<g.grid.Length;i++)Probe(Purchase.Grid,i);
        if(missing.Count>0)throw new InvalidOperationException($"Work sites / {(scene.Arena.Snow?"Winter":"Port")} / {(east?"E":"W")} / {string.Join(", ",missing)}");
    }
}
