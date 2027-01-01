namespace CadDustLab;

internal static partial class WorldArt
{
    // Geometry lives in the same BSP leaves as the hull, so a nearby wall
    // occludes both the fire and its glow. Only the outer vapour is transparent.
    internal readonly record struct PlumeView(V Right,V Up,double Focal,List<HeatSpot>? Layers);
    private sealed partial class Mesh
    {
        public PlumeView VapourView;
        public double VapourAge;
        public bool ColdPlasma,LongRange;
        // Project each moving pocket at its own depth, in the same BSP
        // stream as the fragments. A wall clips the texture and its halo.
        private bool Gas(V p,double size,double heat,double strength,double seed,Vapour kind)
        {
            var projection=VapourView;
            if(projection.Layers is not {} spots||size<2||spots.Count>=288)return false;
            V d=p-eye;
            double z=d.Dot(projection.Up.Cross(projection.Right));
            if(z<4||z>(LongRange?Scene.Horizon:1550))return false;
            double scale=projection.Focal/z;
            double radius=Math.Min(166,size*scale),cx=d.Dot(projection.Right)*scale,cy=d.Dot(projection.Up)*scale;
            if(radius<1||Math.Abs(cx)>800+radius||Math.Abs(cy)>450+radius)return false;
            bool dust=kind is Vapour.Dust or Vapour.Powder;
            spots.Add(new((float)cx,(float)cy,(float)radius,0,1,dust?1.39f:1.04f,(float)heat,(float)strength,
                (float)(VapourAge*(kind==Vapour.Smoke||dust?.42:1.75)),(float)seed,false,kind));
            var h=projection.Up*(radius/scale);var w=projection.Right*(radius/scale);
            var vertices=Vertices(4);
            vertices[0]=p-h-w;vertices[1]=p-h+w;vertices[2]=p+h+w;vertices[3]=p+h-w;
            Add(vertices,0);
            surfaces[^1].Opacity=0;surfaces[^1].FireLayer=spots.Count;
            return true;
        }
        // Keep the original geometric fallback on the CAD vector host.
        private void VectorOnly(int first)
        {
            for(int i=first;i<surfaces.Count;i++)surfaces[i].FireLayer=-1;
        }
        public void Haze(V p,V r,V u,double size,int tone,double opacity,double phase=0)
        {
            if(size<.14||opacity<2)return;
            bool smoke=tone is 0x96402B or 0x425283 or 0x3A3941 or 0x384556 or 0x1C2637 or 0x727176;
            bool dynamic=tone is 0xC4D3E5 or 0xB09B82?
                Gas(p,size*1.48,156,opacity/173,phase,tone==0xC4D3E5?Vapour.Powder:Vapour.Dust):
                smoke?Gas(p,size*1.35,tone==0x1C2637?33:101,opacity/169,phase,Vapour.Smoke):
                Gas(p,size*1.3,ColdPlasma?68:104,opacity/218,phase,ColdPlasma?Vapour.Plasma:Vapour.Light);
            var edge=Vertices(10);
            for(int j=0;j<10;j++)
            {
                double angle=Math.Tau*j*.1+phase;
                double length=size*(1+.057*Math.Sin(3*angle+phase));
                edge[j]=p+(r*Math.Cos(angle)+u*Math.Sin(angle))*length;
            }
            Add(edge,tone);
            surfaces[^1].Opacity=(byte)Math.Clamp(opacity,0,255);
            if(dynamic)surfaces[^1].FireLayer=-1;
        }
        // A self-lit, faceted ball of gas. The core is embedded in the
        // near faces rather than added as a decal over the entire explosion.
        public void Fire(V p,V r,V u,double size,int tone,int inner,double phase,bool fine)
        {
            int heat=inner switch
            {
                0xFFFFFF=>183,0xFFF9BD or 0xE2FFFF=>137,0xFFCF43 or 0x81FFED or 0xE0B8FF=>92,
                0xFF9423 or 0x53D7FF or 0xB788FF=>51,_=>20
            };
            bool dynamic=Gas(p,size*1.73,heat,1.64,phase,ColdPlasma?Vapour.Plasma:Vapour.Combustion);
            int first=surfaces.Count;
            int steps=fine?9:6;
            V towards=(eye-p).Unit;
            V crown=p+towards*(size*.88)+u*(size*.087);
            V Edge(int j,double k)
            {
                double angle=phase+Math.Tau*(j%steps)/steps;
                double radius=size*(1+.112*Math.Sin(3*angle-phase*.35))*k;
                return p+(r*Math.Cos(angle)+u*Math.Sin(angle))*radius;
            }
            V front=towards*(.69*size)+u*(.038*size);
            var core=Vertices(steps);
            V last=Edge(0,1.05),next=Edge(0,.68)+front;
            for(int i=1;i<=steps;i++)
            {
                V q=Edge(i,1.05),s=Edge(i,.68)+front;
                Quad(last,q,s,next,tone);
                core[i-1]=next;
                last=q;next=s;
            }
            Add(core,inner);
            if(fine&&size>10)
            {
                V a=r*size*.32,b=u*size*.34;
                Quad(crown-a,crown+b-a*.48,crown+a+b*.18,crown+a*.54-b,inner);
            }
            if(dynamic)VectorOnly(first);
        }
        public void Streak(V p,V end,double size,int tone)
        {
            V side=(end-p).Cross(eye-p).Unit*size;
            if(side.Dot(side)<.00001)return;
            Quad(p-side*.12,p+side*.12,end+side,end-side,tone);
        }
    }

    private static void Eruption(Mesh m,V c,V eye,double seconds,int key,double scale,
        bool wreck,bool hot,bool violet=false,bool contact=false)
    {
        double age=Math.Max(0,seconds);
        if(age>1.82)return;
        m.VapourAge=age;m.ColdPlasma=!hot&&!violet;
        var front=(eye-c).Unit;
        V r=front.Cross(Z).Unit;
        if(r.Length<.1)r=new(1,0,0);
        V u=front.Cross(r)*(-1);
        int rim=hot?0xF04D18:violet?0x773AD3:0x286BD8;
        int orange=hot?0xFF9423:violet?0xB788FF:0x53D7FF;
        int gold=hot?0xFFCF43:violet?0xE0B8FF:0x81FFED;
        int flame=hot?0xFFF9BD:0xE2FFFF;
        bool fine=(eye-c).Length<1380;
        double seed=key*2.347;
        double life=contact?.165:wreck?1.7:.6;
        double t=age/life;
        if(t>=1)return;
        double swell=Math.Sqrt(Math.Min(t*4.11,1));
        double power=Math.Clamp((wreck?.26:.47)-t,0,1)/(wreck?.205:.32);
        power=Math.Min(1,power);
        // Fragments have different velocities but a common downward acceleration.
        int sparks=contact?11:!fine?11:wreck?33:19;
        for(int i=0;i<sparks;i++)
        {
            double a=seed+i*2.39996;
            double f=t*(1.28+.17*(i%7));
            if(f>=1)continue;
            var dir=new V(Math.Cos(a),Math.Sin(a),.02+((i*37)%57)/35.0).Unit;
            double strength=scale*(83+i*47%119);
            V impulse=dir*strength;
            V Point(double q)=>c+impulse*(q*(1.87-.87*q))-Z*(q*q*scale*73);
            var p=Point(f);
            double radius=scale*(.44+1.87*(1-f));
            var trail=Point(Math.Max(0,f-.063-i%3*.039));
            m.Streak(trail,p,radius,i%3==0?orange:gold);
            if(fine)
            {
                m.Streak((trail+p)*.5,p+dir*2,radius*.57,flame);
                if(i%4==0)m.Haze(p,r,u,radius*2,orange,86*(1-f));
                if(wreck&&i%3==0)
                {
                    for(int j=0;j<4;j++)
                    {
                        double u0=f-.07*(j+1);
                        if(u0<.09)continue;
                        var dust=Point(u0)+Z*(j*j*.32);
                        m.Haze(dust,r,u,(4+j*2)*scale,j<1?0xFF6D24:0x493C37,79*(1-f),a+f+j);
                    }
                }
            }
        }
        if(contact&&age>.108)return;
        // The slow, cool material expands behind the incandescent pockets.
        if(!contact&&age>.04)
        {
            int count=fine?(wreck?22:9):7;
            for(int i=0;i<count;i++)
            {
                double delay=i*.012;
                if(t<=delay)continue;
                double k=(t-delay)/(1-delay);
                double a=seed+i*2.401;
                double radius=(7.4+22*k+i%4*4.4)*scale;
                var dir=new V(Math.Cos(a),Math.Sin(a),.05+.22*(i%5));
                var p=c+dir*(scale*(32+i%6*10)*Math.Sqrt(k))+Z*(scale*(k*(41+i%6*13)+6));
                p+=new V(14,3,0)*(k*k*scale);
                int tone=k<.138?hot?0x96402B:0x425283:k<.43?0x3A3941:0x384556;
                m.Haze(p,r,u*1.14,radius*1.42,tone,Math.Min(1,k*9)*133*(1-k*k),a+k);
                if(fine&&wreck&&k>.075)m.Haze(p-front*1.1,r,u,radius*.92,0x1C2637,190*(1-k),a);
                if(wreck&&k>.28&&i%5==1&&fine)
                    m.Haze(p-front*.4,r,u,radius*.59,0x727176,135*(1-k),a);
            }
        }
        if(!contact&&t<.62)
        {
            // Moving arc of hot expanding gases, split into unequal lobes.
            int lobes=(!fine?6:wreck?16:9);
            for(int i=0;i<lobes;i++)
            {
                double s=t-i*.0043;
                if(s<0||s>.255+.075*(i%5))continue;
                double a=seed+i*2.4011;
                double f=Math.Sqrt(s*2.15);
                var dir=new V(Math.Cos(a),Math.Sin(a),.32*(i%5)-.071).Unit;
                var p=c+dir*((31+i%5*12)*scale*f)+Z*(s*s*scale*(96+42*(i%4)));
                double burn=Math.Clamp(1-s/(.255+.075*(i%5)),0,1);
                var radius=scale*(4.7+i%4*2.65+9.4*Math.Sin(f*Math.PI))*Math.Sqrt(burn);
                if(radius<1)continue;
                m.Fire(p,r,u*(.95+s*.78),radius,burn>.65?orange:rim,burn>.74?gold:burn>.27?orange:rim,
                    a+s*.7,false);
                if(fine)
                {
                    m.Haze(p,r,u,radius*1.6,orange,56*burn,a);
                    if(wreck&&burn>.18)
                    {
                        V flamelet=p+front*radius+r*(.65*radius*Math.Cos(a*3.2))+u*(.39*radius);
                        m.Fire(flamelet,r,u*1.7,radius*.51,burn>.46?orange:rim,burn>.54?flame:gold,a,false);
                    }
                }
            }
        }
        if(power<=0)return;
        double core=scale*(9+swell*34)*Math.Sqrt(power);
        V light=c+Z*(scale*(3+t*37))+front*(scale*4);
        for(int i=1;i<=6;i++)m.Haze(light,r,u,core*(1.05+i*.27),i<=2?gold:orange,(47-7*i)*power,seed+i);
        m.Fire(light,r,u,core,orange,t<.25?flame:gold,seed+t,fine);
        if(t<.17)
        {
            V p=light+front*core*.75;
            m.Haze(p,r,u,core*.86,0xFFFFDF,193*power,seed);
            m.Fire(p,r,u,core*(.44-t),flame,0xFFFFFF,seed+.18,false);
            m.Haze(p,r*3.4,u*.19,core,flame,80*(1-t/.17),0);
        }
    }

    private static IEnumerable<Patch> BlastArt(BlastView burst,double time,V eye,PlumeView plume,bool snow=false)
    {
        var m=new Mesh(eye,-6123){VapourView=plume};
        if(burst.Radius>0)
        {
            CannonBlast(m,burst,time-burst.Start,eye,plume,snow);
            return m.Sorted();
        }
        Eruption(m,burst.Center,eye,time-burst.Start,burst.Id,burst.Breach?.62:burst.Air?1.58:burst.Rocket?1.3:.81,
            false,burst.Rocket&&burst.Side>0,!burst.Rocket&&burst.Side>0,burst.Breach);
        return m.Sorted();
    }
}
