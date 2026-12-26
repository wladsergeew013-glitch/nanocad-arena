namespace CadDustLab;

internal static partial class WorldArt
{
    private sealed partial class Mesh
    {
        // The narrow edge is a self-luminous surface. It has no painted
        // diffuse shade. Keep the two ridges on the visible side of the spine.
        public void Field(V a,V b,V c,V d,int color)
        {
            if((b-a).Cross(d-a).Dot(eye-a)<0)Quad(d,c,b,a,color);
            else Quad(a,b,c,d,color);
        }
        public V Near(V normal,V center)=>normal.Dot(eye-center)<0?normal*(-1):normal;
    }

    private static double EdgeBeat(int model,int sign,bool left,double beat)
        =>model>0?beat*(sign<0?.2:1):beat*((sign<0)==left?1:-.21);

    // Wrist emitters have a single cutting plane with an open, shorter return
    // electrode. Both are attached to the forearm, including during a cross cut.
    private static void Shard(Mesh m,int sign,V wrist,V forward,V right,bool fine,
        double clock,double strike,List<ScreenPolygon>? bloom=null)
    {
        const int carbon=0x101D34,enamel=0x5C809E,porcelain=0xCCE7EF,lit=0x65FFFF;
        var side=right*sign;
        V up=right.Cross(forward).Unit;
        V D(double d,double s=0,double h=0)=>wrist+forward*d+side*s+up*h;
        V guide=(forward*(.58+.42*strike)+up*(.91-.81*strike)-side*(.043+.94*strike)).Unit;
        var wide=(side-forward*.24+up*.16).Unit;
        wide=(wide-guide*guide.Dot(wide)).Unit;
        var start=D(6.7,0,2.1);
        var normal=m.Near(wide.Cross(guide).Unit,start+guide*14);
        V At(double a,double b=0,double h=0)=>start+guide*a+wide*b+normal*h;
        m.Round(D(-3),D(.3),right,4.35,4,carbon,.94,fine);
        m.Round(D(.3),D(1.05),right,4.2,3.98,lit,.94,fine);
        m.Bevel(D(1),D(6.5,0,1.8),right,4.1,3.7,enamel,.82);
        m.Round(At(-2),At(.47),wide,4.43,2.88,carbon,1,fine);
        for(int s=-1;s<=1;s+=2)
        {
            m.Part(At(-1.85,3.05*s),At(3.43,3.44*s),wide,1.81,2.61,porcelain,.47);
            m.Part(At(.52,1.91*s),At(4.59,2.89*s),wide,.94,1.36,lit,.12);
            if(!fine)continue;
            m.Bevel(At(-1.8,2.88*s,2.43),At(2.94,3.41*s,1.41),wide,1.14,.46,carbon,.63);
            m.Part(At(-1,2.86*s,2.91),At(1.79,3.25*s,2.13),wide,.4,.18,lit,.71);
        }
        m.Round(At(.38),At(1.38),wide,2.91,2.21,lit,.72,fine);
        if(fine)
        {
            m.Bevel(D(.96,0,3.21),D(5,0,4.56),right,2.54,.82,carbon,.66);
            m.Part(D(1,0,4.07),D(4.67,0,5.25),right,.65,.25,lit,.44);
        }
        // Strips are joined at the exact same cross sections. This keeps the
        // narrow negative space between electrodes clear even on a bright map.
        double phase=clock*8.6+sign*1.35;
        int cuts=fine?8:3;
        for(int j=0;j<2;j++)
        {
            bool spine=j==0;
            double length=spine?41.9:34.7;
            V Rail(double t,double x,double h)
            {
                double curve=4*t*(1-t);
                double axis=spine?1.35+1.79*curve-2.31*t*t:-2.37-1.41*curve-.59*t;
                double rad=(spine?2.73+.83*curve:1.2+.22*curve)*(1-Math.Pow(t,1.6))+.012;
                return At(.61+t*length,axis+x*rad,h*(.12+rad*.46));
            }
            if(bloom!=null)
            {
                static V Project(V p)=>new V(690*p.X/p.Y,690*p.Z/p.Y,0);
                for(int l=1;l<=4;l++)
                {
                    var path=new V[(cuts+1)*2];
                    for(int i=0;i<=cuts;i++)
                    {
                        double u=i/(double)cuts;
                        V p=Project(Rail(u,-1,0)),q=Project(Rail(u,1,0));
                        var offset=(q-p).Unit*((1.4+l*l*1.48)*(spine?1:.73)*(.68+Math.Sin(Math.PI*u)*.4));
                        path[i]=p-offset;
                        path[^(i+1)]=q+offset;
                    }
                    ViewModels.AddPanel(bloom,new(path,l<3?0x99F9FF:0x587CFF,-2150){Opacity=(byte)(l==1?71:l==2?49:l==3?36:20)});
                }
            }
            int parts=fine?6:2;
            for(int i=0;i<cuts;i++)
            {
                double a=(double)i/cuts,b=(double)(i+1)/cuts;
                double energy=.5+.5*Math.Sin(phase-i*1.14+j);
                int bright=energy>.71?0xE2FFFF:energy>.22?0xB4F1FF:0x95D1FF;
                int body=energy>.72?0x7EA4FF:0x5F6FDF;
                void Strip(double lo,double hi,double h,double k,int tint)
                    =>m.Field(Rail(a,lo,h),Rail(a,hi,k),Rail(b,hi,k),Rail(b,lo,h),tint);
                if(parts==2)
                {
                    Strip(-1,.11,0,1,0x68C0FF);Strip(.11,1,1,0,0xE2FFFF);continue;
                }
                Strip(-1.13,-.9,0,.26,0x408ED9);
                Strip(-.9,-.73,.26,.56,0xA6FFFF);
                Strip(-.73,-.03,.56,1,body);
                Strip(-.03,.44,1,.62,bright);
                Strip(.44,.94,.62,.27,0xF5FFFF);
                Strip(.94,1.12,.27,0,0x55E9FF);
                double pulse=Math.Sin(i*2.7+phase)*.3;
                double next=Math.Sin((i+1)*2.7+phase)*.3;
                m.Field(Rail(a,pulse-.067,1.15),Rail(a,pulse+.064,1.15),
                    Rail(b,next+.064,1.15),Rail(b,next-.067,1.15),0xDCFFFF);
            }
        }
        if(!fine)return;
        // A short forked discharge walks up the gap, never over the screen.
        for(int j=0;j<2;j++)
        {
            double q=clock*1.31+sign*.17+j*.46;
            double z=4+23*(q-Math.Floor(q));
            double arc=1.22*Math.Sin(phase*1.91+j*2.7);
            V a=At(z,-3.04,.47),b=At(z+arc,-1.64,.52),c=At(z-.54,-1.01,.57),d=At(z+.92,.67,.91);
            void Bolt(V a,V b)
            {
                V q=(b-a).Cross(normal).Unit*.091;
                m.Field(a-q,a+q,b+q,b-q,0xD6FFFF);
            }
            Bolt(a,b);Bolt(b,c);Bolt(c,d);
            Bolt(b,At(z+2*arc,-.91,.54));
        }
    }
}
