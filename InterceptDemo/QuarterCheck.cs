using System.Drawing.Imaging;
namespace CadDustLab;
internal sealed partial class GameWindow
{
    private void VerifyQuarter(string folder,Action<string> save)
    {
        static void Check(bool ok,string step){if(!ok)throw new InvalidOperationException(step);}
        var g=game.Snapshot();
        var camera=player.Camera;
        int routes=0;
        foreach(var at in scene.TerroristSpawns.Concat(scene.CounterSpawns).Concat(g.Sectors.Select(s=>s.Center)).Concat(g.Grid.Select(n=>n.Point)))
        {
            Check(scene.CanOccupy(at)&&scene.TryWalk(at,default,out var grounded)&&Math.Abs(at.Z-grounded.Z)<1,"Standing space "+at);
            Check(scene.Navigation.Path(at,Strongholds.Approach(false)).Count>0,"No path "+at);
            routes++;
        }
        foreach(var view in new[]{("canal",new V(871,-50,64.03),0d),("town",new V(78,366,64.03),1.10),("street",new V(-489,594,64.03),-.4)})
        {
            var eye=scene.GroundNear(view.Item2);
            var shot=new CameraPose(eye,view.Item3,.014);
            frame=scene.Render(2,shot,g with{PlayerEye=eye,PlayerYaw=shot.Yaw,Time=12,Freeze=0,Notice=""});save(view.Item1);
        }
        using var level=typeof(Scene).Assembly.GetManifestResourceStream(ArenaDefinition.Glacier.SceneResource)!;
        using var parsed=System.Text.Json.JsonDocument.Parse(level);
        var rooms=Winter.ReadRooms(parsed.RootElement);
        Check(rooms.Length==12&&rooms.Distinct().Count()==12,$"Expected twelve distinct winter interiors, found {rooms.Length}");
        int bays=0;
        foreach(var room in rooms)
        {
            V At(double x,double y)=>new(room.X+x,room.Y+y,64.03);
            var p=At(-48,160);
            var path=scene.Navigation.Path(p,At(496,160));
            Check(path.Any(v=>Math.Abs(v.X-room.X-224)<60&&Math.Abs(v.Y-room.Y-160)<65),"Bot bypass "+p);
            for(int i=0;i<68;i++)
            {
                Check(scene.TryWalk(p,new V(8,0,0),out p)&&Math.Abs(p.Z-64)<.1,"Door blocked "+room);
            }
            Check(scene.Trace(At(224,160),At(224,160) with{Z=250})<.99,"Missing roof");
            foreach(int side in new[]{-1,1})
            {
                int clear=0;
                foreach(int x in new[]{124,324})
                {
                    var eye=At(x,160+99*side);
                    var ray=new V(0,128*side,0);
                    Check(scene.Trace(eye,eye+ray)>.999&&scene.Trace(eye+ray,eye)>.999,"Window blocked "+eye);
                    Check(scene.TryStance(eye,true,true,out var low),"Cannot duck "+eye);
                    bool open=scene.Trace(low,low+ray)>.999;
                    Check((scene.Trace(low+ray,low)>.999)==open,"Window mismatch");
                    if(open)clear++;
                    Check(!scene.CanOccupy(At(x,160+150*side)),"Walk through sill");
                    bays++;
                }
                Check(clear==1,$"Broken crouch cover at {room}, facade {side}, clear windows {clear}");
                var post=At(224,160+80*side);
                Check(scene.Trace(post,post+new V(0,135*side,0))<.999,"Missing pier");
            }
        }
        foreach(var at in new[]{new V(-636,957,30.03),new V(-836,957,30.03),new V(-836,957,64.03),new V(-736,957,64.03)})
            new Combat(scene,true).TestBay(new Player(scene),at,at.X==-636||at.X==-836&&at.Z>60);
        foreach(var view in new[]{("inside",new V(-771,1052,64.03),Math.PI+.24),
            ("entry",new V(-1144,973,64.03),1.2),("cover",new V(-636,947,30.03),Math.PI+.08)})
        {
            var shot=new CameraPose(view.Item2,view.Item3,0);
            frame=scene.Render(10,shot,g with{PlayerEye=shot.Eye,PlayerYaw=shot.Yaw,Time=12,Freeze=0,Notice=""});save(view.Item1);
        }
        var flags=g.Sectors.ToArray();
        flags[0]=flags[0] with{Owner=1,Lift=.72,Contested=true,Capturing=-1};
        var a=g with{Time=11,Freeze=0,Notice="",Sectors=flags};
        var b=a with{Time=12,Economy=a.Economy with{Home=a.Economy.Home with{Alert=true}}};
        var ad=new Adviser();
        Check(ad.Read(g)==null&&ad.Read(a)!=null&&ad.Read(b)==null&&ad.Read(b with{Time=13})==null&&ad.Read(b with{Time=13.35})?.Priority==4,"Alert priority");
        Check(ad.Read(b with{Time=19})==null,"Repeat alert");
        var done=b with{Time=20,Economy=b.Economy with{Home=b.Economy.Home with{Mask=1<<7}}};
        Check(ad.Read(done)?.Key=="tech7","Research call");
        var map=a with{Field=a.Field with{Open=true}};
        frame=scene.Render(11,camera,map);save("glacier-map");
        Directory.CreateDirectory(Path.Combine(folder,"radio"));
        var result=new List<string>{$"{rooms.Length} halls, {bays} windows, stance, cover, routes, 4 live shots OK"};
        foreach(bool machine in new[]{false,true})
        {
            string code=machine?"kontur":"mira";
            var industry=machine?new Industry(g.Economy.Rival,g.Economy.Home,0):g.Economy;
            var state=g with{Economy=industry,PlayerTeam=machine?Team.CT:Team.T,Time=10,Freeze=0,Notice=""};
            adviser.Clear();adviser.Read(state);
            var next=state with{Time=11,Economy=industry with{Home=industry.Home with{Alert=true}}};
            var note=adviser.Read(next)!;
            RadioVoice.Clip voice;
            try{voice=RadioVoice.Synthesize(note.Line,machine,UiLanguage.Russian);}
            catch(Exception e) when(e is NotSupportedException or System.Runtime.InteropServices.COMException)
            {result.Add(code+" text only, missing speech");continue;}
            Check(voice.Levels.Max()>.6&&voice.Levels.Length>20,"Local speech");
            File.WriteAllBytes(Path.Combine(folder,"radio",code+".wav"),voice.Wave);
            result.Add(code+" "+voice.Levels.Length+" samples");
            frame=scene.Render(11,camera,next);
            using var back=new Bitmap(1280,720);
            using(var gg=Graphics.FromImage(back))canvas.Paint(gg,frame,false,null);
            using var screen=new Bitmap(1280,720);
            using var paint=Graphics.FromImage(screen);
            for(int i=0;i<75;i++)
            {
                double t=i/25d;
                paint.DrawImageUnscaled(back,0,0);
                DrawTransmission(paint,note,machine,t+.18,voice.Level(t),false);
                if(i==17)screen.Save(Path.Combine(folder,code+".png"));
                using var crop=screen.Clone(new Rectangle(26,278,352,118),PixelFormat.Format24bppRgb);
                crop.Save(Path.Combine(folder,"radio",code+i.ToString("000")+".jpg"),ImageFormat.Jpeg);
            }
        }
        showRadio=false;adviser.Clear();
        var unit=new Combat(scene,true);
        var body=new Player(scene);
        var convoy=new Combat(scene,true);
        convoy.CheckColumn(body,name=>{frame=scene.Render(convoy.Time,convoy.RenderCamera(body),convoy.Snapshot());save(name);});
        convoy.CheckSlope(body,shot=>{frame=shot;save("snow-bank");});
        result.Add("real boarding, pilot orders, path preview, dismount and slope OK");
        var flight=new Combat(scene,true);
        flight.CheckTransfer(body,name=>{frame=scene.Render(flight.Time,flight.RenderCamera(body),flight.Snapshot());save(name);});
        result.Add("drop pin, fog, guarded flight, refund, restart and faction checks OK");
        var duty=new Combat(scene,true);
        duty.CheckDuty(body,()=>{frame=scene.Render(duty.Time,body.Camera,duty.Snapshot());save("late-match");});
        result.Add("Collective autopilot, Dominion crew relief, priorities, shield and ground capture OK");
        var finance=new Combat(scene,true);
        finance.CheckFunds(body,name=>{frame=scene.Render(finance.Time,body.Camera,finance.Snapshot());save(name);});
        result.Add("HQ permissions, reserves, debit log, delayed plant, queue and faction budgets OK");
        var command=new Combat(scene,true);
        command.CheckSavedTeams(body,name=>{frame=scene.Render(command.Time,body.Camera,command.Snapshot());save(name);});
        result.Add("groups, live reorder, retarget, completion and faction isolation OK");
        var squad=new Combat(scene,true);
        squad.CheckOrders(body,folder,name=>{frame=scene.Render(squad.Time,body.Camera,squad.Snapshot());save(name);});
        result.Add("group, queue, capture, march, cover, alarm, node, detour and pod tests OK");
        unit.RestartRound(body);
        unit.TestSupport(body,name=>{frame=scene.Render(unit.Time,body.Camera,unit.Snapshot());save(name);});
        result.Add("streak, suits, scavenging and tower checks OK");
        var sim=new Combat(scene,true);
        sim.RestartRound(body);
        sim.RecordMatches("EXE",Path.Combine(folder,"winter"));
        HashSet<int> visited=new();
        for(int i=0;i<22500&&!sim.MatchComplete;i++)
        {
            sim.Advance(body,default,.08);
            if(i%20==0)foreach(var sector in sim.Snapshot().Sectors)if(sector.Owner!=0)visited.Add(sector.Id);
        }
        sim.EndRecording();
        int kills=sim.Bots.Sum(bot=>bot.Kills);
        Check(visited.Count>=2&&kills>0,"Snow match did not progress");
        result.Add($"Snow simulation {sim.Time:F1}s / flags {visited.Count} / kills {kills} / {sim.RoundResult}");
        File.WriteAllText(Path.Combine(folder,"quarter.txt"),$"{routes} locations checked. "+string.Join(" / ",result));
    }
}
