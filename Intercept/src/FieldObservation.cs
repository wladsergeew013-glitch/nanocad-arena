namespace CadDustLab;

public sealed partial class Combat
{
    // Keep an independent orbit. Neither the player's aim nor the deployment
    // pointer is a camera control while the map is open.
    private CameraPose? casualtyCamera;
    private V lostAnchor;
    private double fallAzimuth,fallElevation;

    private CameraPose? FieldCamera=>Dead&&Progression&&!landingPlayer?casualtyCamera:null;
    private V HearingEye=>FieldCamera?.Eye??lastEye;
    private double HearingYaw=>FieldCamera?.Yaw??lastYaw;

    private void StartObservation(Player player)
    {
        if(sealedFilm)ClearLossView();
        casualtyCamera=null;
        lostAnchor=player.Eye-new V(0,0,player.Crouched?6:38);
        fallAzimuth=player.Yaw;
        fallElevation=.47;
    }

    private void ObserveFall(GameInput input,bool canLook)
    {
        if(!Progression||!Dead||landingPlayer){casualtyCamera=null;return;}
        if(TrackAttacker(input,canLook))return;
        bool moved=canLook&&(input.Dx!=0||input.Dy!=0);
        if(casualtyCamera==null&&DeathScene.HasBody)
        {
            // Let the authored fall play until the first manual turn.
            if(!moved&&DeathScene.Active)return;
            fallAzimuth=DeathScene.Camera.Yaw;
            fallElevation=Math.Clamp(-DeathScene.Camera.Pitch,.12,1.18);
        }
        if(moved)
        {
            fallAzimuth=Math.IEEERemainder(fallAzimuth+input.Dx*MouseScale*.0024,Math.Tau);
            fallElevation=Math.Clamp(fallElevation+input.Dy*MouseScale*.0024,-.13,1.32);
        }

        // Dissolved bodies and exploded cabins still have a fixed point of loss.
        var anchor=DeathScene.HasBody?DeathScene.Body.Eye-new V(0,0,38):lostAnchor;
        var flat=new V(Math.Sin(fallAzimuth),Math.Cos(fallAzimuth),0);
        var side=new V(flat.Y,-flat.X,0);
        var arm=flat*(-148*Math.Cos(fallElevation))+new V(0,0,148*Math.Sin(fallElevation));
        double t=FireTrace(anchor,anchor+arm);
        for(int i=-1;i<=1;i+=2)
        {
            var edge=anchor+arm+side*(i*9);
            t=Math.Min(t,FireTrace(anchor,edge+new V(0,0,8)));
            t=Math.Min(t,FireTrace(anchor,edge-new V(0,0,8)));
        }
        casualtyCamera=new(anchor+arm*Math.Max(0,t-.05),fallAzimuth,-fallElevation);
    }
}
