namespace CadDustLab;
internal static partial class WorldArt
{
    // Dominion exoframe. A deep collar protects a short, recessed helmet.
    // The orange pauldrons, split pack and drive struts read from behind too.
    private const int Joint=0x172638,Ballast=0x304660,Bone=0xDDE3D8,AlloyEdge=0x839BB1,
        Orange=0xE15E2D,Hazard=0xFFB343,WhiteHot=0xFFEDAC;
    private static void Mantle(Mesh m,V hip,V chest,V x,V f,V u,int paint,bool fine,int number)
    {
        V C(double side,double outwards,double up)=>chest+x*side+f*outwards+u*up;
        m.Bevel(hip-u*3,hip+u*4,x,9,6.6,Joint,1.08);
        m.Bevel(hip+u*1,hip+u*3,x,9.5,7.6,ShellPlate);
        m.Bevel(hip+u*4,chest+u*5,x,8.5,7.1,Ballast,1.5);
        for(int i=0;i<3;i++)
            m.Bevel(C(0,7,-16+i*3),C(0,7.7,-13.68+i*3),x,5.94,1.97,Strap,1.1);
        m.Bevel(C(0,4.35,-8.85),C(0,4.52,4.14),x,10.75,7.22,0x793A29,1.29);
        m.Bevel(C(0,5.2,-7),C(0,5.6,3.54),x,10.58,6.89,paint,1.23);
        m.Bevel(C(0,1.12,2.4),C(0,1.41,6.24),x,13.2,10.98,Joint,.93);
        m.Bevel(C(0,7.75,3.39),C(0,7.85,5.33),x,7.12,5.41,paint,1.1);
        Cuirass(m,C(0,13.89,-2.17),x,f,u,paint,number,true);
        m.Bevel(C(0,-.87,6.51),C(0,-1.26,16.9),x,10.57,10.67,Ballast,.99);
        m.Bevel(C(0,-1.2,16.79),C(0,-2.42,21.21),x,10.31,10.57,ShellPlate,.78);
        // Articulated optics sit within the exo collar rather than flush
        // with its rim. The amber signal faces have their own unlit rings.
        V lastRim=C(-9.01,6.43,10.68);
        for(int i=1;i<=9;i++)
        {
            double a=i*Math.PI/9;
            V next=C(-Math.Cos(a)*9.01,6.43,10.68+9.81*Math.Sin(a));
            V span=next-lastRim;
            m.Bevel(lastRim-span*.11,next+span*.11,f,2.1,1.58,Strap);
            m.Part(lastRim+f*2.15,next+f*2.15,f,.21,1.19,i%2==0?Ballast:ShellPlate);
            m.Part(lastRim+span*.12+f*2.41,next-span*.12+f*2.41,f,.18,.51,0x151E28);
            lastRim=next;
        }
        m.Section(1);
        V centre=C(0,8.07,0);
        var neck=new HeadRing(4.29,4.27,4.39,4.01);
        var cheeks=new HeadRing(9.63,6.32,6.1,6.41,-.38);
        var visor=new HeadRing(14.86,6.91,6.99,7.27,-1.47);
        var guard=new HeadRing(15.57,7.05,7.11,7.88,-1.24);
        var arch=new HeadRing(18.47,6.05,5.93,6.61,-.94);
        var ridge=new HeadRing(19.34,4.32,4.4,4.71,-.68);
        m.Helmet(centre,x,f,u,neck,cheeks,Ballast);
        m.Helmet(centre,x,f,u,cheeks,visor,0x101921);
        m.Helmet(centre,x,f,u,visor,guard,0x88341D);
        m.Helmet(centre,x,f,u,guard,arch,paint,seam:0x9E4827);
        m.Helmet(centre,x,f,u,arch,ridge,paint,shield:true,seam:0x7A341D);
        m.Helmet(centre,x,f,u,ridge,new(19.58,.18,.18,.18),0x526576);
        for(int j=-1;j<=1;j++)
        {
            V eye=C(j*3.84,15.2-.81*Math.Abs(j),11.54+.12*Math.Abs(j));
            V n=(f+x*(j*.38)).Unit;
            m.Round(eye-n*1.82,eye+n*.34,x,1.92,1.92,0x282F38,.98,true);
            m.Round(eye+n*.29,eye+n*.67,x,1.67,1.67,0x121B24,.94,true);
            m.Sensor(eye+n*.72,n,u);
        }
        for(int s=-1;s<=1;s+=2)
        {
            m.Round(C(s*5.72,8.79,11.02),C(s*7.11,8.79,11.02),f,3.52,3.48,Strap,.91,true);
            m.Round(C(s*7.08,8.79,11.02),C(s*7.43,8.79,11.02),f,2.38,2.33,ShellPlate,.83,true);
            m.Round(C(s*7.4,8.79,11.02),C(s*7.77,8.79,11.02),f,1.59,1.58,Boot,.81);
            m.Round(C(s*7.75,8.79,11.02),C(s*7.95,8.79,11.02),f,.97,.97,0xDEA24C,.95);
            m.Bevel(C(s*3.89,12.16,6.93),C(s*5.22,12.54,10.33),x,1.81,1.99,ShellPlate,.86);
            m.Round(C(s*4.63,12.11,7.33),C(s*4.63,15.21,7.33),x,1.59,1.59,Joint,.94);
            m.Round(C(s*4.63,15.13,7.33),C(s*4.63,15.58,7.33),x,1.1,1.1,AlloyEdge,.79);
            m.Round(C(s*4.63,15.54,7.33),C(s*4.63,15.81,7.33),x,.66,.66,0x222934,.8);
        }
        m.Bevel(C(0,13.43,4.89),C(0,14.18,9.52),x,3.37,2.23,0x3D5063,1.08);
        V grille=C(0,16.91,7.06);
        var vents=(u+f*.23).Unit;
        V outwards=(f-u*.23).Unit;
        m.Intake(grille,x,vents,outwards);

        // Power spine and independent turbine housings on the dorsal frame.
        m.Section(0);
        m.Bevel(C(0,-11.6,-14),C(0,-12.1,10.25),x,11.74,4.89,Joint,1.06);
        m.Bevel(C(0,-15.7,-11),C(0,-16,10),x,5.43,2.28,ShellPlate,.82);
        if(fine)
        {
            m.Part(C(0,-18.04,-8.2),C(0,-18.04,-4.2),x,3.4,.53,Joint);
            for(int i=-1;i<=1;i++)
                m.Part(C(i*1.85-.7,-18.61,-7.7),C(i*1.85+.7,-18.61,-5.1),f,.21,.56,Hazard);
        }
        for(int s=-1;s<=1;s+=2)
        {
            V edge=x*s;
            m.Bevel(C(s*7.4,7.5,3.3),C(s*8.21,4.6,10),x,1.76,3.41,paint,.67);
            m.Round(C(s*6.2,2.8,11.8),C(s*8.1,2.8,11.8),f,3.25,3.25,ShellPlate,.92);
            m.Bevel(C(s*9.38,-12.2,-6.76),C(s*9.38,-12.2,17),x,6.39,6.29,Strap,1.04);
            m.Bevel(C(s*9.38,-12.2,16.87),C(s*9.38,-12.2,22.64),x,6.77,6.48,ShellPlate,.75);
            m.Bevel(C(s*9.38,-12.2,22.53),C(s*9.38,-12.2,23.41),x,4.87,4.81,Boot);
            for(int t=-1;t<=1;t+=2)
            {
                m.Part(C(s*9.38,t==-1?-18.1:-6,15.91),C(s*9.38,t==-1?-18:-6.37,20.78),x,4.44,.76,Boot);
                for(int j=-1;j<=1;j++)
                    m.Part(C(s*9.38+j*2.15,t==-1?-18.92:-5.15,16.47),C(s*9.38+j*2.15,t==-1?-18.86:-5.63,19.78),x,.66,.28,Hazard);
            }
            V rotor=C(s*9.38,-19,6.1);
            m.Round(rotor+f*2.1,rotor-f*2.01,x,7.23,7.75,ShellPlate,.88,true);
            m.Round(rotor-f*1.97,rotor-f*2.42,x,5.09,5.09,Boot,1,true);
            for(int j=0;j<10;j++)
            {
                double a=j*Math.Tau/10;
                V blade=edge*Math.Cos(a)+u*Math.Sin(a),vane=u*Math.Cos(a)-edge*Math.Sin(a),p=rotor-f*2.94;
                m.Mark(f*(-1),p+blade*2,p+blade*4.36+vane*.22,p+blade*4.28+vane*1.81,p+blade*1.97+vane*.96,j%2==0?Hazard:0xF57C22);
            }
            m.Round(rotor-f*2.41,rotor-f*3.23,x,1.57,1.57,AlloyEdge,.68);
            // Segmented return hose wrapped from the rear to the waist.
            V last=C(s*9.38,-18,-.78);
            for(int j=1;j<=7;j++)
            {
                double t=j/7.0;
                V end=C(s*(9.38+5.42*t),-17.86+14.9*t*t,-.78-10.95*Math.Sin(t*1.88));
                m.Round(last,end+(end-last)*.13,x,1.78,1.78,j%2==0?Strap:Ballast,.94);
                last=end;
            }
        }
    }

    private static void FrameLimb(Mesh m,V shoulder,V elbow,V wrist,V thigh,V knee,V ankle,V x,V f,V up,
        int side,int paint,bool fine,V shoulderAxis,V front)
    {
        V axis=x*side;
        V pad=shoulder+shoulderAxis*(side*3.43)+up*2.9;
        m.Bevel(shoulder+up*6,elbow,x,7.64,8.65,Joint,.68);
        Pauldron(m,pad+up*2.09,shoulderAxis,front,up,side,paint,true);
        // Elbow, forearm, thigh, telescoping shin and sole.
        var lower=wrist-elbow;
        m.Section(2);
        m.Round(elbow-axis*5.91,elbow+axis*5.91,f,4.63,4.69,Joint);
        m.Bevel(elbow+lower*.03,wrist,x,6.45,6.45,Ballast,.69);
        m.Bevel(elbow+lower*.18,elbow+lower*.83,x,6.72,6.78,paint,.86);
        m.Bevel(elbow+lower*.68,elbow+lower*.8,x,6.26,6.14,AlloyEdge,.97);
        m.Section(0);
        m.Bevel(thigh+up*1.2,knee,x,6.61,7.56,Ballast,.85);
        m.Bevel(thigh+axis*3.14,thigh*.37+knee*.63+axis*2.92,x,4.72,7.4,ShellPlate,.83);
        m.Round(knee-axis*6.86,knee+axis*6.86,f,5.45,5.45,Joint,1,fine);
        m.Section(3);
        m.Bevel(ankle,knee,x,6.38,6.34,Ballast,.87);
        m.Bevel(ankle+f*3.14,knee+f*3.41,x,6.31,4.31,ShellPlate,.83);
        m.Bevel(knee+f*4.77-up*4.5,knee+f*4.77+up*5,x,4.94,3.61,ShellPlate,1.18);
        m.Bevel(ankle-Z*3.33-f*2.64,ankle-Z*3.33+f*9.22,x,6.63,2.13,Joint,.98);
        m.Bevel(ankle-f*3.43,ankle+f*9.34-Z,x,6.86,4.21,Ballast,.83);
        m.Section(0);
        m.Bevel(thigh+axis*4.95-up*.43,thigh+axis*7.61-up*8.15,f,6.76,2.43,paint,1.07);
        m.Bevel(thigh+axis*6.92-up*1.41,thigh+axis*8.77-up*6.78,f,5.37,1.61,ShellPlate,.93);
        m.Round(knee+f*7.37,knee+f*9.36,x,5.46,5.43,Joint,.95,true);
        m.Round(knee+f*9.15,knee+f*10.48,x,4.85,4.86,ShellPlate,.84,true);
        m.Round(knee+f*10.47,knee+f*10.66,x,2.18,2.18,Ballast,.83);
        m.Section(3);
        m.Bevel(ankle+up*.13+f*1.14,knee-up*4.15+f*1.75,x,7.14,6.8,ShellPlate,.92);
        m.Part(ankle+f*4.71+axis*6.61+up*1.62,knee+axis*5.97+f*5.68-up*6.34,f,.98,.46,Hazard);
        if(!fine)return;
        m.Round(knee+axis*6.84,knee+axis*7.52,f,2.98,2.98,AlloyEdge,.81);
        m.Part(knee+f*8.14+up*.72,knee+f*8.42+up*1.79,x,3.67,.43,Hazard);
        m.Bevel(ankle+axis*5.52,ankle*.41+knee*.59+axis*5.48,x,1.73,2.51,Joint);
        m.Round(ankle*.43+knee*.57+axis*5.48,knee+axis*5.63,f,1.12,1.12,Bone);
        m.Bevel(ankle+f*5.9,ankle+f*10.8-Z,x,5.72,2.57,ShellPlate,.86);
    }
}
