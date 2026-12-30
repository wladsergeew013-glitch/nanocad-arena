namespace CadDustLab;

internal static class Optics
{
    internal static bool FullScreen(WeaponSpec gun,Module parts)=>gun.Shape=="sniper"||Mounts.Zoom(gun,parts)>1;
    internal static void Draw(List<ScreenPolygon> shapes,List<ScreenLabel> labels,CombatSnapshot frame)
    {
        const int shell=0x07121C,ridge=0x233849,edge=0x516579,night=0x07131E,lit=0xCFECF4;
        int power=Mounts.Zoom(frame.Weapon,frame.Modules);
        bool fast=frame.Weapon.Id=="scout",digital=frame.Weapon.Id=="orion"||power==2,east=Armory.Machine(frame);
        int accent=digital?east?0xB7A1FF:0x73FBE3:east?0x39F6FF:fast?0xFF933C:0xFFCE69;
        if(power>=2)accent=east?0x60F7EA:0xFF9054;
        bool high=frame.ZoomLevel==2;
        void Panel(int color,params V[] vertices)=>shapes.Add(new(vertices,color));
        void Box(double x,double y,double w,double h,int color)=>PortHud.Box(shapes,x,y,w,h,color);
        void Stroke(double x,double y,double u,double v,double width,int color)
        {
            var a=new V(x,y,0);var b=new V(u,v,0);
            var n=new V(y-v,u-x,0).Unit*(width*.5);
            Panel(color,a-n,b-n,b+n,a+n);
        }
        void Text(int x,int y,string caption,int size,int color)=>labels.Add(new(new V(x,y,90),caption,size,color));
        void Ring(double a,double b,double r,double width,int color)
        {
            V At(double theta,double radius)=>new(Math.Cos(theta)*radius,Math.Sin(theta)*radius,0);
            Panel(color,At(a,r),At(b,r),At(b,r-width),At(a,r-width));
        }
        double rx=power==2?536:digital?498:power==3?384:fast?365:348,ry=power==2?337:digital?318:rx;
        // The digital sight has a wide, chamfered aperture. The rim is
        // geometry too, so both renderers share the same clear field of view.
        V Rim(int i)
        {
            double theta=i*Math.Tau/80,x=Math.Cos(theta),y=Math.Sin(theta);
            double f=digital?1/Math.Max(Math.Max(Math.Abs(x),Math.Abs(y)),(Math.Abs(x)+Math.Abs(y))/1.76):1;
            return new(rx*x*f,ry*y*f,0);
        }
        V Corner(int i)
        {
            double t=i*Math.Tau/80,x=Math.Cos(t),y=Math.Sin(t);
            return new V(x,y,0)*(1060/Math.Max(.01,Math.Max(Math.Abs(x),Math.Abs(y))));
        }
        for(int i=0;i<80;i++)
        {
            var a=Rim(i);var b=Rim(i+1);
            Panel(shell,a,Corner(i),Corner(i+1),b);
        }
        // Complete the blackout before painting the bevels. Adjacent
        // trapezoids overlap at the corners of the wide digital window.
        for(int i=0;i<80;i++)
        {
            var a=Rim(i);var b=Rim(i+1);
            Panel(ridge,a,b,b*1.044,a*1.044);
            Panel(i%20 is 2 or 3 or 4?accent:i%20<10?edge:0x395065,a,b,b*1.007,a*1.007);
            if(i%2==0&&!digital)
            {
                var t=a*1.018;var end=a*(i%10==0?1.066:1.034);
                Stroke(t.X,t.Y,end.X,end.Y,i%10==0?3.5:1.4,i%10==0?lit:edge);
            }
        }
        string scale=(1/Math.Tan(Math.PI*Math.Clamp(frame.Fov,1,90)/360)).ToString("0.0",System.Globalization.CultureInfo.InvariantCulture)+"×";
        int readX=power==2?589:digital?549:power==3?455:430;
        Text(-readX-141,-13,Armory.Name(frame.Weapon,east),19,lit);
        Box(-readX-141,15,32,3,accent);
        Text(readX,-12,power>=2?power+"×":scale,23,accent);
        if(power>=2)Box(readX,18,42,3,accent);
        else for(int i=0;i<2;i++)Box(readX+27*i,18,22,4,i==frame.ZoomLevel-1?accent:edge);
        // Keep the central few pixels clear, including over pale concrete and snow.
        if(power==2)
        {
            // Wide window and open horseshoe for tracking a moving target.
            for(int i=0;i<56;i++)
            {
                if(i%14 is 0 or 13||i is >=36 and <48)continue;
                double a=i*Math.Tau/56,b=(i+1)*Math.Tau/56;
                Ring(a,b,42,7,night);Ring(a,b,40,3,accent);
            }
            for(int side=-1;side<=1;side+=2)
            {
                Stroke(58*side,0,131*side,0,4,night);
                Stroke(61*side,0,92*side,0,1.5,accent);
            }
            Box(-3.4,-3.4,6.8,6.8,night);Box(-2,-2,4,4,accent);
            for(int i=1;i<=3;i++)Box(-3,-30*i,6,2,night);
        }
        else if(power==3)
        {
            // Fixed-power prism. Open centre, illuminated tip and a short ladder.
            for(int side=-1;side<=1;side+=2)
            {
                Stroke(36*side,0,rx*side,0,1.6,night);
                Stroke(160*side,0,rx*side,0,6,night);
                Stroke(163*side,0,209*side,0,2,accent);
                Stroke(0,0,side*14,-13,5,night);Stroke(0,0,side*13,-12,2.4,accent);
                for(int i=1;i<5;i++)Box(side*(48+21*i)-1,-4,2,8,night);
            }
            Stroke(0,-26,0,-169,1.8,night);
            for(int i=1;i<=5;i++)
            {
                int w=5+i*4,y=-28*i;
                Box(-w,y-1,w*2,2,night);
                if(i%2==0)Box(-2,y-1,4,2,accent);
            }
            Box(-1.5,-1,3,3,lit);
        }
        else if(fast)
        {
            for(int i=0;i<40;i++)
            {
                if(i%10 is 0 or 9||i is >=24 and <=35)continue;
                double a=i*Math.Tau/40,b=(i+1)*Math.Tau/40;
                Ring(a,b,high?55:48,6,night);Ring(a,b,high?54:47,3,accent);
            }
            for(int s=-1;s<=1;s+=2)
            {
                Stroke(68*s,0,254*s,0,2,night);
                Stroke(s*79,0,s*127,0,4,night);
                Stroke(s*79,0,s*127,0,1.5,accent);
                Stroke(0,0,s*12,-12,5,night);Stroke(0,0,s*11,-11,2.4,accent);
            }
            for(int i=1;i<=5;i++)
            {
                int w=i==3?15:7;
                Box(-w,-35*i-1,2*w,2,night);
            }
        }
        else if(digital)
        {
            for(int s=-1;s<=1;s+=2)
            {
                for(int t=-1;t<=1;t+=2)
                {
                    int x=s*(high?72:102),y=t*(high?51:72);
                    Stroke(x,y,x-26*s,y,5,night);Stroke(x,y,x,y-18*t,5,night);
                    Stroke(x,y,x-26*s,y,2,accent);Stroke(x,y,x,y-18*t,2,accent);
                }
                Stroke(15*s,0,54*s,0,4,night);Stroke(15*s,0,54*s,0,1.6,accent);
                for(int i=0;i<6;i++)
                {
                    int x=s*(174+38*i),h=i%3==0?9:4;
                    Box(x-1,-h,2,h*2,night);
                }
            }
            for(int i=1;i<6;i++)
            {
                int y=-31*i;
                Box(-3,y-1,6,3,night);Box(-1,y,2,1,accent);
            }
            Panel(night,new V(0,6,0),new V(6,0,0),new V(0,-6,0),new V(-6,0,0));
            Panel(accent,new V(0,3.2,0),new V(3.2,0,0),new V(0,-3.2,0),new V(-3.2,0,0));
        }
        else
        {
            for(int s=-1;s<=1;s+=2)
            {
                Stroke(6*s,0,rx*s,0,1.6,night);Stroke(0,6*s,0,ry*s,1.6,night);
                Stroke(179*s,0,rx*s,0,7,night);Stroke(182*s,0,222*s,0,2,accent);
                for(int i=1;i<=6;i++)
                {
                    int x=i*25*s,h=i%2==0?7:4;
                    Box(x-1,-h,2,2*h,night);
                    if(s>0)Box(-h,x-1,2*h,2,night);
                }
            }
            for(int i=1;i<=7;i++)
            {
                int y=-i*25,w=7+i*6;
                Box(-w,y-1,2*w,2,night);
                if(i%2==0){Box(-w,y-3,2,6,night);Box(w-2,y-3,2,6,night);}
            }
            Box(-3.5,-3.5,7,7,night);Box(-2,-2,4,4,accent);
        }
    }
}
