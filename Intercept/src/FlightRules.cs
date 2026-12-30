namespace CadDustLab;

internal static class FlightRules
{
    // One world metre is 36 model units. The longest slant range across
    // either playable map is under 405 m, including the vertical separation.
    internal const double WeaponRange=420*36;
    // Keep a well-defined horizontal axis while looking straight down
    // from the maximum altitude. The residual offset is below two units.
    internal const double PitchLimit=Math.PI/2-.001;
    internal const int AirDefence=90*36;
    internal const double Deck=64.03,Service=Deck+5*36,Departure=Deck+12*36,Ceiling=Deck+50*36;
    internal static double AntiAir(int unit)=>unit==3?WeaponRange:AirDefence;
    internal static double Primary(int unit)=>unit is 1 or 3?WeaponRange:1640;
}
