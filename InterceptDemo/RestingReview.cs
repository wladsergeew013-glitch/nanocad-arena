namespace CadDustLab;
internal sealed partial class GameWindow
{
    private static void RestingReview(Action<string,Frame> save,TextWriter report)
    {
        var scene=Scene.Load(ArenaDefinition.Port);
        var centre=new V(850,-256,64.03);
        foreach(bool east in new[]{false,true})
        {
            string key=east?"collective":"dominion";
            foreach(var age in new[]{.22,.44,1.35})
            {
                var sheet=new Frame(new(),default,0,0);
                void R(int x,int y,int w,int h,int c)=>PortHud.Box(sheet.Polygons,x-800,450-y-h,w,h,c);
                void T(int x,int y,string text,int scale,int c)=>sheet.Labels.Add(new(new V(x-800,450-y,90),text,scale,c));
                int ink=east?0x65F4D6:0xFF974F;
                R(0,0,1600,900,0x0C1928);
                T(34,54,east?"КОЛЛЕКТИВ":"ДОМИНИОН",27,ink);
                T(321,52,age>.6?"ПОСЛЕ ПАДЕНИЯ":"ПАДЕНИЕ",23,0xDAE9F0);
                T(1340,52,"ПЕРЕХВАТ",23,0x93B6C5);
                for(int i=0;i<4;i++)
                {
                    bool medic=i==0,engineer=i==1&&!east;
                    int suit=i==3?2:east&&i==1?3:i==2?1:0;
                    var actor=new ActorView(4,centre,east,0,Math.Min(1,age/.6),false)
                    {
                        FallAge=age,Suit=suit,Class=medic?Specialty.Medic:engineer?Specialty.Engineer:
                            suit==3?Specialty.Prism:suit==2?Specialty.Heavy:Specialty.Assault,
                        Engineer=engineer,Medic=medic,Kit=suit==3?"knife":suit==2?"cyclone":"galil",
                        Heading=-.31,Variant=0,PodMask=3
                    };
                    V sight=new V(-.23,.57,1).Unit;
                    var across=sight.Cross(new(0,0,1)).Unit;
                    var vertical=across.Cross(sight);
                    var floor=centre-new V(0,0,64);
                    V Project(V q)=>new V(-across.Dot(q-floor),vertical.Dot(q-floor),0);
                    var pieces=WorldArt.Fallen(scene,actor,floor+sight*170,false,false).ToArray();
                    var points=pieces.SelectMany(p=>p.Points).Select(Project).ToArray();
                    var lo=new V(points.Min(t=>t.X),points.Min(t=>t.Y),0);
                    var hi=new V(points.Max(t=>t.X),points.Max(t=>t.Y),0);
                    var centrePx=(lo+hi)*.5;
                    if(points.Length<550||!double.IsFinite(centrePx.X+centrePx.Y)||pieces.Any(p=>p.FaceId!=-2004))throw new InvalidDataException("Body missing, wrong pick id or non-finite vertex");
                    double scale=Math.Min(365/(hi.X-lo.X),672/(hi.Y-lo.Y));
                    int start=25+i*391;
                    R(start,86,380,710,0xBDCACA);
                    T(start+12,853,i==0?"МЕДИК":i==1?(east?"ПРИЗМА":"ИНЖЕНЕР"):i==2?"ШТУРМОВИК":east?"ПЕРЕХВАТЧИК":"ЭКЗОСКЕЛЕТ",21,0xDFEFF2);
                    V Screen(V q)=>(Project(q)-centrePx)*scale+new V(start-610,10,0);
                    foreach(var part in pieces)
                        sheet.Polygons.Add(new(Array.ConvertAll(part.Points,Screen),part.Color){Finish=part.Finish});
                    report.WriteLine($"OK {key} {actor.Class} {age} {pieces.Length} facets");
                }
                save(key+"-fall-"+(int)Math.Round(age*100),sheet);
            }
            var p=new Player(scene);
            var g=new Combat(scene,true,new CombatPreferences(9,1,4,10,east?Team.CT:Team.T,UiLanguage.Russian,false));
            g.ReviewLoss(p,save,report,key);
        }
    }
}

public sealed partial class Combat
{
    internal void ReviewLoss(Player p,Action<string,Frame> save,TextWriter report,string key)
    {
        RestartRound(p,true);Time=freezeEnds+10;
        void Require(bool pass,string name)
        {
            if(!pass)throw new InvalidOperationException(key+" / "+name);
            report.WriteLine($"OK {key} {name}");
        }
        var site=new V(850,-256,64.03);
        p.Place(scene,site,0);lastEye=p.Eye;lastYaw=0;xp=330;skills=0;
        var ally=Bots.First(a=>!a.Enemy);
        ally.Role=2;ally.CrewKit=false;ally.Eye=site+new V(0,105,0);
        ally.Health=100;ally.Heading=.3;
        Damage(ally,500,false,ally.Eye);
        ally.Role=3;ally.Heading=1.5;
        var bot=Snapshot().Actors.Single(a=>a.Id==ally.Id);
        Require(bot.Medic&&!bot.Engineer&&bot.Fall>0&&bot.Heading==.3&&bot.PreviewPaint!=null,"appearance frozen at time of loss");
        FitSuit(2);
        int limit=Side<0?80:100;
        Require(Health==limit&&Armor==160&&Math.Abs(MaxSpeed-(Side<0?211.2:196.8))<.01,"heavy health / speed / shield");
        HurtPlayer(10000,p);
        FitSuit(1);
        DeathScene.Step(scene,.9);
        var body=Snapshot().Actors.Single(a=>a.Id==0);
        Require(body.Suit==2&&body.Fall>0&&body.PreviewPaint!=null&&Health==0,"dead armour cannot be replaced by next loadout");
        var snap=Snapshot();
        var view=new CameraPose(site+new V(-58,-57,94),.44,-.89);
        save(key+"-field-loss",scene.Render(Time,view,snap));
        FitSuit(2);
        ReturnPlayer(p,site,true);
        Require(Health==limit/2&&Armor==0,"revive returns half of current suit HP");
        ReturnPlayer(p,site,false);
        Require(Health==limit&&Armor==160,"fresh life restored with shield");
        var enemy=Bots.First(x=>x.Enemy);
        foreach(var member in new[]{ally,enemy})
        {
            FitTroop(member,Troop.Heavy);
            int raw=member.IsCt?80:100;
            Require(BotArmor(member)==Plating.Heavy&&Math.Abs(BotPace(member)-(member.IsCt?.88:.82))<.0001,"matching bot movement");
            foreach(int scale in new[]{50,100,150,200})
            {
                enemyHealth=scale;
                ReturnBot(member,member.Home,false);
                int max=raw*(member.Enemy?scale:100)/100;
                Require(member.Health==max&&member.Vest==160,"bot HP / shield "+scale);
                member.Health=0;
                ReturnBot(member,member.Home,true);
                Require(member.Health==max/2&&member.Vest==0,"bot revived "+scale);
                HealFoot(member,999,100,AidSource.Medic);
                Require(member.Health==max&&!CanDress(member),"bot medical cap "+scale);
            }
        }
        enemyHealth=100;
        RestartRound(p,true);
        Time=freezeEnds+10;
        p.Place(scene,site,0);lastEye=p.Eye;lastYaw=0;xp=330;skills=0;
        FitSuit(1);
        var foe=Bots.First(x=>x.Enemy);
        Bots.Clear();Bots.Add(foe);
        FitTroop(foe,Troop.Line);
        foe.Health=100;foe.Heading=Math.PI;foe.WeaponId="galil";
        foe.AimPoint=p.Eye;
        var origin=p.Eye+new V(0,164,0);
        for(int i=0;i<60;i++)
        {
            Time+=.08;foe.Eye=origin+new V(Math.Sin(i*.13)*12,0,0);
            foe.Heading=Math.Atan2(site.X-foe.Eye.X,site.Y-foe.Eye.Y);
            ViewState();
        }
        Require(filmCount==FilmSize&&!PlayingFilm,"bounded camera history");
        Time+=.06;
        foe.FiredAt=Time;foe.FireAxis=(p.Eye-new V(0,0,18)-foe.Eye).Unit;
        GunLight(foe,foe.Eye,p.Eye-new V(0,0,18),Kits["galil"]);
        var deathEye=foe.Eye;
        HurtPlayer(10000,p,foe.Eye,shooter:foe);
        Record(foe.Id,0,foe.IsCt,Armory.Name(Kits[foe.WeaponId],foe.IsCt));
        FinishFilm();
        DeathScene.Step(scene,.2);Time+=.2;ObserveFall(default,true);
        Require(Dead&&!MapOpen&&HasFilm&&following&&replaySpan>2.9&&replaySpan<3.13,"attacker found");
        int balance=TeamCredits,loss=Deaths;
        var followed=RenderCamera(p);
        Require((followed.Eye-foe.Eye).Length is >25 and <148,"external view");
        void Take(string name)=>save(key+"-"+name,scene.Render(Time,ViewPose(p),ViewState()));
        Take("killer");
        Time+=.2;foe.Eye+=new V(24,0,0);ObserveFall(default,true);
        Require(Math.Abs((RenderCamera(p).Eye-followed.Eye).Length-24)<.1,"camera follows movement");
        Time+=2.2;DeathScene.Step(scene,1.4);ObserveFall(default,true);
        Require(!MapOpen&&!following&&(RenderCamera(p).Eye-site).Length<188,"camera returns to body");
        Take("place");
        Handle('R');
        Require(PlayingFilm&&ViewState().Watch.Playing&&ViewState().Actors.Any(b=>b.Id==0),"replay from enemy eye with victim");
        foe.Eye+=new V(-90,134,0);
        Time+=replaySpan-.35;ObserveFall(default,true);
        Take("replay");
        Time+=.35;ObserveFall(default,true);
        var loop=ViewState();
        Require(loop.Actors.All(a=>a.Id!=foe.Id)&&loop.Viewer==foe.Id&&loop.Weapon.Id=="galil"&&loop.Flash&&
            (RenderCamera(p).Eye-deathEye).Length<.05,"final shot from historical pose");
        Take("finish");
        Require(Deaths==loss&&Dead&&TeamCredits==balance,"replaying does not apply the hit twice");
        Handle('M');Require(MapOpen&&!PlayingFilm,"map interrupts replay");Handle('M');
        Handle('R');Handle('R');Require(!PlayingFilm,"R toggles replay");
        Handle('R');Time+=4;ObserveFall(default,true);
        Require(!PlayingFilm&&!MapOpen,"end replay on field");
        ReturnPlayer(p,site,false);
        Require(!HasFilm&&!following&&filmCount==0&&!Dead,"history cleared on new life");
        Time+=1;HurtPlayer(10000,p);FinishFilm();
        Require(!HasFilm&&!following&&ViewState().Watch.Id==0,"unattributed casualty");
        ReturnPlayer(p,site,false);
        p.Place(scene,site,0);lastEye=site;lastYaw=0;
        var machine=rival;
        machine.Unit=2;machine.AirUntil=0;machine.Hull=500;machine.Position=site+new V(0,294,0);
        machine.Course=-Math.PI*.5;machine.Azimuth=machine.Course;machine.Elevation=-.095;
        for(int i=0;i<36;i++){Time+=.08;ViewState();}
        HurtPlayer(10000,p,UnitCenter(machine));
        FocusVehicle(machine,"SHELL");Record(-1,0,machine==rival&&Side>0,"SHELL");
        FinishFilm();Time+=.2;DeathScene.Step(scene,.2);ObserveFall(default,true);
        Require(Dead&&HasFilm&&following&&focusVehicle==rival,"vehicle history and external view");
        Take("gunner");
        Handle('R');Time+=.33;ObserveFall(default,true);
        var recorded=RenderCamera(p);
        Require(PlayingFilm&&ViewState().Watch.Vehicle==rival.VehicleId&&ViewState().Hidden&&
            DeltaXY(recorded.Eye,machine.Position)<.05,"gunner history viewed from cabin");
        machine.Serial++;machine.Position+=new V(-531,677,0);
        Require((recorded.Eye-RenderCamera(p).Eye).Length<.05,"replacement cannot retarget replay");
        Take("cabin-replay");
        ReturnPlayer(p,site,false);
        Require(focusVehicle==null&&!HasFilm&&!PlayingFilm,"new life forgets gunner");
    }
}