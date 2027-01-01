namespace CadDustLab;

public sealed partial class Combat
{
    internal static void CheckLocker(string folder,Scene scene,Team team,TextWriter report,Action<string,Frame> save)
    {
        bool east=team==Team.CT;
        string tag=(scene.Arena.Snow?"snow-":"port-")+(east?"east":"west");
        string profile=Path.Combine(folder,"kit-"+tag+"-"+Guid.NewGuid().ToString("N"));
        var prefs=new CombatPreferences(9,1,4,10,team,UiLanguage.Russian,false);
        Combat g=null!;
        Player p=null!;
        void Test(bool ok,string part)
        {
            if(!ok)throw new InvalidOperationException(tag+" / locker "+part+" / "+g.Menu+" / "+g.Weapon.Id+" / "+g.Snapshot().Notice);
            report.WriteLine(tag+" / locker "+part);
        }
        void Step(GameInput input)=>g.Advance(p,input,.025);
        void Keys(params int[] keys)
        {
            var pending=new KeyActions();
            foreach(int k in keys)
                if(k is KeyActions.PreviousWeapon or KeyActions.NextWeapon)
                    pending.Wheel(k==KeyActions.PreviousWeapon?120:-120);
                else pending.Press(k,false);
            var events=pending.Drain();
            TestInput(keys.SequenceEqual(events));Step(new(Actions:events));
        }
        void TestInput(bool ok){if(!ok)throw new InvalidOperationException("Lost infantry action");}
        void Point(double x,double y,bool fire=false)=>Step(new(Dx:x-g.shopPointer.X,Dy:g.shopPointer.Y-y,Fire:fire){PointerScale=1});
        void Click(double x,double y){Point(x,y,true);Keys();}
        void Shot(string name)=>save("locker-"+tag+"-"+name,scene.Render(g.Time,g.RenderCamera(p),g.Snapshot()));
        LockerView View()=>g.Snapshot().Locker??throw new InvalidOperationException(tag+" / locker closed at "+g.Menu);
        InfantryOrder Order()=>View().Order??throw new InvalidOperationException(tag+" / no selection");
        void Start(string? custom=null)
        {
            p=new Player(scene);
            g=new Combat(scene,true,prefs);
            if(!scene.Arena.Snow)g.UseInfantryPresets(custom??profile);
            g.RestartRound(p);
            if(scene.Arena.Snow)g.UseInfantryPresets(custom??profile);
            g.Time=g.freezeEnds+1;g.autoEconomy=false;g.incomeAt=g.aiAt=g.planAt=g.Time+1000;
            g.home.HQ.ReplaceLosses=false;g.Bots.Clear();g.TeamCredits=2400;
        }
        void Unlock(){g.xp=400;g.home.Mask=(1<<20)-1;g.home.Power=300;g.home.HQ.Metal=180;}
        void EditFirst()
        {
            Keys('B','E','1',40,40,40,13,'2',40,13,'3',40,40,13,'4',40,40,13,'6',40,40,40,13,'B');
        }
        try
        {
            Start();
            Keys('B');Point(89,344);Shot("arsenal");Click(89,344);
            Test(View() is {Selected:null,Page:1,Row:0}&&View().Live?.Items[0].Id=="galil","empty preview");
            Shot("empty");Keys(27);
            Test(g.Menu==0&&!g.lockerOpen,"escape returns to armory");
            Keys('B','B','4','2');
            Test(g.Weapon.Id=="ak47"&&g.TeamCredits==2400,"free primary");
            Unlock();EditFirst();
            Module fitted=Module.Scope3|Module.Precision|Module.Tempo|Module.Arc;
            Test(g.Installed==fitted&&g.paint==3,"tuned main");
            Keys('B','8','3','0','B');
            Keys('B','5','3','B','4','8','B','1','3','1');
            Test(g.BeltView()==new WeaponBelt("ak47","cyclone","orion","deagle","ak47"){NoBlade=east}&&g.TeamCredits==2045,"four positions");
            Keys('B','R');Click(-245,266);Click(-162,-372);
            Test(View().Selected is {Start:0,Suit:2} selected&&selected.Items[0].Parts==fitted&&selected.Items[0].Finish==3,"favorite A recorded");
            Point(0,-320);Shot("favorite");
            Keys('B','2','B','R','2','X');
            Test(View().Confirm=='X'&&View().Selected!.Start==0,"overwrite requires confirmation");
            Keys('3','2');Test(View().Confirm==0&&View().Selected!.Start==0,"tab cancels overwrite");
            Keys('3','X');Test(View().Selected!.Start==1,"independent favorite B");
            Keys('B','0');g.EndRecording();
            var before=InfantryPreset.Read(profile,east,0)!;
            Test(before.Start==2&&before.Items[1].Id=="cyclone","active slot flushed on exit");
            Test(InfantryPreset.Read(profile,!east,0)==null&&InfantryPreset.Read(profile,!east,1)==null,"no other faction writes");
            Start();
            Test(g.Weapon.Id=="galil"&&g.Armor==100&&g.suit==1&&g.xp==0&&g.home.Mask==0&&g.upgrades.Count==0&&g.paint==0,"new match clean");
            Keys('B','R');Test(View() is {Page:0,Row:2}&&View().Selected!.Same(before),"last match restored");
            Point(25,-310);Shot("locked");Keys(13);
            Test(!Order().Whole.Ready&&g.TeamCredits==2400&&g.Weapon.Id=="galil"&&g.suit==1,"locked batch refused");
            Click(400,163);Test(View().Row==0&&!Order().Single.Ready,"attachment XP gate");
            g.xp=70;
            Test(Order().Single.Ready,"single primary available");
            Click(435,-229);
            Test(View().Confirm=='E'&&g.Weapon.Id=="galil","single swap confirmation");
            Click(442,-224);
            Test(!g.MenuOpen&&g.Weapon.Id=="ak47"&&g.suit==1&&g.Installed==fitted&&g.paint==3&&g.TeamCredits==2400,"one without other locked slots");
            Keys('B','R','1');Test(View().Selected!.Same(before),"last is stable during match");
            Keys('2');g.xp=400;
            Test(!Order().Whole.Ready&&!Order().Rows[1].Ready&&!Order().Rows[2].Ready,"research gate");
            Unlock();g.TeamCredits=354;
            Test(Order().Whole.Fee==355&&!Order().Whole.Ready,"sum before spending");
            Keys(13,13);
            Test(g.TeamCredits==354&&g.suit==1&&g.BeltView().Two==""&&g.BeltView().Pistol!="deagle","no partial transaction");
            g.TeamCredits=955;
            var worker=new Bot{Id=1,Health=100,Enemy=false,IsCt=east,Project=new(Purchase.Flag,0,p.Eye,true)};
            g.Bots.Add(worker);var reserved=Order();g.AcceptInfantry(false);g.AcceptInfantry(false);g.Bots.Clear();
            Test(reserved.Available==155&&!reserved.Whole.Ready&&g.TeamCredits==955&&!g.Owns("orion"),"engineer reserve protected");
            Keys(KeyActions.NextWeapon);Test(View().Row==1,"scroll preview");
            Point(-322,-30,true);Point(-402,18,true);Keys();
            Test(Math.Abs(View().Angle-.25)>.4&&View().Tilt!=.18&&!View().Dragging,"model rotation");
            Point(35,-310);Shot("heavy");
            Click(322,51);Test(View().Row==1,"slot pin");
            Click(481,-372);Test(View().Confirm==13&&g.TeamCredits==955,"confirm return");
            g.TeamCredits=340;Click(481,-372);
            Test(g.TeamCredits==340&&!g.Owns("cyclone")&&g.suit==1,"price recheck on second click");
            g.TeamCredits=955;Keys(13);Shot("confirm");Keys(13);
            Test(!g.MenuOpen&&g.TeamCredits==600&&g.Weapon.Id=="ak47"&&g.suit==2&&g.Armor==160,"batch paid once");
            Test(g.IssuedPreset()!.Same(InfantryPreset.Read(profile,east,1)!),"all attachments and keys");
            int count=g.drops.Count;
            g.Armor=17;g.Health=61;g.magazines["ak47"]=4;g.reserves[g.Weapon.Rule.Ammo.Id]=2;
            Keys('B','R','2',13);
            Test(!g.MenuOpen&&g.Health==61&&g.Armor==17&&g.Ammo==4&&g.Reserve==2&&g.TeamCredits==600&&g.drops.Count==count,"idempotent no resupply");
            foreach(var (digit,id) in new[]{('0',"orion"),('2',"cyclone"),('3',"deagle"),('4',east?"deagle":"knife"),('1',"ak47")})
            {
                Keys(digit);Test(g.Weapon.Id==id&&g.HasOrb,"key "+digit);
                if(digit=='4')Test(g.BeltView().At(4)==(east?"":"knife")&&g.Turbines.Fitted==east,"chassis utility or melee");
            }
            Keys('B','R');Click(560,265);
            Test(View() is {OnSoldier:true,Row:0}&&View().Live!.Start==0,"live page");
            Point(480,161,true);Point(452,67,true);Shot("move");Keys();
            Test(g.BeltView()==new WeaponBelt("cyclone","ak47","orion","deagle","ak47"){NoBlade=east}&&View().Row==1&&
                g.paint==3&&g.Ammo==4&&g.TeamCredits==600,"swap keeps gun state");
            Point(422,60,true);Point(432,-125,true);Keys();
            Test(g.BeltView().Pistol=="deagle"&&g.BeltView().Two=="ak47","no sidearm swap");
            Point(444,65,true);Point(455,160,true);Keys();
            Test(g.BeltView().One=="ak47","swap back");
            Click(408,-112);Click(388,-237);
            Test(g.modulesOpen&&g.Weapon.Id=="deagle"&&g.nextWeapon=="ak47","go straight to sidearm bench");
            Keys('1',40,13,27);
            Test(View() is {OnSoldier:true,Row:3}&&View().Live!.Items[3].Parts==Module.Focus&&g.TeamCredits==600,"bench returns to selected row");
            Click(387,63);Click(410,-380);
            Test(g.nextWeapon=="cyclone"&&g.Weapon.Id=="deagle"&&g.Armor==17,"set next spawn without switching now");
            Point(0,-320);Shot("live");
            Keys('Y');Test(View().Confirm=='Y',"quick save warning");Keys('Y');
            Test(View() is {Page:2}&&View().Selected!.Items[3].Parts==Module.Focus,"quick save from issued");
            Keys('B');g.HurtPlayer(10000,p);g.ReturnPlayer(p,g.lastEye,false);
            Test(g.Weapon.Id=="cyclone"&&g.Owns("orion")&&g.TeamCredits==600,"death keeps belt and deployment");
            Keys('1');Test(g.paint==3&&g.Installed==fitted,"tuned after death");
            Keys('B','R','3');g.Language=UiLanguage.English;
            Point(0,-320);Shot("english");
            Keys('B');g.Language=UiLanguage.Russian;
            g.ChangeTeam(east?Team.T:Team.CT,p);
            Test(g.infantryPages[g.FactionPage,0]==null&&g.infantryPages[g.FactionPage,1]==null,"side switch isolated");
            g.ChangeTeam(team,p);
            Test(g.infantryPages[g.FactionPage,0]!.Same(before),"switch back retains previous match");
            Start();
            Unlock();
            // The previous match can be pinned without removing or buying a gun.
            var last=InfantryPreset.Read(profile,east,0)!;
            int cash=g.TeamCredits;
            Keys('B','R','1','X','X');
            Test(View().Page==1&&View().Selected!.Same(last)&&cash==g.TeamCredits&&g.Weapon.Id=="galil","pin previous without purchase");
            Keys('B');
            // Exercise untrusted local data with a real save / reload in a fresh match.
            var file=InfantryPreset.FileName(profile,east,1);
            void Reject(InfantryPreset value,string note)
            {
                Test(LocalSettings.WriteJson(file,value)&&InfantryPreset.Read(profile,east,1)==null,"reject "+note);
            }
            InfantryPreset With(int i,Fitting item)
            {
                var parts=(Fitting[])before.Items.Clone();parts[i]=item;
                return before with{Items=parts};
            }
            Reject(before with{Version=3},"bad version");
            Reject(before with{East=!east},"wrong side");
            Reject(before with{Suit=0},"heavy gun in light suit");
            if(east)Reject(before with{Suit=1},"heavy Collective gun in medium");
            else if(!(before with{Suit=1}).Valid(false))throw new InvalidOperationException("Dominion medium two-hand kit");
            Reject(before with{Items=null!},"missing slots");
            Reject(before with{Start=8},"bogus active slot");
            Reject(With(0,new(null!,0,0)),"null key");
            Reject(With(0,new("unknown",0,0)),"unknown gun");
            Reject(With(0,before.Items[2]),"duplicates");
            Reject(With(3,before.Items[0]),"rifle as pistol");
            Reject(With(0,new("galil",Module.Focus|Module.Scope2,0)),"two optics");
            Reject(With(0,new("aug",Module.Scope3,0)),"integral optic replacement");
            Reject(With(0,new("ak47",Module.Arc|Module.SupportGrip,0)),"duplicate lower rail");
            Reject(With(0,new("ak47",(Module)0x8000,0)),"unknown module");
            Reject(With(0,new("ak47",0,9)),"bad paint");
            File.WriteAllText(file,new string('X',4097));
            Test(InfantryPreset.Read(profile,east,1)==null,"reject oversized profile");
            File.WriteAllText(file,"{bad");
            Start();Keys('B','R','2',13);
            Test(View().Selected==null&&g.Weapon.Id=="galil"&&g.TeamCredits==2400,"truncated file treated as empty");
            Keys('X','B');
            Test(InfantryPreset.Read(profile,east,1)?.Items[0].Id=="galil","repair malformed favorite");
            var good=File.ReadAllText(file);
            Start(file);Keys('B','R','2','X');
            Test(View().Notice!=""&&View().Selected==null&&File.ReadAllText(file)==good&&g.TeamCredits==2400,"cannot save to a file");
            Start();Unlock();
            if(!east)
            {
                g.suit=2;
                var floor=g.lastEye-new V(0,0,64);
                var loot=new DropView(9000,"phase",floor,0,2,1,g.Time);
                g.drops.Add(loot);
                Test(g.PickupNearby(true,true,loot)&&g.Weapon.Id=="phase","loot in hand");
                Keys('B','R','3','X','X');
                Test(View().Selected!.Items.All(t=>t.Id!="phase")&&g.TeamCredits==2400,"pickup cannot become a permanent issue by saving");
                var items=new Fitting[]{new("phase",Module.Focus,2),new("",0,0),new("",0,0),new("glock",0,0)};
                var phase=new InfantryPreset(1,false,2,0,0,0,items);
                Test(phase.Valid(false),"valid phase loadout");
                g.infantryPages[g.FactionPage,2]=phase;g.xp=100;
                Test(!Order().Single.Ready&&Order().Single.Fee==280,"loot still needs XP and influence");
                Keys('E');Test(g.Weapon.Id=="phase"&&g.TeamCredits==2400&&g.MenuOpen,"no free issue from loot");
                g.xp=400;Keys('E');
                Test(g.Weapon.Id=="phase"&&g.Ammo==2&&g.TeamCredits==2120&&g.IssuedPreset()!.Items[1].Id=="phase"&&g.BeltView().One=="galil","purchase into first free slot without free magazine");
                Keys('B','R','3','E');Test(g.TeamCredits==2120&&g.Ammo==2,"no duplicate payment for issued gun");
                Keys(8);g.EndRecording();
                Test(InfantryPreset.Read(profile,false,0)!.Items.All(t=>t.Id!="phase"),"discard is not recalled on exit");
            }
            if(east)
            {
                Keys('B','8','7','2');
                Test(g.Infiltrator&&g.edgeKit==1,"prism equipped");
                Keys('B');Click(93,341);Keys('2','X','X');
                Test(View().Selected is {Prism:true,Blade:1},"prism saved");
                g.EndRecording();Start();
                Keys('B','R');Test(View().Selected!.Prism&&!Order().Whole.Ready,"prism locked until XP");
                g.xp=70;Point(0,-310);Shot("prism");Keys(13);
                Test(!g.MenuOpen&&g.Infiltrator&&g.Weapon.Id=="knife"&&g.edgeKit==1&&g.Armor==50,"prism restored");
                Keys('B','8','2','B');
                Test(!g.Infiltrator&&g.Weapon.Id=="galil","ranged belt preserved");
            }
            Start();Keys('B','4','2');Unlock();EditFirst();
            g.RestartRound(p,true);
            Test(g.Weapon.Id=="galil"&&g.xp==0&&g.Installed==Module.None&&g.finishes.Count==0&&g.TeamCredits==2400,"manual restart resets progress");
            Keys('B','R','1');Test(View().Selected?.Items[0].Id=="ak47","manual restart keeps recipe");
            Keys('H');Test(!g.lockerOpen&&g.Menu==SettingsMenu,"settings exit clears locker");
            Keys(27,'B');Test(g.Menu==0&&!g.lockerOpen,"no stale overlay");
            if(!east&&!scene.Arena.Snow)
            {
                var arena=Scene.Load(ArenaDefinition.Foundry);
                var demo=new Combat(arena,true);
                var player=new Player(arena);
                demo.UseInfantryPresets(profile);demo.RestartRound(player);
                demo.Handle('B');demo.Handle('R');
                Test(!demo.CanRecall&&!demo.lockerOpen&&demo.Snapshot().Locker==null,"demolition unaffected");
            }
        }
        finally
        {
            foreach(bool ct in new[]{false,true})for(int i=0;i<3;i++)File.Delete(InfantryPreset.FileName(profile,ct,i));
            if(Directory.Exists(profile))Directory.Delete(profile);
        }
    }
}
