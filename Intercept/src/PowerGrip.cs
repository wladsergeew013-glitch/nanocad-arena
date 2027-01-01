namespace CadDustLab;

internal static partial class WorldArt
{
    // One wrist frame for the world model and both first-person views.
    // Axis I runs across the barrel towards the thumb, K points towards the
    // muzzle, D is the back of a pronated hand. The grip runs along I.
    internal readonly record struct Yoke(V Center,V I,V K,V D)
    {
        public V At(double i,double k,double d)=>Center+I*i+K*k+D*d;
        public V Wrist=>At(-.14,-7.7,1.96);
        public V JointAt(int finger,int joint)
        {
            double at=2.94-finger*1.98;
            double offset=finger switch{0=>-.07,1=>.15,2=>0,_=>-.42};
            return joint switch
            {
                0=>At(at*.93,-2.33,2.44+offset*.42),
                1=>At(at,-.12+offset,2.49+.44*offset),
                2=>At(at,2.31+offset*.55,1.68),
                3=>At(at*.98,2.54+offset*.23,-.83),
                4=>At(at*.94,1.07+offset*.33,-2.17),
                _=>At(at*.92,-.62-offset,-2.32)
            };
        }
        public V ThumbAt(int joint)=>joint switch
        {
            0=>At(2.36,-5.24,1.24),1=>At(4.09,-3.44,.78),2=>At(4.28,-2.29,-1.23),
            3=>At(3.21,-1.75,-2.39),_=>At(1.38,-1.44,-2.95)
        };
        public static Yoke Hold(V root,V along,V right,int hand=1)
        {
            V dorsal=right.Cross(along);
            return new(root+along*13.8+dorsal*11.05,right*(-hand),along,dorsal);
        }
    }

    private static void PowerGrip(Mesh m,Yoke grip,bool fine)
    {
        V i=grip.I,k=grip.K,d=grip.D;
        V P(double side,double forward,double height)=>grip.At(side,forward,height);
        // Recessed transverse pin is barely wider than the glove. It is
        // seated between the side flanges, leaving the motor clear below.
        m.Round(P(-5.41,0,0),P(6.31,0,0),k,1.27,1.27,Joint,1,fine);
        for(int s=-1;s<=1;s+=2)
        {
            double end=s<0?-5.1:5.94;
            m.Bevel(P(s*3.48,-1.35,-7.58),P(end,0,.03),k,2.66,.97,Ballast,.57);
            m.Bevel(P(s*3.52,-2.39,-6.11),P(end,-.84,-.64),k,.83,.98,Orange,.76);
            m.Round(P(end-s*.57,0,0),P(end+s*.77,0,0),k,1.79,1.79,ShellPlate,.93,fine);
            m.Round(P(end+s*.77,0,0),P(end+s*1.01,0,0),k,1.27,1.27,Joint,.92,fine);
            if(fine)m.Round(P(end+s*1.01,0,0),P(end+s*1.21,0,0),k,.69,.69,Hazard,.94,true);
        }
        PowerGlove(m,grip,fine);
    }

    private static void PowerGlove(Mesh m,Yoke grip,bool fine)
    {
        V i=grip.I,k=grip.K,d=grip.D;
        V P(double side,double forward,double height)=>grip.At(side,forward,height);
        // The cuff terminates behind the knuckles instead of passing through
        // the grip. A dark liner remains visible below the dorsal plate.
        V wrist=grip.Wrist;
        m.Bevel(wrist-k*2.83,wrist+k*1.82,i,4.41,3.98,Joint,.91);
        m.Bevel(wrist-k*1.88,wrist-k*.55,i,5.06,4.41,AlloyEdge,.96);
        m.Bevel(wrist-k*.52,wrist+k*.74,i,4.93,4.25,Orange,.97);
        m.Bevel(P(-.1,-6.91,1.91),P(0,-2.11,1.61),i,3.63,2.96,Joint,1.13);
        m.Bevel(P(-.13,-6.82,3.64),P(-.12,-1.19,3.32),i,3.89,1.88,Bone,1.05);
        if(fine)
        {
            m.Bevel(P(-.16,-5.94,5.49),P(-.16,-3.73,5.41),i,2.32,.34,Orange,.74);
            m.Part(P(-.16,-2.84,5.31),P(-.16,-2.45,5.28),i,2.07,.19,Ballast);
            m.Bevel(P(-3.39,-5.33,2.16),P(-4.11,-1.41,2.02),d,1.69,.55,Ballast,.84);
        }
        for(int f=0;f<4;f++)
        {
            V a=grip.JointAt(f,0),b=grip.JointAt(f,1),c=grip.JointAt(f,2);
            V e=grip.JointAt(f,3),g=grip.JointAt(f,4),h=grip.JointAt(f,5);
            double radius=f==3?.88:.955;
            m.Bevel(a-k*.75,b+k*.42,i,radius,1.43,ShellPlate);
            m.Bevel(b-k*.54,c+k*.32,i,radius,1.32,Ballast,.96);
            m.Bevel(c+d*.48,e-d*.47,i,radius,1.14,Joint,.95);
            m.Bevel(e+d*.29,g-k*.26,i,radius,1.08,Ballast,.92);
            m.Bevel(g+k*.31,h,i,radius,.98,Strap,.72);
            if(!fine)continue;
            // Small breaks at each joint keep four distinct rows of armour.
            m.Bevel(a+d*1.22,b+d*1.23+k*.09,i,radius*.92,.66,Bone,.91);
            m.Bevel(b+d*1.24+k*.01,c+d*.76+k*.48,i,radius*.89,.64,AlloyEdge,.96);
            m.Bevel(c+k*.95+d*.37,e+k*.89+d*.22,i,radius*.84,.57,ShellPlate,.92);
            m.Bevel(c+k*1.51-d*.09,c+k*1.52-d*.57,i,radius*.62,.15,Bone,.89);
            m.Round(c-i*radius,c+i*radius,k,.87,.87,Joint,1,true);
        }
        // Opposable thumb crosses underneath from the inboard side. The
        // pad closes against the index and middle fingers, behind the pin.
        V t0=grip.ThumbAt(0),t1=grip.ThumbAt(1),t2=grip.ThumbAt(2),
            t3=grip.ThumbAt(3),t4=grip.ThumbAt(4);
        m.Bevel(t0-k*.83,t1+k*.59,d,2.18,1.7,Ballast,.85);
        m.Bevel(t1+d*.52,t2-d*.25,i,1.45,1.53,Bone,.89);
        m.Bevel(t2+d*.47,t3-i*.41,k,1.27,1.26,Ballast,.88);
        m.Bevel(t3+i*.51,t4,d,1.16,1.06,Joint,.79);
        if(fine)m.Bevel(t3+i*.01-d*.86,t4+i*.29-d*.83,k,.82,.39,AlloyEdge,.77);
    }
}
