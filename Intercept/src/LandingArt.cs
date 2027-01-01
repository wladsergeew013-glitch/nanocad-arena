namespace CadDustLab;
internal static partial class WorldArt
{
    internal static void Footprint(ActorView actor,V eye,Action<Patch> add)
    {
        V ground=actor.Eye-Z*63.3;
        if(eye.Z<=ground.Z)return;
        double r=actor.Suit==2?23:actor.Suit==1?17:14.5;
        V a=new V(Math.Sin(actor.Heading),Math.Cos(actor.Heading),0)*(r*.71);
        V b=a.Cross(Z)*1.48;
        for(int i=0;i<2;i++)
        {
            var c=ground+Z*(i*.08);
            V ax=a*.73,bx=b*.73;
            add(new(new[]{c+a,c+ax+bx,c+b,c+bx-ax,c-a,c-ax-bx,c-b,c-bx+ax},0x122238,
                FaceId:-5219){Opacity=(byte)(i==0?56:76)});
            a*=.68;b*=.69;
        }
    }

    private sealed partial class Mesh
    {
        public void LandingShadow(V p,double radius,double height)
        {
            if(p.Z>eye.Z||(eye-p).Length>(radius>90?1250:980))return;
            int opacity=(int)(78*Math.Clamp(1-height/310,.14,1));
            for(int ring=0;ring<2;ring++)
            {
                var outline=Vertices(12);
                for(int i=0;i<outline.Length;i++)
                {
                    double a=i*Math.PI/6;
                    outline[i]=p+new V(Math.Cos(a),Math.Sin(a),0)*(radius*(1.04-ring*.33))+Z*(.73+.16*ring);
                }
                Add(outline,0x142334);surfaces[^1].Opacity=(byte)opacity;
            }
        }
    }

    // Same physical ground anchor for the descending shell, doors, legs
    // and finally the guard motor. The pilot camera stays on DropPod.Height.
    private static double EaseInOut(double t)
    {
        t=Math.Clamp(t,0,1);
        return t*t*(3-2*t);
    }
    private static double CargoHeight(double age,double floor,bool station=false)
    {
        if(age>=0)return age<.32?Math.Abs(Math.Sin(Math.PI*age/.16))*(station?1.7:4.7)*(1-age/.32):0;
        var t=Math.Clamp(-age/1.6,0,1);
        // Initial velocity, powered braking, then compression at contact.
        return Math.Max(0,Scene.DropCeiling-floor-(station?87:38))*(t*.18+.82*t*t*(2-t));
    }

    private static void LandingZone(Mesh m,V site,PlumeView air,double age,double scale,bool snow,int tint)
    {
        if(age>.85)return;
        double rise=EaseInOut((age+.42)/1.07);
        double radius=scale*(43+48*rise);
        if(age<.24)for(int i=0;i<16;i++)
        {
            double a=i*Math.PI/8;
            V d=new(Math.Cos(a),Math.Sin(a),0),u=Z.Cross(d);
            V anchor=site+d*radius+Z*1.35;
            var w=(i%4==0?6.6:2.4)*scale*(1-EaseInOut(age/.24));
            m.Part(anchor-u*w,anchor+u*w,Z,1.1,scale*(i%4==0?2.3:1.2),i%4==0?0xFFF9E5:tint);
        }
        if(age<-.42)return;
        int n=scale<.9?8:13;
        for(int i=0;i<n;i++)
        {
            double u=(age+.41-(i%4)*.062)/1.03;
            if(u<=0||u>=1)continue;
            double a=6.283*i/n+.16*Math.Sin(i*23.4);
            var d=new V(Math.Cos(a),Math.Sin(a),0);
            double random=.5+.5*Math.Cos(i*7.9);
            double strength=Math.Min(1,u*7)*(1-u);
            var dust=site+(d*(26+(2-u)*u*(54+random*34))+Z*(2+(11+random*17)*u))*scale;
            m.Haze(dust,air.Right,air.Up*.58,(10+random*11+19*u)*scale,snow?0xC4D3E5:0xB09B82,99*strength,a);
        }
        if(age<=0||age>.48)return;
        for(int i=0;i<(scale<.9?6:11);i++)
        {
            double a=1.73*i,u=age/(.3+.045*(i%5));
            if(u>=1)continue;
            var d=new V(Math.Cos(a),Math.Sin(a),0);
            V p=site+(d*(24+u*(52+15*(i%4)))+Z*(3+(41+16*(i%4))*u*(1-u)))*scale;
            m.Part(p,p+(d*3+Z*(2-4*u))*scale,Z.Cross(d),scale*.91,scale*.76,snow?0xEDF9FF:0x836E55);
        }
    }

    private static void Brake(Mesh m,V socket,V outward,PlumeView air,double lift,double age,double size,bool cold,int n)
    {
        double power=EaseInOut((age+1.29)*2.1)*EaseInOut((.07-age)*8);
        if(power<=.001||lift<=.2)return;
        double length=Math.Min(lift+3,size*power*(40+7*Math.Sin(39*age+n)));
        V edge=socket-Z*length+outward*(length*.24);
        m.Exhaust(socket,edge-socket,(edge-socket).Length,4.4*size*Math.Sqrt(power),age+1.6+n*.17,cold);
        m.ColdPlasma=cold;
        m.Haze(socket+(edge-socket)*.32,air.Right,air.Up,15*size*power,cold?0x56DFFF:0xFF9423,141*power,n);
    }

    private static void LandingShell(Mesh m,V ground,double age,double height,bool guard,bool ruined,
        double heading,double shot,PlumeView air,bool snow,V exitDir=default,double pitch=0,double scale=1)
    {
        V x=new(1,0,0);
        bool close=scale>1.36;
        if(ruined)
        {
            double t=EaseInOut(age*1.7);
            for(int i=0;i<11;i++)
            {
                V dir=new(Math.Cos(i*Math.Tau/11),Math.Sin(i*Math.Tau/11),0);
                V p=ground+dir*(8+13*(i%3+1)*t)+Z*(3+Math.Sin(t*Math.PI)*(33+7*i));
                m.Bevel(p,p+dir*11+Z*(7-5*t),Z.Cross(dir),5,3,i%2==0?0xB65435:0x344256);
            }
            return;
        }
        int shell=guard?0xF09A31:0xDA5831,ink=0x152432,steel=0x839BB0;
        var bottom=ground+Z*height;
        if(scale<.48)
        {
            // Resolve the opening, rotating gun and side struts even when
            // there are too few pixels to resolve the individual shutters.
            const double lower=CapsuleHull.Floor,upper=CapsuleHull.Lintel;
            m.Part(bottom,bottom+Z*lower,x,44,44,ink);
            m.Part(bottom+Z*upper,bottom+Z*116,x,46,46,steel,.74);
            m.Part(bottom+Z*116,bottom+Z*124,x,25,25,shell);
            for(int i=0;i<4;i++)
            {
                V d=CapsuleHull.Axis(i),cross=Z.Cross(d);
                var edge=bottom+d*42;
                if(exitDir.Dot(d)<.9||age<0)m.Part(edge+Z*lower,edge+Z*upper,cross,40,3,shell);
                else m.Part(edge+Z*lower,edge+Z*1.5+d*28,cross,34,2,steel);
                var rib=bottom+(d+cross)*44;
                m.Part(rib,rib+Z*103,cross,6,6,ink);
            }
            if(guard&&age>0)
            {
                var mount=bottom+Z*CapsuleHull.Cannon;
                V dir=new(Math.Cos(heading)*Math.Cos(pitch),Math.Sin(heading)*Math.Cos(pitch),Math.Sin(pitch));
                m.Part(bottom+Z*119,mount+Z*8,x,13,13,ink);
                m.Part(mount,mount+dir*42,Z,4,4,steel);
                if(shot>=0&&shot<.089)m.Part(mount+dir*42,mount+dir*(67-178*shot),Z,7,7,0xFFF1A4,.1);
            }
            return;
        }
        m.LandingShadow(ground,68,height);
        LandingZone(m,ground,air,age,1.26,snow,shell);
        double deploy=EaseInOut((age+.85)/.72),open=EaseInOut((age+.025)/.198);
        double spring=age>0&&age<.41?4*Math.Sin(age*16)*Math.Exp(-7*age):0;
        var core=bottom-Z*spring;
        const double half=CapsuleHull.Half,floor=CapsuleHull.Floor,lintel=CapsuleHull.Lintel;
        // A hollow pressure cell. The real passenger walks through a clear
        // opening between diagonal struts while the five leaves stack above.
        m.Bevel(bottom,core+Z*floor,x,half,half,ink);
        m.Bevel(core+Z*(floor-2),core+Z*floor,x,half+.8,half+.8,steel);
        m.Bevel(core+Z*lintel,core+Z*106,x,half+1,half+1,0x243849);
        m.Bevel(core+Z*106,core+Z*117,x,half,half,0x566C80,.65);
        m.Round(core+Z*117,core+Z*121,x,26,26,ink,.88,close);
        m.Round(core+Z*121,core+Z*123,x,23,23,0xFFC368,.96,close);
        m.Round(core+Z*123,core+Z*CapsuleHull.Height,x,22,22,steel,.8,close);
        for(int i=0;i<4;i++)
        {
            V d=CapsuleHull.Axis(i),cross=Z.Cross(d);
            bool door=exitDir.Dot(d)>.9;
            double lift=door?open:0;
            V rim=core+d*42;
            if(door&&lift>.025)
            {
                V pad=rim+Z*(floor-.7);
                m.Bevel(pad,pad+d*(28*lift)-Z*(5.6*lift),cross,35,1.15,0x657988,.91);
                if(close)for(int j=0;j<3;j++)
                {
                    var p=pad+Z*1.24+(d*7-Z*1.4)*((j+1)*lift);
                    m.Part(p-cross*31,p+cross*31,d,1.6,.38,j==2?0xF3BA5D:0x334557);
                }
            }
            if(door||close)
            {
                for(int j=0;j<5;j++)
                {
                    double step=(lintel-floor)/5;
                    V a=rim+Z*(floor+j*step+(lintel-floor-j*step)*lift)+d*(lift*(j-1)*3.2);
                    V b=a+Z*step;
                    m.Bevel(a,b,cross,39.5,1.45,0x283B4C);
                    V front=a+d*1.46;
                    double w=j==4?25:j==0?30:34;
                    m.Bevel(front+Z*.6,front+Z*(step-.65),cross,w,1.24,j==4?ink:shell);
                    if(j==4)
                    {
                        V bar=front+d*1.4+Z*9;
                        m.Part(bar-cross*13,bar+cross*13,Z,1.5,.4,age<0?0xFF8753:0xFFEAAB);
                    }
                    if(j==1||j==2)
                    {
                        V stripe=front+d*1.36+Z*11;
                        for(int k=-1;k<=1;k+=2)
                            m.Part(stripe+Z*3,stripe+cross*(k*14)-Z*3,d,.6,2.1,0xFFF1CF);
                    }
                }
            }
            else
            {
                m.Bevel(rim+Z*floor,rim+Z*lintel,cross,40,2.7,shell,.9);
                m.Part(rim+d*3+Z*82,rim+d*3+Z*98,cross,25,.75,ink);
            }
            if(close&&exitDir.Dot(d)<-.9)
            {
                var chair=core+d*35;
                m.Bevel(chair+Z*17,chair+Z*79,cross,19,6,0x0C1928,.74);
                m.Bevel(chair+Z*76,chair+Z*89,cross,14,7,0x708495);
                for(int k=-1;k<=1;k+=2)
                {
                    V belt=chair+cross*(k*10)-d*6;
                    m.Part(belt+Z*25,belt+Z*74,cross,2.7,1.4,0xEC7E39);
                }
            }
            V axis=(d+cross).Unit,rail=Z.Cross(axis);
            V frame=core+axis*65;
            V boot=bottom+axis*(58+10*deploy)+Z*(19-19*deploy);
            V nozzle=core+Z*29+axis*68;
            m.Bevel(frame+Z*8,frame+Z*101,rail,6,6,0x293F53,.95);
            m.Bevel(boot+Z*4,frame+Z*89,rail,6.8,5.1,steel,.72);
            m.Round(boot,boot+Z*7,rail,9,9,ink,.63);
            m.Bevel(nozzle,nozzle+Z*44-axis*3,rail,8,7.8,0x334759,.8);
            m.Round(nozzle-Z*8,nozzle+Z*3,rail,8.9,8.9,ink,.75);
            m.Round(nozzle-Z*6,nozzle-Z*3,rail,8.9,8.9,age<0?0xFFAB3C:shell,.91);
            m.Bevel(frame+Z*72,frame+Z*100-axis*8,rail,8.3,8.4,shell,.8);
            if(close)
            {
                V valve=nozzle+Z*32+axis*6;
                m.Round(valve,valve+axis*3,Z,4.7,4.7,ink);
                m.Round(valve+axis*3,valve+axis*4,Z,2.8,2.8,0xFFCE8B);
                m.Part(boot+Z*7+rail*5.8,frame+Z*46+rail*6,rail,1.9,2,0xC6D9E7);
                m.Bevel(frame+Z*98-axis*5,core+axis*29+Z*116,rail,6.3,4,0x233D50,.55);
            }
            Brake(m,nozzle-Z*8,axis,air,height,age,1.55,false,i);
        }
        if(guard&&open>.03)
        {
            double deployGun=EaseInOut((age-.05)/.42);
            V dir=new(Math.Cos(heading)*Math.Cos(pitch),Math.Sin(heading)*Math.Cos(pitch),Math.Sin(pitch));
            V gun=core+Z*(119+(CapsuleHull.Cannon-119)*deployGun);
            m.Round(core+Z*116,gun,x,14,14,ink,.78,close);
            m.Bevel(gun-dir*15,gun+dir*11,Z,8,12,ink,.88);
            m.Bevel(gun-dir*10+Z*3,gun+dir*6+Z*3,Z,6,12.7,shell,.88);
            m.Round(gun+dir*8,gun+dir*(13+25*deployGun),Z,3.8,3.8,steel,.81);
            m.Round(gun+dir*(12+25*deployGun),gun+dir*(17+25*deployGun),Z,4.5,4.5,ink);
            if(shot>=0&&shot<.089)
                m.Round(gun+dir*42,gun+dir*(67-178*shot),Z,6,6,0xFFF1A4,.1);
        }
    }

    // An air-braked canister. The two leaves pivot on low trunnions so
    // the actual carried launcher is visible on its cradle after touchdown.
    private static void LauncherPod(Mesh m,V pos,bool east,double yaw,double age,int? preview=null)
    {
        V f=new(Math.Sin(yaw),Math.Cos(yaw),0),r=new(f.Y,-f.X,0);
        int coat=preview??(east?0x277F89:0xC95A2A),lamp=preview??(east?0x6CFFEE:0xFFCE6A);
        const int baseplate=0x203044,edge=0x9FBBC4;
        double open=EaseInOut(age/.4);
        m.Round(pos,pos+Z*6,r,22,22,baseplate,.93,true);
        m.Round(pos+Z*6,pos+Z*9,r,20,20,coat,.91,true);
        m.Round(pos+Z*9,pos+Z*11,r,17,17,0x354A59,.88,true);
        var column=pos+f*10;
        m.Bevel(column+Z*8,column+Z*62,r,8,4,baseplate,.72);
        m.Part(column+Z*60,column+Z*63,r,6,5,lamp);
        for(int s=-1;s<=1;s+=2)
        {
            V side=r*s,hinge=pos+side*14+Z*8;
            double angle=open*1.63;
            var up=Z*Math.Cos(angle)+side*Math.Sin(angle);
            var outwards=side*Math.Cos(angle)-Z*Math.Sin(angle);
            var shoulder=hinge+up*49;
            m.Round(hinge-f*16,hinge+f*16,r,4.4,4.4,edge);
            m.Bevel(hinge,shoulder,f,14.4,4.4,coat);
            m.Bevel(shoulder,shoulder+up*12-outwards*7,f,14.4,4.6,edge,.62);
            m.Part(hinge+outwards*4+up*6,shoulder+outwards*4-up*6,f,8,1,baseplate);
            for(int i=0;i<3;i++)
            {
                V q=hinge+outwards*5+up*(12+10*i);
                m.Part(q,q+up*3,f,6,1,lamp);
            }
            V strip=hinge-f*14;
            m.Part(strip+up*6,strip+up*44,outwards,2.4,1,lamp);
            m.Part(hinge-outwards*4+up*9,shoulder-outwards*4-up*5,f,8,1.1,baseplate);
        }
        // The muzzle points up. The shoulder end clears the base ring.
        FitWeapon(m,WeaponMesh.Get(WeaponMesh.Icebreaker,0,east),pos-f*3+Z*12,r.Cross(f),r,default,2,east);
    }

    private static void CargoRig(Mesh m,V ground,V pos,double age,PlumeView air,bool snow,int tint)
    {
        m.LandingShadow(ground,28,pos.Z-ground.Z);
        if(age>=.86)return;
        LandingZone(m,ground,air,age,.71,snow,tint);
        double retract=1-EaseInOut((age-.07)/.42);
        if(retract<.02)return;
        for(int i=0;i<4;i++)
        {
            V d=new(i%2==0?-1:1,i<2?-1:1,0);
            var side=Z.Cross(d.Unit);
            var foot=pos+new V(d.X*23,d.Y*16,0)*retract+Z*5;
            var head=foot+Z*(18*retract);
            m.Bevel(foot,head,side,4.2,4.2,0x586E7C,.86);
            m.Part(head-Z*3,head,side,4.2,4.2,tint);
            m.Round(foot-Z*3,foot+Z*2,side,4,4,0x0F253A,.81);
            Brake(m,foot-Z*3,d.Unit,air,pos.Z-ground.Z,age,.68,true,i);
        }
    }
}
