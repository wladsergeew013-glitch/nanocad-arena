namespace CadDustLab;
internal static partial class WorldArt
{
    private sealed partial class Mesh
    {
        public void LandingShadow(V p,double radius,double height)
        {
            if(p.Z>eye.Z||(eye-p).Length>730)return;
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
        m.Round(socket,edge,Z.Cross(outward),size*4.3,size*4.3,cold?0x44C4FF:0xFB6921,.15);
        m.Round(socket+outward*.8,socket+(edge-socket)*.59+outward*1.5,Z.Cross(outward),
            size*3.1,size*3.1,cold?0xCCFFFF:0xFFF6B8,.33);
        m.ColdPlasma=cold;
        m.Haze(socket+(edge-socket)*.32,air.Right,air.Up,15*size*power,cold?0x56DFFF:0xFF9423,141*power,n);
    }

    private static void LandingShell(Mesh m,V ground,V eye,double age,double height,bool guard,bool ruined,
        double heading,double shot,PlumeView air,bool snow)
    {
        V x=new(1,0,0);
        bool close=(ground-eye).Length<530;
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
        int shell=guard?0xF19A37:0xDE5932,ink=0x172734,steel=0x788DA5;
        m.LandingShadow(ground,38,height);
        LandingZone(m,ground,air,age,1,snow,shell);
        double open=EaseInOut((age-.032)/.48),deploy=EaseInOut((age+.89)/.73);
        double spring=age>0&&age<.41?4*Math.Sin(age*16)*Math.Exp(-7*age):0;
        var bottom=ground+Z*height;
        var core=bottom+Z*(7-spring);
        m.Round(bottom,bottom+Z*9,x,17,17,ink,1.19,close);
        m.Round(core,core+Z*5,x,21,21,steel,.95,close);
        m.Round(core+Z*5,core+Z*47,x,17,17,0x293944,.85,close);
        m.Round(core+Z*47,core+Z*55,x,15,15,0x101C29,.87,close);
        m.Round(core+Z*53,core+Z*57,x,13,13,0xFFCE76,.97,close);
        m.Round(core+Z*57,core+Z*68,x,14,14,0x394F67,.51,close);
        if(close)m.Round(core+Z*68,core+Z*69,x,6.6,6.6,0xC4DDE8);
        for(int i=0;i<4;i++)
        {
            double angle=i*Math.PI*.5;
            V d=new(Math.Cos(angle),Math.Sin(angle),0),cross=Z.Cross(d);
            V hinge=core+d*19+Z*4;
            V panel=(Z*(1-.98*open)+d*(open*.96-.11)).Unit;
            V normal=cross.Cross(panel).Unit;
            double length=46-24*open;
            var tip=hinge+panel*length;
            m.Bevel(hinge,tip,cross,15,4.6,0x2F4251,.84);
            V slab=hinge+normal*4.4;
            m.Bevel(slab+panel*3.1,slab+panel*(length*.73),cross,12.7,1.67,shell,.91);
            for(int j=0;j<2;j++)
            {
                V stripe=slab+normal*1.8+panel*(length*(.31+j*.115));
                m.Part(stripe-cross*5-panel*1.8,stripe+cross*5+panel*1.8,normal,.7,1.48,0xFDE4AB);
            }
            m.Part(hinge+panel*(length*.75)+normal*4.5,tip+normal*4,cross,9.7,.77,0x283D4D,.81);
            if(close)
            {
                m.Part(tip+normal*5-panel*5.4,tip+normal*5-panel*3.5,cross,5.6,.57,0xFFEFAC);
                for(int k=-1;k<=1;k+=2)
                {
                    var rail=hinge+cross*(k*13)+normal*3.2;
                    m.Part(rail,rail+panel*(length*.88)-cross*(k*1.9),cross,1.2,1.67,0x829BA8);
                    V seam=core+d*16+Z*11+cross*(k*6);
                    m.Part(seam,seam+Z*30,cross,1.35,1.2,0x405969);
                }
                var band=hinge+normal*4.7+panel*2;
                m.Part(band,band+panel*3,cross,11,.56,0xF5DB9D);
                m.Round(hinge-cross*13,hinge+cross*13,panel,3.8,3.8,ink);
            }
            // Diagonal hydraulic outriggers leave an unobstructed door.
            d=(d+cross).Unit;cross=Z.Cross(d);
            V boot=bottom+d*(19+13*deploy)+Z*(14-12*deploy);
            V nozzle=core+Z*13+d*23;
            m.Bevel(boot+Z*3,core+d*16+Z*44,cross,4.6,4.4,0x465B6F,.82);
            m.Round(boot,boot+Z*5,cross,6.4,6.4,ink,.68);
            m.Bevel(nozzle,nozzle+Z*21-d*3,cross,5.1,5.1,steel,.74);
            m.Round(nozzle-Z*4,nozzle+Z*3,cross,5.9,5.9,ink,.75);
            m.Round(nozzle-Z*2,nozzle+Z*.4,cross,6,6,age<0?0xFFB343:shell);
            if(close)
            {
                var valve=core+Z*27+d*25;
                m.Round(valve,valve+d*3,Z,3.8,3.8,ink);
                m.Round(valve+d*3,valve+d*3.7,Z,2.4,2.4,0xFFBD5C);
                m.Part(boot+Z*4,core+Z*29+d*19,cross,1.9,1.95,0xC6D9E7);
            }
            Brake(m,nozzle-Z*4,d,air,height,age,1,false,i);
        }
        if(guard&&open>.03)
        {
            V dir=new(Math.Cos(heading),Math.Sin(heading),0);
            V gun=core+Z*(52+19*open);
            m.Bevel(gun-dir*10,gun+dir*7,Z,6,10,ink,.87);
            m.Round(gun+dir*6,gun+dir*(8+23*open),Z,3.4,3.4,steel,.82);
            m.Round(gun+dir*(7+23*open),gun+dir*(10+23*open),Z,4,4,ink);
            if(shot>=0&&shot<.089)
                m.Round(gun+dir*33,gun+dir*(51-136*shot),Z,5,5,0xFFF1A4,.1);
        }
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
