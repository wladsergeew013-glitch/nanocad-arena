namespace CadDustLab;

public readonly record struct GroupStatus(double Wait,DriveTracking State);
public readonly record struct PilotGroups(int Selected,bool Manual,int Triggers,
    GroupStatus Left,GroupStatus Right,GroupStatus Crown)
{
    internal GroupStatus At(int slot)=>slot==1?Left:slot==2?Right:Crown;
}

public sealed partial class Combat
{
    // Each cockpit remembers its own active mount and fire mode. Two
    // vehicles of the same model can carry completely different weapons.
    private Base PilotConfig=>home;
    private bool WalkingRig=>Rig.Bastion(home.Unit,Side<0);
    private bool ZenithFitted=>home.GearSet.Left.Kind==3||home.GearSet.Right.Kind==3||home.GearSet.Crown.Kind==3;
    // The chase camera sits behind the mounts. Its sight ray needs room
    // to see a target that is just inside the weapon's actual reach.
    private const double CameraAllowance=450;
    private int ActiveGroup=>WalkingRig?2:HasGroup(PilotConfig.Selected)?PilotConfig.Selected:0;
    private bool HasGroup(int slot)=>WalkingRig?slot is 1 or 2:slot==0||slot is >=1 and <=3&&home.GearSet.At(slot).Kind!=0;
    private int pilotTriggers,blockedButtons;
    private PilotGroups GroupState()
    {
        GroupStatus Read(Servo servo)=>new(Math.Max(0,servo.Next-Time),servo.State);
        return new(ActiveGroup,WalkingRig||PilotConfig.Manual,pilotTriggers,
            Read(home.Servos[0]),Read(home.Servos[1]),Read(home.Servos[2]));
    }
    private void CancelGroupInput()
    {
        pilotTriggers=0;
        foreach(var servo in home.Servos){servo.TapUntil=0;servo.State=default;}
    }
    private static int Buttons(GameInput input)=>
        (input.Fire?1:0)|(input.Middle?2:0)|(input.Aim||input.RightHeld?4:0);

    private void BlockPilotButtons(GameInput input)
    {
        // A button used to click "board" or issue a map order must be released.
        blockedButtons=Buttons(input);
        CancelGroupInput();
    }

    private void GroupKey(int key)
    {
        if(WalkingRig)
        {
            Show("ЛКМ   правая    ПКМ   левая    СКМ   обе","LMB   right    RMB   left    MMB   both");
            return;
        }
        var config=PilotConfig;
        if(key=='Z')
        {
            if(!home.GearSet.Armed&&home.Module!=3){MissingGroup();return;}
            config.Manual=!config.Manual;
        }
        else
        {
            int choice=key-'1';
            if(key=='X')
            {
                if(!home.GearSet.Armed){MissingGroup();return;}
                choice=ActiveGroup;
                do choice=(choice+1)%4;while(!HasGroup(choice));
            }
            if(!HasGroup(choice)){MissingGroup();return;}
            config.Selected=choice;
            sight=default;
        }
        CancelGroupInput();
        Cue(Sound.Order);
        void MissingGroup()=>Show("Группа пуста. У завода нажмите E","Empty group. Press E at the factory");
    }

    private void TrackView(GameInput input,double dt)
    {
        int held=Buttons(input);
        blockedButtons&=held;
        // A fresh press after closing the map may be held through the seat
        // animation. Suppress it only until the controls come online.
        int pressed=EntryLeft>0?0:held&~blockedButtons;
        if(WalkingRig)
        {
            pilotTriggers=((pressed&1)!=0?4:0)|((pressed&4)!=0?2:0)|((pressed&2)!=0?6:0);
            TrackArms(dt);
            return;
        }
        int selected=ActiveGroup;
        // A tank's main trigger never moves to a side mount. RMB requests
        // every installed sponson independently. MMB can test a single mount.
        if(Titan.Is(home.Unit)||home.Unit==2||home.Unit==4&&Side<0)
        {
            pilotTriggers=pressed&1;
            if((pressed&4)!=0)pilotTriggers|=(HasGroup(1)?2:0)|(HasGroup(2)?4:0);
            int focus=selected>0?selected:HasGroup(1)?1:2;
            if((pressed&2)!=0&&HasGroup(focus))pilotTriggers|=1<<focus;
        }
        else pilotTriggers=((pressed&1)<<selected)|(pressed&6);
        if(home.Module==3&&selected==0&&!((home.Unit==2||Titan.Is(home.Unit))&&PilotConfig.Manual)&&(pilotTriggers&6)==0&&
                home.Servos[0].TapUntil<=Time&&home.Servos[1].TapUntil<=Time)
            {
                home.Servos[0].State=home.Servos[1].State=default;
                return;
            }
        var direction=Hardpoint.Direction(Math.PI/2-chase.Yaw,chase.Pitch);
        double primary=home.GearSet.Cannon(home.Unit,Side<0)?home.GearSet.Reach+CameraAllowance:FlightRules.Primary(home.Unit);
        bool machineGun=home.GearSet.Left.Kind==1||home.GearSet.Right.Kind==1||home.GearSet.Crown.Kind==1;
        double range=machineGun?FlightRules.WeaponRange:ZenithFitted?Math.Max(primary,FlightRules.AirDefence+CameraAllowance):primary;
        var target=Focus(chase.Eye,chase.Eye+direction*range);
        if(home.Module!=3)
        {
            // Side guns can reach beyond a cannon's timed fuse.
            var contact=range>primary&&(target.Point-chase.Eye).Length>primary?
                new PilotContact(chase.Eye+direction*primary,default,ContactKind.World,0,null,null):target;
            TrackPrimary(contact,dt,(pilotTriggers&1)!=0);
        }
        if(!home.GearSet.Armed)return;
        for(int i=1;i<=3;i++)
        {
            if(!HasGroup(i))continue;
            var servo=home.Servos[i-1];
            bool fire=(pilotTriggers&(1<<i))!=0;
            if(fire&&Time>=servo.Next)servo.TapUntil=Time+.32;
            if(selected!=i&&!fire&&servo.TapUntil<=Time&&!((home.Unit==2||Titan.Is(home.Unit))&&PilotConfig.Manual))
            {servo.State=default;continue;}
            TrackPod(i,servo,target,dt,fire||servo.TapUntil>Time);
            if(selected==i&&(!Titan.Is(home.Unit)&&home.Unit!=2||(pilotTriggers&1)==0))sight=new(servo.State,target.Point,servo.Pitch,-Math.PI/2,Math.PI/2,servo.Yaw);
        }
    }

    private void TrackPod(int slot,Servo servo,PilotContact target,double dt,bool fire)
    {
        Part part=home.GearSet.At(slot);
        bool east=Side<0;
        var frame=FrameFor(home,east);
        double bearing=Hardpoint.Bearing(home.Unit,home.Course,home.Azimuth);
        var socket=Hardpoint.Turn(Hardpoint.Center(home.Unit,east,slot),bearing);
        V pivot=frame.World(socket);
        var delta=frame.Local(target.Point-pivot);
        double length=delta.Length;
        double yaw=AngleTo(bearing,Math.Atan2(delta.Y,delta.X));
        void Stop(DriveTracking state){servo.State=state;servo.TapUntil=0;}
        if(!InArc(slot,yaw,home.Unit)){Stop(DriveTracking.Limit);return;}
        if(length<=Hardpoint.Span(part.Kind)*Strongholds.Scale(home.Unit)){Stop(DriveTracking.Cover);return;}
        servo.GoalYaw=yaw;servo.GoalPitch=Math.Asin(Math.Clamp(delta.Z/length,-1,1));
        servo.Turn(dt);
        if(EntryLeft>0||Math.Abs(AngleTo(servo.Yaw,yaw))>.001||Math.Abs(servo.GoalPitch-servo.Pitch)>.001)
        {servo.State=DriveTracking.Turning;return;}

        bool world=target.Kind==ContactKind.World;
        Bot? actor=target.Kind==ContactKind.Actor?target.Actor:null;
        Base? vehicle=target.Kind==ContactKind.Unit?target.Vehicle:null;
        int ship=target.Kind==ContactKind.Cruiser&&part.Kind==3?target.Index:0;
        bool valid=part.Kind==1?actor is {Alive:true}||vehicle is {Unit:>0}:
            ship>0||vehicle is {Unit:>0}&&InFlight(vehicle)==(part.Kind==3);
        if(!valid&&(!world||part.Kind==3)){Stop(DriveTracking.WrongTarget);return;}
        double reach=part.Kind==1&&!Titan.Is(home.Unit)?FlightRules.WeaponRange:PodReach(part.Kind,home.Unit);
        if(!world&&length>reach){Stop(DriveTracking.Range);return;}
        V tip=frame.World(Hardpoint.PodTip(socket,home.Unit,part.Kind,bearing+servo.Yaw,servo.Pitch,-servo.Bore));
        V end=length<=reach?target.Point:pivot+(target.Point-pivot)*(reach/length);
        if(FireTrace(pivot,tip,home,vehicle)<.999||FireTrace(tip,end,home,vehicle)<.998){Stop(DriveTracking.Cover);return;}
        servo.State=DriveTracking.Ready;
        if(!fire||Time<servo.Next)return;
        var direction=(end-tip).Unit;
        var hit=FirstContact(tip,part.Kind==1?tip+direction*reach:end,Side,null,tip,null,1,1,true,vehicle:home,fromVehicle:true);
        end=tip+direction*(hit.Fraction*(part.Kind==1?reach:(end-tip).Length));
        PodPulse(servo,part,tip,end,hit.Kind==MossTarget.Hull?hit.Vehicle:null,
            hit.Kind==MossTarget.Actor&&part.Kind==1?hit.Victim:null,null,true,home,hit.Kind==MossTarget.Cruiser?ship:0,hit);
    }
}
