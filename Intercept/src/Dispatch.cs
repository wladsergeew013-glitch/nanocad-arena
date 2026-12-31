namespace CadDustLab;

public readonly record struct SquadMember(int Id,V Eye,V Target,int Job,bool Alive,bool Manual,bool Hold,bool Pilot,int Template,int Rank,int Budget,string Gear)
{
    public OrderStop[] Route {get;init;}=Array.Empty<OrderStop>();
    public int ProjectPercent {get;init;}=-1;
    public string TaskName {get;init;}="";
    public bool OnWatch {get;init;}=default;
    public int Health {get;init;}=default;
}

public readonly record struct OrderStop(V Point,bool Hold,int Flag=-1,int Node=-1,int Window=-1)
{
    // One id across all slots in a formation, even if they use different windows.
    internal int Batch {get;init;}=default;
    internal int Yard {get;init;}=-1;
}

public sealed partial class Combat
{
    private bool rosterHeld;
    private bool direct,holdRally,extendOrder,modifyGroup,dragAdd;
    private int selection;
    private Formation selectedMask;
    private Bot? pressedMember;
    private V? dragOrigin;
    private const int MaxOrders=5;
    private IEnumerable<Bot> Squad()=>Bots.Where(b=>!b.Enemy&&!b.Taken&&b!=seat);
    private SquadMember[] Roster()=>!MapOpen||!direct?Array.Empty<SquadMember>():
        Squad().Select(b=>new SquadMember(b.Id,b.Eye,b.Goal,b.Role,b.Alive,b.Priority.HasValue,
           b.Priority.HasValue?b.Defend:RallyFor(b)!=null?holdRally:b.Role==1,b.Pilot,b.Template,b.Rank,b.Wallet,Scout(b)?EdgeName(0,Language):Armory.Name(Kits[VisibleKit(b)],!Demolition&&b.IsCt))
           {ProjectPercent=WorkProgress(b),TaskName=JobName(b),Route=b.Tasks.ToArray(),OnWatch=b.Watch>=0,Health=Math.Max(0,(int)b.Health)}).ToArray();

    private double pingUntil;
    private V pingPoint;
    private RadioCall signal;
    private void SendSignal(RadioCall kind)
    {
        signal=kind;pingPoint=cursor;pingUntil=Time+(kind==RadioCall.Mark?7:4);
    }
    private void Ping(){SendSignal(RadioCall.Mark);Cue(Sound.Order);}
    private static Formation Bit(Bot b)=>Formation.Member(b.Id);
    private bool Picked(Bot b)=>(selectedMask&Bit(b))!=0;
    private void SelectGroup(Formation mask)
    {
        DropTarget();dragTask=null;
        selectedMask=mask;
        selection=mask==0?0:Squad().FirstOrDefault(Picked)?.Id??0;
        if(selection==0)selectedMask=0;
        else if(LargeBattle)squadPage=Squad().TakeWhile(b=>b.Id!=selection).Count()/9;
    }
    private void ClearGroup(){rosterHeld=false;DropTarget();dragTask=null;dragOrigin=null;selection=0;selectedMask=0;}
    private void Pick(Bot b)=>SelectGroup(modifyGroup?selectedMask^Bit(b):Bit(b));
    private V Badge(Bot b,UnitPin[]? pins)=>RideOf(b) is {} vehicle?mapView.Vehicle(vehicle.View(Side<0,Time),sectors):
        UnitPin.Locate(pins,b.Id,mapView.Plot(b.Eye));
    private void MapButtons(GameInput input)
    {
        bool canSelect=MapOpen&&!inventoryOpen&&!garageOpen&&!treeOpen&&buildMode==0;
        if(!canSelect)dragOrigin=null;
        if(!MapOpen||input.Score)return;
        if(!fundOpen&&!inventoryOpen&&!mapView.Expanded&&!garageOpen&&dragOrigin==null&&dragTask==null&&input.Fire&&!mouseHeld&&CommandScreen.RosterAt(pointer,treeOpen))
        {
            targetHeld=false;rosterHeld=score=true;return;
        }
        if(!canSelect||fundOpen||!direct&&(targetOrder!='0'||Dead))DropTarget();
        if(NavigationClick(input)){targetHeld=false;return;}
        if(ChoosingOrder&&TargetButtons(input))return;
        if(input.Fire&&!mouseHeld&&dragOrigin==null&&dragTask==null&&TabClick(pointer))return;
        if(fundOpen)
        {
            if(input.Fire&&!mouseHeld)
            {
                int key=FundScreen.Action(pointer);
                if(key!=0)FundKey(Math.Abs(key),key<0);
            }
            return;
        }
        if(inventoryOpen)
        {
            if(input.Fire&&!mouseHeld)InventoryClick(pointer);
            return;
        }
        if(canSelect&&input.Fire&&!mouseHeld&&dragOrigin==null&&dragTask==null&&cruiser is {} ship&&ship.Commandable(Side,Time)&&
            (!mapView.Expanded&&CommandScreen.CruiserButton(pointer)||mapView.Inside(pointer)&&
                (mapView.Plot(ship.Pose(Time).Center)-pointer).Length<=16))
        {
            latchFire=true;
            BeginCruiserOrder();return;
        }
        if(direct&&!mapView.Expanded&&EditButtons(input))return;
        if(input.Fire&&!mouseHeld)
        {
            if(canSelect&&mapView.Inside(pointer))
            {
                dragOrigin=pointer;dragAdd=modifyGroup;
                pressedMember=direct||!Dead?MemberAtPointer():null;
            }
            else MapClick();
        }
        if(!canSelect)return;
        if(!direct&&Dead&&Side>0&&input.Aim&&mapView.Inside(pointer))
        {dragOrigin=null;dropPin=null;deployIndex=5;return;}
        if((direct||!Dead)&&input.Aim&&mapView.Inside(pointer)){dragOrigin=null;GiveOrder('E');return;}
        if(input.Fire||dragOrigin is not {} start)return;
        dragOrigin=null;
        if((start-pointer).Length<7)
        {
            if(mapView.Inside(pointer))
            {
                // Capture the badge at mouse-down. A vehicle can cross a flag's
                // label and change its offset before the button is released.
                if((direct||!Dead)&&pressedMember is {} hit&&(direct&&hit.Pilot||hit.Alive)&&Squad().Contains(hit))
                {direct=true;Pick(hit);Cue(Sound.Order);}
                else MapClick();
            }
            return;
        }
        Formation mask=dragAdd?selectedMask:0;
        var pins=LandingPins();
        foreach(var b in Squad())
        {
            if(!b.Alive&&!b.Pilot)continue;
            var point=Badge(b,pins);
            if(mapView.Inside(point)&&point.X>=Math.Min(start.X,pointer.X)&&point.X<=Math.Max(start.X,pointer.X)&&
                point.Y>=Math.Min(start.Y,pointer.Y)&&point.Y<=Math.Max(start.Y,pointer.Y))mask|=Bit(b);
        }
        // An empty box should never turn the next order into a squad-wide order.
        if(mask==0){Show("В рамке нет союзников","No allies in selection");return;}
        direct=true;SelectGroup(mask);Cue(Sound.Order);
    }
    private void DispatchKey(int key)
    {
        if(key==27){OpenDesk(Desk.Map);return;}
        if(key=='C'){CloseMenu();return;}
        if(LargeBattle&&key is 'Z' or 'Q'){TurnSquadPage(key=='Q'?1:-1);return;}
        if(key>='0'&&key<='9')
        {
            if(key is >= '1' and <= '3'&&extendOrder){UseGroup(key-'1',modifyGroup);return;}
            if(key=='0')ClearGroup();
            else if(Squad().ElementAtOrDefault(9*squadPage+key-'1') is {} member)Pick(member);
            return;
        }
        if(key=='P'){Ping();return;}
        if(key is 'V' or 'G')
        {
            var members=Squad().Where(Picked).ToArray();
            if(members.Length==0){Show("Сначала выберите бойца","Select a unit first");return;}
            if(key=='G'){foreach(var b in members)Template(b);return;}
            if(members.Length>1){Show("Выберите одного пилота","Choose a single pilot");return;}
            ToggleDriver(members[0]);return;
        }
        if(key is 'B' or 'E')PointCommand(key);
        else if(key=='X')GiveOrder(key);
    }
    private Bot? MemberAtPointer()
    {
        // Vehicle clicks on the main screen still go to the factory.
        Bot? nearest=null;
        double distance=double.MaxValue;
        var pins=LandingPins();
        foreach(var b in Squad())
        {
            if(b.Pilot?!direct:!b.Alive)continue;
            var mark=Badge(b,pins);
            double separation=(mark-pointer).Length;
            if(!mapView.Inside(mark)||separation>(b.Pilot?18:12)||separation>=distance)continue;
            nearest=b;distance=separation;
        }
        return nearest;
    }
    private bool PickAtPointer()
    {
        if(MemberAtPointer() is not {} nearest)return false;
        direct=true;Pick(nearest);return true;
    }
    private void DispatchClick()
    {
        if(mapView.Inside(pointer))
        {
            if(!PickAtPointer()&&!FocusAt(pointer))Show("ПКМ   Приказ    /    B   Оборона","RMB   Order    /    B   Defend");
        }
        else if(LargeBattle&&pointer.Y>=230&&pointer.Y<274&&
                (pointer.X is >=466 and <559 or >=655 and <748))TurnSquadPage(pointer.X<607?-1:1);
        else if(CommandScreen.RowAt(pointer) is >=0 and var row)DispatchKey('0'+row);
        else if(CommandScreen.OrderButton(pointer) is int action&&action!=0)
            ChooseOrder(action);
    }

    private int YardNearOrder(V point)
    {
        if(Progression)
            for(int i=0;i<yards.Length;i++)
                if(Across(point,yards[i].Point)<=YardRadius)return i;
        return -1;
    }

    // The east side is the extractor's footprint even before construction.
    // Put the squad on the open arc, leaving the center for the player.
    private V YardPost(int id,int index,int count)
    {
        double angle=count<2?0:(index/(count-1.0)-.5)*Math.PI*1.14;
        V target=yards[id].Point+new V(-Math.Cos(angle),Math.Sin(angle),0)*75;
        return scene.Navigation.Nearest(target).Closest(target);
    }

    private OrderStop Destination(V point,bool hold,int index,int count,bool pilot)
    {
        // Spacing is part of this life’s order. A revival retains it, a replacement starts fresh.
        var offset=count<2?default:new V(Math.Sin(index*Math.Tau/count),Math.Cos(index*Math.Tau/count),0)*57;
        foreach(var s in sectors)if(s.Contains(point))return new(s.Center+offset,hold,s.Id);
        for(int i=0;i<grid.Length;i++)
            if((point-grid[i].Point).Length<106)
            {
                double angle=(index+.5)*Math.Tau/count;
                V perimeter=grid[i].Point+new V(Math.Sin(angle),Math.Cos(angle),0)*102;
                return new(scene.Navigation.Nearest(perimeter).Closest(perimeter),hold,Node:i);
            }
        if(!pilot&&YardNearOrder(point) is >=0 and var id)
            return new(YardPost(id,index,count),hold){Yard=id};
        if(hold&&!pilot&&WindowNear(point,index) is {} watch)
            return new(watch.Eye,true,Window:watch.Id);
        V target=point+offset;
        return new(scene.Navigation.Nearest(target).Closest(target),hold);
    }
    private static void ClearTasks(Bot b)
    {
        b.Tasks.Clear();b.Priority=null;b.Defend=false;b.StableSince=-1;b.Watch=-1;
    }
    private void BeginTask(Bot b)
    {
        b.StableSince=-1;b.Watch=-1;b.Claim=-1;
        b.Priority=b.Tasks.Count>0?b.Tasks[0].Point:null;
        b.Defend=b.Tasks.Count>0&&b.Tasks[0].Hold;
        if(b.Priority.HasValue)LeaveRecovery(b);
        if(EnRoute(b)||b==seat)return;
        if(b.Id==builder&&autoPlant&&b.Priority.HasValue)
        {
            buildSite=null;builder=-1;building=0;factoryReady=Time+6;
        }
        if(b.Pilot){DriveOrder(b,b.Priority??RallyFor(b));return;}
        b.DecideAt=0;b.Path.Clear();b.Avoid.Clear();b.RepathAt=0;b.Waypoint=0;
        if(b.Alive&&!b.FallingBack)Decide(b);
    }
    private void GiveOrder(int key)
    {
        bool clear=key=='X',hold=key=='B',append=!clear&&(extendOrder||queueNext);
        DropTarget();
        var group=Squad().Where(CanOrder).ToArray();
        if(group.Length==0&&(!clear||selectedMask!=0))
        {Show("Нет свободных бойцов","No available units");return;}
        if(append&&group.Any(b=>b.Tasks.Count>=MaxOrders))
        {Show("В очереди уже 5 задач","Five tasks already queued");return;}
        dragTask=null;
        int prior=++nextBatch,batch=++nextBatch;
        if(selectedMask==0&&(append||hold&&WindowNear(cursor,0)!=null))
        {
            // A queued order is individual from here on. Keep any existing rally as step one.
            Formation mask=0;
            foreach(var b in group)
            {
                mask|=Bit(b);
                if(append&&RallyFor(b) is {} mark)b.Tasks.Add(Destination(mark,holdRally,0,1,b.Pilot) with{Batch=prior});
            }
            SelectGroup(mask);
        }
        if(selectedMask==0)
        {
            attackSector=-1;DistributeAssault(true);
            SetRally(clear?null:Destination(cursor,hold,0,1,true).Point,hold,group);
        }
        int n=0;
        foreach(var b in group)
        {
            if(b.Project is {Directed:true})StopWork(b,"личный приказ");
            bool busy=append&&b.Priority.HasValue;
            if(!append)ClearTasks(b);
            if(!clear&&selectedMask!=0)b.Tasks.Add(Destination(cursor,hold,n++,group.Length,b.Pilot) with{Batch=batch});
            if(!busy)BeginTask(b);
        }
        if(!clear)SendSignal(hold?RadioCall.Guard:RadioCall.Move);
        else if(signal!=RadioCall.Mark)pingUntil=0;
        JournalEvent($"Приказ   /   {(clear?"Снять":hold?"Оборона":"Атака")}   {string.Join(" ",group.Select(b=>"#"+b.Id))}"+(append?"   /   в очередь":""));
        Cue(Sound.Order);
        if(append)Show("Задача добавлена    /    "+group.Max(b=>b.Tasks.Count)+" из 5","Added task    /    "+group.Max(b=>b.Tasks.Count)+" of 5");
        else Show(clear?"Приказ снят":hold?"Держать позицию":"Атаковать метку",
             clear?"Order cleared":hold?"Hold position":"Attack marker");
    }
    private void StepTasks(Bot b)
    {
        if(b.Tasks.Count<2||b.Enemy||b==seat||EnRoute(b)||b.Id==builder||!b.Alive&&!b.Pilot)return;
        var task=b.Tasks[0];
        var vehicle=RideOf(b);
        V diff=(vehicle?.Position??b.Eye)-task.Point;
        bool arrived=diff.X*diff.X+diff.Y*diff.Y<=(b.Pilot?10000:6400);
        if(vehicle!=null&&!vehicle.Returning&&vehicle.Route.Count>0&&vehicle.Waypoint==vehicle.Route.Count-1&&
            Across(vehicle.Position,vehicle.Route[^1])<2)arrived=true;
        if(!b.Pilot&&task.Node>=0)arrived=diff.Length<36;
        if(!b.Pilot&&task.Window>=0)arrived=Posted(b);
        if(!b.Pilot&&task.Yard>=0)
        {
            var yard=yards[task.Yard];
            arrived=arrived&&yard.Owner==Side&&!yard.Disputed;
        }
        if(!b.Pilot&&task.Flag>=0)
        {
            var s=sectors[task.Flag];
            arrived=s.Contains(b.Eye)&&s.Owner==Side&&!s.Contested;
        }
        if(!b.Pilot&&task.Node>=0&&grid[task.Node].Owner==-Side)arrived=false;
        if(!arrived){b.StableSince=-1;return;}
        if(b.StableSince<0)b.StableSince=Time;
        if(task.Hold&&Time-b.StableSince<4)return;
        b.Tasks.RemoveAt(0);BeginTask(b);
        JournalEvent($"#{b.Id}   /   Следующая задача   /   Осталось {b.Tasks.Count}");
    }
}
