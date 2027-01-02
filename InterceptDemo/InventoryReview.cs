namespace CadDustLab;

public sealed partial class Combat
{
    // Navigate the real screens with button-down/up edges. The camera, funding
    // and order checks deliberately share one match so leaks across tabs count.
    internal void ReviewInventory(Player player,TextWriter report,Action<string,Frame> save)
    {
        RestartRound(player,true);
        string tag=(scene.Arena.Snow?"snow":"port")+(Side>0?"-west-":"-east-")+(Language==UiLanguage.Russian?"ru":"en");
        autoEconomy=false;Time=freezeEnds+1;incomeAt=aiAt=planAt=9999;
        void Require(bool ok,string part)
        {
            if(!ok)throw new InvalidOperationException(tag+" / "+part+" / "+pointer+" / "+Snapshot().Notice+" / "+packNote);
            report.WriteLine("OK "+tag+" / "+part);
        }
        void Step(GameInput command=default)=>Advance(player,command,.016);
        void Key(int key){Step(new GameInput(Actions:new[]{key}));Step();}
        void Point(double x,double y,bool fire=false,bool aim=false)
        {
            var d=new V(x,y,0)-pointer;
            Step(new GameInput(Dx:d.X,Dy:-d.Y,Fire:fire,Aim:aim){PointerScale=1});
        }
        void Click(double x,double y){Point(x,y,true);Step();}
        void Select(Desk desk)=>Click(CommandScreen.TabCenter(desk),400);
        Frame Capture(string key)
        {
            var frame=scene.Render(Time,RenderCamera(player),Snapshot());
            string[] old={"Иду к тебе","ИДУ К ТЕБЕ","ON MY WAY","On my way","Тыл базы","Поддержка капсулы","Колесо  Приблизить","Wheel  Zoom in"};
            if(frame.Labels.Any(t=>old.Contains(t.Text)))throw new InvalidOperationException("Stale deployment prompt");
            if(Language==UiLanguage.Russian&&scene.Arena.Snow==(Side<0)||Language==UiLanguage.English&&Side<0&&scene.Arena.Snow)
                save("desk-"+tag+"-"+key,frame);
            return frame;
        }
        PackView View()=>Snapshot().Field.Inventory??throw new InvalidOperationException("Inventory closed unexpectedly");
        void Slot(int n)=>Click(-588,PackScreen.RowY(n)+33);
        void PickOption(int i)
        {
            int page=i/PackView.PageSize;
            for(int j=0;j<6&&View().Page!=page;j++)Click(View().Page<page?728:634,267);
            if(View().Page!=page)throw new InvalidOperationException("Missing page "+page);
            Click(484,PackScreen.OptionY(i%PackView.PageSize,View().Row==PackView.Utility)+35);
        }
        void Gun(string id)
        {
            int index=Array.FindIndex(View().Options,a=>Catalog[a.Value].Id==id);
            if(index<0)throw new InvalidOperationException("Gun missing "+id);
            PickOption(index);
        }
        // The same mesh must stay inside the preview and retain its colour
        // and volume even at extreme tilt. Render sample views as a contact sheet.
        if(!scene.Arena.Snow&&Language==UiLanguage.Russian)
        {
            var grid=new List<ScreenPolygon>();
            PortHud.Box(grid,-800,-450,1600,900,0x08131E);
            for(int item=0;item<7;item++)
            {
                if(item==4)
                {
                    save("desk-"+tag+"-angles",new Frame(grid,default,0,0){Labels=new(),Strokes=new()});
                    grid=new List<ScreenPolygon>();
                    PortHud.Box(grid,-800,-450,1600,900,0x08131E);
                }
                int fewest=int.MaxValue,most=0;
                for(int frame=0;frame<24;frame++)
                foreach(double tilt in new[]{0,-.64,.78})
                {
                    var shapes=WorldArt.FieldGearProfile(item,Side<0,492,256,2,frame*Math.Tau/24,tilt);
                    if(shapes.Any(s=>s.Points.Length<3||s.Points.Any(p=>
                       !double.IsFinite(p.X)||!double.IsFinite(p.Y)||Math.Abs(p.X)>246.001||Math.Abs(p.Y)>128.001)))
                        throw new InvalidOperationException($"{tag} clipped kit {item} at {frame} / {tilt}");
                    fewest=Math.Min(fewest,shapes.Length);most=Math.Max(most,shapes.Length);
                    if(tilt!=0||frame%4!=0)continue;
                    var center=new V((frame/4-2.5)*266,item<4?337.5-item*225:(5-item)*300,0);
                    PortHud.Box(grid,center.X-131,center.Y-(item<4?110:147),262,item<4?220:294,0x102536);
                    foreach(var part in shapes)
                        grid.Add(new(Array.ConvertAll(part.Points,p=>center+p*.64),part.Color));
                }
                Require(fewest>45&&most<1024,$"kit {item} 72 poses in bounds, {fewest} to {most} faces");
            }
            save("desk-"+tag+"-grenade-angles",new Frame(grid,default,0,0){Labels=new(),Strokes=new()});
        }
        int funds=TeamCredits,energy=(int)home.Power;
        Key('I');Require(MapOpen&&inventoryOpen,"direct inventory from gameplay");
        Key(27);Key('M');Require(!MapOpen&&!inventoryOpen,"return to combat without applying");
        Key('M');
        foreach(var tab in Enum.GetValues<Desk>().Where(tab=>tab!=Desk.Garage))
            Require(CommandScreen.TabAt(new(CommandScreen.TabCenter(tab),406,0))==tab,"tab centre "+tab);
        Key('I');Require(View().Row==PackView.Utility,"inventory shortcut");
        int tool=classId;
        Key('7');Require(View().Tool==1&&tool==classId,"draft field kit");
        int before=crates.Count;
        Point(-52,75,true);
        Step(new GameInput(Dx:274,Dy:49,Fire:true){PointerScale=1});
        var inspected=View();
        Require(inspected.Rotating&&inspected.Orbit>2&&inspected.Tilt>0&&inspected.Tool==1,"rotate and tilt medical case");
        Step();Capture("inspect");
        Require(!View().Rotating&&View().Orbit==inspected.Orbit&&tool==classId&&crates.Count==before
            &&TeamCredits==funds&&home.Power==energy,"inspection releases without deploying, paying or equipping");
        Point(-21,40,aim:true);Step();
        Require(View() is {Orbit:0,Tilt:0,Rotating:false,Tool:1},"reset kit camera only");
        Point(0,50,true);Step(new GameInput(Dx:-284,Fire:true){PointerScale=1});Step();
        PickOption(0);Require(View() is {Tool:0,Orbit:0,Tilt:0},"new tool starts in its authored pose");Capture("ammo");
        PickOption(2);Capture("tools");
        Require(View().Tool==2&&buildMode==0&&before==crates.Count,"preview engineering without placement");
        PickOption(3);Capture("reserve");
        Require(View().Tool==3,"preview grenade");
        Key(27);Require(MapOpen&&!inventoryOpen&&classId==tool&&TeamCredits==funds&&home.Power==energy,"cancel preview without issue");
        Select(Desk.Inventory);Slot(2);Gun("ak47");
        Require(View().Loadout.Items[1].Id==""&&View().Notice.Length!=0,"research blocks extra slot");
        Slot(0);PickOption(2);
        Require(View().Loadout.Suit!=2&&View().Notice.Contains("XP"),"XP blocks armor");
        xp=260;home.Mask|=(1<<3)|(1<<4)|(1<<5);
        PickOption(2);Capture("armor");
        Slot(1);Gun("cyclone");Capture("weapons");
        var first=View();
        Require(first.Loadout.Suit==2&&first.Loadout.Items[0].Id=="cyclone"&&
            first.Quote.Fee==Army.EquipmentCost("cyclone")&&suit!=2&&!Owns("cyclone"),"preview heavy weapon price");
        Slot(2);Gun("ak47");
        Require(first.Loadout.Items[1].Id==""&&View().Loadout.Items[1].Id=="ak47","immutable render data");
        Key('F');
        Require(View().Loadout.Start==1,"start weapon pinned");
        Slot(3);Gun("ak47");
        Require(View().Loadout.Start==2&&View().Loadout.Items[1].Id==""&&View().Loadout.Items[2].Id=="ak47","swap without duplicate");
        Click(125,-257);
        Require(View().Loadout.Items[2].Id==""&&View().Loadout.Start==0,"removing start weapon picks a valid slot");
        Slot(2);Gun("ak47");Click(-185,-253);
        Slot(4);Gun("deagle");
        Slot(6);PickOption(1);
        Select(Desk.Deploy);
        Require(MapOpen&&inventoryOpen&&TeamCredits==funds,"resume cannot silently issue draft");
        Click(520,-366);Require(View().Confirming&&TeamCredits==funds,"confirm price before issue");
        TeamCredits=8;Click(520,-366);
        Require(inventoryOpen&&!Owns("cyclone")&&TeamCredits==8,"recheck team budget at confirmation");
        TeamCredits=funds;
        if(!View().Confirming)Click(520,-366);
        Click(520,-366);
        int charged=funds-Army.EquipmentCost("cyclone");
        Require(!inventoryOpen&&classId==1&&suit==2&&Weapon.Id=="ak47"&&Owns("cyclone")&&secondary=="deagle"&&
            TeamCredits==charged&&home.Power==energy&&crates.Count==before,"issue once without deploying supplies");
        magazines["cyclone"]=19;
        Select(Desk.Inventory);Key('1');Key('F');Key(13);
        Require(!inventoryOpen&&nextWeapon=="cyclone"&&TeamCredits==charged&&magazines["cyclone"]==19,"start change cannot refill or double charge");
        Select(Desk.Inventory);PickOption(2);Key(13);
        Require(classId==2&&!inventoryOpen,"equip tools via inventory");
        if(Side>0)
        {
            Select(Desk.Deploy);Key('5');
            Require(MapOpen&&buildMode>0&&crates.Count==before&&TeamCredits==charged,"tap engineer opens build instead of spawning ammo");
            CloseMenu();Key('M');
        }
        Click(-657,340);Require(mapView.Expanded&&mapView.Level==0,"maximize map");
        Point(0,-52);Key(KeyActions.PreviousWeapon);Key(KeyActions.PreviousWeapon);
        var zoom=mapView;
        Require(zoom.Level==2&&zoom.XMax>760&&zoom.Scale>Sector.MapScale*zoom.Zoom,"expanded uses entire width after zoom");
        V aim=new(404,-102,0);
        Point(aim.X,aim.Y);var world=cursor;Key(KeyActions.PreviousWeapon);
        Require(DeltaXY(cursor,world)<.01,"expanded wheel pivots on the right half");
        Point(603,-373,true);Step();
        Require(!Snapshot().Score&&!inventoryOpen&&!garageOpen&&buildMode==0&&!treeOpen,"hidden controls cannot steal expanded map clicks");
        Capture("panorama");
        Key(8);var wide=mapView;
        Click(680,208-69*2);Require(focusSector==2&&wide.Expanded,"select C from overview margin");
        var site=wide.Plot(sectors[6].Center);
        Click(site.X,site.Y);Require(focusSector==6&&wide.Expanded,"select G on expanded map");
        Select(Desk.Orders);Require(mapView.Expanded&&direct,"orders retain expanded view");
        // A pilot can now be first in the squad. Select the actual infantry
        // row and verify the binding before testing the map order.
        var member=Squad().First(b=>b.Alive&&!b.Pilot);
        int row=Squad().TakeWhile(b=>b!=member).Count();
        Key('1'+row);
        Require(selection==member.Id,"expanded numeric selection");
        Point(site.X,site.Y,false,true);Step();
        Require(member.Tasks.Count==1&&member.Tasks[0].Flag==6,"expanded right-click order");
        Click(-572,337);Require(!mapView.Expanded&&direct&&member.Tasks.Count==1,"restore panel without changing order");
        Select(Desk.Map);
        void Down()
        {
            HurtPlayer(3000,player);
            if(!MapOpen)Key('M');
            Require(Dead&&MapOpen,"wounded with command map");
        }
        void PickSite(int key)
        {
            var (x,y,w,ht)=CommandScreen.SpawnButton(key);Click(x+w/2,y+ht/2);
        }
        Down();
        int mark=deployIndex;
        Click(341,-90);Key('X');
        Require(deployIndex==mark&&!armored&&classId==2,"no hidden pod toggle or tool hitbox");
        PickSite(5);
        if(Side>0)
        {
            Require(deployIndex==5&&!armored&&dropPin.HasValue,"choose capsule deliberately");
            Click(315,-85);Require(armored&&TeamCredits==charged&&home.Power==energy,"preview optional pod turret");
            Point(400,-26);
            var shot=Capture("pod");
            Require(shot.Labels.Any(t=>t.Text==(GuardFee+Fare).ToString()),"pod price includes turret");
            var pin=dropPin;Click(-692,333);Select(Desk.Inventory);Key(27);
            Require(mapView.Expanded&&deployIndex==5&&dropPin==pin&&armored,"pin and guard survive inventory while expanded");
            Click(-610,346);Key('X');
        }
        else Require(deployIndex==5&&dropPin==null&&!armored,"plant instead of capsule");
        PickSite(0);Require(deployIndex==0,"select HQ");
        Click(-394,-274);
        Require(mapView.Level>=2&&DeltaXY(cursor,BaseSpawn)<1&&!fundOpen&&deployIndex==0,"locate the selected spawn without changing it");
        Key(8);
        PickSite(3);Require(focusSector==5&&deployIndex==0,"locked flags keep the previous spawn");
        var oldB=sectors[1];
        sectors[1]=new(1,Side,Side,false);
        PickSite(1);Require(focusSector==1&&deployIndex==(Side>0?1:0),"free friendly flag respects faction rules");
        PickSite(2);Require(focusSector==2&&deployIndex==(Side>0?1:0),"neutral flag leaves friendly spawn intact");
        if(Side>0)
        {
            var oldF=sectors[5];
            sectors[5]=new(5,Side,Side,false);
            mapView=new TacticalView(4,0,0).CenterAt(sectors[6].Center);
            PickSite(3);
            var active=FrontView();
            Require(active.Selected==3&&active.Target==sectors[5].Center&&mapView.Inside(mapView.Plot(sectors[5].Center)),
                "button F reveals Foxtrot even when zoomed on G");
            Key(8);FocusSite(Sector.Control);
            Require(deployIndex==3&&focusSector==Sector.Control,"inspect Echo independently");
            var marked=Capture("foxtrot");
            string actual=CommandScreen.ExitLabel(Snapshot(),3);
            Require(marked.Labels.Any(t=>t.Text==actual)&&marked.Labels.Any(t=>t.Text==Language.Pick("ВЫСАДКА   F","DEPLOY   F"))&&
                !marked.Labels.Any(t=>t.Text.StartsWith(Language.Pick("В фокусе","In focus"))),"map and spawn panel both report Foxtrot");
            sectors[5]=oldF;
            Require(Capture("lost-foxtrot").Labels.Any(t=>t.Text==Language.Pick("ЗАКРЫТО   F","BLOCKED   F")),"show loss of selected flag");
        }
        sectors[1]=oldB;
        PickSite(0);Point(52,195);
        // Controlled occupancy states for the screenshot only. Never feed this
        // synthetic sector array back into the simulation or its permission mask.
        var shotState=Snapshot();
        var sites=(Sector[])shotState.Sectors.Clone();
        sites[1]=new(1,Side,Side,false);sites[2]=new(2,-Side,-Side,false);
        sites[5]=new(5,0,.4,true){West=2,East=2};sites[6]=new(6,0,0,false);
        shotState=shotState with{Sectors=sites,Front=shotState.Front with{Available=Side>0?3:1}};
        var preview=scene.Render(Time,RenderCamera(player),shotState);
        Require(preview.Labels.Any(t=>t.Text==Language.Pick("У врага","Enemy"))&&
            preview.Labels.Any(t=>t.Text==Language.Pick("Наша","Allied"))&&
            preview.Labels.Any(t=>t.Text==Language.Pick("Идёт бой","Contested"))&&
            preview.Labels.Any(t=>t.Text==Language.Pick("Свободна","Neutral")),"visible territory states");
        if(Language==UiLanguage.Russian&&scene.Arena.Snow==(Side<0))save("desk-"+tag+"-sites",preview);
        Select(Desk.Inventory);Slot(2);Gun("phase");
        Require(View().Quote.Fee==Army.EquipmentCost("phase"),"issued heavy gun is not recharged while down");
        int spent=TeamCredits;
        Key(13);Key(13);
        Require(!inventoryOpen&&pendingPack!=null&&TeamCredits==spent&&Dead,"defer cost until deployment");
        Key('I');Require(View().Pending&&!View().Changed&&!View().Cancelling,"reopen confirmed order");
        Key('R');Require(View().Cancelling&&pendingPack!=null,"preview cancellation only");
        Key(27);Key('I');Key(13);
        Require(MapOpen&&!inventoryOpen&&pendingPack!=null&&TeamCredits==spent,"return from inspection without confirming twice");
        ReturnPlayer(player,BaseSpawn,true);
        Require(TeamCredits==spent&&pendingPack==null&&!Owns("phase")&&magazines["cyclone"]==19,"rescue cancels order and keeps partial magazine");
        Down();Key('I');Slot(2);Gun("phase");Key(13);Key(13);
        Require(TeamCredits==spent&&pendingPack!=null,"deferred order during second wait");
        Key('I');Key('R');Key(13);
        Require(!inventoryOpen&&pendingPack==null&&TeamCredits==spent,"cancel order without debit");
        Key('I');Slot(2);Gun("phase");Key(13);Key(13);
        TeamCredits=8;
        ReturnPlayer(player,BaseSpawn,false);
        Require(TeamCredits==8&&!Owns("phase")&&Owns("cyclone")&&pendingPack==null,"insufficient funds keep previous issued gear");
        TeamCredits=spent;
        Down();Key('I');Slot(2);Gun("phase");Key('F');Key(13);Key(13);
        Require(pendingPack!=null&&Dead&&TeamCredits==spent,"order new weapon with starting slot");
        Key('I');Require(View().Pending&&!View().Changed,"reopen before direct deployment");
        deadAt=Time-20;Select(Desk.Deploy);
        for(int i=0;i<30&&Dead;i++)Step();
        Require(!Dead&&Owns("phase")&&Weapon.Id=="phase"&&TeamCredits==spent-Army.EquipmentCost("phase")&&
            pendingPack==null&&suit==2&&Armor==SuitArmor(2),"redeem once at actual spawn");
        if(Side<0)
        {
            Key('M');Key('I');Slot(0);PickOption(1);Key(13);Key(13);
            Require(!HeavyEquipped&&suit==1,"return heavy gear before changing platform");
            Key('I');Slot(0);PickOption(3);Slot(5);PickOption(2);
            Require(View().Loadout is {Prism:true,Blade:2},"preview dedicated Prism blades");Capture("prism");
            Key(13);Require(Infiltrator&&edgeKit==2,"melee loadout");
            Key('I');Slot(0);PickOption(0);Key(13);
            if(inventoryOpen)Key(13);
            Require(!Infiltrator&&suit==0,"return from Prism to ranged gear");
        }
    }
}
