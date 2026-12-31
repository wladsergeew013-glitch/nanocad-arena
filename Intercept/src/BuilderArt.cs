namespace CadDustLab;

internal static partial class WorldArt
{
    private readonly partial struct Gear
    {
        // The socket returned here is also the origin of the engineer's arc.
        internal V Builder(bool east)
        {
            if(east)return Assembler();
            const int orange=0xF98A2D,deepOrange=0xBE4C1C,alloy=0xC07346;
            // Pistol grip, gloved trigger guard and removable battery.
            Rail(P(4,0,-10.6),P(.55,0,1.96),y,5.17,6.11,Graphite);
            Rail(P(4.41,0,-9.46),P(1.7,0,.7),y,5.58,4.52,Rubber);
            Rail(P(-6.3,0,.94),P(-5.09,0,-4.32),y,2.1,1.27,Steel);
            Rail(P(-5.5,0,-4.21),P(2.94,0,-5),y,2.1,1.19,Steel);
            Rail(P(-2.51,0,1.21),P(-3.52,0,-2.62),y,2.09,1.21,orange,.67);
            Shell(4,0,-10.13,11.38,7.3,2.61,1.18,orange,.43);
            Shell(4,0,-12.68,13.36,8.35,3.98,1.84,Rubber,.52);
            Shell(4,0,-14.53,13,8,1.17,1.82,Steel,.28);
            // Insulated body and the vented power head.
            Shell(1,0,4.09,22.72,10.06,9.96,2.26,Graphite,.82);
            Shell(3,0,4.35,17.42,10.77,9.62,2.17,orange,1.1);
            Shell(3,0,9.12,12.74,7.13,1.93,1.18,Rubber,.4);
            Panel(3,5.37,4.46,12.07,6.16,.85,1.33,deepOrange);
            Panel(3,5.86,4.46,11.27,5.31,.5,1.08,Rubber);
            Tube(P(10.59,0,4.13),P(14.55,0,4.13),u,8.79,Graphite,.79);
            Tube(P(14.45,0,4.13),P(15.53,0,4.13),u,6.98,Steel);
            Tube(P(-5.24,0,4.47),P(-12.31,0,4.47),u,10.21,Rubber,.81);
            Tube(P(-12.25,0,4.47),P(-14.53,0,4.47),u,8.09,Steel,.86);
            Tube(P(-14.46,0,4.47),P(-18.37,0,4.47),u,6.15,alloy,.78);
            Tube(P(-18.25,0,4.47),P(-21.05,0,4.47),u,4.83,Graphite,.57);
            Tube(P(-21,0,4.47),P(-22,0,4.47),u,2.68,Ice,.7);
            // Fork and copper shoes pass above and below the contact tip.
            if(Near)
            {
                for(int s=-1;s<=1;s+=2)
                {
                    Rail(P(-8,0,4.47+s*5.06),P(-15.27,0,4.47+s*4.89),y,3.2,1.54,Nickel);
                    Rail(P(-15,0,4.47+s*4.89),P(-20.25,0,4.47+s*2.83),y,3.31,1.39,orange,.75);
                    Tube(P(-7.3,s*4.67,4.47),P(-7.3,s*5.8,4.47),x,6.65,Ink);
                    Tube(P(-7.3,s*5.8,4.47),P(-7.3,s*6.14,4.47),x,4.84,Steel);
                    Tube(P(-7.3,s*6.14,4.47),P(-7.3,s*6.41,4.47),x,3.74,Ink);
                    Tube(P(-7.3,s*6.41,4.47),P(-7.3,s*6.59,4.47),x,2.24,Ice);
                }
                for(int k=0;k<4;k++)
                {
                    Rail(P(-1.06+k*2.23,6.24,2.73),P(.11+k*2.23,6.24,6.19),y,.41,1.04,k==3?Ice:Slate);
                    Box(.3+k*1.63,-5.58,4.55,.91,.72,4.71,Graphite);
                }
                Panel(7.54,-5.76,4.36,3.54,5.67,1.05,.72,Rubber);
                Box(7.5,-6.32,4.56,1.95,.13,2.81,Amber);
                for(int k=0;k<3;k++)
                    Box(4.37+k*1.39,4.29,-12.76,.86,.32,1.89,k<2?Teal:Ice);
                // Strain relief and the return cable down to the battery.
                Tube(P(13.45,0,1.52),P(14.67,0,-4.68),y,1.91,Rubber);
                Tube(P(14.67,0,-4.34),P(13.12,0,-8.71),y,1.93,Rubber);
                Tube(P(13.29,0,-8.37),P(8.76,0,-11.88),y,1.87,Rubber);
                Tube(P(10.64,0,-10.41),P(8.96,0,-11.69),y,2.73,alloy);
            }
            if(Fine)
            {
                for(int i=0;i<5;i++)
                {
                    Box(-.94+i*1.96,0,10.09,1.24,5.42,.54,Slate);
                    Rail(P(1.2+i*.4,2.85,-1-i*1.56),P(4.1+i*.4,2.85,-1.7-i*1.56),y,.32,.6,Graphite);
                }
                for(int k=0;k<3;k++)
                {
                    Tube(P(-10.22-k*.84,0,4.47),P(-10.69-k*.84,0,4.47),u,9.25-k*.18,Steel);
                    Tube(P(-14.9-k*1.08,0,4.47),P(-15.33-k*1.08,0,4.47),u,6.37-k*.29,Amber);
                }
                Pin(-3.56,5.39,1.02,.96);Pin(9.03,5.39,7.13,.96);
                Pin(.13,4.21,-12.77,1.4);
                Box(-.09,4.27,-10.13,2.65,.3,1.45,deepOrange);
                Tube(P(15.5,0,4.13),P(15.86,0,4.13),u,5.37,Ink);
            }
            return P(-22,0,4.47);
        }

        // Mode glyphs consist of unlettered segments so mirrored controls
        // stay legible. The large human tool has a rear display; the smaller
        // machine tool signals on the upper surface of the wrist.
        internal void Status(bool east,int slot,int light)
        {
            V center=east?P(8.57,-6.46,4.14):P(16,0,4.13);
            var target=mesh;double k=scale;
            V a=east?x:y,b=east?u*.84+y*.54:u,n=east?u*.54-y*.84:x;
            Rail(center,center+n*(.67*scale),a,6.21,4.89,Graphite);
            center+=n*(.68*scale);
            Rail(center,center+n*(.35*scale),a,5.76,4.26,Ink);
            center+=n*(.43*scale);
            void Bar(double h,double v,double w,double d)
            {
                V pt=center+(a*h+b*v)*k;
                target.Part(pt,pt+n*(.1*k),a,w*.5*k,d*.5*k,light);
            }
            if(slot==1){Bar(0,0,.91,3.11);Bar(-1.04,0,1.17,.92);Bar(1.04,0,1.17,.92);}
            else if(slot==0){for(int i=-1;i<=1;i++)Bar(1.33*i,0,.69,2.92);}
            else {Bar(0,-.55,.76,1.88);Bar(0,.92,3.53,.92);}
        }

        private V Assembler()
        {
            // Forearm mount with an articulated iris. The prongs focus on
            // the suspended seed instead of ending in another gun barrel.
            Tube(P(11,0,0),P(4,0,0),u,13.2,Deep,1.24);
            Tube(P(11.98,0,0),P(8.16,0,0),u,13.61,Ceramic,1.15);
            // Recessed coupling with a keyed, six-contact induction pad.
            Tube(P(11.93,0,0),P(12.54,0,0),u,11.23,Graphite,.94);
            Tube(P(12.53,0,0),P(12.73,0,0),u,8.85,Teal);
            Tube(P(12.71,0,0),P(13.13,0,0),u,7.77,Deep,.92,false);
            Tube(P(13.11,0,0),P(13.56,0,0),u,4.24,Steel,.84,false);
            Tube(P(13.55,0,0),P(13.74,0,0),u,2.77,Ice,.72,false);
            if(Fine)
                for(int k=0;k<6;k++)
                {
                    double theta=Math.Tau*k/6;
                    V p=P(12.52,Math.Cos(theta)*4.81,Math.Sin(theta)*4.81);
                    Tube(p,p+x*(.23*scale),u,.64,Nickel,.82,false);
                }
            Tube(P(7.7,0,0),P(6.54,0,0),u,15.18,Teal);
            Tube(P(5.3,0,0),P(-2.84,0,0),u,16.2,Graphite,.89);
            Tube(P(-2.69,0,0),P(-4.83,0,0),u,14.95,Nickel,.82);
            Tube(P(-4.83,0,0),P(-5.11,0,0),u,10.4,Deep);
            Tube(P(-5.1,0,0),P(-6.31,0,0),u,8,Ice,.75);
            for(int i=0;i<3;i++)
            {
                double angle=i*Math.Tau/3+1.28;
                V q=u*Math.Sin(angle)-y*Math.Cos(angle),a=x.Cross(q);
                V elbow=P(-6.07,0,0)+q*(10.3*scale),tip=P(-18.53,0,0)+q*(6.2*scale);
                Rail(P(6.45,0,0)+q*(6.63*scale),elbow,a,7.8,5.96,Ceramic,.7);
                Rail(elbow,tip,a,5.28,4.32,Nickel,.43);
                Rail(elbow-q*(1.97*scale),tip-q*(1.13*scale),a,4.67,1.78,Sea,.51);
                Rail(tip,tip-x*(2.94*scale)-q*(2.77*scale),a,2.15,2.31,Teal,.23);
                if(!Near)continue;
                Tube(elbow-a*(3.25*scale),elbow+a*(3.25*scale),x,5.85,Deep);
                for(int j=-1;j<=1;j+=2)
                {
                    Tube(elbow+a*(3.11*scale*j),elbow+a*(3.76*scale*j),x,3.98,Teal);
                    Tube(elbow+a*(3.76*scale*j),elbow+a*(4.03*scale*j),x,1.95,Glow);
                }
                Rail(elbow+q*(2.15*scale),tip+q*(1.12*scale),a,2.49,.62,Sea,.25);
                if(Fine)
                    for(int j=0;j<3;j++)
                    {
                        V center=P(4.13-2.27*j,0,0)+q*((10.5+.386*j)*scale);
                        Rail(center-a*scale*1.87,center+a*scale*1.87,x,1.19,.47,j==2?Teal:Graphite);
                    }
            }
            Tube(P(-6.24,0,0),P(-19.1,0,0),u,.64,Glow);
            Tube(P(-12.65,0,0),P(-9.18,0,0),u,7.93,Teal,.09,false);
            Tube(P(-12.65,0,0),P(-17.82,0,0),u,7.93,Ice,.05,false);
            if(Fine)Loop(P(-8,0,0),y,u,5.25,.39,Ice);
            return P(-19.1,0,0);
        }
    }
}
