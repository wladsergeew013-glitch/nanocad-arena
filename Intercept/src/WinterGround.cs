namespace CadDustLab;

internal static partial class Winter
{
    private sealed partial class Coat
    {
        private void Ground(Room[] rooms,Foot[] feet)
        {
            // Large floor leaves often have their centre well outside a
            // street-level view. Keep the snow at their near edge visible.
            double margin=Math.Min(1490,.45*Math.Max(width,height));
            for(int i=0;i<Math.Min(125,width*height/10350+1);i++)
            {
                double x=Pick(l-35,r),y=Pick(b,t),w=Pick(33,258),h=Pick(5,32);
                Quad(x,y,x+w*.63,y-h*.41,x+w,y+h*.32,x+w*.48,y+h*.52,
                    i%2==0?0xB6C7D9:0xD6E0EB,1710+margin);
                if(i%3==1)
                    Tri(x+w*.16,y-h*.24,x+w*.54,y-h*.48,x+w*.85,y-h*.21,0xF0F6FA,1040+margin);
            }
            if(l<1408&&r>655)Canal(margin);
            if(b<810&&t>466)SnowRoad();
            foreach(var wall in feet)
            {
                var a=wall.A;var d=wall.B;
                if(Math.Min(a.X,d.X)>r+98||Math.Max(a.X,d.X)<l-98||
                    Math.Min(a.Y,d.Y)>t+98||Math.Max(a.Y,d.Y)<b-98)continue;
                if(wall.Overhead)
                {
                    double x=a.X,y=a.Y,w=d.X-x,h=d.Y-y;
                    int c=x<995&&d.X>690&&y<984&&d.Y>690?0x68849F:0xA7B9CD;
                    Quad(x-13,y+4,d.X-7,y-14,d.X+18,d.Y,x+4,d.Y+16,c,4620);
                    if(w*h>7600)Rect(x,y,w,h,Blend(c,0x4C6481,.16),3040);
                    continue;
                }
                double amount=.19+.48*Math.Max(0,-wall.Outside.Y-wall.Outside.X*.69);
                double shade=Math.Clamp(wall.Height*amount,11,87);
                var dir=(d-a).Unit;
                V q=a+wall.Outside*shade-dir*17,f=d+wall.Outside*(shade*.79)+dir*22;
                Quad(a.X,a.Y,d.X,d.Y,f.X,f.Y,q.X,q.Y,0xA4B5C9,2970+margin);
                q=a+wall.Outside*(shade*.45);f=d+wall.Outside*(shade*.53);
                Quad(a.X,a.Y,d.X,d.Y,f.X,f.Y,q.X,q.Y,0x798EAA,2120+margin);
                if((d-a).Length<41)continue;
                for(int j=0;j<3;j++)
                {
                    var p=a+(d-a)*Pick(.13,.96)+wall.Outside*Pick(11,39);
                    double w=Pick(5,22);
                    Chips(p.X,p.Y,w,w*.48,j==2?0x637386:0x889BB2,869+margin);
                    Tri(p.X,p.Y+w*.18,p.X+w*.7,p.Y+w*.55,p.X+w*.12,p.Y+w*.67,Snow,841+margin);
                }
            }
            // The approaches are trampled, the centre is still covered in
            // powder. Offset the two passes like vehicle tracks in soft snow.
            if(b<794&&t>495)
            {
                for(int x=(int)Math.Floor(l/229)*229;x<r;x+=229)
                {
                    if(x>490&&x<1100)continue;
                    double y=649+27*Math.Sin(.003*x),next=649+27*Math.Sin(.003*(x+229));
                    for(int j=0;j<2;j++)
                    {
                        double shift=j*74-28;
                        Stripe(x,y+shift,x+229,next+shift,9,0xA6B7C9,1540+margin);
                        Stripe(x+28,y+shift+6,x+168,next+shift+5,3,0xE2EBF3,986+margin);
                        for(int k=0;k<6;k++)
                        {
                            double xx=x+k*18+j*10,yy=y+(next-y)*(xx-x)/229+shift;
                            Stripe(xx,yy-5,xx+4,yy+5,1.9,0x8FA1B4,605+margin);
                        }
                    }
                }
            }
            foreach(var room in rooms)
            {
                double x=room.X,y=room.Y;
                if(x>=r||y>=t||room.Right<=l||room.Top<=b)continue;
                Rect(x,y,448,320,0x4C5968,2550+margin);
                for(int i=1;i<7;i++)Rect(x+i*64,y,1,320,0x344354,840+margin);
                for(int i=1;i<5;i++)Rect(x,y+i*64,448,1,0x344354,840+margin);
                Rect(x,y+113,448,89,0x36434F,1350+margin);
                foreach(int dy in new[]{116,198})
                    for(int i=0;i<7;i++)
                        Rect(x+10+64*i,y+dy,30,3,0xA69476,720+margin);
                // Open doorways admit triangular patches of daylight and
                // snow. The tread between them stays visibly continuous.
                Quad(x,y+70,x+124,y+123,x+176,y+242,x,y+250,0x8094A9,1560+margin);
                Quad(x,y+70,x+77,y+147,x+45,y+195,x,y+250,0xB1C4D7,1360+margin);
                Quad(x+448,y+70,x+448,y+250,x+368,y+198,x+284,y+69,0x8397AA,1550+margin);
                Tri(x+448,y+70,x+448,y+250,x+372,y+94,0xB3C3D0,1450+margin);
                for(int k=0;k<2;k++)
                {
                    double window=x+49+k*200;
                    Quad(window,y+20,window+150,y+20,window+218,y+111,window+68,y+111,0x9EAEBD,1200+margin);
                    Tri(window,y+20,window+150,y+20,window+120,y+47,0xCAD9E7,880+margin);
                    Quad(window,y+300,window+150,y+300,window+107,y+268,window+17,y+284,0x74869B,1040+margin);
                }
                for(int i=0;i<42;i++)
                {
                    double xx=x+Pick(6,419),yy=y+Pick(13,295);
                    Chips(xx,yy,Pick(4,23),Pick(3,10),i%4==0?Snow:i%4==1?0x667382:0x283641,679+margin);
                }
                for(int i=0;i<11;i++)
                {
                    double xx=x+6+38*i,yy=y+166+Math.Sin(i*.53)*31;
                    Stripe(xx,yy,xx+14,yy+3,6,i%2==0?0x75889B:0x8497A8,612+margin);
                }
            }
        }
        private void SnowRoad()
        {
            // Packed wheel ruts in the old east-west avenue. The ice cuts
            // through the asphalt, leaving white windblown patches over it.
            for(int x=(int)Math.Floor(l/229)*229;x<r;x+=229)
            {
                if(x>490&&x<1100)continue;
                double y=649+27*Math.Sin(.003*x),next=649+27*Math.Sin(.003*(x+229));
                double bend=13*Math.Cos(x*.019);
                Quad(x,y-82,x+229,next-82,x+229,next+92,x,y+92,0xB6C7D8,4790);
                Quad(x,y-46,x+229,next-46,x+229,next+72,x,y+72,0xAABDD1,4040);
                Tri(x,y-82,x+158,next-82,x+54,y-33+bend,0xC6D3E1,2510);
                Tri(x+18,y+92,x+229,next+92,x+191,next+33-bend,0xD6E1EB,2210);
                Stripe(x+29,y+6,x+97,y+5,3.8,0xCBC4B2,1510);
            }
        }
        private void Canal(double margin)
        {
            // One river across floor partitions. Both banks and the veins
            // are tied to world coordinates, not to the random seed of a leaf.
            static double Bend(double y)
            {
                double a=Math.Clamp(Math.Min((y-2160)/667,(4441-y)/650),0,1);
                return 328*a*a*(3-2*a);
            }
            static double Bank(double y,int side)=>864+Bend(y)+side*(149+19*Math.Sin(y*.018)+12*Math.Cos(y*.043+side));
            for(int row=(int)Math.Floor(b/147);row<=Math.Floor(t/147);row++)
            {
                double y=row*147,top=y+147;
                double a=Bank(y,-1),aa=Bank(top,-1),d=Bank(y,1),dd=Bank(top,1);
                Quad(a,y,d,y,dd,top,aa,top,0x8EA6BA,Scene.ClipDepth);
                Quad(a+36,y,d-24,y,dd-24,top,aa+36,top,0x7B96AB,5400+margin);
                int k=Math.Abs(row*37)%77;
                double m=832+k+Bend(y+71);
                for(int j=-1;j<=1;j+=2)
                {
                    double x=j==-1?a:d,xx=j==-1?aa:dd,xm=(x+xx)*.5;
                    Quad(x,y,xm-j*(19+k*.36),y+53,xx-j*17,top,xx,top,0xB6C6D7,4500+margin);
                    Tri(xm+j*4,y+12,xm-j*(62-k*.2),y+79,xx,top,0xA5BBCC,2560+margin);
                    Tri(xm-j*11,y+17,xm-j*(48-k*.14),y+74,xx,top,0xD9E5EB,1850+margin);
                }
                double shelf=Math.Max(m+55,d+(dd-d)*.73-31);
                Quad(m-47,y+44,m+18,y+28,shelf,y+108,m+19,y+91,0x698399,2560+margin);
                Tri(m-52,y+77,m+3,y+99,m+88,y+104,0x9AB1C4,1990+margin);
                Stripe(m-67,y+17,m+37,y+21,1.9,0xB1CBDC,1260+margin);
                Crack(a+23+(aa-a)*.22,y+32,d-a-57+(aa-a)*.53,90-k*.32,2.4,0xDAE6ED,2090+margin);
                Crack(m,y+76,11-k*.76,61,1.55,0xADC6D7,1490+margin);
            }
        }
        private void Roof(Room[] rooms)
        {
            if(width*height<176)return;
            bool walkable=false;
            if(mat=="vault")
                foreach(var room in rooms)
                    if(l<room.Right&&r>room.X&&b<room.Top&&t>room.Y){walkable=true;break;}
            if(walkable||mat=="viaduct")
            {
                Rect(l,b,width,height,walkable?0x8F9DAA:0x687A89,3500);
                for(double x=l;x<r;x+=79)Rect(x,b,1.8,height,0x475465,1020);
                for(double y=b;y<t;y+=82)Rect(l,y,width,1.4,0x475465,980);
                Quad(l,b,l+width*.91,b,l+width*.56,b+height*.31,l,b+height*.51,0xB1BFCC,2320);
                Tri(l,b,l+width*.82,b,l,b+height*.34,Snow,2270);
                Quad(r,t,l,t,l+width*.53,t-height*.44,r,t-height*.63,0xBDCBD8,2350);
                Tri(r,t,r-width*.58,t,r,t-height*.56,Snow,1920);
            }
            else
            {
                double lip=Math.Min(9,.31*height);
                Quad(l,b,r,b,r,b+lip*.51,l+width*.09,b+lip,0xBACAD8,1560);
                Tri(l,t,r,t,l,t-lip,White,1530);
            }
            int count=Math.Clamp((int)(width*height/1700),1,36);
            for(int i=0;i<count;i++)
            {
                double x=Pick(l,r),y=Pick(b,t);
                Chips(x,y,Pick(9,43),Pick(3,9),i%2==0?0x9AAEBF:0xEAF0F5,1010);
                if(walkable&&i%3==0)
                {
                    Chips(x,y,15,12,Dark,1180);
                    Tri(x,y+2,x+10,y+6,x+4,y+13,0x647486,1050);
                }
            }
            if(mat=="viaduct")
            {
                for(double x=Math.Floor(l/27)*27;x<r;x+=27)
                    Rect(x,b+12,7,height-24,0x394252,1240);
                foreach(int y in new[]{838,900})
                {
                    Rect(l,y,width,6,0x273440,2830);
                    Rect(l,y+4,width,2,0x93A5B6,1850);
                }
            }
        }
        private void Ceiling()
        {
            if(width<16||height<16)return;
            if(mat is "vault" or "viaduct")
            {
                for(double x=Math.Floor(l/89)*89;x<r;x+=89)
                {
                    Rect(x,b,9,height,Ink,1260);
                    Rect(x+8,b,2,height,0x4A5565,870);
                }
                if(width>145&&height>70&&mat=="vault"&&origin.Z<=151)
                {
                    double x=l+.57*width,y=b+.46*height;
                    Rect(x,y,64,15,0x15212C,1080);
                    Rect(x+3,y+4,59,5,0x899093,830);
                    Rect(x+5,y+5,22,3,0xCDBB9E,730);
                }
            }
            if(width>33&&height>24)
                Crack(l+width*.24,b,width*.38,height*.87,2.8,0x18202B,820);
        }
    }
}
