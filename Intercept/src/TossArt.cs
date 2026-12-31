namespace CadDustLab;

internal static partial class WorldArt
{
    private static double CastEase(double t)
    {
        t=Math.Clamp(t,0,1);
        return t*t*(3-2*t);
    }

    // Plant the free foot. Transfer weight onto the back leg, then lead
    // with the shoulder as the hand accelerates past the helmet.
    private static V CastTurn(LobPose pose,V f,V r,out V face,out V across)
    {
        double arc=CastEase(pose.Swing/.59);
        double wind=CastEase((pose.Wind-.41)/.59)*(1-arc);
        double lean=arc*(1-CastEase((pose.Swing-.63)/.37));
        double turn=(.53*wind-.36*lean)*(pose.Left?-1:1);
        face=f*Math.Cos(turn)+r*Math.Sin(turn);
        across=r*Math.Cos(turn)-f*Math.Sin(turn);
        return f*(4.4*lean-3.1*wind)-Z*(1.9*lean+wind);
    }

    private static void SlingDuringCast(Mesh mesh,ActorView actor,V normal,V chest,V f,V r,bool machine,bool detail)
    {
        var weapon=WeaponMesh.Get(actor.Model,actor.Paint,machine);
        var pose=actor.Throw;
        if(weapon.Blade)return;
        // The carried weapon stays on its sling and returns on the same side.
        double lower=CastEase(pose.Lift)*(1-CastEase((pose.Swing-.55)/.45));
        int side=pose.Left?-1:1;
        V hold=chest+f*(actor.Suit==2?18:13)+r*(side*8.6)-Z*(weapon.Hip?3:6);
        V anchor=normal+(hold-normal)*lower;
        V along=(f*(1-lower*.76)-r*(side*.66*lower)-Z*(.82*lower)).Unit;
        V lateral=along.Cross(Z).Unit;
        if(lower>.12)
        {
            V hook=chest+r*(side*8)+Z*3;
            mesh.Part(hook,anchor+along*6,r,1.08,.54,0x263244);
        }
        FitWeapon(mesh,weapon,anchor,along,lateral,actor.GunMotion,detail?2:0,machine,actor.Attachments,actor.Launcher);
    }

    private static void CastStep(LobPose pose,int side,V f,V r,double speed,ref V knee,ref V foot)
    {
        // Respect the walk cycle when moving. At rest open the stance and
        // advance the foot on the opposite side to the throwing shoulder.
        double mobile=1-CastEase(speed/65);
        double move=CastEase(pose.Wind/.9)*(1-CastEase((pose.Swing-.52)/.48))*mobile;
        bool lead=(side>0)==pose.Left;
        double height=4*move*(1-move);
        foot+=(f*(lead?14:-7)+r*(side*2.7))*move+Z*height*(lead?3:1.6);
        knee+=(f*(lead?9:-2)+r*(side*2.1)-Z*(lead?2:.4))*move+Z*height;
    }

    private static void CastArm(Mesh mesh,LobPose pose,int side,V feet,V f,V r,double bob,
        bool machine,bool detail,V shoulder,ref V elbow,ref V wrist)
    {
        bool leading=side==(pose.Left?-1:1);
        V right=pose.Left?r*(-1):r;
        double lift=CastEase(pose.Lift);
        bool hasPin=pose.Kind==Payload.Fragment;
        double pin=hasPin?CastEase((pose.Pin-.27)/.73):0;
        double wind=hasPin?CastEase((pose.Wind-.56)/.44):CastEase(pose.Wind);
        double cast=CastEase(pose.Swing/LobPose.Launch);
        double follow=CastEase((pose.Swing-LobPose.Launch)/.28);
        double back=CastEase((pose.Swing-.69)/.31);
        V Point(double x,double y,double h)=>feet+right*x+f*y+Z*(h-bob);
        V Blend(V a,V b,double t)=>a+(b-a)*t;
        V goal,palm=default;
        if(leading)
        {
            // Lift from the belt, present the pin to the other hand, then
            // describe an overhead arc rather than cutting through the head.
            V grip=Blend(Point(13,9,37),Point(5,20,54),lift);
            grip=Blend(grip,Point(21,-13,74),wind)+right*(5*Math.Sin(wind*Math.PI));
            V socket=feet+Z*64+LobPose.Socket(f,right);
            grip=Blend(grip,socket,cast)+Z*(10*Math.Sin(Math.PI*cast));
            grip=Blend(grip,Point(1,35,51),follow);
            palm=grip;
            goal=grip-f*3.1-Z*(2.5+1.1*cast)+right*(1.3*(1-cast));
            if(!pose.Released)
                new Gear(mesh,grip,right,Z,.46,detail?1:0).Grenade(machine,pose.Kind,pose.Pin);
        }
        else
        {
            var pull=Point(-1.6-8*pin,18,57+2*pin);
            goal=Blend(Point(-10,16,42),pull,hasPin?lift:0);
            goal=Blend(goal,Point(-11,30,55),wind);
            goal=Blend(goal,Point(-17,5,39),cast);
            goal=Blend(goal,Point(-17,-5,37),follow);
        }
        // Two links of a fixed length clamped to the reachable sphere.
        // The elbow pole moves outwards during the backswing.
        V axis=(goal-shoulder).Unit;
        double length=Math.Min(31.3,(goal-shoulder).Length);
        V pole=r*side*(leading?.75:.54)-Z*(leading?1.12:.9)-f*.58;
        V bend=(pole-axis*axis.Dot(pole)).Unit;
        double half=length*.5;
        V joint=shoulder+axis*half+bend*Math.Sqrt(16*16-half*half);
        double weight=(leading?1:lift)*(1-back);
        wrist=Blend(wrist,shoulder+axis*length,weight);
        elbow=Blend(elbow,joint,weight);
        if(!leading)palm=wrist+f*3.7+Z*1.1;
        if(pose.Released)palm=Blend(wrist+f*3.8+Z*3.2,wrist+f*4,follow);
        CastGlove(mesh,wrist,elbow,palm,f,leading?right:right*(-1),pose,machine,detail,leading);
    }

    private static void CastGlove(Mesh mesh,V wrist,V elbow,V ball,V f,V r,LobPose pose,
        bool machine,bool detail,bool gripping)
    {
        const int carbon=0x18283B;
        int pad=machine?0xC0E3E4:0x344E67;
        int top=machine?0x86FFDE:0x557992;
        var axis=(wrist-elbow).Unit;
        mesh.Round(wrist-axis*3.7,wrist+axis*.3,r,3.8,3.1,carbon,.87);
        mesh.Round(wrist-axis*3.4,wrist-axis*2.25,r,3.85,3.2,machine?0x32C7BB:0xD78636);
        if(!gripping)
        {
            double reach=CastEase(pose.Wind)* (1-CastEase(pose.Swing/.55));
            mesh.Bevel(wrist,ball,r,2.77,1.66,carbon,1.06);
            if(!detail)return;
            mesh.Part(wrist+Z*1.4,ball+Z*1.5,r,2.3,.52,pad);
            int n=machine?2:4;
            for(int i=0;i<n;i++)
            {
                double lateral=(i-(n-1)*.5)*(machine?2.96:1.44);
                V a=ball+r*lateral;
                V b=a+f*(1.9+reach)+r*(lateral*reach*.17);
                double w=machine?1.13:.66;
                mesh.Round(a,b,Z,w,w,carbon);
                mesh.Round(b,b+f*(.74+1.6*reach)-Z*(1.45-reach),r,w,w,machine?pad:0x243A4F,.76);
            }
            mesh.Part(wrist-r*2,ball-r*2.6-Z*1.2,f,1.12,1.25,carbon);
            return;
        }
        // Opposed fingers hug the case, then extend towards the target.
        double spread=pose.Released?1:CastEase((pose.Swing-.33)/.2);
        V root=ball-f*2.51+r*2.7;
        mesh.Bevel(wrist-axis*1.7,root+Z*.38,r,2.3,1.64,carbon,1.14);
        mesh.Round(root-Z*2.12,root+Z*2.23,r,1.27,1.74,pad);
        if(!detail)return;
        mesh.Part(root+r*1.18-Z*1.45,root+r*1.18+Z*1.61,f,1.38,.42,top);
        int digits=machine?2:4;
        for(int i=0;i<digits;i++)
        {
            double z=(i-(digits-1)*.5)*(machine?3.2:1.46);
            V a=root+Z*z;
            V b=ball+r*(3.52+spread*.46)+f*.34+Z*z;
            V c=ball+r*(2.16+spread*1.82)+f*2.94+Z*(z+spread*.51);
            V d=ball+r*(.08+spread*3.3)+f*(3.74+spread*1.51)+Z*(z+spread*1.13);
            double w=machine?1.1:.68;
            mesh.Round(a,b,Z,w,w+.14,carbon);
            mesh.Round(b,c,Z,w,w+.14,pad,.96);
            mesh.Round(c,d,Z,w*.93,w,machine?top:carbon,.8);
        }
        V thumb=ball-r*3.1-f*2.22+Z*.87;
        mesh.Round(wrist,thumb,Z,1.17,1.28,carbon);
        mesh.Round(thumb,thumb+f*3+Z*1.61-r*spread,Z,.94,1.13,pad,.86);
    }

    // One articulated hand around the shell and a second one on the pull ring.
    // The local axes follow the wrist, including during the overhead swing.
    internal static void PalmGrenade(List<ScreenPolygon> list,CombatSnapshot game)
    {
        var pose=game.BeltGrenades.Hand;
        bool east=Armory.Machine(game);
        const int graphite=0x172535,liner=0x223447;
        int plate=east?0xD5E8EB:0x455F7B,upper=east?0xF1FEFF:0x6786A1;
        int sleeve=east?0x1B4550:0x2F4F70,accent=east?0x5CFFE1:0xFB8C3A;
        double Ease(double k){k=Math.Clamp(k,0,1);return k*k*(3-2*k);}
        double raise=Ease(pose.Lift),pin=pose.Kind==Payload.Fragment?pose.Pin:0;
        double carry=pose.Kind==Payload.Fragment?Ease((pose.Wind-.51)*2.1):Ease(pose.Wind);
        double reach=Ease(pose.Swing/.59),drop=Ease((pose.Swing-.53)/.47);
        double gait=Math.Min(.85,game.MoveSpeed/340),tick=game.WalkPhase;
        double x=15.4+5.7*carry-reach*18.6+drop*6+gait*Math.Sin(tick);
        double y=37.6-5.8*carry+reach*18+drop*3;
        double h=-11.54-22*(1-raise)+2.05*carry+reach*12.7-drop*44+gait*.56*Math.Cos(tick*2);
        V grip=new(x,y,h);
        double a=.23+.17*carry+.34*drop;
        V r=new(Math.Cos(a),0,Math.Sin(a)),u=new(-Math.Sin(a),0,Math.Cos(a)),f=new(0,1,0);
        const double scale=.505;
        V At(double side,double depth,double up)=>grip+(r*side+u*up+f*depth)*scale;
        var m=new Mesh(default,-6116,pivot:grip);
        bool letGo=pose.Released;
        if(!letGo)new Gear(m,grip,r,u,scale,2).Grenade(east,pose.Kind,pin);

        void Sleeve(V elbow,V wrist,V lateral)
        {
            V d=wrist-elbow;
            m.Bevel(elbow,wrist,lateral,5.63,5.15,sleeve,.69);
            m.Bevel(elbow+d*.39,elbow+d*.61,lateral,4.87,4.58,plate,.91);
            m.Bevel(elbow+d*.61,elbow+d*.65,lateral,4.52,4.27,upper);
            m.Bevel(elbow+d*.67,elbow+d*.8,lateral,4.57,4.27,graphite,.95);
            m.Bevel(elbow+d*.75,elbow+d*.8,lateral,4.58,4.28,accent,.96);
            m.Bevel(elbow+d*.81,wrist+d*.028,lateral,4.28,3.98,liner,.82);
        }
        void Joint(V p,V q,V side,double w,double ht,int color,double tip=.9)
        {
            var v=(q-p)*.08;
            m.Round(p-v,q+v,side,w,ht,color,tip,true);
        }
        // The wrist stays underneath the palm. Fingers curl around separate
        // latitudes of the shell. Their tips are opposed by the thumb.
        V root=At(6.6,-1.7,-10.54);
        Sleeve(new(28,14,-29),root,r);
        m.Bevel(root,At(6.84,4.3,.51),u,3.18,3.47,liner,.91);
        m.Bevel(At(6.33,1,-7.59),At(9.61,1.9,3.12),f,3.49,2.38,graphite,.82);
        m.Bevel(At(10.73,-1.32,-5.7),At(12.88,-1.1,2.3),f,1.96,.71,plate,.81);
        double open=Ease((pose.Swing-.385)*5.82);
        for(int i=0;i<4;i++)
        {
            double z=3.51-i*3.13;
            double radius=(pose.Kind==Payload.Skip?9.4:east?8.45:8.31)-(i==3?.92:.08);
            double bend=i<2?1:.92;
            double w=i==3?.74:.825;
            V p=At(8,5.45,z-1.6),q=At(-1.6,8.52,z+.36+open*4.2);
            V k=At(-radius,3.6+open*10,z+.17+open*7.2);
            V t=At(-radius-.16-open*3,-2.14+open*20,z-.46+open*12.3);
            V end=At(-radius+3.01-open*5,-6.61*bend+open*28,z-.98+open*14.1);
            Joint(p,q,u,w,.99,liner);
            Joint(q,k,u,w,.96,graphite);
            Joint(k,t,u,w,.95,liner,.94);
            Joint(t,end,u,w,.91,graphite,.81);
            if(!east&&i==3)continue;
            m.Bevel(k-r*.85+(t-k)*.08,t-r*.79,u,w*.76,.24,plate,.86);
            m.Bevel(t-r*.56-f*.42,end-r*.31-f*.56,u,w*.72,.23,east?upper:plate,.71);
        }
        // Thumb along the right cheek of the shell. Keep the centre exposed.
        V thenar=At(8.7,-4.8,-5.14),thumb=At(9.13,-6.02,1.45),pad=At(5.85+open*5.31,-6.98,6.23+open*2.7);
        Joint(At(6.6,-2.9,-8.7),thenar,f,2.48,2.11,liner);
        Joint(thenar,thumb,r,1.63,1.37,graphite,.81);
        Joint(thumb,pad,r,1.27,1.21,liner,.76);
        m.Bevel(thenar-f*1.14,thumb-f*1.08,r,1.02,.39,plate,.76);
        m.Bevel(thumb-f*1.17,pad-f*.94,r,.78,.28,upper,.7);
        m.Bevel(thenar-f*1.57,thenar-f*1.57+u*.36,r,.71,.13,accent);

        if(pin>.005&&pin<1)
        {
            double inHand=Ease(pin/.27),shift=Math.Clamp((pin-.27)/.73,0,1);
            double leave=Ease((pin-.7)/.30);
            V ring=At(-5.84-shift*19,east?5.4:3.64,9.1+shift*4.8);
            V index=ring-r*(3.25+32*(1-inHand)+12*leave)-f*(3.28+11*leave)-u*(21*(1-inHand)+30*leave);
            V palm=index-r*6.79-u*4.28-f*4.26;
            Sleeve(new(-24,17,-24),palm,u);
            m.Bevel(palm,palm+r*4.51+u*1.81,u,3.44,2.48,graphite,.91);
            m.Bevel(palm-f*2.13,palm+r*3.34+u*1.48-f*2.13,u,2.34,.62,plate,.84);
            V joint=index-r*2.4+u*1.37;
            Joint(palm+r*2+u*3,joint,u,1.18,1.14,graphite);
            Joint(joint,index+u*.62,u,1.02,1.05,liner);
            Joint(index,index+f*3.61,u,.8,.91,graphite);
            m.Bevel(joint+u*.9,index+u*1.47,f,.77,.27,plate);
            for(int i=0;i<3;i++)
            {
                V q=palm+u*(1.71-i*1.91)+r*4.22;
                V tip=q+r*(1.65-i*.39)+f*1.83;
                Joint(q-r*1.57,tip,u,.97,1.01,liner);
                Joint(tip,tip-r*1.12+f*1.62-u*.34,u,.89,.92,graphite);
                m.Bevel(q-f*.89-r*.79,tip-f*.82,u,.76,.35,plate,.84);
            }
            Joint(palm+f*1.94,palm+f*4.27+r*4.1,u,1.28,1.34,liner);
            Joint(palm+f*4.27+r*4.1,index-u*1.72+f*1.44,u,1.11,1.15,graphite);
        }
        double mirror=game.LeftHanded?-1:1;
        V Screen(V p)=>new(mirror*p.X*690/p.Y,p.Z*690/p.Y,0);
        foreach(var part in m.Sorted(true))
            ViewModels.AddPanel(list,new(Array.ConvertAll(part.Points,Screen),part.Color,part.FaceId));
    }
}
