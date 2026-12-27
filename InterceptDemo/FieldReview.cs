using System.Drawing.Imaging;
namespace CadDustLab;
internal sealed partial class GameWindow
{
    internal void FieldReview(string folder)
    {
        using var bitmap=new Bitmap(1280,720);
        using var g=Graphics.FromImage(bitmap);
        Combat.CheckField((name,shot)=>{
            canvas.Paint(g,shot,false,null);
            bitmap.Save(Path.Combine(folder,name+".png"),ImageFormat.Png);
        });
        File.WriteAllText(Path.Combine(folder,"field.txt"),"Port and snow / 8 towers / mixed approach / 16 to 20 participants / two reload tiers / turn rate and 8 module views");
    }
}
public sealed partial class Combat
{
    internal static void CheckField(Action<string,Frame> save)
    {
        static void Check(bool ok,string context){if(!ok)throw new InvalidOperationException("Field review / "+context);}
        foreach(var map in new[]{ArenaDefinition.Glacier,ArenaDefinition.Port})
        {
            var s=Scene.Load(map);
            var view=new Player(s);
            var game=new Combat(s,true);game.RestartRound(view);
            var state=game.Snapshot() with{Time=16,Freeze=0,Notice=""};
            void Shot(string name,V eye,double yaw,double pitch)
            {
                V ground=s.GroundNear(eye);
                Check(s.CanOccupy(ground),name+" camera");
                save(name,s.Render(16,new CameraPose(ground,yaw,pitch),state with{PlayerEye=ground,PlayerYaw=yaw}));
            }
            if(map.Snow)
            {
                Shot("viaduct",new V(823,112,64),.05,.17);
                Shot("tracks",new V(575,287,64),.5,.21);
                Shot("escarpment",new V(2160,-460,210),-1.11,0);
            }
            else
            {
                Shot("ship",new V(1989,667,64),-.48,.11);
                Shot("dock",new V(2313,1050,64),-1.06,.1);
                Shot("crane",new V(1080,745,64),.76,.18);
            }
            Check(state.Sectors.Length==7,"seven flags");
            foreach(bool east in new[]{false,true})
            {
                var sim=new Combat(s,true);sim.RestartRound(view);
                if(east)sim.ChangeTeam(Team.CT,view);
                foreach(var bot in sim.Bots)bot.Health=0;
                var side=sim.Side;int gate=Strongholds.Gate(!east);
                sim.sectors[gate]=new(gate,-side,-side,false);
                var center=Sector.Location(gate);
                view.Place(s,center,0);
                Check(!Strongholds.Open(sim.sectors,!east),"gate starts protected");
                Check(!sim.sectors[gate].Contains(Strongholds.Rear(!east))&&
                    Across(Strongholds.Core(!east),center)<Across(Strongholds.Position(!east),center),"separate core and infantry exit");
                sim.SectorTick(11,view);
                Check(Strongholds.Open(sim.sectors,!east),"capture without E");
                var guards=sim.Bots.Where(b=>b.IsCt!=east).ToArray();
                var allies=sim.Bots.Where(b=>b.IsCt==east).ToArray();
                foreach(double elapsed in new[]{15,760})
                foreach(int zone in new[]{gate,Sector.Control,1})
                {
                    sim.Time=sim.freezeEnds+elapsed;
                    var site=Sector.Location(zone);view.Place(s,site,0);sim.lastEye=view.Eye;
                    foreach(var b in sim.Bots){b.Health=0;b.Eye=site;}
                    sim.sectors[zone]=new(zone,-side,-side,false){Hull=160};s.TowerMask|=1<<zone;
                    guards[0].Health=allies[0].Health=100;sim.SectorTick(1,view);
                    var f=sim.sectors[zone];
                    Check(!f.Contested&&f.Capturing==side&&Math.Abs(f.Lift*side+.8)<.001,"2v1 with tower");
                    guards[1].Health=100;sim.SectorTick(1,view);
                    Check(sim.sectors[zone].Contested&&sim.sectors[zone].Lift==f.Lift,"2v2 holds");
                    allies[0].Health=0;sim.SectorTick(1,view);
                    Check(sim.sectors[zone].Lift==-side&&!sim.sectors[zone].Contested,"1v2 restores");
                    guards[1].Eye+=new V(Sector.Radius+1,0,0);
                    foreach(var a in allies.Take(4))a.Health=100;
                    sim.SectorTick(11,view);f=sim.sectors[zone];
                    Check(f.Owner==side&&f.West+f.East==6&&!f.Contested&&f.Hull==0&&(s.TowerMask&(1<<zone))==0,"5v1 neutralises tower");
                    foreach(var b in sim.Bots)b.Health=0;
                    guards[1].Health=100;
                    sim.SectorTick(.1,view);
                    Check(!sim.SafeSector(zone,east)&&!sim.sectors[zone].Contested,"outside threat affects only deployment");
                    view.Place(s,Strongholds.Rear(east),0);sim.SectorTick(1,view);
                    Check(!sim.sectors[zone].Contested&&sim.sectors[zone].Capturing==0,"empty zone");
                }
                sim.ResetSectors();
                var income=sim.Income(side);
                for(int key=1;key<=4;key++)
                {
                    int i=Sector.SpawnSite(key);
                    Check(Sector.SpawnKey(i)==key&&Sector.IncomePoint(i),"deployment on economic flag");
                    sim.sectors[i]=new(i,side,side,false);
                }
                Check(sim.Income(side)==income+4*225,"four income flags");
            }
            view=new Player(s);game.RestartRound(view);
            var landscape=new TacticalView(2,0,0).CenterAt(map.Snow?new V(887,879,0):new V(1740,1360,0));
            var plan=s.Render(16,view.Camera,state with{Field=state.Field with{Open=true,View=landscape}});
            Check(plan.Labels.Any(t=>t.Text==(map.Snow?"ВИАДУК":"СУДНО")),"landmark on tactical map");
            save(map.Snow?"ice-plan":"port-plan",plan);
            foreach(var at in s.TerroristSpawns.Concat(s.CounterSpawns).Append(Strongholds.Rear(false)).Append(Strongholds.Rear(true)).Concat(state.Sectors.Select(f=>f.Center)).Concat(state.Grid.Select(n=>n.Point)))
            {
                Check(s.CanOccupy(at)&&s.TryWalk(at,default,out var floor)&&Math.Abs(at.Z-floor.Z)<1,map.Name(UiLanguage.English)+" socket "+at);
                foreach(var f in state.Sectors)
                    if(Across(f.Center,at)>100)Check(s.Navigation.Path(at,f.Center).Count>0,"blocked route "+at+" to "+f.Name);
            }
            if(map.Snow)
            {
                Check(s.Trace(new V(860,600,64),new V(860,1190,64))>.999,"canal underpass");
                Check(s.Trace(new V(860,850,64),new V(860,850,340))<.6,"viaduct deck");
            }
            else
            {
                Check(s.Trace(new V(1690,1110,64),new V(1690,1600,64))<.5,"ship blocks fire");
                Check(s.Trace(new V(1510,1100,64),new V(1510,1100,370))>.999,"open gantry");
            }
        }
        {
            var level=Scene.Load(ArenaDefinition.Foundry);
            var view=new Player(level);
            var game=new Combat(level,true);game.RestartRound(view);game.ChangeTeam(Team.CT,view);game.SetBotCount(1,view);
            var actor=game.Bots.Single();
            var center=BombSite.Area(0).Center;
            game.lastEye=center-new V(85,0,0);actor.Eye=center+new V(65,0,0);
            game.carrier=actor.Id;game.lastCharge=actor.Eye;game.Time=10;
            game.lastYaw=-Math.PI*.5;game.ReportSight();
            Check(!game.sightings.Any(s=>s.Visible)&&game.BombView().Marker==null,"no contact behind viewer");
            game.lastYaw=Math.PI*.5;game.Time+=.15;game.ReportSight();
            Check(game.sightings.Length==1&&game.sightings[0].Visible&&game.alertSite==0&&game.reportedCharge==actor.Eye,"report A");
            game.Handle('M');save("contact",level.Render(game.Time,view.Camera,game.Snapshot()));
            var known=actor.Eye;actor.Eye=game.lastCharge=BombSite.Area(1).Center;
            game.Time+=.15;game.ReportSight();
            Check(!game.sightings.Any(s=>s.Visible)&&game.reportedCharge==known&&game.alertSite==0,"cannot track through walls");
            game.Time+=4;game.ReportSight();
            Check(game.reportedCharge==null&&game.alertSite==-1,"expire");
            game.armed=1;Check(game.BombView().Marker==BombSite.Area(1).Center,"planted for both teams");
        }
        foreach(var arena in new[]{ArenaDefinition.Port,ArenaDefinition.Glacier})
        {
            var scene=Scene.Load(arena);var p=new Player(scene);
            var g=new Combat(scene,true);g.RestartRound(p);g.SetBotCount(15,p);
            double basic=g.ReloadTime;
            foreach(bool local in new[]{true,false})
            {
                var faction=local?g.home:g.rival;
                faction.Science=600;faction.HQ.Lab=3;
                g.Study(faction,19,local);Check(!Tech.Has(faction.Mask,19),"prerequisite");
                foreach(int index in new[]{3,18,19,20})
                {
                    g.Study(faction,index,local);
                    if(local&&index==19)Check(Math.Abs(g.ReloadTime-basic*.85)<.0001,"reload tier one");
                }
                g.Study(faction,18,local);
                Check(faction.HQ.Additions==1,"research unlocks places without a free army");
                g.Time+=7;
                g.ExpandForce(faction,local);
            }
            Check(g.Bots.Count==19&&g.Bots.Count(b=>b.Enemy)==10,"recruit past initial limit");
            Check(g.Bots.Select(b=>b.Home).Distinct().Count()==19,"unique homes");
            Check(Math.Abs(g.ReloadTime-basic*.75)<.0001,"reload tier two");
            for(int i=0;i<Sector.Count;i++)
            {
                var c=Sector.Location(i);Check(scene.CanOccupy(c),"clear site");
                g.sectors[i]=new(i,-1,-1,false);g.TowerState(i,true);
                Check(!scene.CanOccupy(c)&&!scene.CanOccupy(c+new V(65,0,0)),"solid pad");
                foreach(int unit in new[]{1,2,4})
                    Check(!g.VehicleSpace(unit,c,.77),"vehicle cannot cross");
                Check(!scene.InTower(c+new V(0,0,300)),"flight");
                g.BreakTower(i,500);
                Check(scene.CanOccupy(c)&&scene.TowerMask==0,"open after removal");
            }
            Check(g.Wave(-1)==6.5&&g.Wave(1)==10&&Math.Abs(ScienceRate(0,Held(g.sectors,-1))-2.05)<.00001,"flag income");
            g.sectors[0]=g.sectors[0] with{Contested=true};
            Check(g.Wave(-1)==7,"disputed flags do not accelerate deployment");
            g.sectors[0]=g.sectors[0] with{Contested=false};
            var a=g.Bots.Where(b=>!b.Enemy).Take(2).ToArray();
            var flag=Sector.Location(0);g.Time=30;
            for(int i=0;i<2;i++)
            {
                a[i].Eye=flag-new V(196+i*50,0,0);a[i].Role=0;a[i].Watch=-1;
                a[i].LastKnown=flag;a[i].LastSeen=g.Time;a[i].Goal=flag;
            }
            g.FlagApproach(a[0],flag);var wall=g.FlagApproach(a[1],flag);
            Check(!g.sectors[0].Contains(wall)&&a[1].Covering==0,"support holds");
            g.Time+=2;var close=g.FlagApproach(a[0],flag);
            Check(g.sectors[0].Contains(close),"first actor advances");
            a[0].Eye=close;g.Time+=5;
            Check(!g.sectors[0].Contains(g.FlagApproach(a[1],flag)),"cover while taking flag");
            g.RestartRound(p,true);Check(g.Bots.Count==15,"reset");
            // Use an actual hull in the open. After a reset Unit is zero and
            // the navigation anchor can lie inside the scenery.
            var chassis=g.home;
            chassis.Unit=2;chassis.Course=chassis.Azimuth=0;chassis.Position=new V(1880,1115,64.03);
            V AimPoint()=>g.FrameFor(chassis,false).World(Model(chassis,false).Pivot)+new V(0,290,0);
            var spot=AimPoint();
            // A correctly aligned mount can still have a wall in its path.
            if(!arena.Snow)
            {
                chassis.Azimuth=Math.PI/2;
                Check(!g.Aligned(chassis,spot),"obstruction at port");
                chassis.Azimuth=0;
            }
            bool open=false;
            for(int i=0;i<80;i++)
            {
                var point=new V(-940+216*(i%16),-325+207*(i/16),64.03);
                chassis.Position=g.Ride(2,point,0);
                if(!g.ClearHull(chassis.Position,0))continue;
                spot=AimPoint();
                var line=g.FrameFor(chassis,false);
                if(line.Vector(new V(0,0,1)).Z<.99999||scene.Trace(spot-new V(0,290,0),spot)<1)continue;
                open=true;break;
            }
            Check(open,"level test lane");
            Check(!g.Aligned(chassis,spot),"no sideways flash");
            g.TurnHead(chassis,.025);
            Check(chassis.Azimuth>0&&chassis.Azimuth<.11,"bounded yaw");
            // This tank crosses a quarter turn in 26 ticks. Test the rate as
            // well as the final orientation even when the frame overshoots.
            for(int j=1;j<25;j++)g.TurnHead(chassis,.025);
            Check(Math.Abs(chassis.Azimuth-25*.025*2.45)<.00001,"tank slew rate");
            g.TurnHead(chassis,.025);
            Check(Math.Abs(chassis.Azimuth-Math.PI/2)<.00001,"tank settles");
            Check(g.Aligned(chassis,spot),$"alignment {arena.Snow} {chassis.Azimuth} {chassis.Elevation} {spot}");
            if(arena.Snow)continue;
            var state=g.Snapshot() with{Freeze=0,Hidden=true,Notice="",Actors=Array.Empty<ActorView>(),BoardingTarget=null,OtherVehicles=Array.Empty<BaseView>()};
            var cam=new CameraPose(new V(803,-480,188),.19,-.37);
            for(int team=0;team<2;team++)
            for(int module=0;module<4;module++)
            {
                var v=state.Economy.Home with{East=team==1,Position=scene.GroundNear(new V(863,-173,64)),
                    Unit=2,Hull=HullCapacity(2),Course=-1.24,Azimuth=-.88,Elevation=module==3?.39:.085,Module=module,Fitted=new Rig(new Part(module,1),default,default,default,default)};
                save("head-"+team+"-"+module,scene.Render(0,cam,state with{PlayerEye=cam.Eye,PlayerYaw=0,Economy=state.Economy with{Home=v}}));
            }
        }
    }
}
