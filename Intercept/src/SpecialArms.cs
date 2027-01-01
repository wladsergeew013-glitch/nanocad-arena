namespace CadDustLab;

internal sealed partial class WeaponMesh
{
    private void Weld()
    {
        Dock(49.02,27.88,3.8,4.14,6.37);
        Butt(11.04,tone:Seal);
        Shell(9.92,27.8,-.52,3.16,3.47,Iron);
        Shell(10.21,24.68,2.52,3.41,1.22,c);
        Box(10.83,13.47,3.77,2.91,.56,Alloy);
        Box(23.12,26.06,2.51,3.36,.71,Seal);
        // Ammunition belt curves from the pannier into the feed cover.
        Shell(14.09,24.01,-6.41,4.64,4.73,c,x:-1.71);
        Shell(13.71,24.16,-3.3,4.82,.81,Black,x:-1.74,level:1);
        Shell(14.46,23.41,-6.69,.2,2.3,Seal,x:-6.27,level:1);
        Box(15.09,22.03,-6.71,.14,.53,Brass,x:-6.51,level:2);
        for(int i=0;i<6;i++)
        {
            double q=i*Math.PI*.119;
            double x=-3.52-Math.Sin(q)*3.42,h=-2.46+Math.Cos(q)*3.89;
            Tube(15.12,20.47,.56,Brass,h,x,drive:Mechanism.Bolt);
            Tube(16.42,17.4,.63,Seal,h,x,level:1,drive:Mechanism.Bolt);
            Tube(20.24,21.21,.53,Copper,h,x,tip:.13,level:1,drive:Mechanism.Bolt);
        }
        Rib(13.8,22.35,3.72,1.11,4);
        Shell(25.44,36.16,-.54,3.04,3.07,c,tip:.83);
        Ports(25.98,35.81,0,2.75,5,1.13);
        Tube(29.33,46.6,1.41,Seal);
        Tube(35.39,42.66,1.19,Alloy,-2.16);
        Shell(40.91,42.19,-.71,1.98,2.79,Iron);
        Post(41.55,4.23,Brass);
        Muzzle(45.33,49.02,1.82,true);
        Strut(P(30.17,1.77,1.59),P(29.89,5,3.03),X,.69,.8,Iron,mount:Stock.Shoulder);
        Strut(P(29.89,5,3.03),P(24.05,5,3.03),X,.86,.83,Seal,mount:Stock.Shoulder,sides:10);
    }

    private void Comet()
    {
        Dock(44.83,26.3,4.15,5.23,7.26);
        Butt(12.53,tone:c);
        Tube(9.4,29.3,4.23,Iron);
        Tube(10.81,13.97,4.68,c);
        Tube(14.46,15.04,4.69,Frost);
        // Triple plasma cartridges and a hinged, armored breech.
        for(int j=0;j<3;j++)
        {
            double a=Math.Tau*j/3;
            V outwards=new(Math.Sin(a),0,Math.Cos(a));
            V p=outwards*4.3;
            Strut(P(14.78)+p,P(25.33)+p,outwards,1.83,1.83,Seal,drive:Mechanism.Cell,sides:10);
            Strut(P(16.68)+p,P(23.77)+p,outwards,1.97,1.97,c,drive:Mechanism.Cell,sides:10);
            Strut(P(17.37)+p*1.41,P(23.23)+p*1.41,outwards,.23,.69,Frost,.79,1,drive:Mechanism.Cell);
            Strut(P(13.29)+p,P(15)+p,outwards,1.53,1.53,Alloy,level:1,sides:10);
            Strut(P(13.11)+p,P(13.31)+p,outwards,.99,.99,c,level:2,sides:10);
        }
        Tube(25.31,29.67,4.87,Seal);
        Tube(29.7,30.93,4.92,Plate);
        Tube(30.87,42.45,3.39,0x684CB8,tip:.79);
        for(int j=0;j<3;j++)
        {
            double d=32.24+j*3.65;
            Tube(d,d+.84,4.42-.26*j,Iron);
            Tube(d+.83,d+1.23,4.44-.26*j,0xE2B8FF,level:1);
        }
        Tube(41.18,44.83,3.13,Seal,tip:1.41);
        Tube(44.5,44.82,4.37,c,level:1);
        Tube(44.8,44.91,3.16,Black,level:1);
        Tube(44.9,45.01,1.96,0xF9D8FF,level:1,drive:Mechanism.Jet);
    }
    private void Moss()
    {
        Dock(40.5,27.1,3.11,5.12,6.86);
        Butt(12.7,true);
        Shell(10.49,26.15,-.5,3.47,3.26,Iron);
        Shell(11.68,15.54,2.5,2.07,1.47,Seal);
        for(int j=0;j<3;j++)Box(11.76+j*.96,12.41+j*.96,3.94,1.69,.18,c,level:1);
        // Twin chemical cylinders feed a suspended compression chamber.
        for(int s=-1;s<=1;s+=2)
        {
            double x=s*3.86;
            void Tank(double a,double b,double r,int ink,int detail=0)
                =>Strut(P(20.35,a,x),P(20.35,b,x),X,r,r,ink,level:detail,sides:10);
            Tank(-5.4,5.38,2.12,Seal);
            Tank(-5.84,-4.14,2.34,Alloy,1);
            Tank(-3.85,3.78,2.16,c);
            Tank(2.84,4.82,2.33,Alloy,1);
            Tank(4.79,5.65,1.56,Black,1);
            Tank(5.58,5.92,.98,c,2);
            for(int j=0;j<4;j++)Tank(-2.78+j*1.29,-2.49+j*1.29,2.22,0x3D5A37,2);
            Strut(P(20.41,5.06,x),P(26.56,4.63,x*.73),X,.76,.76,Iron,level:1,sides:10);
            Strut(P(26.4,4.71,x*.74),P(28.84,.85,x*.46),X,.72,.72,Alloy,level:1,sides:10);
        }
        Tube(24.61,35.76,3.14,Seal,tip:.61);
        Tube(26.12,32.43,2.94,0x789F41,tip:.79);
        for(int j=0;j<3;j++)Tube(26.22+j*2.21,27.33+j*2.21,3.19-.24*j,Iron);
        Tube(33.44,38.94,2.21,Alloy,tip:.56);
        Tube(37.19,39.27,2.04,Seal);
        Tube(39.15,40.5,1.78,c,tip:.87,drive:Mechanism.Jet);
        Tube(40.49,40.61,.91,Black,level:1,drive:Mechanism.Jet);
    }
    private void Phase()
    {
        Dock(47.12,24.44,4.73,3.57,6.21);
        Butt(10.53,true);
        Shell(8.63,23.74,0,3.11,4.02,Iron);
        Shell(13.31,17.14,0,3.49,4.39,Seal);
        Shell(16.54,17.8,0,3.61,4.54,c,level:1);
        for(int i=-1;i<=1;i++)
        {
            double h=i*3.32;
            Shell(22.91,46.16,h,2.55,1.14,Seal,tip:.78);
            Shell(24.68,45.71,h+.63,2.77,.57,Plate,tip:.81);
            Shell(26.53,47.12,h,1.34,.66,c,tip:.94,drive:Mechanism.Jet);
            for(int s=-1;s<=1;s+=2)
            {
                Strut(P(25.44,h-.28,2.52*s),P(45.69,h-.28,2*s),X,.21,.33,c,level:1);
                Box(12.27,18.86,h,.19,.54,c,s*3.32,level:1);
            }
        }
        for(int s=-1;s<=1;s+=2)
        {
            Strut(P(19.08,4.13,s*2.14),P(35,4.21,s*2.68),X,.63,.79,Iron,.45,sides:8);
            Box(19.44,28.22,4.91,.29,.12,c,x:2.33*s,level:1);
        }
        Disc(20.31,0,-2.79,-1.34,2.66,Seal);
        Disc(20.31,0,-4.08,-.32,2.04,c);
        Disc(20.31,0,-4.42,-.19,1.19,Iron,level:1);
        Disc(20.31,0,-4.63,-.09,.58,Frost,level:2);
        Rib(9.51,16,4.16,1.62,4,Alloy);
    }
}
