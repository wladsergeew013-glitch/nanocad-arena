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
            var timer=Stopwatch.StartNew();
            var friend=game.Bots.First(b=>!b.Enemy);
            var initial=friend.Eye;
            var observations=new HashSet<double>();
            bool moved=false,shot=false;
            while(timer.Elapsed.TotalSeconds<14)
            {
                var keys=host?default:new GameInput(Forward:1,Fire:true,Dx:1);
                game.Advance(player,keys,.06);
                var state=game.ViewState();
                if(state.Network.Contains("ONLINE")&&state.Time>8.05)
                {
                    if(!host)
                    {
                        var frame=scene.Render(state.Time,game.ViewPose(player),state);
                        if(frame.Polygons.Count==0)throw new InvalidDataException("Blank remote view");
                    }
                    observations.Add(state.Time);
                    moved|=((host?friend.Eye:state.PlayerEye)-initial).Length>12;
                    shot|=(host?friend.Magazine:state.Ammo)<30;
                    if(moved&&shot&&observations.Count>=(host?120:12))break;
                }
                Thread.Sleep(12);
            }
            File.WriteAllText(Path.Combine(folder,role+".txt"),$"moved={moved} shot={shot} states={observations.Count} in {timer.ElapsedMilliseconds}ms");
            if(!moved||!shot||observations.Count<10)throw new InvalidOperationException("Room test failed: "+role);
        }
        finally{game.Disconnect();}
    }
}
