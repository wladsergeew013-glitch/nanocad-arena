namespace CadDustLab;

internal static partial class WorldArt
{
    // Anatomical frame anchored to the handle. I runs along the handle toward
    // the index finger, K runs from the cuff to the knuckles, D is the dorsum.
    // The thumb opposes the curled fingers on the palm side of the grip.
    private readonly record struct GripFrame(V Center,V I,V K,V D)
    {
        public V At(double i,double k,double d)=>Center+I*i+K*k+D*d;
        public V Wrist=>At(-.33,-5,1.71);
    }
    private static GripFrame Brace(WeaponMesh gun,bool left,V origin,V along,V right)
    {
        V up=right.Cross(along);
        V Transform(V v)=>right*v.X+along*v.Y+up*v.Z;
        var center=origin+Transform(left?gun.FrontGrip:gun.RearGrip);
        var index=Transform(left?gun.FrontAxis:gun.RearAxis);
        V forward=along+up*(gun.SideGrip?.19:.34);
        V back=index.Cross(forward).Unit;
        return new(center,index*(left?1:-1),back.Cross(index),back);
    }
    private static GripFrame Foregrip(WeaponMesh gun,V origin,V along,V right,Module lower,double transfer)
    {
        V up=right.Cross(along);
        V Place(V v)=>origin+right*v.X+along*v.Y+up*v.Z;
        if(lower==Module.VerticalGrip)
            return new(Place(gun.VerticalRoot)-up*4.9,up,along,right*(-1));

        // Keep the receiver still. The palm rotates out, clears the sleeve,
        // then closes around its rear ribs. Both cameras use the same path.
        bool tube=lower==Module.Arc;
        double t=tube?transfer:0,open=4*t*(1-t);
        V seat=tube?Place(gun.LauncherRoot)+along*(5.32-3.93*t)-up*(.44+2.6*open)-right*(2.37*open):
            Place(gun.AngledHold)-up*.76;
        double tilt=.45+.21*t+.3*open;
        V knuckles=right*Math.Cos(tilt)+up*Math.Sin(tilt);
        return new(seat,along,knuckles,along.Cross(knuckles));
    }
    private static void Carry(Mesh m,WeaponMesh plan)
    {
        V f=new(0,1,0),x=new(1,0,0);
        for(int s=-1;s<=1;s+=2)
        {
            var frame=Brace(plan,s<0,default,f,x);
            Fist(m,frame,true);
            var elbow=s<0?(plan.SideGrip?new V(-22.9,6.49,-10.9):new V(-16.2,4.27,5.87)):
                plan.SideGrip?new V(12,2,-13):new V(12,-7,4.38);
            var arm=frame.Wrist-elbow;
            void Band(double t,double end,double r,int color,double tip=1)=>m.Round(elbow+arm*t,elbow+arm*end,
                frame.I,r,.94*r,color,tip,true);
            Band(0,.61,4.96,0x213650,.94);
            Band(.605,.68,4.64,0x4C799F,.97);
            Band(.68,.705,4.55,0x9CC8D7);
            Band(.705,.76,4.44,0x112036);
            Band(.76,.87,4.31,0x395672,.96);
            Band(.87,.916,4.22,0xD5763D,.95);
            Band(.916,1.04,3.98,0x151F30,.77);
        }
    }

    private static void Fist(Mesh m,GripFrame frame,bool fine,int trim=0xE07D3F)
    {
        const int recess=0x121E2E,cloth=0x233349,weave=0x2F485F,paint=0x426485,
            cap=0x557A9B,bright=0x8EAFBF;
        V i=frame.I,k=frame.K,d=frame.D;
        V P(double x,double y,double z)=>frame.At(x,y,z);
        var wrist=frame.Wrist;
        // The back, heel and knuckle bridge form a continuous taper, narrowest
        // inside the cuff. No thumb or fingertips on top of the back plate.
        m.Round(wrist-k*.64,P(-.07,-1.34,1.27),i,2.85,2.21,cloth,1.22,fine);
        m.Round(P(-.1,-2.14,1.43),P(0,.82,1.56),i,3.54,2.26,cloth,1.02,fine);
        m.Round(P(-3.43,.44,.49),P(3.41,.63,.54),k,2.1,2.49,weave,1,fine);
        m.Round(P(1.71,-4.18,.88),P(3.54,-2.03,-.43),d,1.47,1.39,cloth,.93,fine);
        m.Round(P(3.56,-2.24,-.36),P(3.23,-1.53,-1.68),k,1.15,1.18,weave,.9,fine);
        m.Round(P(3.25,-1.59,-1.68),P(1.2,-1.11,-2.12),k,1.12,1.03,recess,.75,fine);
        if(!fine)return;
        // Offset metacarpals let the index and middle fingers crest first.
        for(int j=0;j<4;j++)
        {
            double at=2.61-j*1.72;
            double radius=1-.054*j;
            double high=j switch{0=>1.48,1=>1.61,2=>1.36,_=>.87};
            V baseKnuckle=P(at,high,1.65),first=P(at*.97,high+.32,-.96),end=P(at*.91,.06,-2.09);
            m.Round(baseKnuckle-d*(-.42),first,i,radius,1.11,cloth,.92,true);
            m.Round(first+d*.26,end,i,radius*.94,1.04,weave,.86,true);
            m.Round(end+k*.3,P(at*.95,-1.29,-1.41),i,radius*.85,.83,recess,.79,true);
            V pad=P(at,high+.16,2.47);
            m.Round(pad-k*.92,pad+k*.42,i,radius*.97,1.12,paint,.89,true);
            m.Round(pad+k*.4,pad+k*.81-d*.17,i,radius*.89,1,cap,.66,true);
            m.Bevel(pad+d*1.01-k*.4,pad+d*.96+k*.21,i,radius*.51,.17,cap,.97);
        }
        // Segmented, gently arched hardshell and a sewn cuff tab.
        for(int j=-1;j<=1;j++)
        {
            double a=j*1.9;
            double outwards=4.02-.47*j*j;
            m.Bevel(P(a*.9,-2.89,outwards-.57),P(a,.87,outwards-.43),i,1.19,.47,recess,1.06);
            m.Bevel(P(a*.9,-2.7,outwards-.16),P(a,.61,outwards),i,1.03,.22,paint,1.05);
            m.Bevel(P(a*.91,-1.67,outwards+.12),P(a*.96,-.48,outwards+.17),i,.92,.17,cap);
            m.Part(P(a*.94,-1.03,outwards+.33),P(a*.95,-.75,outwards+.36),i,.67,.06,j==0?trim:bright);
        }
        m.Round(P(-.26,-4.44,1.73),P(-.23,-3.85,1.65),i,3.24,2.49,recess,1.06,true);
        m.Bevel(P(-.62,-4.21,4.14),P(-.54,-3.46,4.19),i,1.78,.24,cloth,.91);
        m.Bevel(P(-.63,-4.09,4.4),P(-.56,-3.64,4.41),i,1.42,.09,trim,.89);
    }
}
