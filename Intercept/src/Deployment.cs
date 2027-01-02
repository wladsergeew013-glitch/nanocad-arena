namespace CadDustLab;
public readonly record struct CacheBox(V Ground,bool Health,int Uses)
{
    public bool East {get;init;}=default;
    public int Source {get;init;}=-1;
    public double Ready {get;init;}=default;
    public bool Airlift=>Source>=0;
    public bool Launcher {get;init;}=false;
    public double Bearing {get;init;}=0;
}
public readonly record struct FieldView(V Pointer,int Selected,int ClassId,int Available,CacheBox[] Crates,
    double Ability,V? Site,double Assembly,double Lockout,string Hint,double Hold,int Paint)
{
    public V? Target {get;init;}=default;
    public bool Pinned {get;init;}=default;
    public string Issue {get;init;}="";
    public DropPod? Flight {get;init;}=default;
}

public sealed partial record CombatSnapshot { public FieldView Front {get;init;} }

public sealed partial class Combat
{
    private bool awaitDeployment,deployRequested,landingPlayer,mouseHeld;
    // A site key and Enter can arrive in one host input batch. Never apply
    // that Enter to the *previous* selection (possibly a paid capsule).
    private bool refusedDrop;
    private V pointer;
    // A squad order, a trip to the garage or crossing the map on the way to
    // the confirmation button must not silently move a player's drop.
    private V? dropPin;
    private V DropMark=>dropPin??cursor;
    private V BaseSpawn=>Strongholds.Rear(Side<0);
    private int deployIndex,classId;
    private readonly List<CacheBox> crates=new();
    private readonly double[] toolReady=new double[4];
    private double supplyAt {get=>toolReady[classId];set=>toolReady[classId]=value;}
    private string hint="";
    private double hold;
    internal static string ClassName(UiLanguage lang,int id,bool machine)=>id switch{
        0=>lang.Pick("Припасы","Supply"),1=>lang.Pick(machine?"Ремонт":"Аптечка",machine?"Repair":"Medkit"),
        2=>lang.Pick(machine?"Сборка":"Монтаж",machine?"Assembly":"Builder"),_=>lang.Pick("Мина","Mine")};
    private FieldView FrontView()
    {
        int available=1;
        V? target=null;
        string issue="";
        if(Dead&&!Demolition&&MapOpen)
        {
            if(Side>0)
            {
                for(int key=1;key<=4;key++)
                {
                    int i=Sector.SpawnSite(key);
                    if(SafeSector(i,false)&&FreeExit(sectors[i].Center)!=null)available|=1<<key;
                }
                int cost=Fare+(armored?GuardFee:0);
                var site=CheckPad(DropMark,out _);
                if(site==PadStatus.Open&&Ready(0)<=Time&&TeamCredits>=cost&&(!armored||home.Power>=GuardPower))available|=32;
                if(deployIndex==5)
                {
                    if(Ready(0)>Time)issue=Language.Pick("Перезарядка   ","Recharge   ")+Math.Ceiling(Ready(0)-Time)+Language.Pick(" с"," s");
                    else if(site!=PadStatus.Open)issue=PadMessage(site);
                    else if(TeamCredits<cost)issue=Language.Pick("Не хватает влияния   ","Need more influence   ")+(cost-TeamCredits);
                    else if(armored&&home.Power<GuardPower)issue=Language.Pick("Не хватает энергии   ","Need more energy   ")+(GuardPower-home.Power);
                }
            }
            else if(factory is {} p&&!Threat(p,true,190)&&FreeExit(p)!=null)available|=32;
            target=DeploymentAnchor;
            if(deployIndex==5&&Side<0&&(available&32)==0)issue=factory==null?
                Language.Pick("Постройте мини-завод","Build an assembly plant"):Language.Pick("Завод под атакой или выход занят","Plant under attack or exit occupied");
            if(deployIndex is >=1 and <=4&&(available&(1<<deployIndex))==0)
                issue=sectors[Sector.SpawnSite(deployIndex)].Owner!=Side?Language.Pick("Нужна своя точка","Capture this point first"):
                    Language.Pick("Точка под атакой или выход занят","Point under attack or exit occupied");
        }
        return new(pointer,deployIndex,classId,available,crates.ToArray(),Math.Max(0,supplyAt-Time),
            buildSite,building/PlantSeconds,Math.Max(0,factoryReady-Time),hint,hold,paint){Target=target,Pinned=dropPin!=null,Issue=issue,Flight=Inbound};
    }
    private void OpenCommand()
    {
        ClearInventory();
        if(!MapOpen)mapExpanded=false;
        if(!MapOpen&&(!Dead||awaitDeployment))mapView=default;
        mapPanning=false;
        factoryVisit=false;manageFleet=false;delegateWork=false;namedEngineer=0;bench=0;MapOpen=true;fundOpen=false;buildMode=0;direct=garageOpen=treeOpen=false;ClearGroup();Scoped=false;
        pointer=mapView.Plot(cursor);
        if(!mapView.Inside(pointer))pointer=mapView.Origin;
        awaitDeployment=false;
    }
    private void MapClick()
    {
        if(mapView.Expanded&&!mapView.Inside(pointer))
        {
            int id=CommandScreen.MarginFlag(mapView,pointer);
            if(id>=0&&!ChoosingOrder)FocusAt(mapView.Plot(sectors[id].Center));
            return;
        }
        if(!direct&&!treeOpen&&!garageOpen&&!mapView.Expanded)
        {
            if(CommandScreen.LocateZone(pointer)){MapNavigation('F');return;}
            if(CommandScreen.AutoZone(pointer)){ToggleEconomy();return;}
            if(buildMode==OfficePage)
            {
                int hit=CommandScreen.OfficeHit(pointer);
                if(hit!=0)Command(hit);
                return;
            }
            if(buildMode==0)
            {
                if(CommandScreen.PriorityButton(pointer)){TogglePriority();return;}
                if(CommandScreen.SquadZone(pointer)){Command('R');return;}
                if(CommandScreen.EngineerZone(pointer)){Command('N');return;}
            }
        }
        if(buildMode>0)
        {
            if(mapView.Inside(pointer))BuildAtMark();
            else if(BuildPanel.Hit(pointer) is int action&&action!=0)
            {
                if(action==BuildPanel.Direct||action==BuildPanel.Crew)
                {
                    if(delegateWork!=(action==BuildPanel.Crew))SwitchBuilder();
                }
                else Command(action);
            }
            return;
        }
        if(direct){DispatchClick();return;}
        if(garageOpen)
        {
            if(bench>0)
            {
                if(WorkshopState() is not {} view)return;
                int hit=WorkshopScreen.Action(pointer,view,EditedVehicle(bench)!=null,Side<0);
                if(hit==WorkshopScreen.Rotate||WorkshopScreen.InModel(pointer,view.Expanded)&&hit is >= '1' and <= '5')
                {
                    // A drag may start on a gun. Defer selection until release.
                    rotatingRig=true;rigTravel=default;rigClick=hit==WorkshopScreen.Rotate?0:hit;
                    return;
                }
                if(hit is 'U' or 'O'&&!Tech.Has(home.Mask,Tech.FactoryReserve))
                {
                    if(view.Locked)Show("Изучите «Заводской резерв» через M → 5 → R","Research Factory Reserve via M → 5 → R");
                    else Show("Сначала примените или отмените комплект","Apply or revert the loadout first");
                    return;
                }
                if(hit=='F'&&pointer.Y>=263&&awaitingSeat?.Unit!=bench&&!home.HQ.Queue.Exists(t=>t.Unit==bench))return;
                if(hit is >=100 and <104){choice=hit-100;noticeUntil=0;Cue(Sound.Panel);}
                else if(hit!=0)WorkshopKey(hit);
                return;
            }
            if(SpecialPanel)
            {
                int choice=PassScreen.Action(pointer);
                if(choice!=0)SpecialKey(choice);
                return;
            }
            int action=Hangar.Action(pointer,Side<0,manageFleet);
            if(action>=Hangar.FirstLine){FactoryClick(action);return;}
            if(action is >= '6' and <= '9')SelectChassisCard(action);
            else if(action!=0)Command(action);
            return;
        }
        if(treeOpen)
        {
            int index=CommandScreen.NodeAt(pointer);
            if(index<0)index=CommandScreen.StudyLink(topic,pointer,Side<0);
            if(index>=0){if(topic!=index)Cue(Sound.Panel);topic=index;noticeUntil=0;}
            else if(CommandScreen.ConfirmStudy(pointer))Study(home,topic,true);
            else if(CommandScreen.LabButton(pointer))OpenDesk(Desk.HQ);
            return;
        }
        if(mapView.Inside(pointer))
        {
            // Hit the same projected symbols the map draws, including their
            // screen-space offsets. A click on a vehicle never places an order.
            V headquarters=mapView.Plot(Strongholds.Position(Side<0));
            V delta=pointer-headquarters;
            if(Dead&&(Math.Abs(delta.X)<=15&&Math.Abs(delta.Y)<=15||mapView.OverBaseTag(pointer,Side<0)))
            {deployIndex=0;dropPin=null;noticeUntil=0;return;}
            Base? closest=null;
            double distance=18;
            foreach(var chassis in home.Vehicles)
            {
                if(chassis.Unit==0)continue;
                V icon=mapView.Vehicle(chassis.View(Side<0,Time),sectors);
                double gap=(pointer-icon).Length;
                if(mapView.Inside(icon)&&gap<=distance){closest=chassis;distance=gap;}
            }
            if(closest!=null)
            {
                var unit=ChassisName(closest.Unit,Side<0,Language);
                Show(unit+"   /   "+closest.Hull+" HP   /   F у машины",unit+"   /   "+closest.Hull+" HP   /   F at vehicle");
                return;
            }
            if(home.HQ.Works>0&&(pointer-mapView.Plot(CampusPad(CampusSlot(Side<0,false)))).Length<=14)
            {Show("Для заказа подойдите к заводу и нажмите E","Walk to your factory and press E to order");return;}
            if(FocusAt(pointer))return;
            if(!Dead)
            {
                if(PickAtPointer())return;
                foreach(var c in grid)if((cursor-c.Point).Length<Math.Max(90,13/mapView.Scale))
                {
                    OpenBuild(false);buildMode=3;cursor=c.Point;pointer=mapView.Plot(c.Point);
                    Show("Генератор    /    ЛКМ или Enter для подтверждения","Generator    /    LMB or Enter to confirm");
                    return;
                }
                Show("ПКМ   Отправить свободных бойцов","RMB   Send free units");return;
            }
            foreach(var s in sectors)if(s.Contains(cursor)){FocusSite(s.Id);return;}
            deployIndex=Across(Strongholds.Position(Side<0),cursor)<162||Across(BaseSpawn,cursor)<162?0:5;
            if(deployIndex==5&&Side>0)dropPin=cursor;
            return;
        }
        if(Dead)
        {
            bool waiting=Time<deadAt+playerWave;
            if(waiting&&CommandScreen.RescueAt(pointer)){CallMedic();return;}
            if(CommandScreen.LaunchAt(pointer,waiting)){DeployKey(13);return;}
            if(Side>0&&deployIndex==5&&CommandScreen.OverSupport(pointer)){DeployKey('X');return;}
            int choice=CommandScreen.SpawnHit(pointer,Side<0);
            if(choice>=0)
            {
                if(choice is >=1 and <=4)
                {
                    FocusSite(Sector.SpawnSite(choice));return;
                }
                deployIndex=choice;noticeUntil=0;refusedDrop=false;
                if(choice==5&&Side>0&&!dropPin.HasValue)dropPin=cursor;
                RevealDeployment();
            }
        }
        else
        {
            int hit=CommandScreen.PanelHit(pointer,Side<0);
            if(hit=='0')ChooseOrder(hit);
            else if(hit>=CommandScreen.Region)
            {
                focusSector=hit-CommandScreen.Region;
                V flag=sectors[focusSector].Center;
                mapView=new TacticalView(Math.Max(2,mapView.Level),0,0).CenterAt(flag);
                cursor=flag;
            }
            else if(hit!=0)Command(hit);
        }
    }
    private bool Threat(V p,bool east,double radius)
    {
        if(!Dead&&(Side<0)!=east&&(p-lastEye).Length<radius)return true;
        foreach(var b in Bots)if(b.Alive&&b.IsCt!=east&&(p-b.Eye).Length<radius)return true;
        return false;
    }
    private bool SafeSector(int i,bool east)
    {
        var s=sectors[i];
        return s.Owner==(east?-1:1)&&s.Secure&&!Threat(s.Center,east,300);
    }
    private bool BlockedLanding(V spot)
    {
        foreach(var s in sectors)
            if(s.Contains(spot)&&(s.Contested||s.Owner==1&&!SafeSector(s.Id,false)))return true;
        return false;
    }
    private V? DeploymentAnchor=>deployIndex switch
    {
        0=>BaseSpawn,5=>Side>0?DropMark:factory,
        _=>sectors[Sector.SpawnSite(deployIndex)].Center
    };
    private void RevealDeployment()
    {
        if(DeploymentAnchor is not V spot)return;
        var point=mapView.Plot(spot);
        V inset=new(35,35,0);
        if(!mapView.Inside(point-inset)||!mapView.Inside(point+inset))mapView=mapView.CenterAt(spot);
    }
    private void DeployKey(int key)
    {
        if(key==27||key=='C'){OpenCommand();return;}
        if(key>='6'&&key<='9'){OpenDesk(Desk.Inventory);InventoryKey(key);return;}
        if(key>='1'&&key<='4'){FocusSite(Sector.SpawnSite(key-'0'));return;}
        if(key=='5'){refusedDrop=false;deployIndex=5;RevealDeployment();return;}
        if(key=='0'){refusedDrop=false;deployIndex=0;RevealDeployment();return;}
        if(key=='X'&&Side>0&&deployIndex==5){armored=!armored;return;}
        if(key==13&&!refusedDrop)deployRequested=true;
    }
    private void DeployPlayer(Player player)
    {
        deployRequested=false;
        if(landingPlayer)return;
        if(awaitingSeat!=null){Show("Место за вами. Отмена в мастерской","Seat reserved. Cancel in the workshop");return;}
        if(Time-deadAt<playerWave){Show("Дождитесь готовности","Deployment not ready");return;}
        if(deployIndex==5&&Side>0)
        {
            Deploy(false,DropMark,true);
            return;
        }
        V? spot=deployIndex switch {
            0=>BaseSpawn,
            5=>factory is {} p&&!Threat(p,true,190)?FreeExit(p):null,
            _=>Side>0&&SafeSector(Sector.SpawnSite(deployIndex),false)?FreeExit(sectors[Sector.SpawnSite(deployIndex)].Center):null
        };
        if(spot==null){Show("Выход заблокирован. Выберите базу","Unavailable. Choose the base");return;}
        ReturnPlayer(player,spot.Value,false);
    }
    private void SelectClass(int id)
    {
        classId=id;
        Show("Набор   /   "+ClassName(UiLanguage.Russian,id,Side<0),"Tool   /   "+ClassName(UiLanguage.English,id,Side<0));
    }
    private void FieldAbility()
    {
        if(!CanFight||Time<supplyAt||Dead||Driving||InSupport||DroppingTube)return;
        if(classId==2)
        {
            if(Side>0){OpenFieldBuild();return;}
            V next=lastEye+new V(Math.Sin(lastYaw),Math.Cos(lastYaw),0)*44;
            Deploy(true,next,true);return;
        }
        if(classId==3)
        {
            if(Infiltrator){Show("Призма    /    Только ближний бой","Prism    /    Melee only");return;}
            string problem=KitProblem(3);
            if(problem!=""){Show(problem,problem);return;}
            Scoped=false;noticeUntil=0;placingKit=true;Cue(Sound.Order);
            return;
        }
        bool health=classId==1;
        var p=scene.DropGround(lastEye,lastYaw);
        if((p-lastEye).Length>140)return;
        string issue=KitOccupancy(p+BoxHeight);
        if(issue.Length>0){Show(issue,issue);return;}
        DeployCache(p,health);
    }
    private bool DeployCache(V p,bool health)
    {
        if(TeamCredits<CachePrice||home.Power<CacheEnergy){Show("Нужно 150 влияния и 5 энергии","Need 150 influence and 5 energy");return false;}
        if(!Pay(home,Purchase.Supply,CachePrice,CacheEnergy))return false;
        if(crates.Count(b=>!b.Airlift&&b.East==(Side<0))>=ManualLimit)
            crates.RemoveAt(crates.FindIndex(b=>!b.Airlift&&b.East==(Side<0)));
        crates.Add(new(p,health,4){East=Side<0,Bearing=lastYaw});supplyAt=Time+((skills&4)==0?15:10.5);Cue(Sound.Order);
        if(Side<0)Show(health?"Ремкомплект установлен":"Блок питания установлен",health?"Repair kit deployed":"Power cells deployed");
        else Show(health?"Аптечка размещена":"Ящик снабжения размещён",health?"Medkit deployed":"Supply crate deployed");
        return true;
    }
    private bool OffersGrenade(CacheBox box)=>!box.Launcher&&!box.Health&&!Infiltrator;
    private int NearbyBox()
    {
        int result=-1;double distance=116;
        for(int i=0;i<crates.Count;i++)
        {
            if(crates[i].East!=(Side<0)||Time<crates[i].Ready||
                crates[i].Launcher&&(Infiltrator||tubeCarried))continue;
            var p=crates[i].Ground+new V(0,0,10);
            if((p-lastEye).Length>=distance||scene.Trace(lastEye,p)<.999)continue;
            distance=(p-lastEye).Length;result=i;
        }
        return result;
    }
    private void UseBox(int index)
    {
        var box=crates[index];
        if(box.Launcher)
        {
            if(tubeCarried||Infiltrator||box.East!=(Side<0)||Time<box.Ready)return;
            tubeCarried=true;
            EquipTube();
            hint="";
        }
        else if(box.Health)
        {
            if(Health>=LifeLimit){Show("Здоровье полное","Health full");return;}
            Health=Math.Min(LifeLimit,Health+50);
        }
        else
        {
            bool any=false;
            foreach(string id in stored.Concat(new[]{primary,secondary}))
            {
                if(id.Length==0)continue;
                var gear=Kits[id];var pool=gear.Rule.Ammo;
                if(reserves[pool.Id]>=pool.Limit)continue;
                reserves[pool.Id]=Math.Min(pool.Limit,reserves[pool.Id]+gear.Magazine*2);any=true;
            }
            if(!any){Show("Запас полный","Ammo full");return;}
        }
        ConsumeCrate(index,0);
        Cue(Sound.Buy);
    }
}
