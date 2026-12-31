namespace CadDustLab;

public sealed partial class Combat
{
    internal void ReviewGrip(Player p,string profile,TextWriter report,Action<string,Frame> save)
    {
        string tag=(Demolition?"foundry":scene.Arena.Snow?"snow":"port")+(Side>0?"-west":"-east");
        void Require(bool ok,string part)
        {
            if(!ok)throw new InvalidOperationException(tag+" / "+part+" / "+Ammo+" / "+Reserve+" / "+Snapshot().Notice);
            report.WriteLine("OK "+tag+" / "+part);
        }
        void Snap(string name)=>save(name+"-"+tag,scene.Render(Time,RenderCamera(p),Snapshot()));
        void Click(double x,double y)
        {
            var d=new V(x,y,0)-shopPointer;
            Advance(p,new GameInput(Dx:d.X,Dy:-d.Y,Fire:true){PointerScale=1},.016);
            Advance(p,default,.016);
        }
        void ParkPointer()
        {
            var d=new V(723,-139,0)-shopPointer;
            Advance(p,new GameInput(Dx:d.X,Dy:-d.Y){PointerScale=1},.016);
        }
        void Open(){Handle('B');Handle('E');Handle('4');}
        UseInfantryPresets(profile);UseCareer(profile);RestartRound(p,true);
        autoEconomy=false;Time=freezeEnds+1;incomeAt=aiAt=planAt=9999;
        Equip(Kits["galil"],true);Money=0;xp=0;
        int original=Ammo;
        double spread=BulletSpread;
        Open();Click(492,-31);
        Require(workbench.Part(Weapon)==Module.VerticalGrip&&Installed==Module.None,"preview only");
        Handle(13);
        Require(Installed==Module.None&&Money==0&&Ammo==original,"gate");
        if(Demolition)Money=3000;
        else
        {
            var request=new Fitting(Weapon.Id,Module.VerticalGrip,0);
            Require(request.RequiredXP(CareerBook)==70&&!QuoteGun(request,0,5000).Ready,"saved request blocked at zero");
            CreditService(CareerRole.Assault,25,Weapon.Id);Handle(13);
            Require(Installed==Module.None,"locked at 35");
            CreditService(CareerRole.Assault,25,Weapon.Id);
            Require(request.RequiredXP(CareerBook)==0&&QuoteGun(request,0,5000).Ready,"saved request available at 70 mastery");
        }
        ParkPointer();
        if(!Demolition)Snap("grip-bench");
        Handle(13);
        Require(Installed==Module.VerticalGrip&&Ammo==original&&
            (Demolition?Money==2450:xp==0),"price and model mastery");
        Handle('B');
        void SideView(string name)
        {
            if(Demolition||scene.Arena.Snow)return;
            var state=Snapshot();
            V f=new(Math.Sin(state.PlayerYaw),Math.Cos(state.PlayerYaw),0);
            V r=new(Math.Cos(state.PlayerYaw),-Math.Sin(state.PlayerYaw),0);
            V center=state.PlayerEye+f*16-new V(0,0,13);
            V ray=r*41-f*22;
            CameraPose view=new(center-ray,Math.Atan2(ray.X,ray.Y),0);
            save("grip-"+name+"-"+tag,scene.Render(Time,view,state with{ShoulderView=true,Actors=Array.Empty<ActorView>(),Notice=""}));
        }
        void Camera()
        {
            Handle('J');Advance(p,default,.016);
        }
        if(!Demolition)
        {
            Snap("grip-pov");Camera();
            Require(UseShoulder,"third person");
            Snap("grip-back");SideView("side");Camera();
            var preset=IssuedPreset();
            Require(preset!=null&&StoreInfantry(2,preset)&&InfantryPreset.Read(profile,Side<0,2)?.Same(preset)==true&&
                InfantryPreset.Read(profile,Side>0,2)==null,"preset per faction");
        }
        double Kick()
        {
            handling.Reset();Time+=.25;
            Require(Fire(p.Camera),"live shot");
            return handling.Pitch;
        }
        double hand=Kick();
        int remaining=Money;
        if(!Demolition)
        {
            xp=100;
            IssueSingle(new Fitting("galil",Module.VerticalGrip|Module.Drum,0));
            Require(Installed==(Module.VerticalGrip|Module.Drum)&&MagazineCapacity==60,"drum and grip");
            SideView("drum");
            IssueSingle(new Fitting("galil",Module.VerticalGrip|Module.Brake,0));
            double paired=Kick();
            Require(Math.Abs(paired/hand-.75)<1e-8,"combined kick under live fire");
            IssueSingle(new Fitting("galil",Module.VerticalGrip,0));
        }
        Open();Handle(40);Handle(13);Handle('B');
        Require(Installed==Module.None,"clear lower rail");
        double stock=Kick();
        Require(stock>0&&Math.Abs(hand/stock-.8)<1e-8,"actual recoil ratio");
        Open();Handle(40);Handle(13);Handle('B');
        handling.Reset();
        Require(Installed==Module.SupportGrip&&Math.Abs(BulletSpread/spread-.88)<1e-8,"angled grip spread");
        SideView("angled");
        Open();Handle(40);Handle(13);Handle('B');
        SideView("base");
        Require(Installed==Module.Arc,"launcher replaces support");
        Advance(p,new GameInput{Middle=true},.016);
        Require(arcMode&&Snapshot().ArcMode&&!Fire(p.Camera),"transfer blocks immediate shot");
        Advance(p,new GameInput{Middle=true},.04);
        Require(arcMode,"hold middle only switches once");
        Time+=.21;SideView("transfer");
        Time+=.33;SideView("aim");
        if(!Demolition)Snap("grip-arc");
        int ammo=Ammo;
        Require(Fire(p.Camera)&&Ammo==ammo&&arcReady>Time,"independent grenade cooldown");
        double until=arcReady;
        Open();Handle(40);Handle(13);Handle('B');
        Require(!arcMode&&Installed==Module.VerticalGrip&&Ammo==ammo&&
            (!Demolition||Money==remaining-400-Combat.Costs[5]),"clear launcher and refit without payment");
        Open();Handle(38);Handle(13);Handle('B');
        Require(Installed==Module.Arc&&arcReady==until,"no grenade reset by refitting");
        Require(Math.Abs(Mounts.Impulse(Module.Brake|Module.VerticalGrip)-.6)<1e-8,"multiplicative brake");
        Require(!new Fitting("galil",Module.VerticalGrip|Module.SupportGrip,0).Allowed(false)&&
            !new Fitting("galil",Module.VerticalGrip|Module.Arc,0).Allowed(false),"invalid rail combination");
        foreach(var gun in Catalog)
        {
            bool supported=gun.Shape is "rifle" or "smg" or "machinegun";
            var fit=new Fitting(gun.Id,Module.VerticalGrip,0);
            Require(fit.Allowed(gun.Category==1)==supported,"mount "+gun.Id);
            if(!supported||Demolition||scene.Arena.Snow)continue;
            Require(Workbench.AttachmentFramed(gun,Side<0,Module.VerticalGrip),"in frame "+gun.Id);
        }
    }
}
