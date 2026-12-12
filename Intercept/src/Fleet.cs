namespace CadDustLab;
internal static partial class WorldArt
{
    internal static IEnumerable<Patch> Vehicle(V eye,bool machine,int type,V v,double course,double travel,double time)
    {
        const int carbon=0x172333,dark=0x253448,steel=0x51677C,bone=0xC2D3D7,glass=0x18536C,
            amber=0xFF763E,lamp=0xFFF0B4,sea=0x277D85,glow=0x5DFFDA;
        var m=new Mesh(eye,machine?-5010:-5011);
        V x=new(Math.Cos(course),Math.Sin(course),0),y=Z.Cross(x);
        bool near=(eye-v).Length<640;
        if(type==3)v+=Z*(2.5*Math.Sin(time*2.7));
        V P(double a,double b,double h)=>v+x*a+y*b+Z*h;
        void Hull(double a,double b,double width,double depth,int color,double tip=1)=>
            m.Round(P(0,0,a),P(0,0,b),x,width,depth,color,tip,near);
        void Slab(double a,double b,double h,double l,double w,double thick,int color,double tip=1)=>
            m.Part(P(a,b,h),P(a,b,h+thick),x,l,w,color,tip);
        if(!machine)
        {
            if(type==1)
            {
                // Outrider. Exposed roll cage, open wheel arches and a low sloping nose.
                Slab(0,0,-13,36,17,9,carbon,.9);
                Slab(0,0,-5,39,19,10,amber,.89);
                m.Part(P(8,0,6),P(39,0,1),y,17,5,steel,.8);
                Slab(-4,0,4,19,15,16,glass,.67);
                Slab(-6,0,20,14,12,3,bone);
                Slab(-28,0,6,6,16,7,dark,.78);
                Slab(37,0,-7,4,20,4,carbon);
                foreach(int s in new[]{-1,1})
                {
                    m.Part(P(17,s*15,4),P(7,s*11,21),y,1.6,1.6,carbon);
                    m.Part(P(-21,s*14,5),P(-18,s*11,21),y,1.8,1.8,carbon);
                    m.Part(P(-20,s*16,6),P(17,s*16,6),y,1.6,2.2,bone);
                    Slab(35,s*10,1,4,5,3,lamp);
                    foreach(int k in new[]{-1,1})
                    {
                        V hub=P(k*25,s*21,-12);
                        m.Round(hub-y*7,hub+y*7,x,14,14,carbon,1,near);
                        V face=hub+y*(s*7);
                        m.Round(face,face+y*(s*1),x,9,9,steel,.9);
                        m.Round(face+y*s,face+y*(s*2),x,5,5,amber);
                        if(near)
                        {
                            V d=(x*Math.Cos(travel/14)+Z*Math.Sin(travel/14))*4.5;
                            m.Part(face+y*(s*2.4)-d,face+y*(s*2.4)+d,y,.7,1.2,bone);
                            Slab(k*25,s*21,2.5,12,8,2,dark);
                        }
                    }
                }
            }
            else if(type==2)
            {
                // Rhino. Broad segmented skirts and an offset, stepped turret.
                foreach(int s in new[]{-1,1})
                {
                    m.Round(P(0,s*21,-14)-y*9,P(0,s*21,-14)+y*9,x,51,13,carbon,1,near);
                    for(int i=-2;i<=2;i++)
                    {
                        if(near)
                        {
                            m.Round(P(i*17,s*29,-15),P(i*17,s*31,-15),x,8,8,steel);
                            m.Round(P(i*17,s*31,-15),P(i*17,s*32,-15),x,3,3,carbon);
                        }
                        Slab(i*17,s*24,-9,7.7,8,11,i==1?amber:steel,.86);
                    }
                }
                Slab(0,0,-7,46,26,14,dark,.81);
                Slab(0,0,7,36,22,4,bone,.86);
                m.Round(P(-6,0,11),P(-7,0,25),x,28,23,steel,.73,near);
                m.Round(P(10,0,18),P(66,0,19),y,5,5,carbon,.65);
                m.Round(P(56,0,19),P(62,0,19),y,4.5,4.5,amber);
                Slab(-12,0,25,11,10,5,carbon,.71);
                Slab(-6,0,29,6,7,2,lamp);
                Slab(30,0,8,6,18,3,amber);
            }
            else
            {
                // Kestrel. Two lift fans, swept wings, split tail.
                m.Round(P(-42,0,1),P(18,0,0),y,9,9,steel,1.8,near);
                m.Round(P(18,0,0),P(43,0,-4),y,16,14,bone,.4,near);
                m.Round(P(1,0,9),P(32,0,4),y,12,12,glass,.67,near);
                foreach(int s in new[]{-1,1})
                {
                    m.Part(P(7,s*8,3),P(-12,s*44,6),x,18,4,amber,.65);
                    m.Part(P(-29,s*4,5),P(-44,s*13,23),x,10,3,amber,.48);
                    V hub=P(-10,s*41,8);
                    m.Round(hub-Z*9,hub+Z*4,x,16,16,carbon,1.14,near);
                    m.Round(hub+Z*4,hub+Z*6,x,18,18,bone,1,near);
                    m.Round(hub+Z*6,hub+Z*6.5,x,15,15,steel,1,near);
                    for(int j=0;near&&j<3;j++)
                    {
                        double a=time*11+j*Math.PI/3;
                        V d=x*Math.Cos(a)+y*Math.Sin(a);
                        m.Part(hub+Z*7-d*14,hub+Z*7+d*14,Z,.8,2.1,dark);
                    }
                    m.Round(hub+Z*7,hub+Z*9,x,5,5,amber);
                    m.Round(hub-Z*8,hub-Z*16,x,9,9,lamp,.34);
                }
            }
        }
        else if(type==3)
        {
            // Vault. A broad swept manta wing, a split prow and two trailing fins.
            const int obsidian=0x203147,alloy=0x527989,ceramic=0x97D6D6,cyan=0x72FFF3;
            m.Round(P(-44,0,1),P(16,0,3),y,8,7,obsidian,1.9,near);
            m.Round(P(16,0,3),P(48,0,-6),y,15,12,sea,.06,near);
            m.Round(P(-21,0,10),P(12,0,14),y,8,5,alloy,1.1);
            m.Round(P(12,0,14),P(32,0,2),y,8,5,cyan,.12);
            foreach(int k in new[]{-1,1})
            {
                V root=P(11,10*k,4),joint=P(0,39*k,11),wing=P(-36,80*k,0);
                m.Part(root,joint,x,28,8,sea,.74);
                m.Part(joint,wing,x,21,6,obsidian,.08);
                m.Part(root+Z*6,joint+Z*5,x,23,3,alloy,.8);
                m.Part(joint+Z*5,wing+Z*2,x,18,3,ceramic,.06);
                m.Part(root+x*27,joint+x*20,x,3,5,obsidian,.76);
                m.Part(joint+x*20,wing,x,3,4,cyan,.26);
                m.Part(P(20,k*12,6),P(54,k*6,-9),y,5,7,obsidian,.13);
                m.Part(P(28,k*16,6),P(49,k*8,-6),y,2,2,glow,.48);
                m.Part(P(-13,19*k,6),P(-51,33*k,29),y,6,8,sea,.14);
                m.Part(P(-24,23*k,18),P(-51,33*k,30),y,2,2,glow,.26);
                m.Round(P(-5,k*27,1),P(-37,k*36,-4),y,8,8,carbon,.74);
                m.Round(P(-37,k*36,-4),P(-46,k*39,-5),y,6,6,cyan,.22);
                if(near)for(int j=0;j<3;j++)
                {
                    var p=P(14-j*7,k*29,13);
                    m.Part(p,p-x*3+y*(k*11)+Z*4,x,1.6,1.35,obsidian);
                }
            }
            m.Part(P(24,0,-7),P(-24,0,-9),y,5,3,0x37DAC5,.47);
        }
        else
        {
            if(type==1)v+=Z*(2*Math.Sin(time*4));
            Hull(-13,6,type==2?32:22,type==2?28:20,dark,1.12);
            Hull(6,10,type==2?36:24,type==2?31:22,glow,.93);
            Hull(10,type==3?26:21,type==2?34:23,type==2?29:21,sea,.37);
            m.Round(P(15,0,2),P(26,0,2),y,12,10,carbon,.73);
            m.Round(P(26,0,2),P(27,0,2),y,7,6,glow);
            if(type==1)
            {
                // Glint. Three revolving crescent vanes hovering above the ground.
                for(int i=0;i<3;i++)
                {
                    double a=time*.74+i*Math.Tau/3;
                    V d=x*Math.Cos(a)+y*Math.Sin(a),u=Z.Cross(d),joint=v+d*29;
                    m.Part(v+d*12,joint, Z,3,6,steel);
                    m.Part(joint-u*17-d*5-Z*9,joint+Z*6,d,5,7,sea,1.5);
                    m.Part(joint+Z*6,joint+u*24-d*6+Z*14,d,8,10,bone,.12);
                    m.Part(joint+d*7+Z*4,joint+u*16+d*3+Z*9,d,1,2,glow,.47);
                    m.Round(joint-Z*7,joint-Z*16,d,7,7,glow,.19);
                }
            }
            else if(type==2)
            {
                // Hive. Six articulated legs with alternating support tripods.
                for(int i=0;i<6;i++)
                {
                    double a=(i+.5)*Math.Tau/6;
                    V d=x*Math.Cos(a)+y*Math.Sin(a),u=Z.Cross(d);
                    double turn=travel/12+i*Math.PI;
                    V knee=v+d*44+Z*12+x*(4*Math.Sin(turn));
                    V toe=v+d*57-Z*(26-7*Math.Max(0,Math.Cos(turn)))+x*(9*Math.Sin(turn));
                    m.Round(v+d*18-Z*3,knee,u,8,8,steel,.74);
                    m.Round(knee-u*7,knee+u*7,d,8,8,carbon);
                    m.Round(knee,toe,u,7,7,sea,.32);
                    m.Round(knee,knee+(toe-knee)*.16,u,7.6,7.6,glow,.93);
                    m.Part(toe,toe+Z*6,d,5,4,dark,.75);
                }
                Hull(21,27,13,12,bone,.7);
            }
        }
        return m.Sorted();
    }
}
