namespace CadDustLab;

internal readonly record struct OrderPick(int Action,bool Queue,int Ready,bool Full,string? Issue=null,string? PilotIssue=null)
{
    internal bool Active=>Action!=0||Queue;
}

public sealed partial class Combat
{
    private int targetOrder;
    private bool targetHeld,queueNext;
    private bool ChoosingOrder=>targetOrder!=0||queueNext;

    private void DropTarget()
    {
        targetOrder=0;targetHeld=queueNext=false;
    }

    private bool CanOrder(Bot b)=>(b.Alive||b.Pilot)&&
        (selectedMask==0?b.Priority==null&&b.Project?.Directed!=true:Picked(b));

    // A hover may predict a failure. The authoritative placement and payment
    // are still done by Deploy at confirmation time.
    private string TransitIssue(bool checkSpot)
    {
        string L(string a,string b)=>Language.Pick(a,b);
        if(!CanFight)return L("Дождитесь начала боя","Wait for combat");
        if(Side>0)
        {
            if(!home.HQ.ReplaceLosses&&home.HQ.Training.Count==0)return L("Сначала закажите пополнение в штабе","Queue a replacement at HQ first");
            if(WaitingPassenger()==null)return L("Нет бойцов, ожидающих высадки","Nobody waiting to deploy");
            if(TeamCredits<Fare)return L("Не хватает влияния   ","Need more influence   ")+(Fare-TeamCredits);
            return checkSpot?PadMessage(CheckPad(cursor,out _)):"";
        }
        if(factory!=null)return L("Мини-завод уже работает","Already deployed");
        if(buildSite.HasValue)return L("Мини-завод уже строится","Assembly plant under construction");
        if(Time<factoryReady)return L("Перезарядка   ","Recharge   ")+Math.Ceiling(factoryReady-Time)+L(" с"," s");
        if(TeamCredits<FactoryCost)return L("Не хватает влияния   ","Need more influence   ")+(FactoryCost-TeamCredits);
        if(home.Power<20)return L("Не хватает энергии   ","Need more energy   ")+(20-home.Power);
        // Do not turn the preview into a detector for enemy units in fog.
        // Confirming still checks threats and routes at the actual snapped site.
        if(checkSpot&&(!FactoryGround(cursor)||(cursor-Strongholds.Position(false)).Length<420))
            return L("Сместите метку дальше от точек и построек","Move away from objectives and buildings");
        return "";
    }

    private OrderPick OrderPreview()
    {
        if(!MapOpen||fundOpen||garageOpen||treeOpen||buildMode!=0)return default;
        if(!direct)
        {
            if(Dead||Demolition||targetOrder!='0'&&CommandScreen.PanelHit(pointer,Side<0)!='0')return default;
            return new(targetOrder,false,0,false,TransitIssue(TacticalView.Contains(pointer)));
        }
        int n=0;bool full=false;string? pilot=null;
        foreach(var b in Squad())
        {
            if(b.Id==selection)pilot=DriverIssue(b);
            if(!CanOrder(b))continue;
            n++;full|=b.Tasks.Count>=MaxOrders;
        }
        return new(targetOrder,queueNext,n,full,PilotIssue:pilot);
    }

    private void ChooseOrder(int key)
    {
        if(key=='X')
        {
            if(ChoosingOrder){DropTarget();Cue(Sound.Panel);}
            else GiveOrder('X');
            return;
        }
        if(key is 'V' or 'G'){DropTarget();DispatchKey(key);return;}
        if(key==targetOrder){DropTarget();Cue(Sound.Panel);return;}
        if(key=='0')
        {
            string reason=TransitIssue(false);
            if(reason!=""){Show(reason,reason);return;}
        }
        else if(key!='P')
        {
            var pick=OrderPreview();
            if(pick.Ready==0){Show("Нет свободных бойцов","No available units");return;}
            if((key=='+'?!queueNext:queueNext||extendOrder)&&pick.Full)
            {Show("В очереди уже 5 задач","Five tasks already queued");return;}
        }
        if(key=='+')
        {
            queueNext=!queueNext;
            if(targetOrder=='P')targetOrder=0;
        }
        else
        {
            targetOrder=key;
            queueNext=key!='P'&&(queueNext||extendOrder);
        }
        dragOrigin=null;dragTask=null;pressedMember=null;targetHeld=false;noticeUntil=0;
        Cue(Sound.Panel);
    }

    // Only the map owns a world coordinate. Never issue an order at the
    // last position crossed on the way to a panel button.
    private void PointCommand(int key)
    {
        if((!direct&&key!='0')||dragOrigin!=null||dragTask!=null||mapPanning||miniHeld)return;
        if(!TacticalView.Contains(pointer)){ChooseOrder(key);return;}
        cursor=mapView.At(pointer);
        if(key=='0')
        {
            // A rejected placement keeps the tool available for a second try.
            Deploy(Side<0,cursor,true);
            if(!MapOpen)DropTarget();
        }
        else if(key=='P'){DropTarget();Ping();}
        else GiveOrder(key);
    }

    private bool TargetButtons(GameInput input)
    {
        if(input.Aim&&(targetOrder!=0||!TacticalView.Contains(pointer)))
        {DropTarget();Cue(Sound.Panel);return true;}
        if(targetOrder==0)return false;
        if(input.Fire&&!mouseHeld&&!TacticalView.Contains(pointer))
        {
            if(targetOrder=='0')
            {
                if(pointer.X<0&&pointer.Y<0){DropTarget();return true;}
                if(CommandScreen.PanelHit(pointer,Side<0)!='0')DropTarget();
            }
            return false;
        }
        if(targetHeld)
        {
            if(input.Fire)return true;
            targetHeld=false;
            if(TacticalView.Contains(pointer))PointCommand(targetOrder);
            else DropTarget();
            return true;
        }
        if(!input.Fire||mouseHeld||!TacticalView.Contains(pointer))return false;
        targetHeld=true;queueNext|=extendOrder&&targetOrder!='P';
        return true;
    }
}

internal static partial class CommandScreen
{
    // Geometry is shared by drawing, tooltips and hit testing, including gaps.
    private static readonly int[] OrderKeys={'E','B','X','G','V','P','+'};
    private static (int X,int Y,int W,int H) OrderRect(int i)=>i<3?
        (82+i*224,-270,217,60):(82+(i-3)*168,-332,161,51);
    internal static int OrderButton(V p)
    {
        for(int i=0;i<OrderKeys.Length;i++)
        {
            var (x,y,w,h)=OrderRect(i);
            if(p.X>=x&&p.X<x+w&&p.Y>=y&&p.Y<y+h)return OrderKeys[i];
        }
        return 0;
    }
}
