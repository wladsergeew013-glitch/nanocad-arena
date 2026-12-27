namespace CadDustLab;
internal static partial class WorldArt
{
    // Axis along the grip points from the little finger towards the guard.
    // The wrist stays behind the knuckles in the same right-handed frame
    // in the hand camera, on a soldier and on the turntable.
    private readonly record struct CutPose(V Hand,V Forward,V Lateral,GripFrame Frame,double Reach,double Pass);
    private static CutPose DirectGrip(WeaponMotion motion,V origin,V x,V y,bool first)
    {
        double t=1-motion.Kick;
        double Ease(double start,double end)
        {
            double u=Math.Clamp((t-start)/(end-start),0,1);
            return u*u*(3-2*u);
        }
        double wind=Ease(0,.16)-Ease(.16,.36);
        double reach=Ease(.14,.41)-Ease(.50,.93);
        double pass=Ease(.36,.63)-Ease(.63,1);
        double settle=Ease(.56,.78)-Ease(.78,1);
        double shift=-6.1*reach-11.9*pass+2.25*wind;
        double push=7.6*reach-1.6*wind+2.6*pass;
        double rise=5.96*reach-1.82*pass+1.25*wind-1.1*settle;
        var center=first?new V(14.86+shift,19.8+push,-10.58+rise):
            origin+x*(8.4+.84*shift)+y*(16.8+.76*push)+Z*(48.6+rise);
        double yaw=-1.195+.72*reach-.27*pass+.23*wind+.15*settle;
        double slope=.105+.091*reach-.34*pass+.17*wind-.092*settle;
        var lateral=x*Math.Cos(yaw)-y*Math.Sin(yaw);
        var along=(y*Math.Cos(yaw)+x*Math.Sin(yaw))*Math.Cos(slope)+Z*Math.Sin(slope);
        var up=lateral.Cross(along);
        double roll=.62+.13*reach+.48*pass+.18*wind;
        var knuckles=lateral*Math.Cos(roll)+up*Math.Sin(roll);
        var palm=new GripFrame(center,along,knuckles,knuckles.Cross(along));
        return new(center,along,lateral,palm,reach,pass);
    }
    private static void GuardHand(Mesh m,V wrist,V forward,V side,bool detail)
    {
        const int cloth=0x20344D,pad=0x476A8B;
        V hand=wrist+forward*4+side*1.2+Z*.8;
        m.Round(wrist-forward,hand,side,2.88,2.27,cloth,1.08,detail);
        if(!detail){m.Round(hand,hand+forward*3,side,3.07,1.71,pad,.7);return;}
        m.Bevel(wrist+Z*1.92,hand+Z*1.91,side,2.31,.74,pad);
        m.Round(wrist+side*2,hand+side*4.75-Z,forward,1.18,1.47,cloth,.7);
        for(int j=0;j<4;j++)
        {
            V a=hand+side*(2.25-1.54*j),b=a+forward*(3.28-.34*j)+side*(1.12-.46*j);
            m.Round(a-forward*.7,b,side,.88,1.1,pad,.81);
            m.Round(b-forward*.17,b+forward*1.12-Z*1.53,side,.72,.92,cloth,.71);
        }
    }

    // One rigid blade held in a bent right wrist. The off hand has its own
    // shoulder target so it can recover independently through the strike.
    private static ScreenPolygon[] KnifeView(WeaponMesh weapon,WeaponMotion motion,out V tip)
    {
        const int cuff=0x20344D,cloth=0x213044,rubber=0x131E2D,pad=0x365574,armor=0x53789C,
            trim=0xD5763D,light=0xADC7D5;
        V x=new(1,0,0),y=new(0,1,0);
        var cut=DirectGrip(motion,default,x,y,true);
        var fist=cut.Hand;var along=cut.Forward;var right=cut.Lateral;var up=right.Cross(along);
        double drive=cut.Reach+.74*cut.Pass;
        V zero=fist-along*14.77;
        V P(double d,double z,double s=0)=>zero+along*d+up*z+right*s;
        Mesh hand=new(default,-6110,pivot:fist);
        Mesh left=new(default,-6111,pivot:new(-12,23,-11));
        FitWeapon(hand,weapon,zero,along,right,motion,2,false);
        void SleeveBand(Mesh m,V elbow,V wrist)
        {
            V b=wrist-elbow;
            void Ring(double a,double c,double radius,int color,double tip=1)=>m.Round(elbow+b*a,elbow+b*c,x,radius,radius*.92,color,tip,true);
            Ring(0,.61,4.87,cuff,.91);
            Ring(.604,.68,4.54,armor,.99);
            Ring(.68,.705,4.48,light);
            Ring(.705,.76,4.39,rubber);
            Ring(.76,.87,4.28,pad,.96);
            Ring(.87,.916,4.19,trim,.94);
            Ring(.916,1.04,3.98,rubber,.77);
        }
        // Dorsum toward the viewer. The fingers curl away, over the handle.
        var glove=cut.Frame;
        SleeveBand(hand,new(21.3-7*cut.Reach-8.8*cut.Pass,9+3.1*cut.Reach,-19.54-3.1*cut.Pass),glove.Wrist);
        Fist(hand,glove,true);
        // The relaxed left hand opens towards the centre of the frame.
        V heel=new(-15.27-2.6*drive,19.92,-12.58-2.55*drive);
        SleeveBand(left,new(-19.1,10.43,-18.34),heel);
        V reach=new V(.56,.8,.21).Unit;
        V span=reach.Cross(Z).Unit;
        V N(double at,double s,double z)=>heel+reach*at+span*s+Z*z;
        left.Round(N(-1.35,0,0),N(3.82,0,.33),span,3.02,2.12,cloth,1.13,true);
        left.Bevel(N(.18,-.13,1.3),N(3.69,-.09,1.76),span,2.77,.98,pad,.93);
        left.Bevel(N(.25,-.13,2.14),N(2.84,-.09,2.43),span,2.18,.27,armor,.79);
        left.Part(N(.46,-.13,2.4),N(.92,-.13,2.56),span,1.77,.1,trim);
        for(int i=0;i<4;i++)
        {
            double s=2.24-i*1.47;
            double length=i switch{0=>4.65,1=>4.97,2=>4.36,_=>3.37};
            V a=N(3.49,s,.67),b=N(3.69+length*.52,s*1.32,1.16-.27*i);
            V c=N(3.6+length*.89,s*1.52,.74-.29*i),d=N(3.61+length,s*1.66,-.3-.27*i);
            left.Round(a,b,span,.84,.96,cloth,.82,true);
            left.Round(a+Z*.68,b+Z*.54,span,.75,.49,pad,.8,true);
            left.Round(b-(b-a)*.06,c,span,.71,.75,rubber,.88,true);
            left.Round(b+Z*.38,c+Z*.35,span,.59,.44,pad,.92);
            left.Round(c-(c-b)*.12,d,span,.65,.72,cloth,.65,true);
        }
        V thumb=N(2.43,4.12,-.78);
        left.Round(N(.34,.67,.15),thumb,reach,1.66,1.63,pad,.84,true);
        left.Round(thumb-span*.32,N(3.97,5.25,-.74),Z,1.17,1.21,cloth,.77,true);
        left.Round(N(3.73,5.1,-.72),N(4.91,5.18,-.26),span,.95,.95,pad,.78,true);
        V Project(V p)=>new(575*p.X/p.Y,575*p.Z/p.Y,0);
        tip=Project(P(33,1.32));
        var polygons=new List<ScreenPolygon>(420);
        foreach(var part in left.Sorted(true).Concat(hand.Sorted(true)))
        {
            var a=Array.ConvertAll(part.Points,Project);
            if(a.Any(v=>v.Y>=-550)&&a.Any(v=>Math.Abs(v.X)<960))polygons.Add(new(a,part.Color,part.FaceId));
        }
        return polygons.ToArray();
    }
}
