namespace CadDustLab;

internal readonly record struct BenchView(Socket Slot,int Index,double Turn,double Tilt,double Size,bool Dragging)
{
    internal int IndexFor(WeaponSpec gun)=>Math.Clamp(Index,0,Mounts.Count(gun,Slot)-1);
    internal Module Part(WeaponSpec gun)=>Slot==Socket.Finish?Module.None:Mounts.Options(gun,Slot)[IndexFor(gun)];
    internal Module Proposed(WeaponSpec gun,Module installed)=>Mounts.Preview(installed,Slot,Part(gun));
    internal int Paint(int live)=>Slot==Socket.Finish?Math.Clamp(Index,0,3):live;
}
public sealed partial record CombatSnapshot
{
    internal BenchView Tuning {get;init;}
}

public sealed partial class Combat
{
    private BenchView workbench;
    private void OpenBench()
    {
        workbench=new(Socket.Optic,0,.32,.16,1,false);
        BenchSelect(Weapon.Shape=="knife"?Socket.Finish:Socket.Optic);
        Cue(Sound.Panel);
    }
    private void BenchSelect(Socket slot)
    {
        int selected=slot==Socket.Finish?paint:
            Array.IndexOf(Mounts.Options(Weapon,slot),Installed&Mounts.Mask(slot));
        workbench=workbench with{Slot=slot,Index=Math.Max(0,selected),Dragging=false};
    }
    private void BenchApply()
    {
        if(!CheckBuy())return;
        if(workbench.Slot==Socket.Finish)
        {
            finishes[Weapon.Id]=workbench.Paint(paint);RememberInfantry();
            Cue(Sound.Order);return;
        }
        Module part=workbench.Part(Weapon);
        // Validate against the live weapon again, independently of hover and preview.
        if(part!=Module.None&&!Mounts.Allows(Weapon,part))return;
        Module next=workbench.Proposed(Weapon,Installed);
        if(next==Installed)return;
        bool feedChanged=((Installed^next)&Mounts.Feed)!=0;
        if(part!=Module.None&&(Purchased&part)==0)
        {
            bool mastered=(part&Mounts.Perks)==0&&(CareerBook?.Mastery(Weapon.Id)??0)>=Mounts.XP(part);
            if(Progression&&!mastered&&!Attained(Mounts.XP(part)))return;
            if(!Spend(Mounts.Cost(part),"модуль "+part))return;
            upgrades[Weapon.Id]=Purchased|part;
        }
        else Cue(Sound.Order);
        disabledMods[Weapon.Id]=Purchased&~next;
        if(feedChanged)
        {
            reloadEnds=boltAt=0;
            Repack(Weapon,Ammo);
        }
        if((next&Module.Arc)==0){arcMode=false;shiftStart=-100;}
        Scoped=false;RememberInfantry();
        Show((next&part)!=0?"Модуль установлен":"Модуль снят",(next&part)!=0?"Module fitted":"Module removed");
    }
    private void BenchKey(int key)
    {
        if(key is '0' or 27){CloseBench();return;}
        if(key is >= '1' and <= '6'){BenchSelect((Socket)(key-'1'));return;}
        if(key==13){BenchApply();return;}
        if(key=='R'){workbench=workbench with{Turn=.32,Tilt=.16,Size=1,Dragging=false};return;}
        if(key=='X')
        {
            if(!Mounts.Allows(Weapon,Module.Arc)){Show("Нет крепления для Дуги","No launcher mount");return;}
            BenchSelect(Socket.Lower);
            int i=(Installed&Module.Arc)!=0?0:Array.IndexOf(Mounts.Options(Weapon,Socket.Lower),Module.Arc);
            workbench=workbench with{Index=i};
            BenchApply();return;
        }
        if(key is 37 or 39)
            workbench=workbench with{Turn=Math.IEEERemainder(workbench.Turn+(key==37?-.19:.19),Math.Tau)};
        if(key is KeyActions.NextWeapon or KeyActions.PreviousWeapon)
        {
            bool add=key==KeyActions.PreviousWeapon;
            if(Workbench.InModel(shopPointer))
            {
                workbench=workbench with{Size=Math.Clamp(workbench.Size+(add?.09:-.09),.68,1.56)};
                return;
            }
            key=add?38:40;
        }
        if(key is 38 or 40)
        {
            int n=Mounts.Count(Weapon,workbench.Slot);
            workbench=workbench with{Index=(workbench.Index+(key==40?1:n-1))%n};
        }
    }

    private void BenchPointer(GameInput input,double scale)
    {
        if(!input.Fire){workbench=workbench with{Dragging=false};return;}
        if(mouseHeld)
        {
            if(workbench.Dragging)workbench=workbench with
            {
                Turn=Math.IEEERemainder(workbench.Turn-input.Dx*scale*.008,Math.Tau),
                Tilt=Math.Clamp(workbench.Tilt+input.Dy*scale*.005,-.98,.98)
            };
            return;
        }
        latchFire=true;
        var hit=Workbench.At(shopPointer,Weapon,!Demolition&&Side<0,workbench);
        if(hit==Workbench.Drag)workbench=workbench with{Dragging=true};
        else if(hit>=Workbench.Option)workbench=workbench with{Index=hit-Workbench.Option};
        else if(hit!=0)Handle(hit);
    }
}
