using System.Text.Json;

namespace CadDustLab;
public sealed partial class Combat
{
    private static int CheckBreaches()
    {
        int cases=0,walks=0;
        string place="";
        void Check(bool success,string test)
        {
            if(!success)throw new InvalidOperationException($"White Quarter / infill {place} / {test}");
            cases++;
        }
        var scene=Scene.Load(ArenaDefinition.Glacier);
        var plan=new PlanDrawing(scene.Arena).Terrain;
        var player=new Player(scene);
        Check(scene.BreachSites.Length==6,"six marked gaps");
        Check(!new BreachView(-1,0,default).Valid&&!new BreachView(0,double.NaN,default).Valid&&
              !new BreachView(0,0,new(double.PositiveInfinity,0,0)).Valid,"peer bounds");
        foreach(bool east in new[]{false,true})
        {
            var g=new Combat(scene,true,new CombatPreferences(9,1,4,10,east?Team.CT:Team.T,UiLanguage.English,false),269);
            void Start()
            {
                g.RestartRound(player,true);
                g.Time=g.freezeEnds+23;
                g.Bots.Clear();
                g.home.Unit=g.rival.Unit=0;
            }
            Start();
            double dt=east?.08:.025;
            void Shot(WeaponSpec gun,V origin,V axis)
            {
                g.LaunchRound(null,origin,axis,null,gun,gun.Damage);
                Finish();
            }
            void Finish()
            {
                for(int step=0;step<80&&(g.roundsInFlight.Count>0||g.shells.Count>0||g.flying.Count!=0||g.Pulse is {Burst:false});step++)
                {
                    g.BeginMossFrame();g.Time+=dt;g.UpdateOrb(dt);g.TickLobs(player);g.TickRounds(player,dt);
                }
                Check(g.roundsInFlight.Count==0&&g.shells.Count==0&&g.flying.Count==0&&g.Pulse is not {Burst:false},"round expires");
            }
            for(int id=0;id<scene.BreachSites.Length;id++)
            {
                place=$"{id+1}, east={east}";
                var site=scene.BreachSites[id];
                V span=site.High-site.Low,along=span.X>span.Y?new(1,0,0):new(0,1,0);
                var axis=new V(-along.Y,along.X,0)*(east?-1:1);
                var middle=((site.Low+site.High)*.5) with{Z=64.03};
                V start=middle-axis*114,end=middle+axis*114;
                double yaw=Math.Atan2(axis.X,axis.Y);
                player.Place(scene,start,yaw);g.lastEye=player.Eye;
                var closed=g.Snapshot();
                Check(closed.Breaches.Length==scene.BreachSites.Length&&closed.Breaches[id].Hull==BreachView.Strength,"intact");
                Check(closed.Walls.All(w=>w.Slot>=0)&&scene.CollisionWalls.Contains(site),"separate facility slots");
                Check(scene.CanOccupyTerrain(middle)&&!scene.CanOccupy(middle)&&!scene.CanOccupy(middle with{Z=30.03},duck:true),"solid for both stances");
                var stop=g.FirstSolid(start,end,g.Side);
                Check(stop.Kind==MossTarget.Breach&&stop.Id==id&&stop.Normal.Dot(axis)<-.99,"first surface");
                var labels=new List<ScreenLabel>();
                InspectHud.Draw(scene,closed,start,axis,new(),labels);
                Check(labels.Any(l=>l.Text=="WEAK MASONRY"),"aim hint");
                var view=new TacticalView(4,0,0).CenterAt(middle);
                CombatSnapshot Hover(CombatSnapshot f)=>f with{Field=f.Field with{View=view,Cursor=middle},
                    Front=f.Front with{Pointer=view.Plot(middle)},Sight=new[]{new Recon(middle,400)}};
                Check(plan.PassageHint(Hover(closed)).Contains("180 HP"),"command map hint");
                Check(g.Fire(player.Camera)&&g.contact==MossTarget.Breach&&g.breaches[id].Hull==BreachView.Strength,"ordinary shot stops");

                // Include endpoints close enough to share a coarse cell with
                // the closed panel. Test each segment, including the last one.
                var expanded=new ShelterWall(site.Low-new V(15.99,15.99,0),site.High+new V(15.99,15.99,64),0);
                foreach(int near in new[]{35,114})
                foreach(int side in new[]{-72,0,72})
                {
                    V a=middle-axis*near+along*side,b=middle+axis*near-along*side;
                    var route=scene.Navigation.Path(a,b);
                    Check(route.Count>0&&(route[^1]-middle).Dot(axis)>34&&Across(route[^1],b)<80,
                        $"detour ends on requested side {a} -> {b}, got {route.LastOrDefault()}");
                    bool clear=true;
                    foreach(var next in route.Append(b))
                    {
                        if(expanded.Fraction(a,next,out _)<1||site.Overlaps(next,false))clear=false;
                        a=next;
                    }
                    Check(clear,$"entire detour clears both shoulders, side={side} distance={near}");
                }

                for(int k=0;k<36;k++)player.Move(scene,1,0,false,.025,traffic:g);
                Check((player.Eye-middle).Dot(axis)<-34&&!site.Overlaps(player.Eye,false),"cannot walk through");
                player.Place(scene,start,yaw);
                var runner=new Bot{Id=1,IsCt=east,Health=100,Eye=start,Home=start,Goal=end,Role=1,
                    NextShot=1e6,NextCallAt=1e6,RequestAfter=1e6};
                // The second actor tests line of fire and blast shielding.
                var target=new Bot{Id=2,IsCt=!east,Enemy=true,Health=400,Eye=middle+axis*48};
                g.Bots.Add(target);
                var durability=(int[])g.endurance.Clone();
                int kills=g.Kills,score=g.Hits;
                Shot(Kits["comet"],start,axis);
                var cracked=g.Snapshot();
                Check(cracked.Breaches[id].Hull==112&&closed.Breaches[id].Hull==180&&scene.CollisionWalls.Contains(site),"chip without mutating prior frame");
                Check(g.ExposedCover(start-axis*100,g.Side,OrbRadius,210)==null,"outside blast radius");
                // A blast must respect another wall, even if the same round removes it.
                var previous=scene.Shelters;
                var slab=new ShelterWall(site.Low-axis*63,site.High-axis*63,0){Slot=0,Side=g.Side};
                scene.Shelters=previous.Append(slab).ToArray();
                var stopped=g.ExposedCover(start,g.Side,OrbRadius,210);
                scene.Shelters=previous;
                g.BlastCover(stopped);
                Check(g.breaches[id].Hull==112&&stopped==null,"no blast through a wall");
                g.Bots.Add(runner);
                g.Plan(runner);
                int detour=runner.Path.Count;
                Check(detour>0&&runner.RepathAt>g.Time,"active detour");
                runner.Eye=start+along*57;
                foreach(int cell in scene.BreachCells(id))runner.Avoid.Add(cell);
                Shot(Kits["salvo"],start,axis);
                var broken=g.Snapshot();
                Check(g.rocketHit.Kind==MossTarget.Breach&&g.rocketHit.Destroyed&&g.rocketHit.Health==112,"rocket hit report");
                Check(broken.Breaches[id].Hull==0&&cracked.Breaches[id].Hull==112&&!scene.CollisionWalls.Contains(site),"collapse");
                Check(target.Health==400&&g.Kills==kills&&g.Hits==score&&durability.SequenceEqual(g.endurance),"no splash or structure credit");
                Check(scene.CanOccupy(middle)&&scene.Trace(start,end)==1&&scene.Trace(end,start)==1,"passage and sight");
                Check(plan.PassageHint(Hover(broken))=="Passage open","open on command map");
                Check(plan.PassageHint(Hover(broken) with{Sight=Array.Empty<Recon>()})==plan.PassageHint(Hover(closed) with{Sight=Array.Empty<Recon>()}),"fog conceals condition");
                Check(runner.Goal==end&&runner.RepathAt==0&&runner.Avoid.Count==0,"keep orders, plan again");
                Check(!broken.Effects.Any(e=>!e.Blood&&(NearestFace(site,e.Position)-e.Position).Length<.06),"remove floating wall decals");
                Check(g.FirstContact(start,end,g.Side,null,start,null,1,1).Victim==target,"enemy behind breach");
                Shot(Kits["comet"],start,axis);
                Check(target.Health<400,"fire through opening");
                g.Bots.Remove(target);g.Bots.Remove(runner);

                for(int k=0;k<39;k++)player.Move(scene,1,0,false,.025,traffic:g);
                Check((player.Eye-middle).Dot(axis)>78,"player crosses");
                player.Place(scene,Strongholds.Rear(east));g.lastEye=player.Eye;
                g.Bots.Add(runner);
                runner.Eye=start;runner.Tasks.Add(new(end,true));g.BeginTask(runner);
                g.Plan(runner);
                Check(runner.Path.Count>0&&runner.Path.Count<detour&&runner.Path.Any(p=>site.Overlaps(p,false)),"shorter route through opening");
                for(int k=0;k<240&&!g.AtGoal(runner);k++)
                {
                    g.Time+=dt;g.UpdateBots(player,dt,k%2==0);
                }
                Check(g.AtGoal(runner)&&Across(runner.Eye,end)<65&&runner.Priority==end&&scene.CanOccupy(runner.Eye),"bot crosses");
                walks++;
                g.Bots.Clear();
                if(id==0)
                {
                    var wire=new JsonSerializerOptions{IgnoreReadOnlyProperties=true,MaxDepth=20};
                    var packet=JsonSerializer.SerializeToUtf8Bytes(new FolderMatch.World(new(start,yaw,0),broken),wire);
                    var copy=JsonSerializer.Deserialize<FolderMatch.World>(packet,wire)!.Frame;
                    Check(packet.Length<262144&&copy.Breaches.All(p=>p.Valid)&&
                        copy.Breaches.SequenceEqual(broken.Breaches),"second player snapshot");
                    labels.Clear();
                    InspectHud.Draw(scene,cracked,start,axis,new(),labels);
                    Check(labels.Any(l=>l.Text=="WEAK MASONRY"),"older render worker still sees cover");
                }
            }
            Check(scene.Navigation.BlockedPassages==null,"last wall clears obstruction cache");
            Start();
            Check(g.breaches.All(p=>p.Hull==BreachView.Strength)&&scene.CollisionWalls.Count(s=>s.Slot<0)==6,"match reset");
            for(int i=0;i<4;i++)
            {
                var wall=scene.BreachSites[i];
                var axis=(wall.High.X-wall.Low.X>100?new V(0,1,0):new V(1,0,0))*(east?1:-1);
                var middle=((wall.Low+wall.High)*.5) with{Z=64.03};
                var start=middle-axis*114;
                player.Place(scene,start,Math.Atan2(axis.X,axis.Y));g.lastEye=player.Eye;
                V flank=new(-axis.Y,axis.X,0);
                var shielded=new Bot{Id=1,IsCt=!east,Enemy=true,Eye=middle+axis*43,Health=200};
                var exposed=new Bot{Id=2,IsCt=!east,Enemy=true,Eye=middle-axis*46+flank*40,Health=200};
                g.Bots.Add(shielded);g.Bots.Add(exposed);
                if(i==0){g.ThrowTestImpact(player);Finish();Check(!g.HasOrb,"hand grenade consumed");}
                if(i==1){g.LaunchArc(player.Camera);Finish();}
                if(i==2)
                {
                    player.Place(scene,Strongholds.Rear(east));
                    g.home.Unit=2;g.home.Module=2;g.SendShell(g.home,start,axis,true);Finish();g.home.Unit=0;
                }
                if(i==3)Shot(WeaponMesh.Icebreaker,start,axis);
                Check(g.breaches[i].Hull==0&&scene.Trace(start,middle+axis*114)==1,$"heavy weapon #{i}, HP={g.breaches[i].Hull}");
                Check(shielded.Health==200&&exposed.Health<200,$"blast #{i} shielded={shielded.Health} exposed={exposed.Health}");
                g.Bots.Clear();
            }
            // Four hold orders, two on either side. An incoming blast opens
            // the gate after the squad has already started its detour.
            Start();g.autoEconomy=false;
            player.Place(scene,Strongholds.Rear(east));g.lastEye=player.Eye;
            var gate=scene.BreachSites[4];
            V at=((gate.Low+gate.High)*.5) with{Z=64.03};
            V alongGate=gate.High.X-gate.Low.X>100?new(1,0,0):new(0,1,0);
            V through=new(-alongGate.Y,alongGate.X,0);
            var positions=new V[4];
            for(int j=0;j<4;j++)
            {
                V offset=alongGate*((j-1.5)*39),direction=through*((j%2==0)==east?1:-1);
                V a=at+offset+direction*67;
                var b=new Bot{Id=j+1,Eye=a,Home=a,IsCt=east,Health=100,Role=1,NextShot=1e6,NextCallAt=1e6,RequestAfter=1e6};
                positions[j]=at+offset-direction*114;
                g.Bots.Add(b);b.Tasks.Add(new(positions[j],true));g.BeginTask(b);
            }
            int overlaps=0;
            for(int step=0;step<520&&!g.Bots.All(g.AtGoal);step++)
            {
                if(step==9)
                {
                    var p=(at-through*36) with{Z=3};
                    var wave=new AttackWave(new(1,g.Side,p,p,false,g.Time,new[]{p},0),null);
                    g.StrikeDamage(wave,p,player);
                    Check(g.breaches[4].Hull==0&&g.Bots.All(b=>b.RepathAt==0),"air strike opens route during orders");
                }
                double stepTime=step%2==0?.032:.048;
                g.Time+=stepTime;g.UpdateBots(player,stepTime,step%2==0);
                foreach(var b in g.Bots)
                    if(!scene.CanOccupy(b.Eye)||g.Bots.Any(peer=>peer!=b&&Across(peer.Eye,b.Eye)<31.97&&SameLevel(peer.Eye,false,b.Eye)))
                        overlaps++;
            }
            Check(overlaps==0&&g.Bots.All(b=>g.AtGoal(b)&&b.Priority==positions[b.Id-1]),"squad keeps all orders");
            walks+=4;
            var last=scene.BreachSites[^1];
            V blast=((last.Low+last.High)*.5) with{Z=8};
            blast+=last.High.X-last.Low.X>100?new V(0,31,0):new V(31,0,0);
            var ship=new CruiserView(1,g.Side,0,blast,g.Time,CruiserView.Armor);
            g.CruiserDamage(ship,blast,player);
            Check(g.breaches[^1].Hull is >0 and <180,"cruiser chips infill");
            g.CruiserDamage(ship,blast,player);
            Check(g.breaches[^1].Hull==0,"second cruiser blast clears it");
            g.rival.Integrity=0;
            g.UpdateRound(player,dt,false);
            var outcome=g.Snapshot();
            Check(g.MatchComplete&&outcome.Breaches[4].Hull==0,"keep final world at victory");
            g.BreakPanel(0,at,500);
            Check(g.breaches[0].Hull==180,"no late damage after match");
            g.RestartRound(player,true);
            Check(!g.MatchComplete&&g.breaches.All(p=>p.Hull==180)&&outcome.Breaches[4].Hull==0&&
                  g.bursts.Count==0&&g.effects.Count==0&&!scene.CanOccupy(at),"new match restores cover and clears effects");
        }
        Console.WriteLine($"White Quarter infill: {cases} checks, {walks} physical crossings");
        return 0;
    }
}
