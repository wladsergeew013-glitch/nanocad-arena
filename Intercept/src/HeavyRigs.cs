namespace CadDustLab;

internal sealed partial class WeaponMesh
{
    // Grip anchors are authored with the weapon, not with a particular camera.
    internal V FrontGrip=>SideGrip?P(24.8,-.52,-14.7):P(19.32,8.52,-9.6);
    internal V FrontAxis=>SideGrip?new V(.91,.03,.41).Unit:X;
    internal V RearGrip=>SideGrip?P(11,-4.76,1.2):P(6.54,8.3,2.4);
    internal V RearAxis=>SideGrip?new V(0,.27,1).Unit:X;
    private void GripRod(V at,V axis,double half)
    {
        V B(double s)=>at+axis*s;
        Strut(B(-half),B(half),Y,1.12,1.12,Black,sides:10);
        for(int s=-1;s<=1;s+=2)
        {
            Strut(B(half*s),B((half+.55)*s),Y,1.54,1.54,Alloy,.88,sides:8);
            Strut(B((half-.37)*s),B(half*s),Y,1.26,1.26,Brass,level:1,sides:8);
            for(int j=0;j<4;j++)
            {
                double d=.36+j*.93;
                Strut(B(s*d),B(s*(d+.42)),Y,1.21,1.21,Seal,level:2,sides:8);
            }
        }
    }

    // The hand-held assembly is removed as a whole on a powered coupler.
    // These tags are set before parts are sorted by geometric detail.
    private void ManualGrip(int first)
    {
        for(int i=first;i<pieces.Count;i++)pieces[i]=pieces[i] with{Stock=Stock.Shoulder};
    }
    private void HipFrame()
    {
        int handles=pieces.Count;
        var g=FrontGrip;
        // Flat bridge and outriggers clear the spinning barrel cluster.
        GripRod(g,X,4.87);
        for(int s=-1;s<=1;s+=2)
        {
            V stay=P(19.32,8.52,s<0?-15.38:8.84);
            V outer=P(18.47,1.56,s<0?-11.44:7.13);
            Strut(outer,stay,Y,1.16,.83,Seal,.93,sides:8);
            Strut(outer+Z*.13,stay-Z*1.08,Y,.82,.96,Alloy,.8,1,sides:8);
            Strut(P(18.47,1.56,s*3.1),outer,Y,1.16,1.06,Iron,level:1);
            Disc(18.47,1.56,outer.X,1.03*s,1.28,Seal);
            Disc(18.47,1.56,outer.X+s,.13*s,.82,Brass,level:2);
            Disc(19.32,8.52,stay.X,s*.71,1.18,Plate,.9,2);
        }
        Strut(g+X*5.33,P(19.32,8.52,9.37),Y,1.63,.65,Seal,sides:8);
        Strut(g+X*5.49+Z*.67,P(19.32,9.19,9.11),Y,1.3,.14,Alloy,level:1);
        for(int j=0;j<4;j++)Box(19.1,19.65,9.34,.32,.073,j==0?Brass:Iron,1.46+1.23*j,level:2);
        Strut(P(19.41,7.88,7.66),P(16,3.98,3.13),Y,.71,.74,Alloy,.77,1);
        Strut(P(19.21,7.88,-1.47),P(15,4.27,3),Y,1.08,.96,Seal,1,1);
        Shell(11.45,17.4,4.5,3.36,1.78,Iron,x:3.22,tip:1.04);
        Shell(11.61,17.38,6.26,3.19,.47,Seal,x:3.22,tip:1.04,level:1);
        for(int i=0;i<4;i++)Box(12.02+i*1.14,12.69+i*1.14,6.83,2.14,.11,Alloy,x:3.22,level:2);
        // Right-hand trigger and clutch above the rear of the drive motor.
        GripRod(RearGrip,X,4.22);
        for(int s=-1;s<=1;s+=2)
        {
            V end=RearGrip+X*(4.67*s);
            Strut(end,P(11.62,2.46,end.X*.7),X,1.08,1.26,Seal,sides:8);
            Strut(end,P(12.81,5.28,end.X*.6),X,.85,.66,Alloy,level:1);
        }
        Strut(P(11,5.06,-.7),P(16,6.17,-.7),X,1.87,.46,Seal,level:1);
        ManualGrip(handles);
        Disc(18.6,-.46,4.11,4.19,3.54,Iron,level:0);
        Disc(18.6,-.46,7.53,1.4,3.65,Seal);
        Disc(18.6,-.46,8.84,.49,2.88,c);
        Shell(7.5,12,4.12,2.3,.73,Seal);
        Shell(8,11.43,4.88,1.66,.25,c,level:1);
    }

    private void Torch()
    {
        Dock(46.64,24.8,5.3,5.54,8.2);
        const int ochre=0xEAA642,burnt=0x873D21,steel=0x93B8C2;
        // Serrated, ceramic-lined bell, pilot jets and an insulated feed.
        Tube(5,15,4.1,Seal,z:.13);
        Tube(6.12,8.11,4.29,Alloy,z:.13,level:1);
        Shell(14,26,.17,5.79,4.83,Iron);
        Shell(14.55,24.98,.17,6.06,5.07,c);
        Shell(15.79,23.76,.17,6.28,5.18,ochre,level:1);
        Shell(17.02,22.94,5.36,3.72,.34,Black,level:1);
        for(int j=0;j<5;j++)Box(17.5+j,18+j,5.77,3.52,.23,Plate,level:2);
        for(int s=-1;s<=1;s+=2)
        {
            double x=s*4.31;
            Tube(7.42,14.61,1.48,Alloy,1,x);
            Tube(8.13,13.4,1.61,Seal,1,x,level:1);
            for(int j=0;j<3;j++)Tube(8.72+j*1.61,9.23+j*1.61,1.84,steel,1,x,level:2);
            Tube(26.04,34.41,1.47,Seal,-1.26,s*3.8,tip:.8);
            Strut(P(31,-1.26,s*3.8),P(40,-2.36,s*2.7),X,.92,.78,Copper,.76,sides:10);
        }
        // Recessed pressure indicator built into the rear of the jacket.
        Shell(11.22,15.8,3.59,2.74,2.2,Seal,x:-2.34,tip:.88);
        Tube(10.98,12.08,1.88,Alloy,z:3.72,x:-2.34,level:1);
        Tube(10.73,11.02,1.58,Black,z:3.72,x:-2.34,level:1);
        Tube(10.62,10.75,1.32,Plate,z:3.72,x:-2.34,level:1);
        Strut(P(10.52,3.25,-2.41),P(10.52,4.47,-1.77),Y,.12,.12,burnt,tip:.76,level:2);
        Tube(10.38,10.5,.22,Iron,z:3.25,x:-2.41,level:2);
        // Long fuel return pipe looping over the bright pressure jacket.
        Strut(P(23.86,3.48),P(27.27,7.67),X,1.98,1.92,Iron,1,sides:8);
        Tube(26.74,36,1.91,Alloy,7.45);
        Tube(28,34.2,2.07,Seal,7.45,level:1);
        Tube(29,33,2.1,ochre,7.45,level:1);
        Strut(P(35.14,7.5),P(37.8,2.13),X,1.92,1.89,Iron,.73,sides:8);
        Tube(25.31,36.4,4.07,Black,tip:.8);
        for(int j=0;j<5;j++)Tube(26.64+j*1.8,27.56+j*1.8,4.46-.18*j,steel,level:1);
        Tube(35.65,41.48,3.71,Alloy,tip:.82);
        Tube(38.33,40.91,3.66,Seal,level:1);
        Tube(41,45.1,3.11,burnt,tip:1.26);
        Tube(44.6,45.62,3.96,Iron);
        Tube(45.52,46.31,3.35,0xF45014,drive:Mechanism.Jet);
        Tube(46.34,46.63,2.71,0xFCCA62,level:1,drive:Mechanism.Jet);
        Tube(46.63,46.67,1.82,Black,level:1,drive:Mechanism.Jet);
        for(int j=0;j<6;j++)
        {
            double a=j*Math.Tau/6;
            V p=new(Math.Cos(a),0,Math.Sin(a));
            Strut(P(42)+p*3.15,P(46.3)+p*3.89,p,.44,.77,Seal,.73,1);
        }
        int handles=pieces.Count;
        V handle=FrontGrip;
        Strut(P(24,2.29,-4),handle+FrontAxis*4.4,Y,1.87,1.63,Iron,.89,sides:8);
        Strut(P(22.91,1.72,-4),handle+FrontAxis*4.41,Y,.87,1.42,Black,level:1);
        GripRod(handle,FrontAxis,5.48);
        var end=handle-FrontAxis*5.45;
        Strut(end,end-FrontAxis*3.71,Y,1.35,1.35,Black,1.18,sides:8);
        Strut(end-FrontAxis*2.72,end-FrontAxis*3.19,Y,1.61,1.61,ochre,level:1,sides:8);
        GripRod(RearGrip,RearAxis,4.02);
        Shell(8.77,13.1,-3.72,2.47,1.05,Iron,x:1.2);
        Shell(8.83,16.76,-8.6,2.49,.86,Seal,x:1.2);
        Strut(P(16,-8.65,1.2),P(18,-3.8,1.2),X,1.21,.95,Iron);
        ManualGrip(handles);
    }
}
