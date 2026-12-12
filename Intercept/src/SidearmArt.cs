namespace CadDustLab;

// A set of original sci-fi props. The art space is shared with the single
// gauntlet. Each profile is cached for both the demo and the CAD renderer.
internal static class SidearmArt
{
    internal static V Bake(WeaponSpec model,Func<double,double,double,V> p,Action<int,V[]> polygon)
    {
        const int midnight=0x101D2B, graphite=0x24364C, iron=0x435A70, silver=0x92ACB8;
        int enamel=KitArt.Enamel(model), light=KitArt.Signal(model);
        bool arc=model.MenuSlot==4, broad=model.MenuSlot==3, slim=model.MenuSlot==2;
        double length=arc?1.84:broad?1.97:slim?1.935:1.695;
        int Tone(int c,double q)
        {
            int Ch(int n)=>Math.Min(255,(int)((n&255)*q));
            return Ch(c>>16)<<16|Ch(c>>8)<<8|Ch(c);
        }
        void Face(int c,params V[] vs)=>polygon(c,vs);
        // Connecting two different profiles makes the outer contours taper
        // and gives the coloured shells separate sloping facets.
        void Hull(double a,double b,double x,double y,double w,double h,int color,
            double bevel=.35,double tip=1,double raise=0)
        {
            V[] Ring(double d,double s,double dy)
            {
                double r=w*s,t=h*s,u=Math.Min(r,t)*bevel;
                V At(double i,double j)=>p(x+i,y+j+dy,d);
                return new[]{At(-r+u,t),At(r-u,t),At(r,t-u),At(r,-t+u),
                    At(r-u,-t),At(-r+u,-t),At(-r,-t+u),At(-r,t-u)};
            }
            var far=Ring(a,tip,raise);var near=Ring(b,1,0);
            void Edge(int i,int j,double q)=>Face(Tone(color,q),far[i],far[j],near[j],near[i]);
            Edge(5,6,.47);Edge(6,7,.87);Edge(7,0,1.19);Edge(0,1,1.46);
            Face(Tone(color,.63),near);
        }
        void Disc(double z,double x,double y,double r,int c,int sides=12)=>
            Face(c,Enumerable.Range(0,sides).Select(i=>p(x+r*Math.Cos(i*Math.Tau/sides),y+r*Math.Sin(i*Math.Tau/sides),z)).ToArray());
        void Plate(double x,int c,params (double d,double y)[] points)=>
            Face(c,points.Select(q=>p(x,q.y,q.d)).ToArray());
        // Shared recessed lower silhouette and a clearly visible gap at the wrist.
        Hull(1.245,1.014,0,-94,37,48,midnight,.36,.91,18);
        Hull(1.36,1.06,0,-48,42,26,graphite,.27,.68,11);
        Plate(-34,midnight,(1.48,-17),(1.39,-20),(1.32,-65),(1.17,-74),(1.15,-87),(1.36,-77));
        Plate(-35,iron,(1.457,-23),(1.431,-26),(1.337,-68),(1.355,-68));
        if(arc)
        {
            // ARC · forked ceramic fins surround a luminous central spine.
            Hull(length,1.27,0,14,26,28,0x296273,.7);
            Hull(1.795,1.24,0,21,21,23,light,.8);
            for(int s=-1;s<=1;s+=2)
            {
                Hull(1.78,1.28,s*42,18,19,51,enamel,.51,.44,31);
                Hull(1.56,1.33,s*45,43,20,20,0xF5DCC7,.45,.56,22);
            }
            Hull(1.53,1.02,0,-7,54,39,graphite,.58,.77);
            for(int i=0;i<3;i++)
            {
                double d=1.5-i*.084;
                Hull(d,d-.029,-46,1,14,38,i==1?0xB4FFFF:light,.71);
            }
        }
        else if(broad)
        {
            // ANVIL · deep shoulders, floating ivory plates, amber windows.
            Hull(length,1.33,0,4,58,68,graphite,.39,.68,6);
            Hull(1.92,1.76,0,11,56,56,iron,.45,1.06);
            Hull(1.76,1.43,0,18,60,58,enamel,.38,.84,0);
            Hull(1.47,1.25,0,4,62,64,midnight,.55,.93);
            Hull(1.31,1.04,0,5,55,61,enamel,.54,1.1,2);
            Hull(1.72,1.21,-55,4,18,39,0x9E6334,.54,.91,9);
            for(int k=0;k<3;k++)
            {
                double z=1.67-.134*k;
                Plate(-74,midnight,(z,30),(z-.079,30),(z-.11,-22),(z-.031,-22));
                Plate(-75,light,(z-.009,22),(z-.064,22),(z-.07,8),(z-.015,8));
            }
            Hull(1.7,1.125,0,73,28,13,iron,.62,.75);
        }
        else if(slim)
        {
            // MICA · a slim rounded nose, split teal crest and dark lower keel.
            Hull(length,1.49,0,8,28,29,midnight,.64);
            for(int k=0;k<3;k++)
                Hull(1.91-k*.09,1.876-k*.09,0,8,30,31,k==1?enamel:iron,.58);
            Hull(1.63,1.045,0,-5,40,44,graphite,.7,.76,9);
            Hull(1.54,1.07,0,31,42,24,enamel,.46,.91,12);
            Hull(1.53,1.29,-22,60,11,12,silver,.47,.54);
            Plate(-42,midnight,(1.48,28),(1.23,31),(1.28,12),(1.45,12));
            Plate(-43,light,(1.46,23),(1.29,23),(1.306,19),(1.44,19));
            Hull(1.44,1.22,-30,-24,18,17,iron,.51,.53,5);
        }
        else
        {
            // LARK · stepped two-tone shell, bright beak and swept cheek.
            Hull(length,1.24,0,6,36,33,midnight,.57,.79,4);
            Hull(1.64,1.51,0,9,42,40,iron,.52,.86);
            Hull(1.55,1.045,0,10,46,43,graphite,.39,.9,6);
            Hull(1.58,1.37,0,26,47,38,enamel,.52,.83,2);
            Hull(1.44,1.12,0,42,37,18,0xACBFC2,.48,.96,2);
            Hull(1.345,1.095,0,11,49,39,iron,.39,.86,6);
            Hull(1.54,1.395,0,-24,41,20,graphite,.45,.7,9);
            Plate(-48,enamel,(1.546,42),(1.286,31),(1.205,-4),(1.435,-10),(1.53,6));
            Plate(-49,Tone(enamel,1.48),(1.54,40),(1.288,30),(1.279,24),(1.519,35));
            Plate(-50,midnight,(1.459,25),(1.294,20),(1.258,6),(1.421,7));
            Plate(-51,light,(1.434,20),(1.355,18),(1.343,12),(1.418,13));
        }
        // Raised crown and inset sockets give each item an identifiable back.
        double height=broad?65:slim?48:arc?58:54, radius=slim?39:broad?55:48;
        Hull(1.132,.986,0,3,radius,height,graphite,arc?.65:.42,1.04);
        Hull(1.072,.977,0,9,radius-4,height-10,iron,.5);
        Hull(.984,.97,0,7,radius-10,height-15,midnight,.54);
        if(arc)
        {
            Disc(.968,0,9,31,enamel);Disc(.966,0,9,24,0x0F3849);Disc(.965,0,9,17,light);
            Disc(.964,-4,14,8,0xECFFFF);
        }
        else
        {
            Hull(.976,.969,0,10,radius-17,height-26,0x39536A,.59);
            if(broad)
            {
                Disc(.965,0,8,21,midnight,6);Disc(.961,0,8,15,light,6);Disc(.959,0,8,7,graphite,6);
            }
            else
            {
                int n=slim?2:3;
                for(int i=0;i<n;i++)
                {
                    double x=(i-(n-1)*.5)*12;
                    Face(i==n-1?light:0x9FF7DF,p(x-4,9,.96),p(x+4,9,.96),p(x+4,16,.96),p(x-4,16,.96));
                }
            }
        }
        for(int s=-1;s<=1;s+=2)
        {
            Hull(1.17,1.028,s*(radius-18),height+5,10,13,midnight,.48,.78,1);
            Disc(1.025,s*(radius-18),height+7,4.2,light,8);
        }
        return p(0,10,length);
    }
}
