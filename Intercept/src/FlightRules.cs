namespace CadDustLab;

internal static class FlightRules
{
    // One world metre is 36 model units. The longest slant range across
    // either playable map is under 405 m, including the vertical separation.
    internal const double WeaponRange=420*36;
    internal const int AirDefence=90*36;
    internal const double Deck=64.03,Ceiling=Deck+50*36;
    internal static double AntiAir(int unit)=>unit==3?WeaponRange:AirDefence;
    internal static double Primary(int unit)=>unit==3?WeaponRange:1640;
}
