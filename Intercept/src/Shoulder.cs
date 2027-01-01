namespace CadDustLab;
public sealed partial record CombatSnapshot
{
    public bool ShoulderView {get;init;}
}

public sealed partial class Combat
{
    private bool wantShoulder;
    private CameraPose? shoulder;
    private double careView;
    private bool UseShoulder=>wantShoulder&&shoulder.HasValue&&!Driving&&!Dead&&!Scoped&&!landingPlayer&&!CrouchingForView;
    private bool CrouchingForView=>lastCrouched||AtGun||singleReady||WatchingShot||DroppingTube;

    private void ShoulderTick(Player player,double dt=0)
    {
        shoulder=null;
        careView=Math.Clamp(careView+dt*(fieldCare==null?-5:4),0,1);
        if(!wantShoulder||Driving||Dead||Scoped||landingPlayer||player.Crouched||AtGun||singleReady||WatchingShot||DroppingTube)return;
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
        // The usual shoulder line looks straight into the backpack at
        // working distance. Move off-axis while both hands are occupied.
        double shift=viewer==null?careView*careView*(3-2*careView):0;
        V offset=forward*(-132+shift*59)+right*(36+shift*99)+new V(0,0,20+shift*16);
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
        if(shift>0&&fieldCare is {} work)
        {
            if(FireTrace(camera,work.Contact,target:work.Hull)<.999)return null;
            var center=work.Contact-camera;
            sight=sight.Unit*(1-shift)+center.Unit*shift;
        }
        return new(camera,Math.Atan2(sight.X,sight.Y),Math.Asin(Math.Clamp(sight.Unit.Z,-1,1)));
    }
}
