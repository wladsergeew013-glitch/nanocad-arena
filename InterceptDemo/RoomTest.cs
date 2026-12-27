using System.Diagnostics;
namespace CadDustLab;
#if STANDALONE
public sealed partial class Combat
{
    internal void FullRoomRoster()
    {
        home.HQ.Lab=rival.HQ.Lab=1;
        foreach(int node in new[]{3,18})
        {
            home.Science=rival.Science=100;
            Study(home,node,true);
            Study(rival,node,false);
            if(node==3)
            {
                if(Bots.Count!=17||Manpower(home)!=1||Manpower(rival)!=1)
                    throw new Exception($"First network reinforcement failed: {Bots.Count}.");
                // The second purchase is only possible after the HQ cooldown.
                Time=Math.Max(home.HQ.EnlistAt,rival.HQ.EnlistAt);
            }
        }
        if(Bots.Count!=19)throw new Exception("Both sides should have completed reinforcements.");
    }
}
internal sealed partial class GameWindow
{
    internal void RoomTest(string folder,string role)=>RoomTrial.Run(scene,game,player,folder,role);
}
#endif
internal static class RoomTrial
{
    internal static void Run(Scene scene,Combat game,Player player,string folder,string role)
    {
        bool host=role=="host";
        string room=Path.Combine(folder,"test-room");
        bool ice=File.Exists(Path.Combine(folder,"snow.map"));
        bool full=File.Exists(Path.Combine(folder,"full.roster"));
        if(ice||full)
        {
            scene=Scene.Load(ice?ArenaDefinition.Glacier:ArenaDefinition.Port);
            player=new Player(scene);
            game=new Combat(scene,true);
#if STANDALONE
            if(host&&full)game=new Combat(scene,true,new CombatPreferences(15,1,4,10,Team.T,UiLanguage.Russian,false));
#endif
            game.RestartRound(player);
        }
        var session=host?FolderMatch.Create(room,scene.Arena.Snow,game.BotCount):
            FolderMatch.Join(FolderMatch.Find(folder).Single(r=>r.Folder==Path.GetFullPath(room)));
        game.Attach(session);
        try
        {
#if STANDALONE
            // Attach first so both research tiers use network manpower caps.
            if(host&&full)game.FullRoomRoster();
#endif
            if(game.IsGuest==host)throw new InvalidOperationException("Unexpected role");
            if(host)
            {
                player.Place(scene,Strongholds.Bay(false)+new V(-28,0,0),Math.PI/2);
                game.Advance(player,new GameInput(Actions:new int[]{'F'}),.025);
                if(!game.Driving)throw new InvalidOperationException("Host could not board");
            }
            var timer=Stopwatch.StartNew();
            var friend=game.Bots.First(b=>!b.Enemy);
            var initial=friend.Eye;
            var observations=new HashSet<double>();
            int mountedFrames=0;
            // Do not tear down the room while the other process is still
            // rendering its first frames. Markers stay outside the real mailbox.
            string peerReady=Path.Combine(folder,host?"guest.ready":"host.ready");
            bool ready=false,complete=false;
            long first=-1,readyAt=-1;
            bool moved=false,shot=false,switched=false,third=false;
            while(timer.Elapsed.TotalSeconds<18)
            {
                var keys=host?default:new GameInput(Forward:1,Fire:true,Dx:1,Score:observations.Count<3,
                    Actions:switched?null:new int[]{'J'});
                switched=true;
                game.Advance(player,keys,.06);
                var state=game.ViewState();
                if(state.Network.Contains("ONLINE")&&state.Time>8.05)
                {
                    if(full&&state.Scores.Length!=20)throw new Exception("Dropped scores from the full lobby");
                    if(first<0)first=timer.ElapsedMilliseconds;
                    if(!host)
                    {
                        if(state.Score!=keys.Score||state.Viewer==0||
                            state.Scores.Count(row=>row.Id==state.Viewer&&row.Class==Specialty.Partner)!=1||
                            state.Scores.Count(row=>row.Id==0&&row.Status==DutyStatus.Pilot)!=1)
                            throw new InvalidDataException("Remote roster lost a seat or ignored Tab");
                        var frame=scene.Render(state.Time,game.ViewPose(player),state);
                        if(state.Score&&!frame.Labels.Any(l=>l.Text is "СОСТАВ КОМАНД" or "TEAM ROSTERS"))
                            throw new InvalidDataException("Remote Tab did not draw both teams");
                        if(frame.Polygons.Count==0)throw new InvalidDataException("Blank remote view");
                    }
                    if(state.Economy.Home.PilotId!=-1||state.Drive.Active!=host||
                       (!host&&state.Actors.Any(a=>a.Id==0)))
                        throw new InvalidDataException("Incorrect driver or duplicate host in "+role);
                    if(observations.Add(state.Time))mountedFrames++;
                    moved|=((host?friend.Eye:state.PlayerEye)-initial).Length>12;
                    shot|=(host?friend.Magazine:state.Ammo)<30;
                    third|=state.ShoulderView;
                    if(!ready&&moved&&shot&&(host||third)&&observations.Count>=(host?120:12))
                    {
                        ready=true;readyAt=timer.ElapsedMilliseconds;
                        File.WriteAllText(Path.Combine(folder,role+".ready"),observations.Count.ToString());
                    }
                    if(ready&&File.Exists(peerReady)){complete=true;break;}
                }
                Thread.Sleep(12);
            }
            File.WriteAllText(Path.Combine(folder,role+".txt"),$"{role} snow={ice} full={full} moved={moved} shot={shot} states={observations.Count} mounted={mountedFrames} shoulder={third} first={first}ms ready={readyAt}ms both={complete} in {timer.ElapsedMilliseconds}ms");
            if(!complete)throw new InvalidOperationException("Room test failed: "+role);
        }
        finally{game.Disconnect();}
    }
}
