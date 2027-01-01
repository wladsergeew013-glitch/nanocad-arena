namespace CadDustLab;

public sealed partial class Combat
{
    internal static void CheckComparison(string folder,Scene field,Team team,TextWriter report,Action<string,Frame> save)
    {
        bool east=team==Team.CT;
        string tag=(field.Arena.Snow?"snow-":"port-")+(east?"east":"west");
        string profile=Path.Combine(folder,"compare-"+Guid.NewGuid().ToString("N"));
        var prefs=new CombatPreferences(9,1,4,10,team,UiLanguage.Russian,false);
        Combat g=null!;
        Player p=null!;
        void Test(bool ok,string part)
        {
            if(!ok)throw new InvalidOperationException(tag+" / compare "+part+" / "+g.Menu+" / "+g.comparison);
            report.WriteLine(tag+" / "+part);
        }
        void Start()
        {
            p=new Player(field);
            g=new Combat(field,true,prefs);
            g.UseInfantryPresets(profile);
            g.RestartRound(p);
            g.Time=g.freezeEnds+1;g.autoEconomy=false;g.incomeAt=g.aiAt=g.planAt=g.Time+1000;
            g.home.HQ.ReplaceLosses=false;g.Bots.Clear();g.TeamCredits=2400;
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
            if(!keys.SequenceEqual(events))throw new InvalidOperationException("Lost compare action");
            Step(new(Actions:events));
        }
        void Point(double x,double y,bool fire=false)=>Step(new(Dx:x-g.shopPointer.X,Dy:g.shopPointer.Y-y,Fire:fire){PointerScale=1});
        void Click(double x,double y){Point(x,y,true);Keys();}
        void Shot(string name)=>save("compare-"+tag+"-"+name,field.Render(g.Time,g.RenderCamera(p),g.Snapshot()));
        LockerView View()=>g.Snapshot().Locker??throw new InvalidOperationException(tag+" / locker closed at "+g.Menu);
        LoadoutComparison Pair()=>View().Comparison??throw new InvalidOperationException(tag+" / comparison closed");
        string[] Files()=>Directory.GetFiles(profile).OrderBy(f=>f).Select(f=>f+"|"+File.GetLastWriteTimeUtc(f).Ticks+"|"+File.ReadAllText(f)).ToArray();
        void Save(InfantryPreset set,int page)
        {
            Test(set.Valid(set.East)&&LocalSettings.WriteJson(InfantryPreset.FileName(profile,set.East,page),set),"fixture "+page+" "+set.East);
        }
        var none=new Fitting("",0,0);
        var a=new InfantryPreset(1,east,2,0,0,0,new Fitting[]{
            new("ak47",Module.Scope3|Module.Precision|Module.Tempo|Module.Arc|Mounts.Perks,3),
            new("orion",0,1),none,new("deagle",0,0)});
        var b=new InfantryPreset(1,!east,1,0,0,0,new Fitting[]{
            new("aug",Module.SupportGrip,0),none,new("ak47",Module.Focus|Module.Brake|Module.Drum|Module.VerticalGrip,1),new("usp",0,0)});
        var prism=new InfantryPreset(1,true,3,2,0,4,new[]{none,none,none,none});
        void CheckModels(LoadoutComparison original)
        {
            // Assemble views in memory only. Use all valid catalog entries, with
            // different fittings and slot positions for the two factions.
            foreach(var gun in Catalog.Where(w=>w.Category>=1))
            {
                var fit=new Fitting(gun.Id,0,0);
                var mod=Module.None;
                for(Socket slot=Socket.Optic;slot<=Socket.Lower;slot++)mod|=Mounts.Options(gun,slot)[^1];
                var alt=new Fitting(gun.Id,mod|Mounts.Perks,3);
                int i=gun.Category==1?3:0,j=i==0?2:3;
                InfantryPreset Build(bool side,Fitting item,int start)
                {
                    var items=new[]{none,none,none,none};items[start]=item;
                    return new(1,side,2,0,0,start,items);
                }
                var home=Build(east,fit,i);
                var away=Build(!east,alt,j);
                var pair=LoadoutComparison.Open(new InfantryPreset?[]{home,null,null,null},new InfantryPreset?[]{null,null,away},east,0,i);
                Test(home.Valid(east)&&away.Valid(!east)&&pair.Right.Row==j&&pair.Right.Page==2,"matched "+gun.Id);
                g.comparison=pair;
                var screen=field.Render(g.Time,g.RenderCamera(p),g.Snapshot());
                Test(screen.Labels.Any(l=>l.Text==Armory.Name(gun,east))&&screen.Labels.Any(l=>l.Text==Armory.Name(gun,!east))&&
                     screen.Labels.All(l=>l.Position.X>=-800&&l.Position.X+l.Height*l.Text.Length*.61<800)&&
                     screen.Polygons.All(a=>a.Points.All(v=>double.IsFinite(v.X)&&double.IsFinite(v.Y))),"visible and bounded "+gun.Id);
                if(gun.Id=="aug")
                    Test(screen.Labels.Any(l=>l.Text=="Линза ×3")&&screen.Labels.Any(l=>l.Text=="Призма ×3"),"integrated optic");
            }
            var invalid=LoadoutComparison.Open(new InfantryPreset?[]{null,null,null,a},new InfantryPreset?[3],east,1,2);
            Test(invalid.Left==new ComparisonPick(east,3,0)&&invalid.Get(invalid.Right)==null,"no phantom gun in empty slot");
            var blades=new InfantryPreset?[]{prism,prism with{Blade=0},null};
            var p1=new LoadoutComparison(new InfantryPreset?[3],blades,new(true,0,4),new(true,1,4),0,.23,.14,false);
            g.comparison=p1;
            var bladeView=field.Render(g.Time,g.RenderCamera(p),g.Snapshot());
            Test(bladeView.Labels.Any(l=>l.Text=="-61")&&bladeView.Labels.All(l=>l.Text!="Ёмкость"),"blade to blade delta");
            g.comparison=original;
        }
        try
        {
            Start();
            Keys('B','R','C');
            Test(Pair().Left.Page==3&&Pair().Right.East!=east&&Pair().Get(Pair().Right)==null,"empty page uses issued, no foreign fallback");
            Shot("empty");Keys(27);
            Test(View().Comparison==null&&View().Page==1,"escape to empty page");
            Keys('B');
            Save(a,1);Save(b,1);Save(a with{Start=1},2);Save(prism,0);
            File.WriteAllText(InfantryPreset.FileName(profile,!east,2),"{");
            Start();
            Keys('B','R','2','X');
            var inventory=g.BeltView();
            var files=Files();
            int xp=g.xp,cash=g.TeamCredits;
            Test(View().Confirm=='X',"overwrite confirmation active");
            Point(0,-405);Shot("entry");Click(-35,365);
            Test(View().Confirm==0&&View().Order==null,"no pending overwrite or purchase");
            Test(Pair().Left==new ComparisonPick(east,1,0)&&Pair().Right==new ComparisonPick(!east,1,2),"matching rifle in another slot");
            Test(Pair().Get(Pair().Left)!.Same(a)&&Pair().Get(Pair().Right)!.Same(b),"both sides exact fittings");
            Point(0,-401);Shot("rifles");
            var stats=field.Render(g.Time,g.RenderCamera(p),g.Snapshot()).Labels;
            Test(stats.Any(l=>l.Text=="+25")&&stats.Any(l=>l.Text=="+1.54")&&stats.Any(l=>l.Text=="-0.4")&&
                 stats.All(l=>l.Text!="+0"&&l.Text!="-0"),"right minus left uses fitted parts");
            if(!field.Arena.Snow)CheckModels(Pair());
            Click(355,378);
            Test(Pair().Enlarged&&Pair().Right.Row==2&&Pair().Left.Row==0,"mouse inspect exact pair");Shot("detail");
            Point(328,-287,true);Point(365,-238,true);Point(0,-401);
            Test(Pair().Enlarged&&Pair().Angle!=LoadoutComparison.StartAngle,"rotate from bottom of enlarged model");
            Keys('T','J');
            Test(!Pair().Enlarged&&Pair().Angle==LoadoutComparison.StartAngle&&Pair().Tilt==LoadoutComparison.StartTilt,"return to default projection");
            g.Language=UiLanguage.English;Shot("english");g.Language=UiLanguage.Russian;
            var state=Pair();
            Keys('4','E',13,'X','Y');
            Test(Pair()==state&&Pair().Pages(!east).Length==3,"no buying, saving or issuing for opposite army");
            Keys(KeyActions.NextWeapon);
            Test(Pair().Right.Row==3&&Pair().Left.Row==0,"wheel selects sidearm on focused pane");
            Keys(40);Test(Pair().Right.Row==0,"wheel wraps to fixed optic");
            Keys(KeyActions.PreviousWeapon,38);Test(Pair().Right.Row==2,"previous skips empty positions");
            Click(71,175);Test(Pair().Right.Row==0&&Pair().Focus==1,"click weapon");
            Point(-380,80,true);Point(-270,134,true);
            Test(Pair().Dragging&&Pair().Focus==0&&Pair().Angle!=state.Angle&&Pair().Tilt!=state.Tilt,"linked rotation");
            Point(0,-410);Test(!Pair().Dragging,"drag release");Shot("angled");
            Keys('4');
            Test(Pair().Left.Page==3&&Pair().Get(Pair().Left)!.Same(View().Live!), "issued on local pane");
            Keys(39,'3');
            Test(Pair().Right.Page==2&&Pair().Get(Pair().Right)==null,"malformed profile unavailable");
            Keys('F','2',37,'3');
            Test(Pair().Left.East==east&&Pair().Right.East==east&&Pair().Focus==0,"same faction favorites");
            Point(0,-404);Shot("same");
            var identical=field.Render(g.Time,g.RenderCamera(p),g.Snapshot()).Labels;
            Test(identical.All(l=>!l.Text.StartsWith('+')&&!l.Text.StartsWith('-')),"identical weapons have no deltas");
            Click(-519,175);Test(Pair().Left.Row==1,"other main weapon");
            Point(0,-410);Shot("local");
            Click(-173,292);Test(Pair().Left.East!=east&&Pair().Right.East==east,"mouse changes faction");
            Keys(east?39:37,'1');
            Test(Pair().Get(Pair().Pick(Pair().Focus))!.Prism,"prism no gun row");
            Keys(40,38,KeyActions.NextWeapon);Click(154,375);Point(0,-404);Shot("prism");
            Test(Pair().Pick(Pair().Focus).Row==4,"prism keeps both hands");
            Click(589,380);
            Test(View() is {Page:1,Row:0,Comparison:null,Confirm:0,Angle:.25,Tilt:.18},"mouse back preserves original locker");
            Keys('C','C');Test(View().Comparison==null,"toggle comparison");
            Keys('C','0');Test(View().Comparison==null,"zero returns one level");
            Keys('C','B');
            Test(!g.MenuOpen&&g.comparison==null&&g.TeamCredits==cash&&g.xp==xp&&g.BeltView()==inventory&&g.Side==(east?-1:1),"no mutation or purchase");
            Test(files.SequenceEqual(Files()),"saved files and timestamps identical");
            Keys('B','R','C','H');Test(g.comparison==null&&!g.lockerOpen&&g.Menu==SettingsMenu,"settings leave compare mode");
            Keys(27,'B','R');Test(View().Comparison==null,"fresh entry");
        }
        finally
        {
            foreach(bool ct in new[]{false,true})for(int i=0;i<3;i++)File.Delete(InfantryPreset.FileName(profile,ct,i));
            if(Directory.Exists(profile))Directory.Delete(profile);
        }
    }
}
