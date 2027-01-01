namespace CadDustLab;

internal sealed record LockerView(int Page,int Row,InfantryPreset?[] Saved,InfantryPreset? Live,
    InfantryOrder? Order,int Confirm,string Notice,double Angle,double Tilt,bool Dragging,int Moving,int Available)
{
    internal LoadoutComparison? Comparison {get;init;}
    internal bool OnSoldier=>Page==3;
    internal InfantryPreset? Selected=>OnSoldier?Live:Saved[Page];
    internal InfantryPreset? Preview=>Selected??Live;
}

public sealed partial record CombatSnapshot
{
    internal LockerView? Locker {get;init;}
    internal bool CanRecall {get;init;}
}

public sealed partial class Combat
{
    private bool lockerOpen,outfitDrag,benchFromLocker;
    private int movingOutfit=-1;
    private double outfitAngle,outfitTilt,outfitUntil;
    private int outfitPage,outfitRow,outfitConfirm,outfitCharge;
    private string outfitNotice="";
    private bool CanRecall=>Progression&&!IsGuest&&infantryFolder!=null;
    private int PendingOutfit=>outfitUntil>Time?outfitConfirm:0;
    private LockerView? ReadLocker()
    {
        if(!lockerOpen||!CanRecall||Menu!=0)return null;
        var pages=new[]{infantryPages[FactionPage,0],infantryPages[FactionPage,1],infantryPages[FactionPage,2]};
        var order=comparison==null&&outfitPage<3&&pages[outfitPage] is {} saved?InspectOrder(saved,outfitRow):null;
        string note=Time<outfitUntil&&outfitNotice!=""?outfitNotice:infantrySaveFailed?Language.Pick("Нет записи в папку комплектов","Cannot write to the loadout folder"):"";
        return new(outfitPage,outfitRow,pages,IssuedPreset(),order,PendingOutfit,note,outfitAngle,outfitTilt,outfitDrag,movingOutfit,
            order?.Available??Math.Max(0,TeamCredits-MaterialsHeld().Cash)){Comparison=comparison};
    }

    private void OutfitNotice(string message="",int action=0,int price=0)
    {
        outfitNotice=message;outfitConfirm=action;outfitCharge=price;outfitUntil=Time+3.5;
    }
    private bool ConfirmOutfit(int action,int price=0)
    {
        if(PendingOutfit==action&&price==outfitCharge)return true;
        OutfitNotice("",action,price);Cue(Sound.Panel);return false;
    }
    private void OpenLocker()
    {
        comparison=null;lockerOpen=true;precisionMenu=false;Menu=0;
        int first=infantryPages[FactionPage,0]!=null?0:infantryPages[FactionPage,1]!=null?1:infantryPages[FactionPage,2]!=null?2:1;
        ChoosePage(first);
    }
    private void ChoosePage(int page)
    {
        outfitPage=page;
        var saved=PageRecipe();
        ChooseOutfitRow(saved?.Start??0);Cue(Sound.Panel);
    }
    private InfantryPreset? PageRecipe()=>outfitPage==3?IssuedPreset():infantryPages[FactionPage,outfitPage]??IssuedPreset();
    private void ChooseOutfitRow(int row)
    {
        outfitRow=row;outfitDrag=false;movingOutfit=-1;outfitAngle=.25;outfitTilt=.18;OutfitNotice();
    }
    private void SaveOutfit(int action)
    {
        bool quick=outfitPage is 0 or 3;
        if(!quick&&action!='X')return;
        int target=quick?(action=='X'?1:2):outfitPage;
        var source=outfitPage==0?infantryPages[FactionPage,0]:IssuedPreset();
        if(source is not {} current)
        {
            OutfitNotice(Language.Pick("Сначала выберите оружие в арсенале","Choose a weapon at the armory first"));return;
        }
        var previous=infantryPages[FactionPage,target];
        if(previous!=null&&!previous.Same(current)&&!ConfirmOutfit(action))return;
        if(!StoreInfantry(target,current))
        {
            OutfitNotice(Language.Pick("Не удалось записать комплект","Unable to save loadout"));return;
        }
        ChoosePage(target);
        OutfitNotice(Language.Pick("Комплект сохранён на этом устройстве","Loadout saved on this device"));
    }

    private void UseIssuedRow(bool tune)
    {
        if(IssuedPreset() is not {Prism:false} current||outfitRow is <0 or >3)return;
        string id=current.Items[outfitRow].Id;
        if(id=="")return;
        if(!tune)
        {
            nextWeapon=id;RememberInfantry();
            if(infantrySaveFailed){OutfitNotice(Language.Pick("Выбор сохранён только до конца матча","Choice applies to this match only"));return;}
            OutfitNotice(Language.Pick("На следующую высадку   ","On next deployment   ")+Armory.Name(Kits[id],Side<0));return;
        }
        if(!Owns(id)||Driving||InSupport||DroppingTube)
        {
            OutfitNotice(Language.Pick("Сначала возьмите это оружие в руки","Equip this weapon on foot first"));return;
        }
        ActivatePrimary(id);
        if(Weapon.Id!=id)Equip(Kits[id],false);
        lockerOpen=false;modulesOpen=benchFromLocker=true;
        OpenBench();
    }
    private void CloseBench()
    {
        modulesOpen=false;
        if(!benchFromLocker)return;
        benchFromLocker=false;lockerOpen=true;ChooseOutfitRow(outfitRow);
    }
    private void MoveIssuedSlot(int target)
    {
        int from=movingOutfit;movingOutfit=-1;
        if(from==target||outfitPage!=3||Infiltrator||from<0||target<0||from>=Capacity||target>=Capacity||
            issue[from]==""||issue[target]=="")return;
        (issue[from],issue[target])=(issue[target],issue[from]);
        ChooseOutfitRow(target);RememberInfantry();Cue(Sound.Order);
        OutfitNotice(Language.Pick("Оружие перемещено в слот ","Moved to slot ")+InfantryPreset.Key(target));
    }
    private void LockerKey(int key)
    {
        movingOutfit=-1;
        if(key=='B'){CloseMenu();return;}
        if(comparison is {} active){CompareKey(active,key);return;}
        if(key=='C'){CompareOutfits();return;}
        if(key is '0' or 'R' or 27){lockerOpen=outfitDrag=false;return;}
        if(key is >= '1' and <= '4'){ChoosePage(key-'1');return;}
        if(key is 37 or 39){ChoosePage((outfitPage+(key==37?3:1))%4);return;}
        if(key is 'X' or 'Y'){SaveOutfit(key);return;}
        if(outfitPage==3&&key is 13 or 'E'){UseIssuedRow(key=='E');return;}
        if(key is 13 or 'E'){AcceptInfantry(key=='E');return;}
        if(key is 38 or 40 or KeyActions.NextWeapon or KeyActions.PreviousWeapon)
        {
            var set=PageRecipe();
            if(set==null||set.Prism)return;
            int delta=key is 38 or KeyActions.PreviousWeapon?3:1;
            for(int i=1;i<=4;i++)
            {
                int row=(outfitRow+delta*i)%4;
                if(set.Items[row].Id!=""){ChooseOutfitRow(row);return;}
            }
        }
    }

    private void LockerPointer(GameInput input,double scale)
    {
        if(comparison is {} active){ComparePointer(active,input,scale);return;}
        if(!input.Fire)
        {
            if(movingOutfit>=0&&ReadLocker() is {} state)
                MoveIssuedSlot(Workbench.LockerAt(shopPointer,state)-Workbench.Option);
            outfitDrag=false;return;
        }
        if(mouseHeld)
        {
            if(outfitDrag)
            {
                outfitAngle=Math.IEEERemainder(outfitAngle-input.Dx*scale*.009,Math.Tau);
                outfitTilt=Math.Clamp(outfitTilt+input.Dy*scale*.007,-1.1,1.1);
            }
            return;
        }
        latchFire=true;
        var view=ReadLocker();
        if(view==null)return;
        int hit=Workbench.LockerAt(shopPointer,view);
        if(hit==Workbench.Drag)outfitDrag=true;
        else if(hit>=Workbench.Option)
        {
            ChooseOutfitRow(hit-Workbench.Option);
            if(view.OnSoldier&&outfitRow<3)movingOutfit=outfitRow;
        }
        else if(hit!=0)LockerKey(hit);
    }
}
