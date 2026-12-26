namespace CadDustLab;
public sealed partial record CombatSnapshot
{
    public bool ShoulderView {get;init;}
}

public sealed partial class Combat
{
    private bool wantShoulder;
    private CameraPose? shoulder;
    private bool UseShoulder=>wantShoulder&&shoulder.HasValue&&!Driving&&!Dead&&!Scoped&&!landingPlayer&&!CrouchingForView;
    private bool CrouchingForView=>lastCrouched||chair!=null||singleReady||WatchingShot||DroppingTube;

    private void ShoulderTick(Player player)
    {
        shoulder=null;
        if(!wantShoulder||Driving||Dead||Scoped||landingPlayer||player.Crouched||chair!=null||singleReady||WatchingShot||DroppingTube)return;
        shoulder=ShoulderPose(handling.Aim(player.Camera),null);
    }
    private CameraPose? ShoulderPose(CameraPose aim,Bot? viewer)
    {
        var right=new V(Math.Cos(aim.Yaw),-Math.Sin(aim.Yaw),0);
        var forward=new V(Math.Sin(aim.Yaw)*Math.Cos(aim.Pitch),Math.Cos(aim.Yaw)*Math.Cos(aim.Pitch),Math.Sin(aim.Pitch));
        var end=aim.Eye+forward*2500;
        double f=FireTrace(aim.Eye,end);
        foreach(var bot in Bots)if(bot!=viewer&&bot.Alive&&!bot.Pilot)f=Math.Min(f,HitBox(aim.Eye,end,bot.Eye));
        if(viewer!=null&&!Dead&&!Driving)f=Math.Min(f,HitBox(aim.Eye,end,lastEye));
        // Converge on the actual first-person ray even when standing against cover.
        if(f*2500<45)return null;
        V offset=forward*(-132)+right*36+new V(0,0,20);
        double room=FireTrace(aim.Eye,aim.Eye+offset);
        for(int k=-1;k<=1;k+=2)
        {
            V edge=aim.Eye+offset+right*(8*k);
            room=Math.Min(room,FireTrace(aim.Eye,edge+new V(0,0,8)));
            room=Math.Min(room,FireTrace(aim.Eye,edge-new V(0,0,8)));
        }
        if(room<.51)return null;
        V camera=aim.Eye+offset*(room-.035);
        V sight=aim.Eye+(end-aim.Eye)*f-camera;
        return new(camera,Math.Atan2(sight.X,sight.Y),Math.Asin(Math.Clamp(sight.Unit.Z,-1,1)));
    }
}
