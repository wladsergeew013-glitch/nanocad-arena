namespace CadDustLab;
internal static partial class WorldArt
{
    private static readonly (double,double)[] GravEllipse={(1,0),(.92,.44),(.61,.85),(0,1),(-.61,.85),(-.92,.44),
                (-1,0),(-.92,-.44),(-.6,-.85),(0,-1),(.6,-.85),(.92,-.44)};
    private static readonly (double,double,double,double,double)[] GravBody={(-54,0,1,.75,.9),(-47,0,1,18,8),(-34,0,2,27,13),(-8,0,3,33,16),
            (9,0,3,29,14),(21,0,.4,18,11),(27,0,-1,10,7),(30,0,-3,.72,1.81)};
    private static readonly (double,double,double,double,double)[] GravBelly={(-46,0,-6,2,1),(-32,0,-8,22,6),(-16,0,-8.5,26,8),(10,0,-8.3,25,6.6),
            (20,0,-8,16,5.4),(27,0,-5,2,.81)};
    private static readonly (double,double,double,double,double)[] GravLowerWing={(-48,24,-2,2,.81),(-36,27,-3,11,6),(-9,32,-3,14,9),
                 (16,31,-4,14,7),(37,27,-5,11,5.5),(56,21,-6,5,3),(64,18,-6,1,.56)};
    private static readonly (double,double,double,double,double)[] GravUpperWing={(-54,18,3,.54,.67),(-44,23,4,10,6.5),(-30,26.7,5.2,15,9.3),
                 (-13,29,5.6,17,10.5),(10,31,3,16,10.4),(24,30,2,14.4,8.4),
                 (40,26,-.1,11,6.7),(56,21,-2.14,6,3.8),(66,17,-4,.59,.65)};
    private static readonly (double,double,double,double,double)[] GravCanopy={(1,0,14,1,1),(8,0,16,9,8.7),(15,0,14,10,9),
            (24,0,10,7.53,7.8),(30,0,6,1,1)};
    private static readonly (double,double,double,double,double)[] GravGlass={(3,0,17,.4,.7),(9,0,18,8.52,7.47),
            (15,0,16,9.23,7.62),(24,0,12,6.32,6.37),(29,0,8,.52,.9)};
    private static readonly (double,double,double,double,double)[] GravGunHousing={(-29,0,2,.53,.73),(-23,0,2,11,7),
            (-12,0,3,17,11),(2,0,3,17,10),(14,0,.4,11,7),(21,0,-2,.67,.91)};
    private static readonly (double,double,double,double,double)[] GravGunner={(-16,0,11,.4,.6),(-8,0,12,7,5.6),
            (2,0,10,6.27,5.42),(12,0,5,.72,1.31)};
    private static readonly (double,double,double,double,double)[] GravScope={(-14,0,13,.4,.7),(-8,0,13,6.23,5.18),
            (1,0,11.3,5.79,4.96),(11,0,6,.45,1.66)};

    private sealed partial class Mesh
    {
        // Interpolate a hull through elliptical stations. The same transform
        // controls the skin, the suspension and the fittings placed on top.
        public void Skin(V origin,V axis,V side,V up,int main,int belly,int edge,
            ReadOnlySpan<(double at,double drift,double z,double width,double height)> profile,int mirror=1)
        {
            V D(V p)=>(basisZ.Z!=0?Rotate(p):p)*scale;
            var centre=pivot+D(origin-pivot);
            V a=D(axis),b=D(side),c=D(up);
            Span<V> previous=stackalloc V[12];
            Span<V> row=stackalloc V[12];
            ReadOnlySpan<(double y,double z)> ellipse=GravEllipse;
            for(int i=0;i<profile.Length;i++)
            {
                var p=profile[i];
                V here=centre+a*p.at+b*(p.drift*mirror)+c*p.z;
                for(int j=0;j<12;j++)row[j]=here+b*(ellipse[j].y*p.width)+c*(ellipse[j].z*p.height);
                if(i>0)for(int j=0;j<12;j++)
                {
                    int h=(j+1)%12;
                    var n=(previous[h]-previous[j]).Cross(row[j]-previous[j]);
                    if(n.Dot(eye-previous[j])<=0)continue;
                    n=n.Unit;
                    int tint=j is 0 or 5?edge:j<6?main:belly;
                    double lum=.86+.28*n.Z-.14*n.Y-.09*n.X;
                    int L(int chan)=>Math.Clamp((int)(lum*(chan&255)),0,255);
                    int lit=L(tint>>16)<<16|L(tint>>8)<<8|L(tint);
                    Quad(previous[j],previous[h],row[h],row[j],Coated(tint,lit,n));
                }
                row.CopyTo(previous);
            }
        }
    }

    private static void GravShell(Mesh m,V v,V x,V y,bool tank,bool burning,double time)
    {
        const int carbon=0x172333,steel=0x51677C,skin=0x197984,pearl=0xBEDCE4,
            pale=0x49BDB6,shadow=0x245664,power=0x5DFFDA,glass=0x15344E;
        bool fine=m.Hardware;
        double k=tank?1:.76;
        V P(double l,double b,double h)=>v+(x*l+y*b+Z*h)*k;
        var a=x*k;
        var b=y*k;
        var z=Z*k;
        // Upper shell with a steep central nacelle and a slit down the bow.
        m.Skin(v,a,b,z,skin,carbon,shadow,
            GravBody);
        m.Skin(v,a,b,z,shadow,carbon,power,
            GravBelly);
        for(int s=-1;s<=1;s+=2)
        {
            // Razor bow. A dark floating skirt with a separate solid upper
            // leaf, narrowing ahead of the cockpit to leave an open centre.
            m.Skin(v,a,b,z,shadow,carbon,power,
                GravLowerWing,s);
            m.Skin(v,a,b,z,skin,shadow,pale,
                GravUpperWing,s);
            m.Bevel(P(55,21.4*s,-1.89),P(66.57,s*17,-4),y,6.51*k,4.69*k,pearl,.16);
            m.Bevel(P(53.2,21.82*s,1.12),P(57.28,20.44*s,.67),y,5.49*k,.93*k,shadow,.76);
            m.Bevel(P(-11,46.6*s,5),P(11,46.23*s,2.7),Z,2.12*k,1.26*k,shadow,.81);
            m.Bevel(P(-8,47.79*s,5),P(7,47.52*s,2.87),Z,.87*k,.44*k,power,.69);
            m.Bevel(P(12,46*s,3),P(42,36.64*s,-.6),Z,1.92*k,1.12*k,pearl,.38);
            // Angled aft fins, cooler ribs and ion exhaust ports.
            m.Bevel(P(-22,s*37,9),P(-54,s*34,23),y,3.02*k,4.34*k,shadow,.19);
            m.Bevel(P(-27,s*36.82,13.2),P(-54,s*34,23),y,1.76*k,1.11*k,pale,.28);
            var jack=P(-41,s*24,-1);
            m.Round(jack,P(-51,s*24,-2),y,9.3*k,8.1*k,steel,.8,fine);
            m.Round(P(-50,s*24,-2),P(-53,s*24,-2),y,7.44*k,6.9*k,carbon,.91,fine);
            m.Round(P(-53,s*24,-2),P(-53.31,s*24,-2),y,5.66*k,4.9*k,power,.95,fine);
            m.Round(P(-53.36,s*24,-2),P(-53.63,s*24,-2),y,3.8*k,3.3*k,0xF5FFFF,.87,fine);
            m.Round(P(-7,s*31,-7),P(-7,s*31,-14),x,12*k,10*k,carbon,.78,fine);
            m.Round(P(-7,s*31,-14),P(-7,s*31,-15),x,8.12*k,7.47*k,power,.96,fine);
            if(burning)
            {
                m.EnginePlume(P(-54,s*24,-2),x*(-1)-Z*.47,40*k,9*k,time+s*.09,true);
                m.EnginePlume(P(-7,s*31,-15),Z*(-1)-x*.24,32*k,11*k,time+s*.11,true);
            }
            if(!fine)continue;
            // Dark recessed elliptical vents with a pearl lip.
            V port=P(7,31*s,12.86);
            V n=(Z+x*.135+y*.021*s).Unit;
            V e=y.Cross(n).Unit;
            m.Round(port-n*(3.52*k),port+n*k,e,12.53*k,8.75*k,shadow,.94,true);
            m.Round(port+n*k,port+n*(1.46*k),e,10.91*k,7.23*k,carbon,.98,true);
            for(int j=-2;j<=2;j++)
            {
                double d=9.14-.69*j*j;
                V q=port+n*(1.65*k)+b*(2.27*j);
                m.Bevel(q-e*(d*k),q+e*(d*k),y,.7*k,.54*k,j==0?power:steel,.81);
            }
            for(int j=0;j<3;j++)
            {
                var slat=P(-28+5.25*j,(41.27+1.31*j)*s,5.27);
                m.Bevel(slat,slat-a*2.7-z*5.96,y,1.33*k,1.03*k,carbon,.85);
            }
            m.Bevel(P(23,28*s,10.7),P(49,22*s,3.84),y,1.82*k,.91*k,pearl,.39);
            m.Bevel(P(31,35*s,7.23),P(38,32*s,5.82),y,1.41*k,.76*k,carbon,.83);
            m.Bevel(P(32,34.9*s,7.82),P(37,32.4*s,6.71),y,.78*k,.42*k,power,.69);
        }
        // Glazed blister, optical seam and a sealed powered ring aft of it.
        m.Skin(v,a,b,z,pearl,shadow,skin,GravCanopy);
        m.Skin(v,a,b,z,glass,carbon,glass,GravGlass);
        if(fine)
        {
            m.Bevel(P(10,0,25.9),P(16,0,23.74),y,.59*k,.4*k,pearl);
            m.Bevel(P(16,0,23.74),P(24,0,18.64),y,.59*k,.4*k,pearl,.78);
            m.Bevel(P(24,0,18.64),P(29.5,0,8),y,.46*k,.4*k,pearl,.69);
            m.Bevel(P(9,-3.93,24.56),P(14,-4.41,23.51),y,.48*k,.62*k,0x337F98);
            m.Bevel(P(15,-4.18,23.22),P(21,-2.62,20.06),y,.38*k,.4*k,0x337F98);
        }
        var well=tank?P(-18.4,0,21.8):v-x*14+Z*14.8;
        m.Round(well-z*18,well-z*4,x,25*k,23*k,skin,.65,fine);
        m.Round(well-z*5,well-z*2,x,15.77*k,14*k,carbon,.93,fine);
        m.Round(well-z*2,well,x,14.8*k,14.7*k,power,.98,fine);
    }

    private static void GravHead(Mesh m,V v,Mount rig,int kind,bool tank,double pulse,int hand)
    {
        const int carbon=0x172333,steel=0x51677C,skin=0x197984,pearl=0xBEDCE4,
            pale=0x49BDB6,shadow=0x245664,power=0x5DFFDA;
        bool fine=m.Hardware;
        double w=rig.Width*(tank?1:.9);
        V y=rig.Side,x=y.Cross(Z);
        V A(double l,double b=0,double h=0)=>v+rig.Pivot+(x*l+y*b+Z*h)*w;
        m.Round(A(0,0,-13),A(0,0,-4),x,15*w,15*w,shadow,.94,fine);
        m.Skin(A(0),x*w,y*w,Z*w,skin,shadow,pale,GravGunHousing);
        m.Skin(A(0),x*w,y*w,Z*w,pearl,skin,pearl,GravGunner);
        m.Skin(A(0),x*w,y*w,Z*w,0x15344E,carbon,shadow,GravScope);
        for(int s=-1;s<=1;s+=2)
        {
            double port=s*rig.Port;
            double drop=0;
            V P(double l,double h=0,double b=0)=>v+rig.Local(l-drop,port+b*s,h);
            var u=rig.Up;
            // Each outer cradle follows the elevation independently of the lid.
            m.Round(A(0,10*s),P(0,0,2),x,7.21*w,7.21*w,steel,.74,fine);
            m.Bevel(A(-12,9*s,5),A(-32,14*s,tank?17:11),y,1.87*w,3.8*w,pale,.28);
            int hot=kind switch{1=>0xFFBD5A,2=>0xCF95FA,3=>0x7ACEFF,_=>power};
            void Tube(double l,double end,double r,int c,double tip=1)=>m.Round(P(l),P(end),y,r*w,r*w,c,tip,fine);
            double span=rig.Span;
            Tube(-13,15,6.23,carbon,.87);
            m.Bevel(P(-11,1.6),P(16,1.21),y,7.77*w,6.6*w,skin,.77);
            m.Bevel(P(-8,7.77),P(14,6.27),y,2.29*w,1.1*w,pearl,.65);
            m.Round(P(-.3,0,6.7),P(-.3,0,8.32),u,4.61*w,4.61*w,carbon,.94,fine);
            m.Round(P(-.3,0,8.32),P(-.3,0,8.64),u,3.27*w,3.27*w,hot,.76,fine);
            Tube(14,19,5.33,steel,.94);
            if(s==hand)drop=BarrelMotion.Slide(tank?4:1,kind,pulse);
            Tube(19,22,4.61,hot);
            Tube(22,span-3.1,kind is 1 or 3?4.71:3.72,carbon,kind==2?.61:.82);
            if(kind==2)
            {
                m.Bevel(P(23,2.6),P(span-11,1.72),y,3.62*w,2.91*w,skin,.47);
                m.Bevel(P(23,-2.6),P(span-11,-1.72),y,3.62*w,2.91*w,shadow,.47);
                m.Bevel(P(24,.08,3.42),P(span-12,.08,2),u,.64*w,.61*w,hot,.85);
            }
            if(kind==1)for(int j=0;j<3;j++)Tube(24+4*j,26+4*j,5.07,skin);
            if(kind==0)Tube(26,39,4.29,shadow,.88);
            if(kind==2)
            {
                Tube(51.5,56,4.91,steel,.85);
                Tube(56,58,4.2,hot);
                Tube(58,62,4.27,shadow,.79);
                Tube(span-9,span-4.1,3.31,carbon);
            }
            double r=kind is 1 or 3?5.3:3.3;
            Tube(span-4.1,span-3,r,pearl);
            Tube(span-3,span-.42,r,steel,.86);
            Tube(span-.42,span,r*.63,hot,.77);
        }
    }
}
