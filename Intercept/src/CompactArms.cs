namespace CadDustLab;

internal sealed partial class WeaponMesh
{
    private void Ram()
    {
        Dock(44.32,25.3,4.35,2.4,4.73);
        Butt(11,rise:-.66,tone:0x85543E);
        Shell(9,21.88,-.51,2.19,2.54,Iron);
        Shell(9.68,19,-1.7,2.24,1.12,c);
        Tube(12.44,42.22,1.62,Alloy);
        Tube(20.1,39.12,1.18,Iron,z:-2.48);
        Tube(38.33,39.37,1.41,Seal,z:-2.48,level:1);
        // Pump, carrier and colored locking ring travel on the same axis.
        Shell(22.03,31.54,-2.36,2.22,1.99,c,drive:Mechanism.Pump);
        for(int i=0;i<6;i++)Shell(22.58+i*1.41,23.05+i*1.41,-2.39,2.41,2.06,
            i==5?Copper:Seal,level:1,drive:Mechanism.Pump);
        Shell(36.72,38.04,-.96,1.94,2.89,Seal);
        Rib(10.47,20.36,2.22,.81,4);
        Window(12.61,18.48,.06,-2.16,Brass);
        for(int i=0;i<4;i++)
        {
            double at=10.72+2.42*i;
            Strut(P(at,-2.77,-2.65),P(at,1.16,-2.65),Y,.81,.81,0xBB5033,level:1,sides:10);
            Strut(P(at,.93,-2.65),P(at,1.78,-2.65),Y,.86,.86,Brass,level:1,sides:10);
        }
        Post(41.55,3.21,0xFF7546);
        Muzzle(41.14,44.32,1.84,true);
    }
    private void Gate()
    {
        Dock(37.09,26.24,3.94,3.7,5.6);
        Butt(10.51,true);
        Shell(8.7,23.47,-.78,3.22,3.67,c);
        Box(11.9,22.72,2.92,2.42,.47,Seal);
        Window(11.36,18.75,.41,-3.15,Plate);Catch(17.16,-1.43,-1,3.18);
        Disc(18.9,-5.27,-4.25,8.5,4.82,Seal,level:0);
        for(int s=-1;s<=1;s+=2)
        {
            Disc(18.9,-5.27,s*4.22,s*.51,4.02,c);
            Disc(18.9,-5.27,s*4.73,s*.26,3.08,Iron);
            Disc(18.9,-5.27,s*5,s*.16,1.13,Brass,level:2);
            for(int j=0;j<6;j++)
            {
                double a=j*Math.Tau/6;
                Disc(18.9+Math.Cos(a)*2.27,-5.27+Math.Sin(a)*2.27,s*5,s*.11,.48,Seal,level:2);
            }
        }
        Shell(22.81,31.26,-.46,3.03,3.4,Seal,tip:.85);
        Tube(23.62,34.41,2.22,Plate);
        Shell(24.66,30.36,-2.1,3.28,1.66,trim);
        Rib(12.22,24.56,3.57,1.69,9,Plate);
        for(int s=-1;s<=1;s+=2)
        {
            Box(10.38,12.37,3.29,.49,1.11,Alloy,s*1.33);
            Box(10.3,10.43,3.78,.41,.25,Lamp,s*1.33,level:2);
        }
        Muzzle(31.87,37.09,2.45,true);
        Post(31,4.16,Lamp);
    }

    private void Swift()
    {
        Dock(33.54,22.36,3.18,2.34,4.63);
        Butt(10.43,true);
        Tube(8.4,24,1.9,Iron);
        Shell(9.33,20.62,-1.46,2.17,1.54,c,tip:.91);
        BoxMag(18.14,9.58,2.96,Alloy,1.48);
        Tube(20.17,28.53,2.06,Seal);
        Shell(21.3,27.59,-1.26,2.35,1.85,c,tip:.84);
        Ports(21.74,27.34,-.67,2.16,4,.63);
        Rib(10.41,17.41,2.04,1.23,5);
        Tube(11.24,12.16,1.11,Seal,z:3.47);
        Tube(11.18,11.24,.72,Plate,z:3.47,level:1);
        Tube(11.08,11.19,.55,Black,z:3.47,level:1);
        Catch(18.43,.57,-1,1.88);
        Tube(27.29,31.7,1.13,Plate);
        Post(28.43,3.37,Copper);
        Muzzle(30.17,33.54,1.47);
    }
    private void SwiftHeavy()
    {
        Dock(34.56,23.68,3.55,2.58,4.9);
        Butt(9.84,true);
        Shell(8.63,23.21,-.19,2.41,2.73,c);
        Shell(11.27,24.78,2.04,2.67,.88,Seal);
        BoxMag(18.64,10.62,-.3,Seal,1.99);
        Window(10.21,17.69,.13,-2.39,Plate);
        for(int i=0;i<3;i++)Box(11.01+i*1.52,11.47+i*1.52,2.87,2.74,.34,trim,level:1);
        Shell(20.94,28.94,-.09,2.68,2.61,Iron,tip:.93);
        for(int i=0;i<3;i++)Shell(22.31+i*2.15,23.26+i*2.15,-.4,2.85,3.06,
            i==2?trim:Seal,level:1);
        Tube(27.43,34.52,1.39,Plate);
        Shell(29.88,34.56,.04,2.1,1.88,Black);
        Ports(30.31,34.33,0,2.13,3,.94,Alloy);
        Tube(34.52,34.61,.91,Iron,level:1);
        for(int s=-1;s<=1;s+=2)
            Strut(P(18,2.43,s*1.78),P(21.18,4.24,s*1.04),X,.49,.61,Alloy,level:1);
    }
    private void Wren()
    {
        // Collapsible rear bar and an integral shroud around the short action.
        Dock(35.81,19.7,2.49,2.13,4.28);
        Shell(8.86,21.87,-.11,2.04,2.45,c,tip:.81);
        Box(9.54,20.19,.71,2.19,.86,Seal);
        Shell(11.42,19.82,1.63,1.74,.81,Alloy);
        Box(12.16,17.71,2.41,1.07,.21,trim,level:1);
        Box(6.78,15.46,-1.04,2.19,.37,Plate);
        Box(6.78,8.15,-2.57,1.23,1.81,Black);
        BoxMag(12.88,10.16,-2.92,Seal,1.68);
        Window(14.55,19.21,.56,-2.18,Alloy);
        Strut(P(19.6,-1.78),P(21.47,-5.53),X,1.06,1.14,Iron,.73);
        Tube(21.13,35.81,1.49,Black);
        Tube(21.78,24.66,1.66,Alloy);
        Tube(24.75,33.53,1.61,Iron);
        Tube(32.4,33,1.66,trim,level:1);
        Tube(35.79,35.83,.87,Iron,level:1);
        Post(20.93,2.96,Lamp);
    }
    private void Vesper()
    {
        // Longitudinal top-feed cassette with visible brass in its rear slot.
        Dock(32.69,23.38,3.48,2.93,5.15);
        Shell(5.2,17.99,-1.06,2.58,2.9,c);
        Shell(6.42,10.63,-3.16,2.16,3.8,Seal,tip:.69);
        Strut(P(9.8,-6.76),P(23.88,-2.05),X,1.36,.74,Iron);
        Shell(15.79,28.42,-.8,2.63,2.39,Iron);
        Shell(20.12,28.82,-2.71,2.37,1.06,c);
        Shell(8.4,25.5,1.56,2.92,1.62,Black);
        Shell(8.84,25.12,2.41,2.53,1.16,0xCAF2EB,tip:.87);
        Box(10.19,22.5,3.56,1.87,.17,Seal,level:1);
        for(int j=0;j<8;j++)
        {
            double at=10.67+1.43*j;
            Disc(at,3.72,-1.54,3.1,.42,j==7?Copper:Brass,level:2);
        }
        Box(9.08,10.18,3.62,1.3,.19,c,level:1);
        Strut(P(17.5,1.33,-2.6),P(19.25,4.27,-1.78),X,.59,.63,c,level:1);
        Tube(26.9,32.69,1.23,Seal);
        Tube(28,30.4,1.54,Plate);
        Post(27.91,3.62,0xD7FEFD);
    }
}
