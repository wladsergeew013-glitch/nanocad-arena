namespace CadDustLab;

public sealed partial record CombatSnapshot
{
    internal LossView Watch {get;init;}
}

internal readonly record struct LossView(int Id,string Name,string Weapon,bool Tracking,bool CanReplay,
    bool Playing=false,double Progress=0,double Remaining=0,int Vehicle=0);

public sealed partial class Combat
{
    // The local view has already produced these immutable arrays for the
    // renderer. Keep a bounded history instead of taking a second snapshot
    // every tick. Never send or persist these images on the wire.
    private const int FilmSize=48;
    private const double SamplePeriod=.072,FilmWindow=3.12;
    private readonly FilmFrame?[] recent=new FilmFrame?[FilmSize];
    private int firstFrame,filmCount,focusId;
    private double nextImage,replayFrom=-1,replaySpan;
    private string lossWeapon="";
    private V focusEye;
    private double focusYaw;
    private Base? focusVehicle;
    private VehicleGeneration focusGeneration;
    private int focusModel;
    private bool VehicleLoss=>focusVehicle!=null;
    private const int VehicleViewer=10000;
    private void FocusVehicle(Base unit,string label)
    {
        if(!Progression||!Dead||landingPlayer||link!=null||focusId>0||Time-deadAt>.12||
            unit.Unit<=0||unit.Hull<=0||!rival.Vehicles.Contains(unit))return;
        focusVehicle=unit;focusGeneration=new(unit);focusModel=unit.Unit;
        focusId=VehicleViewer+unit.VehicleId;lossWeapon=label;
        SeeVehicle(unit);following=true;
    }
    private void SeeVehicle(Base unit)
    {
        focusEye=UnitCenter(unit);
        if(unit.Unit==Titan.Colossus)focusEye+=new V(0,0,124);
        focusYaw=Math.PI/2-unit.Azimuth;
    }
    private BaseView RecordedVehicle(FilmFrame slot)
    {
        if(focusVehicle==null)return default;
        var image=slot.Frame;var lead=image.Economy.Rival;
        bool Match(BaseView v)=>v.East==lead.East&&v.Unit==focusModel&&v.VehicleId==focusVehicle.VehicleId&&
            v.Instance==focusGeneration.Serial&&v.Hull>0&&v.AirTime<=0;
        if(Match(lead))return lead;
        foreach(var vehicle in image.OtherVehicles)if(Match(vehicle))return vehicle;
        return default;
    }
    private bool RecordedAttacker(FilmFrame sample)=>VehicleLoss?RecordedVehicle(sample).Unit>0:sample.Find(focusId)!=null;
    private CameraPose GunCamera(FilmFrame sample)
    {
        var b=RecordedVehicle(sample);
        var center=b.Position+new V(0,0,Strongholds.HullOffset(b.Unit));
        var eye=b.Unit==3?center+b.Air.Up(b.Course)*43:
            center+new V(0,0,Titan.Is(b.Unit)?Titan.Camera(b.Unit):b.Unit is 2 or 4?65:48);
        var turret=new Mount(b.Unit,b.East,b.Module,b.Course,b.Azimuth??b.Course,b.Elevation);
        var frame=new VehicleFrame(scene,b.Unit,b.East,b.Position,b.Course,sample.Time,b.Air,b.Gliding);
        var axis=frame.Vector(turret.Along);
        // Fire from the recorded turret, view the same target from the roof.
        var victim=sample.Frame.PlayerEye-new V(0,0,20);
        var source=frame.World(turret.Pivot);
        var target=source+axis*Math.Max(80,(victim-source).Dot(axis));
        if(Rig.Bastion(b.Unit,b.East))target=victim;
        var aim=target-eye;
        return new(eye,Math.Atan2(aim.X,aim.Y),Math.Asin(Math.Clamp(aim.Unit.Z,-.999,.999)));
    }
    private bool sealedFilm,following;
    private sealed class FilmFrame
    {
        internal CombatSnapshot Frame=null!;
        internal readonly (V Aim,double Shot,V Axis)[] Vision=new (V,double,V)[130];
        internal double Time=>Frame.Time;
        internal ActorView? Find(int id)
        {
            foreach(var a in Frame.Actors)if(a.Id==id&&a.Fall<=0)return a;
            return null;
        }
    }
    private FilmFrame AtFilm(int i)=>recent[(firstFrame+i)%FilmSize]!;
    private bool HasFilm=>sealedFilm&&focusId>0&&filmCount>=2&&replaySpan>=.093;
    private bool PlayingFilm=>replayFrom>=0&&HasFilm&&Dead&&!landingPlayer&&!MenuOpen&&!score&&!MatchComplete;
    private double ReplayAge=>Math.Clamp(Time-replayFrom,0,replaySpan);
    private void ClearLossView()
    {
        for(int i=0;i<filmCount;i++)AtFilm(i).Frame=null!;
        focusVehicle=null;focusModel=0;firstFrame=filmCount=focusId=0;nextImage=replaySpan=0;
        replayFrom=-1;sealedFilm=following=false;lossWeapon="";
    }
    private void RememberView(CombatSnapshot frame,bool last=false)
    {
        if(!Progression||link!=null||MatchComplete||landingPlayer||RoundResult.Length!=0)return;
        if(!last)
        {
            if(Dead)return;
            if(sealedFilm||focusId!=0||filmCount>0&&Time<AtFilm(filmCount-1).Time)ClearLossView();
            if(Time<nextImage||FreezeRemaining>0)return;
        }
        nextImage=Time+SamplePeriod;
        if(filmCount==FilmSize){firstFrame=(firstFrame+1)%FilmSize;filmCount--;}
        int at=(firstFrame+filmCount++)%FilmSize;
        var slot=recent[at]??=new FilmFrame();
        slot.Frame=frame;
        foreach(var b in Bots)
            if(b.Enemy&&b.Alive&&(uint)b.Id<slot.Vision.Length)
                slot.Vision[b.Id]=(b.AimPoint,b.FiredAt,b.FireAxis);
    }

    private void FocusAttacker(int id,string weapon)
    {
        if(!Progression||!Dead||landingPlayer||link!=null||id<=0||focusId>0||Time-deadAt>.12)return;
        var shooter=Bots.Find(b=>b.Id==id);
        if(shooter==null||!shooter.Alive||!shooter.Enemy||shooter.Pilot||shooter.Taken)return;
        focusId=id;lossWeapon=weapon;
        focusEye=shooter.Eye;focusYaw=shooter.Heading;
        following=true;
    }
    private void FinishFilm()
    {
        if(sealedFilm||!Dead||!Progression||link!=null||!awaitDeployment)return;
        sealedFilm=true;
        if(focusId<=0||filmCount==0||!VehicleLoss&&focusId>=130)return;
        RememberView(Snapshot(),true);
        int start=filmCount;
        for(int i=filmCount-1;i>=0;i--)
        {
            var f=AtFilm(i);
            if(Time-f.Time>FilmWindow||!RecordedAttacker(f)||
                i+1<filmCount&&AtFilm(i+1).Time-f.Time>.30)break;
            start=i;
        }
        if(start>=filmCount-1)return;
        for(int i=0;i<start;i++)AtFilm(i).Frame=null!;
        firstFrame=(firstFrame+start)%FilmSize;
        filmCount-=start;
        replaySpan=AtFilm(filmCount-1).Time-AtFilm(0).Time;
    }
    private void EndFocus()
    {
        replayFrom=-1;following=false;
    }
    private bool LossKey(int key)
    {
        if(!Progression||!Dead||landingPlayer||MenuOpen)return false;
        if(key=='R'&&HasFilm)
        {
            bool play=replayFrom<0;
            EndFocus();
            if(play)replayFrom=Time;
            return true;
        }
        if(key is 'M' or 'C' or 'I' or 'H')EndFocus();
        return false;
    }
    private LossView LossOverlay()
    {
        if(!Dead||!Progression||landingPlayer||focusId<=0||link!=null)return default;
        var name=VehicleLoss?ChassisName(focusModel,Side>0,Language):Language.BotName(Side>0,focusId);
        return new(focusId,name,lossWeapon,following,HasFilm,Vehicle:focusVehicle?.VehicleId??0);
    }
    private bool TrackAttacker(GameInput input,bool canLook)
    {
        if(replayFrom>=0&&Time-replayFrom>replaySpan+.32)EndFocus();
        if(PlayingFilm)return true;
        if(!following)return false;
        double age=Time-deadAt;
        if(age>2.42||age>.59&&canLook&&(Math.Abs(input.Dx)+Math.Abs(input.Dy)>9))
        {
            EndFocus();return false;
        }
        if(age<.13)return false;
        if(focusVehicle is {} machine&&focusGeneration.Matches(machine)&&machine.Unit==focusModel)
            SeeVehicle(machine);
        var attacker=VehicleLoss?null:Bots.Find(b=>b.Id==focusId);
        if(attacker is {Alive:true,Pilot:false}&&attacker.Enemy&&
            (attacker.Eye-focusEye).Length<80)
        {
            focusEye=attacker.Eye;focusYaw=attacker.Heading;
        }
        var anchor=VehicleLoss?focusEye:focusEye-new V(0,0,20);
        V sight=new(Math.Sin(focusYaw),Math.Cos(focusYaw),0);
        V side=new(sight.Y,-sight.X,0),z=new(0,0,1);
        // Prefer the front quarter with the weapon in silhouette. In a corner
        // choose a clear arm instead of putting the camera through a wall.
        double best=-1;
        V eye=default;
        for(int i=0;i<5;i++)
        {
            V arm=i switch{
                0=>sight*95+side*68+z*28,1=>sight*95-side*68+z*28,
                2=>side*90-sight*54+z*45,3=>side*(-90)-sight*54+z*45,
                _=>z*81-sight*32};
            if(VehicleLoss)
            {
                arm*=focusModel switch{Titan.Colossus=>5.4,Titan.Rampart=>4.35,1=>2.1,3=>3.25,_=>2.85};
                arm+=z*43;
                arm=arm with{Z=Math.Clamp(arm.Z,15-anchor.Z,Scene.SkyCeiling-8-anchor.Z)};
            }
            double q=FireTrace(anchor,anchor+arm,focusVehicle);
            if(q>best){best=q;eye=anchor+arm*Math.Max(0,q-.07);}
            if(best>.95)break;
        }
        if(best<.33){EndFocus();return false;}
        var look=anchor-eye;
        casualtyCamera=new(eye,Math.Atan2(look.X,look.Y),Math.Asin(Math.Clamp(look.Unit.Z,-1,1)));
        return true;
    }
    private (FilmFrame A,FilmFrame B,double Mix) FilmPair()
    {
        double clock=AtFilm(0).Time+ReplayAge;
        int b=filmCount-1;
        while(b>1&&AtFilm(b-1).Time>clock)b--;
        var a=AtFilm(b-1);var next=AtFilm(b);
        return (a,next,Math.Clamp((clock-a.Time)/Math.Max(.0001,next.Time-a.Time),0,1));
    }
    private CameraPose RecordedEye(FilmFrame frame)
    {
        if(VehicleLoss)return GunCamera(frame);
        var b=frame.Find(focusId)!;
        var info=frame.Vision[focusId];
        var v=info.Aim-b.Eye-new V(0,0,18);
        bool fired=frame.Time-info.Shot<.15&&info.Axis.Length>.9;
        var axis=fired?info.Axis:v.Unit;
        double pitch=!fired&&(info.Aim==default||v.Length<10)?0:Math.Asin(Math.Clamp(axis.Z,-.99,.99));
        return new(b.Eye,fired?Math.Atan2(axis.X,axis.Y):b.Heading,pitch);
    }
    private CameraPose FilmCamera()
    {
        var (a,b,k)=FilmPair();
        var p=RecordedEye(a);var q=RecordedEye(b);
        return new(p.Eye+(q.Eye-p.Eye)*k,p.Yaw+Math.IEEERemainder(q.Yaw-p.Yaw,Math.Tau)*k,
            p.Pitch+(q.Pitch-p.Pitch)*k);
    }
    private CombatSnapshot Playback()
    {
        var (a,b,k)=FilmPair();
        var sample=k>=.5?b:a;
        var s=sample.Frame;
        var gunner=sample.Find(focusId)??new ActorView(focusId,default,Side>0,0,0,false){Kit="galil"};
        var kit=Kits.TryGetValue(gunner.Kit,out var gun)?gun:Kits["galil"];
        var camera=FilmCamera();
        double at=AtFilm(0).Time+ReplayAge;
        double age=VehicleLoss?10:Math.Max(0,at-sample.Vision[focusId].Shot);
        var actors=new List<ActorView>(s.Actors.Length+1);
        // Recreate only the display. No commands, combat, hit checks, sound
        // events, inventory changes or statistics are replayed.
        foreach(var body in s.Actors)
            if(body.Id!=focusId)actors.Add(body);
        if(!s.Dead&&!s.Drive.Active)
        {
            var pos=a.Frame.PlayerEye+(b.Frame.PlayerEye-a.Frame.PlayerEye)*k;
            actors.Add(new ActorView(0,pos,s.PlayerTeam==Team.CT,s.WalkPhase,0,false)
            {
                Heading=s.PlayerYaw,Speed=s.MoveSpeed,Kit=s.Weapon.Id,Arm=s.Arm,Suit=s.Pilot.Suit,
                Thrust=s.Turbines.Burning,PodMask=s.Turbines.Modules,Veil=s.Veil,Life=s.Health,LifeLimit=s.PlayerTeam==Team.CT&&s.Pilot.Suit==2?InterceptorLife:100
            });
        }
        return s with
        {
            Time=at,Watch=LossOverlay() with{Playing=true,Tracking=false,Progress=ReplayAge/replaySpan,Remaining=replaySpan-ReplayAge},
            Actors=actors.ToArray(),PlayerTeam=gunner.IsCt?Team.CT:Team.T,Viewer=gunner.Id,
            PlayerEye=camera.Eye,PlayerYaw=camera.Yaw,
            Weapon=kit,Pilot=s.Pilot with{Suit=gunner.Suit},Modules=gunner.Attachments,
            ShotAge=age,Flash=Discharge.Visible(kit,age),Recoil=Math.Max(0,1-age/Discharge.RecoilTime(kit)),
            Arm=default,Turbines=default,SpentBrass=Array.Empty<double>(),Shift=1,Reload=0,Change=0,
            WalkPhase=gunner.WalkPhase,MoveSpeed=gunner.Speed,Hidden=VehicleLoss,Dead=false,Sprint=false,
            ShoulderView=false,Veil=0,EdgeMotion=gunner.EdgeMotion,EdgeKit=gunner.EdgeKit,
            Calls=default,Tools=default,Wheel=default,BeltGrenades=default,Drive=default,
            DamagePulse=0,DamageFrom=null,Scoped=false,Score=false,Menu=-1,Language=Language,TeamColorOutlines=false,
            SpectatorMode=0,DeathCamera=false,Field=Orders.Empty,RoundResult="",HitMarker=false,Fov=90
        };
    }
}