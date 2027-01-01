namespace CadDustLab;

public sealed partial class Combat
{
    private static int CheckDirectFire()
    {
        foreach(var map in new[]{ArenaDefinition.Port,ArenaDefinition.Glacier})
        {
            var scene=Scene.Load(map);
            foreach(bool east in new[]{false,true})
            {
                CheckEnemyTuning(scene,east);
                int count=0;
                void Check(bool success,string label)
                {
                    if(!success)throw new InvalidOperationException($"{map.Name(UiLanguage.English)} {east} / {label}");
                    count++;
                }
                var g=Range(scene,east,out var p);
                V axis=new(1,0,0),origin=new(-2950,1320,900);
                Bot Target(double distance)=>new(){Id=42,IsCt=!east,Enemy=true,Health=900,Vest=0,
                    WeaponId="galil",Eye=origin+axis*(distance+13)+new V(0,0,22)};
                foreach(var kit in Catalog.Where(Discharge.Direct))
                {
                    var b=Target(5100);
                    g.Bots.Add(b);
                    ShotReport shot=default;
                    g.DirectRound(ref shot,null,null,origin,axis,kit,0);
                    Check(shot.Kind==MossTarget.Actor&&shot.Loss>0&&b.Health==900-shot.Loss,
                        $"{kit.Id} at 142 m, {shot.Kind} / {shot.Distance}");
                    Check((g.trails[^1].End-(origin+axis*5100)).Length<.001,"real end of tracer "+kit.Id);
                    g.Bots.Clear();
                }
                // The instantaneous round samples the current posture. The prior
                // step matters to travelling missiles only, even when tracking sideways.
                foreach(double metres in new[]{14d,61d,142d,200d})
                {
                    var runner=Target(metres*36);
                    g.Bots.Add(runner);
                    V line=runner.Eye;
                    foreach(int step in new[]{-4,-3,-2,-1,0,1,2,3,4})
                    {
                        V old=line+new V(0,(step-1)*43,0);
                        g.mossEyes[runner]=old;
                        runner.Eye=line+new V(0,step*43,0);
                        double start=runner.Health;
                        ShotReport moving=default;
                        V aim=(runner.Eye-new V(0,0,22)-origin).Unit;
                        V past=(old-new V(0,0,22)-origin).Unit;
                        g.DirectRound(ref moving,null,null,origin,past,Kits["galil"],0);
                        Check(moving.Kind!=MossTarget.Actor&&runner.Health==start,"no ghost hit at previous position");
                        moving=default;
                        g.DirectRound(ref moving,null,null,origin,aim,Kits["galil"],0);
                        var expected=origin+aim*(metres*36/aim.X);
                        Check(moving.Kind==MossTarget.Actor&&moving.Loss>0&&runner.Health==start-moving.Loss,
                            $"crossing target {metres} m / {step}");
                        Check((expected-g.trails[^1].End).Length<.001,"moving hit and tracer agree");
                    }
                    g.Bots.Clear();g.mossEyes.Clear();g.trails.Clear();
                }
                foreach(string id in new[]{"m3","xm1014","mp5","glock"})
                {
                    var model=Kits[id];
                    double limit=Discharge.Engage(model);
                    var worker=new Bot{Id=33,Role=3,Eye=origin,Heading=Math.PI/2,WeaponId=id,Magazine=model.Magazine,
                        IsCt=east,Health=100,AimPoint=origin+axis*(limit+1)};
                    int magazine=worker.Magazine;
                    g.trails.Clear();
                    g.BotBurst(worker,BotSkills[3],p,null,limit+1,0);
                    Check(worker.Magazine==magazine&&worker.Burst==0&&g.trails.Count==0,"out of range / "+id);
                    g.BotBurst(worker,BotSkills[3],p,null,limit-3,0);
                    Check(g.trails.Count==0,"previous sample still out of range / "+id);
                    worker.AimPoint=origin+axis*limit;
                    g.BotBurst(worker,BotSkills[3],p,null,limit,0);
                    Check(worker.Magazine==magazine-1&&g.trails.Count==model.Pellets,"fire at efficient boundary / "+id);
                    Check(g.trails.Any(t=>(t.End-origin).Length>limit+1),"flight continues / "+id);
                    g.trails.Clear();
                }
                g.home.Unit=1;g.home.Hull=HullCapacity(1);
                g.home.Course=g.home.Azimuth=g.home.Elevation=0;
                g.home.GearSet=default;
                // The buggy sits on the actual road, so find a clear incline
                // for both alternating barrels rather than shooting through a crane.
                bool clear=false;
                for(int y=-2250;y<3300&&!clear;y+=40)
                {
                    origin=new V(-2950,y,900);
                    g.home.Position=origin with{Z=64.03};
                    var frame=g.FrameFor(g.home,east);
                    clear=scene.CanOccupy(g.home.Position)&&scene.Trace(origin,origin+axis*7250)==1;
                    foreach(int h in new[]{-1,1})
                    foreach(int d in new[]{16,45,46,90,150,200})
                        clear&=scene.Trace(frame.World(Model(g.home,east).Tip(0,h)),origin+axis*(d*36))==1;
                }
                Check(clear,"clear shooting lane");
                var blocker=Target(340);
                double firstLoss=0;
                foreach(double metres in new[]{16d,45d,46d,90d,150d,200d})
                {
                    var bot=Target(metres*36);
                    g.Bots.Add(bot);
                    var focus=g.Focus(origin,origin+axis*FlightRules.Primary(1));
                    Check(focus.Actor==bot,"in reticle "+metres);
                    g.CabinPulse(focus);
                    double loss=900-bot.Health;
                    Check(loss>0&&(g.trails[^1].End-focus.Point).Length<.05,$"scout at {metres} m / {g.contact} / {g.trails[^1].End.X} / {focus.Point.X}");
                    if(firstLoss==0)firstLoss=loss;
                    if(metres>=90)Check(loss<firstLoss,"falloff");
                    var muzzle=g.FrameFor(g.home,east).World(Model(g.home,east).Tip(g.home.Module,-g.home.Hand));
                    blocker.Eye=muzzle+(focus.Point-muzzle).Unit*230+new V(0,0,22);
                    blocker.IsCt=east;blocker.Enemy=false;g.Bots.Add(blocker);
                    g.CabinPulse(focus);
                    Check(g.contact==MossTarget.Ally&&bot.Health==900-loss&&blocker.Health==900&&
                        (g.trails[^1].End-muzzle).Length<230,$"friendly crosses muzzle / {metres} / {g.contact}");
                    g.Bots.Clear();
                }
                g.home.Unit=0;
                var wall=new ShelterWall(origin+new V(385,-30,-70),origin+new V(396,30,70),0){Slot=2,Side=-g.Side};
                scene.Shelters=new[]{wall};g.endurance[2]=215;
                g.Bots.Add(Target(460));
                ShotReport guarded=default;
                g.DirectRound(ref guarded,null,null,origin,axis,Kits["phase"],0);
                Check(guarded.Kind==MossTarget.Facility&&guarded.Remaining==101&&g.Bots[0].Health==900&&
                    Math.Abs(g.trails[^1].End.X-wall.Low.X)<.001,"laser stops on cover");
                scene.Shelters=Array.Empty<ShelterWall>();g.Bots.Clear();
                g.rival.Unit=2;g.rival.Hull=HullCapacity(2);g.rival.Position=origin+axis*730;
                var toward=(UnitCenter(g.rival)-origin).Unit;
                ShotReport noPen=default;
                g.DirectRound(ref noPen,null,null,origin,toward,Kits["ak47"],0);
                Check(noPen.Kind==MossTarget.Hull&&noPen.Stopped&&noPen.Loss==0,"armour no penetration");
                ShotReport pen=default;g.DirectRound(ref pen,null,null,origin,toward,Kits["phase"],0);
                Check(pen.Kind==MossTarget.Hull&&!pen.Stopped&&pen.Loss>0,"disintegrator vs hull");
                if(!east)
                {
                    g.factory=origin+axis*150;g.factoryHull=260;
                    ShotReport assembly=default;
                    g.DirectRound(ref assembly,null,null,origin+new V(0,25,11),axis,Kits["phase"],0);
                    Check(assembly.Kind==MossTarget.Factory&&g.factoryHull==146,"assembly roof");
                }

                foreach(bool lab in new[]{false,true})
                {
                    g=Range(scene,east,out p);
                    var h=g.rival.HQ;
                    h.Expansion=lab?Purchase.Lab:Purchase.Works;h.Duration=1;h.Builder=0;
                    g.BuildCampus(g.rival,null,1);
                    int slot=CampusSlot(!east,lab);
                    V center=CampusPad(slot),front=new(east?1:-1,0,0);
                    V muzzle=center+front*178+new V(0,0,57);
                    Check(g.endurance[slot]==CampusHull(lab,1)&&g.HasWall(slot,-g.Side),"completed building");
                    var edge=lab?center+new V(0,0,138):center-front*54+new V(0,30,148);
                    var roof=g.FirstSolid(edge+new V(0,0,150),edge,g.Side);
                    Check(roof.Kind==MossTarget.Facility&&roof.Id==slot,"can hit the roof");
                    ShotReport friendly=default;
                    g.DirectRound(ref friendly,new Bot{Id=8,IsCt=!east},null,muzzle,front*-1,Kits["ak47"],0);
                    Check(g.endurance[slot]==CampusHull(lab,1)&&friendly.Loss==0,"own building protected");
                    ShotReport beam=default;
                    g.DirectRound(ref beam,null,null,muzzle,front*-1,Kits["phase"],0);
                    Check(beam.Loss==114&&beam.Remaining==g.endurance[slot],$"facade / {beam.Kind} {beam.Distance}");
                    int before=g.endurance[slot];
                    g.LaunchRound(null,muzzle,front*-1,null,Kits["salvo"],118);
                    g.Time+=.2;g.TickRounds(p,.2);
                    Check(g.endurance[slot]==before-180,"rocket applied once");
                    g.home.Unit=2;g.home.Hull=HullCapacity(2);g.home.GearSet=default;
                    for(int i=0;i<4&&g.endurance[slot]>0;i++)
                    {
                        before=g.endurance[slot];
                        g.SendShell(g.home,muzzle,front*-1,true);
                        g.Time+=.22;g.TickRounds(p,.22);
                        Check(g.endurance[slot]==Math.Max(0,before-155),"cannon applied once");
                    }
                    Check(g.endurance[slot]==0&&!scene.Shelters.Any(w=>w.Slot==slot)&&g.debris.Any(d=>d.Slot==slot)&&
                        (lab?h.Lab:h.Works)==0,"disabled, no collision, rubble");
                }
                Console.WriteLine($"PASS {map.Name(UiLanguage.English)} east={east} / {count} direct fire, buggy, cover and demolition checks");
            }
        }
        return 0;
    }
}
