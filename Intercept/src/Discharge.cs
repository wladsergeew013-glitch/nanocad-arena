namespace CadDustLab;

internal enum ShotShape { Round, Quiet, Buck, Chain, Beam, Arc, Fork, Needle, Ring, Lance, Heat, Fluid, Orb, Rocket, Edge }

// Sizes in screen units for the short muzzle flash and in world units for
// the streak. Lifetime never changes the damage interval or spawns extra hits.
internal readonly record struct Discharge(ShotShape Path,int Tone,double Flash,double Width,double Life,int Casing=0)
{
    internal static Discharge For(WeaponSpec gun,bool machine)
    {
        if(machine)
        {
            int light=Armory.Collective(gun.Id).Light;
            return gun.Id switch
            {
                "glock"=>new(ShotShape.Beam,light,23,.72,.086),
                "usp"=>new(ShotShape.Needle,light,14,.62,.074),
                "deagle"=>new(ShotShape.Ring,light,47,1.63,.19),
                "arc"=>new(ShotShape.Arc,light,29,1.13,.14),
                "m3"=>new(ShotShape.Beam,light,45,.8,.148),
                "xm1014"=>new(ShotShape.Needle,light,38,1.04,.126),
                "mp5"=>new(ShotShape.Needle,light,23,.96,.091),
                "ump45"=>new(ShotShape.Ring,light,34,1.16,.124),
                "tmp"=>new(ShotShape.Needle,light,15,.69,.067),
                "vesper"=>new(ShotShape.Arc,light,22,.86,.089),
                "galil"=>new(ShotShape.Beam,light,31,.84,.105),
                "ak47"=>new(ShotShape.Fork,light,45,1.03,.15),
                "m4a1"=>new(ShotShape.Ring,light,32,1.02,.108),
                "aug"=>new(ShotShape.Beam,light,25,1.21,.109),
                "scout"=>new(ShotShape.Lance,light,36,1.48,.174),
                "awp"=>new(ShotShape.Lance,light,63,2.52,.244),
                "kite"=>new(ShotShape.Ring,light,41,1.42,.156),
                "orion"=>new(ShotShape.Fork,light,51,2.23,.23),
                "m249"=>new(ShotShape.Fork,light,32,1.2,.111),
                "cyclone"=>new(ShotShape.Arc,light,46,1.43,.082),
                "comet"=>new(ShotShape.Orb,light,61,3,.29),
                "aurora"=>new(ShotShape.Heat,light,29,4,.28),
                "moss"=>new(ShotShape.Fluid,light,24,2.3,.15),
                "phase"=>new(ShotShape.Lance,light,64,3.54,.275),
                "salvo"=>new(ShotShape.Rocket,light,73,4,.21),
                "icebreaker"=>new(ShotShape.Rocket,light,88,6,.24),
                "knife"=>new(ShotShape.Edge,light,0,0,0),
                _=>throw new ArgumentOutOfRangeException(nameof(gun))
            };
        }
        return gun.Id switch
        {
            "glock"=>new(ShotShape.Round,0xFFC660,26,.48,.089,1),
            "usp"=>new(ShotShape.Quiet,0xF5C985,11,.32,.074,1),
            "deagle"=>new(ShotShape.Round,0xFFA936,54,.96,.157,2),
            "arc"=>new(ShotShape.Arc,0x63DFF6,31,1,.125),
            "m3"=>new(ShotShape.Buck,0xFF933C,74,.66,.146,4),
            "xm1014"=>new(ShotShape.Buck,0xFFB046,51,.59,.133,4),
            "mp5"=>new(ShotShape.Round,0xFFB75A,28,.54,.092,1),
            "ump45"=>new(ShotShape.Round,0xFFAA49,39,.63,.124,1),
            "tmp"=>new(ShotShape.Quiet,0xFFE593,14,.36,.078,1),
            "vesper"=>new(ShotShape.Chain,0xFFE780,24,.41,.097,1),
            "galil"=>new(ShotShape.Round,0xFFCC68,36,.72,.125,2),
            "ak47"=>new(ShotShape.Round,0xFF842F,55,.88,.14,2),
            "m4a1"=>new(ShotShape.Quiet,0xFFE583,22,.58,.115,2),
            "aug"=>new(ShotShape.Round,0xFFD667,34,.68,.118,2),
            "scout"=>new(ShotShape.Round,0xFFE796,45,1.1,.17,3),
            "awp"=>new(ShotShape.Round,0xFFAD49,89,1.5,.204,3),
            "kite"=>new(ShotShape.Needle,0xFFB430,45,1.36,.129),
            "orion"=>new(ShotShape.Lance,0xC399FF,59,1.85,.222),
            "m249"=>new(ShotShape.Chain,0xFFAA40,53,.81,.128,3),
            "cyclone"=>new(ShotShape.Chain,0xFF9731,85,1.12,.112,3),
            "comet"=>new(ShotShape.Orb,0xC395FF,60,3,.29),
            "aurora"=>new(ShotShape.Heat,0xFF7C26,33,4,.28),
            "moss"=>new(ShotShape.Fluid,0xACF629,25,2.3,.15),
            "phase"=>new(ShotShape.Lance,0x53DDFF,61,3.54,.269),
            "salvo"=>new(ShotShape.Rocket,0xFFB038,76,4.8,.21),
            "icebreaker"=>new(ShotShape.Rocket,0xFF8733,87,6,.24),
            "knife"=>new(ShotShape.Edge,0xFF8A41,0,0,0),
            _=>throw new ArgumentOutOfRangeException(nameof(gun))
        };
    }

    internal static double RecoilTime(WeaponSpec gun)=>gun.Id switch
    {
        "knife"=>.37,"m3"=>.52,"awp" or "scout"=>.45,"cyclone"=>.073,"m249"=>.116,
        "deagle"=>.219,"xm1014"=>.205,"phase" or "comet"=>.29,"salvo"=>.38,"aurora"=>.105,
        _=>Math.Clamp(gun.Interval*1.08,.085,.157)
    };
    internal static bool Visible(WeaponSpec gun,double age)=>age>=0&&age<Math.Min(.068,gun.Interval*.64);

    // A direct round travels until first contact, including beyond its effective
    // distance. The safety bound lies outside either playable map. Keep special
    // projectiles, jets and melee on their own travel / lifetime rules.
    internal static bool Direct(WeaponSpec gun)=>gun.Shape is not ("rocket" or "pulse" or "acid" or "flare" or "knife");
    internal static double Reach(WeaponSpec gun)=>Direct(gun)?FlightRules.WeaponRange:gun.Range;
    // Intentional fire is shorter than physical travel. Beyond the useful
    // pattern a missed pellet can still hit a real target behind the first.
    internal static double Engage(WeaponSpec gun)=>Math.Min(Reach(gun),gun.Shape switch
    {
        "shotgun"=>36*(gun.Id=="xm1014"?14:12),
        "smg"=>36*(gun.Id=="ump45"?31:24),
        "pistol"=>36*(gun.Id=="deagle"?45:27),
        "rotor"=>36*41,
        "rifle" or "machinegun"=>36*62,
        _=>gun.Range
    });
    internal static double Falloff(double distance,double near,double far,double minimum)=>
        1-(1-minimum)*Math.Clamp((distance-near)/(far-near),0,1);
    internal const int MountedFullMetres=40,MountedFloorMetres=160;
    internal const double MountedMinimum=.40;
    internal static double Mounted(double distance)=>Falloff(distance,36*MountedFullMetres,36*MountedFloorMetres,MountedMinimum);

    // One curve for host, guest and AI.
    internal static (double near,double far,double minimum) Decay(WeaponSpec gun)=>gun.Shape switch
        {
            "smg" when gun.Id=="ump45"=>(430,1420,.56),
            "smg"=>(340,1270,.42),
            "shotgun"=>(215,880,.33),
            "pistol" when gun.Id!="deagle"=>(595,1320,.65),
            "pistol"=>(900,2400,.62),
            "rifle" or "machinegun" or "rotor"=>(1620,5220,.38),
            "vapor"=>(2340,6480,.57),
            _=>(0,1,1)
        };
    internal static double Retained(WeaponSpec gun,double distance)
    {
        var (near,far,minimum)=Decay(gun);
        return Falloff(distance,near,far,minimum);
    }
}
