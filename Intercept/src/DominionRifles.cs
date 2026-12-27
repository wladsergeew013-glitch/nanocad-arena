namespace CadDustLab;

internal sealed partial class WeaponMesh
{
    private void StrutRifle()
    {
        Dock(44.6,25.17,2.38,2.37,4.7);
        Butt(9.72,true);
        Shell(9.34,23.14,-.27,2.36,2.58,Iron);
        Shell(10.27,19.37,-1.62,2.48,1.21,c);
        BoxMag(19.31,9.78,.81,Alloy);
        Shell(12.16,22.07,1.44,2.37,1.25,Seal);
        Shell(21.3,36.2,.09,2.41,2.28,c,tip:.83);
        Rib(16.46,33.38,2.54,.99,10,Plate);
        for(int s=-1;s<=1;s+=2)
        {
            Strut(P(21.52,1.79,2.3*s),P(35.69,1.52,1.95*s),X,.16,.34,Plate,level:1);
            Strut(P(22.42,-.19,2.41*s),P(35.21,-.19,2.02*s),X,.09,.92,Seal,level:1);
            for(int j=0;j<6;j++)
                Box(22.77+j*1.98,23.25+j*1.98,-.19,.18,.99,c,(2.43-.058*j)*s,level:2);
            Box(10.8,13.3,2.44,.37,.89,Plate,s*1.63,level:1);
        }
        Window(12.54,18.22,.19,-2.36,Copper);
        Tube(35.67,43.21,1.04,Iron);
        Post(36.82,3.54,Copper);
        Muzzle(41.55,44.6,1.37);
    }
    private void Ember()
    {
        Dock(43.27,26.83,2.41,2.14,4.58);
        const int wood=0x9E5533,amber=0xDD8351;
        Butt(11.9,rise:-.67,tone:wood);
        Shell(10.9,22.36,-.45,2.06,2.37,Seal);
        Tube(10.8,21.14,1.86,Iron,z:.97);
        Catch(18.47,.36,1,1.89,.83);
        Window(13,17.34,-.02,-1.98,Alloy);
        // Curved stamped magazine and two inset ribs.
        V Mag(double t)=>P(19.04+t*t*4.48,-1.74-10.87*t);
        for(int j=0;j<4;j++)
        {
            double a=j*.25,b=a+.256;
            Strut(Mag(a),Mag(b),X,1.33,2.15,Iron);
            for(int s=-1;s<=1;s+=2)
            {
                V q=X*(1.34*s)+Y*.52;
                Strut(Mag(a)+q,Mag(b)+q,X,.09,.39,Alloy,level:1);
            }
        }
        Strut(Mag(.93),Mag(1.05),X,1.49,2.31,Seal);
        Tube(21.67,41.91,1.05,Iron,z:.08);
        Tube(20.76,33.74,.94,Seal,z:1.75);
        Strut(P(32.76,1.75),P(35.15,.08),X,.87,.83,Alloy);
        Shell(21.78,31.3,-.67,2.23,1.81,c,tip:.86);
        Shell(22.63,29.24,1.69,1.7,1.27,wood,tip:.95);
        Box(22.92,29.03,2.87,.76,.14,amber,level:1);
        for(int s=-1;s<=1;s+=2)
        {
            Box(22.14,31.1,-.38,.16,.47,amber,s*2.08,tip:.82,level:1);
            Strut(P(21.63,2.18,s*1.21),P(21.28,3.48,s*.89),X,.43,.45,Iron);
        }
        Post(39.16,3.47);
        Muzzle(40.44,43.27,1.36,true);
    }
    private void Delta()
    {
        Dock(48.5,26.38,2.15,2.47,5.25);
        Butt(11.04,tone:c);
        Shell(10.12,23.61,-.3,2.26,2.31,c);
        BoxMag(19.67,8.52,-.72,Iron);
        Window(13.16,18.03,.12,-2.21,Plate);
        Tube(20.5,35.63,2.36,Iron,tip:.84);
        Rib(21.12,35.28,2.26,1.07,10);
        for(int s=-1;s<=1;s+=2)
        {
            Box(21.92,34.41,.03,.37,.89,c,s*2.18,level:1);
            for(int j=0;j<6;j++)
                Disc(23+j*1.96,.14,2.53*s,s*.08,.61,Black,level:2);
            Strut(P(21.71,2.21,s*1.11),P(20.14,3.94,s*.76),X,.57,.67,Seal);
        }
        Strut(P(11.99,1.91),P(13.26,4.21),X,1.14,.86,Seal);
        Shell(12.05,21.15,4.23,1.19,.61,Alloy);
        Box(13.05,20.56,4.76,.58,.21,Black,level:1);
        Post(35.31,4.04);
        Tube(34.85,38.65,1.05,Plate);
        Tube(37.25,48.5,1.81,Seal);
        Tube(38.18,39.14,1.95,c,level:1);
        Tube(46.43,47.02,1.91,Iron,level:1);
        Tube(48.5,48.62,1.14,Black,level:1);
    }
    private void Ilos()
    {
        Dock(41.12,24.3,2.94,2.88,5.46);
        // Bullpup with a pressure-molded heel and an integral optic bridge.
        Shell(1.46,11.24,-1.12,2.69,3.73,c,tip:.83,mount:Stock.Shoulder);
        Box(1.15,2.08,-1.47,2.7,4.12,Black,mount:Stock.Shoulder);
        BoxMag(8.67,9.18,1.47,Iron);
        Shell(11.1,26.64,-.34,2.66,2.63,c);
        Window(6.31,12.67,-.34,-2.56,Seal);
        Strut(P(12.44,-6.76),P(18.54,-6.75),X,1.53,.81,c);
        Strut(P(18.02,-6.82),P(20.87,-1.77),X,1.33,1.11,c,.87);
        Strut(P(22.54,-1.22),P(24.26,-5.88),X,1.19,1.41,Seal,.93);
        Tube(25.46,39,1.21,Alloy);
        Tube(27.1,31.76,1.64,Iron);
        Muzzle(37.37,41.12,1.38,true);
        Strut(P(14.03,1.18),P(16.01,4.31),X,1.64,1.13,c,mount:Stock.FactorySight);
        Strut(P(24.82,1.42),P(21.63,4.46),X,1.54,1.31,c,mount:Stock.FactorySight);
        Tube(12.77,25.46,1.41,Seal,z:5.27,mount:Stock.FactorySight);
        Tube(12.86,16.3,1.71,Alloy,z:5.27,mount:Stock.FactorySight);
        Tube(12.7,12.88,1.37,Black,z:5.27,level:1,mount:Stock.FactorySight);
        Tube(12.58,12.74,.91,0x236586,z:5.27,level:1,mount:Stock.FactorySight);
        Tube(12.55,12.57,.35,Lamp,z:5.53,x:-.24,level:2,mount:Stock.FactorySight);
        Tube(22.6,25.55,1.79,c,z:5.27,mount:Stock.FactorySight);
        Catch(19.33,1.45,-1,2.32);
    }
    private void Kite()
    {
        Dock(46.33,25.67,3.42,3.41,5.67);
        Butt(10.81,true);
        Shell(10.18,19.88,-1.07,2.61,2.61,Iron);
        BoxMag(18.96,9.43,1,Seal,2.51);
        Shell(16.25,32.27,-.67,3.11,2.87,Seal);
        Shell(14.63,34.78,1.38,3.35,1.9,c,tip:.76);
        for(int s=-1;s<=1;s+=2)
        {
            Strut(P(13.12,1.48,s*2.75),P(19.75,4.47,s*1.54),X,.81,.82,c);
            Strut(P(19.61,4.48,s*1.56),P(29.72,2.67,s*1.13),X,.85,.67,Frost,.74,1);
            Box(18.28,29.63,-.71,.19,1.07,Iron,s*3.13,level:1);
            for(int j=0;j<4;j++)Box(19.04+2.55*j,20.28+2.55*j,-.74,.22,.71,Brass,s*3.17,level:2);
        }
        Shell(12,21,2.31,1.38,1.11,Black,drive:Mechanism.Bolt);
        Rib(21.19,31.37,3.31,.86,5,Iron);
        Tube(31.3,43.42,1.51,Alloy);
        Tube(32.43,36.7,2.07,Seal);
        Shell(40.45,46.33,0,2.31,1.95,c);
        Ports(41.12,45.83,.07,2.21,3,1.21);
        Tube(46.32,46.43,1.13,Black,level:1);
        Post(36.47,3.67,Lamp);
    }
}
