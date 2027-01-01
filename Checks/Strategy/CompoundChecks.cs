namespace CadDustLab;

public sealed partial class Combat
{
    private static void CheckCompound(Scene scene,bool east)
    {
        int checks=0;
        var tag=(scene.Arena.Snow?"Winter":"Port")+(east?" east":" west");
        void Check(bool ok,string detail)
        {
            checks++;
            if(!ok)throw new InvalidOperationException($"Compound / {tag} / #{checks} {detail}");
        }
        var g=new Combat(scene,true,new CombatPreferences(9,1,4,10,east?Team.CT:Team.T,UiLanguage.English,false),16044);
        var player=new Player(scene);
        g.RestartRound(player,true);
        g.Time=g.freezeEnds+23;
        foreach(var b in g.Bots){b.Eye=Strongholds.Rear(b.IsCt);b.LastSeen=-100;}
        var core=Strongholds.Core(east);
        var hq=Strongholds.Position(east);
        Check(Across(core,hq)>700&&Strongholds.InCompound(Strongholds.Approach(east),east),"setback and original staging area");
        Check(scene.CanOccupy(Strongholds.Rear(east))&&scene.CanOccupy(Strongholds.Approach(east)),"infantry entrances");
        Check(g.Intel(Strongholds.DropAim(east),east,radar:false),"initial drop marker in friendly vision");
        Check(g.grid.Any(cell=>cell.Point==BaseGenerator(east)),"map and grid generator positions agree");
        // Check the actual baked scene as well as a proposed wall whose centre
        // is outside the reserve but whose edge crosses into it.
        for(int i=0;i<64;i++)
        {
            double angle=Math.Tau*i/64;
            V axis=new(Math.Cos(angle),Math.Sin(angle),0);
            V point=core+axis*120+SocketHeight;
            Check(scene.CanOccupy(point),$"infantry clearance {i}");
            Check(scene.Trace(core+axis*98+SocketHeight,core+axis*143+SocketHeight)>.999,$"ground path {i}");
            Check(scene.Trace(core+axis*98+SocketHeight*2,core+axis*143+SocketHeight*2)>.999,$"core sight {i}");
            Check(g.PadConflict(point)&&!g.LandingPoint(point,false,out _)&&!g.LandingPoint(point,true,out _),"no drop on core");
        }
        var lip=core+new V(Strongholds.CoreClearance-1,-12,0);
        Check(!g.FreeBuildSpace(new(lip,lip+new V(38,24,84),0)),"wall edge protected");
        Check(!Strongholds.Reserved(lip+new V(2,12,0),0),"reserve is finite");
        var close=core+new V(155,0,64.03);
        Check(!g.ValidFactory(close)&&!g.StartFactory(close,true)&&g.buildSite==null,"factory radius");
        Check(g.Airspace(g.lastEye,close).Contains("core")&&g.StationProblem(g.lastEye,close).Contains("core"),"crate and station radius");

        int side=g.Side,id=Strongholds.Gate(east),slot=Sector.Count+id;
        g.lastEye=Strongholds.Rear(east);
        g.TeamCredits=12500;g.home.Power=240;g.home.HQ.Metal=1500;
        var worker=g.Squad().First(b=>b.Role==3);
        var guard=g.Squad().First(b=>b.Role==1);
        var enemy=g.Bots.First(b=>b.IsCt!=east);
        var other=g.Bots.Last(b=>b.IsCt!=east);
        g.sectors[id]=new(id,side,side,false);g.cursor=g.sectors[id].Center;
        g.BuildShelter(1,true,worker.Id);
        g.MountGunport(id,worker);
        V pivot=PortPivot(id),rear=pivot+new V(-76*side,0,6);
        Check(g.PortPowered(id)&&scene.CanOccupy(rear),"usable controls");
        player.Place(scene,pivot+new V(69*side,0,6),-side*Math.PI/2);
        GameInput use=new(Actions:new int[]{'E'});
        g.Advance(player,use,0);Check(!g.AtGun,"no access through front");
        player.Place(scene,rear,side*Math.PI/2);
        g.Advance(player,default,0);
        Check(g.hint.Contains("GUNPORT"),"rear prompt");
        var body=player.Camera;
        int ammo=g.Ammo,shots=g.Shots,hits=g.Hits;
        Check(g.Advance(player,use with{Fire=true},0)&&g.mannedPort==id&&!g.CanMove&&g.EscapeHandledBySupport&&
            g.Snapshot().Calls is {Seated:true,Gunport:not null,Integrity:PortHull},"take controls and release trigger");
        Check(g.Shots==shots&&g.RenderCamera(player).Eye==PortBreech(id,side),"mount cannot fire");
        var old=g.Snapshot();
        g.Advance(player,new(Forward:1,Dx:10000,Dy:-10000,Fire:true,Jump:true),0);
        Check(g.PortView() is {Bearing:1,Elevation:1}&&player.Camera==body&&g.Shots==shots&&
            g.sentryTips[slot]!=old.SentryTips[slot],"traverse limits, shot latch, stable snapshots");
        g.Advance(player,new(Dx:-20000,Dy:20000),0);
        Check(g.PortView() is {Bearing:-1,Elevation:-1}&&
            scene.Trace(g.PortCamera.Eye,g.sentryTips[slot])>.999,"lower traverse clears own wall");
        g.Advance(player,new(Dx:PortTraverse/.0024/g.MouseScale,Dy:-PortElevation/.0024/g.MouseScale),0);
        enemy.Health=100;enemy.Vest=0;
        int shield=0,net=Balance.InfantryHit(PortDamage(east),DamageType.Standard,g.BotArmor(enemy),ref shield);
        Check(net>0,"gunport penetrates target suit");
        enemy.Eye=pivot+new V(154*side,0,6);
        g.OutpostTick(player);
        Check(enemy.Health==100&&g.postAction[slot]==0,"no automatic shot with operator");
        guard.Eye=pivot+new V(80*side,0,6);
        double ally=guard.Health;
        g.Advance(player,new(Fire:true),0);
        Check(guard.Health==ally&&enemy.Health==100&&g.Hits==hits&&g.Shots==shots+1,"friendly body stops shot");
        guard.Eye=Strongholds.Rear(east);
        g.Advance(player,new(Fire:true),0);
        Check(enemy.Health==100&&g.Shots==shots+1,"cadence");
        g.Time+=g.PortCycle;
        g.Advance(player,new(Fire:true),0);
        Check(enemy.Health==100-net&&g.Shots==shots+2&&g.Hits==hits+1&&g.Ammo==ammo&&
            g.trails[^1].MountedGun&&g.trails[^1].Machine==east,"manual hit and independent ammunition");
        g.Advance(player,new(Actions:new int[]{'Q','F','G','M'}),0);
        Check(g.mannedPort==id&&!g.MenuOpen&&!g.Driving&&g.Pulse==null,"exclusive controls");
        enemy.Eye=pivot+new V(0,105,6);
        guard.Eye=enemy.Eye-new V(85*side,0,0);
        g.Time+=.15;g.OutpostTick(player);
        Check(!scene.Shelters.Any(w=>w.Slot==slot&&w.Shutter),"shutter still opens for friendlies");
        guard.Eye=Strongholds.Rear(east);enemy.Eye=pivot+new V(154*side,0,6);
        Check(g.Advance(player,use,0)&&!g.AtGun&&g.CanMove&&player.Camera==body,"exit to original position");
        g.Time+=1;g.OutpostTick(player);
        Check(enemy.Health==100-2*net,"automatic control resumes");
        g.Advance(player,use,0);g.Advance(player,new(Actions:new int[]{27}),0);
        Check(!g.AtGun&&!g.MenuOpen,"escape releases");
        g.Advance(player,use,0);
        g.sectors[id]=g.sectors[id] with{Lift=.005*side};
        enemy.Eye=other.Eye=g.sectors[id].Center;
        g.SectorTick(.05,player);
        Check(g.sectors[id].Owner==0&&!g.AtGun&&!g.AccessGunport(player,true),"neutral flag disables control immediately");
        g.sectors[id]=new(id,side,side,false);
        enemy.Eye=other.Eye=Strongholds.Rear(!east);
        g.Advance(player,use,0);
        Check(g.AtGun&&g.DamageFacility(slot,-side,500)&&!g.AtGun&&g.sentryTips[slot]==default,"destruction releases");
        g.Time+=6;
        g.BuildShelter(1,true,worker.Id);g.MountGunport(id,worker);g.Advance(player,use,0);
        Check(g.AtGun,"rebuilt controls");
        g.HurtPlayer(10000,player,player.Eye-new V(side*90,0,0));
        Check(g.Dead&&!g.AtGun&&g.Snapshot().Calls.Gunport==null,"operator remains vulnerable");
        Console.WriteLine($"PASS {tag}, {checks} core, gunport control and live fire checks");
    }
}
