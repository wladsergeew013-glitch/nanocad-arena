namespace CadDustLab;
internal static partial class WorldArt
{
    // All plates are attached to a central articulated bearing. Use the same
    // chassis on the walk cycle and after the spine has tipped over.
    private static void Shell(Mesh m,V cage,V up,V look,V across,int paint,int light,int tier,bool fine,bool working)
    {
        if(tier==3){m.Prism(cage,up,look,across,fine,paint==0xFFCE94);return;}
        const int carbon=0x122334,alloy=0x4C657C,ivory=0xBEDCE4;
        double width=tier==2?15.6:tier==1?12.4:8.4;
        var core=cage+up*2;
        m.Round(cage-up*13,cage-up*4,across,4.4,4.5,carbon,1.72);
        m.Round(cage-up*9,cage-up*7,across,7,6,light);
        m.Round(cage-up*6,core+up*4,across,width*.72,7.1,alloy,1.38);
        m.Round(core+up*4,core+up*10,across,width,9,paint,.56);
        m.Part(cage-look*8-up*3,cage-look*9+up*6,across,width*.63,2.4,carbon,.87);
        m.Part(cage-look*11+up,cage-look*11+up*3,across,width*.49,.65,light);
        var socket=core+up*8+look*2;
        if(tier==0)
        {
            // Light runner. Tall mast with a swept crown and a vertical slit.
            var mast=socket+look*.9;
            m.Part(mast-up*4,mast+up*11,across,3.8,4,carbon,.69);
            m.Part(mast+up*7+look*4,mast+up*10-look*5,across,4.9,3.4,ivory,.74);
            m.Part(mast+look*5.1-up,mast+look*5.8+up*6,across,1.5,1.7,light,.79);
            m.Part(core+look*7-up*4,core+look*8+up*5,across,1.1,1.4,light,1.7);
        }
        else if(tier==1)
        {
            // The line chassis has a flush horizontal optical bar and two
            // swept armour cheeks, with a bright split down the breastplate.
            m.Part(socket-up*4,socket+up*8,across,10,6,carbon,.84);
            m.Part(socket+up*7-look*2,socket+up*10-look*2,across,9.9,7.6,paint,.75);
            m.Part(socket+up*6+look*6,socket+up*8+look*6,across,10.4,3,ivory,.93);
            m.Part(socket+up*2+look*6,socket+up*4.5+look*6,across,8.4,1.4,light,.9);
            m.Part(socket+look*6-up,socket+look*6+up*2,across,5.6,2.1,alloy,1.47);
            if(fine)m.Part(socket+up*3+look*7.5,socket+up*3.7+look*7.5,across,6,.45,0xF5FFFF);
        }
        else
        {
            m.Round(socket-up*3,socket+up*6,across,7.8,7.6,carbon,1.14,fine);
            m.Round(socket+up*6,socket+up*11,across,9.1,8.5,ivory,.52,fine);
            var lens=socket+up*3+look*6;
            m.Round(lens,lens+look*3.1,across,7.6,7.4,paint,.86,fine);
            m.Round(lens+look*3.1,lens+look*4.4,across,5.9,5.9,carbon,.94,fine);
            m.Round(lens+look*4.4,lens+look*5.2,across,4.35,4.35,light,.8,fine);
            if(fine)m.Round(lens+look*5.2,lens+look*5.6,across,2.18,2.18,0xF5FFFF,.8);
        }
        for(int s=-1;s<=1;s+=2)
        {
            V side=across*s;
            var panel=core+side*(width*.69);
            m.Part(panel-up*5+look*4,panel+up*8+look*2,look,5.7,3.8,paint,.63);
            m.Part(panel-up*2+look*8,panel+up*4+look*7,across,1.4,1.6,light,.56);
            if(tier==0)
            {
                m.Part(panel+look*3-up*4,panel+side*2+look+up*7,across,1.7,3.8,ivory,.65);
            }
            if(tier==1)
            {
                m.Part(core+side*1.6+look*8-up*3,core+side*10+look*6+up*6,up,3,2,ivory,1.14);
                m.Part(core+side*1.5+look*10-up*4,core+side*10+look*8+up*5,up,1,.95,light);
                m.Part(socket+side*9-up*2,socket+side*11+up*6,look,5,2.3,paint,.55);
            }
            if(tier==2)
            {
                var pauldron=core+side*15;
                m.Round(pauldron-up*3,pauldron+up*9,look,9,7.8,paint,.94);
                m.Round(pauldron+up*8,pauldron+up*13,look,9.5,8,ivory,.63);
                m.Part(pauldron+look*9+up*2,pauldron+look*9+up*5,across,5,1.6,carbon);
                if(fine)for(int j=-1;j<2;j++)m.Part(pauldron+look*11+up*2.7+side*(3*j),pauldron+look*11+up*4.5+side*(3*j),across,.8,.5,light);
            }
            // Only a deployed builder gets external manipulators.
            if(!working)continue;
            var elbow=core+side*(width+6)-look*6+up*9;
            var claw=elbow+side+look*18-up*19;
            m.Part(core+side*7-look*5,elbow,look,2.3,1.6,carbon,.78);
            m.Part(elbow,claw,across,2.6,2.4,0xFFB338,.38);
            if(fine)
            {
                m.Round(elbow-side*2.7,elbow+side*2.7,up,3,3,alloy);
                m.Round(elbow+side*2.7,elbow+side*3,up,1.6,1.6,light);
                m.Part(claw,claw+look*2-up*4,across,1.2,1.7,ivory,.1);
            }
        }
    }

    private static IEnumerable<Patch> Machine(ActorView actor,V eye,Mesh m,V f,V r,V foot,int paint,int light,double stride,bool fine)
    {
        const int black=0x162638,metal=0x71899D,ceramic=0xBBD8E0;
        double tier=actor.Suit==2?1.39:actor.Suit==1?1.08:actor.Suit==0?.79:1;
        if(actor.Suit==3){if(!actor.Hit)paint=0x30435F;light=0x82FFFF;}
        V pelvis=foot+Z*(35-2*Math.Abs(stride)-(actor.Working?6:0))-f*2;
        V cage=pelvis+Z*17+f*4;
        V front=f,rail=r;
        if(actor.Throw.Active)cage+=CastTurn(actor.Throw,f,r,out front,out rail);
        m.Round(pelvis-r*8,pelvis+r*8,Z,4.8,5,black,.96);
        m.Round(pelvis,pelvis+Z*9,r,4.6,4.6,metal,.61);
        Shell(m,cage,Z,front,rail,paint,light,actor.Suit,fine,actor.Working);
        bool specialist=actor.Medic||actor.Engineer;
        if(specialist)FieldHelmet(m,actor,cage+Z*19+f*2,f,r,Z,fine);
        bool edges=(actor.Suit==3||actor.Kit=="knife")&&!actor.Throw.Active&&!actor.Working&&actor.CareGoal==null;
        for(int s=-1;s<=1;s+=2)
        {
            V side=r*s;
            double swing=stride*s,raise=actor.Speed<8?0:Math.Max(0,s*Math.Cos(actor.WalkPhase*Math.Tau))*6;
            V hip=pelvis+side*6.6;
            V toe=foot+side*10+Z*(3+raise)+f*(s*3+10*swing);
            V knee=hip+side*5-Z*(11-raise*.42)+f*(10+swing*5);
            if(actor.Throw.Active)CastStep(actor.Throw,s,f,r,actor.Speed,ref knee,ref toe);
            V hock=toe+Z*10-f*6;
            m.Part(hip,knee,r,4.9*tier,5.4,paint,.62);
            m.Round(knee-r*4,knee+r*4,f,3.8,3.8,black);
            m.Part(knee,hock,r,3.9*tier,3.8,metal,.44);
            m.Part(hock,toe,r,2.5,2.4,black,.8);
            m.Part(toe-Z*2-f*2,toe+f*7,r,4.7,2.7,ceramic,.52);
            if(fine)
            {
                m.Round(knee+side*4,knee+side*4.8,f,2.45,2.45,light);
                m.Part(knee-f*3-side*2,hock-f*2-side*2,r,1.2,1.5,black,.61);
                m.Part(hip+side*3,hip+side*4+(knee-hip)*.68,r,2.3,4.4,ceramic,.71);
                m.Part(toe-Z*1.3,toe-Z*1.6-f*5,r,2,1.5,black,.42);
            }
            if(actor.Suit==2)
            {
                m.Part(knee+f*3,hock+f*3,r,7.1,4.8,paint,.72);
                m.Part(knee+f*7+Z*2,knee+f*8-Z*5,r,5,2.7,ceramic,.75);
                m.Part(hip+side*5,knee+side*5+Z*2,r,4.6,6.6,paint,.79);
            }
            var pivot=cage+rail*s*(actor.Suit==0?10:actor.Suit==2?17:13)+Z*2;
            if(specialist)
            {
                RolePlate(m,actor,pivot,f,r,s,fine);
                FieldGuard(m,actor,knee,hock,f,r,actor.Suit==2?9:4.15,fine);
            }
            var hinge=pivot+side*3-Z*12-f*3;
            var tip=actor.Working?foot+f*17+side*4+Z*20:cage+side*10+f*14-Z*(s>0?2:6);
            if(actor.CareGoal!=null)
            {
                hinge+=f*8;
                tip=DeviceAnchor(actor,foot,f)+side*4;
            }
            if(actor.Throw is {Active:true} pose)
                CastArm(m,pose,s,foot,f,r,0,true,fine,pivot,ref hinge,ref tip);
            double beat=EdgeBeat(actor.EdgeKit,s,actor.LeftEdge,actor.EdgeMotion);
            if(edges)
            {
                hinge+=side*2+f*(2-swing*4);
                tip+=side*5+f*(2-swing*6)-Z*(3+swing*3);
                hinge+=f*(6*beat)-side*(2*beat);
                tip+=f*((actor.EdgeKit==1?14:10)*beat)-side*((actor.EdgeKit==2?16:6)*beat)+Z*(beat*6);
            }
            m.Round(pivot-side*3,pivot+side*4,Z,5.6*tier,5.6*tier,black);
            m.Round(pivot+side*4,pivot+side*5,Z,4.5*tier,4.5*tier,paint);
            m.Part(pivot,hinge,r,3.3*tier,3.3*tier,metal,.65);
            m.Part(hinge,tip,r,3.1*tier,3.6,black,.93);
            m.Part(hinge+side*2,tip+side*2,r,2.5,3.9,paint,.77);
            if(fine)m.Round(pivot+side*5,pivot+side*5.5,Z,2.2,2.2,light);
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
            var previous=m.Dye;m.Dye=null;
            FitWeapon(m,plan,tip-f*10,f,r,actor.GunMotion,lod,true,actor.Attachments,actor.Launcher);
            m.Dye=previous;
        }
        if(actor.Throw.Active)SlingDuringCast(m,actor,cage+r*10+f*4-Z*2,cage,f,r,true,fine);
        return m.Sorted(specialist||(eye-cage).Length<250);
    }
}
