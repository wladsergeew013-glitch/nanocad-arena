namespace CadDustLab;
public sealed partial class Combat
{
    // A handful of controlled situations instead of an entire match. Use real
    // menus, payment, steering, collision and healing code on both maps.
    private static void CheckFieldWorks(Scene scene,bool east)
    {
        string tag=(scene.Arena.Snow?"Winter":"Port")+(east?" east":" west");
        int checks=0;
        void Require(bool good,string description)
        {
            checks++;
            if(!good)throw new InvalidOperationException($"Field works / {tag} / #{checks} {description}");
        }
        var g=new Combat(scene,true,new CombatPreferences(9,1,4,10,east?Team.CT:Team.T,UiLanguage.English,false),16044);
        var player=new Player(scene);
        g.RestartRound(player,true);
        g.Time=g.freezeEnds+60;g.TeamCredits=6500;g.home.Power=240;
        foreach(var b in g.Bots){b.Eye=Strongholds.Rear(b.IsCt);b.LastSeen=-100;}
        g.lastEye=Strongholds.Rear(east);
        var worker=g.Squad().First(b=>b.Role==3);
        var guard=g.Squad().First(b=>b.Role==1);
        var enemy=g.Bots.First(b=>b.IsCt!=east);
        int side=g.Side;
        var body=new Bot{Id=88,IsCt=east,Health=-100,Loss=LossKind.Blast,Eye=Sector.Location(Sector.Control)+new V(39,57,0),DeadAt=g.Time-4,WaveDelay=8};
        g.Bots.Add(body);
        Require(g.HelpWindow(body)==0&&!g.FoundationClear(Sector.Control),"fatal casualty still visible under a new tower");
        body.Loss=LossKind.Ordinary;
        Require(g.HelpWindow(body)>0&&!g.FoundationClear(Sector.Control),"medic can still restore this soldier");
        body.DeadAt=g.Time-8;
        Require(g.HelpWindow(body)==0&&g.FoundationClear(Sector.Control),"release site after wave even with no money for a replacement");
        g.Bots.Remove(body);
        int id=Strongholds.Gate(east),rack=id+Sector.StationStart,wall=id+Sector.Count;
        g.ResetSectors();
        g.sectors[id]=new(id,side,side,false);
        var facility=Facility(id,2)+SocketHeight;
        for(int i=0;i<Sector.Count;i++)
        {
            foreach(var delta in new[]{new V(),new V(13,13,0),new V(-13,13,0),new V(13,-13,0),new V(-13,-13,0)})
            {
                V pos=Facility(i,2)+SocketHeight+delta;
                Require(scene.TryGroundAt(pos,out var actual)&&Math.Abs(actual.Z-pos.Z)<8,
                    $"ground under station {(char)('A'+i)} {pos} found {actual}");
            }
            foreach(int offset in new[]{-49,49,102,152})
            {
                V pos=Facility(i,1)+SocketHeight+new V(0,offset,0);
                Require(scene.TryGroundAt(pos,out var actual)&&Math.Abs(actual.Z-pos.Z)<8,
                    $"ground under cover {(char)('A'+i)} {pos} found {actual}");
            }
        }
        worker.Eye=facility+new V(0,120,0);guard.Eye=g.sectors[id].Center;guard.Health=30;
        Require(g.PlanWork(worker) is {Kind:Purchase.Station},"field triage brings the engineer");
        g.home.Funds.Blocked=1<<(int)Purchase.Tower;
        Require(g.PlanWork(worker)==null,"HQ veto includes stations and gunports");
        g.home.Funds.Blocked=0;
        guard.Health=100;guard.Eye=worker.Eye=Strongholds.Rear(east);
        Require(BuildPanel.Hit(new V(223,-53,0))=='7'&&BuildPanel.Hit(new V(470,-53,0))=='8',"new menu hit boxes");
        g.OpenCommand();g.Command('N');g.Command('8');g.cursor=g.sectors[id].Center;
        Require(!g.PreviewBuild(g.Language,out _,out _).Ready,"gun requires wall");
        void Build(int key,Purchase kind,bool abort=false)
        {
            g.Command('0'+key);
            var view=g.PreviewBuild(g.Language,out _,out int place);
            Require(view.Ready&&view.Delegated&&place==id,$"order {kind}: {view}");
            int money=g.TeamCredits,metal=g.home.HQ.Metal;double power=g.home.Power;
            g.Command(13);
            Require(worker.Project?.Kind==kind&&g.MaterialsHeld()==(view.Cash,view.Energy,WorkSpecs.Metal(kind)),"order and hold");
            worker.Eye=worker.Project!.Site;worker.HitUntil=0;
            Require(g.BuildAsEngineer(worker,1)&&money==g.TeamCredits,"physical installation");
            if(abort)g.sectors[id]=g.sectors[id] with{Contested=true};
            double remaining=worker.Project!.Duration-.98;
            g.Time+=remaining;g.BuildAsEngineer(worker,remaining);
            Require(worker.Project==null&&g.MaterialsHeld()==default,"project ended");
            if(abort)
            {
                Require(money==g.TeamCredits&&g.home.Power==power&&metal==g.home.HQ.Metal&&g.endurance[rack]==0,"no spend after contest");
                g.sectors[id]=g.sectors[id] with{Contested=false};
            }
            else Require(money-g.TeamCredits==view.Cash&&power-g.home.Power==view.Energy&&
                metal-g.home.HQ.Metal==WorkSpecs.Metal(kind)&&g.home.Funds.Entries[0].Worker==worker.Id,$"single payment for {kind}");
            worker.Eye=Strongholds.Rear(east);
        }
        Build(7,Purchase.Station,true);
        Build(7,Purchase.Station);
        Require(g.HasWall(rack,side)&&!scene.CanOccupy(facility)&&g.endurance[rack]==StationHull,"solid supply bot");
        Require(!g.PreviewBuild(g.Language,out _,out _).Ready,"duplicate station");
        // Walk from a clear nearby column. The route really has to reach the
        // supply radius, not just point at it.
        g.CloseMenu();g.Health=0;
        g.Bots.RemoveAll(b=>b!=guard);
        guard.HitUntil=g.Time;guard.Health=36;
        Require(!g.CriticalHealth(guard),"only a recent hit raises the threshold");
        guard.Health=35;Require(g.CriticalHealth(guard),"ordinary retreat boundary");
        guard.HitUntil=g.Time+.18;guard.Health=46;
        Require(!g.CriticalHealth(guard),"no premature retreat");
        guard.Health=45;Require(g.CriticalHealth(guard),"retreat under fire");
        int gear=g.home.Gear;g.home.Gear=2;
        guard.Health=54;Require(g.CriticalHealth(guard),"retreat scales with maximum HP");
        guard.Health=55;Require(!g.CriticalHealth(guard),"upgraded soldier stays in action");
        g.home.Gear=gear;guard.Health=35;guard.ReserveAmmo=0;
        V start=default;
        for(int k=0;k<16;k++)
        {
            if(!scene.TryGroundAt(facility+Heading(k*Math.PI/8)*290,out var column)||
                scene.Trace(column,facility+new V(0,0,13))<.999)continue;
            start=column;break;
        }
        Require(start!=default,"clear withdrawal lane");
        guard.Eye=start;guard.LastSeen=-100;guard.Goal=g.sectors[id].Center;
        g.UpdateBots(player,.04,true);
        Require(guard.RefugeKind==Refuge.Station&&g.JobName(guard)=="Retreat"&&g.OrderFor(guard)==default,
            $"leave attack for friendly aid: {guard.RefugeKind} from {start} via {guard.Goal} status {g.JobName(guard)}");
        Require(g.AvailableCrew(g.home,true)!=guard,"do not assign recovering soldiers to auto crews");
        for(int i=0;i<110&&!guard.Resting;i++)
        {g.Time+=.08;g.UpdateBots(player,.08,true);}
        Require(guard.Resting&&g.InStationRange(id,guard.Eye)&&g.JobName(guard)==(east?"Repairing":"Healing"),
            $"real route to supply {start} -> {guard.Eye} destination {guard.Goal}, {guard.RefugeKind}");
        guard.HitUntil=g.Time+.18;
        int magazine=guard.Magazine;
        g.careAt=0;g.FacilitiesTick();
        Require(guard.Health==35&&guard.ReserveAmmo>0&&guard.Magazine==magazine,"no immediate heal or free reload");
        g.Time+=3.1;g.FacilitiesTick();
        Require(guard.Health==42&&g.SeekTreatment(guard),"real HP gain and hysteresis");
        g.sectors[id]=g.sectors[id] with{Contested=true};g.Time+=1.1;g.FacilitiesTick();
        Require(guard.Health==42&&g.SeekTreatment(guard)&&guard.RefugeKind!=Refuge.Station,"abandon contested source");
        g.sectors[id]=g.sectors[id] with{Contested=false};
        guard.Health=69;
        Require(g.SeekTreatment(guard),"stay until recovered");
        guard.Health=70;
        Require(!g.SeekTreatment(guard)&&guard.DecideAt==0,"return to duty");
        guard.Health=29;guard.Tasks.Add(new(g.sectors[id].Center,true));g.BeginTask(guard);
        Require(!g.SeekTreatment(guard)&&guard.Goal==g.sectors[id].Center,"personal order overrides recovery");
        ClearTasks(guard);
        guard.Health=30;guard.Eye=facility+new V(0,93,0);
        enemy.Eye=guard.Eye;enemy.Health=25;enemy.ReserveAmmo=0;
        g.Bots.Add(enemy);
        g.Health=30;g.lastEye=guard.Eye;g.damageUntil=0;
        var ammo=g.Weapon.Rule.Ammo;
        g.reserves[ammo.Id]=0;g.Time+=2;g.FacilitiesTick();
        Require(g.Health==37&&g.reserves[ammo.Id]>0&&guard.Health==37&&enemy.Health==25&&enemy.ReserveAmmo==0,
            $"player, ally and rival {g.Health} {guard.Health} {enemy.Health} ammo {g.reserves[ammo.Id]}");
        Require(!g.DamageFacility(rack,side,900)&&g.DamageFacility(rack,-side,900)&&
            g.StationAt(guard.Eye,side)<0&&g.endurance[rack]==0&&scene.CanOccupy(facility),"station destroyed");
        guard.Health=21;guard.Eye=Depot(east)+SocketHeight+new V(0,48,0);guard.LastSeen=-100;
        Require(g.SeekTreatment(guard)&&guard.RefugeKind==Refuge.Depot,"fallback to HQ supply");
        g.Time+=2;g.FacilitiesTick();
        Require(guard.Health==27,"base care");
        g.AssignTask(guard);Require(!guard.FallingBack,"spawn clears retreat");
        guard.Health=100;guard.Eye=Strongholds.Rear(east);
        enemy.Eye=Strongholds.Rear(!east);g.Bots.Add(worker);g.lastEye=Strongholds.Rear(east);
        g.OpenCommand();g.Command('N');g.Command('R');g.cursor=g.sectors[id].Center;
        Build(2,Purchase.Cover);Build(8,Purchase.Embrasure);
        g.CloseMenu();g.Health=0;
        Require(g.endurance[wall]==PortHull&&(g.improved&(1<<wall))!=0,"reinforced wall");
        var gate=Facility(id,1)+SocketHeight+new V(0,105,0);
        guard.Eye=Strongholds.Rear(east);enemy.Eye=gate+new V(side*79,0,0);
        g.UpdateShutter(id,player);
        Require(!scene.CanOccupy(gate),"closed to foes");
        var solid=g.Snapshot().Walls;
        guard.Eye=gate-new V(side*76,0,0);g.UpdateShutter(id,player);
        Require(scene.CanOccupy(gate)&&solid.Any(w=>w.Shutter),"friendly gate and old snapshot");
        guard.Eye=Strongholds.Rear(east);enemy.Eye=gate;g.Time+=2;g.UpdateShutter(id,player);
        Require(scene.CanOccupy(gate),"gate cannot close on an actor");
        enemy.Eye=Strongholds.Rear(!east);g.UpdateShutter(id,player);
        Require(!scene.CanOccupy(gate),"closes once clear");
        enemy.Health=100;
        var pivot=PortPivot(id);
        enemy.Eye=pivot-new V(85*side,0,0);g.OutpostTick(player);
        Require(enemy.Health==100,"rear blind spot");
        enemy.Eye=pivot+new V(95*side,0,0);
        int shield=enemy.Vest;
        int net=Balance.InfantryHit(PortDamage(east),DamageType.Standard,g.BotArmor(enemy),ref shield);
        g.Time+=1;g.OutpostTick(player);
        Require(net>0&&enemy.Health==100-net&&enemy.Vest==shield,$"frontal damage {enemy.Health}");
        g.Time+=.15;g.OutpostTick(player);
        Require(net>0&&enemy.Health==100-net&&enemy.Vest==shield,"cadence");
        var snap=g.Snapshot();
        Require(g.DamageFacility(wall,-side,500)&&g.sentryTips[wall]==default&&
            snap.SentryTips[wall]!=default&&!scene.Shelters.Any(w=>w.Slot==wall)&&
            (g.improved&(1<<wall))==0,"gun destroyed with wall and old frame immutable");
        Console.WriteLine($"PASS {tag}, {checks} station/withdrawal/gunport checks");
    }
}
