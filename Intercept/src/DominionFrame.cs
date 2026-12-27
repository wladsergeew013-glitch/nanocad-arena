namespace CadDustLab;
internal static partial class WorldArt
{
    // Dominion exoframe. A deep collar protects a short, recessed helmet.
    // The white shoulder yoke, split pack and drive struts read from behind too.
    private const int Joint=0x172638,Ballast=0x304660,Bone=0xDDE3D8,AlloyEdge=0x839BB1,
        Orange=0xE15E2D,Hazard=0xFFB343,WhiteHot=0xFFEDAC;
    private static void Mantle(Mesh m,V hip,V chest,V x,V f,V u,int paint,bool fine)
    {
        V C(double side,double outwards,double up)=>chest+x*side+f*outwards+u*up;
        m.Bevel(hip-u*3,hip+u*4,x,9,6.6,Joint,1.08);
        m.Bevel(hip+u*1,hip+u*3,x,9.5,7.6,AlloyEdge);
        m.Bevel(hip+u*4,chest+u*5,x,8.5,7.1,Ballast,1.50);
        m.Bevel(C(0,0,1.5),C(0,.35,7),x,13.8,11.3,Joint,.91);
        m.Bevel(C(0,0,5),C(0,0,7.1),x,13.6,11.5,AlloyEdge,.96);
        // Recessed mask, visor and hood.
        m.Bevel(C(0,1.6,5.5),C(0,1.6,16.9),x,7.65,8.26,Joint,.91);
        m.Bevel(C(0,1.21,12.9),C(0,.64,17.1),x,7.86,8.75,paint,.94);
        m.Bevel(C(0,.6,17),C(0,-.7,19.65),x,7.65,8.37,Bone,.69);
        m.Bevel(C(0,8.61,8.9),C(0,8.73,13),x,6.86,2.4,Joint,.98);
        m.Bevel(C(0,10.26,10.13),C(0,10.6,12.05),x,5.85,1.19,Hazard,1.06);
        m.Bevel(C(0,11.38,11.32),C(0,11.57,11.91),x,4.7,.56,WhiteHot);
        m.Bevel(C(0,10.26,5.1),C(0,10.7,9.6),x,4.52,1.53,Ballast,.74);
        m.Bevel(C(0,6.1,-13),C(0,7,3.8),x,6.9,3.32,paint,1.63);
        m.Bevel(C(0,9.35,-8.6),C(0,11.32,2.8),x,4.92,1.32,Joint,1.49);
        m.Bevel(C(0,-11.6,-14),C(0,-12.1,10.25),x,11.74,4.89,Joint,1.06);
        m.Bevel(C(0,-15.7,-9.6),C(0,-16,8),x,5.43,2.28,paint,.82);
        if(fine)
        {
            for(int j=-1;j<=1;j++)
                m.Part(C(j*1.49,11.95,6.05),C(j*1.49,12,8.6),x,.45,.51,Joint);
            for(int i=0;i<3;i++)
                m.Part(C(0,-18.04,-6+3*i),C(0,-18.04,-5+3*i),x,3.54,.56,Joint);
            m.Bevel(C(0,7.5,13.1),C(0,6.7,17.35),x,1.04,3,Bone);
            m.Bevel(C(0,10,-16),C(0,10,-12.9),x,2.5,1.6,AlloyEdge);
            m.Part(C(0,-18.13,3.31),C(0,-18.13,5.8),x,3,.44,Hazard);
        }
        for(int s=-1;s<=1;s+=2)
        {
            var edge=x*s;
            m.Bevel(C(s*8.15,6,6),C(s*8.19,3.12,15),x,1.86,3.97,Ballast,.64);
            m.Bevel(C(s*11,-11,-10),C(s*11,-11,15.2),x,4.3,5.45,Ballast,.95);
            m.Bevel(C(s*11,-11,12),C(s*11,-11,17.76),x,4.45,5.38,Bone,.8);
            m.Bevel(C(s*11,-11,17.7),C(s*11,-11,18.96),x,3.42,4.24,Joint);
            m.Bevel(C(s*10.4,-16,-7.2),C(s*10.4,-16,8),x,3.7,1.78,AlloyEdge);
            m.Bevel(C(s*10.4,-17.71,-4.76),C(s*10.4,-17.71,7),x,2.28,.6,Joint);
            m.Part(C(s*10.4,-18.3,-4.5),C(s*10.4,-18.3,6.39),x,.84,.27,Hazard);
            m.Bevel(C(s*3.4,9,-9.2),C(s*9.41,8.7,3.43),edge,3.25,2.42,Bone,.94);
            m.Part(C(s*.74,12.34,-3),C(s*5,12.86,.79),f,.48,.96,Hazard);
        }
    }

    private static void FrameLimb(Mesh m,V shoulder,V elbow,V wrist,V thigh,V knee,V ankle,V x,V f,V up,
        int side,int paint,bool fine)
    {
        V axis=x*side;
        V pad=shoulder+axis*4.85+up*2.9;
        V P(double s,double outwards,double h)=>pad+axis*s+f*outwards+up*h;
        // Floating caps over the upper arm. The moving arm clears the breastplate.
        m.Bevel(shoulder+up*6,elbow,x,7.64,8.65,Joint,.68);
        m.Bevel(P(0,0,-10),P(0,0,4),x,10.6,11.19,paint,1.12);
        m.Bevel(P(0,0,3.59),P(-.41,0,6.1),x,12.16,12.74,Joint,.96);
        m.Bevel(P(-.45,0,6.09),P(-2.2,-.01,11.2),x,11.81,12.24,Bone,.79);
        m.Bevel(P(-2.16,-.01,11.18),P(-3.2,-.08,12.6),x,9.5,9.76,AlloyEdge,.79);
        m.Bevel(P(-.07,0,-11),P(-.07,0,-7.5),x,10.75,11.52,Ballast,1.05);
        m.Bevel(P(1.84,11.55,-6.62),P(1.84,12.57,2.72),x,5.5,1.02,Joint,1.21);
        m.Part(P(1.74,12.91,-4.78),P(1.74,13.16,.85),x,1.31,.79,Hazard);
        m.Part(P(-1.51,12.91,-4.78),P(-1.51,13.16,.85),x,.66,.79,Bone);
        m.Round(P(10.27,0,-2),P(12.54,0,-2),f,5.31,5.31,Joint,.88,fine);
        m.Round(P(12.47,0,-2),P(13.16,0,-2),f,3.54,3.54,AlloyEdge,.7,fine);
        if(fine)
        {
            m.Round(P(13.13,0,-2),P(13.56,0,-2),f,1.7,1.7,Hazard);
            for(int j=-1;j<=1;j++)
                m.Part(P(j*2.45,-11.94,-4.61),P(j*2.45,-12.43,1.3),x,.75,.66,Joint);
            m.Bevel(P(-3.4,0,12.51),P(-3.4,0,12.96),x,1.21,7.75,paint,.92);
        }
        // Elbow, forearm, thigh, telescoping shin and sole.
        var lower=wrist-elbow;
        m.Round(elbow-axis*5.91,elbow+axis*5.91,f,4.63,4.69,Joint);
        m.Bevel(elbow+lower*.03,wrist,x,6.45,6.45,Ballast,.69);
        m.Bevel(elbow+lower*.18,elbow+lower*.83,x,6.72,6.78,paint,.86);
        m.Bevel(elbow+lower*.68,elbow+lower*.8,x,6.26,6.14,AlloyEdge,.97);
        m.Bevel(thigh+up*1.2,knee,x,6.61,7.56,Ballast,.85);
        m.Bevel(thigh+axis*3.14,thigh*.37+knee*.63+axis*2.92,x,4.72,7.4,AlloyEdge,.83);
        m.Round(knee-axis*6.86,knee+axis*6.86,f,5.45,5.45,Joint,1,fine);
        m.Bevel(ankle,knee,x,6.38,6.34,Ballast,.87);
        m.Bevel(ankle+f*3.14,knee+f*3.41,x,6.31,4.31,AlloyEdge,.83);
        m.Bevel(knee+f*4.77-up*4.5,knee+f*4.77+up*5,x,4.94,3.61,paint,1.18);
        m.Bevel(ankle-Z*3.33-f*2.64,ankle-Z*3.33+f*9.22,x,6.63,2.13,Joint,.98);
        m.Bevel(ankle-f*3.43,ankle+f*9.34-Z,x,6.86,4.21,Ballast,.83);
        if(!fine)return;
        m.Round(knee+axis*6.84,knee+axis*7.52,f,2.98,2.98,AlloyEdge,.81);
        m.Part(knee+f*8.14+up*.72,knee+f*8.42+up*1.79,x,3.67,.43,Hazard);
        m.Bevel(ankle+axis*5.52,ankle*.41+knee*.59+axis*5.48,x,1.73,2.51,Joint);
        m.Round(ankle*.43+knee*.57+axis*5.48,knee+axis*5.63,f,1.12,1.12,Bone);
        m.Bevel(ankle+f*5.9,ankle+f*10.8-Z,x,5.72,2.57,paint,.86);
    }
}
