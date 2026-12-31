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
            pendingPack=weapons?new(view.Loadout,view.Quote.Fee):null;
        }
        else if(weapons&&(!CanBuy||!IssueInventory(view.Loadout,view.Quote.Fee)))
        {
            packNote=Language.Pick("Проверьте доступные ресурсы","Check available resources");
            return;
        }
        classId=view.Tool;
        OpenDesk(Desk.Map);
        if(Dead&&weapons)Show("Набор заказан к высадке","Loadout scheduled for deployment");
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
        var quote=InspectOrder(set,-1,true).Whole;
        if(!quote.Ready||quote.Fee>order.Limit||!IssueInventory(set,quote.Fee))
            return Language.Pick("Выдан прежний набор. Заказ не оплачен.","Original gear issued. No loadout charge.");
        Armor=SuitArmor(suit);
        return Language.Pick("Набор получен","Loadout issued");
    }
}
