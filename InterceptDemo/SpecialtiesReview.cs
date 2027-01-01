namespace CadDustLab;

public sealed partial class Combat
{
    internal void ReviewSpecialties(Player player,string folder,TextWriter report,Action<string,Frame> save)
    {
        bool east=Side<0;
        string tag=(scene.Arena.Snow?"snow":"port")+(east?"-east-":"-west-")+(Language==UiLanguage.Russian?"ru":"en");
        void Check(bool good,string what)
        {
            if(!good)throw new InvalidOperationException($"{tag} / {what} / {hint} / {fieldCare?.Pulses} / {Time}");
            report.WriteLine("OK "+tag+" / "+what);
        }
        void Snap(string name)=>save(name+"-"+tag,scene.Render(Time,RenderCamera(player),Snapshot()));
        void Third(string name)
        {
            wantShoulder=true;ShoulderTick(player);
            Check(Snapshot().ShoulderView&&Snapshot().Tools.Care.HasValue&&careView>.99,"shoulder pose "+name);
            Check(shoulder is {} pose&&FireTrace(player.Eye,pose.Eye)>.999&&
                FireTrace(pose.Eye,fieldCare!.Contact,target:fieldCare.Hull)>.999,"shoulder line of sight "+name);
            if(name=="repair")
                Check(Scene.CheckHullContact(Snapshot(),home.Position,home.Course,home.Unit,east),"weld meets rendered chassis");
            Snap(name+"-third");
            wantShoulder=false;ShoulderTick(player);
        }
        UseCareer(folder);RestartRound(player,true);
        var profile=CareerBook!;
        autoEconomy=false;Time=freezeEnds+20;incomeAt=aiAt=planAt=9999;
        ClearMarch();Bots.Clear();
        foreach(var v in home.Vehicles.Concat(rival.Vehicles))v.Unit=0;
        var origin=yards[2].Point;
        var axis=new V(1,0,0);
        void Stand(V p)
        {
            player.Place(scene,p,Math.PI/2);
            lastEye=player.Eye;lastYaw=player.Yaw;
        }
        Stand(origin-axis*137);
        var held=new GameInput{UseHeld=true};
        void Hold(int ticks,double dt=.025)
        {
            for(int i=0;i<ticks;i++)Advance(player,held,dt);
        }
        void Up()=>Advance(player,default,.025);
        var friend=new Bot{Id=1,Health=55,Eye=player.Eye+axis*78,IsCt=east,Enemy=false,Role=1,
            NextShot=1e6,NextCallAt=1e6,RequestAfter=1e6,WorkAfter=1e6,DecideAt=1e6,RepathAt=1e6};
        friend.Goal=friend.Home=friend.Eye;friend.Heading=-Math.PI*.5;Bots.Add(friend);
        foreach(CareerRole role in new[]{CareerRole.Assault,CareerRole.Medic,CareerRole.Engineer,CareerRole.Pilot})
            profile.Grant(role,500);
        void Select(CareerRole role)
        {
            profile.Select(role,true);
            Check(RoleRate(role)==1&&RoleRate(role,true)==1.15&&Snapshot().Career.Rate(role,true)==1.15,"exclusive tier three "+role);
        }

        // Test the actual grenade HUD with the same throw outside stock range.
        int Warn(int side,double age=.4)
        {
            var eye=origin+new V(0,0,750);
            var view=Snapshot() with{Thrown=new[]{new LobView(13,side,Payload.Fragment,eye+axis*232,default,age,1,1,26)}};
            var text=new List<ScreenLabel>();
            ThrowHud.Danger(scene,new(),text,view,eye,new V(0,1,0),axis);
            return text.Count(t=>t.Text=="!");
        }
        Check(Warn(-Side)==0,"outside normal warning radius");
        Select(CareerRole.Assault);
        Check(Warn(-Side)==1&&Warn(Side)==0&&Warn(-Side,.05)==0,"extended hostile warning keeps exclusions");
        Select(CareerRole.Medic);
        Check(Warn(-Side)==0,"switch removes warning perk");

        Handle('7');
        Check(classId==1,"select field medic");
        friend.Enemy=true;friend.IsCt=!east;
        Check(!OfferCare(player,true,.1)&&fieldCare==null,"cannot treat hostile");
        friend.Enemy=false;friend.IsCt=east;
        friend.HitUntil=Time+.5;
        Check(!OfferCare(player,true,.1)&&fieldCare==null,"injury pause");
        friend.HitUntil=0;
        var obstruction=rival;
        friend.Eye=player.Eye+axis*98;obstruction.Course=Math.PI/2;
        obstruction.Unit=1;obstruction.Position=(friend.Eye+player.Eye)*.5;obstruction.Hull=HullCapacity(1);
        Check(!OfferCare(player,true,.05)&&fieldCare==null,"no help across a blocking vehicle");
        obstruction.Unit=0;friend.Eye=friend.Home;
        var medic=new Bot{Id=2,IsCt=east,Helping=1,Dressing=true,Treating=1};
        Bots.Add(medic);
        Check(!OfferCare(player,true,.1)&&fieldCare==null,"no simultaneous bot and human treatment");
        Bots.Remove(medic);
        Hold(16);
        Check(fieldCare!=null&&friend.Health==55&&profile.Score.Medic==500,"no XP on windup");
        Up();
        Check(friend.BandageAt==0&&fieldCare==null,"cancel before first pulse");
        Hold(66);
        Check(Snapshot().Tools.Care.HasValue&&friend.Health==64,"three medical pulses");
        Snap("treatment");Third("treatment");
        Hold(74);
        Check(friend.Health==79&&fieldCare==null&&friend.BandageAt>Time+5.9&&profile.Score.Medic==515,"24 actual HP and faster tier");
        Up();Hold(26);
        Check(friend.Health==79&&profile.Score.Medic==515,"patient cooldown survives re-press");
        Up();friend.BandageAt=0;Hold(22);damageUntil=Time+1;Hold(19);
        Check(fieldCare==null&&friend.Health==82&&restoredByHand==3&&friend.BandageAt>Time,"incoming damage interrupts treatment");
        damageUntil=0;
        Up();friend.BandageAt=0;friend.Health=99+10*home.Gear;
        Hold(20);
        Check(friend.Health==100+10*home.Gear&&restoredByHand==4&&profile.Score.Medic==515,"no credit for overheal");
        Up();Bots.Clear();

        Select(CareerRole.Engineer);
        var car=home;
        car.Unit=car.Design=2;car.Serial=61;car.Position=origin;car.Course=0;
        car.Hull=HullCapacity(2)-70;car.Burst=-100;
        int start=car.Hull;
        Stand(origin-axis*164);player.Look(0,52);
        Handle('8');
        Check(classId==2&&RepairContact(player.Eye,east,car,out _),"engineer can reach hull");
        Hold(23);
        Check(car.Hull==start+5&&profile.Score.Engineer==500,"first repair pulse");
        car.RepairAfter=Time+1;Hold(22);
        Check(fieldCare==null&&car.Hull==start+5,"recent damage stops repair");
        Up();Time+=2;
        Hold(34,.04);
        Check(Snapshot().Tools.Care.HasValue&&car.Hull==start+20,"frame independent hull repair");
        Snap("repair");Third("repair");
        Hold(54,.04);
        Check(car.Hull==start+45&&profile.Score.Engineer==515&&weldedByHand==5,"actual hull credit across visits");
        Up();Hold(12);car.Serial++;Hold(28);
        Check(fieldCare==null&&car.Hull==start+45,"new hull cannot inherit held tool");
        Up();car.Hull=HullCapacity(2)-2;
        Hold(50);Up();
        Check(car.Hull==HullCapacity(2)&&weldedByHand==7&&profile.Score.Engineer==515,"hull cap and no idle XP");

        Select(CareerRole.Pilot);
        cabin=player;driveSpeed=0;driveCharge=.4;car.Position=origin;car.Course=0;
        double targetTurn=1.57*.05*1.15;
        bool lane=false;
        for(int i=-4;i<=4&&!lane;i++)for(int j=-4;j<=4&&!lane;j++)
        {
            var p=Ride(2,origin+new V(i*120,j*120,0),0);
            if(!VehicleSpace(2,p,0)||!VehicleSpace(2,Ride(2,p,targetTurn),targetTurn))continue;
            car.Position=p;lane=true;
        }
        Check(lane&&car.Unit==2,"turning clearance for heavy vehicle");
        UpdateCabin(player,new GameInput(Strafe:-1),.05);
        Check(Math.Abs(car.Course-1.57*.05*1.15)<1e-7&&Math.Abs(driveCharge-(.4+.145*.05))<1e-7,$"turning bonus leaves boost unchanged {car.Course:F5} / {driveCharge:F5}");
        friend.Health=100;Bots.Add(friend);
        var point=sectors[Sector.Control];
        void Pair(double person,double vehicle)
        {
            friend.Eye=point.Center+axis*person;
            car.Position=point.Center+axis*vehicle;Time+=.25;TrackEscort();
        }
        Pair(525,215);Pair(0,215);CreditEscort(point);
        Check(profile.Score.Pilot==500,"parked pilot denied");
        Pair(1800,215);Pair(550,745);friend.Deaths++;Pair(0,170);CreditEscort(point);
        Check(profile.Score.Pilot==500,"respawn breaks escort");
        Pair(2200,170);Pair(550,745);Pair(0,170);
        sectors[point.Id]=new(point.Id,0,Side*.998,false);
        SectorTick(.05,player);
        Check(sectors[point.Id].Owner==Side&&profile.Score.Pilot==535,"escort on sector capture outside the ring");
        CreditEscort(point);
        Check(profile.Score.Pilot==535,"no repeat credit at same point");
        cabin=null;TrackEscort();
        Check(escort.Count==0&&new ServiceBook(folder).Score==profile.Score,"exit and reopen field results");
        RestartRound(player,true);
        Check(restoredByHand==0&&weldedByHand==0&&escortAwards==0&&profile.Alternative&&profile.Active==CareerRole.Pilot,
            "clear partial work and keep skill on restart");
    }
}

public sealed partial class Scene
{
    internal static bool CheckHullContact(CombatSnapshot view,V position,double course,int unit,bool east)
    {
        var beam=new RepairBeam(view);
        var original=beam.Surface;
        var center=position+new V(0,0,Strongholds.HullOffset(unit));
        foreach(var face in WorldArt.Vehicle(view.PlayerEye,east,unit,center,course,0,view.Time,Strongholds.Scale(unit)))
            if(face.FaceId==beam.Tag)beam.Test(face);
        return original is {} box&&beam.Surface is {} point&&(point-box).Length>.01&&(point-center).Length<140;
    }
}
