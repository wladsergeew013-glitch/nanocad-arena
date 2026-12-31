namespace CadDustLab;

// The attachment rails are part of the weapon, independent of the operator.
// An integrated optic is never an inventory item and cannot be sold or covered.
internal enum Socket { Optic, Feed, Muzzle, Lower, Perks, Finish }
internal static class Mounts
{
    internal const Module Magnifiers=Module.Scope2|Module.Scope3|Module.Scope4;
    internal const Module Optics=Module.Focus|Magnifiers;
    internal const Module Barrels=Module.Brake|Module.Precision;
    internal const Module Lower=Module.Arc|Module.SupportGrip|Module.VerticalGrip;
    internal const Module Perks=Module.Bounty|Module.Medic|Module.Recycle;
    internal const Module Feed=Module.Tempo|Module.Extended|Module.Drum;
    internal const Module Visible=Optics|Barrels|Lower|Feed;
    private static readonly Module[] empty={Module.None};
    private static readonly Module[] dots={Module.None,Module.Focus};
    private static readonly Module[] shortRail={Module.None,Module.Focus,Module.Scope2};
    private static readonly Module[] longRail={Module.None,Module.Focus,Module.Scope2,Module.Scope3,Module.Scope4};
    private static readonly Module[] feeds={Module.None,Module.Tempo};
    private static readonly Module[] extended={Module.None,Module.Tempo,Module.Extended};
    private static readonly Module[] drums={Module.None,Module.Tempo,Module.Extended,Module.Drum};
    private static readonly Module[] muzzles={Module.None,Module.Brake,Module.Precision};
    private static readonly Module[] mounts={Module.None,Module.SupportGrip,Module.Arc,Module.VerticalGrip};
    private static readonly Module[] handles={Module.None,Module.SupportGrip,Module.VerticalGrip};
    private static readonly Module[] grips={Module.None,Module.SupportGrip};
    private static readonly Module[] perks={Module.Bounty,Module.Medic,Module.Recycle};
    internal static Module[] Options(WeaponSpec gun,Socket socket)
    {
        if(gun.Shape=="knife")return empty;
        return socket switch
        {
            Socket.Optic=>gun.Id=="aug"?empty:gun.Shape switch
            {
                "rifle" or "machinegun" or "vapor"=>longRail,
                "smg" or "shotgun" or "pulse" or "acid"=>shortRail,
                "pistol"=>dots,
                _=>empty
            },
            // Top-fed cassettes, belt boxes, fixed tubes and heavy systems
            // retain the original fast-load coupler.
            Socket.Feed=>gun.Id switch
            {
                "mp5" or "ump45" or "tmp" or "galil" or "ak47" or "m4a1" or "aug" or "kite"=>drums,
                "glock" or "usp" or "deagle" or "arc" or "scout" or "awp"=>extended,
                _=>feeds
            },
            Socket.Muzzle when gun.Shape is "pistol" or "shotgun" or "rifle" or "smg"
                or "sniper" or "machinegun" or "vapor"=>muzzles,
            Socket.Lower when gun.Shape is "rifle" or "smg"=>mounts,
            Socket.Lower when gun.Shape=="machinegun"=>handles,
            Socket.Lower when gun.Shape is "shotgun" or "sniper"=>grips,
            Socket.Perks=>perks,
            _=>empty
        };
    }
    internal static Module Mask(Socket slot)=>slot switch
    {
        Socket.Optic=>Optics,Socket.Feed=>Feed,Socket.Muzzle=>Barrels,
        Socket.Lower=>Lower,Socket.Perks=>Perks,_=>Module.None
    };
    internal static Socket Slot(Module m)=>(m&Optics)!=0?Socket.Optic:(m&Barrels)!=0?Socket.Muzzle:
        (m&Lower)!=0?Socket.Lower:(m&Feed)!=0?Socket.Feed:Socket.Perks;
    internal static bool Allows(WeaponSpec w,Module m)=>m!=Module.None&&Array.IndexOf(Options(w,Slot(m)),m)>=0;
    internal static int Count(WeaponSpec w,Socket s)=>s==Socket.Finish?4:Options(w,s).Length;
    internal static int Cost(Module m)=>m switch
    {
        Module.Extended=>650,Module.Drum=>1250,
        Module.Scope2=>900,Module.Scope3=>1050,Module.Scope4=>1250,
        Module.Brake=>450,Module.Precision=>550,Module.SupportGrip=>400,Module.VerticalGrip=>550,
        Module.None=>0,_=>Combat.Costs[System.Numerics.BitOperations.TrailingZeroCount((uint)m)]
    };
    internal static int XP(Module m)=>m switch
    {
        Module.Extended or Module.Scope2 or Module.Brake=>35,Module.VerticalGrip or Module.Scope3 or Module.Precision=>70,
        Module.Drum or Module.Scope4=>100,Module.SupportGrip or Module.None=>0,
        _=>Combat.ModuleXP(System.Numerics.BitOperations.TrailingZeroCount((uint)m))
    };
    internal static Module Preview(Module current,Socket slot,Module part)=>
        slot==Socket.Perks?current^part:(current&~Mask(slot))|part;
    internal static int Zoom(WeaponSpec w,Module installed)=>w.Id=="aug"?3:(installed&Optics) switch
    {
        Module.Focus=>1,Module.Scope2=>2,Module.Scope3=>3,Module.Scope4=>4,_=>0
    };
    // This renderer projects using 720 / tan(fov/2). Multiplying the focal
    // length by N therefore requires atan(1/N), not dividing FOV by N.
    internal static double AimFov(WeaponSpec w,Module installed,int level)
    {
        if(level<=0)return 90;
        if(w.Id=="awp")return level==1?40:18;
        if(w.Id=="scout")return level==1?45:24;
        if(w.Id=="orion")return level==1?48:20;
        int n=Zoom(w,installed);
        return n>0?Math.Atan(1d/n)*360/Math.PI:w.Shape=="pistol"?71:65;
    }
    internal static double Impulse(Module m)=>((m&Module.Brake)!=0?.75:1)*((m&Module.VerticalGrip)!=0?.80:1);
    internal static double Scatter(Module m)=>((m&Module.Precision)!=0?.82:1)*((m&Module.SupportGrip)!=0?.88:1);
    internal static int Capacity(WeaponSpec w,Module m)=>w.Magazine+((m&Feed) switch
    {
        Module.Drum when Allows(w,Module.Drum)=>25,
        Module.Extended when Allows(w,Module.Extended)=>w.Shape switch{"pistol"=>5,"sniper"=>3,_=>10},
        _=>0
    });
    internal static double Reload(Module m)=>(m&Feed) switch
    {
        Module.Tempo=>.74,Module.Extended=>1.15,Module.Drum=>1.32,_=>1
    };
    internal static double Extension(Module m)=>(m&Module.Precision)!=0?3.7:(m&Module.Brake)!=0?2.45:0;
}
