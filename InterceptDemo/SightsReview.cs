namespace CadDustLab;
#if !STRATEGY_LAB
using System.Drawing.Imaging;

internal sealed partial class GameWindow
{
    internal void SightsReview(string folder)
    {
        Directory.CreateDirectory(folder);
        using var report=File.CreateText(Path.Combine(folder,"sights-check.txt"));
        report.AutoFlush=true;
        foreach(var map in new[]{ArenaDefinition.Port,ArenaDefinition.Glacier})
        foreach(var side in new[]{Team.T,Team.CT})
        {
            int w=map.Snow?1600:1280;
            using var bitmap=new Bitmap(w,w*9/16);
            using var graphics=Graphics.FromImage(bitmap);
            canvas.Resize(bitmap.Size);
            var field=Scene.Load(map);
            var game=new Combat(field,true,new CombatPreferences(9,1,4,10,side,UiLanguage.Russian,false));
            game.SightReview(new Player(field),report,(name,frame)=>{
                canvas.Paint(graphics,frame,false,null);
                bitmap.Save(Path.Combine(folder,name+".png"),ImageFormat.Png);
            });
        }
    }
}

#endif
public sealed partial class Combat
{
    internal void SightReview(Player body,StreamWriter report,Action<string,Frame> save)
    {
        RestartRound(body,true);
        string tag=(scene.Arena.Snow?"snow":"port")+(Side>0?"-west-":"-east-");
        autoEconomy=false;Time=freezeEnds+2;incomeAt=aiAt=planAt=9999;
        var crew=Bots.ToArray();
        Bots.Clear();
        foreach(var unit in home.Vehicles.Concat(rival.Vehicles))unit.Unit=0;
        var heard=new List<GameAudio.Voice>();
        var signals=new List<Sound>();
        SoundOn=true;Stepped+=heard.Add;Played+=signals.Add;
        void Require(bool good,string name)
        {
            if(!good)throw new InvalidOperationException(tag+name+" / "+Menu+" "+Weapon.Id+" "+Snapshot().Notice);
            report.WriteLine("OK "+tag+name);
        }
        void Step(GameInput command=default)=>Advance(body,command,.025);
        void Key(int key)=>Step(new GameInput(Actions:new[]{key}));
        void Point(double x,double y,bool click=false)
        {
            var d=new V(x,y,0)-shopPointer;
            Step(new GameInput(Dx:d.X,Dy:-d.Y,Fire:click){PointerScale=1});
            if(click)Step();
        }
        void Picture(string name)
        {
            if(!scene.Arena.Snow||name=="integral"||name=="aim"||name=="awp"||name=="arc-flying"||name=="precision")
                save(tag+name,scene.Render(Time,RenderCamera(body),Snapshot()));
        }
        xp=350;TeamCredits=1150;home.Mask= (1<<20)-1;
        V street=default;double facing=0;
        bool Found()
        {
            for(int j=0;j<20;j++)
            for(int i=0;i<32;i++)
            {
                V q=new(888+(j%2==0?j:-j)*104,1395+(i%2==0?i:-i)*95,64.03);
                if(!scene.TryGroundAt(q-new V(407,83,0),out var origin)||Math.Abs(origin.Z-64)>1)continue;
                facing=Math.Atan2(407,83);
                body.Place(scene,origin,facing);street=body.Eye;
                if((street-origin).Length>4||scene.Trace(street-new V(0,0,9),street+new V(580,118,-19))<.999)continue;
                return true;
            }
            return false;
        }
        Require(Found(),"open run");
        Step();
        Key('B');Point(-677,259,true);Require(Menu==1,"pistols");
        Point(-303,267,true);Point(-620,185);Require(Menu==3,"submachine guns");Picture("range");
        Point(-155,265,true);Point(-240,-30);
        Require(Menu==4&&!precisionMenu&&Shop.At(shopPointer,false,false,false,Menu,false)=='7',"assault slots");Picture("assault");
        Point(21,266,true);Point(-249,123);
        Require(Menu==4&&precisionMenu&&Shop.At(shopPointer,false,false,false,Menu,true)=='6',"sniper slots");Picture("precision");
        Point(-249,123,true);Require(Weapon.Id=="awp"&&!MenuOpen,"mouse purchase");
        foreach(var id in new[]{"awp","scout","orion"})
        {
            if(id!="awp"){Key('B');Key('4');Key('0'+Kits[id].MenuSlot);}
            Require(Weapon.Id==id,"quick buy "+id);
            for(int i=0;i<9;i++)Step();
            Step(new GameInput(Aim:true));Require(ZoomLevel==1,"first optic "+id);Picture(id);
            Step(new GameInput(Aim:true));Require(ZoomLevel==2&&Fov<=24,"second optic "+id);Picture(id+"-high");
            Step(new GameInput(Aim:true));Require(!Scoped,"exit "+id);
        }
        Key('B');Key('4');Key('4');
        for(int i=0;i<9;i++)Step();
        Step(new GameInput(Aim:true));
        Require(Scoped&&Installed==Module.None&&Weapon.Id=="aug","stock sight active");
        Picture("integral");
        Step(new GameInput(Aim:true));
        foreach(var kit in Catalog.Where(w=>w.Shape is not ("knife" or "sniper")))
        foreach(var attachment in new[]{Module.None,Module.Focus})
        {
            var panels=WorldArt.FirstPerson(kit,0,Side<0,true,attachment,false,default,out _);
            bool Crosses(V[] points,double x,double y)
            {
                bool odd=false;
                for(int j=0,k=points.Length-1;j<points.Length;k=j++)
                {
                    var p=points[j];var q=points[k];
                    if((p.Y>y)!=(q.Y>y)&&p.X+(q.X-p.X)*(y-p.Y)/(q.Y-p.Y)>x)odd=!odd;
                }
                return odd;
            }
            int radius=kit.Id=="aug"&&Side>0&&attachment==Module.None?96:8;
            bool clear=true;
            for(int j=0;j<=16;j++)
            {
                double theta=Math.Tau*j/16;
                if(panels.Any(panel=>Crosses(panel.Points,j==16?0:Math.Sin(theta)*radius,j==16?0:Math.Cos(theta)*radius)))clear=false;
            }
            Require(clear,"sight clearance "+kit.Id+" "+attachment);
        }
        Key('B');Key('E');Key('1');Key('X');Key('B');
        drops.Clear();ownDropsUnderfoot.Clear();
        Require(Installed==(Module.Focus|Module.Arc)&&Weapon.Id=="aug","two fitted modules");
        for(int i=0;i<14;i++)Step();
        Step(new GameInput(Aim:true));Require(Scoped,"reflex");Picture("aim");
        Step(new GameInput(Aim:true));Key('X');Require(!arcMode,"no toggle from X");Picture("hip");
        for(int i=0;i<26;i++)
        {
            Step(new GameInput{Middle=true});
            if(i==9)Picture("handover");
        }
        Require(arcMode&&!Scoped&&signals.Contains(Sound.Snap),"held wheel switches once");
        Step(new GameInput(Aim:true));Require(!Scoped,"launcher sights");Picture("arc");
        int ammo=Ammo;
        Step(new GameInput(Fire:true));
        Require(Pulse is {Launched:true,Burst:false}&&signals.Contains(Side>0?Sound.Lob:Sound.IonLob)&&Ammo==ammo,"launch");
        for(int i=0;i<5;i++)Step();
        Picture("arc-flying");
        for(int i=0;i<28;i++)Step();
        Require(Pulse is {Burst:true}&&Snapshot().ShotMeters>0&&arcReady>Time,"detonate");Picture("arc-burst");
        signals.Clear();
        for(int i=0;i<291;i++)Step();
        Require(arcReady==0&&signals.Contains(Sound.Seal),"ready sound");
        Step(new GameInput{Middle=true});
        for(int i=0;i<22;i++)Step();
        Require(!arcMode&&Fire(body.Camera)&&Ammo==ammo-1,"resume primary");
        signals.Clear();Reload();
        for(int i=0;i<155;i++)Step();
        Require(Ammo==ammo&&signals.Contains(Side>0?Sound.Ready:Sound.Seal)&&signals.Contains(Side>0?Sound.Chamber:Sound.FluxReady),"synchronised reload");
        ShotsForReview();
        TestArmoryRecall();
        void TestArmoryRecall()
        {
            RestartRound(body,true);Time=freezeEnds+3;
            autoEconomy=false;incomeAt=aiAt=planAt=9999;
            Bots.Clear();xp=400;TeamCredits=1800;home.Mask=(1<<20)-1;
            body.Place(scene,street,facing);lastEye=body.Eye;
            suit=2;
            Require(Buy(Kits["aug"])&&Buy(Kits["cyclone"]),"buy two rifles");
            int credits=TeamCredits;
            foreach(var (id,number) in new[]{("galil",1),("cyclone",0),("knife",4),("aug",2)})
            {
                Key('0'+number);
                Require(Weapon.Id==id&&HasOrb,"key "+number);
            }
            Key('3');string sidearm=Weapon.Id;Require(Weapon.Category==1,"sidearm");
            Key('0');
            HurtPlayer(10000,body);
            int discarded=drops.Count;
            Require(Dead&&(!Owns("cyclone")||Side<0),"death clears held human weapon");
            ReturnPlayer(body,street,false);
            Require(Ammo==Weapon.Magazine&&Weapon.Id=="cyclone"&&Owns("aug")&&Owns("galil")&&
                drops.Count==discarded&&TeamCredits==credits,"full kit, no duplicate pickup or debit");
            Key('B');Picture("issue");Key('B');
            Key('3');HurtPlayer(10000,body);ReturnPlayer(body,street,false);
            Require(Weapon.Id==sidearm,"last sidearm");
            Key('0');Key(8);
            Require(!Owns("cyclone"),"drop heavy");
            HurtPlayer(10000,body);ReturnPlayer(body,street,false);
            Require(!Owns("cyclone")&&Owns("aug"),"manual discard persists");
            body.Place(scene,street,facing);lastEye=body.Eye;lastYaw=facing;
            Key('2');Key('Q');Key('1');
            Require(singleReady&&!EscapeHandledBySupport,"hip keeps launcher on pause");
            Step(new GameInput(Aim:true));for(int i=0;i<17;i++)Step();
            Require(EscapeHandledBySupport&&sightUp&&TubeZoom>.8,"optic");
            Key(27);Require(singleReady&&!sightUp&&!EscapeHandledBySupport,"escape lowers sight without loss");
            Key('Q');Key('Q');Key('1');Require(singleReady,"stowed and recalled");
            for(int i=0;i<18;i++)Step();
            var target=new Bot{Id=6,Health=120,Vest=100,IsCt=Side>0,Enemy=true,Rank=2,WeaponId="glock"};
            target.Eye=body.Eye+new V(Math.Sin(facing),Math.Cos(facing),0)*354;
            Bots.Add(target);
            int oldShots=Shots;
            Require(Fire(body.Camera),"real launcher action");
            for(int i=0;i<100&&roundsInFlight.Count!=0;i++){BeginMossFrame();Time+=.025;TickRounds(body,.025);}
            Require(Shots==oldShots+1&&Snapshot().RocketHit is {Health:120,Shield:72,Destroyed:true,Target:6},"direct rocket "+rocketHit);
            Time+=.124;Picture("rocket-hit");Time+=1.55;
            Require(Snapshot().RocketHit==default,"hit fades");
        }
        void ShotsForReview()
        {
            var target=crew.First(x=>x.Enemy);
            var step=new V(Math.Sin(facing),Math.Cos(facing),0);
            Bots.Add(target);target.Eye=body.Eye+step*140;target.Vest=80;target.Health=100;
            Time+=2;impactAt=0;heard.Clear();handling.Reset();
            Require(Fire(body.Camera)&&Snapshot() is {Contact:MossTarget.Actor,GuardHit:true}&&heard.Exists(v=>v.Kind==Sound.Ground),"shield registration");
            Picture("impact");
            signals.Clear();Reload();Equip(Kits["usp"],true);Bots.Clear();
            for(int i=0;i<150;i++)Step();
            Require(!signals.Contains(Sound.Ready)&&!signals.Contains(Sound.Seal)&&!signals.Contains(Sound.FluxReady)&&!signals.Contains(Sound.Chamber),"no stale reload");
        }
    }
}
