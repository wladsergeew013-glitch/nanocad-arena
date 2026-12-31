namespace CadDustLab;

internal static partial class WorldArt
{
    private readonly partial struct Gear
    {
        internal void Grenade(bool east,Payload kind=Payload.Fragment,double pull=0,bool released=false)
        {
            switch(kind)
            {
                case Payload.Impact:ImpactShell(east);return;
                case Payload.Skip:Skipper(east);return;
                case Payload.Mine:Mine(east,true);return;
            }
            if(east)IonCell();else Fragment(released);
            if(!Near||released)return;
            // Keep the eyelet, retaining pin and glove on the same axis.
            double shift=Math.Clamp((pull-.27)/.73,0,1);
            double a=-2.01-shift*19,front=east?5.4:3.64,z=9.81+shift*4.8;
            if(east)
            {
                Rail(P(-3,4.93,8),P(-2.01,front,9.81),x,2.1,1.31,Steel);
                Tube(P(-2.01,front-.22,9.81),P(-2.01,front+.18,9.81),x,1.7,Teal);
            }
            if(pull<.999)
            {
                if(shift>.01)Tube(P(a,front,z),P(a+5.8,front,z),u,.64,Nickel);
                Loop(P(a-3.83,front,z-.71),x,u,3.86,.75,east?Ice:Nickel);
            }
            if(shift>.68)Tube(P(0,0,11.44),P(0,0,11.87),x,3.2,east?Ice:Coral);
        }

        private void Fragment(bool released)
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
            if(!released)
            {
            Box(1.62,0,10.97,10.12,3.98,.96,Nickel);
            Rail(P(6.23,0,11.01),P(9.11,0,7.71),y,3.94,1.01,Nickel);
            Rail(P(9.06,0,8.06),P(9.51,0,-4.88),y,3.89,.94,Steel);
            Rail(P(9.55,0,-4.6),P(8.65,0,-6.42),y,3.89,.92,Nickel);
            }
            Tube(P(-2.01,-2.83,9.81),P(-2.01,3.09,9.81),x,2.53,Ink);
            Tube(P(-2.01,3.09,9.81),P(-2.01,3.81,9.81),x,1.84,Amber);
            if(!Near)return;
            Tube(P(-2.01,3.81,9.81),P(-2.01,4.03,9.81),x,.91,Ink);
            if(released)return;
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

        // Flat contact plate, sacrificial ribs and recessed primer. There is
        // no lever on either of the two release-armed families.
        private void ImpactShell(bool east)
        {
            int paint=east?Ceramic:0xAF4824, stripe=east?Ice:Amber;
            Tube(P(0,0,-10.9),P(0,0,-9),x,9.2,Graphite,1.39);
            Tube(P(0,0,-9),P(0,0,6.1),x,12.8,east?Deep:Rubber);
            Tube(P(0,0,-8.22),P(0,0,-6.8),x,14.2,stripe);
            Tube(P(0,0,-5),P(0,0,2.9),x,13.63,paint);
            Tube(P(0,0,3.4),P(0,0,5.1),x,14.21,stripe);
            Tube(P(0,0,5.1),P(0,0,8.35),x,14.26,paint,.68);
            Tube(P(0,0,8.28),P(0,0,9.64),x,8.89,Ink,.81);
            Tube(P(0,0,9.6),P(0,0,11),x,8.61,east?Teal:Coral,.93);
            if(!Near)return;
            Tube(P(0,0,11),P(0,0,11.22),x,4.94,Graphite);
            Tube(P(0,0,11.22),P(0,0,11.48),x,2.79,Paper);
            for(int j=0;j<6;j++)
            {
                double angle=Math.Tau*(j+.5)/6;
                V d=x*Math.Cos(angle)+y*Math.Sin(angle),a=u.Cross(d);
                V mid=origin+d*(7.16*scale);
                Rail(mid-u*(5.75*scale),mid+u*(3.25*scale),a,4.81,1.8,east?Sea:0xE56F31,.81);
                Rail(mid+u*(4.17*scale),P(0,0,8.63)+d*(4.84*scale),a,3.42,1.4,east?Porcelain:Steel,.52);
                Rail(mid-u*(4.57*scale)+d*scale,mid+u*(1.68*scale)+d*scale,a,2.05,.26,Graphite,.85);
                Rail(mid+d*(1.18*scale),mid+u*(1.49*scale)+d*(1.18*scale),a,1.38,.22,stripe,.84);
                if(!Fine)continue;
                V pad=mid-u*(7.68*scale);
                Tube(pad,pad+d*(.41*scale),a,1.25,Ink,1,false);
                Tube(pad+d*(.4*scale),pad+d*(.51*scale),a,.71,Nickel,1,false);
                for(int n=0;n<3;n++)
                {
                    V s=mid+d*(1.18*scale)-u*((1.5+n*.89)*scale);
                    Rail(s-a*(.52*scale),s+a*(.52*scale),u,.33,.2,Steel);
                }
            }
        }

        private void Skipper(bool east)
        {
            // A rounded shock cage with two broad rubber tyres.
            int tint=east?0x967FFF:0x4F94C9,flash=east?0xE9D9FF:0x9DE2FF;
            Tube(P(0,0,-6.12),P(0,0,6.12),x,13.96,east?Sea:Graphite);
            Tube(P(0,0,-.8),P(0,0,.8),x,15.46,flash);
            for(int s=-1;s<=1;s+=2)
            {
                Tube(P(0,0,1.12*s),P(0,0,3.88*s),x,15.03,tint,1.08);
                Tube(P(0,0,3.88*s),P(0,0,5.72*s),x,16.9,Rubber,1.09);
                Tube(P(0,0,5.66*s),P(0,0,7.86*s),x,18.43,Ink,.88);
                Tube(P(0,0,7.84*s),P(0,0,9.03*s),x,13.86,east?Ceramic:Steel,.74);
                Tube(P(0,0,8.99*s),P(0,0,9.51*s),x,8.7,Deep,.75);
                Tube(P(0,0,9.41*s),P(0,0,9.9*s),x,5.51,flash,.68);
                if(!Near)continue;
                Tube(P(0,0,3.15*s),P(0,0,3.73*s),x,16.3,flash);
                for(int j=0;j<10;j++)
                {
                    double w=j*Math.Tau/10;
                    V d=x*Math.Cos(w)+y*Math.Sin(w),a=u.Cross(d);
                    V t=P(0,0,5.7*s)+d*(9.21*scale);
                    Rail(t-u*(1.41*s*scale),t+u*(1.21*s*scale),a,3.79,1.11,east?Slate:Graphite,.91);
                    if(Fine)
                    {
                        V groove=t+d*(.59*scale);
                        Rail(groove-a*(1.72*scale),groove+a*(1.72*scale),u,.47,.16,Rubber);
                    }
                }
            }
            if(!Near)return;
            for(int j=0;j<4;j++)
            {
                double w=(j+.12)*Math.PI*.5;
                V d=x*Math.Cos(w)+y*Math.Sin(w),a=u.Cross(d);
                V mid=origin+d*(8.1*scale);
                Rail(mid-u*(3.66*scale),mid+u*(3.66*scale),a,4.25,1.39,east?Porcelain:Nickel);
                Tube(mid+d*(.65*scale),mid+d*(1.02*scale),a,3.18,Ink,.79,false);
                Tube(mid+d*scale,mid+d*(1.24*scale),a,1.76,tint,.83,false);
            }
        }

        internal void Mine(bool east,bool active)
        {
            int paint=east?Ceramic:0x76804A,edge=east?Teal:Amber;
            int beacon=active?(east?Ice:Coral):Brass;
            Tube(P(0,0,.17),P(0,0,1.25),x,20.72,Ink,1.18);
            Tube(P(0,0,1.24),P(0,0,3.92),x,25.25,east?Deep:Graphite,.91);
            Tube(P(0,0,3.6),P(0,0,4.52),x,23.2,edge);
            Tube(P(0,0,4.42),P(0,0,6.25),x,21.82,paint,.86);
            Tube(P(0,0,6.18),P(0,0,6.87),x,15.67,Ink,.9);
            Tube(P(0,0,6.79),P(0,0,7.56),x,10.22,east?Sea:Slate,.83);
            Tube(P(0,0,7.53),P(0,0,8.18),x,6.89,beacon,.69);
            int legs=east?3:4;
            for(int j=0;j<legs;j++)
            {
                double w=(j+.33)*Math.Tau/legs;
                V d=x*Math.Cos(w)+y*Math.Sin(w),a=u.Cross(d);
                V hub=origin+d*(10.3*scale),foot=origin+d*(15*scale);
                Rail(hub+u*(3.07*scale),foot+u*(1.64*scale),a,7.2,2.83,Rubber,1.18);
                Rail(hub+u*(5.1*scale),foot+u*(2.91*scale),a,6.81,1.92,paint,1.16);
                Tube(foot,foot+u*(1.4*scale),a,8.83,Ink,.9,false);
                if(!Near)continue;
                Rail(hub+u*(6.09*scale),foot+u*(3.87*scale),a,2.86,.27,east?Teal:Steel);
                Tube(hub+u*(5.8*scale),hub+u*(6.68*scale),a,3.2,Graphite,.91,false);
                Tube(hub+u*(6.55*scale),hub+u*(6.98*scale),a,1.78,Nickel,.81,false);
                Rail(foot+u*(2*scale)+d*(.66*scale),foot+u*(2*scale)+d*(1.23*scale),a,4.57,1.2,edge);
            }
            if(!Near)return;
            for(int j=0;j<16;j++)
            {
                double w=Math.Tau*j/16;
                V d=x*Math.Cos(w)+y*Math.Sin(w),a=u.Cross(d),p=P(0,0,6.33)+d*(8.65*scale);
                Rail(p-d*(.65*scale),p+d*(.65*scale),a,1.39,.24,j%4==0?beacon:Ink);
                V lens=P(0,0,2.77)+d*(12.1*scale);
                Rail(lens,lens+d*(.61*scale),a,2.52,1.28,Ink);
                if(Fine)Rail(lens+d*(.61*scale),lens+d*(.8*scale),a,j%2==0?1.93:1.41,.63,j%2==0?beacon:Steel);
            }
        }
    }
}
