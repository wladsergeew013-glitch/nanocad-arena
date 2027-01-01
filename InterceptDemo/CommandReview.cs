using System.Drawing.Imaging;
namespace CadDustLab;

internal sealed partial class GameWindow
{
    internal void CommandReview(string folder)
    {
        Directory.CreateDirectory(folder);
        CareerReview(folder);
        MagazineReview(folder);
        GripReview(folder);
        using var sample=new Canvas();
        DeskChecks.Run(folder,(name,frame)=>{
            using var page=new Bitmap(1280,720);
            using var surface=Graphics.FromImage(page);
            sample.Resize(page.Size);
            sample.Paint(surface,frame,false,null);
            page.Save(Path.Combine(folder,name+".png"),ImageFormat.Png);
        });
        using var report=new StreamWriter(Path.Combine(folder,"command-check.txt"),false){AutoFlush=true};
        foreach(var map in new[]{ArenaDefinition.Port,ArenaDefinition.Glacier})
        foreach(var side in new[]{Team.T,Team.CT})
        foreach(var language in new[]{UiLanguage.Russian,UiLanguage.English})
        {
            int width=map.Snow?1920:1280;
            using var bitmap=new Bitmap(width,width*9/16);
            using var graphics=Graphics.FromImage(bitmap);
            sample.Resize(bitmap.Size);
            var scene=Scene.Load(map);
            var battle=new Combat(scene,true,new CombatPreferences(9,1,4,10,side,language,false));
            void Save(string name,Frame frame)
            {
                sample.Paint(graphics,frame,false,null);
                // Both corners contain the command UI. A stale render size can
                // otherwise leave empty borders on Full HD testing surfaces.
                graphics.Flush();
                foreach(int y in new[]{bitmap.Height/20,bitmap.Height*19/20})
                    if((bitmap.GetPixel(width*19/20,y).ToArgb()&0xffffff)==0)
                        throw new InvalidOperationException($"Incomplete command frame {name} at {width}x{bitmap.Height}");
                bitmap.Save(Path.Combine(folder,name+".png"),ImageFormat.Png);
            }
            battle.CheckCommand(new Player(scene),report,Save);
            new Combat(scene,true,new CombatPreferences(9,1,4,10,side,language,false),3493)
                .ReviewInventory(new Player(scene),report,Save);
        }
    }
}

public sealed partial class Combat
{
    // Navigate with the actual mouse edge detector, not direct calls to widget methods.
    internal void CheckCommand(Player pilot,TextWriter report,Action<string,Frame> save)
    {
        RestartRound(pilot,true);
        string tag=(scene.Arena.Snow?"snow":"port")+(Side>0?"-west-":"-east-")+(Language==UiLanguage.Russian?"ru":"en");
        autoEconomy=false;Time=freezeEnds+1;incomeAt=aiAt=planAt=9999;
        void Require(bool ok,string part)
        {
            if(!ok)throw new InvalidOperationException(tag+" / "+part+" / "+pointer+" / "+Snapshot().Notice);
            report.WriteLine("OK "+tag+" / "+part);
        }
        void Step(GameInput command=default)=>Advance(pilot,command,.016);
        void Point(double x,double y,bool fire=false)
        {
            var d=new V(x,y,0)-pointer;
            Step(new GameInput(Dx:d.X,Dy:-d.Y,Fire:fire){PointerScale=1});
        }
        void Click(double x,double y){Point(x,y,true);Step();}
        void Select(Desk desk)=>Click(CommandScreen.TabCenter(desk),400);
        Frame Snap(string key)
        {
            var frame=scene.Render(Time,RenderCamera(pilot),Snapshot());
            if(!frame.Labels.Any(t=>t.Text==Language.Pick("Исследования","Research")&&t.Position.Y>=374))
                throw new InvalidOperationException(tag+" / missing header on "+key);
            if(scene.Arena.Snow==(Side<0)&&Language==UiLanguage.Russian||key=="tree"&&Side<0)
                save("desk-"+tag+"-"+key,frame);
            return frame;
        }
        Step(new GameInput(Actions:new[]{(int)'M'}));Step();
        Require(MapOpen&&!Dead,"open");
        int cash=TeamCredits;
        void Hint(string frame,string word)
        {
            var bottom=Snap(frame).Labels.Where(t=>t.Position.Y< -411).ToArray();
            Require(bottom.Length==1&&bottom[0].Text.Contains(word)&&bottom[0].Position.X>=-772&&
                bottom[0].Position.X+.65*bottom[0].Height*bottom[0].Text.Length<778,"safe hover "+frame);
        }
        Point(-410,340);
        Require(Snap("map").Labels.Any(t=>t.Position.Y< -411&&t.Text.Contains(Resources.Name(Resources.Cash,Language))),"resource hover without a purchase");
        Point(-370,-18);Step(new GameInput(Actions:new[]{KeyActions.PreviousWeapon}));Require(mapView.Level==1,"wheel zoom over map");
        var view=mapView;
        Point(533,-132);Hint("vehicle-cost",Language.Pick("завод","Factory"));
        Point(195,15);Hint("shortcut-tech","5");
        Point(521,124);Hint("generator","4");
        Point(176,79);Hint("quick-cost",Resources.Name(Resources.Cash,Language));
        Point(-594,-273);Hint("spending","T");
        Click(-590,-273);Require(!autoEconomy&&!fundOpen,"gap between automation and locate is inert");
        Click(-200,-313);Require(buildMode!=0,"builder shortcut");
        bool currentBuilder=delegateWork;
        Click(-659,-325);Require(currentBuilder==delegateWork,"footer cannot switch the assigned engineer");
        Click(-159,-275);Require(buildMode==0,"builder return button");
        Click(-572,-313);Require(direct,"squad shortcut");Select(Desk.Map);
        Point(587,-372,true);Require(Snapshot().Score,"hold roster with the mouse");
        Point(-590,338,true);Require(Snapshot().Score&&mapView.Equals(view),"roster consumes drag over controls");
        Step();Require(!Snapshot().Score&&MapOpen&&mapView.Equals(view),"roster release returns to map");
        Select(Desk.Orders);Require(direct,"orders");Snap("squad");
        Select(Desk.Build);Require(!direct&&buildMode>0&&buildMode!=OfficePage,"build");
        Point(185,114);
        Require(Snap("build").Labels.Any(t=>t.Text==Resources.CostDetail(Snapshot(),Resources.Metal,WorkSpecs.Metal(Purchase.Bunker))),"cost icon shows scrap after build");
        Point(173,-5);
        Require(Snap("post").Labels.Any(t=>t.Text==Resources.CostDetail(Snapshot(),Resources.Cash,WorkSpecs.Price(Purchase.Flag,1).Cash)),"flag cost on hover");
        Select(Desk.Garage);Require(garageOpen&&buildMode==0&&bench==0,"vehicles");Snap("garage");
        Click(-553,85);Require(bench==1,"open first chassis");Snap("workshop");
        Click(-714,333);Require(garageOpen&&bench==0,"back to garage");
        Select(Desk.Research);Require(!garageOpen&&treeOpen,"research");
        double points=home.Science;
        Click(-311,253);Point(450,-294);Hint("blocked","Enter");Click(450,-294);
        Require(topic==1&&home.Science==points&&home.Mask==0,"locked science cannot be spent");
        Click(592,-194);
        Require(buildMode==OfficePage&&!treeOpen,"lab shortcut goes to HQ");Snap("hq");
        Click(550,340);Require(fundOpen,"budget");Snap("budget");
        Select(Desk.Research);Require(!fundOpen&&treeOpen&&TeamCredits==cash,"leave budget via tabs, zero charge");
        home.HQ.Lab=3;home.Science=108;
        Click(-612,165);
        Require(topic==3&&home.Mask==0&&home.Science>=108,"preview never spends");
        Snap("tree");
        Click(597,-138);
        Require(topic==18&&!Tech.Eligible(home.Mask,18)&&home.Science>=108,"preview the personnel branch from logistics");
        Click(456,-65);
        Require(topic==3&&home.Mask==0,"follow prerequisite with no debit");
        // Exercise every column and the native Collective autopilot exception.
        int[,] ids={{0,1,2},{3,4,5},{18,19,20},{6,7,8},{Tech.Guidance,24,21},{9,10,11},{12,13,14},{15,16,17},{22,23,Tech.ContactFuse}};
        var visited=new HashSet<int>();
        for(int r=0;r<9;r++)for(int col=0;col<3;col++)
        {
            int id=ids[r,col];double x=-495+298*col,y=226-69*r;
            Require(CommandScreen.NodeAt(new(x,y,0))==id,"research row "+r+" column "+col);
            if(id<0)continue;
            Click(x,y);
            Require(visited.Add(id)&&topic==id&&home.Mask==0&&Tech.LabTier(id)==col+1,"technology inspection "+id);
            var art=WorldArt.Specimen(topic,Side<0);
            Require(art.Length>0&&art.All(s=>s.Points.All(p=>p.X>=309&&p.X<=738&&p.Y>=68&&p.Y<=200)),
                "illustration bounds "+id);
            if(!scene.Arena.Snow&&Language==UiLanguage.Russian&&id is 1 or 4 or 7 or 8 or 13 or 18 or Tech.FactoryReserve or Tech.Guidance or Tech.ContactFuse)
                save("study-"+tag+"-"+id,scene.Render(Time,RenderCamera(pilot),Snapshot()));
        }
        Require(visited.Count==Tech.Count,"all technologies reachable");
        Click(-515,157);
        double beforeStudy=home.Science;
        Click(461,-293);
        double paid=home.Science;
        Require(Tech.Has(home.Mask,3)&&Math.Abs(paid-beforeStudy+Tech.Price(3))<.1,"confirm logistics");
        Click(461,-293);Require(home.Science>=paid,"duplicate confirm is free");
        Click(110,-49);Require(topic==Tech.Autopilot,"autopilot node");Snap("autopilot");
        Click(-198,-329);Click(461,-293);
        Require(topic==Tech.InfluenceII&&!Tech.Has(home.Mask,Tech.InfluenceII),"influence prerequisite");
        int rate=Income(Side),slots=Manpower(home);
        Click(-507,-329);Require(topic==Tech.InfluenceI&&Income(Side)==rate,"income preview is free");Snap("income");
        Click(461,-293);
        Require(Income(Side)==rate+240&&Manpower(home)==slots,"influence I without new slots");
        Click(-198,-329);Click(461,-293);
        Require(Income(Side)==rate+480&&Manpower(home)==slots,"influence II without new slots");Snap("income-ready");
        Select(Desk.Map);
        Require(mapView.Equals(view)&&!direct&&!garageOpen&&!treeOpen&&buildMode==0,"same camera on return");
        Step(new GameInput(Actions:new[]{KeyActions.NextWeapon}));
        Require(mapView.Level==0,"zoom back");
        var site=sectors[2];
        var flag=mapView.Plot(site.Center);
        Click(flag.X,flag.Y);Require(focusSector==site.Id,"flag selection");
        Click(-151,-273);Require(attackSector==site.Id,"attack priority by mouse");Snap("priority");
        Click(-151,-273);Require(attackSector==-1,"cancel priority");
        Select(Desk.Orders);
        int leader=Squad().Take(9).TakeWhile(b=>!b.Alive||b.Helping>=0||b.Project!=null).Count();
        Require(leader<9,"active unit before entering orders");
        var marine=Squad().ElementAt(leader);
        Click(345,CommandScreen.RowTop(leader+1)-13);
        Require(Picked(marine)&&marine.Tasks.Count==0,"select a squad member while alive");
        var target=mapView.Plot(sectors[1].Center);
        Point(flag.X,flag.Y);
        Click(194,-236);
        Require(marine.Tasks.Count==0&&rally==null,"clicking attack must not target a stale map coordinate");
        Point(target.X,target.Y);
        Snap("aim");
        Click(target.X,target.Y);
        Require(marine.Tasks.Count==1&&!marine.Tasks[0].Hold&&marine.Tasks[0].Flag==1,"mouse target commits one attack");
        var firstRoute=marine.Tasks.ToList();
        Click(391,-238);Point(flag.X,flag.Y);Step(new GameInput(Aim:true));Step();
        Require(!ChoosingOrder&&marine.Tasks.SequenceEqual(firstRoute),"right click cancels targeting without a quick order");
        Click(421,-235);Step(new GameInput(Actions:new[]{27}));Step();
        Require(!ChoosingOrder&&direct&&marine.Tasks.SequenceEqual(firstRoute),"escape keeps the squad and its tasks");
        Click(400,-241);Point(flag.X,flag.Y,true);
        Step(new GameInput(Score:true,Fire:true));Step();
        Require(ChoosingOrder&&!targetHeld&&marine.Tasks.SequenceEqual(firstRoute),"scoreboard cannot confirm an order underneath");
        Click(651,-236);
        Click(391,-238);Point(flag.X,flag.Y,true);Point(52,150,false);
        Require(!ChoosingOrder&&marine.Tasks.SequenceEqual(firstRoute),"release outside the map cancels orders");
        Click(303,-237);Require(!ChoosingOrder&&marine.Tasks.SequenceEqual(firstRoute),"gap between buttons is inert");
        Click(670,-308);Click(420,-238);Point(flag.X,flag.Y);Snap("append");
        Require(ChoosingOrder&&marine.Tasks.SequenceEqual(firstRoute),"queue has no effect before confirmation");
        Click(flag.X,flag.Y);
        Require(!ChoosingOrder&&marine.Tasks.Count==2&&marine.Tasks[0]==firstRoute[0]&&marine.Tasks[1].Hold&&marine.Tasks[1].Flag==site.Id,"append one defense using the mouse only");
        var plan=marine.Tasks.ToList();
        Click(175,-236);Click(651,-236);
        Require(!ChoosingOrder&&marine.Tasks.SequenceEqual(plan),"cancel in the panel keeps existing orders");
        Click(488,-308);Click(target.X,target.Y);
        Require(signal==RadioCall.Mark&&pingPoint==cursor&&marine.Tasks.SequenceEqual(plan),"ping is located on the map without replacing orders");
        Click(190,-238);Select(Desk.Research);Click(-602,144);
        Require(!ChoosingOrder&&topic==3&&Tech.Has(home.Mask,3),"inspect studied technology instead of ordering");
        Point(586,-388,true);Require(Snapshot().Score,"research roster button");Step();
        Select(Desk.Garage);Click(-182,81);Require(bench>0,"inspect chassis while alive");
        Select(Desk.Orders);Point(660,-235);Snap("route");
        Require(TeamCredits==cash&&Picked(marine)&&marine.Tasks.SequenceEqual(plan),"live tab trip preserved troops and funds");
        foreach(var destination in new[]{target,flag,target})
        {
            Click(670,-308);Click(175,-236);Click(destination.X,destination.Y);
        }
        var capped=marine.Tasks.ToList();
        Require(capped.Count==MaxOrders&&capped.Take(2).SequenceEqual(plan),"five orders preserve the first legs");
        Click(670,-308);
        Require(!ChoosingOrder&&marine.Tasks.SequenceEqual(capped),"a full queue does not arm a sixth order");
        Click(651,-236);
        Require(marine.Tasks.Count==0,"separate clear button removes tasks");
        Select(Desk.Deploy);Require(!MapOpen,"return to battle");

        HurtPlayer(500,pilot);
        for(int i=0;i<100;i++)Step();
        Require(Dead&&!MapOpen,"keep the body camera");
        Handle('M');Step();
        Require(Dead&&MapOpen&&Snapshot().Support.Self.Open,"wounded deployment");
        Select(Desk.Research);Click(594,344);
        Require(fundOpen&&!Snapshot().Rescue.Called,"budget stays a budget while wounded");
        Select(Desk.Map);Click(582,-258);
        Require(Snapshot().Rescue.Called,"call from dedicated medical card");
        Select(Desk.Inventory);Click(472,66);
        Require(packTool==1&&classId!=1&&TeamCredits==cash,"field kit preview does not spend");Snap("inventory");
        Click(532,-355);
        Require(!inventoryOpen&&classId==1,"kit selection");Snap("wounded");
        Point(145,96);Hint("base",Language.Pick("Штаб","HQ"));
        Click(132,104);Require(deployIndex==0,"select base");
        int selectedKit=classId;Click(247,-80);Require(classId==selectedKit,"old kit buttons are inert");
        Click(-505,58);
        var pin=dropPin;
        Require(deployIndex==5&&(Side<0?pin==null:pin==cursor),"select another landing site before issuing orders");
        Select(Desk.Orders);
        int row=Squad().Take(9).TakeWhile(b=>!b.Alive||b.Helping>=0||b.Project!=null).Count();
        Require(row<9,"active unit in roster");
        Click(345,CommandScreen.RowTop(row+1)-13);
        var chosen=Squad().ElementAt(row);
        Require(Picked(chosen),"pick a unit while down");
        var bMarker=mapView.Plot(sectors[1].Center);
        Point(bMarker.X,bMarker.Y);Step(new GameInput(Aim:true));Step();
        Require(chosen.Tasks.Count==1&&chosen.Tasks[0].Flag==1,"right click order to B while down");
        Click(394,-231);Point(flag.X,flag.Y);Snap("defend");
        Require(ChoosingOrder&&chosen.Tasks.Count==1&&chosen.Tasks[0].Flag==1,"preview while down leaves quick order intact");
        Click(flag.X,flag.Y);
        Require(chosen.Tasks.Count==1&&chosen.Tasks[0].Hold&&chosen.Tasks[0].Flag==site.Id&&deployIndex==5&&dropPin==pin,"mouse defense while down keeps spawn");
        var queue=chosen.Tasks.ToList();
        Select(Desk.Research);Click(-602,144);
        Require(topic==3&&Tech.Has(home.Mask,3),"inspect studied node while down");
        Select(Desk.Garage);Click(-182,81);Require(bench>0,"inspect chassis while down");
        Select(Desk.Orders);
        Require(Picked(chosen)&&queue.SequenceEqual(chosen.Tasks)&&deployIndex==5&&dropPin==pin&&classId==selectedKit&&TeamCredits==cash,
            "tabs preserve squad, orders and deployment without spending");
        Select(Desk.Map);Click(132,104);
        Require(deployIndex==0,"explicitly reselect HQ");
        Select(Desk.Garage);
        deadAt=Time-20;
        Select(Desk.Deploy);
        for(int i=0;i<40&&Dead;i++)Step();
        Require(!MapOpen&&!Dead,"deploy at HQ from another tab");
        Step(new GameInput(Actions:new[]{(int)'M'}));Step();
        focusSector=attackSector=2;topic=7;
        ChangeTeam(Side>0?Team.CT:Team.T,pilot);
        Require(attackSector<0&&focusSector<0&&topic==0&&!Snapshot().Rescue.Called,"no old team orders");
        // Changing policy explicitly can authorize an immediate HQ purchase.
        // Test that action separately, after the read-only navigation checks.
        if(!MapOpen){Step(new GameInput(Actions:new[]{(int)'M'}));Step();}
        bool automatic=autoEconomy;
        Click(-594,-273);Require(autoEconomy!=automatic,"spending control matches the drawn edge");
        ChangeTeam(Side>0?Team.CT:Team.T,pilot);
        RestartRound(pilot,true);
        autoEconomy=false;Time=freezeEnds+1;incomeAt=aiAt=planAt=9999;
        OpenCommand();
        int startCash=TeamCredits;
        home.Power=24;
        var supportSpot=Side>0?new V(-1144,973,64.03):new V(1800,523,64.03);
        var supportMarker=mapView.Plot(supportSpot);
        if(Side>0)
        {
            home.HQ.ReplaceLosses=true;
            Click(360,-234);
            Require(!ChoosingOrder&&TeamCredits==startCash,"no waiting passenger");
            Squad().ElementAt(1).Eye=supportSpot+new V(63,-97,0);
            var reserve=Squad().Last();
            reserve.Health=0;reserve.DeadAt=Time;reserve.WaveDelay=2.8;
        }
        else
        {
            home.Power=0;
            Click(360,-234);
            Require(!ChoosingOrder&&TeamCredits==startCash,"plant without power");
            home.Power=24;
        }
        Point(supportMarker.X,supportMarker.Y);Click(360,-234);
        Require(targetOrder=='0'&&pods.Count==0&&buildSite==null&&TeamCredits==startCash,"transit waits for a new click");
        Point(supportMarker.X,supportMarker.Y);
        var placement=Snap("transit");
        Require(placement.Labels.Any(t=>t.Text==Language.Pick("ЛКМ  Подтвердить    ПКМ  Отмена","LMB  Confirm    RMB  Cancel"))&&
            !placement.Labels.Any(t=>t.Text.Contains(Language.Pick("ЛКМ выбрать","LMB select"))),"placement replaces selection hints");
        Step(new GameInput(Aim:true));Step();
        Require(!ChoosingOrder&&MapOpen&&pods.Count==0&&buildSite==null&&TeamCredits==startCash,"cancel deployment without side effects");
        Click(360,-234);Select(Desk.Research);Select(Desk.Map);
        Require(!ChoosingOrder&&pods.Count==0&&buildSite==null&&TeamCredits==startCash,"visiting research cancels an uncommitted deployment");
        Click(360,-234);
        var blockedSite=mapView.Plot(Strongholds.Position(false));
        Click(blockedSite.X,blockedSite.Y);
        Require(targetOrder=='0'&&pods.Count==0&&buildSite==null&&TeamCredits==startCash,"invalid ground permits a retry without payment");
        if(Side<0)
        {
            Point(supportMarker.X,supportMarker.Y);
            var before=OrderPreview().Issue;
            var hostile=Bots.First(b=>!b.IsCt&&b.Alive);
            var original=hostile.Eye;
            hostile.Eye=cursor;
            Require(before==""&&OrderPreview().Issue==before&&!ValidFactory(cursor),"plant preview cannot probe for hidden infantry");
            hostile.Eye=original;
        }
        Point(supportMarker.X,supportMarker.Y,true);
        Require(pods.Count==0&&buildSite==null&&TeamCredits==startCash,"press alone does not spend");
        Step();
        if(Side>0)
        {
            Require(!MapOpen&&pods.Count==1&&pods[0].Id>0&&TeamCredits==startCash-Fare&&
                Across(pods[0].Position,supportSpot)<30,"one allied pod at the confirmed site");
        }
        else Require(!MapOpen&&buildSite is {} spot&&Across(spot,supportSpot)<30&&builder>0&&
            TeamCredits==startCash,"one engineer sent to site, pay on completion");
    }
}
