namespace CadDustLab;
internal static partial class WorldArt
{
    // The brow and side panes meet at a spine. Every luminous strip is cut
    // directly in its own plane, so the crown cannot overdraw it in profile.
    private static void FacetHead(Mesh m,V c,V z,V f,V x,int light)
    {
        const int velvet=0x111C30,brim=0x30435F;
        V P(double i,double j,double k)=>c+x*i+f*j+z*k;
        V peak=P(0,9.3,3.04),keel=P(0,6.41,-4.41);
        V ridge=P(0,-6.82,5.68),nape=P(0,-4.61,.12);
        for(int s=-1;s<=1;s+=2)
        {
            V side=x*s;
            var brow=P(s*6.37,2.4,3.88);
            var chin=keel+(brow-peak)*.42;
            var ear=P(s*4.77,-6.45,4.51);
            var rim=P(s*3.1,-4,-.14);
            V line=keel-peak,edge=brow-peak;
            V n=edge.Cross(line).Unit;
            if(n.Dot(f)<0)n=n*(-1);
            V At(double a,double b,double h=0)=>peak+edge*a+line*b+n*h;
            m.Mark(n,peak,brow,chin,keel,velvet);
            m.Mark(n,At(.016,.01,.02),At(.98,.01,.02),At(.91,.093,.02),At(.014,.093,.02),brim);
            m.Mark(n,At(.026,.1,.03),At(.914,.1,.03),At(.41,.94,.03),At(.026,.94,.03),0x071325);
            m.Mark(n,At(.035,.12,.05),At(.58,.12,.05),At(.116,.87,.05),At(.035,.92,.05),0x17263E);
            m.Mark(n,At(.62,.10,.08),At(.735,.10,.08),At(.18,.94,.08),At(.068,.94,.08),0x287D9E);
            m.Mark(n,At(.636,.10,.12),At(.701,.10,.12),At(.145,.94,.12),At(.084,.94,.12),light);
            m.Mark(n,At(.66,.11,.15),At(.686,.11,.15),At(.124,.93,.15),At(.103,.93,.15),0xEBFFFF);
            m.Mark(side,brow,ear,rim,chin,0x243650);
            m.Mark(z,peak,brow,ear,ridge,brim);
            m.Mark(f*(-1),ridge,ear,rim,nape,Servo);
            m.Mark(z*(-1),keel,chin,rim,nape,0x101A2D);
            m.Mark(side,brow+side*.08,ear+side*.08,ear-z*.68+side*.08,brow-z*.74+side*.08,0x51637C);
            // Slender rear fins sweep back well behind the optical unit.
            var baseP=P(s*3.45,-4.68,4.21);
            m.Bevel(baseP-z*1.67,P(s*4.73,-13.02,11.44),x,.84,2.13,brim,.11);
            m.Bevel(baseP-z*1.92,P(s*3.83,-7.3,5.55),x,1.19,1.56,Servo,.74);
            var socket=P(s*3.49,-3.22,1.74);
            m.Round(socket,socket+side*1.27,z,1.57,1.57,Servo);
            m.Round(socket+side*1.28,socket+side*1.42,z,.99,.99,SpindleInk);
        }
        m.Bevel(P(0,0,-4.24),P(0,-2.14,1.7),x,2.08,1.89,Servo,1.14);
    }
    private static void WristEdge(Mesh m,V pivot,V side,V f,V x,int sign,double swing,double beat,int light,bool fine,double time)
    {
        double arc=Math.Max(0,beat);
        var socket=pivot-Z*2.31;
        var elbow=pivot+side*(2.08-arc)-Z*(10.61-arc*6)-f*(2.68+2*swing-arc*11);
        V axis=(f*(.36+1.15*arc)+side*(.29-1.11*arc)-Z*(1-1.52*arc)).Unit;
        V transverse=axis.Cross(Z).Unit;
        V palm=transverse.Cross(axis).Unit;
        V wrist=elbow+axis*11.7;
        MotionLink(m,pivot,side,f,3.27,3.22,light,fine);
        m.Bevel(socket,elbow,side,2.38,2.61,Servo,.8);
        m.Part(socket+side*2.07,elbow+side*1.62,x,.87,1.75,0x30435F,.53);
        MotionLink(m,elbow,side,f,2.46,2.51,light,fine);
        m.Bevel(elbow+axis*.85,wrist,transverse,2.13,2.84,0x30435F,1.29);
        m.Bevel(elbow+axis*2.14+palm*1.46,wrist+palm*1.6,transverse,1.67,1.81,Servo,1.36);
        m.Bevel(wrist-axis*3.91+side*1.23,wrist+axis*1.08+side*1.53,transverse,1.6,2.61,HullTrim,.86);
        m.Bevel(wrist-axis*1.42,wrist+axis*1.38,transverse,3.14,3.84,Servo,.94);
        m.Bevel(wrist+axis*1.22,wrist+axis*1.91,transverse,2.39,3.01,light,.87);
        // From the forearm socket outwards. The tip clears the ground at rest.
        double length=23.64+arc*7;
        V edge=(axis+side*(.11-.08*arc)).Unit;
        V broad=(transverse*sign*.61+palm*.79).Unit;
        var normal=m.Near(broad.Cross(edge).Unit,wrist);
        V Point(double t,double w,double r)=>wrist+axis*1.94+edge*(t*length)+broad*(w+.93*Math.Sin(t*3.14))+normal*r;
        int inside=(int)(time*7+sign*2)%3==0?0x75CEEA:0x83DBE9;
        for(int j=0;j<3;j++)
        {
            double a=j/3d,b=(j+1)/3d;
            double A=3.12*(1-a*a),B=3.12*(1-b*b);
            m.Field(Point(a,-A,0),Point(b,-B,0),Point(b,0,B*.34),Point(a,0,A*.34),inside);
            m.Field(Point(a,0,A*.34),Point(b,0,B*.34),Point(b,B,0),Point(a,A,0),0x339ECA);
            m.Field(Point(a,-A,.11),Point(b,-B,.11),Point(b,-.78*B,.14),Point(a,-.78*A,.14),0xDEFFFF);
            m.Field(Point(a,A,.11),Point(b,B,.11),Point(b,.87*B,.16),Point(a,.87*A,.16),light);
            m.Field(Point(a,-A*.03,A*.37),Point(b,-B*.03,B*.37),Point(b,B*.12,B*.37),Point(a,A*.12,A*.37),Cold);
        }
    }
}
