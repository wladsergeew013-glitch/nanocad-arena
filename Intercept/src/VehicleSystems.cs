namespace CadDustLab;
public sealed partial class Combat
{
    internal static string Attachment(int n,UiLanguage lang)=>n switch{
        1=>lang.Pick("Против пехоты","Crowd control"),2=>lang.Pick("Против брони","Anti-armor"),
        3=>lang.Pick("ПВО","Air only"),_=>lang.Pick("Спаренный","Twin")};
    internal static string Loadout(int n,int unit,UiLanguage lang)=>Titan.Is(unit)?Titan.Primary(unit==Titan.Colossus,lang):unit==1&&n==0?lang.Pick("Пулемёт","Machine gun"):
        unit==2&&n==1?lang.Pick("Осколочный","Fragmentation"):
        unit!=3?Attachment(n,lang):n switch
    {
        1=>lang.Pick("Скорострельная","Rapid gun"),2=>lang.Pick("Тяжёлая пушка","Heavy gun"),
        3=>lang.Pick("Ракеты ПВО","AA missiles"),_=>lang.Pick("Спарка","Twin gun")
    };
    private void FitVehicle(int type)
    {
        if(home.Unit==0||Titan.Is(home.Unit))return;
        if(Rig.Bastion(home.Unit,Side<0)){ViewVehicle(4);return;}
        if(type<0||type>=Rig.Count(0)||home.Module==type)return;
        var gear=home.HQ.Equipment[home.Unit];
        gear.Configured=gear.Customized=true;
        home.Module=type;
        gear.Spec=home.GearSet;
        RememberVehicle(home.Unit,gear.Spec);
        home.Lock=0;home.Seeker=null;
        home.NextAttack=Math.Max(home.NextAttack,Time+.6);
        Cue(Sound.Order);
        Show("Модуль   /   "+Loadout(type,home.Unit,UiLanguage.Russian),"Module   /   "+Loadout(type,home.Unit,UiLanguage.English));
    }
    private static bool InFlight(Base b)=>b.Unit==3&&b.AirUntil==0&&b.Position.Z>76;
    private void SkyTick(Base b,Base opponent,double dt,bool release=true)
    {
        int side=Machine(b)?-1:1;
        V p=UnitCenter(b);
        double reach=FlightRules.AntiAir(b.Unit);
        void DropLock()
        {
            b.LookUntil=0;b.Lock=0;b.Seeker=null;b.LockedShip=0;b.LockedPlane=null;
        }
        // A launched missile follows precisely the acquired craft. A replacement
        // vehicle or a later cruiser cannot inherit an old launch or partial lock.
        if(b.Seeker is {} spark)
        {
            V aim;
            if(b.LockedShip>0&&cruiser is {Hull:>0} locked&&locked.Id==b.LockedShip&&locked.Side!=side)
                aim=locked.Pose(Time).Center;
            else if(b.LockedPlane is {} plane&&plane.Serial==b.LockedSerial&&InFlight(plane)&&Machine(plane)!=Machine(b))
                aim=UnitCenter(plane);
            else {DropLock();return;}
            V step=aim-spark;
            double travel=dt*(b.Unit==3?1560:920);
            b.SeekerAxis=step.Unit;
            V next=spark+b.SeekerAxis*Math.Min(step.Length,travel);
            var barrier=FirstSolid(spark,next,side,ignore:b);
            V end=spark+(next-spark)*barrier.Fraction;
            TraceLight(spark,end,0x9CFAFF);
            if(barrier.Fraction>=1&&step.Length>travel){b.Seeker=end;return;}
            bool personal=b==home&&Driving;
            if(b.LockedShip!=0&&barrier.Kind==MossTarget.Cruiser&&barrier.Id==b.LockedShip)
                AircraftHit(b,b.LockedShip,b.GearSet.Impact(b.Unit)*3.6,personal);
            else if(b.LockedPlane is {} target&&barrier.Vehicle==target)
                HitUnit(target,b.GearSet.Impact(b.Unit)*Balance.Factor(DamageType.Air,Plating.Flyer),personal);
            AddImpact(new(end,Time,false){Spark=true});
            if(personal)Cue(Sound.Pulse);
            DropLock();return;
        }
        // A visible lock belongs to a specific airframe. A parked aircraft
        // or a closer contact must not divert it to another slot.
        Base? air=null;
        V goal=default;
        double nearest=double.MaxValue;
        bool held=false;
        foreach(var aircraft in opponent.Vehicles)
        {
            if(!InFlight(aircraft))continue;
            var center=UnitCenter(aircraft);
            double distance=(center-p).Length;
            bool pinned=b.Lock>0&&b.LockedPlane==aircraft&&b.LockedSerial==aircraft.Serial;
            if(distance>reach||!pinned&&distance>=nearest||FireTrace(p,center,b,aircraft)<.999)continue;
            nearest=distance;air=aircraft;goal=center;
            if(pinned){held=true;break;}
        }
        int id=0;
        if(!held&&cruiser is {Hull:>0} ship&&ship.Side!=side)
        {
            var center=ship.Pose(Time).Center;
            double range=(p-center).Length;
            bool pinned=b.Lock>0&&b.LockedShip==ship.Id;
            if(range<=reach&&(pinned||range<nearest)&&FireTrace(p,center,b)>=.999)
            {air=null;id=ship.Id;goal=center;}
        }
        if(id==0&&air==null){DropLock();return;}
        if(b.LockedPlane!=air||b.LockedShip!=id||b.LockedSerial!=(air?.Serial??0))b.Lock=0;
        b.LockedPlane=air;b.LockedSerial=air?.Serial??0;b.LockedShip=id;
        if(!Aligned(b,goal)||Time<b.NextAttack){b.Lock=0;return;}
        b.Lock=Math.Min(1,b.Lock+dt/1.1);
        if(b.Lock>=1&&release)
        {
            b.Lock=0;b.Seeker=Emit(b,side<0);b.NextAttack=Time+1.6;
            b.SeekerAxis=(goal-b.Seeker.Value).Unit;
            if(Allied(b))Cue(Sound.Arc);
        }
    }
}
internal static partial class WorldArt
{
    private static void FitVisual(Mesh m,int type,int unit,bool east,V center,Mount rig,bool near,double flash,int hand)
    {
        int sample=GalleryMesh.Sample(unit,east,type);
        if(east&&unit==2)
        {
            m.Gear=true;
            HiveHead(m,center,rig,type,flash,hand);
            m.Gear=false;
        }
        else if(east&&unit is 1 or 4)
        {
            m.Gear=true;
            GravHead(m,center,rig,type,unit==4,flash,hand);
            m.Gear=false;
        }
        else if(sample>=0)
        {
            m.Turret(center,rig,type,sample,flash,hand);
            m.Gear=true;
            CarrierMantlet(m,center,rig,type,flash,hand);
            m.Gear=false;
        }
        else StandardHead(m,type,unit,east,center,rig,near,flash,hand);
        if(flash>0)
        {
            double slide=BarrelMotion.Slide(unit,type,flash)*rig.Width;
            V tip=center+rig.Tip(type,hand)-rig.Along*slide;
            bool cannon=unit is 2 or 4&&type!=3;
            m.MuzzleBlast(tip,rig.Along,rig.Side,(cannon?type==2?7.2:5.9:3.74)*rig.Width,
                flash,east,cannon,hand);
        }
    }
    private static void StandardHead(Mesh m,int type,int unit,bool east,V center,Mount rig,bool near,double flash,int hand)
    {
        const int carbon=0x101A2C,joint=0x344962,alloy=0x9AB1C4;
        int plate=east?0x2F858B:0x637E9B,top=east?0x78CCC0:0xCBD9DA;
        int band=east?0x42F5C4:0xF47E38;
        double s=rig.Width;
        var y=rig.Side;
        bool head=true;
        double retract=BarrelMotion.Slide(unit,type,flash);
        V flat=y.Cross(Z);
        V P(double a,double b=0,double h=0)=>center+(head?
            rig.Pivot+(flat*a+y*b+Z*h)*s:rig.Local(a-(type!=0||b*hand>0?retract:0),b,h));
        void Tile(double a,double end,double offset,double z,double w,double h,int color,double taper=1)=>
            m.Part(P(a,offset,z),P(end,offset,z),y,w*s,h*s,color,taper);
        void Drum(double a,double end,double offset,double z,double r,int color,double taper=1)=>
            m.Round(P(a,offset,z),P(end,offset,z),y,r*s,r*s,color,taper);
        // Low bearing, segmented cheeks and a recessed, faction-coloured visor.
        var collar=P(0,0,unit==3?11:-11);
        m.Round(collar,P(-1),y,17*s,17*s,carbon,.88);
        if(east)m.Round(P(-19),P(12),y,16*s,11*s,plate,.72,near);
        else Tile(-20,11,0,0,16,10,joint,.82);
        if(near)
        {
            Tile(-19,4,0,9,10,2,top,.71);
            Tile(-13,6,0,11,3,1,band,.65);
            Tile(-21,-20,0,0,10,5,carbon);
            Tile(-22,-21,0,1,6,1.65,band);
        }
        for(int k=-1;k<=1;k+=2)
        {
            if(east)m.Round(P(-17,14*k),P(18,14*k,-1),y,7*s,10*s,top,.36,near);
            else Tile(-14,14,15*k,0,6,10,plate,.57);
            Tile(-13,-8,15*k,0,6.4,10.4,band,.95);
            if(near)
            {
                // Inset side panels, a recessed turntable and two lights, mirrored on both cheeks.
                m.Round(P(-3,19*k,0),P(-3,21.8*k,0),rig.Along,7.5*s,7.5*s,carbon,.91,true);
                m.Round(P(-3,21.7*k,0),P(-3,22.4*k,0),rig.Along,5.6*s,5.6*s,alloy,.78,true);
                m.Round(P(-3,22.4*k,0),P(-3,22.9*k,0),rig.Along,3.8*s,3.8*s,joint,.87,true);
                Tile(-5,0,23*k,.3,.45,1.1,band);
                Tile(4,11,19*k,.5,1.35,4,carbon,.86);
                Tile(6,10,20.4*k,1.5,.4,.85,band);
                Tile(-11,7,10*k,8.5,2.1,1.4,top,.64);
                Tile(-17,-15,21*k,1,1,6.5,carbon);
            }
        }
        head=false;
        switch(type)
        {
            case 0:
                for(int k=-1;k<=1;k+=2)
                {
                    Tile(5,27,k*6,0,5,5,alloy,.78);
                    Drum(25,49,k*6,0,3.8,carbon,.81);
                    Tile(45,54,k*6,0,4.6,4.6,plate,.8);
                    Tile(44,46,k*6,0,4.9,4.9,band);
                    if(near)Drum(53.8,54.3,k*6,0,2.4,carbon);
                }
                break;
            case 1:
                // Compact rotary cluster with paired side drums.
                Drum(6,23,0,0,10,carbon,.9);
                for(int k=-1;k<=1;k+=2)
                {
                    Drum(-13,7,21*k,0,10,alloy,.89);
                    Drum(7,9,21*k,0,9,carbon);
                    Drum(9,10,21*k,0,5.6,band);
                    for(int j=-1;j<=1;j+=2)Drum(19,40,k*3.3,j*3.3,2.8,joint);
                }
                Drum(30,34,0,0,8,band);break;
            case 2:
                // A long split projector with a violet centre strip.
                Tile(4,37,0,0,11,8,carbon,.66);
                Tile(30,72,0,0,5,4,0xBB9DFF,.5);
                for(int k=-1;k<=1;k+=2)
                {
                    Tile(13,40,9*k,0,5,8,top,.68);
                    Tile(38,74,7*k,0,4,5,plate,.64);
                    if(near)
                    {
                        Tile(39,66,10.3*k,0,.95,2.6,carbon,.75);
                        Tile(41,63,11.3*k,0,.4,.85,0xBD99FF);
                    }
                    Tile(69,75,7*k,0,3.7,4.6,joint,.79);
                    if(near)for(int j=0;j<3;j++)Tile(20+j*6,23+j*6,9*k,0,5,8,0xA48CFF,.9);
                    Tile(65,69,7*k,0,3.9,5,0xD6BFFF);
                }
                break;
            case 3:
                for(int k=-1;k<=1;k+=2)
                {
                    Tile(-12,23,k*15,1,10,13,top,.87);
                    Tile(-9,-5,k*15,1,10.2,13.3,band);
                    Tile(21,27,k*15,1,9.3,11.8,carbon,.89);
                    if(near)
                    {
                        Tile(-2,17,24.5*k,1,1.2,8,joint,.86);
                        for(int j=0;j<3;j++)Tile(j*5,3+j*5,25.9*k,1,.6,5,j==0?band:alloy,.87);
                        Tile(-6,13,15*k,13,5,1.5,plate,.86);
                    }
                    for(int j=-1;j<=1;j+=2)
                    {
                        Drum(26,28,15*k,1+j*5,4.6,alloy,.92);
                        Drum(28,28.5,15*k,1+j*5,3.4,0x59D4FF);
                    }
                }
                Tile(-3,4,0,11,2,7,joint);
                Tile(-3,1,0,18,14,4,plate,.91);
                Tile(1,2,0,18,10,1.6,0x63EEFF);break;
        }
    }
}
