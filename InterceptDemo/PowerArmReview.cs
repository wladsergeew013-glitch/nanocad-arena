namespace CadDustLab;
public sealed partial class Combat
{
    internal void ReviewPower(Player p,Action<string,Frame> save,TextWriter report)
    {
        RestartRound(p,true);Time=freezeEnds+10;Bots.Clear();
        home.HQ.ReplaceLosses=false;autoEconomy=false;incomeAt=aiAt=planAt=Time+500;
        var site=new V(850,-256,64.03);
        p.Place(scene,site,0);lastEye=site;lastYaw=0;Armor=160;
        scene.HideInterface=false;
        void Check(bool ok,string part)
        {
            if(!ok)throw new InvalidOperationException("exo / "+part+" / "+Time+" / "+Weapon.Id+" / "+ArmView()+" / "+Menu);
            report.WriteLine("Exo / "+part);
        }
        void Steps(int count=1,GameInput input=default)
        {
            for(int i=0;i<count;i++)Advance(p,input,.025);
        }
        void Shot(string name)
        {
            var view=Snapshot() with{Notice="",Field=Orders.Empty};
            save(name,scene.Render(Time,p.Camera,view));
        }
        void Outside(string name)
        {
            var view=Snapshot() with{Notice="",Field=Orders.Empty};
            var actor=new ActorView(11,site,false,0,0,false){Heading=Math.PI-.66,Life=100,Carry=0,Suit=suit,
                Class=suit==1?Specialty.Assault:Specialty.Heavy,Kit=Weapon.Id,Arm=view.Arm,EdgeTime=Time};
            var camera=new CameraPose(site+new V(0,-153,-26),0,-.045);
            scene.HideInterface=true;
            save(name,scene.Render(Time,camera,view with{Hidden=true,Arm=default,Actors=new[]{actor},PlayerEye=camera.Eye,PlayerYaw=camera.Yaw}));
            scene.HideInterface=false;
        }
        var hold=new GameInput{RightHeld=true};
        var cycle=new GameInput(Actions:new[]{(int)'Z'});
        Check(SupportsHeavy(false,1)&&!SupportsHeavy(false,0)&&!SupportsHeavy(true,1)&&SupportsHeavy(true,2),"faction restrictions");
        suit=1;skills=0;primary=issue[0]="cyclone";Equip(Kits[primary],false);magazines[primary]=120;reserves[Kits[primary].Rule.Ammo.Id]=120;
        Check(!ArmView().Active&&Math.Abs(MaxSpeed-158.4)<.001,"two hands in medium armour");
        Steps(10);Shot("two-hands");Outside("two-hands-outside");
        var rotor=WeaponMesh.Get(Kits["cyclone"],0);
        Check(rotor.Parts.Where(k=>Math.Max(k.A.Z,k.B.Z)>7.8).All(k=>k.Stock==CadDustLab.Stock.Shoulder)
            &&rotor.Parts.Any(k=>k.Stock==CadDustLab.Stock.Shoulder&&k.A.X< -12),"detachable front and rear grips");
        suit=2;
        Check(ArmView() is {Active:true,Left:null,Precision:false}&&Math.Abs(MaxSpeed-196.8)<.001,"one arm + default fist");
        Shot("power");Outside("power-outside");
        var victim=new Bot{Id=1,Enemy=true,IsCt=true,Health=900,Eye=p.Eye+new V(0,67,0)};
        Steps(1,hold);Steps(5);
        Check(punchPending&&ArmView().Punch>0,"wind-up");
        Shot("punch");Outside("punch-outside");
        Bots.Add(victim);
        int hit=Hits;
        Time=punchAt+ImpactAt-.001;ServiceLeft(p.Camera,false,false);
        Check(punchPending&&victim.Health==900&&hit==Hits,"no contact on the backswing");
        Time=punchAt+ImpactAt+.001;ServiceLeft(p.Camera,false,false);
        Shot("punch-hit");Outside("punch-hit-outside");
        Check(effects.Count(x=>x.Pulse)==1,"one capacitor discharge at contact");
        Check(Hits==hit+1&&victim.Health<900&&!punchPending,"delayed impact");
        double health=victim.Health;
        Time+=.01;ServiceLeft(p.Camera,false,false);ArmTrigger(p.Camera);
        Check(!punchPending&&health==victim.Health,"no repeated damage or early second swing");
        Time+=1;ArmTrigger(p.Camera);
        ServiceLeft(p.Camera,true,true);
        Time+=ImpactAt+.01;ServiceLeft(p.Camera,false,false);
        Check(health==victim.Health&&!punchPending,"menu cancels punch");
        Bots.Clear();Steps(40);
        stored.Add("m249");issue[1]="m249";magazines["m249"]=60;reserves[Kits["m249"].Rule.Ammo.Id]=80;
        Check(ArmView().Left==null,"second mount locked until research");
        home.Mask|=1<<4;
        Check(ArmView() is {Left:"m249",Ammo:60}&&Ammo==120,"two independent guns");
        Shot("pair");Outside("pair-outside");
        Steps(1,hold);
        Check(Ammo==120&&ArmView().Ammo==59,"right button fires left arm only");
        Steps(4);Steps(1,new GameInput(Fire:true){RightHeld=true});
        Check(Ammo==119&&ArmView().Ammo==58,"both triggers");
        Shot("pair-fire");
        Steps(40,new GameInput(Fire:true){RightHeld=true});
        Check(Ammo is >=97 and <=99&&ArmView().Ammo is >=46 and <=47,"both automatic rates");
        Reload();Steps(10);
        Check(ArmView().Load>0&&reloadEnds>Time,"two reloads");
        Steps(180);
        Check(ArmView().Ammo==60&&magazines["m249"]==60,"left magazine replenished");
        Steps(1,cycle);
        Check(ArmView() is {Active:true,Left:null,Precision:false},"manual fist");
        Steps(1,cycle);
        Check(ArmView().Precision,"aim mode");
        Steps(1,cycle);
        Check(ArmView() is {Left:"m249",Precision:false},"pair again");
        Equip(Kits["glock"],false);
        Check(!ArmView().Active&&Math.Abs(MaxSpeed-196.8)<.001,"same exosuit speed for pistol");
        Equip(Kits["cyclone"],false);Steps(12);
        foreach(var id in Catalog.Where(w=>w.Category==5&&w.Id!=primary).Select(w=>w.Id))
        {
            stored.Clear();stored.Add(id);issue[1]=id;magazines[id]=Kits[id].Magazine;
            Time+=2;ArmTrigger(p.Camera);
            Check(ArmView().Left==id&&magazines[id]==Kits[id].Magazine-1,"left "+id);
        }
        report.WriteLine("Power arm checks passed");
        Menu=4;precisionMenu=false;
        Equip(Kits["galil"],false);
        upgrades["galil"]=Module.Focus;
        upgrades["ak47"]=Module.Focus;disabledMods["ak47"]=Module.Focus;
        finishes["m4a1"]=1;
        V[] hover={new(-518,-237,0),new(-528,-36,0),new(-210,137,0),new(-517,159,0)};
        Fitting[]? initial=null;
        for(int i=0;i<hover.Length;i++)
        {
            shopPointer=hover[i];
            var snap=Snapshot();
            initial??=snap.DisplayGuns;
            Check(snap.DisplayGuns.Length>=5&&snap.DisplayGuns.SequenceEqual(initial)&&
                snap.DisplayGun("galil").Parts==Module.Focus&&snap.DisplayGun("ak47").Parts==0&&
                snap.DisplayGun("m4a1").Finish==1&&snap.DisplayGun("m4a1").Parts==0,"per-weapon shop state "+i);
            Shot("arsenal-"+i);
        }
        Menu=-1;
        Check(Snapshot().DisplayGuns.Length==0,"no per-frame catalogue outside shop");
    }
}
