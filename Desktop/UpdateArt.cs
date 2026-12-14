namespace CadDustLab;

internal sealed partial class UpdatePanel
{
    // Twilight over the port. The skyline and signal are drawn in the same 1600x900
    // coordinates as the lobby, so both clients keep sharp edges at any window size.
    private static void Landscape(Surface g,UpdatePhase phase)
    {
        const int cx=1066,cy=332;
        for(int i=0;i<160;i++)
        {
            double t=i/159d;
            g.Rect(800+3*i,179,Math.Min(5,480-3*i),336,Blend(Navy,0x184254,t*t*(3-2*t)));
        }
        for(int x=864;x<1280;x+=36)g.Rect(x,179,1,306,0x9DEAE8,.065);
        for(int y=195;y<484;y+=36)g.Rect(846,y,434,1,0x9DEAE8,.065);
        for(int i=0;i<38;i++)
        {
            int x=883+(i*137)%383,y=206+(i*i*11)%197;
            g.Rect(x,y,i%6==0?3:1.6,1.6,0xAAE9F1,.65);
        }
        int accent=phase is UpdatePhase.Failed or UpdatePhase.Offline?Orange:Mint;
        for(int i=0;i<60;i++)
        {
            double a=i*Math.PI/30,r=i%5==0?125:119;
            double x=Math.Cos(a),y=Math.Sin(a);
            g.Line(cx+115*x,cy+115*y,cx+r*x,cy+r*y,i%5==0?2:1,0x448894);
        }
        g.Circle(cx,cy,106,0x356172,1);
        g.Circle(cx,cy,88,0x447F89,1);
        for(int i=0;i<2;i++)
        {
            double prev=0;
            for(int j=0;j<=22;j++)
            {
                double a=(i*180+32+j*4.8)*Math.PI/180;
                if(j>0)g.Line(cx+99*Math.Cos(prev),cy+99*Math.Sin(prev),cx+99*Math.Cos(a),cy+99*Math.Sin(a),2.6,accent);
                prev=a;
            }
        }
        g.Circle(cx,cy,76,0x0F2E40);
        g.Circle(cx,cy,76,accent,2);
        g.Circle(cx,cy,67,0x285264,1);
        if(phase is UpdatePhase.Current or UpdatePhase.Installed)
            g.Poly(accent,1026,333,1036,323,1058,344,1098,301,1109,311,1059,365);
        else if(phase is UpdatePhase.Offline or UpdatePhase.Failed)
        {
            g.Poly(accent,1057,292,1075,292,1071,342,1061,342);
            g.Circle(cx,359,8,accent);
        }
        else
        {
            g.Poly(accent,1058,291,1074,291,1074,331,1095,311,1105,321,1066,360,1027,321,1037,311,1058,331);
            g.Rect(1034,367,64,6,accent);
        }
        // Distant peaks, orange sun and reflections.
        g.Circle(1203,383,30,0xFFAE71);
        g.Rect(1170,381,67,2,0x385361);
        g.Rect(1170,390,67,3,0x385361);
        g.Poly(0x326074,810,463,896,418,932,438,995,395,1048,434,1083,420,1120,431,1198,394,1220,409,1280,351,1280,490,810,490);
        g.Poly(0x5C8991,950,426,995,395,1026,418,996,407,992,414,986,409);
        g.Poly(0x91ABB0,1232,398,1280,351,1280,372,1269,371,1253,392,1256,381);
        g.Poly(0x1C4258,808,485,930,435,969,455,1030,421,1071,446,1114,425,1141,438,1215,407,1224,422,1280,399,1280,503,808,503);
        g.Rect(811,464,469,51,0x225164);
        for(int i=0;i<24;i++)g.Rect(836+i*37%403,465+(i*11)%42,7+i%5*5,2,0x5494A0,.57);
        const int dark=0x0B2132;
        for(int i=0;i<22;i++)
        {
            int x=860+19*i,h=9+(i*31%19);
            g.Rect(x,465-h,21,h,dark);
            if(i%3!=0)g.Rect(x+5,470-h,7,3,i%4==0?Orange:0x427480);
        }
        void Crane(int x,int y,int size)
        {
            g.Line(x,y,x,468,6,dark);
            g.Line(x-32,y+20,x+size,y+20,5,dark);
            g.Line(x-30,y+20,x,y,2,dark);
            g.Line(x,y,x+size-7,y+20,2,dark);
            g.Line(x+size-14,y+20,x+size-14,y+51,1.5,dark);
            g.Rect(x+size-18,y+47,8,6,dark);
            g.Rect(x-28,y+20,16,12,dark);
            g.Rect(x-8,y+18,18,14,dark);
            g.Rect(x+2,y+22,5,4,Orange);
            g.Circle(x,y-2,3,Orange);
        }
        Crane(910,366,68);
        Crane(1162,371,74);
        g.Poly(Navy,800,467,859,478,921,476,964,492,1124,495,1199,474,1280,456,1280,516,800,516);
        for(int i=0;i<16;i++)
        {
            int x=1172+7*i,y=449-(i*7%25)-i;
            g.Poly(Navy,x-9,474,x,y,x+9,474);
        }
        for(int i=0;i<45;i++)g.Rect(800+i*3,179,5,336,Navy,Math.Pow(1-i/45d,1.65));
    }
}
