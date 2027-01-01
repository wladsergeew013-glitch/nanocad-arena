namespace CadDustLab;
internal static partial class WorldArt
{
    // Cross-sections in the moving head frame. A section shares every vertex
    // with its neighbours, including the cut-out occupied by the lens.
    private readonly record struct HeadRing(double H,double W,double Back,double Front,double Slope=0);
    private sealed partial class Mesh
    {
        // Contiguous panels on the collar and both closed helmets. Raised
        // seams and the vent slots partition a face instead of floating above it.
        public void Helmet(V c,V x,V f,V u,HeadRing lower,HeadRing upper,int shell,
            int glass=0,int trim=0,int nape=0,int seam=0,bool rim=false,bool shield=false)
        {
            ReadOnlySpan<(double a,double b)> path=stackalloc (double,double)[]{
                (0,1),(-.49,.946),(-.85,.674),(-1,.11),(-.956,-.49),(-.59,-.923),(0,-1),
                (.59,-.923),(.956,-.49),(1,.11),(.85,.674),(.49,.946),(0,1)};
            V Rim(HeadRing r,(double a,double b) p)=>
                c+x*(p.a*r.W)+f*(p.b*(p.b<0?r.Back:r.Front))+u*(r.H+Math.Max(0,p.b)*r.Slope);
            V a=Rim(lower,path[0]),b=Rim(upper,path[0]);
            for(int j=0;j<12;j++)
            {
                V q=Rim(lower,path[j+1]),r=Rim(upper,path[j+1]);
                V normal=(q-a).Cross(b-a).Unit;
                if(normal.Dot(eye-a)>0)
                {
                    int k=Math.Min(j,11-j);
                    bool lens=glass!=0&&k<=1;
                    int tint=lens?glass:k==2&&trim!=0?trim:k>=3&&nape!=0?nape:shell;
                    if(shield&&k==0)tint=0x46566A;
                    double gain=lens?(k==0?1.12:.72):Math.Clamp(.925+.2*normal.Z-.17*normal.X-.075*normal.Y,.54,1.21);
                    int Channel(int v)=>Math.Clamp((int)(gain*(v&255)),0,255);
                    int ink=Channel(tint>>16)<<16|Channel(tint>>8)<<8|Channel(tint);
                    if(!lens)ink=Coated(tint,ink,normal);
                    void Panel(V p0,V p1,V p2,V p3,int color,Finish finish=Finish.Enamel)
                    {
                        Quad(p0,p1,p2,p3,color);
                        surfaces[^1].Finish=finish;
                    }
                    if(lens)
                        Panel(a,q,r,b,ink,j==0?Finish.Sapphire:Finish.Flight);
                    else if(seam!=0&&(k==1||k==4))
                    {
                        double left=j<6?.058:.942;
                        V low=a+(q-a)*left,high=b+(r-b)*left;
                        Panel(a,low,high,b,j<6?seam:ink);
                        Panel(low,q,r,high,j<6?ink:seam);
                    }
                    else if(rim&&k==2)
                    {
                        for(int i=0;i<5;i++)
                        {
                            double left=i*.2,right=(i+1)*.2;
                            Panel(a+(q-a)*left,a+(q-a)*right,b+(r-b)*right,b+(r-b)*left,
                                i%2==1?0x343B40:ink);
                        }
                    }
                    else Panel(a,q,r,b,ink);
                }
                a=q;b=r;
            }
        }
        public void Intake(V grille,V x,V up,V n)
        {
            // Alternating inset and raised strips share both end vertices.
            // This remains legible from the front and at grazing angles.
            V Point(double t,bool top,double h)=>grille+x*(t*(top?3.05:2.24))+
                up*(top?2.16:-1.92)+n*h;
            for(int j=0;j<11;j++)
            {
                double l=(j-5.5)/5.5,r=(j-4.5)/5.5;
                bool rib=(j&1)==1;
                double h=rib?.24:0;
                V a=Point(l,false,h),b=Point(r,false,h),c=Point(r,true,h),d=Point(l,true,h);
                Mark(n,a,b,c,d,rib?j==5?0x849599:0x5C6E80:0x111C27);
                if(!rib)continue;
                Mark(x*(-1),Point(l,false,0),a,d,Point(l,true,0),0x293440);
                Mark(x,Point(r,false,0),b,c,Point(r,true,0),0x303F52);
            }
            for(int s=-1;s<=1;s+=2)
            {
                V a=Point(s,false,0),b=Point(s,true,0);
                Mark(x*s+n,a,b,b+x*(s*.36)-n*.57,a+x*(s*.51)-n*.67,0x3A4B5A);
            }
            Mark(n+up,Point(-1,true,0),Point(1,true,0),Point(1,true,-.6)+up*.32,Point(-1,true,-.6)+up*.32,0x8597A6);
            Mark(n-up,Point(-1,false,0),Point(1,false,0),Point(1,false,-.6)-up*.32,Point(-1,false,-.6)-up*.32,Ballast);
        }

        // A glass objective with a hot centre. No directional lighting is
        // applied to its radiant faces, even when the head turns away from sun.
        internal void Sensor(V centre,V along,V up)
        {
            if(along.Dot(eye-centre)<=0)return;
            V axis=along.Cross(up).Unit;
            V height=axis.Cross(along);
            void Ring(double radius,double step,int color,double dx=0,double dz=0)
            {
                var outline=Vertices(12);
                V origin=centre+along*step+axis*dx+height*dz;
                for(int i=0;i<12;i++)
                {
                    double a=i*Math.PI/6;
                    outline[i]=origin+axis*(radius*Math.Cos(a))-height*(radius*Math.Sin(a));
                }
                Add(outline,color);
                surfaces[^1].Finish=Finish.None;
            }
            Ring(1.46,0,0xA8581A);
            Ring(1.23,.06,0xFF8A00);
            Ring(.88,.16,0xFFBD26);
            Ring(.49,.21,0xFFE488);
            Ring(.29,.26,0xFFF9E6,-.38,.42);
        }
    }

    private static void TacticalHelmet(Mesh m,ActorView actor,V head,V x,V f,V u,int paint,bool light)
    {
        V H(double i,double j,double k)=>head+x*i+f*j+u*k;
        void Skin(HeadRing lo,HeadRing hi,int coat,int glass=0,int trim=0,int rear=0)=>
            m.Helmet(head,x,f,u,lo,hi,coat,glass,trim,rear);
        bool pilot=actor.Class==Specialty.Pilot,medic=actor.Medic,engineer=actor.Engineer;
        int cap=actor.Hit?paint:!light?CombatWhite:medic?Porcelain:engineer?0xE99424:pilot?0x345E86:0x394252;
        int band=light?engineer?SignalYellow:medic?Surgical:pilot?0x80C6E2:Hazard:0xD59544;
        if(!light)
        {
            // The dark gasket surrounds the glass. The wedge at each temple
            // and the chin vents are flush with the lower face guard.
            var throat=new HeadRing(-11.25,3.54,4.27,4.03);
            var chin=new HeadRing(-8.99,4.46,5.28,7.19,-1.47);
            var jaw=new HeadRing(-6.19,5.63,6.17,7.61,-1.09);
            var seal=new HeadRing(-5.84,5.86,6.38,7.78,-1.18);
            var lower=new HeadRing(-2.39,6.07,6.64,8.05,-1.12);
            var gasket=new HeadRing(-2.1,6.31,6.97,8.31,-1.05);
            var brim=new HeadRing(-1.61,6.49,7.01,8.58,-1.14);
            var crown=new HeadRing(.87,5.87,6.76,7.31,-.54);
            var temple=new HeadRing(2.67,4.21,5.25,4.98,-.19);
            var crest=new HeadRing(3.43,2.38,3.31,2.57,-.09);
            Skin(throat,chin,0x293443);
            Skin(chin,jaw,cap,trim:0xA9A392,rear:0xC4BDAB);
            Skin(jaw,seal,0x141E29,trim:cap,rear:cap);
            Skin(seal,lower,cap,0x193958,cap,cap);
            Skin(lower,gasket,0x192331,trim:cap,rear:cap);
            m.Helmet(head,x,f,u,gasket,brim,0xD6CEBD,0,cap,cap,rim:true);
            m.Helmet(head,x,f,u,brim,crown,cap,seam:0x8B8A7E);
            m.Helmet(head,x,f,u,crown,temple,cap,seam:0x8B8A7E);
            m.Helmet(head,x,f,u,temple,crest,cap,seam:0x9E9B8C);
            Skin(crest,new(3.69,.09,.09,.09),cap);

            ReadOnlySpan<(double,double)> cheek=stackalloc (double,double)[]{
                (-1.88,.97),(-.58,1.36),(1.54,1.13),(.44,-1.11),(-.43,-1.26)};
            ReadOnlySpan<(double,double)> cover=stackalloc (double,double)[]{
                (-2.32,2.28),(.44,2.84),(2.01,1.95),(2.48,-.41),(1.53,-2.62),(-1.22,-2.59),(-2.43,-1.38)};
            for(int s=-1;s<=1;s+=2)
            {
                V n=x*s;
                m.Bevel(H(s*5.58,.27,-7.59),H(s*5.96,-1.01,-1.02),f,2.46,1.41,0x9B9A90,.84);
                m.Stamp(H(s*7.37,-.41,-4.12),f,u,n,cap,0x696963,cover,.11,.44);
                m.Part(H(s*7.53,.61,-5.75),H(s*7.53,.05,-2.34),f,.78,.28,0x383740);
                m.Part(H(s*7.81,.49,-5.42),H(s*7.81,.11,-2.74),f,.51,.17,0xFF9620);
                for(int j=-1;j<=1;j+=2)
                    m.Round(H(s*7.49,-1.07,-4.18+j*1.41),H(s*7.84,-1.07,-4.18+j*1.41),f,.27,.27,0x7C827C);
                V bevel=(f*.68+n*.74).Unit;
                V guide=(n*.68-f*.74).Unit;
                V point=H(s*3.86,6.28,-8.24);
                m.Stamp(point,guide,u,bevel,0xCEC2AB,0x484441,cheek,.15,.25);
                V vent=point+bevel*.21;
                m.Mark(bevel,vent-guide*.46-u*.76,vent-guide*.14-u*.76,
                    vent+guide*.53+u*.88,vent+guide*.12+u*.88,0x303135);
                m.Mark(bevel,vent-guide*.14-u*.76,vent-guide*.04-u*.76,
                    vent+guide*.64+u*.88,vent+guide*.53+u*.88,0x827C72);
            }
            m.Bevel(H(0,7.08,-10.32),H(0,7.26,-9.35),x,1.05,.34,0x9C9688,1.45);
            m.Part(H(0,7.56,-10.08),H(0,7.64,-9.63),x,.91,.16,0x2F3640);
            m.Bevel(H(0,-6.32,-6.44),H(0,-6.92,-1.61),x,3.28,.97,0xABA9A1);
            m.Part(H(0,-7.65,-5.12),H(0,-7.73,-4.43),x,2.12,.15,Ballast);
            return;
        }
        // The soft hood, seal and lens are contiguous sections. There is no
        // opaque mask sitting behind a second, almost coplanar pair of glasses.
        m.CrewHead(head,x,f,u,cap,band,medic,engineer,pilot);
        if(pilot)
        {
            // Harness and filter below the glass, connected to the chest pack.
            m.Bevel(H(0,5.02,-10.51),H(0,6.17,-7.3),x,2.24,1.44,0x293342,.78);
            m.Round(H(0,6.44,-9.41),H(0,7.44,-9.41),x,1.45,1.45,AlloyEdge,.96,true);
            m.Round(H(0,7.31,-9.41),H(0,8.06,-9.41),x,1.32,1.32,Boot,.91);
            var prev=H(0,8.06,-9.41);
            for(int j=1;j<=7;j++)
            {
                double k=j/7d;
                V q=H(6.31*k,8.06+1.79*Math.Sin(k*Math.PI),-9.41-10.74*k);
                m.Round(prev,q+(q-prev)*.08,x,.95,1.02,(j&1)==0?Boot:ShellPlate,.97);
                prev=q;
            }
        }
        else
        {
            if(engineer)
            {
                m.Bevel(H(0,6.13,-1.69),H(0,5.44,.7),x,1.83,.9,0x273342,.87);
                m.Round(H(0,6.67,-.51),H(0,7.21,-.51),x,1.02,1.02,AlloyEdge,.94,true);
                m.Round(H(0,7.16,-.51),H(0,7.36,-.51),x,.72,.72,0xFFEBBC);
                // Replaceable twin particulate filters on the work respirator.
                m.Bevel(H(0,5.46,-10.07),H(0,6.42,-6.8),x,2.44,1.22,0x383D46,.69);
                for(int s=-1;s<=1;s+=2)
                {
                    V axis=(x*s+f*.42).Unit,centre=H(s*3.13,4.35,-8.19);
                    m.Round(centre-axis*.97,centre+axis*.86,u,1.51,1.58,Joint,1.13,true);
                    m.Round(centre+axis*.77,centre+axis*1.53,u,1.53,1.61,0xE8871A,.93,true);
                    m.Round(centre+axis*1.51,centre+axis*1.86,u,1.19,1.21,0x202830,.83,true);
                }
                for(int j=0;j<3;j++)
                {
                    V q=H(0,6.95+j*.17,-9.34+j*.61);
                    m.Part(q,q+u*.25,x,1.22,.16,0x111825);
                }
            }
        }
        if(!engineer&&!pilot)
        {
            // Jointed boom, clear of the cheek and lower lip.
            m.Round(H(-5.83,.2,-6.2),H(-4.89,5.3,-8.56),x,.22,.22,Joint);
            m.Round(H(-4.89,5.3,-8.56),H(-3.59,6.64,-8.63),u,.22,.22,Joint);
            m.Round(H(-3.73,6.61,-8.64),H(-1.92,7.12,-8.71),u,.48,.52,ShellPlate,.9,true);
            m.Round(H(-2.01,7.09,-8.71),H(-1.75,7.16,-8.71),u,.41,.42,Boot);
        }
        for(int s=-1;s<=1;s+=2)
        {
            double press=engineer?.58:0;
            m.Part(H(s*(5.34+press),-1.11,-3.1),H(s*(4.89+press),-1.72,.05),f,.65,.47,0x242B36);
            m.Part(H(s*(5.74+press),-1.22,-2.36),H(s*(5.51+press),-1.54,-1.05),f,.48,.23,ShellPlate);
            m.Round(H(s*4.38,-.94,-4.76),H(s*5.69,-.94,-4.76),f,2.28,2.49,Joint,.96,true);
            m.Round(H(s*5.68,-.94,-4.76),H(s*6.28,-.94,-4.76),f,2.04,2.25,0x525C6C,.87,true);
            m.Round(H(s*6.27,-.94,-4.76),H(s*6.55,-.94,-4.76),f,1.55,1.66,0x282E37,.96,true);
            m.Round(H(s*6.54,-.94,-4.76),H(s*6.71,-.94,-4.76),f,.81,.9,band,.93);
            if(pilot)
            {
                m.Part(H(s*5.56,-.32,-5.75),H(s*2.15,6.11,-9.16),u,.56,.58,ShellPlate);
                m.Part(H(s*5.12,1.26,-6.57),H(s*3.48,4.64,-8.4),u,.38,.51,0x91A6AB);
            }
        }
    }
}
