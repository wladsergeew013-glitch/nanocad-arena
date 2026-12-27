namespace CadDustLab;
internal static partial class WorldArt
{
    // One rigid blade held in a bent right wrist. The off hand has its own
    // shoulder target so it can recover independently through the strike.
    private static ScreenPolygon[] KnifeView(WeaponMesh weapon,WeaponMotion motion,out V tip)
    {
        const int cuff=0x20344D,cloth=0x213044,rubber=0x131E2D,pad=0x365574,armor=0x53789C,
            trim=0xD5763D,light=0xADC7D5;
        V x=new(1,0,0),y=new(0,1,0);
        double t=1-motion.Kick;
        // Wind up on the right, sweep across the centre and recover below the blade.
        double Ease(double x){x=Math.Clamp(x,0,1);return x*x*(3-2*x);}
        double drive=Ease((t-.12)/.35)*(1-Ease((t-.52)/.48));
        double cut=Math.Sin(t*Math.Tau)*Math.Sin(t*Math.PI);
        double wind=Ease(t/.13)*(1-Ease((t-.13)/.16));
        V fist=new(16.55+2.4*wind-16*drive+4.8*cut,23.2+6*drive-1.6*wind,-10.78+6.6*drive+4.7*cut);
        V along=new V(-.81+.46*drive+.33*wind,.59+.38*drive,.072+.33*cut+.18*wind).Unit;
        V right=new V(along.Y,-along.X,0).Unit,up=right.Cross(along);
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
        var knuckles=(right*.76+up*.65).Unit;
        var glove=new GripFrame(fist,along,knuckles,along.Cross(knuckles));
        SleeveBand(hand,new(21.3,9,-19.54),glove.Wrist);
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
