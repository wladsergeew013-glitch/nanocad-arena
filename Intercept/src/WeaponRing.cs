namespace CadDustLab;

// The tube belongs to the player until fired. Folding it away only changes
// the active item, never the belt or the next deployment preset.
internal readonly record struct WeaponRing(bool Open,V Pointer,int Hover,double Age)
{
    internal const int Count=8,Tube='X';
    internal static int Key(int index)=>index switch {0=>'1',1=>'2',2=>'8',3=>Tube,4=>'3',5=>'4',6=>'7',7=>'0',_=>-1};
    internal static double Angle(int i)=>Math.PI*.5-Math.Tau*i/Count;
    internal static V Direction(int i)=>new(Math.Cos(Angle(i)),Math.Sin(Angle(i)),0);
    internal static int Sector(V v)=>v.Length<34?-1:
        ((int)Math.Round((Math.PI*.5-Math.Atan2(v.Y,v.X))*Count/Math.Tau)+Count)%Count;
}
public sealed partial record CombatSnapshot
{
    internal WeaponRing Wheel {get;init;}
}
public sealed partial class Combat
{
    private bool holdingBelt;
    private V beltPointer;
    private double beltDelay;
    private bool RingOpen=>holdingBelt&&beltDelay>=ToolHold;
    private WeaponRing RingView=>!RingOpen?default:
        new(true,beltPointer,WeaponRing.Sector(beltPointer),beltDelay-ToolHold);
    private void CloseRing(){holdingBelt=false;beltPointer=default;beltDelay=0;}
    private bool RingAvailable=>Progression&&!IsGuest&&!Dead&&!Driving&&CanFight&&!MatchComplete&&
        !Infiltrator&&!landingPlayer&&!projecting&&!WatchingShot&&!DroppingTube&&!AtGun&&
        !Throwing&&!MapOpen&&!callsOpen&&Menu<0&&!ChoosingKit&&!placingKit;
    private void SwitchHand(int key)
    {
        if(key is '7' or '8')
        {
            if(singleReady){singleReady=false;ClearSight();}
            if(!FieldKitAvailable)return;
            SelectClass(key-'6');toolEquipped=true;WeaponHidden=Scoped=false;
            HideLeft();noticeUntil=reloadEnds=0;Cue(Sound.Order);
            return;
        }
        if(key==WeaponRing.Tube)
        {
            if(!tubeCarried)
                Show(Side>0?"Ледокол   ·   Вызвать капсулу Q 1":"RIFT   ·   Вызвать капсулу Q 1",
                    Side>0?"Icebreaker   ·   Request drop Q 1":"RIFT   ·   Request drop Q 1");
            else if(!singleReady){toolEquipped=false;EquipTube();}
            return;
        }
        // A locked or empty slot must leave the held launcher in place.
        if(BeltView().At(key-'0').Length>0)
        {
            toolEquipped=false;
            if(singleReady){singleReady=false;ClearSight();}
        }
        SelectSlot(key-'0');
    }
    private int MoveRing(int delta)
    {
        var belt=BeltView();
        int i=WeaponRing.Sector(beltPointer);
        if(i<0)for(int j=0;j<WeaponRing.Count;j++)
        {
            int k=WeaponRing.Key(j);
            if(toolEquipped?k=='6'+classId:singleReady?k==WeaponRing.Tube:k!='X'&&belt.At(k-'0')==Weapon.Id){i=j;break;}
        }
        for(int j=0;j<WeaponRing.Count;j++)
        {
            i=(i+delta+WeaponRing.Count)%WeaponRing.Count;
            int k=WeaponRing.Key(i);
            if(k is '7' or '8'?RingOpen:k==WeaponRing.Tube?tubeCarried:belt.At(k-'0').Length>0)return i;
        }
        return -1;
    }
    private bool ReadWeaponRing(ref GameInput input,double dt)
    {
        if(!RingAvailable)
        {
            if(holdingBelt)CloseRing();
            return false;
        }
        var keys=input.Actions??Array.Empty<int>();
        if(!holdingBelt)
        {
            // A sequence like B, 1, 2 belongs to the shop even if the player
            // has not yet let go of the digit. A quick tap follows SelectSlot.
            if(!input.WeaponHeld||input.Score||keys.Length==0||keys[0]!='1')return false;
            holdingBelt=true;
        }
        bool cancel=input.Aim||input.RightHeld||keys.Contains(27);
        if(!cancel&&(input.Score||keys.Any(k=>k is 'M' or 'B' or 'H' or 'Q' or 'C' or 'I' or 0x74 or KeyActions.LanguageKey)))
        {
            CloseRing();
            input=input with{Actions=keys.Where(k=>k!='1').ToArray(),Fire=false,Aim=false,RightHeld=false,Middle=false,UseHeld=false,Dx=0,Dy=0};
            return true;
        }
        var raw=input;
        input=new GameInput(Duck:raw.Duck);
        if(cancel){CloseRing();return true;}
        bool opening=!RingOpen;
        if(raw.WeaponHeld)beltDelay+=dt;
        if(opening&&keys.Any(k=>k is '0' or '2' or '3' or '4' or '7' or '8' or 'X' or KeyActions.NextWeapon or KeyActions.PreviousWeapon))
            beltDelay=ToolHold;
        if(!RingOpen)
        {
            if(!raw.WeaponHeld){CloseRing();SwitchHand('1');}
            // A quick change does not interrupt a sprint or divert the mouse.
            input=raw with{Actions=null,Fire=false,UseHeld=false,Middle=false,Aim=false,WeaponHeld=false};
            return true;
        }
        if(opening){Scoped=false;ClearSight();noticeUntil=0;Cue(Sound.Panel);}
        double scale=raw.PointerScale>0?raw.PointerScale:1;
        beltPointer+=new V(raw.Dx*scale,-raw.Dy*scale,0);
        if(beltPointer.Length>258)beltPointer=beltPointer.Unit*258;
        foreach(var k in keys)
        {
            if(k is KeyActions.NextWeapon or KeyActions.PreviousWeapon)
            {
                int next=MoveRing(k==KeyActions.NextWeapon?1:-1);
                if(next>=0)beltPointer=WeaponRing.Direction(next)*208;
            }
            else if(k is '0' or '2' or '3' or '4' or '7' or '8' or 'X')
            {
                CloseRing();SwitchHand(k);return true;
            }
        }
        if(raw.WeaponHeld&&!(raw.Fire&&!mouseHeld&&!latchFire))return true;
        var choice=WeaponRing.Key(WeaponRing.Sector(beltPointer));
        CloseRing();
        if(choice>=0)SwitchHand(choice);
        return true;
    }
}