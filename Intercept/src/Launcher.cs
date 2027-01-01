namespace CadDustLab;

internal sealed partial class WeaponMesh
{
    internal const double RocketSpeed=1070,InterceptorSpeed=2304;
    // A lock can be acquired out to 90 m. Reserve enough flight distance
    // to intercept a boosted aircraft departing at that boundary.
    internal const double PursuitRange=AirLock*1.65,AirLock=FlightRules.AirDefence;
    internal static readonly WeaponSpec Icebreaker=new("icebreaker","ICEBREAKER",5,0,1,145,.65,0,"rocket",0xFFA14E,1,FlightRules.AirDefence);
    // A broad refillable pack with a triangular cassette and three
    // individual exhaust collars. The bridge and rear stops stay fixed.
    private void Salvo()
    {
        Dock(45.8,24.5,5.08,5.68,7.36,2.52);
        Shell(2,8.85,-.71,5.27,3.98,Seal,tip:1.04);
        Shell(8.7,27.8,-.52,5.77,4.27,0x405265);
        Shell(13.5,16.3,-.48,6.12,4.51,Alloy);
        Shell(19.2,25.17,-.47,6.24,4.69,c);
        Shell(25.15,27.36,-.47,6.2,4.68,Seal);
        foreach(var (x,z) in new[]{(0d,2.52),(-3d,-2.14),(3d,-2.14)})
        {
            double muzzle=x==0?45.8:43.6;
            Tube(7.46,muzzle-3.17,2.48,Iron,z,x);
            Tube(16.43,29.3,2.63,0x6C808D,z,x);
            Tube(25.17,27.65,2.68,Seal,z,x,level:1);
            Tube(32.17,muzzle-4.1,2.57,Plate,z,x,level:1);
            Tube(muzzle-4.1,muzzle-2.94,2.75,c,z,x);
            Tube(muzzle-2.94,muzzle-.26,2.78,Seal,z,x,tip:1.04);
            Tube(muzzle-.31,muzzle,2.9,Alloy,z,x,level:1);
            Tube(muzzle,muzzle+.04,2.3,Black,z,x,level:1);
            Tube(muzzle+.04,muzzle+.09,1.58,0x465059,z,x,level:2);
            Tube(1.71,8.09,2.54,Alloy,z,x);
            Tube(1.64,3.05,2.7,Iron,z,x);
            Tube(1.53,1.65,2.23,Black,z,x,level:2);
        }
        foreach(int s in new[]{-1,1})
        {
            Strut(P(30.52,-2.87,s*5.45),P(30.52,5.26,s*1.04),Y,1.52,.62,Seal);
            Box(16.3,24.85,.72,.26,1.16,Iron,x:s*6.19);
            for(int i=0;i<3;i++)
                Box(17.39+i*2.35,18.79+i*2.35,.72,.32,.61,Lamp,x:s*6.24,level:1,drive:Mechanism.Cell);
        }
        // Low open notch and a matching front post, clear above the shroud.
        Box(13.3,21,5.11,1.13,.37,Seal);
        Box(35.3,36,6.08,.22,1.03,Seal);
        Box(35.3,36,7.03,.22,.11,Brass,level:1);
        for(int s=-1;s<=1;s+=2)Box(14.1,15.7,6.13,.33,.79,Iron,x:s*.84);
        Strut(P(23.1,-4.18),P(22.18,-9.6),X,1.29,1.57,Seal,.89,0,Stock.Shoulder);
    }
    private void Launcher()
    {
        Dock(47.6,26,4.52,4.56,8);
        // Composite pressure tube with two insulated shoulders and a folded launch sight.
        Tube(1.84,5.6,6.12,Iron,tip:.81);
        Tube(5.5,35,4.68,0x597686);
        Tube(9,17.4,5.03,Seal);
        Tube(11.25,12.15,5.18,Brass,level:1);
        Tube(17.42,19.1,5.02,0x364856);
        Tube(19.15,20.72,5.12,c);
        Tube(21,21.58,4.84,Plate,level:1);
        Tube(31.3,32.8,5.04,Seal);
        Tube(32.83,33.36,5.05,c,level:1);
        Tube(34.84,39.4,5.01,Iron,tip:1.04);
        Tube(39.35,44.31,5.22,Alloy,tip:1.21);
        Tube(44.3,46.6,6.48,c);
        Tube(46.54,47.6,6.53,Seal);
        Tube(47.58,47.71,5.14,Black,level:1);
        Tube(47.7,47.77,3.8,Iron,level:1);
        Shell(21.3,30.81,1.3,1.16,1.63,Seal,x:-4.38);
        Box(21.61,30.45,2.77,.88,.25,Plate,x:-4.42,level:1);
        for(int i=0;i<5;i++)
        {
            double at=22.36+i*1.52;
            Strut(P(at,2.95,-5.24),P(at+.74,2.95,-3.59),Z,.14,.36,Iron,level:2);
            Box(at,at+.77,1.21,.11,.73,i==4?0xFF774A:Brass,x:-5.61,level:2);
        }
        Strut(P(18.5,1.3,-1.3),P(18.5,5.06,-6.32),Y,2.14,.86,Iron);
        Tube(16.8,25.9,1.97,Seal,z:5.5,x:-5.25);
        Tube(16.1,17.33,2.28,Alloy,z:5.5,x:-5.25);
        Tube(15.96,16.09,1.71,Black,z:5.5,x:-5.25,level:1);
        Tube(15.88,15.95,1.36,0x3B8590,z:5.5,x:-5.25,level:1);
        Tube(15.79,15.87,.76,Lamp,z:5.82,x:-5.64,level:2);
        Tube(23.29,24.39,2.13,Copper,z:5.5,x:-5.25,level:1);
        Shell(31.4,32.7,6,.86,1.65,Seal);
        Box(31.19,31.4,6.96,.28,.44,Brass,level:1);
        Strut(P(23.74,-3.72),P(23.19,-9.6),X,1.34,1.67,Seal,.85,0,Stock.Shoulder);
    }
}
