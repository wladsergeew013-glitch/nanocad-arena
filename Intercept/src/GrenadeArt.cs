namespace CadDustLab;

internal static partial class WorldArt
{
    private readonly partial struct Gear
    {
        internal void Grenade(bool east)
        {
            if(east)IonCell();else Fragment();
        }

        private void Fragment()
        {
            const int olive=0x657149,moss=0x899160,green=0x3A4938;
            Tube(P(0,0,-8.51),P(0,0,-6.76),x,8.35,Graphite,1.36);
            Tube(P(0,0,-6.77),P(0,0,-3.39),x,11.38,green,1.25);
            Tube(P(0,0,-3.41),P(0,0,1.72),x,14.24,green);
            Tube(P(0,0,1.69),P(0,0,5.51),x,14.24,green,.72);
            Tube(P(0,0,5.42),P(0,0,6.63),x,10.48,Amber,.87);
            Tube(P(0,0,6.58),P(0,0,7.36),x,9.13,Rubber,.76);
            Tube(P(0,0,7.24),P(0,0,9),x,6.83,Slate,.74);
            if(Near)
            {
                // Three courses of cast segments. Taper both end courses to
                // keep the grooves open on the shoulder and around the heel.
                for(int j=0;j<10;j++)
                {
                    double theta=Math.Tau*(j+.5)/10;
                    V d=x*Math.Cos(theta)+y*Math.Sin(theta);
                    V tangent=u.Cross(d);
                    V waist=d*(7.23*scale),cap=d*(6.09*scale);
                    Rail(P(0,0,-3.81)+waist,P(0,0,-7.21)+cap,tangent,4.36,1.74,olive,.77);
                    Rail(P(0,0,-3.23)+waist,P(0,0,.51)+waist,tangent,4.46,2.01,olive);
                    Rail(P(0,0,1.09)+waist,P(0,0,4.98)+cap,tangent,4.34,1.86,moss,.79);
                    if(Fine)
                    {
                        V here=P(0,0,.35)+d*(8.27*scale);
                        Rail(here-tangent*(1.85*scale),here+tangent*(1.85*scale),u,.22,.11,0xA8AE78);
                    }
                }
            }
            // Folded lever on the right, with a proper pivot and pull ring.
            Shell(.34,0,9.22,7.6,4.63,2.96,.81,Graphite,.25);
            Box(1.62,0,10.97,10.12,3.98,.96,Nickel);
            Rail(P(6.23,0,11.01),P(9.11,0,7.71),y,3.94,1.01,Nickel);
            Rail(P(9.06,0,8.06),P(9.51,0,-4.88),y,3.89,.94,Steel);
            Rail(P(9.55,0,-4.6),P(8.65,0,-6.42),y,3.89,.92,Nickel);
            Tube(P(-2.01,-2.83,9.81),P(-2.01,3.09,9.81),x,2.53,Ink);
            Tube(P(-2.01,3.09,9.81),P(-2.01,3.81,9.81),x,1.84,Amber);
            if(!Near)return;
            Loop(P(-5.84,3.64,9.1),x,u,3.86,.64,Nickel);
            Tube(P(-2.01,3.81,9.81),P(-2.01,4.03,9.81),x,.91,Ink);
            Box(9.37,2.01,4.39,.69,.19,4.41,Amber);
            if(!Fine)return;
            Pin(2.42,2.33,9.1,1.31);
            Box(1.82,0,11.52,4.34,2.71,.21,Graphite);
            for(int i=0;i<3;i++)Box(.78+i*1.04,0,11.68,.54,1.71,.16,Amber);
        }

        private void IonCell()
        {
            Tube(P(0,0,-7.2),P(0,0,7.2),x,11,Deep);
            Tube(P(0,0,-5.5),P(0,0,5.5),x,12.46,Plasma);
            Tube(P(0,0,-.96),P(0,0,.96),x,12.89,Glow);
            for(int s=-1;s<=1;s+=2)
            {
                Tube(P(0,0,5.23*s),P(0,0,7.14*s),x,13.18,Graphite,.94);
                Tube(P(0,0,7.13*s),P(0,0,7.89*s),x,12.48,Teal,.87);
                Tube(P(0,0,7.8*s),P(0,0,9.33*s),x,11.02,Ceramic,.64);
                Tube(P(0,0,9.32*s),P(0,0,10.26*s),x,7.31,Deep,.83);
                Tube(P(0,0,10.21*s),P(0,0,11.02*s),x,4.35,Ice,.41);
                if(Near)for(int k=0;k<3;k++)
                    Tube(P(0,0,s*(1.55+k*1.27)),P(0,0,s*(1.96+k*1.27)),x,12.64,k==0?Ice:Cobalt);
            }
            for(int i=0;i<5;i++)
            {
                double angle=Math.Tau*(i-.1)/5;
                V d=x*Math.Cos(angle)+y*Math.Sin(angle),a=u.Cross(d);
                V mid=P(0,0,0)+d*(7.64*scale);
                for(int s=-1;s<=1;s+=2)
                {
                    V end=P(0,0,8.56*s)+d*(5.8*scale);
                    Rail(mid,end,a,4.63,2.17,Ceramic,.58);
                    if(Near)
                        Rail(mid+d*(1.06*scale),end+d*(.72*scale),a,1.31,.48,Slate,.48);
                }
                Tube(mid+d*(.68*scale),mid+d*(1.88*scale),a,5.23,Deep,.86,false);
                Tube(mid+d*(1.86*scale),mid+d*(2.15*scale),a,3.31,Teal,.73,false);
                if(Fine)Tube(mid+d*(2.14*scale),mid+d*(2.37*scale),a,1.64,Glow,.64,false);
            }
        }
    }
}
