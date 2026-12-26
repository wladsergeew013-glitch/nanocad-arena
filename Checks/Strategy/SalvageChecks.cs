namespace CadDustLab;
public sealed partial class Combat
{
    private static void CheckSalvage(Scene scene,bool east)
    {
        int count=0;
        string run=(scene.Arena.Snow?"Winter":"Port")+(east?" east":" west");
        void Check(bool success,string label)
        {
            if(!success)throw new InvalidOperationException($"Metal / {run} / #{count+1} {label}");
            count++;
        }
        var g=new Combat(scene,true,new CombatPreferences(9,1,4,10,east?Team.CT:Team.T,UiLanguage.English,false),116);
        var player=new Player(scene);
        g.RestartRound(player,true);
        g.Time=g.freezeEnds+23;
        int side=g.Side;
        foreach(var b in g.Bots){b.Eye=Strongholds.Rear(b.IsCt);b.LastSeen=-100;}
        var worker=g.Squad().First(b=>b.Role==3);
        var foe=g.Bots.First(b=>b.IsCt!=east&&b.Role==3);
        Check(Kits[g.KitFor(worker,0)].Shape=="shotgun","engineer shotgun");
        g.lastEye=Strongholds.Rear(east);
        g.TeamCredits=g.enemyCredits=3400;g.home.Power=g.rival.Power=180;
        g.ResetSectors();
        g.OpenCommand();g.Command('N');g.Command('9');
        Check(BuildPanel.Hit(new V(542,253,0))=='9'&&g.delegateWork,"salvage button");
        for(int i=0;i<3;i++)
        {
            var p=g.yards[i].Point;
            Check(scene.CanOccupy(p)&&scene.TryGroundAt(p,out var floor)&&Math.Abs(p.Z-floor.Z)<8,$"M{i+1} walkable");
            g.cursor=p;
            var view=g.PreviewBuild(g.Language,out _,out int key);
            Check(view.Ready&&key==-1-i,$"select yard M{i+1} {view.State}");
            g.Command(13);worker.Eye=worker.Project!.Site;
            Check(g.BuildAsEngineer(worker,.1),"mine order");
            g.SalvageTick(2,player);
            Check(g.yards[i].Owner==0&&g.WorkProgress(worker)==50,"real-time capture");
            foe.Eye=worker.Eye;g.SalvageTick(3,player);
            Check(g.yards[i].Lift*side==.5&&g.yards[i].Disputed,"contested");
            foe.Eye=Strongholds.Rear(!east);g.SalvageTick(2,player);
            g.BuildAsEngineer(worker,.1);
            Check(worker.Project==null&&g.yards[i].Owner==side&&MetalIncome(g.yards,side)==3+(i+1)*9,"resources from held yards only");
        }
        foe.Eye=worker.Eye;
        g.SalvageTick(1,player);
        Check(MetalIncome(g.yards,side)==21,"pause mining under attack");
        worker.Eye=Strongholds.Rear(east);g.SalvageTick(4,player);
        Check(g.yards[2].Owner==0,"neutral before flip");
        g.SalvageTick(4,player);foe.Eye=Strongholds.Rear(!east);
        Check(MetalIncome(g.yards,-side)==12&&MetalIncome(g.yards,side)==21,"ownership change");
        int id=Strongholds.Gate(east),wall=id+Sector.Count;
        g.sectors[id]=new(id,-side,-side,false);g.cursor=g.sectors[id].Center;
        g.BuildShelter(1,false,foe.Id);g.MountGunport(id,foe);g.BuildShelter(2,false,foe.Id);
        Check(g.endurance[wall]==PortHull&&g.OpenStation(id,-side),"hostile defenses");
        g.sectors[id]=new(id,side,side,false);
        Check(!g.OpenStation(id,-side)&&!g.OpenStation(id,side)&&g.HasWall(wall,-side),"capture retains inert infrastructure");
        g.cursor=g.RecoverySpot(wall);
        int stock=g.home.HQ.Metal;int old=g.rival.HQ.Metal;
        void Order(int n)
        {
            g.cursor=g.RecoverySpot(n);g.Command('9');
            var view=g.PreviewBuild(g.Language,out _,out int marked);
            Check(view.Ready&&marked==n,$"mark {n} {view.State}");
            g.Command(13);
            Check(worker.Project?.Slot==n,$"assignment for {n}");
            worker.Eye=worker.Project!.Site;
        }
        Order(wall);
        Check(g.BuildAsEngineer(worker,2)&&g.HasWall(wall,-side),"at the site");
        worker.HitUntil=g.Time+1;
        Check(!g.BuildAsEngineer(worker,1.3)&&worker.WorkTime==0&&g.home.HQ.Metal==stock,"damage interrupts tool");
        g.Time+=2;g.sectors[id]=new(id,-side,-side,false);
        g.BuildAsEngineer(worker,4);
        Check(worker.Project==null&&g.HasWall(wall,-side)&&g.home.HQ.Metal==stock,"recapture abort");
        g.sectors[id]=new(id,side,side,false);
        Order(wall);int gain=g.SalvageYield(wall);
        g.BuildAsEngineer(worker,4);
        Check(gain==31&&g.home.HQ.Metal==stock+gain&&g.rival.HQ.Metal==old&&
            !g.HasWall(wall,-side)&&!g.Recycle(worker,wall)&&!scene.Shelters.Any(w=>w.Slot==wall)&&
            (g.improved&(1<<wall))==0,"one award, shutter and gun removed");
        Check(g.home.Funds.Entries[0].Metal==-31&&g.home.Funds.Entries[0].Worker==worker.Id,"income recorded");
        g.cursor=g.sectors[id].Center;worker.Eye=Strongholds.Rear(east);
        g.TeamCredits=0;g.home.Power=0;g.home.HQ.Metal=20;
        g.Command('2');g.Command(13);
        Check(g.MaterialsHeld()==(0,0,20)&&!g.Pay(g.home,Purchase.Cover,0,item:(id+1)%Sector.Count,automatic:false),"metal reserved");
        worker.Eye=worker.Project!.Site;g.BuildAsEngineer(worker,4);
        Check(g.HasWall(wall,side)&&g.home.HQ.Metal==0&&g.TeamCredits==0,"rebuild using only metal");
        g.home.Power=220;g.TeamCredits=4400;g.Command('8');
        Check(!g.PreviewBuild(g.Language,out _,out _).Ready&&!g.Pay(g.home,Purchase.Embrasure,320,6)&&g.TeamCredits==4400,"reject without metal");
        worker.Eye=g.yards[0].Point;
        g.home.Wreck=worker.Eye;g.home.LostUnit=east?4:2;g.RememberWreck(g.home);
        int wreck=g.salvage[0].Key;
        Check(!g.CanSalvage(wreck,side),"cooldown");
        g.home.Wreck=g.yards[1].Point;g.home.LostUnit=east?2:4;g.RememberWreck(g.home);g.SalvageTick(5,player);
        var snap=g.Snapshot();
        Check(snap.Wrecks.Length==2&&snap.Wrecks[0].Origin==worker.Eye&&g.salvage[0].Value==50&&g.salvage[1].Value==42,"independent tank and walker hulls");
        Order(wreck);
        var competing=g.NewSite(foe,Purchase.Reclaim,wreck,false)!;
        g.StartJob(foe,competing);foe.Eye=competing.Site;
        g.BuildAsEngineer(worker,4);g.BuildAsEngineer(foe,4);
        Check(g.home.HQ.Metal==50&&g.rival.HQ.Metal==old&&g.salvage.Count==1&&snap.Wrecks.Length==2,"no double recovery");
        g.SalvageTick(SalvageLife,player);
        Check(g.salvage.Count==0&&g.home.HQ.Metal==50,"expired metal not credited");
        Console.WriteLine($"PASS {run}, {count} metal / capture / salvage / reservation checks");
    }
}
