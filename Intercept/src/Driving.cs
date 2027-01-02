namespace CadDustLab;

// Position in Base is the navigation anchor at eye height. The camera
// and artwork share the same suspension and flight offsets through UnitCenter.
public enum TravelState { Off, Rolling, Wait, Detour, Blocked, Returning, Parked, Support, Repair, FallBack }
public readonly record struct DriverView(bool Active,bool Nearby,double Wait,int Boarding,
    double Speed,double Boost,bool Blocked,double Ready,double Course,double Altitude,bool Brake,bool Cockpit)
{
    public PilotGroups Groups {get;init;}=default;
    public PilotSight Sight {get;init;}=default;
    public bool CameraObstructed {get;init;}=default;
    public bool Landing {get;init;}=default;
    public int Zoom {get;init;}=1;
    public double Entry {get;init;}=default;
    public V[] CourseLine {get;init;}=Array.Empty<V>();
    public TravelState Progress {get;init;}=default;
    internal string Status(UiLanguage lang)=>Status(Progress,lang);
    internal static string Status(TravelState progress,UiLanguage lang)=>progress switch
    {
        TravelState.Wait=>lang.Pick("Пропускает","Yielding"),
        TravelState.Detour=>lang.Pick("Объезд","Detour"),
        TravelState.Blocked=>lang.Pick("Нет пути","Blocked"),
        TravelState.Returning=>lang.Pick("К заводу","Returning"),
        TravelState.Parked=>lang.Pick("На месте","On station"),
        TravelState.Support=>lang.Pick("Прикрытие","Covering"),
        TravelState.Repair=>lang.Pick("На ремонт","Servicing"),
        TravelState.FallBack=>lang.Pick("Отходит","Pulling back"),
        TravelState.Rolling=>lang.Pick("В пути","En route"),
        _=>""
    };
}
public sealed partial record CombatSnapshot { public DriverView Drive {get;init;} }

public sealed partial class Combat
{
    private Player? cabin;
    private Bot? approaching {get=>home.Pickup;set=>home.Pickup=value;}
    private double motorAt,entryEnds,entrySide;
    private const double EntryDuration=.46;
    private double EntryLeft=>Driving?Math.Clamp((entryEnds-Time)/EntryDuration,0,1):0;
    private double waitUntil {get=>home.ReservedUntil;set=>home.ReservedUntil=value;}
    private const double GroundCabinRise=.12;
    private double glideSpeed;
    private double driveSpeed,driveCharge=1,orbit,drivePitch,stuckUntil;
    private bool braking,cockpit,preferCabin=true;
    private V lastLanding;
    private CameraPose chase;
    public bool Driving=>cabin!=null;
    internal static double MaxVelocity(int unit)=>unit==Titan.Rampart?106:unit==Titan.Colossus?117:unit==1?305:unit is 2 or 4?159:432;
    private static double ApproachSpeed(double current,double target,double amount)
        =>current+Math.Clamp(target-current,-amount,amount);
    private static V Heading(double angle)=>new(Math.Cos(angle),Math.Sin(angle),0);
    private bool EnRoute(Bot b)
    {
        foreach(var pod in posts)if(pod.Rider==b.Id)return true;
        foreach(var v in BaseFor(b.IsCt).Vehicles)if(v.Pickup==b)return true;
        return false;
    }
    private TravelState TravelStatus()=>TravelStatus(home);
    private TravelState TravelStatus(Base b)
    {
        if(b.Driver==null&&!b.Autonomous||b.Unit==0)return TravelState.Off;
        if(b.Stalled)return TravelState.Blocked;
        if(b.YieldSince>=0)return TravelState.Wait;
        if(b.Returning&&(!AtStop(b)||b.Unit==3&&b.Position.Z>65))return TravelState.Returning;
        if(b.Assignment==ServiceOrder)return TravelState.Repair;
        if(b.Assignment>=0&&AtStop(b))return TravelState.Support;
        if(b.Standoff&&b.Assignment>=0)return TravelState.FallBack;
        if(AtStop(b))return TravelState.Parked;
        return b.Adjusted>Time?TravelState.Detour:TravelState.Rolling;
    }
    private V[] CoursePreview(Base vehicle)
    {
        if(!MapOpen||garageOpen||treeOpen||vehicle.Driver==null&&!vehicle.Autonomous||vehicle.Route.Count<=vehicle.Waypoint)return Array.Empty<V>();
        var line=new V[vehicle.Route.Count-vehicle.Waypoint];
        vehicle.Route.CopyTo(vehicle.Waypoint,line,0,line.Length);
        return line;
    }
    private DriverView DriverState()=>Demolition||home.Unit==0?default:
        new(Driving,NearbyChassis(lastEye) is not null,
            Math.Max(0,waitUntil-Time),approaching?.Id??0,home.Glide!=null?glideSpeed:driveSpeed,driveCharge,stuckUntil>Time,
            Math.Max(0,home.NextAttack-Time),home.Course,home.Unit==3?Math.Max(0,home.Position.Z-FlightRules.Deck):0,braking,cockpit)
        {
            Landing=landingPad.HasValue,Zoom=Magnification,CameraObstructed=cockpit&&!preferCabin,Entry=EntryLeft,Progress=TravelStatus(),Sight=Driving?sight:default,
            Groups=Driving?GroupState():default,
            CourseLine=CoursePreview(home)
        };
    private void ResetDrive()
    {
        landingPad=null;flightZoom=0;
        cabin=null;approaching=null;driveSpeed=waitUntil=stuckUntil=orbit=0;
        braking=cockpit=false;driveCharge=1;motorAt=entryEnds=0;
    }
    private void HoldVehicle()
    {
        if(awaitingSeat==home){CancelSeat();return;}
        if(Driving||Dead||Demolition||!Rounds)return;
        if(home.Unit==0||home.AirUntil>Time)
        {Show("Нет свободной техники на поле","No deployed vehicle");return;}
        if(home.Driver!=null||approaching!=null)
        {Show("Высадить пилота   /   E у завода → K → R","Release pilot   /   E at factory → K → R");return;}
        if(home.Autonomous&&home.Unit==3&&home.Position.Z>65)
        {
            if(!home.Returning)RecallMachine();
            else Show("Подождите посадки на заводе","Wait for landing at factory");
            return;
        }
        waitUntil=waitUntil>Time?0:Math.Max(Time,freezeEnds)+25;
        Cue(Sound.Order);
        if(waitUntil>0)home.Autonomous=false;
        if(waitUntil>0)Show("Машина ждёт. Подойдите и нажмите F","Vehicle waiting. Approach and press F");
        else if(Equipped(home))Show("Резерв снят","Hold released");
        else Show("Резерв снят. Нужен пилот","Hold released. Pilot needed");
    }
    private void BoardOrExit(Player player)
    {
        if(Demolition||!Rounds||Dead||RoundResult.Length>0)return;
        if(Driving)
        {
            if(home.Glide!=null){Show("Дождитесь посадки","Wait for touchdown");return;}
            V deck=home.Position;
            if(home.Unit==3)
            {
                if(landingPad.HasValue){CancelLanding();return;}
                if(!CanLand(out deck)){RequestLanding();return;}
                if(!VehicleSpace(3,deck,home.Course)||!ParkingClear(3,deck,home))
                {Show("Посадочная площадка занята","Landing area occupied");return;}
            }
            if(ExitPoint(deck,home.Course,home.Unit) is not {} spot)
            {Show("Выход закрыт. Смените место","Exit blocked. Move to open ground");return;}
            flightZoom=0;home.Air=default;cabin=null;cockpit=false;home.Position=deck;
            player.Place(scene,spot,Math.PI/2-home.Course);
            lastEye=player.Eye;lastYaw=player.Yaw;
            driveSpeed=0;braking=false;waitUntil=Equipped(home)?0:Time+60;home.Lock=0;home.Seeker=null;
            home.SetTrip(Strongholds.Approach(Side>0));
            nextShot=Time+.2;Cue(Sound.Order);
            if(Equipped(home)&&home.HQ.AutoCrew)Show("Автопилот принял управление","Autopilot engaged");
            else Show("Машина оставлена   /   F рядом, чтобы сесть","Parked   /   Press F nearby to board");
            return;
        }
        if(NearbyChassis(player.Eye) is not {} target)
        {
            if(home.Unit==0){Show("Подойдите к машине","Move closer");return;}
            if(waitUntil>Time){Show("Подойдите ближе и нажмите F","Move closer and press F");return;}
            HoldVehicle();return;
        }
        if(!player.Grounded){Show("Сначала приземлитесь","Land first");return;}
        if(VehicleById(home,target.VehicleId) is not {} chosen)
        {Show("Дождитесь посадки пилота","Wait for the pilot to land");return;}
        home=chosen;
        if(approaching!=null)CancelPickup(home);
        if(home.Driver!=null){LeaveVehicle(home,false);if(home.Driver!=null)return;}
        // A temporary ride in a different vehicle only postpones delivery.
        if(awaitingSeat==home)awaitingSeat=null;
        BeginDrive(player);
    }
    private void BeginDrive(Player player)
    {
        home.FactoryWaiting=home.Autonomous=home.Returning=home.CallCrew=false;
        V axis=Heading(home.Course);
        entrySide=(player.Eye-home.Position).Dot(new V(axis.Y,-axis.X,0))>=0?1:-1;
        sight=default;blockedButtons=0;CancelGroupInput();entryEnds=Time+EntryDuration;
        landingPad=null;flightZoom=0;cabin=player;convoyVehicle=null;driveSpeed=0;waitUntil=orbit=stuckUntil=0;drivePitch=-.225;braking=false;
        lastLanding=home.Position;Scoped=false;Sprinting=false;handling.Reset();reloadEnds=0;
        patient=rescuer=0;aid=0;hold=0;
        player.StopMotion();hint="";noticeUntil=0;Cue(Sound.Shift);
        SyncCamera();
    }
    private bool CanLand(out V deck)
    {
        deck=home.Position;
        if(home.Unit!=3)return true;
        if(!scene.TryWalk(home.Position,default,out var ground,26)||
           Math.Abs(ground.Z-home.Position.Z)>22||(scene.Navigation.Nearest(ground).Closest(ground)-ground).Length>40)
            return false;
        deck=ground;return true;
    }
    private V? ExitPoint(V origin,double course,int unit)
    {
        // Test both doors, then the open arcs around the vehicle. No remote fallback.
        for(int i=0;i<12;i++)
        {
            int k=i%2==0?1:-1;
            var d=Heading(course+k*(Math.PI/2+(i/2%2==0?1:-1)*((i/2+1)/2)*Math.PI/6));
            if(!scene.TryWalk(origin,d*(Titan.Is(unit)?unit==Titan.Rampart?202:166:unit is 2 or 4?122:84),out var p,35)||scene.Trace(origin,p)<.999||
               Bots.Any(b=>b.Alive&&(b.Eye-p).Length<38)||(!Dead&&!Driving&&(lastEye-p).Length<38)||
               NearestVehicle(rival,p,65,false)!=null||NearestVehicle(home,p,65,false)!=null)continue;
            return p;
        }
        return null;
    }
    private void DriverLost()
    {
        if(cabin is not {} player)return;
        // A wreck never leaves the camera in the air or an infantry actor inside the hull.
        var spot=scene.TryWalk(home.Position,default,out var ground,FlightCeiling+32)?ground:lastLanding;
        landingPad=null;flightZoom=0;cabin=null;driveSpeed=0;braking=cockpit=false;
        player.Place(scene,spot,Math.PI/2-home.Course);
        lastEye=player.Eye;lastYaw=player.Yaw;
        HurtPlayer(1000,player,home.Wreck,ending:EndEffect.Burst);
        playerLoss=LossKind.Cabin;DeathScene.Reset();
    }
    private void UpdateCabin(Player player,GameInput input,double dt)
    {
        if(!Driving)return;
        orbit=Math.IEEERemainder(orbit+input.Dx*MouseScale*.0024/Magnification,Math.Tau);
        bool air=home.Unit==3;
        // Account for the gunner's raised sight in the pitch stop so the
        // first downward mouse motion always leaves the vertical limit.
        double upper=air||home.Module==3||ZenithFitted?
            FlightRules.PitchLimit-(air||!cockpit?0:GroundCabinRise):.55;
        drivePitch=Math.Clamp(drivePitch-input.Dy*MouseScale*.0024/Magnification,air?-FlightRules.PitchLimit:-.88,upper);
        if(!CanFight){BlockPilotButtons(input);SyncCamera();return;}
        if(landingPad.HasValue&&(input.Jump||input.SpaceHeld||input.Duck||input.Strafe!=0||input.Forward!=0))
            CancelLanding();
        var prior=home.Position;
        if(FlyGlider(home))
        {
            glideSpeed=dt>0?Across(prior,home.Position)/dt:0;
            driveCharge=Math.Min(1,driveCharge+dt*.145*RoleRate(CareerRole.Pilot));
            SyncCamera();TrackView(input,dt);return;
        }
        bool braced=WalkingRig&&Time<home.SlamReady-RamStroke.Reset+RamStroke.Hold;
        bool brake=braced||braking||!air&&(input.SpaceHeld||input.Jump);
        double throttle=brake?0:Math.Clamp(input.Forward,-1,1);
        bool boosting=throttle>0&&input.Walk&&driveCharge>.005;
        driveCharge=Math.Clamp(driveCharge+dt*(boosting?-.32:input.Walk?0:.145*RoleRate(CareerRole.Pilot)),0,1);
        double top=MaxVelocity(home.Unit)*home.GearSet.Speed;
        // Taxi at half speed between the hangars. The full thrust curve
        // opens gradually as the wings clear the roofs.
        if(air)top*=.5+.5*Math.Clamp((home.Position.Z-FlightRules.Deck-18)/175,0,1);
        double target=throttle*top*(boosting?1.38:throttle<0?.55:1);
        driveSpeed=ApproachSpeed(driveSpeed,target,dt*top*(brake?4.7:throttle==0?1.65:1.28));
        if(braking&&driveSpeed==0)braking=false;
        double turn=braced?0:-Math.Clamp(input.Strafe,-1,1)*dt*(Titan.Is(home.Unit)?1.05:home.Unit is 2 or 4?1.57:2.16)*RoleRate(CareerRole.Pilot,true);
        double course=Math.IEEERemainder(home.Course+turn,Math.Tau);
        if(turn!=0)
        {
            V rotated=Ride(home.Unit,home.Position,course);
            if(ClearHull(rotated,course)){home.Course=course;home.Position=rotated;}
        }
        if(air)
        {
            double axis=(input.Jump||input.SpaceHeld?1:0)-(input.Duck?1:0);
            if(!LiftAircraft(home,dt,axis,landingPad?.Z,turn/Math.Max(.001,dt)))
            {
                stuckUntil=Time+.5;
                if(landingPad.HasValue)CancelLanding();
            }
            if(landingPad is {} deck&&Math.Abs(home.Position.Z-deck.Z)<.25)
            {
                landingPad=null;
                BoardOrExit(player);
                if(!Driving)return;
            }
        }
        V travel=Heading(home.Course)*(driveSpeed*dt);
        int steps=Math.Max(1,(int)Math.Ceiling(travel.Length/6));
        for(int i=0;i<steps;i++)
        {
            if(travel.Length<.001)break;
            V part=travel*(1.0/steps),next=Ride(home.Unit,home.Position+part,home.Course);
            if(!ClearHull(next,home.Course,player,Heading(home.Course)*driveSpeed))
            {driveSpeed=0;stuckUntil=Time+.5;break;}
            home.Travel+=(next-home.Position).Length;home.Position=next;
        }
        SyncCamera();
        TrackView(input,dt);
    }
    private bool ClearHull(V center,double course,Player? driver=null,V velocity=default)=>
        VehicleSpace(home.Unit,center,course)&&(home.Unit!=3||ClearsShip(home.Position,center))&&!TrafficAhead(home,center,out _,out _,driver,velocity,course);

    private void SyncCamera()
    {
        if(cabin is not {} player)return;
        var center=UnitCenter(home);
        double yaw=Math.PI/2-home.Course+orbit;
        var anchor=home.Unit==3?center+home.Air.Up(home.Course)*43:center+new V(0,0,Titan.Is(home.Unit)?Titan.Camera(home.Unit):home.Unit is 2 or 4?65:48);
        double linkPitch=home.Unit==3?drivePitch:drivePitch+GroundCabinRise;
        var side=new V(Math.Cos(yaw),-Math.Sin(yaw),0);
        V arm=default;
        double distance=0;
        if(preferCabin)cockpit=true;
        else
        {
            // Keep the rear camera inside a clear segment even when reversing into a wall.
            if(home.Unit==3)
            {
                // Orbit on a sphere. Looking almost straight up or down must
                // keep the camera behind the craft, including at the ceiling.
                var aim=SightAxis(yaw,drivePitch);
                arm=aim*-338+side.Cross(aim)*132;
                arm=arm with{Z=Math.Clamp(arm.Z,36-anchor.Z,Scene.SkyCeiling-32-anchor.Z)};
            }
            else
            {
                bool big=Titan.Is(home.Unit);
                double back=home.Unit==Titan.Colossus?543:big?459:290;
                double height=big?Titan.Camera(home.Unit):home.Unit is 2 or 4?65:48;
                if(big)
                {
                    // Orbit around the top of the armoured shell. Keep the crest
                    // below the reticle even when looking down toward infantry.
                    var ray=SightAxis(yaw,drivePitch);
                    double roof=home.Unit==Titan.Colossus?138:34;
                    arm=new V(0,0,roof)-ray*back+side.Cross(ray)*(.163*back);
                }
                else
                {
                    double elevation=Math.Clamp(back*Math.Tan(.29-drivePitch)-height,-12,190);
                    arm=new V(-Math.Sin(yaw)*back,-Math.Cos(yaw)*back,elevation);
                }
            }
            double clear=scene.Trace(anchor,anchor+arm);
            // A ray to the roof alone can leave a low roof in front of the wheels.
            // Bound both lower corners of the visible volume as well.
            for(int k=-1;k<=1;k+=2)
            {
                V low=anchor+side*(k*41)-new V(0,0,home.Unit==3?32:44);
                clear=Math.Min(clear,scene.Trace(low,low+arm));
            }
            distance=Math.Max(0,clear-.034);
            // Hysteresis prevents repeated switches at a doorway. Never push the
            // camera through the factory ceiling just to keep the chase distance.
            cockpit=distance<(cockpit?.76:.64);
        }
        // Ease the eye into the seat without freezing driving input. Bound the
        // short approach with a fresh trace, including when a door faces a wall.
        double left=EntryLeft;
        if(left>0&&cockpit)
        {
            double blend=left*left*(3-2*left);
            var offset=(side*(entrySide*39)-new V(0,0,27))*blend;
            double room=scene.Trace(anchor,anchor+offset);
            chase=new(anchor+offset*(room<1?Math.Max(0,room-.08):1),yaw+entrySide*.20*blend,linkPitch-.14*blend);
        }
        else if(cockpit)chase=new(anchor,yaw,linkPitch);
        else chase=new(anchor+arm*(distance*(1-.18*left*left)),yaw,drivePitch-.06*left*left);
        double kick=Time-home.Burst;
        if(home.GearSet.Cannon(home.Unit,Side<0)&&kick>=0&&kick<.34)
        {
            double shake=Math.Sin(17*kick)*Math.Exp(-9*kick)*(.34-kick)/.34;
            chase=chase with{Pitch=chase.Pitch+shake*(cockpit?.043:.023)*ShakePercent/100d};
        }
        chase=chase with{Pitch=Math.Clamp(chase.Pitch,-FlightRules.PitchLimit,FlightRules.PitchLimit)};
        lastEye=home.Unit==3?center:home.Position;lastYaw=yaw;
        player.Mounted(lastEye,yaw);
    }
}
