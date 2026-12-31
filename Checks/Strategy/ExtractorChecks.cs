using System.Text.Json;

namespace CadDustLab;
public sealed partial class Combat
{
    private static int CheckExtractors()
    {
        int cases=0;
        string place="";
        void Check(bool success,string test)
        {
            if(!success)throw new InvalidOperationException($"Extractor / {place} / {test}");
            cases++;
        }
        var sample=new MetalYard(default,0,0,false);
        Check(!(sample with{Hull=-1}).Valid&&!(sample with{Hull=ExtractorHull+1}).Valid&&
            !(sample with{Owner=1}).Valid&&!(sample with{Cooldown=4}).Valid&&
            !(sample with{Changed=double.NaN}).Valid&&!(sample with{Lift=double.NaN}).Valid,"packet bounds");
        foreach(var map in new[]{ArenaDefinition.Port,ArenaDefinition.Glacier})
        {
            var scene=Scene.Load(map);
            var player=new Player(scene);
            foreach(bool east in new[]{false,true})
            {
                var g=new Combat(scene,true,new CombatPreferences(9,1,4,10,east?Team.CT:Team.T,UiLanguage.English,false),227);
                int side=g.Side;
                void Tick(double dt){g.Time+=dt;g.SalvageTick(dt,player);}
                void Restart()
                {
                    g.RestartRound(player,true);
                    g.Time=g.freezeEnds+23;
                    g.Bots.Clear();
                }
                Restart();
                var axis=new V(1,0,0);
                for(int id=0;id<3;id++)
                {
                    place=$"{(map.Snow?"Winter":"Port")} M{id+1}, east={east}";
                    MetalYard Site()=>g.yards[id];
                    V pad=Site().Point,top=Site().Extractor+new V(0,0,64.03);
                    var box=Site().Housing;
                    var empty=g.Snapshot();
                    player.Place(scene,top);
                    Check(!Site().Wrecked&&Site().Valid&&scene.CanOccupy(top)&&Math.Abs(player.Eye.Z-top.Z)<1,"walkable neutral pad");
                    Check(g.PadConflict(top)&&!g.ValidFactory(top)&&g.Airspace(pad,top).Contains("Extractor")&&
                        g.StationProblem(pad,top).Contains("Extractor"),"neutral pad reserves only the machinery");
                    Tick(YardSeconds);
                    Check(Site().Waiting&&Site().Owner==0&&Site().Hull==0&&scene.CanOccupy(player.Eye),"wait for player");
                    player.Place(scene,pad,Math.PI*.5);g.lastEye=player.Eye;
                    var worker=new Bot{Id=1,Health=100,Eye=top,IsCt=east,Role=3};
                    g.Bots.Add(worker);Tick(.1);
                    Check(Site().Waiting&&scene.CanOccupy(worker.Eye),"wait for bot");
                    worker.Health=0;worker.DeadAt=g.Time;worker.WaveDelay=10;Tick(.1);
                    Check(Site().Waiting&&g.HelpWindow(worker)>0,"wait for wounded");
                    g.Bots.Clear();
                    g.home.Unit=1;g.home.Course=.45;g.home.Position=top+axis*77;Tick(.1);
                    Check(Site().Waiting&&scene.CanOccupy(top),"wait for chassis");
                    g.home.Unit=0;Tick(.1);
                    var built=g.Snapshot();
                    Check(Site().Owner==side&&Site().Hull==ExtractorHull&&!Site().Waiting&&Site().Valid&&empty.Yards[id].Hull==0,"assemble once");
                    Check(scene.CanOccupy(pad)&&!scene.CanOccupy(top)&&!scene.CanOccupy(top with{Z=30.03},duck:true),"solid housing, open center");
                    Check(scene.ExtractorCells(id).Length>0&&scene.Shelters.Length==0,"separate navigation and endurance");
                    var stop=g.FirstSolid(pad,top,-side);
                    Check(stop.Kind==MossTarget.Extractor&&stop.Id==id&&stop.Normal.Dot(axis)<-.99,"first structure");
                    Check(g.PadConflict(top-axis*79)&&!g.ExtractorReserved(pad,24),"pod clearance and open assembly lane");
                    var labels=new List<ScreenLabel>();
                    InspectHud.Draw(scene,built with{YardNumber=0},pad,axis,new(),labels);
                    Check(labels.Any(l=>l.Text.Contains("EXTRACTOR")),"visible housing in sights");
                    if(id==1)
                    {
                        // Passive capture and a nearby action use separate HUD rows.
                        void Both(string prompt)
                        {
                            g.Interact(player,default,.025);
                            var view=g.Snapshot();
                            labels.Clear();
                            PortHud.Play(new(),labels,view);
                            Check(view.YardNumber==id+1&&view.Front.Hint.Contains(prompt)&&
                                labels.Any(l=>l.Text.Contains("EXTRACTOR"))&&labels.Any(l=>l.Text==view.Front.Hint&&
                                l.Position.Y+l.Height< -255&&l.Position.Y> -300),"pad + "+prompt);
                        }
                        g.lastYaw=-Math.PI*.5;
                        V floor=pad-axis*47-new V(0,0,63);
                        g.crates.Add(new(floor,false,4){East=east});
                        g.reserves[g.Weapon.Rule.Ammo.Id]=0;
                        Both("Ammo    X   +1 grenade");
                        var use=new GameInput(Actions:new[]{(int)'E'});
                        g.Interact(player,use,.025);
                        Check(g.crates[0].Uses==3,"collect ammunition on pad");
                        g.crates.Clear();
                        g.drops.Add(new(3000,"m4a1",floor,0,30,90,g.Time));
                        Both(east?"INCOMPATIBLE":"DELTA");
                        if(!east)
                        {
                            g.Interact(player,use,.025);
                            Check(g.Weapon.Id=="m4a1"&&g.drops.All(d=>d.Id!=3000),"collect weapon while holding pad");
                            g.Time+=.25;
                        }
                        g.drops.Clear();
                    }
                    Check(g.FirstSolid(pad,top,side).Kind==MossTarget.Ally&&g.HitExtractor(id,side,500).Before==0&&
                        Site().Hull==ExtractorHull,"friendly fire blocked");
                    Check(MetalIncome(g.yards,side)==BaseMetal+YardYield,"income starts");
                    var foe=new Bot{Id=2,IsCt=!east,Enemy=true,Health=400,Eye=pad-axis*51};
                    g.Bots.Add(foe);Tick(.1);
                    Check(Site().Locked&&Site().Disputed&&MetalIncome(g.yards,side)==BaseMetal,"contested income");
                    player.Place(scene,Strongholds.Rear(east));Tick(2*YardSeconds);
                    Check(Site().Owner==-side&&MetalIncome(g.yards,-side)==BaseMetal+YardYield,"capture intact machine");
                    g.Bots.Clear();
                    player.Place(scene,pad,Math.PI*.5);g.lastEye=player.Eye;
                    Check(g.Fire(player.Camera)&&g.contact==MossTarget.Extractor&&Site().Hull<ExtractorHull&&
                        Site().Hull>=ExtractorHull-Math.Ceiling(g.Weapon.Damage*.5),"rifle or sidearm hit");
                    int before=Site().Hull;
                    var wall=new ShelterWall(box.Low-axis*26,box.High-axis*80,0);
                    scene.Shelters=new[]{wall};
                    var blocked=g.ExposedCover(pad,side,150,240);
                    scene.Shelters=Array.Empty<ShelterWall>();
                    g.BlastCover(blocked);
                    Check(before==Site().Hull,"blast occluded by cover");
                    int stock=g.home.HQ.Metal,other=g.rival.HQ.Metal;
                    var endurance=(int[])g.endurance.Clone();
                    foe.Eye=top+axis*48;g.Bots.Add(foe);
                    void Launch(string name)
                    {
                        var gun=Kits[name];
                        g.LaunchRound(null,pad,axis,null,gun,gun.Damage);
                        g.BeginMossFrame();g.Time+=.1;g.TickRounds(player,.1);
                        Check(g.roundsInFlight.Count==0,"round reaches machine");
                    }
                    Launch("salvo");
                    Check(Site().Hull==before-180&&g.rocketHit.Kind==MossTarget.Extractor&&!g.rocketHit.Destroyed,"one direct hit, no double splash");
                    Launch("salvo");
                    Check(Site().Wrecked&&Site().Cooldown==ExtractorDelay&&Site().Lift==0&&Site().Owner==0&&g.rocketHit.Destroyed,"machine destroyed");
                    Check(foe.Health==400&&scene.CanOccupy(top)&&g.FirstContact(pad,foe.Eye,side,null,pad,null,1,1).Victim==foe,"same blast shielded, next shot unblocked");
                    Check(g.home.HQ.Metal==stock&&g.rival.HQ.Metal==other&&MetalIncome(g.yards,-side)==BaseMetal&&
                        endurance.SequenceEqual(g.endurance)&&built.Yards[id].Hull==ExtractorHull,"no bounty, no unrelated damage");
                    g.Bots.Clear();
                    var broken=g.Snapshot();
                    var json=new JsonSerializerOptions{IgnoreReadOnlyProperties=true,MaxDepth=20};
                    var data=JsonSerializer.SerializeToUtf8Bytes(new FolderMatch.World(player.Camera,broken),json);
                    var copy=JsonSerializer.Deserialize<FolderMatch.World>(data,json)!.Frame;
                    Check(data.Length<262144&&copy.Yards.All(y=>y.Valid)&&copy.Yards.SequenceEqual(broken.Yards),"wire state");
                    Tick(ExtractorDelay-.1);
                    Check(Site().Cooldown>0&&Site().Lift==0,"cooldown blocks progress");
                    player.Place(scene,Strongholds.Rear(east));Tick(11);
                    Check(Site().Wrecked&&Site().Cooldown==0&&Site().Owner==0,"no unattended repair");
                    player.Place(scene,pad);Tick(YardSeconds-.2);
                    Check(Site().Hull==0&&Site().Owner==0,"repair takes full hold");
                    Tick(.2);
                    Check(Site().Hull==ExtractorHull&&Site().Owner==side&&broken.Yards[id].Wrecked,"rebuild by either team");
                    Restart();
                    Check(!Site().Wrecked&&Site().Hull==0&&scene.CanOccupy(top)&&
                        scene.CollisionWalls.Length==scene.BreachSites.Length,"clean restart");
                }
                // Place an enemy behind a damaged machine. All heavy attacks
                // remove the machine, but it absorbs this wave until then.
                for(int w=0;w<6;w++)
                {
                    place=$"{(map.Snow?"Winter":"Port")} explosive {w}, east={east}";
                    int id=w%3;
                    V center=g.yards[id].Extractor+new V(0,0,64.03);
                    V dir=new(0,east?-1:1,0),origin=center-dir*64;
                    player.Place(scene,origin,east?Math.PI:0);g.lastEye=player.Eye;
                    var sentry=new Bot{Id=1,Health=400,Eye=center+dir*48,IsCt=!east,Enemy=true};
                    g.Bots.Add(sentry);
                    player.Place(scene,Strongholds.Rear(east));Tick(4);
                    player.Place(scene,origin,east?Math.PI:0);g.lastEye=player.Eye;
                    Check(g.HitExtractor(id,side,140).After==120,"damaged machine");
                    V burst=(center-dir*33) with{Z=25};
                    if(w==0)
                    {
                        // At this short range the overhead release can clear
                        // the roof. Aim down at the front and require the guide
                        // to predict a strike there before testing shielding.
                        player.Look(0,320);
                        var shot=g.Cast(player.Camera,side,false);
                        var predicted=g.EndOfPath(shot,side,Payload.Impact,Payloads.Fuse(Payload.Impact));
                        Check((predicted-center).Dot(dir)<-20&&predicted.Z>0&&predicted.Z<ExtractorHeight&&
                            Across(predicted,center)<ExtractorRadius*1.6,"impact forecast on near face");
                        g.ThrowTestImpact(player);
                        Check((g.flying[0].Landing-predicted).Length<.01,"impact forecast shared with throw");
                    }
                    if(w==1)g.LaunchArc(player.Camera);
                    if(w==2)
                    {
                        player.Place(scene,Strongholds.Rear(east));
                        g.home.Unit=2;g.home.Module=2;g.SendShell(g.home,origin,dir,true);
                    }
                    if(w==3)g.LaunchRound(null,origin,dir,null,WeaponMesh.Icebreaker,200);
                    if(w==4)g.StrikeDamage(new AttackWave(new(1,side,burst,burst,false,g.Time,new[]{burst},0),null),burst,player);
                    if(w==5)
                    {
                        // Each cruiser splash can remove at most 95 HP. Verify
                        // both the initial impact and the final wave's occlusion.
                        var ship=new CruiserView(1,side,0,burst,g.Time,CruiserView.Armor);
                        g.CruiserDamage(ship,burst,player);
                        Check(g.yards[id].Hull==25&&sentry.Health==400,"first missile absorbed");
                        g.CruiserDamage(ship,burst,player);
                    }
                    double dt=east?.08:.025;
                    for(int step=0;step<40&&(g.roundsInFlight.Count>0||g.shells.Count>0||g.flying.Count!=0||g.Pulse is {Burst:false});step++)
                    {
                        g.BeginMossFrame();g.Time+=dt;g.UpdateOrb(dt);g.TickLobs(player);g.TickRounds(player,dt);
                    }
                    Check(g.yards[id].Wrecked&&sentry.Health==400,$"absorbs final wave, HP={g.yards[id].Hull}, infantry={sentry.Health}");
                    Restart();
                }
            }
        }
        Console.WriteLine($"PASS {cases} extractor checks on both maps and both teams");
        return 0;
    }
}
