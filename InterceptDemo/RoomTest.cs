using System.Diagnostics;
namespace CadDustLab;
internal sealed partial class GameWindow
{
    internal void RoomTest(string folder,string role)
    {
        bool host=role=="host";
        string room=Path.Combine(folder,"test-room");
        game.Connect(room);
        try
        {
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
            bool moved=false,shot=false;
            while(timer.Elapsed.TotalSeconds<18)
            {
                var keys=host?default:new GameInput(Forward:1,Fire:true,Dx:1);
                game.Advance(player,keys,.06);
                var state=game.ViewState();
                if(state.Network.Contains("ONLINE")&&state.Time>8.05)
                {
                    if(first<0)first=timer.ElapsedMilliseconds;
                    if(!host)
                    {
                        var frame=scene.Render(state.Time,game.ViewPose(player),state);
                        if(frame.Polygons.Count==0)throw new InvalidDataException("Blank remote view");
                    }
                    if(state.Economy.Home.PilotId!=-1||state.Drive.Active!=host||
                       (!host&&state.Actors.Any(a=>a.Id==0)))
                        throw new InvalidDataException("Incorrect driver or duplicate host in "+role);
                    if(observations.Add(state.Time))mountedFrames++;
                    moved|=((host?friend.Eye:state.PlayerEye)-initial).Length>12;
                    shot|=(host?friend.Magazine:state.Ammo)<30;
                    if(!ready&&moved&&shot&&observations.Count>=(host?120:12))
                    {
                        ready=true;readyAt=timer.ElapsedMilliseconds;
                        File.WriteAllText(Path.Combine(folder,role+".ready"),observations.Count.ToString());
                    }
                    if(ready&&File.Exists(peerReady)){complete=true;break;}
                }
                Thread.Sleep(12);
            }
            File.WriteAllText(Path.Combine(folder,role+".txt"),$"{role} moved={moved} shot={shot} states={observations.Count} mounted={mountedFrames} first={first}ms ready={readyAt}ms both={complete} in {timer.ElapsedMilliseconds}ms");
            if(!complete)throw new InvalidOperationException("Room test failed: "+role);
        }
        finally{game.Disconnect();}
    }
}
