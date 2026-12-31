namespace CadDustLab;

public sealed partial class Combat
{
    // Use real host samples and rendered frames on both maps and both teams.
    private void ReviewKits(Player body,V street,double facing,string tag,Action<bool,string> require,Action<string,Frame> save)
    {
        RestartRound(body,true);Time=freezeEnds+6;autoEconomy=false;incomeAt=aiAt=planAt=9999;
        Bots.Clear();TeamCredits=2400;home.Power=100;home.HQ.Metal=800;
        foreach(var unit in home.Vehicles.Concat(rival.Vehicles))unit.Unit=0;
        body.Place(scene,street,facing);lastEye=body.Eye;lastYaw=facing;
        void Tick(GameInput command=default)=>Advance(body,command,.025);
        void Key(int key)=>Tick(new GameInput(Actions:new[]{key}));
        void Photo(string name)
        {
            if(!scene.Arena.Snow||name=="medical"||name=="placing")
                save(tag+"kit-"+name,scene.Render(Time,RenderCamera(body),Snapshot()));
        }
        void Start()=>Tick(new GameInput(Actions:new[]{(int)'5'}){ToolHeld=true});
        void Wheel()
        {
            Start();
            for(int i=0;i<12;i++)Tick(new GameInput{ToolHeld=true});
        }
        void Hover(int id)
        {
            var d=KitDirection(id)*170-toolPointer;
            Tick(new GameInput(Dx:d.X,Dy:-d.Y){ToolHeld=true,PointerScale=1});
        }
        Tick();Key('6');
        if(KitLocation(body,out _).Length>0)
        {
            Wheel();Hover(1);Tick();Tick(new GameInput(Fire:true));Tick();
            require(placingKit&&kitIssue.Length>0&&crates.Count==0&&TeamCredits==2400,"kit terrain blocks placement");
            Key(27);Key('6');
            for(int i=1;i<=16;i++)
            {
                body.Place(scene,street,facing+i*Math.PI/8);
                if(KitLocation(body,out _).Length==0)break;
            }
            Tick();
        }
        require(KitLocation(body,out _).Length==0,"kit unobstructed ground");
        var start=body.Eye;
        double yaw=body.Yaw,pitch=body.Pitch;
        int ammo=Ammo,cash=TeamCredits;
        double power=home.Power;
        Tick(new GameInput(Score:true,Actions:new[]{(int)'5'}){ToolHeld=true});Tick();
        require(!MenuOpen&&crates.Count==0&&TeamCredits==cash,"kit scoreboard not a shortcut");
        Wheel();
        require(KitSnapshot() is {Open:true,Choice:-1}&&MenuOpen,"kit hold opens neutral");
        Photo("wheel");
        Tick();
        require(!MenuOpen&&!placingKit&&crates.Count==0&&TeamCredits==cash,"kit neutral release free");
        Wheel();Hover(1);Photo("medical");
        require(KitSnapshot() is {Choice:1,Issue:""}&&body.Yaw==yaw&&body.Pitch==pitch&&
            Across(start,body.Eye)<1,"kit mouse stays in wheel");
        Key(27);
        require(!MenuOpen&&!placingKit&&classId==0&&crates.Count==0,"kit escape keeps previous equipment");
        Wheel();Hover(2);Tick(new GameInput(Aim:true){ToolHeld=true});Tick();
        require(!MenuOpen&&!placingKit&&!Scoped&&classId==0,"kit secondary cancels");
        Wheel();Hover(1);CancelFieldKit();Tick(new GameInput{ToolHeld=true});Tick();
        require(!MenuOpen&&!placingKit&&classId==0&&crates.Count==0,"kit focus loss cancels");
        Wheel();Tick(new GameInput(Actions:new[]{KeyActions.PreviousWeapon}){ToolHeld=true});
        require(KitSnapshot().Choice==1,"kit scroll");
        Tick(new GameInput(Fire:true){ToolHeld=true});
        Tick(new GameInput(Fire:true));
        require(placingKit&&crates.Count==0&&Ammo==ammo&&TeamCredits==cash,"kit held click consumed");
        Tick();Key(27);
        require(!placingKit&&!MenuOpen&&TeamCredits==cash&&home.Power==power,"kit cancel preview free");
        TeamCredits=CachePrice-1;
        Wheel();Hover(0);Photo("funds");
        require(KitSnapshot().Issue.Length>0,"kit insufficient influence");
        Tick();
        require(!placingKit&&classId==0&&crates.Count==0,"kit no purchase below cost");
        TeamCredits=cash;
        Wheel();Hover(1);Tick();
        require(placingKit&&classId==1&&kitIssue==""&&TeamCredits==cash,"kit ground preview "+kitIssue);
        var spot=kitGround;Photo("placing");
        var right=new List<ScreenPolygon>();var left=new List<ScreenPolygon>();
        var render=Snapshot();
        ViewModels.Draw(right,render with{LeftHanded=false});
        ViewModels.Draw(left,render with{LeftHanded=true});
        require(right.Count>25&&left.Count==right.Count&&right.SelectMany(p=>p.Points).Min(p=>p.X)>0&&
            left.SelectMany(p=>p.Points).Max(p=>p.X)<0,"kit device mirrors without obscuring centre");
        if(Side<0&&!scene.Arena.Snow)save(tag+"kit-left",scene.Render(Time,RenderCamera(body),render with{LeftHanded=true}));
        home.Power=0;Tick(new GameInput(Fire:true));Tick();
        require(placingKit&&kitIssue.Length>0&&TeamCredits==cash&&crates.Count==0,"kit energy checked on commit");
        home.Power=(int)power;Tick(new GameInput(Fire:true));Tick(new GameInput(Fire:true));Tick();
        require(!placingKit&&crates.Count==1&&crates[0] is {Health:true,Uses:4}&&
            crates[0].Ground==spot&&crates[0].Bearing==lastYaw&&crates[0].East==(Side<0)&&Ammo==ammo&&
            TeamCredits==cash-CachePrice&&home.Power==power-CacheEnergy,"kit exactly one medical crate at preview");
        void InspectKit(string name,V lens)
        {
            V target=spot+new V(0,0,12);
            var yaw=crates[0].Bearing;
            lens=new V(lens.X*Math.Cos(yaw)+lens.Y*Math.Sin(yaw),lens.Y*Math.Cos(yaw)-lens.X*Math.Sin(yaw),lens.Z);
            var view=new CameraPose(target+lens,Math.Atan2(-lens.X,-lens.Y),
                Math.Atan2(-lens.Z,Math.Sqrt(lens.X*lens.X+lens.Y*lens.Y)));
            var frame=scene.Render(Time,view,Snapshot());
            save(tag+"kit-"+name,frame);
        }
        V threeQuarter=new(-67,-119,53);
        InspectKit("full",threeQuarter);
        Wheel();Hover(1);Photo("cooldown");
        require(KitSnapshot().Issue.Length>0&&toolReady[1]>Time&&toolReady[0]<=Time,"kit separate cooldown");
        Hover(0);Tick();Tick(new GameInput(Fire:true));Tick();
        require(placingKit&&kitIssue.Length>0&&TeamCredits==cash-CachePrice&&crates.Count==1,"kit occupied pad blocked");
        Photo("blocked");Tick(new GameInput(Aim:true));Tick();
        require(!placingKit&&!Scoped,"kit cancel occupied preview");
        Health=42;
        for(int i=0;i<10;i++)Tick(new GameInput(Forward:1));
        require(NearbyBox()==0,"kit box reachable");
        Key('E');Tick();
        require(Health==92&&crates[0].Uses==3,"kit use friendly medical cache");
        InspectKit("used",threeQuarter);
        InspectKit("rear",new V(58,116,43));
        Key('6');Start();Tick();
        require(crates.Count==1&&TeamCredits==cash-CachePrice,"kit tap also avoids occupied pad");
        Start();Hover(3);Tick();
        require(placingKit&&classId==3&&TeamCredits==cash-CachePrice,"kit rapid flick mine preview");
        Key(27);Tick();
        require(!placingKit&&laidMines.Count==0&&HasOrb,"cancel mine keeps grenade");
        Key('G');Tick();require(Throwing&&HasOrb,"G draws grenade");
        Key('G');Tick();require(!Throwing&&HasOrb,"G cancels unprimed grenade");
        Key('9');double ready=supplyAt=Time+10;Start();Tick();
        require(!placingKit&&supplyAt==ready&&classId==3,"kit tap respects cooldown");
        toolReady[3]=0;Start();Tick();
        require(placingKit&&classId==3,"kit tap previews current ability");
        Key(27);Tick();
        V oldCursor=cursor;
        sectors[4]=new(4,Side,Side,false);
        Wheel();Hover(2);Photo("engineer");Tick();
        var plan=PreviewBuild(Language,out _,out _);
        require(MapOpen&&fieldBuild&&buildMode>0&&classId==2&&!delegateWork&&plan.Ready&&
            toolSite==null&&TeamCredits==cash-CachePrice,"kit engineering uncharged "+plan.State);
        Photo("map");
        Key(27);Tick();
        require(!MenuOpen&&!fieldBuild&&toolSite==null&&cursor==oldCursor,"kit engineering escape");
        Wheel();Hover(2);Tick();Key(13);Tick();
        require(!MenuOpen&&cursor==oldCursor&&toolSite!=null&&!fieldBuild&&TeamCredits==cash-CachePrice,"kit field blueprint returns to combat");
        Key('M');Key('N');Key(27);
        require(MapOpen&&buildMode==0,"kit normal workshop back navigation");
        Start();
        require(MapOpen&&treeOpen&&!ChoosingKit,"kit map keeps 5 for research");
        CloseMenu();Tick();
        var job=toolSite!;
        require(job.Kind==Purchase.Cover,"kit first blueprint is cover");
        int metal=home.HQ.Metal;
        bool found=false;
        for(int i=0;i<16&&!found;i++)
        {
            double a=i*Math.PI/8;
            var hint=job.Site+new V(Math.Cos(a)*118,Math.Sin(a)*118,0);
            if(Math.Abs(hint.X-job.Site.X)<55||!scene.TryGroundAt(hint,out var origin))continue;
            body.Place(scene,origin,Math.Atan2(job.Site.X-origin.X,job.Site.Y-origin.Y));
            Tick(new GameInput{UseHeld=true});found=ProgressAt(Side<0,job)>0;
        }
        require(found,"kit usable construction marker "+hint);
        for(int i=0;i<32;i++)Tick(new GameInput{UseHeld=true});
        require(KitSnapshot().Assembling,"kit tool shown on actual work ticks");
        Photo("welder");
        Key('J');
        Tick(new GameInput{UseHeld=true});Photo("third");
        Key('J');
        double before=ProgressAt(Side<0,job);
        Tick();Tick();
        require(!KitSnapshot().Assembling&&before>0&&ProgressAt(Side<0,job)==before&&home.HQ.Metal==metal,"kit partial build pauses free");
        Photo("building");
        for(int i=0;i<175;i++)Tick(new GameInput{UseHeld=true});
        Tick();
        require(toolSite==null&&endurance[job.Slot+Sector.Count]>0&&
            home.HQ.Metal==metal-WorkSpecs.Metal(job.Kind),"kit cover completed and paid once "+hint);
        Photo("cover");
        body.Place(scene,street,facing);Tick();
        Key('6');Wheel();Hover(0);Tick();
        require(placingKit,"kit preview before switching panels");
        Key('M');
        require(!placingKit&&MapOpen&&crates.Count==1,"kit map cancels a preview without paying");
        CloseMenu();
        Wheel();Hover(1);Tick(new GameInput(Score:true));Tick();
        require(!ChoosingKit&&!placingKit&&!MapOpen&&!MenuOpen,"kit scoreboard cancels wheel");

        // Issue the other model at the same spot. Check every charge and
        // the projected counter against the actual, paid-for item.
        require(crates.Count==1&&crates[0] is {Health:true,Uses:3},"kit unused charges persist");
        for(int charge=3;charge>0;charge--)
        {
            Health=40;
            UseBox(0);
            require(Health==90&&(charge==1?crates.Count==0:crates.Count==1&&crates[0].Uses==charge-1),
                "kit medical charge "+charge);
            if(charge==2)InspectKit("medical-last",threeQuarter);
        }
        TeamCredits=2400;home.Power=100;
        require(DeployCache(spot,false)&&crates[0].Uses==4&&!crates[0].Health&&crates[0].East==(Side<0),"kit ammo case");
        InspectKit("ammo",threeQuarter);
        for(int charge=4;charge>0;charge--)
        {
            reserves[Kits[secondary].Rule.Ammo.Id]=0;
            UseBox(0);
            require(charge==1?crates.Count==0:crates.Count==1&&crates[0].Uses==charge-1,"kit ammo charge "+charge);
            if(charge==2)InspectKit("last",threeQuarter);
        }
    }
}
