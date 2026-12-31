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
        int first=pieces.Count;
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
        FeedPoint=Mag(1.03);FeedWidth=1.86;MagazineParts(first,Mag(0));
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
        // A continuous upper with a vented heat jacket and a dark bolt channel.
        // The rail belongs to the receiver when the factory optic is removed.
        Shell(23.48,33.65,-.04,2.38,2.02,Iron,tip:.81);
        Tube(32.86,37.51,1.21,Alloy);
        Tube(34.15,35.17,1.45,Seal,level:1);
        Tube(35.17,35.52,1.42,Copper,level:2);
        Muzzle(37.37,41.12,1.38,true);
        Shell(9.8,24.76,2.21,2.17,.54,Seal);
        Shell(24.76,34.83,2.2,2.14,.55,Seal,tip:.77);
        Box(11.02,33.47,2.78,1.25,.13,Alloy,level:1);
        for(int s=-1;s<=1;s+=2)
        {
            Shell(11.85,22.26,-.37,.24,1.53,Iron,2.64*s);
            Shell(12.53,21.8,-.4,.28,1.22,c,2.71*s,level:1);
            Box(13.08,17.92,.17,.12,.17,Frost,2.98*s,level:2);
            Box(13.08,14.46,-.46,.1,.33,trim,2.98*s,level:2);
            Shell(21.86,25.14,-.27,.25,1.58,Seal,2.66*s,tip:.83);
            Disc(23.23,-.2,2.83*s,.17*s,.66,Alloy);
            Disc(23.23,-.2,3*s,.11*s,.38,Black,level:2);
            Shell(25.33,32.85,.02,.36,1.32,c,2.02*s,tip:.86);
            for(int j=0;j<4;j++)
            {
                double d=26.42+1.46*j;
                Strut(P(d,-.7,2.38*s),P(d+.41,.74,2.38*s),X,.09,.38,Seal,1,1);
            }
            Box(11.17,17.31,2.46,.14,.12,Plate,s*1.95,level:1);
        }
        Window(14.03,20.87,1.21,-2.62,Alloy);
        Catch(19.33,1.31,-1,2.56,.63);
        IlosOptic();
    }
    private void IlosOptic()
    {
        const Stock scope=Stock.FactorySight;
        const double axis=IlosAxis;
        // A low 3x prism on the continuous rail, with a single integral saddle.
        Shell(14.55,25.24,2.95,1.58,.33,Iron,mount:scope);
        Shell(15.68,24.38,3.55,1.24,.66,Seal,mount:scope);
        Shell(15.01,17.04,axis,1.47,1.37,Seal,mount:scope);
        Shell(17.04,17.55,axis,1.48,1.38,Copper,mount:scope);
        Shell(17.55,23.51,axis,1.45,1.34,c,tip:.88,mount:scope);
        Shell(23.51,24.64,axis,1.28,1.19,Iron,mount:scope);
        Tube(24.64,24.72,.92,0x296979,z:axis,mount:scope);
        Tube(14.84,15.01,1.23,Black,z:axis,mount:scope);
        Tube(14.76,14.84,1.07,Alloy,z:axis,mount:scope);
        Tube(14.68,14.76,.94,0x173A57,z:axis,mount:scope);
        Tube(14.62,14.68,.74,0x105875,z:axis,mount:scope);
        Tube(14.56,14.62,.54,0x123757,z:axis,level:1,mount:scope);
        Tube(14.5,14.56,.16,0x8EEBEE,z:axis+.34,x:-.41,level:2,mount:scope);
        Tube(14.5,14.56,.08,Frost,z:axis+.24,x:-.14,level:2,mount:scope);
        Box(18.64,21.04,axis+1.32,.68,.11,Iron,level:1,mount:scope);
        for(int s=-1;s<=1;s+=2)
        {
            Shell(18.08,22.58,axis-.08,.13,.52,Iron,1.38*s,tip:.74,level:1,mount:scope);
            for(int j=0;j<3;j++)
            {
                double d=18.41+.84*j;
                Box(d,d+.41,axis,.08,.23,j==0?Copper:Plate,1.5*s,level:2,mount:scope);
            }
            Strut(P(16.73,3.32,s*1.22),P(16.73,3.32,s*1.57),Y,.32,.32,Plate,1,2,scope,sides:10);
            Strut(P(23.01,3.32,s*1.22),P(23.01,3.32,s*1.57),Y,.32,.32,Plate,1,2,scope,sides:10);
        }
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
