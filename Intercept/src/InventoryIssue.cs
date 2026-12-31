namespace CadDustLab;

public sealed partial class Combat
{
    private bool IssueInventory(InfantryPreset set,int cost)
    {
        if(cost>0&&!Pay(home,Purchase.Weapon,cost,item:-1,automatic:false))return false;
        IssueAll(set);
        RememberInfantry();
        return true;
    }

    private bool IssueBag(InfantryPreset set,bool weapons,int amount,Payload type,int count)
    {
        if(weapons)
        {
            if(!IssueInventory(set,amount))return false;
        }
        else if(amount>0&&!Pay(home,Purchase.Grenades,amount,item:(int)type,automatic:false))return false;
        if(!set.Prism)
        {
            selectedGrenade=type;
            grenadeCount=Math.Max(grenadeCount,count);
        }
        return true;
    }

    private void ConfirmPack()
    {
        if(InventoryState() is not {} view||!view.Loadout.Valid(Side<0)||IsGuest||!Progression)return;
        // An already confirmed order can be inspected without buying twice,
        // even if the team has since spent the quoted balance.
        if(!view.Changed){OpenDesk(Desk.Map);return;}
        if(!view.Quote.Ready){packNote=view.Quote.Reason;return;}
        if((view.Quote.Fee>0||view.Returns.Length>0)&&!view.Confirming)
        {
            packConfirmation=view.Quote.Fee;
            packNote=Language.Pick("Подтвердите замену снаряжения","Confirm equipment change");
            return;
        }
        bool weapons=!view.Loadout.Same(packOriginal!);
        if(Dead)
        {
            // No debit while waiting. A medic may still reach us, the map
            // may change, or a costly pod may take priority on this wave.
            pendingPack=weapons||NewBombs?new(view.Loadout,view.Quote.Fee,packGrenade,packCount):null;
        }
        else if((weapons||NewBombs)&&(!CanBuy||!IssueBag(view.Loadout,weapons,view.Quote.Fee,packGrenade,packCount)))
        {
            packNote=Language.Pick("Проверьте доступные ресурсы","Check available resources");
            return;
        }
        classId=view.Tool;
        OpenDesk(Desk.Map);
        if(Dead&&pendingPack!=null)Show("Набор заказан к высадке","Loadout scheduled for deployment");
        else if(view.Cancelling)Show("Заказ к высадке отменён","Deployment order cancelled");
        else Show("Снаряжение применено","Loadout applied");
    }

    private string CompleteInventory(bool revived)
    {
        if(pendingPack is not {} order)return "";
        pendingPack=null;
        if(revived)return Language.Pick("Вас подняли. Новый набор не списан.","Revived. Loadout order cancelled at no cost.");
        var set=order.Set;
        if(!Progression||IsGuest||!set.Valid(Side<0))return "";
        // Check the issued ledger, XP, tech, and construction reserves again
        // after any drop fare. Never charge more than the displayed amount.
        bool weapons=!set.Same(IssuedPreset()??RangedPack(suit));
        var quote=weapons?InspectOrder(set,-1,true).Whole:new IssueQuote(0,"");
        int total=quote.Fee+(set.Prism?0:Math.Max(0,order.Count-1)*Payloads.FieldPrice);
        if(!quote.Ready||total>order.Limit||!IssueBag(set,weapons,total,order.Charge,order.Count))
            return Language.Pick("Выдан прежний набор. Заказ не оплачен.","Original gear issued. No loadout charge.");
        Armor=SuitArmor(suit);
        return Language.Pick("Набор получен","Loadout issued");
    }
}
