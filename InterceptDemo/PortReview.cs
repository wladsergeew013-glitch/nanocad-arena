using System.Drawing.Imaging;

namespace CadDustLab;

internal sealed partial class GameWindow
{
    // Use the ordinary renderer, including visibility, HUD, fog and tactical
    // projection. No illustration is substituted for a frame from the map.
    internal void PortReview(string folder)
    {
        Directory.CreateDirectory(folder);
        using var bitmap=new Bitmap(1280,720);
        using var g=Graphics.FromImage(bitmap);
        var map=Scene.Load(ArenaDefinition.Port);
        var soldier=new Player(map);
        var game=new Combat(map,true);
        game.RestartRound(soldier);
        var view=game.Snapshot() with {Time=16,Freeze=0,Notice=""};
        using var log=new StreamWriter(Path.Combine(folder,"port.txt"));
        if(Environment.GetEnvironmentVariable("INTERCEPT_PORT_BENCH")=="1")
        {
            // Fixed, unobstructed view, single process, same projection and paint as the EXE.
            map.HideInterface=true;
            var display=new DisplayProjection();
            var watch=new System.Diagnostics.Stopwatch();
            var eye=new V(4810,4176,64.03);
            var camera=new CameraPose(eye,-Math.PI/2,-.019);
            foreach(int count in new[]{0,6,24,64})
            {
                var patrol=Enumerable.Range(0,count).Select(i=>new ActorView(31+i,
                    new V(3220-i/12*115,4176+(i%12-5.5)*77+i/12*7,64.03),i%4>1,.13,0,false)
                {
                    Life=100,Speed=80,Suit=i%3,Medic=i%9==4,Engineer=i%9==5,
                    Kit=(i%3) switch{0=>"mp5",2=>"cyclone",_=>"galil"},Heading=Math.PI/2+.24
                }).ToArray();
                var test=view with {PlayerEye=eye,PlayerYaw=camera.Yaw,Actors=patrol,TeamColorOutlines=false};
                List<double> samples=new();
                int polys=0;
                for(int frame=0;frame<76;frame++)
                {
                    for(int i=0;i<patrol.Length;i++)patrol[i]=patrol[i] with {WalkPhase=frame*.027};
                    watch.Restart();
                    var proj=display.Draw(map,16,camera,test);
                    canvas.Paint(g,proj,false,null);
                    watch.Stop();
                    if(frame>=28)samples.Add(watch.Elapsed.TotalMilliseconds);
                    if(frame==75)polys=proj.Polygons.Count(p=>p.FaceId is <=-2031 and >=-2094);
                }
                samples.Sort();
                log.WriteLine($"soldiers={count} faces={polys} median={samples[24]:F2}ms p95={samples[45]:F2}ms");
            }
            return;
        }
        void Save(string key,Frame frame)
        {
            canvas.Paint(g,frame,false,null);
            bitmap.Save(Path.Combine(folder,key+".png"),ImageFormat.Png);
            log.WriteLine($"{key}  {frame.Polygons.Count} polygons");
        }
        void Look(string key,V at,V toward,bool foot=false)
        {
            V eye=foot?map.GroundNear(at):at;
            if(foot&&(!map.CanOccupy(eye)||(eye-at).Length>180))
                throw new InvalidDataException(key+" blocked at "+eye);
            var d=toward-eye;
            double yaw=Math.Atan2(d.X,d.Y),pitch=Math.Asin(d.Unit.Z);
            var pose=new CameraPose(eye,yaw,pitch);
            map.HideInterface=!foot;
            Save(key,map.Render(16,pose,foot?view with{PlayerEye=eye,PlayerYaw=yaw}:null));
            map.HideInterface=false;
            log.WriteLine($"eye {eye} / {yaw:F2} {pitch:F2}");
        }
        Look("bay",new(-1617,3812,737),new(486,1646,141));
        Look("port-17",new(3780,4066,881),new(575,1833,96));
        Look("harbor",new(-732,214,1242),new(1216,1865,112));
        Look("quays",new(1160,4312,1808),new(806,990,30));
        Look("approach",new(-2224,1513,583),new(624,2210,103));
        Look("ship",new(2238,745,64),new(1607,1362,110),true);
        Look("fracture",new(3080,2326,252),new(3390,1519,225));
        Look("drydock",new(3064,2873,278),new(2204,1946,205));
        Look("stern",new(-398,2937,64),new(-735,2945,105),true);
        Look("terminal",new(74,588,64),new(974,995,132),true);
        Look("pier",new(432,2888,64),new(590,1420,139),true);
        view=view with{LeftHanded=true};
        Look("left",new(432,2888,64),new(590,1420,139),true);
        view=view with{LeftHanded=false};
        Look("salt",new(-1493,3301,64),new(-496,2490,92),true);
        Look("wreck",new(126,2429,64),new(-732,2401,113),true);
        Look("beach",new(4402,3127,64),new(5408,3296,125),true);
        Look("customs",new(-2321,576,64),new(-1994,683,96),true);
        Look("trawler",new(5207,3074,64),new(4866,3572,104),true);
        Look("depot",new(-1837,-313,64),new(-861,-138,105),true);
        Look("refinery",new(1572,-1648,64),new(850,-2080,108),true);
        Look("entry",Strongholds.Approach(false),new(-1036,982,150),true);
        Look("east",Strongholds.Approach(true),new(2675,1424,107),true);
        var overview=view with{Field=view.Field with{Open=true,View=new TacticalView(0,0,0)}};
        Save("plan",map.Render(16,soldier.Camera,overview));
        var port=new TacticalView(2,0,0).CenterAt(new V(1095,2220,0));
        Save("plan-piers",map.Render(16,soldier.Camera,overview with{Field=overview.Field with{View=port}}));
        DrawBriefing(g);
        bitmap.Save(Path.Combine(folder,"menu.png"),ImageFormat.Png);
        var previousPlan=plan;
        LobbyKey(Keys.H,false);LobbyKey(Keys.Down,false);LobbyKey(Keys.Right,false);
        LobbyKey(Keys.Down,false);LobbyKey(Keys.Left,false);
        DrawBriefing(g);
        bitmap.Save(Path.Combine(folder,"difficulty-menu.png"),ImageFormat.Png);
        LobbyKey(Keys.Escape,false);
        if(difficultyEditor!=null||plan!=previousPlan)throw new InvalidOperationException("Difficulty cancel changed the match");

        // Project the same patrol at either side of the old detail transitions.
        // Each strip is the centre of a real 3200 x 1800 frame, at native scale.
        using(var lens=new Canvas())
        {
            lens.Resize(new Size(3200,1800));
            map.HideInterface=true;
            foreach(bool machines in new[]{true,false})
            {
                var patrol=Enumerable.Range(0,6).Select(i=>new ActorView(31+i,
                    new V(3220,4176+(i-2.5)*79,64.03),machines,.13,0,false)
                {
                    Life=100,Speed=80,Suit=i<3?i:i==3&&machines?3:1,Medic=i==4,Engineer=i==5,
                    Kit=i switch{0=>"mp5",2=>"cyclone",3=>"knife",4=>"moss",_=>"galil"},
                    Heading=Math.PI/2+new double[]{.23,-.26,.45,-.58,.22,-.29}[i]
                }).ToArray();
                var name=machines?"range-collective":"range-dominion";
                using var sheet=new Bitmap(1152,918);
                using var pen=Graphics.FromImage(sheet);
                int y=0;
                foreach(var (distance,h) in new[]{(626,216),(654,210),(892,172),(1216,128),(1252,104),(1696,88)})
                {
                    var eye=new V(3220+distance,4176,64.03);
                    var camera=new CameraPose(eye,-Math.PI/2,Math.Atan2(-27,distance));
                    var frame=map.Render(16,camera,view with
                    {
                        Actors=patrol,PlayerEye=eye,PlayerYaw=camera.Yaw,TeamColorOutlines=false
                    });
                    var saved=pen.Save();
                    pen.SetClip(new Rectangle(0,y,sheet.Width,h-2));
                    pen.TranslateTransform((sheet.Width-3200)/2,y+h/2-900);
                    lens.Paint(pen,frame,false,null);
                    pen.Restore(saved);
                    y+=h;
                    log.WriteLine($"{name} {distance}  {frame.Polygons.Count(p=>p.FaceId is <=-2031 and >=-2036)} infantry polygons");
                }
                sheet.Save(Path.Combine(folder,name+".png"),ImageFormat.Png);
            }
            // All eight chassis, on either side of the former substitution.
            // Keep the side guns fitted so a lost module is immediately visible.
            const int tile=324, strip=172;
            using var fleet=new Bitmap(tile*4,strip*6);
            using var painter=Graphics.FromImage(fleet);
            int row=0;
            foreach(bool machines in new[]{false,true})
            foreach(int distance in new[]{1750,2280,3150})
            {
                for(int unit=1;unit<=4;unit++)
                {
                    var column=new BaseView(machines,0,0,0,0,unit,
                        new V(3220,4176,unit==3?107:64),Combat.HullCapacity(unit))
                    {
                        VehicleId=unit,Course=.73,Azimuth=.29,Travel=19,Elevation=.09,
                        Fitted=Rig.Bastion(unit,machines)?Rig.StandardArms:
                            unit==1?default:new Rig(new(0,1),new(1,1),new(2,1),default,new(2,1))
                    };
                    var eye=new V(3220+distance,4176,280);
                    var camera=new CameraPose(eye,-Math.PI/2,Math.Atan2((unit==3?175:55)-280,distance));
                    var frame=map.Render(16,camera,view with
                    {
                        OtherVehicles=new[]{column},Actors=Array.Empty<ActorView>(),PlayerEye=eye,PlayerYaw=camera.Yaw
                    });
                    int polys=frame.Polygons.Count(p=>p.FaceId==(machines?-5010:-5011));
                    log.WriteLine($"convoy east={machines} {unit} {distance} {polys} vehicle polygons");
                    if(polys<70)throw new InvalidDataException("Missing chassis "+unit);
                    var saved=painter.Save();
                    int columnX=(unit-1)*tile;
                    painter.SetClip(new Rectangle(columnX,row,tile-2,strip-2));
                    painter.TranslateTransform(columnX+tile/2-1600,row+strip/2-900);
                    lens.Paint(painter,frame,false,null);
                    painter.Restore(saved);
                }
                row+=strip;
            }
            fleet.Save(Path.Combine(folder,"range-vehicles.png"),ImageFormat.Png);
            map.HideInterface=false;
        }

        foreach(var side in new[]{Team.T,Team.CT})
        {
            var drill=new Combat(map,true,new CombatPreferences(9,1,4,10,side,UiLanguage.Russian,false),16044);
            drill.CruiserReview(new Player(map),Save,log);
        }
        // A reproducible hands-off match. Capture actual skirmishes with an
        // observer camera, without moving units or triggering weapons.
        var battle=new Combat(map,true,new CombatPreferences(9,1,4,10,Team.T,UiLanguage.Russian,false),16044);
        battle.RestartRound(soldier,true);
        map.HideInterface=true;
        var coast=new PlanDrawing(ArenaDefinition.Port).Terrain.Coast!;
        double next=0;
        int taken=0;
        for(int tick=0;tick<150*40&&!battle.MatchComplete&&taken<12;tick++)
        {
            battle.Advance(soldier,default,.025);
            if(!battle.CanFight||battle.Time<next)continue;
            foreach(var bot in battle.Bots)
            {
                if(!bot.Alive||bot.Eye.Y<604||battle.Time-bot.FiredAt>.024)continue;
                var kind=coast.At(bot.Eye.X,bot.Eye.Y);
                if(kind is Harbor.Soil.Yard or Harbor.Soil.Sand or Harbor.Soil.Road)continue;
                var aim=(bot.AimPoint-bot.Eye) with{Z=0};
                if(aim.Length<82)continue;
                var side=new V(aim.Unit.Y,-aim.Unit.X,0)*(taken%2==0?1:-1);
                var eye=bot.Eye-aim.Unit*126+side*96+new V(0,0,taken%3==0?89:33);
                if(map.Trace(bot.Eye,eye)<.999)continue;
                var toward=bot.Eye+aim.Unit*150-new V(0,0,9);
                var v=toward-eye;
                var camera=new CameraPose(eye,Math.Atan2(v.X,v.Y),Math.Asin(v.Unit.Z));
                var shot=battle.Snapshot();
                var observer=shot with{Field=shot.Field with{Open=false},SpectatorMode=0,Menu=-1};
                Save($"battle-{++taken:00}",map.Render(battle.Time,camera,observer));
                log.WriteLine(FormattableString.Invariant($"match seed 16044 time {battle.Time:F3} / {kind} / bot {bot.Id} @ {bot.Eye}"));
                next=battle.Time+7;
                break;
            }
        }
        if(taken==0)throw new InvalidOperationException("No contact on the waterfront.");
    }
}

public sealed partial class Combat
{
    internal void CruiserReview(Player pilot,Action<string,Frame> save,StreamWriter log)
    {
        RestartRound(pilot,true);
        Time=freezeEnds+5;autoEconomy=false;Bots.Clear();home.Unit=rival.Unit=0;
        var center=new V(888,1395,64.03);
        pilot.Place(scene,center-new V(175,0,0),0);lastEye=pilot.Eye;
        var enemy=new Bot{Id=8,Enemy=true,IsCt=Side>0,Eye=center,Health=300,WeaponId="ak47"};
        Bots.Add(enemy);
        if(!DispatchCruiser(center,null))throw new InvalidOperationException("No patrol");
        previousFrame=Time;Time+=CruiserView.Entry+.01;CruiserTick(pilot);
        var tag=Side>0?"dominion":"collective";
        for(int i=1;i<=38;i++)
        {
            previousFrame=Time;
            Time+=.025;
            enemy.Eye=center+new V(0,37*Math.Sin(i*.05),0);
            trails.RemoveAll(s=>Time-s.Time>=s.Duration);
            CruiserTick(pilot);
            if(i is not (8 or 13 or 19))continue;
            var ship=cruiser!.Value;var pose=ship.Pose(Time);
            void View(string key,V at,V aim)
            {
                var d=(aim-at).Unit;
                var camera=new CameraPose(at,Math.Atan2(d.X,d.Y),Math.Asin(d.Z));
                scene.HideInterface=true;
                var snap=Snapshot() with{PlayerEye=at,PlayerYaw=camera.Yaw,Menu=-1};
                save("cruiser-"+tag+"-"+key,scene.Render(Time,camera,snap));
                log.WriteLine($"cruiser {tag} {key} {snap.Flights.Length} rockets, {trails.Count} tracers, target HP {enemy.Health}");
            }
            if(i==8)View("stern",pose.Point(-326,276,173),pose.Point(-20,0,-12));
            if(i==13)View("broadside",pose.Point(235,437,-211),pose.Point(12,0,-73));
            if(i==19)View("ground",center+new V(0,Side*132,16),pose.Point(0,0,-90));
        }
        scene.HideInterface=false;
    }
}
