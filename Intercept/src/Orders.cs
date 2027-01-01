namespace CadDustLab;

public readonly record struct Orders(bool Open,V Cursor,V? Rally,int Budget,bool Tree)
{
    internal PackView? Inventory {get;init;}=null;
    public TacticalView View {get;init;}=default;
    internal UnitPin[]? Pins {get;init;}=default;
    internal V UnitIcon(int id,V eye)=>UnitPin.Locate(Pins,id,View.Plot(eye));
    internal OrderPick Targeting {get;init;}=default;
    public V? Ping {get;init;}=default;
    public RadioCall Signal {get;init;}=default;
    public int Build {get;init;}=default;
    internal int Focus {get;init;}=-1;
    public int Priority {get;init;}=-1;
    internal int Topic {get;init;}=default;
    public int[] Groups {get;init;}=Array.Empty<int>();
    public int Moving {get;init;}=default;
    public bool Direct {get;init;}=default;
    public int Selection {get;init;}=default;
    public bool Hold {get;init;}=default;
    public int Selected {get;init;}=default;
    public V? BoxStart {get;init;}=default;
    internal Formation? LocalUnits {get;init;}=default;
    internal Formation[]? LocalGroups {get;init;}=default;
    internal int Page {get;init;}=default;
    internal Formation Members=>LocalUnits??(Formation)Selected;
    internal Formation GroupMask(int i)=>LocalGroups!=null?LocalGroups[i]:(Formation)Groups[i];
    public bool Chosen(int id)=>id==0?Members==0:Members.Contains(id);
    public SquadMember[] Squad {get;init;}=Array.Empty<SquadMember>();
    public bool Garage {get;init;}=default;
    public bool Airdrop {get;init;}=default;
    public bool Armored {get;init;}=default;
    public static Orders Empty=>new(false,default,null,0,false);
    public const int Price=1200, MaxHealth=320;
}

public sealed partial class Combat
{
    public int TeamCredits {get;private set;}
    private int enemyCredits;
    private double incomeAt;
    private int buildMode;
    private V cursor;
    private V? rally;
    private bool treeOpen,garageOpen,airdrop,armored;
    public bool MapOpen {get;private set;}
    private int Side=>PlayerTeam==Team.CT?-1:1;
    private Orders Field=>new(MapOpen,cursor,rally,TeamCredits,treeOpen){View=mapView,Inventory=InventoryState(),Pins=LandingPins(),Groups=direct?home.Groups.Select(group=>group.Word).ToArray():Array.Empty<int>(),
        Targeting=OrderPreview(),LocalGroups=direct&&LargeBattle?(Formation[])home.Groups.Clone():null,LocalUnits=LargeBattle?selectedMask:null,Page=direct?squadPage:0,
        Focus=focusSector,Priority=attackSector,Topic=topic,Moving=dragTask==null?0:dragTask.From+1,Build=buildMode,Signal=signal,Ping=Time<pingUntil?pingPoint:null,Direct=direct,Selection=selection,Selected=selectedMask.Word,BoxStart=dragOrigin,Hold=holdRally,Squad=Roster(),Garage=garageOpen,Airdrop=airdrop,Armored=armored};
    private void ResetCommander()
    {
        pendingPack=null;ClearInventory();mapExpanded=false;
        ResetFieldCall();casualtyCamera=null;rallyUnits=0;topic=0;focusSector=attackSector=-1;assaultGroup=0;chooseAssaultAt=0;
    }
    private void ResetOrders(bool manual)
    {
        ResetCommander();
        delegateWork=false;namedEngineer=0;mapView=default;mapPanning=false;
        scene.Shelters=Array.Empty<ShelterWall>();shelterMask=0;
        ResetBreaches();
        Array.Clear(endurance,0,endurance.Length);Array.Clear(damagedUntil,0,damagedUntil.Length);
        westRoutes.Clear();eastRoutes.Clear();ResetGrid();
        fundOpen=false;buildMode=0;pingUntil=0;direct=holdRally=false;ClearGroup();
        foreach(var b in Bots)ClearTasks(b);
        beforeFieldBuild=null;ResetSectors();ResetSupport();construction.Clear();blockedProjects.Clear();toolSite=null;toolTick=-1;releaseTool=false;
        StartIndustry(manual||RoundNumber==0);
        RestoreVehiclePresets();
        TeamCredits=enemyCredits=2400;
        manageFleet=false;specialOrder=bench=0;garageOpen=airdrop=armored=MapOpen=treeOpen=false;rally=null;
        cursor=Strongholds.DropAim(Side<0);incomeAt=Time+WarmupDuration+5;
    }
    private void Command(int key)
    {
        if(!direct&&targetOrder=='0'&&key is not ('F' or 8 or KeyActions.NextWeapon or KeyActions.PreviousWeapon))
        {
            DropTarget();
            if(key is '0' or 27 or 'X'){Cue(Sound.Panel);return;}
        }
        if(direct&&ChoosingOrder)
        {
            if(key is 27 or 'X'){DropTarget();Cue(Sound.Panel);return;}
            if(key is 'N' or 'Y' or 'K' or 'J' or 'M' or 'R' or 'G' or 'V')DropTarget();
        }
        if(direct&&key=='P'){PointCommand(key);return;}
        if(!fundOpen&&inventoryOpen){InventoryKey(key);return;}
        if(!fundOpen&&key=='I'&&!garageOpen&&!treeOpen&&buildMode==0)
        {OpenDesk(Desk.Inventory);return;}
        if(MapNavigation(key))return;
        if(fundOpen){FundKey(key,extendOrder);return;}
        if(key=='Y')
        {
            fundOpen=true;fundPage=0;noticeUntil=0;dragOrigin=null;dragTask=null;return;
        }
        if(key=='T'){ToggleEconomy();return;}
        if(key=='J')
        {
            OpenDesk(buildMode==OfficePage?Desk.Map:Desk.HQ);
            return;
        }
        if(key=='M')
        {
            if(direct||treeOpen||garageOpen||buildMode!=0){OpenDesk(Desk.Map);return;}
            CloseMenu();return;
        }
        if(buildMode==OfficePage){OfficeCommand(key);return;}
        if(buildMode>0)
        {
            if(key=='C'||fieldBuild&&key==27){CloseMenu();return;}
            if(key=='N'||key==27||key=='0'){LeaveFieldBuild();buildMode=0;delegateWork=false;namedEngineer=0;return;}
            if(key=='R'){SwitchBuilder();return;}
            if(key=='X'){CancelAssignment();return;}
            if(key>='1'&&key<'1'+WorkSpecs.Items.Length)
            {
                buildMode=key-'0';if(buildMode>4)delegateWork=true;
                noticeUntil=0;return;
            }
            if(key==13)BuildAtMark();
            return;
        }
        if(!treeOpen&&!garageOpen&&key=='K'){BeginCruiserOrder();return;}
        if(!treeOpen&&!garageOpen&&key=='N'){OpenBuild(direct||Dead);return;}
        if(!treeOpen&&!garageOpen&&key=='R'){OpenDesk(direct?Desk.Map:Desk.Orders);return;}
        if(direct){DispatchKey(key);return;}
        if(Dead&&!treeOpen&&key!='V'&&!garageOpen){DeployKey(key);return;}
        if(garageOpen)
        {
            if(bench!=0){WorkshopKey(key);return;}
            if(SpecialPanel){SpecialKey(key);return;}
            if(key=='K'||manageFleet&&key is 27 or 8)
            {manageFleet=!manageFleet;noticeUntil=0;Cue(Sound.Panel);return;}
            if(key=='L'||key=='I'&&Titan.Is(home.Unit))
            {
                specialOrder=Titan.Model(Side<0);noticeUntil=0;Cue(Sound.Panel);return;
            }
            if(key is 'U' or 'O')
            {
                var line=home.HQ.Factories[key=='U'?0:1];
                if(line.Active is {} vehicle)ViewVehicle(vehicle.Unit,vehicle);
                else if(line.Unit!=0)ViewVehicle(line.Unit,fresh:true);
                else Show("Сначала выберите карточку машины","Select a vehicle card first");
                return;
            }
            if(key=='C'){CloseMenu();return;}
            if(key=='I'){ViewVehicle(home.Unit>0?home.Unit:1);return;}
            if(key=='E'){ChooseSeat((Delivery)(((int)nextSeat+1)%3));return;}
            if(key=='Z'){ChooseSeat(Delivery.Crew);return;}
            if(key=='Q'){ChooseSeat(Delivery.Player);return;}
            if(key=='G'){ChooseSeat(Delivery.Reserve);return;}
            if(key=='F'){HoldVehicle();return;}
            if(key=='R'){CrewRequest();return;}
            if(key=='P')
            {
                home.HQ.AutoCrew=!home.HQ.AutoCrew;
                if(nextSeat!=Delivery.Player)nextSeat=home.HQ.AutoCrew?Delivery.Crew:Delivery.Reserve;
                foreach(var v in home.Vehicles)
                {
                    if(!home.HQ.AutoCrew)
                    {
                        v.CallCrew=false;
                        if(v.AutomaticCrew)CancelPickup(v);
                        if(v.Autonomous&&v.Unit==3&&v.Position.Z>65&&!v.Returning)ReturnToFactory(v);
                    }
                    if(home.HQ.AutoCrew)v.ReassignAt=Time;
                }
                JournalEvent(Equipped(home)?home.HQ.AutoCrew?"Автовыезд включён":"Автовыезд отключён":home.HQ.AutoCrew?"Набор пилотов включён":"Набор пилотов отключён");
                Cue(Sound.Order);return;
            }
            if(key=='N')
            {
                home.HQ.FieldWork=!home.HQ.Engineers;
                JournalEvent(home.HQ.Engineers?"Инженеры · Авто":"Инженеры · Стройка отключена");
                Cue(Sound.Order);return;
            }
            if(key=='6'){RequestVehicle(10);return;}
            if(key=='5'){garageOpen=false;treeOpen=true;return;}
            if(key is 'V' or '0' or 27){garageOpen=false;return;}
            if(key is >= '1' and <= '4'){FitVehicle(key-'1');return;}
            if(key is >= '7' and <= '9')RequestVehicle(key-'0');
            if(key=='X'&&Side>0)airdrop=!airdrop;
            return;
        }
        if(treeOpen)
        {
            if(key=='C'){MapOpen=treeOpen=false;return;}
            if(key=='0'||key==27){treeOpen=false;return;}
            if(key>='1'&&key<='9'){topic=key-'1';noticeUntil=0;}
            if(key=='R'){topic=Tech.FactoryReserve;noticeUntil=0;}
            if(key=='U'){topic=Tech.Guidance;noticeUntil=0;}
            if(key=='G'){topic=Tech.ContactFuse;noticeUntil=0;}
            if(key==13)Study(home,topic,true);
            return;
        }
        if(key==27||key=='C'){MapOpen=false;return;}
        if(key=='B'){QuickSite(1);return;}
        if(key=='E'){QuickSite(2);return;}
        if(key=='G'){QuickSite(3);return;}
        if(key=='V'){garageOpen=true;noticeUntil=0;return;}
        if(key=='X'&&Side>0){airdrop=!airdrop;return;}
        if(key=='5'){treeOpen=true;return;}
        if(key=='0'){PointCommand(key);return;}
        if(key>='7'&&key<='9'){RequestVehicle(key-'0');return;}
        if(key=='4'){QuickSite(3,true);return;}
        if(key=='6'){Invest(6,true);return;}
        if(key=='3'){QuickSite(6);return;}
        if(key!='1'&&key!='2')return;
        attackSector=-1;DistributeAssault(true);
        SetRally(key=='2'?scene.Navigation.Nearest(cursor).Closest(cursor):null,false,Squad());
        foreach(var b in Bots.Where(b=>!b.Enemy))
        {
            if(EnRoute(b)||b.Priority.HasValue||b==seat||b.Id==builder||b.Project is {Directed:true})continue;
            if(b.Pilot){DriveOrder(b,RallyFor(b));continue;}
            b.Path.Clear();b.RepathAt=0;b.Avoid.Clear();AssignTask(b);
        }
        MapOpen=false;Cue(Sound.Order);
        if(rally!=null)SendSignal(RadioCall.Move);
        else pingUntil=0;
        if(rally!=null)Show("Отряд идёт к метке","Squad moving to waypoint");
        else Show("Отряд действует самостоятельно","Squad on autonomous orders");
    }
}
