namespace CadDustLab;

// A draft is local UI state. Only a confirmed issue touches the shared budget.
// Rows 0..3 follow InfantryPreset, not the order of the number keys.
internal readonly record struct PackChoice(int Value,string Name,string Detail,bool On,int Fee=0,string Block="");
internal sealed record PackView(InfantryPreset Loadout,int Tool,int Row,int Page,PackChoice[] Options,
    IssueQuote Quote,string[] Returns,bool Changed,bool Confirming,bool Pending,bool Cancelling,string Notice,double Orbit,double Tilt,bool Rotating)
{
    internal const int Blade=4,Suit=5,Utility=6,Grenades=7,PageSize=6;
    internal Payload Grenade {get;init;}
    internal int Units {get;init;}
    internal int Issued {get;init;}
    internal int Art=>Row==Grenades?4+(int)Grenade:Tool;
    internal int Pages=>Math.Max(1,(Options.Length+PageSize-1)/PageSize);
    internal static string ToolName(int i,bool east,UiLanguage lang)=>i switch
    {
        0=>east?lang.Pick("Блок питания","Power cells"):lang.Pick("Ящик патронов","Ammo crate"),
        1=>east?lang.Pick("Ремкомплект","Repair kit"):lang.Pick("Аптечка","Medkit"),
        2=>east?lang.Pick("Сборщик","Assembler"):lang.Pick("Монтажный пистолет","Construction gun"),
        _=>Payloads.Name(Payload.Mine,east,lang)
    };
    internal static string ArmorName(int index,UiLanguage lang)=>index switch
    {
        0=>lang.Pick("Лёгкая","Light"),1=>lang.Pick("Средняя","Medium"),
        2=>lang.Pick("Тяжёлая","Heavy"),_=>lang.Pick("Призма","Prism")
    };
}

public sealed partial class Combat
{
    private sealed record NextPack(InfantryPreset Set,int Limit,Payload Charge,int Count);
    private NextPack? pendingPack;
    private InfantryPreset? packDraft,packOriginal,packRanged;
    private int packTool,packRow,packPage,packConfirmation=-1;
    private string packNote="";
    private Payload packGrenade;
    private int packCount;
    private int CarriedAtIssue=>Dead?1:grenadeCount;
    private bool NewBombs=>packDraft is {Prism:false}&&(packGrenade!=selectedGrenade||packCount>CarriedAtIssue);
    private int ExtraFee=>packDraft is {Prism:false}?Math.Max(0,packCount-CarriedAtIssue)*Payloads.FieldPrice:0;
    private double packOrbit,packTilt;
    private bool rotatingTool;
    private void ResetToolCamera()
    {
        rotatingTool=false;
        packOrbit=packTilt=0;
    }
    private bool DragTool(GameInput input,V move)
    {
        if(!inventoryOpen||packRow is not (PackView.Utility or PackView.Grenades)||fundOpen||input.Score)
        {rotatingTool=false;return false;}
        if(input.Aim&&(rotatingTool||PackScreen.OnPreview(pointer)))
        {ResetToolCamera();return true;}
        if(!rotatingTool)return false;
        if(!input.Fire||!mouseHeld){rotatingTool=false;return false;}
        packOrbit=Math.IEEERemainder(packOrbit+move.X*.009,Math.Tau);
        packTilt=Math.Clamp(packTilt-move.Y*.006,-.64,.78);
        return true;
    }
    private bool inventoryOpen=>packDraft!=null;
    private bool perksFromInventory;
    private bool PackChanged=>packDraft!=null&&(packTool!=classId||
        !packDraft.Prism&&(packGrenade!=(pendingPack?.Charge??selectedGrenade)||packCount!=(pendingPack?.Count??CarriedAtIssue))||
        !packDraft.Same(pendingPack?.Set??packOriginal!));
    private void ClearInventory()
    {
        ResetToolCamera();
        perksFromInventory=false;
        packDraft=packOriginal=packRanged=null;
        ResetPackApproval();
    }
    private void ResetPackApproval()
    {
        packConfirmation=-1;packNote="";
    }
    private Fitting FitForPack(string id)=>new(id,upgrades.GetValueOrDefault(id)&~disabledMods.GetValueOrDefault(id),finishes.GetValueOrDefault(id));
    private InfantryPreset RangedPack(int armor)
    {
        var items=new Fitting[4];
        for(int i=0;i<4;i++)
        {
            string id=i==3?issuedSidearm:issue[i];
            if(i<3&&(i>=Capacity||id!=""&&Kits[id].Category==5&&!SupportsHeavy(Side<0,armor)))id="";
            items[i]=id==""?new("",0,0):FitForPack(id);
        }
        if(!items.Any(x=>x.Id!=""))items[0]=FitForPack("galil");
        int start=Array.FindIndex(items,x=>x.Id!=""&&x.Id==nextWeapon);
        if(start<0)start=Array.FindIndex(items,x=>x.Id!="");
        return new(1,Side<0,armor,0,finishes.GetValueOrDefault("knife"),start,items);
    }
    private void BeginInventory()
    {
        ResetPackApproval();
        ResetToolCamera();
        packOriginal=IssuedPreset()??RangedPack(suit);
        packDraft=Dead&&pendingPack!=null?pendingPack.Set:packOriginal;
        packRanged=packDraft.Prism?RangedPack(1):packDraft;
        packGrenade=pendingPack?.Charge??selectedGrenade;
        packCount=pendingPack?.Count??CarriedAtIssue;
        packTool=classId;packRow=PackView.Utility;packPage=0;
    }
    private string SlotLock(int row)
    {
        if(row is 1 or 2&&row>=Capacity)
            return Language.Pick("Изучить ","Research ")+Tech.Topic(3+row,Side<0,Language);
        if(row<4&&packDraft!.Prism)return Language.Pick("У «Призмы» только клинки","Prism is melee only");
        return "";
    }
    private PackChoice[] PackOptions()
    {
        var set=packDraft!;
        string L(string a,string b)=>Language.Pick(a,b);
        bool east=set.East;
        if(packRow==PackView.Grenades)
            return Enumerable.Range(0,3).Select(i=>new PackChoice(i,Payloads.Name((Payload)i,east,Language),
                Payloads.Tag((Payload)i,Language),i==(int)packGrenade,0,set.Prism?L("Только ближний бой","Melee only"):"")).ToArray();
        if(packRow==PackView.Utility)
        {
            var tools=new PackChoice[4];
            for(int i=0;i<4;i++)
            {
                string detail=i switch
                {
                    0=>L("Пополнение боезапаса","Refill ammunition"),
                    1=>east?L("Ремонт союзников","Repair allies"):L("Лечение союзников","Heal allies"),
                    2=>east?L("Мини-завод и укрепления","Plant and fortifications"):L("Полевые укрепления","Field fortifications"),
                    _=>L("Инженер · защита прохода","Engineer · area defence")
                };
                tools[i]=new(i,PackView.ToolName(i,east,Language),detail,i==packTool,0,
                    i==3&&set.Prism?L("Только ближний бой","Melee only"):"");
            }
            return tools;
        }
        if(packRow==PackView.Suit)
        {
            var armor=new PackChoice[east?4:3];
            for(int i=0;i<armor.Length;i++)
            {
                int need=SuitXP(i);
                string block=xp<need?L("Нужно ","Requires ")+need+" XP":
                    i==3&&HeavyEquipped?L("Сначала сдайте тяжёлое оружие","Return heavy guns first"):"";
                armor[i]=new(i,east&&i==2?L("Перехватчик","Interceptor"):PackView.ArmorName(i,Language),L("Щит   ","Shield   ")+SuitArmor(i),set.Suit==i,0,block);
            }
            return armor;
        }
        if(packRow==PackView.Blade)
        {
            if(set.Jet)return Enumerable.Range(0,4).Select(i=>new PackChoice(i,JumpPack.Name(i,Language),
                L("Тяга   ","Boost   ")+JumpPack.Capacity(i).ToString("0.##")+L(" с"," s"),i==set.Pods)).ToArray();
            if(!set.Prism)return new[]{new PackChoice(0,east?L("Парные клинки","Twin blades"):L("Боевой нож","Combat knife"),
                L("Штатное оружие","Standard issue"),true)};
            return Enumerable.Range(0,3).Select(i=>new PackChoice(i,EdgeName(i,Language),L("Ближний бой","Melee"),i==set.Blade)).ToArray();
        }
        int available=Math.Max(0,TeamCredits-MaterialsHeld().Cash);
        var options=new List<PackChoice>();
        foreach(var gun in Catalog)
        {
            if(gun.Category<1||(gun.Category==1)!=(packRow==3))continue;
            Fitting fit=FitForPack(gun.Id);
            var q=QuoteGun(fit,packRow,available,Dead);
            string block=SlotLock(packRow);
            if(block.Length==0)block=gun.Category==5&&!SupportsHeavy(east,set.Suit)?!east?L("Нужна средняя броня","Requires medium armor"):L("Нужна тяжёлая броня","Requires heavy armor"):q.Reason;
            int k=Array.FindIndex(set.Items,t=>t.Id==gun.Id);
            string detail=k>=0&&k!=packRow?L("Обмен со слотом ","Swap with slot ")+InfantryPreset.Key(k):
                L("Магазин   ","Magazine   ")+Mounts.Capacity(gun,fit.Parts);
            options.Add(new(Array.IndexOf(Catalog,gun),Armory.Name(gun,east),detail,k==packRow,q.Fee,block));
        }
        return options.ToArray();
    }
    private PackView? InventoryState()
    {
        if(packDraft is not {} set)return null;
        bool weapons=!set.Same(packOriginal!);
        var order=weapons?InspectOrder(set,-1,Dead):null;
        var quote=order?.Whole??new IssueQuote(0,"");
        if(quote.Ready&&ExtraFee>0)
        {
            int amount=quote.Fee+ExtraFee;
            quote=new(amount,FeeHint(amount,Math.Max(0,TeamCredits-MaterialsHeld().Cash)));
        }
        if(IsGuest||!Progression)quote=new(0,Language.Pick("Доступно командиру","Commander only"));
        return new(set,packTool,packRow,packPage,PackOptions(),quote,order?.Returns??Array.Empty<string>(),
            PackChanged,packConfirmation>=0&&quote.Fee==packConfirmation,pendingPack!=null,pendingPack!=null&&!weapons&&!NewBombs,packNote,
            packOrbit,packTilt,rotatingTool){Grenade=packGrenade,Units=packCount,Issued=CarriedAtIssue};
    }

    private void FocusPack(int row)
    {
        ResetPackApproval();
        ResetToolCamera();
        packRow=row;
        int i=Array.FindIndex(PackOptions(),o=>o.On);
        packPage=Math.Max(0,i/PackView.PageSize);
    }
    private void ChoosePack(PackChoice option)
    {
        ResetPackApproval();
        if(option.Block.Length>0){packNote=option.Block;return;}
        var current=packDraft!;
        int n=option.Value;
        if(packRow==PackView.Grenades){ResetToolCamera();packGrenade=(Payload)n;return;}
        if(packRow==PackView.Utility){ResetToolCamera();packTool=n;return;}
        if(packRow==PackView.Suit)
        {
            if(n==3)
            {
                if(current.Prism)return;
                packRanged=current;
                packDraft=current with{Suit=3,Pods=0,Start=4,Blade=edgeKit,Items=Enumerable.Repeat(new Fitting("",0,0),4).ToArray()};
                if(packTool==3)packTool=1;
                return;
            }
            var basis=current.Prism?packRanged!:current;
            var items=(Fitting[])basis.Items.Clone();
            for(int j=0;j<3;j++)
            {
                if(items[j].Id==""||SupportsHeavy(Side<0,n)||items[j].Gun.Category!=5)continue;
                items[j]=new("",0,0);
                packNote=Language.Pick("Тяжёлое оружие уйдёт на склад","Heavy weapons will return to HQ");
            }
            if(!items.Any(t=>t.Id!=""))items[0]=FitForPack("galil");
            int start=items[basis.Start].Id!=""?basis.Start:Array.FindIndex(items,t=>t.Id!="");
            packDraft=basis with{Suit=n,Pods=n==2&&basis.East?basis.Jet?basis.Pods:jetModules:0,Start=start,Items=items};
        }
        else if(packRow==PackView.Blade)
        {
            if(current.Jet)packDraft=current with{Pods=n};
            else if(current.Prism)packDraft=current with{Blade=n};
        }
        else
        {
            var parts=(Fitting[])current.Items.Clone();
            string id=Catalog[n].Id;
            int from=Array.FindIndex(parts,t=>t.Id==id);
            if(from>=0)parts[from]=parts[packRow];
            parts[packRow]=FitForPack(id);
            packDraft=current with{Items=parts,Start=current.Start==from?packRow:current.Start};
        }
    }
    private void InventoryClick(V pointer)
    {
        if(packRow is PackView.Utility or PackView.Grenades&&PackScreen.OnPreview(pointer)){rotatingTool=true;return;}
        if(InventoryState() is {} state)InventoryKey(PackScreen.Hit(pointer,state));
    }
    private void InventoryKey(int key)
    {
        if(packDraft is not {} current||key==0)return;
        if(key is 'M' or 'I' or 27){OpenDesk(Desk.Map);return;}
        if(key=='P'&&!Dead&&CareerBook!=null)
        {
            // Suspend the draft, including the selected item, while browsing perks.
            rotatingTool=MapOpen=false;Menu=0;
            perksFromInventory=suitOpen=true;
            shopPointer=pointer;
            SuitAction('9');return;
        }
        if(key=='R')
        {
            BeginInventory();
            packDraft=packOriginal;packGrenade=selectedGrenade;packCount=CarriedAtIssue;
            packRanged=packOriginal!.Prism?RangedPack(1):packOriginal;
            return;
        }
        if(key=='G'){FocusPack(PackView.Grenades);return;}
        if(packRow==PackView.Grenades&&key is Shop.Less or Shop.More or 37 or 39)
        {
            ResetPackApproval();
            if(!current.Prism)packCount=Math.Clamp(packCount+(key is 37 or Shop.Less?-1:1),CarriedAtIssue,Payloads.Limit);
            return;
        }
        if(key=='Y'){fundOpen=true;fundPage=0;return;}
        if(key==13){ConfirmPack();return;}
        if(key is >= '6' and <= '9')
        {
            FocusPack(PackView.Utility);ChoosePack(PackOptions()[key-'6']);return;
        }
        if(key is >= '0' and <= '5')
        {
            FocusPack(key switch{'1'=>0,'2'=>1,'0'=>2,'3'=>3,'4'=>4,_=>PackView.Utility});return;
        }
        if(key>=PackScreen.Slot&&key<=PackScreen.Slot+PackView.Grenades)
        {FocusPack(key-PackScreen.Slot);return;}
        if(key is KeyActions.NextWeapon or KeyActions.PreviousWeapon)
        {
            ResetPackApproval();
            packPage=Math.Clamp(packPage+(key==KeyActions.NextWeapon?1:-1),0,(PackOptions().Length-1)/PackView.PageSize);
            return;
        }
        if(key>=PackScreen.Pick&&key<PackScreen.Pick+PackView.PageSize)
        {
            var options=PackOptions();
            int i=packPage*PackView.PageSize+key-PackScreen.Pick;
            if(i<options.Length)ChoosePack(options[i]);
            return;
        }
        if(packRow>=4||current.Prism||current.Items[packRow].Id=="")return;
        ResetPackApproval();
        if(key=='F')packDraft=current with{Start=packRow};
        if(key==8&&packRow is 1 or 2)
        {
            var items=(Fitting[])current.Items.Clone();
            items[packRow]=new("",0,0);
            int start=current.Start==packRow?Array.FindIndex(items,t=>t.Id!=""):current.Start;
            if(start>=0)packDraft=current with{Items=items,Start=start};
        }
    }
}
