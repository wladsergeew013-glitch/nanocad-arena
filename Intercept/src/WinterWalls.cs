namespace CadDustLab;

internal static partial class Winter
{
    private sealed partial class Coat
    {
        private void Wall(Room[] rooms)
        {
            bool civic=mat is "station" or "ward" or "depot";
            bool sign=false;
            bool brick=mat=="brick",broken=mat=="rubble";
            int low=Blend(paint,Ink,.53),high=Blend(paint,Snow,.26);
            if(height<15||width<12)
            {
                Rect(l,b,width,Math.Min(2.2,height*.32),low,1220);
                if(width>22)Cornice(3.2);
                return;
            }
            double shade=Math.Min(width*.16,11);
            Quad(l,b,l+shade,b,l+shade*.34,t,l,t,low,1960);
            Quad(r,b,r,t,r-shade*.52,t,r-shade*.21,b,high,1740);
            if(height>45&&width>12)
            {
                double h=Math.Min(height*.43,73);
                // Smoke and water collect under the broken slab and leave
                // uneven streaks down the face of the exposed wall.
                Quad(l,t,l,t-h*.5,l+width*.34,t-h,r,t,Blend(paint,Ink,.29),2240);
                Tri(l+width*.44,t,r,t,r,t-h*.38,low,1710);
                for(int j=0;j<Math.Clamp((int)(width/27),1,9);j++)
                {
                    double x=Pick(l,r),w=Pick(1.7,9),drop=Pick(.08,.69)*height;
                    Quad(x,t,x+w,t,x+w*.75,t-drop,x+w*.31,t-drop*.68,
                        j%3==0?Blend(paint,Ink,.41):Blend(paint,Ink,.22),1250);
                }
            }
            if(brick)Brickwork();
            else
            {
                // Slab joints extend across cuts in the BSP. Keep them solid;
                // all apertures seen by the player exist in the level geometry.
                for(double y=Math.Floor(b/81)*81;y<t;y+=81)
                {
                    Rect(l,y,width,2.1,low,1890);
                    Rect(l,y+2,width,1,high,1040);
                }
                if(!broken&&width>54)
                    for(double x=Math.Floor(l/99)*99;x<r;x+=99)
                    {
                        Rect(x,b,1.8,height,low,1320);
                        Rect(x+1.8,b,.8,height,high,920);
                    }
            }
            if(b<.2)
            {
                Rect(l,0,width,12.8,low,1950);
                Rect(l,13,width,1.1,high,1030);
                if(civic)
                {
                    int stripe=mat=="ward"?0x547470:mat=="depot"?0x824F43:0x9E785B;
                    Quad(l,27,r,29,r,35,l,34,Blend(stripe,paint,.21),1660);
                    Rect(l,34,width,1.5,Blend(stripe,Snow,.38),980);
                    if(height>94&&width>37&&Math.Abs(n.X)>.9)
                    {
                        var p=P((l+r)*.5,72);
                        foreach(var room in rooms)
                        {
                            if(p.Y<room.Y||p.Y>room.Top||
                                p.X!=(n.X<0?room.X:room.Right)||n.X*(p.Y-(room.Y+room.Top)*.5)<0)continue;
                            sign=true;break;
                        }
                    }
                }
            }
            if(mat=="pier")
            {
                Rect(l,41,width,17,low,2240);
                Rect(l,46,width,3,Blend(paint,0xC49063,.62),1390);
                for(int j=0;j<3;j++)
                {
                    double x=l+width*(j+1)*.25;
                    Rect(x,b,2.5,height,0x3E4650,1190);
                    Rect(x+2,b,1,height,0x996953,790);
                }
            }

            // Large scabbed patches of missing render reveal rows of brick
            // and reinforcing wires. At small scales only the silhouette stays.
            int scars=Math.Clamp((int)(width*height/(broken?880:1930)),1,12);
            for(int j=0;j<scars;j++)
            {
                double x=Pick(l,r),y=Pick(b,t),w=Pick(7,33),h=Pick(5,27);
                int tone=j%3==0?high:j%3==1?low:Blend(paint,Dark,.31);
                Chips(x-w*.5,y-h*.5,w,h,tone,962);
                if(j%2==0&&h>8)
                {
                    Chips(x-w*.43,y-h*.25,w*.63,h*.41,Blend(tone,Dark,.54),624);
                    Tri(x-w*.29,y+h*.17,x+w*.17,y+h*.42,x-w*.04,y+h*.67,tone,597);
                    Tri(x+w*.33,y+h*.21,x+w*.55,y,x+w*.63,y+h*.46,tone,534);
                }
                if((j+1)%3==0&&h>15)
                {
                    Chips(x-w*.3,y-h*.24,w*.82,h*.63,Ink,897);
                    if(!broken)
                    {
                        Rect(x-w*.21,y,w*.55,3,brick?0x4D3936:0x80584B,682);
                        Rect(x-w*.02,y+4,w*.33,3,0x956456,661);
                    }
                    else Stripe(x-w*.25,y+3,x+w*.21,y-h*.14,1.7,0x977762,749);
                }
                Tri(x-w*.45,y-h*.29,x-w*.03,y-h*.43,x+w*.33,y-h*.26,high,686);
                Chips(x,y+h*.51,w*.29,h*.31,low,799);
            }
            if(height>24&&width>17&&random.Next(5)!=0)
            {
                int count=Math.Clamp((int)(width/85),1,4);
                for(int i=0;i<count;i++)
                {
                    double x=l+width*(i+Pick(.18,.83))/count;
                    Fissure(x,t,Math.Min(116,height*Pick(.31,1.1)),brick?0x382F36:low);
                }
            }
            if(b<.2)
            {
                double h=Math.Min(height*.35,19);
                Quad(l,b,r,b,r,b+h*.3,l,b+h,Frost,1200);
                Tri(l,b,l+width*.67,b,l,b+h*.8,Snow,1330);
            }
            if(sign)Enamel();
            if(mat=="vault")
            {
                Rect(l,b,width,Math.Min(3,height*.27),Ink,1770);
                for(double x=l+12;x<r;x+=31)
                {
                    Rect(x,b+3,4,2.4,Ink,668);
                    Tri(x,b+3,x+4,b+3,x+.7,b,0x714A43,512);
                }
            }
            if(broken||mat is "lintel" or "ruinpanel" or "masonry" or "brick" or "vault"||civic&&t<68)
                Cornice(broken?6.6:4.7);
        }

        private void Fissure(double x,double y,double length,int c)
        {
            double drift=Pick(-.33,.33),w=Pick(.91,2.07);
            int steps=length>52?6:4;
            int color=Blend(c,Ink,.43);
            for(int i=0;i<steps;i++)
            {
                double d=length/steps;
                double xx=x+d*drift+Pick(-1.04,.89)*d,yy=y-d*Pick(.46,1.27);
                Stripe(x,y,xx,yy,w,color,808);
                if(i==1||i==4)
                {
                    double end=xx+Math.Sign(xx-x)*d*Pick(.55,1.74);
                    Stripe(xx,yy,end,yy-d*.17,w*.71,color,634);
                    Tri(end,yy-d*.17,end+w*.56,yy-d*.2,end+d*.54,yy-d*.86,color,557);
                }
                x=xx;y=yy;w*=.86;
            }
        }
        private void Brickwork()
        {
            if(width<22||height<16)return;
            int mortar=Blend(paint,Ink,.62);
            // Do not tile an unbroken grid over the entire block. The old
            // bond appears at torn patches where the render has flaked off.
            int count=Math.Clamp((int)(width*height/4270),1,7);
            for(int j=0;j<count;j++)
            {
                double x=Pick(l,r)-21,y=Pick(b,t)-10;
                Chips(x-2,y-2,56,25,mortar,1090);
                Tri(x-3,y+11,x+24,y+27,x+41,y+8,mortar,758);
                for(int course=0;course<3;course++)
                    for(int i=0;i<2;i++)
                    {
                        double left=x+(course==1?0:8)+i*21;
                        int brick=Blend(paint,random.Next(3)==0?0xBB775B:0x493436,Pick(.15,.55));
                        Rect(left,y+course*7,19,5.9,brick,710);
                        if(i==1)Rect(left+3,y+course*7+5,14,.77,0x988078,569);
                    }
                Tri(x+4,y+12,x+16,y+14,x+11,y+15,0x987F74,656);
            }
        }

        private void Enamel()
        {
            double x=(l+r)/2;
            Rect(x-12,62,24,24,0x273440,1020);
            Rect(x-12,84,24,2,Frost,830);
            int c=mat=="ward"?0x94C3B9:0xD7BB91;
            if(mat=="ward")
            {
                Rect(x-3,66,6,16,c,892);Rect(x-8,71,16,6,c,892);
            }
            else if(mat=="station")
            {
                Rect(x-7,70,14,12,c,854);Rect(x-5,76,10,4,0x30414F,854);
                Rect(x-8,66,16,2,c,807);Rect(x-5,71,3,2,Dark,766);Rect(x+2,71,3,2,Dark,766);
            }
            else for(int k=0;k<2;k++)
            {
                int y=66+9*k;
                Quad(x-8,y,x,y+4,x,y+8,x-8,y+4,c,842);
                Quad(x,y+4,x+8,y,x+8,y+4,x,y+8,c,842);
            }
            Chips(x-10,77,5,4,Ink,719);
            Tri(x+7,61,x+12,63,x+12,78,paint,842);
        }

        private void Cornice(double size)
        {
            double h=Math.Min(size,height*.35);
            if(h<.8)return;
            // Uneven caps taper into the shaded underside and leave short
            // icicles in the lee of each projection.
            int count=Math.Clamp((int)Math.Ceiling(width/84),1,13);
            double edge=Pick(.7,1.35)*h;
            for(int j=0;j<count;j++)
            {
                double x=l+width*j/count,xx=l+width*(j+1)/count;
                double next=Pick(.43,1.37)*h;
                Quad(x,t-edge-2.6,xx,t-next-2.6,xx,t,x,t,Ink,1700);
                Quad(x,t-edge,xx,t-next,xx,t,x,t,Frost,2850);
                Quad(x,t-edge*.58,xx,t-next*.77,xx,t,x,t,Snow,2160);
                int drops=xx-x<21?0:xx-x<36?1:xx-x<63?2:3;
                for(int k=0;k<drops;k++)
                {
                    double p=Pick(x,xx-3);
                    double drop=Pick(.74,3.8)*h,q=Pick(.28,.99)*h;
                    Tri(p,t-h*.31,p+q,t-h*.43,p+.18*q,t-drop,Frost,1235);
                    if(drop>10)Tri(p,t-h*.4,p+.32*q,t-h*.65,p+.18*q,t-drop,White,783);
                }
                edge=next;
            }
        }

        private void Metal()
        {
            int shadow=Blend(paint,Ink,.61),edge=Blend(paint,Snow,.31);
            bool rail=mat=="tram";
            Rect(l,b,width,Math.Min(6,height*.24),shadow,2660);
            Rect(l,b+2,width,1,edge,1100);
            if(width<13||height<10)
            {
                Rect(l,b,1.8,height,shadow,1180);
                Rect(r-1.6,b,1.6,height,edge,988);
                if(width>19)Rect(l,t-2.8,width,2.8,Frost,1320);
                else Chips(l,b+height*.56,width*.81,height*.27,0x714E41,890);
                return;
            }
            if(mat=="beam"&&width>22||mat=="viaduct")
            {
                Rect(l,b+height*.31,width,height*.48,shadow,1970);
                Rect(l,b+height*.28,width,2,edge,1450);
                for(double x=l+9;x<r;x+=61)
                {
                    Rect(x,b,5,height,edge,1570);
                    Rect(x+5,b,3,height,Ink,1770);
                    Rect(x+1,b+height*.21,3,3,Ink,872);Rect(x+1,b+height*.7,3,3,Ink,879);
                }
            }
            if(rail)
            {
                // Ribbed lower body, split seams and a strip of surviving
                // railway enamel. All upper window gaps are real air.
                for(double y=244;y<286;y+=6.5)
                {
                    Rect(l,y,width,2.8,0x272D36,2180);
                    Rect(l,y+2.8,width,1.35,0xA1ABB0,1690);
                }
                Rect(l,277,width,8,0x733E36,2290);
                Rect(l,285,width,2.5,0xBBA38A,2380);
                for(double x=Math.Floor(l/63)*63+4;x<r;x+=63)
                {
                    Rect(x,b,3,height,Ink,1510);
                    Rect(x+2.5,b,1,height,0x85969E,1410);
                    for(int j=0;j<3;j++)Rect(x-2,254+j*9,2,1.7,0x8398A4,621);
                }
                if(width<25)
                {
                    Rect(l,b,2,height,0x243241,2140);
                    Rect(r-2,b,2,height,0x97A7B2,1650);
                }
            }
            if(mat=="frost")
            {
                for(double x=l+7;x<r;x+=15)
                {
                    Rect(x,b,6,height,shadow,1670);
                    Rect(x+5,b,2,height,edge,1340);
                }
                Rect(l,b+height*.4,width,8,0x815645,1380);
            }
            int count=Math.Clamp((int)(width*height/(rail?543:1250)),1,15);
            for(int i=0;i<count;i++)
            {
                double x=Pick(l,r),y=Pick(b,t),w=Pick(6,23),h=Pick(5,16);
                int c=i%3==1?0x694A42:i%3==2?Ink:Blend(paint,0x81604E,.52);
                Chips(x-w*.35,y-h*.23,w,h,c,1350);
                Tri(x,y,x+w*.3,y+1,x+1,y-h*1.73,c,1130);
                Stripe(x+w*.16,y-h*.12,x+w*.7,y+h*.31,1,edge,725);
            }
            if(rail||mat=="viaduct"||width>34)Cornice(rail?6.6:4.6);
        }
    }
}
