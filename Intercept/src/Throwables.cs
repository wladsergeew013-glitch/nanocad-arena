namespace CadDustLab;

public enum Payload { Fragment, Impact, Skip, Mine }

internal static class Payloads
{
    internal const int Limit=3,FieldPrice=65,CreditPrice=180;
    internal static double Fuse(Payload kind)=>kind switch
    {
        Payload.Fragment=>3.2,Payload.Skip=>1.85,Payload.Impact=>4,_=>0
    };
    internal static double Radius(Payload kind)=>kind switch
    {
        Payload.Fragment=>156,Payload.Skip=>126,Payload.Impact=>94,_=>129
    };
    internal static int Color(Payload kind,bool east)=>kind switch
    {
        Payload.Fragment=>east?0x71F7E0:0xFFBD5A,Payload.Impact=>0xFF885C,Payload.Skip=>0x9CC5FF,_=>0xFFE581
    };
    internal static string Name(Payload kind,bool east,UiLanguage lang)=>kind switch
    {
        Payload.Fragment=>east?lang.Pick("Ионная","Ion"):lang.Pick("Осколочная","Frag"),
        Payload.Impact=>east?lang.Pick("Пробой","Piercer"):lang.Pick("Ударная","Impact"),
        Payload.Skip=>east?lang.Pick("Эхо","Echo"):lang.Pick("Рикошет","Rebound"),
        _=>east?lang.Pick("Сенсорная мина","Sensor mine"):lang.Pick("Инженерная мина","Field mine")
    };
    internal static string Tag(Payload kind,UiLanguage lang)=>kind switch
    {
        Payload.Fragment=>lang.Pick("Чека  ·  3,2 с","Pin  ·  3.2 s"),
        Payload.Impact=>lang.Pick("При контакте","On impact"),
        _=>lang.Pick("1,85 с после броска","1.85 s after release")
    };
    internal static string Detail(Payload kind,UiLanguage lang)=>kind switch
    {
        Payload.Fragment=>lang.Pick("Взрыв по таймеру. Можно задержать в руке.","Timed blast. Hold to shorten the delay."),
        Payload.Impact=>lang.Pick("Без чеки. Прямое попадание пробивает броню.","Pinless. A direct hit penetrates armour."),
        _=>lang.Pick("Без чеки. Сильный отскок для броска за угол.","Pinless. Bank off walls to reach cover.")
    };
}

public readonly record struct ArcMark(V Point,bool Bounce);
public readonly record struct LobPose(Payload Kind,double Lift,double Pin,double Wind,double Swing,double Timer)
{
    public bool Active {get;init;}=false;
    public bool Left {get;init;}=false;
    public bool Released {get;init;}=false;
    // Distances are relative to the eye. Both the casting hand and the
    // projectile pass through this socket at the instant of release.
    internal static V Socket(V forward,V right)=>right*13+forward*16+new V(0,0,10);
    internal const double Lead=.135,SwingDuration=.28;
    internal const double Launch=Lead/SwingDuration;
    public bool Armed=>Active&&Timer>=0;
}
public readonly record struct LobView(int Id,int Side,Payload Kind,V Point,V Direction,double Age,double Remaining,int Bounces,int OwnerId);
public readonly record struct MineView(V Point,V Normal,int Side,bool Active,double Delay);
public readonly record struct ThrowView(Payload Kind,int Count,LobPose Hand,ArcMark[]? Path)
{
    public bool Active=>Hand.Active;
}
public sealed partial record CombatSnapshot
{
    public ThrowView BeltGrenades {get;init;}
    public LobView[] Thrown {get;init;}=Array.Empty<LobView>();
    public MineView[] Mines {get;init;}=Array.Empty<MineView>();
    internal int ShopUnits {get;init;}
    internal Payload? ShopGrenade {get;init;}
}

public sealed partial class Combat
{
    private sealed class ThrowHand
    {
        internal double Raised,Pressed=-1,Release=-1;
        internal bool Lifted,Sent,Left;
        internal Payload Kind;
        internal bool Timed=>Kind==Payload.Fragment&&Pressed>=0;
        internal double Expiry=>Pressed+PullPinTime+Payloads.Fuse(Kind);
        internal LobPose Pose(double at)=>new(Kind,Math.Clamp((at-Raised)/.24,0,1),
            Pressed<0?0:Math.Clamp((at-Pressed)/PullPinTime,0,1),
            Pressed<0?0:Math.Clamp((at-Pressed)/.41,0,1),Release<0?0:Math.Clamp((at-Release)/LobPose.SwingDuration,0,1),
            Timed&&at>=Pressed+PullPinTime?Math.Max(0,Expiry-at):-1){Active=true,Left=Left,Released=Sent};
    }
    private const double PullPinTime=.28,CastPoint=LobPose.Lead;
    private readonly ThrowHand localThrow=new(),remoteThrow=new();
    private int grenadeCount=1;
    private Payload selectedGrenade;
    private bool grenadeShop;
    private Payload browseGrenade;
    private int grenadeUnits;
    public bool HasOrb=>grenadeCount>0;
    private bool Throwing=>localThrow.Lifted;
    private bool CanThrow=>CanFight&&!Dead&&!Driving&&!Infiltrator&&!AtGun&&!InSupport&&!DroppingTube&&
        !WatchingShot&&!landingPlayer&&!projecting&&!MenuOpen&&!placingKit&&!ChoosingKit&&!MatchComplete;

    private void ResetThrows(bool fresh)
    {
        localThrow.Lifted=remoteThrow.Lifted=grenadeShop=false;
        if(fresh)selectedGrenade=Payload.Fragment;
        grenadeCount=1;
        flying.Clear();laidMines.Clear();
        nextLob=0;Array.Fill(lastToss,-1);
    }

    private void DrawGrenade()
    {
        if(Throwing){if(localThrow.Pressed<0)localThrow.Lifted=false;return;}
        if(!CanThrow)return;
        if(!HasOrb){Show("Нет гранат   •   B → G или X у ящика","Out of grenades   •   B → G or X at a crate");return;}
        RaiseHand(localThrow,selectedGrenade);
        Scoped=WeaponHidden=Sprinting=false;
        reloadEnds=0;handling.ClearAccuracy();
        noticeUntil=0;hint="";
        Cue(Sound.Panel);
    }

    private void RaiseHand(ThrowHand hand,Payload kind,bool guestLeft=false)
    {
        hand.Lifted=true;hand.Sent=false;
        hand.Kind=kind;hand.Left=hand==localThrow?LeftHanded:guestLeft;
        hand.Raised=Time;hand.Pressed=hand.Release=-1;
    }
    private void DropHand(ThrowHand hand,V eye,Bot? owner)
    {
        if(!hand.Lifted)return;
        // A live fuse survives its carrier. Release-armed devices are inert until cast.
        if(CanFight&&hand.Timed&&!hand.Sent&&Time>=hand.Pressed+PullPinTime)
            AddLob(hand.Kind,owner,eye-new V(0,0,20),default,Math.Max(0,hand.Expiry-Time));
        hand.Lifted=false;
    }

    // A click is enough to complete the throw. Holding it burns only a pin fuse.
    // Once committed, menus and weapon switches cannot silently disarm a grenade.
    private void WorkHand(ThrowHand hand,Player body,Bot? owner,Player player,bool pressed,bool holding)
    {
        if(!hand.Lifted)return;
        bool local=owner==null;
        if(!CanFight){hand.Lifted=false;return;}
        bool lost=local?!CanThrow:!owner!.Alive||owner.Pilot||owner!=seat;
        if(hand.Pressed<0)
        {
            if(lost){hand.Lifted=false;return;}
            if(!pressed)return;
            hand.Pressed=Time;
            if(local)grenadeCount--;else owner!.Charges--;
            if(local)Cue(hand.Kind==Payload.Fragment?Sound.Seal:Sound.Order);
        }
        if(lost){DropHand(hand,body.Eye,owner);return;}
        if(hand.Release<0&&!holding)
            hand.Release=Math.Max(Math.Max(hand.Raised+.21,Time),hand.Pressed+(hand.Timed?PullPinTime+.07:.12));
        if(!hand.Sent&&hand.Timed&&Time>=hand.Expiry&&(hand.Release<0||hand.Expiry<=hand.Release+CastPoint))
        {
            hand.Lifted=false;
            DetonateCharge(hand.Kind,owner,local?Side:owner!.IsCt?-1:1,body.Eye-new V(0,0,12),player,default,true);
            return;
        }
        if(hand.Release<0)return;
        if(!hand.Sent&&Time>=hand.Release+CastPoint)
        {
            var motion=Cast(body.Camera,local?Side:owner!.IsCt?-1:1,hand.Left);
            AddLob(hand.Kind,owner,motion.P,motion.Speed,hand.Timed?hand.Expiry-Time:Payloads.Fuse(hand.Kind));
            hand.Sent=true;
            if(local)Cue(Sound.Throw);else WorldSound(Sound.Throw,body.Eye,true);
        }
        if(Time>=hand.Release+.3)hand.Lifted=false;
    }

    private ThrowView ThrowSnapshot(ThrowHand hand,CameraPose eye,int team,int count,Payload kind)
    {
        if(!hand.Lifted)return new(kind,count,default,null);
        var pose=hand.Pose(Time);
        if(hand.Sent)return new(kind,count,pose with{Timer=-1},null);
        var motion=Cast(eye,team,hand.Left);
        double span=hand.Timed?Math.Min(Payloads.Fuse(kind),hand.Expiry-Math.Max(Time,hand.Release)-CastPoint):Payloads.Fuse(kind);
        return new(kind,count,pose,Predict(motion,team,kind,Math.Max(0,span)));
    }
}
