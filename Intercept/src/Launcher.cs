namespace CadDustLab;

internal sealed partial class WeaponMesh
{
    internal static readonly WeaponSpec Icebreaker=new("icebreaker","ICEBREAKER",5,0,1,145,.65,0,"rocket",0xFFA14E,1,2250);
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
