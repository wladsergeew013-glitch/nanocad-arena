namespace CadDustLab;
#if !STRATEGY_LAB
using System.Drawing.Imaging;
internal sealed partial class GameWindow
{
    internal void SupplyReview(string folder)
    {
        using var bitmap=new Bitmap(1280,720);
        using var painter=Graphics.FromImage(bitmap);
        Combat.CheckSupplies(folder,(name,shot)=>{
            canvas.Paint(painter,shot,false,null);
            bitmap.Save(Path.Combine(folder,name+".png"),ImageFormat.Png);
        });
    }
}
#endif
public sealed partial class Combat
{
    internal static void CheckSupplies(string folder,Action<string,Frame> save)
    {
        Directory.CreateDirectory(folder);
        using var report=new StreamWriter(Path.Combine(folder,"supply-check.txt"),false){AutoFlush=true};
        foreach(var map in new[]{ArenaDefinition.Port,ArenaDefinition.Glacier})
        foreach(var side in new[]{Team.T,Team.CT})
            StationChecks(map,side,report,save);
        foreach(var map in new[]{ArenaDefinition.Port,ArenaDefinition.Glacier,ArenaDefinition.Foundry})
        foreach(var team in new[]{Team.T,Team.CT})
        {
            var scene=Scene.Load(map);
            var p=new Player(scene);
            var g=new Combat(scene,true,new CombatPreferences(9,1,4,10,team,UiLanguage.Russian,false));
            string id=(map.Demolition?"foundry":map.Snow?"winter":"port")+"-"+team;
            void Test(bool ok,string part)
            {
                if(!ok)throw new InvalidOperationException(id+" / "+part+" / "+g.problem+" / "+g.Snapshot().Notice);
                report.WriteLine(id+" / "+part);
            }
            void Keys(params int[] keys)=>g.Advance(p,new GameInput(Actions:keys),.025);
            void Mouse(bool down=false,bool right=false,double dx=0,double dy=0)=>
                g.Advance(p,new GameInput(Dx:dx,Dy:dy,Fire:down,Aim:right){PointerScale=1},.025);
            void Wait(int ticks){for(int i=0;i<ticks;i++)Keys();}
            void Picture(string name)=>save(name+"-"+id,scene.Render(g.Time,g.RenderCamera(p),g.Snapshot()));

            g.RestartRound(p);g.Time=g.freezeEnds+.5;g.planAt=g.aiAt=g.Time+100;
            if(!map.Demolition){p.Place(scene,new V(852,116,64.03));p.Look(0,164);}
            Keys();
            g.Earn(null);g.Earn(null);
            Test(g.tickets==0&&!g.Radar(team==Team.CT).Online,"no award at two");
            Keys('Q');
            if(map.Demolition){Test(!g.callsOpen&&!g.projecting,"round mode excluded");continue;}
            if(team==Team.CT)
            {
                Keys('3','4');
                Test(g.callsOpen&&!g.projecting,"collective has no supplies");Keys('Q');
                g.Earn(null);g.Earn(null);g.Earn(null);
                Test(g.tickets==CallRules.StrikePass&&g.Radar(true).Scanning,"collective streak");Keys('Q');Picture("machine-calls");continue;
            }
            g.TeamCredits=0;g.home.Power=0;
            Keys('4');Test(g.callsOpen&&!g.projecting,"insufficient funds stay in menu");
            Keys('Q');g.Earn(null);g.Earn(null);
            Test(g.tickets==0&&g.Radar(false).Scanning,"recon independent of influence");
            g.incomeAt=g.Time+100;g.TeamCredits=900;
            Keys('Q');Mouse(dx:-210,dy:110);Picture("calls");
            int shots=g.Shots;
            Mouse(true);Mouse(true);
            Test(g.projecting&&g.callSlot==3&&g.crates.Count==0&&g.Shots==shots,"click cannot double confirm");
            Mouse();Test(g.clearPad,"walkable pad");Picture("target");
            Mouse(right:true);Test(!g.projecting&&g.TeamCredits==900,"RMB cancel");
            Keys('Q','4');Keys(27);Test(!g.projecting&&g.TeamCredits==900,"escape cancel");
            Keys('Q','3');
            var bot=g.Bots.First(x=>!x.Enemy&&x.Alive);
            var old=bot.Eye;
            bot.Eye=g.projection;
            Mouse(true);
            Test(!g.clearPad&&g.projecting&&g.crates.Count==0&&g.TeamCredits==900,"occupied at confirmation");
            Picture("occupied");
            bot.Eye=old;Mouse();Mouse(true);
            Test(!g.projecting&&g.crates.Count==1&&g.TeamCredits==750&&g.Shots==shots,"med delivery");
            var kit=g.crates[0];
            Test(kit.Health&&kit.Airlift&&!kit.East&&kit.Source==0&&kit.Uses==4,"crate attributes");
            Test(g.TeamCredits==750&&g.home.Power<1&&g.tickets==0,"influence only");
            Mouse(true);Test(g.Shots==shots,"confirmation held");
            Mouse();Keys('Q','4');Mouse(true);
            Test(!g.clearPad&&g.projecting&&g.TeamCredits==750,"no duplicate landing");Keys('Q');
            g.lastEye=kit.Ground+BoxHeight;
            Test(g.NearbyBox()<0,"sealed during flight");
            Wait(23);Picture("landing");Wait(40);
            Picture("kit");
            p.Place(scene,kit.Ground+BoxHeight+new V(0,-69,0));
            p.Look(0,263);Keys();
            Test(g.NearbyBox()==0,"accessible after landing");
            g.Health=100;Keys('E');Test(g.crates[0].Uses==4,"full health no loss");
            g.Health=22;Keys('E');Test(g.Health==72&&g.crates[0].Uses==3,"interact restores health");
            bot.Eye=kit.Ground+BoxHeight;bot.Health=34;bot.SupplyAfter=0;
            g.FieldSupport(bot);g.FieldSupport(bot);
            Test(bot.Health==84&&g.crates[0].Uses==2,"allied bot takes one charge");
            bot.Eye=old;
            var hostile=g.Bots.First(x=>x.Enemy&&x.Alive);
            var saved=hostile.Eye;
            hostile.Eye=kit.Ground+BoxHeight;hostile.Health=20;g.FieldSupport(hostile);
            Test(hostile.Health==20&&g.crates[0].Uses==2,"enemy cannot use box");hostile.Eye=saved;
            g.Health=1;Keys('E');Keys('E');
            Test(g.Health==100&&g.crates.Count==0,"four uses total");
            Keys('Q','4');Mouse(true);Mouse();
            Test(g.crates.Count==1&&g.TeamCredits==600&&!g.crates[0].Health,"independent ammo drop");
            Wait(67);var ammo=g.crates[0];
            p.Place(scene,ammo.Ground+BoxHeight+new V(0,-66,0));
            p.Look(0,247);Keys();Picture("ammo");
            var pool=g.Weapon.Rule.Ammo;
            g.reserves[pool.Id]=0;Keys('E');
            Test(g.Reserve==Math.Min(pool.Limit,g.Weapon.Magazine*2)&&g.crates[0].Uses==3,"reserve refilled");
            foreach(string k in g.reserves.Keys.ToArray())g.reserves[k]=9999;
            Keys('E');Test(g.crates[0].Uses==3,"full stock no loss");
            bot=g.Bots.First(x=>!x.Enemy&&x.Alive);old=bot.Eye;
            bot.Eye=ammo.Ground+BoxHeight;bot.Health=100;bot.SupplyAfter=0;bot.ReserveAmmo=0;

            g.FieldSupport(bot);
            Test(bot.ReserveAmmo>0&&g.crates[0].Uses==2,"bot takes ammo");
            bot.Eye=old;Keys('M');Picture("supply-map");Keys('M');
            g.Time=ammo.Ready+61;g.SupplyTick(.025);Test(g.crates.Count==0,"idle stock expires");
            g.crates.Add(new(ammo.Ground,true,4));
            bot.Eye=ammo.Ground+BoxHeight;bot.Health=10;bot.SupplyAfter=0;
            g.FieldSupport(bot);
            Test(g.crates[0].Uses==4,"paid stock reserved");g.crates.Clear();
            g.TeamCredits=2400;g.autoEconomy=true;bot.RequestAfter=0;g.FieldSupport(bot);
            Test(g.crates.Count==1&&g.crates[0].Source==bot.Id&&g.TeamCredits==2250&&bot.Rewards==0,"bot pays for medicine");
            g.Time+=2;g.FieldSupport(bot);
            Test(bot.Health==60&&g.crates[0].Uses==3,"bot uses delivery");
            bot.Health=100;bot.ReserveAmmo=0;g.FieldSupport(bot);
            Test(g.crates.Count==1&&g.TeamCredits==2250,"shared staff cooldown");
            g.Time+=18;g.FieldSupport(bot);
            Test(g.crates.Count==2&&!g.crates[1].Health&&bot.Rewards==0&&g.TeamCredits==2100,"bot pays for ammo");
            g.ChangeTeam(Team.CT,p);g.lastEye=g.crates[0].Ground+BoxHeight;
            Test(g.NearbyBox()<0&&g.tickets==0,"handover cannot steal stock");
            g.RestartRound(p);Test(g.crates.Count==0,"reset clears stock");
        }
    }

    private static void StationChecks(ArenaDefinition map,Team team,TextWriter report,Action<string,Frame> save)
    {
        var scene=Scene.Load(map);
        var p=new Player(scene);
        var g=new Combat(scene,true,new CombatPreferences(9,1,4,10,team,UiLanguage.Russian,false));
        string id=(map.Snow?"winter":"port")+"-"+team;
        void Test(bool ok,string part)
        {
            if(!ok)throw new InvalidOperationException(id+" / "+part+" / "+g.Snapshot().Notice);
            report.WriteLine(id+" / "+part);
        }
        void Keys(params int[] keys)=>g.Advance(p,new GameInput(Actions:keys),.025);
        void Shot(string name)=>save(name+"-"+id,scene.Render(g.Time,g.RenderCamera(p),g.Snapshot()));
        g.RestartRound(p);g.Time=g.freezeEnds+1;g.planAt=g.aiAt=1000;
        var center=new V(852,328,64.03);
        p.Place(scene,center,0);p.Look(0,164);
        foreach(var b in g.Bots){b.Eye=b.Home;b.NextShot=500;}
        for(int i=0;i<5;i++)g.Earn(null);
        int before=g.TeamCredits;
        Keys();Keys('Q','2');
        Test(g.projecting&&!g.clearPad&&g.PadConflict(g.projection),"no landing on the flagpole");
        g.Advance(p,new GameInput(Fire:true),.025);
        Test(g.postsInPlay.Count==0&&g.tickets==CallRules.StrikePass&&g.TeamCredits==before&&g.projecting,"blocked flag is free");
        center=center+new V(113,0,0);
        p.Place(scene,center,0);p.Look(0,164);Keys();
        Test(g.projecting&&g.clearPad,$"station preview {g.projecting} {g.Menu} {g.projection.X} {g.projection.Y} {g.projection.Z}");
        g.Advance(p,new GameInput(Fire:true),.025);
        Test(g.postsInPlay.Count==1&&!g.projecting&&g.TeamCredits==before-CallRules.Price(2),"station delivery");
        var first=g.postsInPlay.Single();
        Test(first.East==(team==Team.CT)&&first.Driver==-1&&!first.Active(g.Time),"await touchdown");
        V point=first.Eye;
        g.Time=first.Ready+.2;Keys();
        p.Look(0,-118);Shot("deploy");
        // Compare both stations from the same three-quarter view.
        V lens=point+new V(127,-114,27);
        var overview=new CameraPose(lens,Math.Atan2(-127,114),-.275);
        g.postsInPlay[0]=g.postsInPlay[0] with{Heading=2.92};
        save("profile-"+id,scene.Render(g.Time,overview,g.Snapshot()));
        g.postsInPlay[0]=first;

        p.Place(scene,point);Keys('E');
        if(team==Team.CT)
        {
            Test(g.chair==null&&first.Ends-first.Ready==50,"autonomous only");
            var target=g.Bots.First(x=>!x.IsCt);
            foreach(var b in g.Bots.Where(x=>!x.IsCt))b.Taken=true;
            target.Eye=point-new V(0,90,0);
            target.Taken=false;target.Health=100;
            g.postsInPlay[0]=first with{Next=0};
            g.SentryTick(p);
            Test(target.Health==100&&g.postsInPlay[0].Charge==90&&g.postsInPlay[0].Heading!=first.Heading,"rotate before attack");
            for(int j=0;j<14&&target.Health==100;j++){g.Time+=.1;g.SentryTick(p);}
            Test(target.Health==83&&g.postsInPlay[0].Charge==89&&g.postsInPlay[0].Driver<0,"automatic fire");
            var last=g.postsInPlay[0];g.SentryTick(p);
            Test(g.postsInPlay[0]==last,"cooldown");
            target.Taken=true;g.Time+=2;g.SentryTick(p);
            Test(g.postsInPlay[0].Charge==89,"ignore friendlies and absent units");
            g.Time=first.Ends+.01;g.StationTick();
            Test(g.postsInPlay[0].Fold>0&&g.postsInPlay[0].Charge==89,"timed shutdown");
            g.Time+=1.3;g.StationTick();Test(g.postsInPlay.Count==0,"timed removal");
            target.Taken=false;target.Health=100;g.postsInPlay.Add(last with{Ends=g.Time+40,Charge=1});
            g.SentryTick(p);Test(g.postsInPlay[0].Fold>0&&g.postsInPlay[0].Charge==0,"automatic empty shutdown");
            return;
        }
        Test(g.chair.HasValue&&!g.CanMove,"player occupies station");
        g.Time+=80;g.StationTick();
        Test(g.chair?.Charge==90&&g.postsInPlay[0].Active(g.Time),"no operator time limit");
        int health=g.Health,vest=g.Armor;
        g.HurtPlayer(41,p,point+new V(0,150,0));
        Test(g.Health==health&&g.Armor==vest&&g.chair?.Hull==319,"front absorbed");
        Shot("front");
        g.HurtPlayer(23,p,point+new V(155,0,0));
        Test(g.Health<health&&g.chair?.Hull==319,"side bypass");
        health=g.Health;g.HurtPlayer(23,p,point-new V(0,150,0));
        Test(g.Health<health&&g.chair?.Hull==319,"rear bypass");
        health=g.Health;p.Look(Math.PI/.0048,0);Keys();
        g.HurtPlayer(11,p,point+new V(155,0,0));
        Test(g.Health==health&&g.chair?.Hull==308,"turn protection without firing");
        Keys('E');Test(g.chair==null&&g.postsInPlay[0].Hull==308,"unseat preserves health");
        Keys('E');g.HurtPlayer(500,p,point+new V(155,0,0));
        Test(g.chair==null&&g.CanMove&&g.postsInPlay[0].Hull==0&&g.debris.Count>0,"destruction releases operator");
        g.Time+=1.4;g.StationTick();
        g.postsInPlay.Add(first with{Charge=1});
        Keys('E');g.nextShot=0;
        Test(g.Fire(p.Camera)&&g.chair==null&&g.postsInPlay[0].Fold>0&&g.postsInPlay[0].Driver==-1,"last charge releases operator");
        Test(!g.AccessStation(p,true)&&g.chair==null,"cannot seat while folding");
        g.Time+=1.3;g.StationTick();Test(g.postsInPlay.Count==0,"fold complete");
        var friend=g.Bots.First(b=>!b.IsCt&&b.Alive);
        friend.Eye=point;friend.Health=100;
        g.postsInPlay.Add(first with{Driver=friend.Id});
        var foe=g.Bots.First(b=>b.IsCt&&b.Alive);
        foe.Eye=point+new V(0,130,0);
        g.Damage(friend,31,false,point,foe);
        Test(friend.Health==100&&g.postsInPlay[0].Hull==329,"bot protected");
        foe.Eye=point-new V(0,130,0);g.Damage(friend,21,false,point,foe);
        Test(friend.Health<100&&g.postsInPlay[0].Hull==329,"bot rear exposed");
        g.Damage(friend,5000,false,point,foe);Test(g.postsInPlay[0].Driver<0,"vacate on bot death");
        g.postsInPlay[0]=first with{East=true,Ends=g.Time+50,Hull=1};
        foe.Eye=foe.Home;p.Place(scene,center);g.nextShot=0;g.lastEye=p.Eye;g.lastYaw=0;
        Test(g.Fire(p.Camera)&&g.postsInPlay[0].Hull==0,"player destroys autonomous chassis");
    }
}
