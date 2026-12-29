namespace CadDustLab;

internal sealed partial class HarborPaint
{
    private void Lid()
    {
        if(mat is "cargo" or "frost")return;
        if(mat is "awning" or "warehouse" or "cab")
        {
            for(double x=Math.Floor(l/37)*37;x<r;x+=37)
            {
                Rect(x,b,3,height,Iron,2670);
                Rect(x+3,b,1.9,height,0xCC9775,2110);
            }
            for(int i=0;i<width*height/16200;i++)
            {
                double x=Pick(l,r),y=Pick(b,t);
                Chips(x,y,Pick(21,48),Pick(18,33),Rust,2100);
                Chips(x-5,y,18,24,Iron,1550);
            }
        }
        else if(mat is "wreck" or "keel")
        {
            for(double x=Math.Floor(l/63)*63;x<r;x+=63)Rect(x,b,4,height,0x593334,1850);
            for(double y=Math.Floor(b/62)*62;y<t;y+=62)Rect(l,y,width,4,0x553535,1850);
        }
        else if(mat=="coping")
        {
            Rect(l,b,width,4,Light,2310);
            for(double x=l+13;x<r;x+=79)Crack(x,b,16,24,3,Iron);
        }
    }

    private void UnderRoof()
    {
        for(double x=Math.Floor(l/97)*97;x<r;x+=97)
        {
            Rect(x,b,10,height,Ink,2072);
            Rect(x+7,b,3,height,0x845341,1730);
        }
    }

    private void Side()
    {
        // Work in world coordinates, so a bulkhead or corrugated panel
        // does not start again each time a BSP plane cuts through it.
        void Band(double z,double h,int c,double distance=2710)=>Rect(l,z,width,h,c,distance);
        int color=paint;
        if(mat=="trawler")
        {
            Band(0,17,0x793A30,3500);Band(15,4,0xCD683C);
            Band(39,7,0xEBBC7B,3470);Band(t-8,8,Ink);
            for(double x=Math.Floor(l/54)*54;x<r;x+=54)
            {
                Rect(x,0,3,t,0x264149,2260);
                Rect(x+3,t-13,17,9,0x492D28);
                Tri(x+3,t-6,x+25,t-4,x+7,Pick(8,29),0x9C5135,1450);
            }
            return;
        }
        if(mat is "keel" or "wreck")
        {
            Band(0,29,mat=="keel"?0xA13826:0x743228,4450);
            Band(29,4,0xE2854D,3320);
            Band(33,6,0x472F2D);
            Band(83,5,0x513039);
            Band(86,4,0xE4A36B);
            if(mat=="keel"){Band(94,8,0xEFC993);Band(102,12,Ink);}
            if(mat=="wreck"&&t>=96)
            {
                Band(t-18,18,0x603432,4420);
                Band(t-11,6,0xD07945,3650);
                Band(t-4,4,0x381F26,2980);
            }
            for(double x=Math.Floor((l-6)/71)*71;x<r;x+=71)
            {
                Rect(x,4,4,t,0x502C2D,1950);
                Rect(x+4,30,1.5,t-30,0xAC5D3F,1260);
                Rect(x+20,65,21,15,0xB26642,2300);
                Rect(x+21,67,19,13,Ink,2030);
                Rect(x+24,69,13,3,0x625155,1460);
                Rect(x+18,79,25,2.4,0x422C33);
                for(int j=0;j<4;j++)Rect(x+1.1,43+j*14,2.2,2,0xB46136,781);
            }
            for(int j=0;j<width/60;j++)
            {
                double x=Pick(l,r),y=Pick(37,Math.Max(39,t)),d=Pick(12,66);
                Tri(x-4,y,x+12,y,x,y-d,0xA35431,1620);
                Quad(x,y,x+6,y-2,x+4,y-d*.7,x+2,y-d,0x6E352A);
                Chips(x-14,y,22,6,0xD77D42);
                if(j%3==0)Crack(x,y,-11,-d,2.1,Ink);
            }
            return;
        }
        if(mat is "bridge" or "cabin")
        {
            if(mat=="bridge"&&b<190)
            {
                Band(114,12,0x754133);Band(165,8,0xA26040);
                for(double x=Math.Floor(l/58)*58;x<r;x+=58)
                {
                    Rect(x+14,134,25,24,Ink,2680);
                    Rect(x+17,137,19,16,0x566373,2140);
                    Rect(x+19,148,15,4,0xA09880,1350);
                }
            }
            else
            {
                Band(b,height,0xC39263,4370);
                Band(b,6,Ink);Band(t-6,7,0x673C39);
                for(double x=Math.Floor(l/39)*39;x<r;x+=39)
                {
                    double y=b+height*.31,h=height*.51;
                    Rect(x,y,37,h,0x2A2A36,3990);
                    Rect(x+2,y+2,33,h-4,0x485261,3190);
                    Rect(x+3,y+h*.63,32,h*.3,0x998278,2434);
                    Tri(x+3,y+h-2,x+25,y+h-2,x+3,y+3,0xCFAB83,1876);
                    if(Math.Abs((int)x/39)%4<2)
                    {
                        Rect(x+2,y+2,33,h-4,0x231F26,2180);
                        Tri(x+3,y+1,x+27,y+1,x+9,y+h*.38,0x765852,1490);
                        Tri(x+19,y+h-1,x+34,y+h-1,x+28,y+h*.39,0x906E5B,1800);
                        Stripe(x+5,y+2,x+19,y+h-3,2,Iron,1290);
                    }
                }
            }
            return;
        }
        if(mat is "cargo" or "frost")
        {
            for(int j=0;j<width/55;j++)
            {
                double x=Pick(l,r),y=Pick(b,t);
                Chips(x,y,15,6,0x97533C,771);
                Tri(x,y,x+4,y,x+2,y-13,0x713C2D,681);
            }
            return;
        }
        if(mat is "warehouse" or "cab")
        {
            Band(0,29,0x52454A,4300);Band(28,5,0xC58B5B);
            Band(35,9,0x963E32,3300);Band(45,5,0xE0A367);
            Band(105,6,Iron);Band(158,10,Ink);Band(165,3,0xCC7142);
            for(double x=Math.Floor(l/86)*86;x<r;x+=86)
            {
                Rect(x,0,9,336,Iron,3450);
                Rect(x+5,24,3,298,0xC88451,1860);
                for(int j=0;j<5;j++)Rect(x+18+j*15,51,2,51,0x644E4B,1130);
                for(int j=0;j<2;j++)
                {
                    double y=112+67*j;
                    Rect(x+9,y,77,34,Ink,2870);
                    Rect(x+10,y+2,73,28,0x4B5058,2070);
                    Rect(x+10,y+19,73,12,0x957B68,1700);
                    for(int k=0;k<4;k++)
                    {
                        double u=x+9+k*19;
                        if((((int)x/86+5*k+j)&3)==1)
                        {
                            Rect(u,y,18,32,Ink,2410);
                            Tri(u+1,y+30,u+17,y+30,u+7,y+16,0x96806A,1460);
                            Tri(u+1,y+1,u+11,y+1,u+1,y+10,0x796556,1020);
                        }
                        Rect(u,y,2,33,0x302E35,1990);
                    }
                    Rect(x+9,y+15,77,2,Ink,1473);
                }
                Rect(x+9,147,77,5,0xB17B55,2220);
                if((int)x%3==0)Crack(x+16,97,26,-32,4,Ink);
            }
        }
        if(mat is "coping")
        {
            Band(0,15,0x65443D);Band(18,5,0xD4864D);
            Band(t-15,12,Ink);Band(t-3,3,0xF8CD8D);
            for(double x=Math.Floor(l/38)*38;x<r;x+=38)
            {
                Quad(x,t-15,x+19,t-15,x+28,t-3,x+10,t-3,0xD28843,2412);
                if((int)x%3==0)Crack(x+11,t-14,-12,-29,3.8,Iron);
            }
        }
        if(mat is "hoist" or "gantry")
        {
            Band(0,52,Iron);Band(53,8,Light);Band(62,11,0x9B4728);
            for(double x=Math.Floor(l/53)*53;x<r;x+=53)
            {
                Rect(x,b,5,height,0x884327,2530);
                Rect(x+5,b,3,height,0xDD9456,1930);
                Rect(x+10,b+4,28,4,0x9E4825,1230);
                if(height<76)
                {
                    Stripe(x+5,b+3,x+50,t-3,4,0x884529,2410);
                    Rect(x,t-6,53,4,0xD07D3F,2600);
                }
            }
        }
        if(mat=="beacon")
        {
            Band(119,28,Ink);Band(183,54,Red,3850);Band(291,53,Red,3850);
            for(double x=Math.Floor(l/57)*57;x<r;x+=57)
                for(int j=0;j<3;j++)Rect(x+6,150+68*j,11,21,Ink,2320);
        }
        if(mat=="cistern")
        {
            Band(8,21,0x7B5142);Band(61,14,Red);Band(76,11,Light);
            for(int j=0;j<t;j+=51)Band(j,5,Iron,2030);
        }
        if(mat is "oxide" or "spar" or "awning")
        {
            Band(t-4,4,Tone(color,1.5),2570);
            for(double x=Math.Floor(l/88)*88;x<r;x+=88)
            {
                Rect(x,b,6,height,Ink,2030);
                Rect(x+5,b,2,height,Tone(color,1.43),1040);
            }
        }
        if(width<11||height<7)return;
        // Flakes, oxide drips and dust streaks are stable over time.
        for(int i=0;i<Math.Min(26,width*height/1980+1);i++)
        {
            double x=Pick(l,r),y=Pick(b,t),w=Pick(4,22),h=Pick(3,14);
            Chips(x,y,w,h,i%2==0?Tone(color,.72):0x995137,1180);
            if(i%3==0)Tri(x,y+h,x+w*.4,y+h,x-3,y-18,0x763B29,920);
        }
    }
}
