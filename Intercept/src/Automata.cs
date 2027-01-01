namespace CadDustLab;
internal static partial class WorldArt
{
    private static IEnumerable<Patch> Machine(ActorView actor,V eye,Mesh m,V f,V r,V foot,int paint,int light,double stride,bool fine)
    {
        const int black=Servo,metal=SpindleInk,ceramic=HullTrim;
        bool heavy=actor.Suit==2,air=actor.Thrust;
        m.Gear=true;
        if(!actor.Hit)paint=HullTeal;
        if(air)stride=.08;
        double tier=actor.Suit==2?1.29:actor.Suit==1?1.08:actor.Suit==0?.79:1;
        if(actor.Suit==3){if(!actor.Hit)paint=0x30435F;light=0x82FFFF;}
        V pelvis=foot+Z*((heavy?38:35)-2*Math.Abs(stride)-(actor.Working?6:0))-f*2;
        V cage=pelvis+Z*17+f*4;
        V front=f,rail=r;
        if(actor.Throw.Active)cage+=CastTurn(actor.Throw,f,r,out front,out rail);
        m.Round(pelvis-r*8,pelvis+r*8,Z,4.8,5,black,.96);
        m.Round(pelvis,pelvis+Z*9,r,4.6,4.6,metal,.61);
        if(heavy)
        {
            V belt=pelvis+f*6.67;
            m.Bevel(pelvis-Z*4,pelvis+Z*3.4,r,5.34,6.26,paint,1.38);
            m.Stamp(belt,r,Z,f,paint,Servo,stackalloc (double,double)[]{
                (-6,3.18),(6,3.18),(3.72,-4.32),(1.84,-5.92),(-1.84,-5.92),(-3.72,-4.32)},.16,1.3);
            m.Bevel(belt-Z*4.11,belt+Z*2.88,r,1.04,.63,HullShadow,2.41);
            for(int sign=-1;sign<=1;sign+=2)
            {
                V edge=r*sign;
                m.Bevel(belt+Z*2.9+edge*1.52,pelvis+edge*11+Z*4.21+f*1.66,Z,1.25,1.31,HullTrim,1.22);
            }
        }
        Shell(m,cage,Z,front,rail,paint,light,actor.Suit,fine,actor.Working,actor.PodMask,air,actor.EdgeTime);
        bool specialist=actor.Medic||actor.Engineer;
        if(specialist)
        {
            V cap=cage+Z*17.64+f;
            int accent=actor.Medic?Surgical:SignalYellow;
            m.Bevel(cap+f*5.36+Z*.38,cap-f*4.86+Z*5.73,r,1.37,2.01,accent,.81);
            if(actor.Engineer)Lens(m,cap+f*6.92+Z*2.15,f,Z,1.77,0xFFCE94,fine);
        }
        bool edges=!heavy&&(actor.Suit==3||actor.Kit=="knife")&&!actor.Throw.Active&&!actor.Working&&actor.CareGoal==null;
        for(int s=-1;s<=1;s+=2)
        {
            V side=r*s;
            double swing=stride*s,raise=actor.Speed<8?0:Math.Max(0,s*Math.Cos(actor.WalkPhase*Math.Tau))*6;
            V hip=pelvis+side*(heavy?8.21:5.86);
            V toe=foot+side*(heavy?13.73:actor.Suit==1?12.17:11.77)+Z*(3+raise)+f*(s*3+10*swing);
            V knee=hip+side*(heavy?3.39:3.47)-Z*((heavy?15.22:14.26)-raise*.42)+f*((heavy?4.81:3.21)+swing*5);
            if(actor.Throw.Active)CastStep(actor.Throw,s,f,r,actor.Speed,ref knee,ref toe);
            if(air)
            {
                double step=s>0?1:0;
                // The knee is the only bend in each leg. Project a fixed-length
                // thigh and shin as the boot trails the descending hip.
                knee=hip+(side*.17+f*(.19+.44*step)-Z).Unit*15.8;
                toe=knee+(side*.08-f*(.27+.25*step)-Z).Unit*18.8;
            }
            if(actor.Knock is {Caught:true})m.SurfaceId=GripPiece-(s<0?3:4);
            Strut(m,hip,knee,toe,side,f,r,actor.Suit,paint,light,fine,air);
            if(actor.Knock is {Caught:true})m.SurfaceId=GripPiece-(s<0?1:2);
            var pivot=cage+rail*s*(actor.Suit==0?10:actor.Suit==2?18.52:13)+Z*2;
            ShoulderPlate(m,pivot,f,side,r,actor.Suit,paint,light,fine);
            if(specialist)
            {
                RolePlate(m,actor,pivot,f,r,s,fine);
                FieldGuard(m,actor,knee,toe+Z*10-f*6,f,r,actor.Suit==2?9:4.15,fine);
            }
            var hinge=pivot+side*3-Z*12-f*3;
            var tip=actor.Working?foot+f*17+side*4+Z*20:cage+side*10+f*14-Z*(s>0?2:6);
            bool ready=!actor.Working&&actor.CareGoal==null&&actor.DressingPoint==null&&!actor.Throw.Active;
            if(ready&&actor.Suit==0)
            {
                hinge=pivot+side*2.61-Z*11.51-f*(3.46+swing*3.1);
                tip=hinge+f*(s>0?8.41:4.7)-Z*(s>0?7.18:10.63)+side*(s>0?2.16:1.04);
            }
            if(ready&&actor.Suit==1)
            {
                tip=cage+side*(s>0?6.38:9.1)+f*(s>0?13.76:15.74)-Z*(s>0?5.77:9.7);
                hinge+=f*(s>0?1.84:5.47);
            }
            if(actor.CareGoal!=null)
            {
                hinge+=f*8;
                tip=DeviceAnchor(actor,foot,f)+side*4;
            }
            if(actor.Throw is {Active:true} pose)
                CastArm(m,pose,s,foot,f,r,0,true,fine,pivot,ref hinge,ref tip);
            double beat=EdgeBeat(actor.EdgeKit,s,actor.LeftEdge,actor.EdgeMotion);
            if(edges&&actor.Suit==3&&actor.EdgeKit==0)
            {
                WristEdge(m,pivot,side,f,r,s,swing,beat,light,fine,actor.EdgeTime);
                continue;
            }
            if(edges)
            {
                if(actor.Suit==3)
                {
                    hinge=pivot+side*4.1-Z*11.87-f;
                    tip=hinge+side*2.46+f*5-Z*10.5;
                }
                hinge+=side*2+f*(2-swing*4);
                if(actor.Suit!=3)tip+=side*5+f*(2-swing*6)-Z*(3+swing*3);
                hinge+=f*(6*beat)-side*(2*beat);
                tip+=f*((actor.EdgeKit==1?14:10)*beat)-side*((actor.EdgeKit==2?16:6)*beat)+Z*(beat*6);
            }
            if(heavy)MotionLink(m,pivot,side,f,5.75,5.71,light,fine);
            else MotionLink(m,pivot,side,f,4.96*tier,4.38*tier,light,fine);
            m.Part(pivot,hinge,r,3.3*tier,3.3*tier,metal,.65);
            if(heavy&&!actor.Working&&!actor.Throw.Active&&actor.CareGoal==null&&actor.DressingPoint==null)
            {
                bool right=s>0;
                double kick=right?actor.GunMotion.Kick:actor.Arm.Kick;
                double aim=kick>0?1:Math.Clamp(1-actor.Carry,0,1);
                var joint=hinge+f*(4.53+3.33*aim)+side*2.15-Z*(1.76-aim*3.13);
                m.Bevel(pivot-Z*2,joint,r,5.24,5.27,paint,.81);
                MotionLink(m,joint,side,f,4.72,5.27,light,fine);
                double low=air?(right?.14:.24):right?.67:.88;
                var axis=(f+side*.025-Z*(low*(1-aim))).Unit;
                FlightGun(m,joint-axis*kick,axis,side,r,paint,light,right,actor.GunMotion.Rotor);
                continue;
            }
            if(actor.Suit==0&&ready)
            {
                V line=(tip-hinge).Unit;
                m.Round(hinge,tip,r,1.71,1.94,black,.84);
                m.Bevel(hinge+line*2.5,tip-line*2.89,r,2.4,2.46,paint,.89);
                m.Bevel(hinge+line*3.23+side*1.54,tip-line*2.95+side*1.68,r,1.11,1.53,ceramic,.75);
                m.Round(tip-line*2.24,tip-line*.79,r,2.09,2.09,metal);
                MotionLink(m,hinge,side,f,2.39,2.2,light,fine);
                m.Bevel(tip-line*1.08,tip+line*1.44,r,2.16,2.46,Servo);
                for(int digit=-1;digit<=1;digit++)
                {
                    var d=tip+line+side*(digit*1.46);
                    m.Round(d,d+line*2.21,r,.65,.7,Polished,.89);
                    m.Part(d+line*2.2,d+line*2.46+f*1.41,r,.57,.67,black,.69);
                }
                if(s<0)continue;
            }
            else
            {
            m.Part(hinge,tip,r,3.1*tier,3.6,black,.93);
            m.Part(hinge+side*2,tip+side*2,r,2.5,3.9,paint,.77);
            MotionLink(m,hinge,side,f,2.75*tier,3.5*tier,light,fine);
            if(actor.Suit==1)m.Bevel(hinge+side*2.5,tip+side*2.21,r,2.29,4.35,HullTrim,.72);
            }
            if(edges)
            {
                V roll=actor.EdgeKit==0?(f+side*(.21-beat*.43)-Z*.41).Unit:f;
                V transverse=roll.Cross(Z).Unit;
                EdgeMount(m,actor.EdgeKit,s,tip,roll,transverse,light,fine,actor.EdgeTime,beat);
                continue;
            }
            if(actor.Throw.Active)continue;
            if(actor.Working||s<0)
            {
                for(int k=-1;k<=1;k+=2)m.Part(tip+Z*(k*2),tip+f*6+Z*(k*.55),r,1.8,1.6,ceramic,.28);
                continue;
            }
            var plan=WeaponMesh.Get(actor.Model,actor.Paint,true);
            int lod=fine?2:0;
            var previous=m.Dye;m.Dye=null;m.Gear=false;
            V bearing=actor.Suit==0?(f*.71+side*.14-Z*.82).Unit:(f*.41-r*.92-Z*.24).Unit;
            if(actor.GunMotion.Kick>0||actor.Working||actor.CareGoal!=null)bearing=f;
            var grip=bearing.Cross(Z).Unit;
            FitWeapon(m,plan,tip-bearing*10,bearing,grip,actor.GunMotion,lod,true,actor.Attachments,actor.Launcher);
            m.Dye=previous;m.Gear=true;
        }
        if(actor.Throw.Active)SlingDuringCast(m,actor,cage+r*10+f*4-Z*2,cage,f,r,true,fine);
        return m.Sorted(specialist||(eye-cage).Length<250);
    }
}
