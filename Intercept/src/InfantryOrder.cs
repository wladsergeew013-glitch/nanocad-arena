namespace CadDustLab;

internal readonly record struct IssueQuote(int Fee,string Reason)
{
    internal bool Ready=>Reason.Length==0;
}
internal sealed record InfantryOrder(InfantryPreset Recipe,IssueQuote[] Rows,IssueQuote Whole,IssueQuote Single,
    int Available,string[] Returns,string Exchange);

public sealed partial class Combat
{
    private bool AlreadyIssued(string id)=>Owns(id)&&(issuedSidearm==id||issue.Contains(id));

    // The full order and the single-gun shortcut use the same weapon and
    // attachment gates. A field pickup alone never counts as a purchase.
    private IssueQuote QuoteGun(Fitting t,int row,int available,bool deployment=false)
    {
        if(t.Id=="")return new(0,"");
        // A fallen soldier dropped the physical weapon, not its issue record.
        bool owned=deployment?issuedSidearm==t.Id||issue.Contains(t.Id):AlreadyIssued(t.Id);
        int fee=owned?0:Army.EquipmentCost(t.Id),gate=Tech.Unlock(t.Id);
        if(row is 1 or 2)gate=Math.Max(gate,3+row);
        if(gate>=0&&!Tech.Has(home.Mask,gate))
            return new(fee,(row is 1 or 2&&Tech.Unlock(t.Id)!=gate?
                Language.Pick("Слот","Slot")+" "+InfantryPreset.Key(row)+"  /  ":Language.Pick("Изучить ","Research "))+
                Tech.Topic(gate,Side<0,Language));
        int need=t.RequiredXP(CareerBook);
        if(xp<need)return new(fee,Language.Pick("Нужно ","Requires ")+need+" XP");
        return new(fee,FeeHint(fee,available));
    }
    private string FeeHint(int price,int available)=>price<=available?"":
        Language.Pick("Не хватает "+(price-available)+" ВЛ","Short by "+(price-available)+" INF");

    private InfantryOrder InspectOrder(InfantryPreset recipe,int row,bool deployment=false)
    {
        string L(string a,string b)=>Language.Pick(a,b);
        int available=Math.Max(0,TeamCredits-MaterialsHeld().Cash);
        string busy=Driving?L("Покиньте технику","Exit the vehicle"):
            InSupport||DroppingTube?L("Завершите поддержку","Exit support first"):"";
        string lockout=busy;
        if(lockout==""&&SuitXP(recipe.Suit)>xp)lockout=L("Для брони нужно ","Suit requires ")+SuitXP(recipe.Suit)+" XP";
        if(lockout==""&&recipe.Prism&&HeavyEquipped)lockout=L("Снимите тяжёлое оружие   •   Backspace","Remove heavy weapons   •   Backspace");
        int total=0;
        var rows=new IssueQuote[4];
        for(int i=0;i<4;i++)
        {
            rows[i]=QuoteGun(recipe.Items[i],i,available,deployment);
            total+=rows[i].Fee;
            if(lockout==""&&!rows[i].Ready)lockout=rows[i].Reason;
        }
        if(lockout=="")lockout=FeeHint(total,available);
        var single=new IssueQuote(0,L("Выберите оружие","Select a weapon"));
        string exchange="";
        if(row is >=0 and <4&&recipe.Items[row] is {Id.Length:>0} pick)
        {
            single=QuoteGun(pick,-1,available);
            string block=busy!=""?busy:Infiltrator?L("Смените «Призму»   •   B 8","Change Prism suit   •   B 8"):
                pick.Gun.Category==5&&!SupportsHeavy(Side<0,suit)?Side>0?L("Нужна средняя броня   •   B 8 2","Medium suit required   •   B 8 2"):L("Нужна тяжёлая броня   •   B 8 3","Heavy suit required   •   B 8 3"):single.Reason;
            single=single with{Reason=block};
            if(!Owns(pick.Id))exchange=pick.Gun.Category==1?secondary:stored.Count+1>=Capacity?primary:"";
        }
        bool Replaced(string id)=>id!=""&&!recipe.Items.Any(t=>t.Id==id);
        var previous=deployment?issue.Append(issuedSidearm):stored.Append(primary).Append(secondary);
        var returns=recipe.Prism?Array.Empty<string>():previous.Where(Replaced).Select(id=>Armory.Name(Kits[id],Side<0)).ToArray();
        return new(recipe,rows,new(total,lockout),single,available,returns,exchange);
    }

    private void FitParts(Fitting item,bool fresh)
    {
        string id=item.Id;
        Module all=upgrades.GetValueOrDefault(id)|item.Parts;
        upgrades[id]=all;disabledMods[id]=all&~item.Parts;
        finishes[id]=item.Finish;
        if(fresh){magazines[id]=CapacityFor(item.Gun);Supply(item.Gun);}
        else Repack(item.Gun,magazines[id]);
    }

    private void IssueSingle(Fitting t)
    {
        var spec=t.Gun;
        bool fresh=!Owns(t.Id);
        if(fresh){StowOrDrop(spec);Acquire(spec);}
        else ActivatePrimary(t.Id);
        RecordIssue(spec);FitParts(t,fresh);
        Equip(spec,false);
    }

    private void IssueAll(InfantryPreset saved)
    {
        FitSuit(saved.Suit);
        if(saved.Jet)jetModules=saved.Pods;
        finishes["knife"]=saved.KnifeFinish;
        if(saved.Prism)
        {
            // Prism stows the ranged belt, as in the regular suit menu.
            edgeKit=saved.Blade;Equip(Kits["knife"],false);return;
        }

        // Hand replaced weapons back to HQ. No extra pickups or ammunition
        // should be created by alternating between two local templates.
        var kept=new HashSet<string>();
        var pools=new HashSet<string>();
        foreach(var item in saved.Items)
        {
            if(item.Id==""||!Owns(item.Id))continue;
            kept.Add(item.Id);pools.Add(item.Gun.Rule.Ammo.Id);
        }
        void Return(string id)
        {
            if(id==""||kept.Contains(id))return;
            magazines[id]=0;
            string pool=Kits[id].Rule.Ammo.Id;
            if(!pools.Contains(pool))reserves[pool]=0;
        }
        Return(primary);Return(secondary);
        foreach(string id in stored)Return(id);
        primary="";stored.Clear();secondary=issuedSidearm=saved.Items[3].Id;
        for(int i=0;i<4;i++)
        {
            var t=saved.Items[i];
            if(i<3)issue[i]=t.Id;
            if(t.Id=="")continue;
            if(i<3)
            {
                if(primary=="")primary=t.Id;
                else stored.Add(t.Id);
            }
            FitParts(t,!kept.Contains(t.Id));
        }
        nextWeapon=saved.Items[saved.Start].Id;
        ActivatePrimary(nextWeapon);
        Equip(Kits[nextWeapon],false);
    }

    private void AcceptInfantry(bool single)
    {
        if(outfitPage is <0 or >2)return;
        var recipe=infantryPages[FactionPage,outfitPage];
        if(recipe==null||!CanBuy||!Progression||IsGuest||!recipe.Valid(Side<0))return;
        // Recompute from the live ledger on every press, even on confirmation.
        var order=InspectOrder(recipe,outfitRow);
        var quote=single?order.Single:order.Whole;
        if(!quote.Ready){OutfitNotice(quote.Reason);return;}
        bool loses=single?order.Exchange!="":order.Returns.Length>0;
        if(loses&&!ConfirmOutfit(single?'E':13,quote.Fee))return;
        int item=single?Array.IndexOf(Catalog,recipe.Items[outfitRow].Gun):-1;
        if(quote.Fee>0&&!Pay(home,Purchase.Weapon,quote.Fee,item:item,automatic:false))
        {
            OutfitNotice(Language.Pick("Штаб не подтвердил выдачу","HQ could not authorize this order"));return;
        }
        if(single)IssueSingle(recipe.Items[outfitRow]);else IssueAll(recipe);
        RememberInfantry();CloseMenu();Cue(Sound.Buy);
        string title=Infiltrator?EdgeName(edgeKit,Language):Armory.Name(Weapon,Side<0);
        Show("Выдано   "+title+(quote.Fee>0?"   −"+quote.Fee+" ВЛ":""),"Issued   "+title+(quote.Fee>0?"   −"+quote.Fee+" INF":""));
    }
}
