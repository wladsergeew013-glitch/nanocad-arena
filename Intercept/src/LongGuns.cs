namespace CadDustLab;

internal sealed partial class WeaponMesh
{
    private void Glass(double d,double z,double r,bool hood,int lens)
    {
        for(int j=0;j<2;j++)
        {
            double at=d+2.42+j*7.26;
            Shell(at,at+1.53,(z+1.52)*.5,1.08,(z-1.42)*.5,Seal);
            Tube(at,at+1.17,r*.93,c,z,level:1);
        }
        Tube(d,d+13.41,r*.79,Alloy,z);
        Tube(d-1.44,d+2.16,r,Seal,z);
        Tube(d-1.73,d-1.38,r*.91,Plate,z,level:1);
        Tube(d-1.86,d-1.72,r*.78,Black,z,level:1);
        Tube(d-1.91,d-1.85,r*.63,lens,z,level:1);
        Tube(d-1.95,d-1.9,r*.45,0x184466,z-.09,x:r*.09,level:2);
        Tube(d-1.99,d-1.94,r*.19,Frost,z+r*.17,x:-r*.25,level:2);
        Disc(d+6.57,z,-r*.51,-r*.69,r*.55,Iron,level:1);
        Disc(d+6.57,z,-r*1.14,-.27,r*.41,trim,level:1);
        Tube(d+11.31,d+14.28,r*.83,Seal,z,tip:1.41);
        Tube(d+14.19,d+15.19,r*1.21,c,z);
        if(hood)Tube(d+15.05,d+18.28,r*1.22,Iron,z);
        Strut(P(d+5.88,z+.41),P(d+5.88,z+1.12*r),X,.85,.85,Seal,level:1,sides:10);
    }

    private void SpanLight()
    {
        Dock(50.42,25.13,2.1,2.11,5.51);
        Butt(11.71,true);
        Tube(9.43,29.24,1.78,Iron);
        Shell(9.43,23.61,-1.49,2.33,1.49,c);
        BoxMag(18.34,6.91,-.44,Seal);
        Strut(P(18.92,-2.16),P(32,-.96),X,2.12,1.46,c,.67,sides:8);
        Window(12.54,17.56,.04,-1.57,Plate);
        Catch(12.93,.44,1,1.53,1.04);
        Glass(16.34,4.87,1.59,false,0x89E5F5);
        Tube(27.29,47.22,.91,Alloy);
        Tube(31.52,32.45,1.37,Seal);
        Tube(33.18,42.01,1.04,Iron,level:1);
        Muzzle(46.43,50.42,1.22,true);
    }
    private void SpanHeavy()
    {
        Dock(55.45,27.75,3.54,3.14,6.76);
        Butt(10.71,tone:c);
        Shell(5.41,12.33,1,2.15,1.67,Seal,mount:Stock.Shoulder);
        Shell(10.08,30.18,-.43,2.87,3.18,c);
        Shell(12.1,22.03,1.68,2.61,1.27,Seal);
        BoxMag(19.2,8.52,.83,Iron,2.73);
        Window(13.45,21.38,.26,-2.83,Alloy);
        Catch(11.61,.12,1,2.56,1.16);
        Glass(13.77,6.05,2.55,true,0x4FF0EB);
        Tube(28.94,51.57,1.71,Iron);
        Shell(27.83,36.78,-.5,3.06,2.76,c,tip:.8);
        Ports(28.46,35.88,-.43,2.85,4,1.04);
        for(int s=-1;s<=1;s+=2)
        {
            V pin=P(33.04,-1.63,s*2.7);
            Disc(33.04,-1.63,s*2.61,s*.63,1.16,Seal);
            Strut(pin,P(45.46,-3.22,s*2.28),X,.52,.52,Seal,.86);
            Strut(P(44.66,-3.12,s*2.29),P(46.92,-3.57,s*2.24),X,.82,.77,Alloy,level:1);
        }
        Shell(49.64,55.45,0,3.24,2.43,Seal);
        for(int i=0;i<3;i++)
        {
            double d=50.43+i*1.67;
            Box(d,d+.84,2.42,2.83,.07,Alloy,level:1);
            for(int s=-1;s<=1;s+=2)
                Box(d,d+.84,0,.06,1.26,Black,3.22*s,level:1);
        }
        Tube(55.42,55.64,1.41,Black,level:1);
    }
    private void Orion()
    {
        Dock(49.73,24.28,3.11,3.45,6.23);
        Butt(11.28,true);
        Shell(10,25,-.08,2.57,2.86,Seal);
        Disc(17.4,-2.33,-3.74,7.48,4.74,Iron,level:0);
        for(int s=-1;s<=1;s+=2)
        {
            Disc(17.4,-2.33,s*3.71,s*.46,4.32,c);
            Disc(17.4,-2.33,s*4.22,s*.28,1.54,Seal);
            for(int j=0;j<6;j++)
            {
                double a=(j+.5)*Math.PI/3;
                Disc(17.4+Math.Cos(a)*2.77,-2.33+Math.Sin(a)*2.77,s*4.17,s*.12,.91,Brass,level:2);
            }
            Strut(P(23.62,.24,s*2.33),P(39.64,.15,s*1.66),X,.83,2.44,c,.49,sides:8);
        }
        // Flat rangefinder with a square eyepiece distinguishes it from both Spans.
        Strut(P(15.11,2.11),P(16.31,5.28),X,1.13,2.17,Alloy);
        Shell(11.28,26.67,5.19,2.66,1.87,c,tip:.78);
        Shell(10.56,12.42,5.19,2.8,1.93,Iron);
        Shell(10.26,10.64,5.19,2.33,1.42,Black);
        Shell(10.14,10.32,5.19,1.88,.97,0x644997,level:1);
        Box(10.03,10.18,5.21,1.33,.16,signal,level:2);
        Tube(23.04,47.5,1.42,Plate);
        for(int j=0;j<5;j++)Tube(25.44+j*2.76,26.38+j*2.76,2.06,Iron,level:1);
        Shell(35.42,40.31,.1,2.85,1.98,Seal,tip:.74);
        Tube(45.77,49.73,1.75,Seal,tip:1.35);
        Tube(48.65,49.54,2.49,c,level:1);
        Tube(49.71,49.85,1.55,Black,level:1);
    }
}
