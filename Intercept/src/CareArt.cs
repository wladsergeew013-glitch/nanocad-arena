namespace CadDustLab;
internal static partial class WorldArt
{
    private static void DressAlly(Mesh m,ActorView actor,V wound,V foot,V f,V r,bool fine)
    {
        V grip=foot+f*20+Z*(actor.IsCt?20:29);
        V along=(f+Z*Math.Clamp((wound.Z-grip.Z)/Math.Max(24,(wound-grip).Length),-.33,.48)).Unit;
        V lift=(Z-along*Z.Dot(along)).Unit;
        var tool=new Gear(m,grip,along*(-1),lift,.57,fine?1:0);
        V tip=tool.DressingHead(actor.IsCt);
        if((wound-tip).Length<=6)return;
        // Pale moving treatment pulses follow the application point.
        for(int i=0;i<4;i++)
        {
            double t=(actor.WorkPhase*.31+i*.25)%1;
            var p=tip+(wound-tip)*t;
            double size=Math.Sin(Math.PI*t)*1.6;
            if(size<.08)continue;
            m.Part(p-Z*size,p+Z*size,r,.38,.43,0x71FBE0);
            m.Part(p-r*size,p+r*size,Z,.38,.43,0xD5FFEF);
        }
    }

    private readonly partial struct Gear
    {
        // Field dressing head. Use the same wrist and glove sockets as
        // the contractor tool, but keep the reloadable packs visible.
        internal V DressingHead(bool east)
        {
            if(east)return RestoreArray();
            Rail(P(4,0,-10.6),P(.55,0,1.96),y,5.17,6.11,Graphite);
            Rail(P(4.41,0,-9.46),P(1.7,0,.7),y,5.58,4.52,Rubber);
            Rail(P(-6.3,0,.94),P(-5.09,0,-4.32),y,2.1,1.27,Nickel);
            Rail(P(-5.5,0,-4.21),P(2.94,0,-5),y,2.1,1.19,Steel);
            Rail(P(-2.51,0,1.21),P(-3.52,0,-2.62),y,2.09,1.21,Coral,.67);
            Shell(4,0,-10.13,10.38,7.3,2.61,1.18,Rubber,.43);
            Shell(4,0,-11.63,9.58,7.1,1.42,1.13,Coral,.24);
            Shell(1,0,3.54,21.5,10.78,9.1,2.36,Graphite,.83);
            Shell(1.52,0,4.46,18.3,11.38,8.48,1.93,Porcelain,.65);
            Shell(5.5,0,4.41,2.47,11.56,8.78,.41,Coral,.18);
            Gauge(11.13,0,4.41,9.1,7.48,1.93,1.42,Rubber);
            Gauge(12.12,0,4.41,7.7,6.3,.32,1.2,Ink);
            Gauge(12.38,0,4.41,1.26,4.11,.16,.13,Ice);
            Gauge(12.39,0,4.41,4.11,1.26,.15,.13,Ice);
            for(int s=-1;s<=1;s+=2)
            {
                double b=s*5.77;
                Panel(-1.54,b,4.25,8.71,7.64,.42,1.33,Ceramic);
                Panel(-1.54,b+s*.27,4.25,2.1,5.95,.28,.25,Coral);
                Panel(-1.54,b+s*.27,4.25,5.95,2.1,.28,.25,Coral);
                Tube(P(-5.52,s*2.35,10.11),P(7.7,s*2.35,10.11),u,3.96,Ink);
                Tube(P(-4.99,s*2.35,10.11),P(5.96,s*2.35,10.11),u,4.12,s<0?Ice:Teal);
                for(int j=0;j<3;j++)
                    Tube(P(2.2-j*1.65,s*2.35,10.11),P(2.39-j*1.65,s*2.35,10.11),u,4.22,Deep);
                Tube(P(5.89,s*2.35,10.11),P(7.24,s*2.35,10.11),u,4.25,Steel);
                Tube(P(7.71,s*2.35,10.11),P(7.89,s*2.35,10.11),u,2.25,Ice);
            }
            Shell(-6.1,0,9.3,3.36,10.37,6.48,.9,Porcelain,.45);
            Shell(-6.1,0,12.58,2.2,6.99,.41,.26,Coral);
            Tube(P(-8,0,4),P(-12.4,0,4),u,10.6,Steel,.84);
            Tube(P(-10.2,0,4),P(-11.56,0,4),u,10.4,Coral);
            Tube(P(-12.3,0,4),P(-17.88,0,4),u,7.5,Rubber,.71);
            Tube(P(-14.8,0,4),P(-15.73,0,4),u,6.95,Teal);
            Tube(P(-17.65,0,4),P(-19.1,0,4),u,8.16,Ceramic,1.07);
            Tube(P(-19,0,4),P(-19.7,0,4),u,6.75,Ice);
            return P(-20,0,4);
        }

        private V RestoreArray()
        {
            Tube(P(11,0,0),P(2,0,0),u,13,Deep,1.31);
            Tube(P(11.97,0,0),P(8.33,0,0),u,13.16,Ceramic,1.12);
            Tube(P(12,0,0),P(12.44,0,0),u,11.4,Teal);
            Tube(P(12.44,0,0),P(12.84,0,0),u,10.19,Rubber);
            Gauge(12.99,0,0,1.68,6.32,.37,.15,Ice);
            Gauge(12.99,0,0,6.32,1.68,.37,.15,Ice);
            Tube(P(3,0,0),P(-14,0,0),u,10.66,Graphite,.57);
            Tube(P(-11,0,0),P(-15,0,0),u,8.56,Teal,.94);
            Tube(P(-14.5,0,0),P(-18.9,0,0),u,6.76,Ice,.4);
            for(int j=0;j<3;j++)
            {
                double angle=j*Math.Tau/3+.26;
                V q=u*Math.Cos(angle)+y*Math.Sin(angle),a=x.Cross(q);
                V top=P(.5,0,0)+q*(8.46*scale);
                V end=P(-12,0,0)+q*(7.25*scale);
                Rail(P(9.92,0,0)+q*(5.32*scale),top,a,6.9,3.65,Porcelain,1.05);
                Rail(top,end,a,7.35,3.47,Deep,.82);
                Rail(top+q*(1.71*scale),end+q*(1.71*scale),a,4.18,1.88,Teal,.85);
                Rail(top+q*(2.64*scale),end+q*(2.64*scale),a,1.13,.37,Glow);
                for(int s=-1;s<=1;s+=2)
                {
                    Rail(top+a*(s*3.23*scale),end+a*(s*2.83*scale),a,1.35,3.98,Ceramic);
                    V claw=P(-17.85,0,0)+q*(4.93*scale)+a*(s*1.89*scale);
                    Rail(end+a*(s*2.81*scale),claw,a,2.77,3.92,Porcelain,.53);
                }
                Rail(end,P(-16.41,0,0)+q*(5.33*scale),a,4.44,3.38,Slate,.7);
            }
            Panel(4.3,7.17,.77,7.6,6.23,.7,.95,Deep);
            Panel(4.3,7.61,.77,1.3,4.7,.26,.12,Ice);
            Panel(4.3,7.61,.77,4.7,1.3,.26,.12,Ice);
            return P(-19,0,0);
        }
    }
}
