namespace CadDustLab;

public sealed partial class Scene
{
    private sealed partial class ScenerySet
    {
        private void Trolley()
        {
            // Fixed mounts in glacier_ruins.broken_viaduct. The line breaks
            // over the open channel, with no wire between the two loose ends.
            var west=new V(255.5,870,348);
            var tear=new V(708.5,870,344);
            var east=new V(1160.5,870,337);
            SpanWire(west,tear,3.8,0);
            SpanWire(new(255.5,806,358),new(708.5,806,353),39,-6);
            SpanWire(new(1160.5,805,343),new(1548.5,805,308),47,4);
            SpanWire(tear,new(798,904,223),-29,-3);
            SpanWire(east,new(1053,905,267),-15,4);
            SpanWire(new(708,805,354),new(838,784,194),-54,10);
            SpanWire(new(1160,805,346),new(1028,810,260),-15,-9);
            SpanWire(east,new(1289,847,223),-43,11);
            SpanWire(new(255,805,358),new(191,812,193),-54,9);
            foreach(var p in new[]{west,tear,east})
            {
                Rod(p-Y*64-Up*31,p+Y*31+Up*9,3.7,0x596875);
                Rod(p-Y*64+Up*13,p+Y*26+Up*13,1.8,Snow);
                Rod(p-Y*63+Up*7,p-Y*63+Up*22,3.1,Steel);
                Rod(p-Y*63+Up*15,p-Y*63+Up*20,7.3,Rust);
                Finish(1760);
            }
            foreach(double y in new[]{797d,943d})
            {
                Truss(377,560,y);
                Truss(1187,1463,y);
                // Folded cross ties hang out of the torn sections.
                Rod(new(629,y,172),new(744,y,121),7,Steel);
                Rod(new(744,y,121),new(782,y+8,137),5,0x6C5147);
                Rod(new(683,y,176),new(700,y,141),5,Rust);
                Rod(new(782,y,137),new(737,y,174),5,Steel);
                Rod(new(739,y,172),new(805,y+5,113),6,0x664B44);
                Rod(new(1140,y,171),new(1011,y,139),8,Steel);
                Rod(new(1051,y,179),new(1011,y,139),6,Rust);
                Rod(new(1011,y,139),new(974,y-21,96),6,Steel);
                Finish(2320);
            }
            for(int i=0;i<2;i++)
            {
                double y=840+56*i;
                Rod(new(737,y,225),new(825,y+7,213),5,Steel);
                Rod(new(825,y+7,213),new(878,y+14,186-i*19),4.3,Rust);
                Rod(new(878,y+14,186-i*19),new(891,y+15,146-i*29),4,Steel);
                Rod(new(1053,y,225),new(969-i*11,y-6,205),5,Steel);
                Rod(new(969-i*11,y-6,205),new(930+i*5,y+5,151),4,0x765049);
                Finish(1810);
                double outer=820+i*98;
                foreach(double x in new[]{499d,534,675,710,1195,1230})
                {
                    var p=new V(x,outer+(x>1175?14:0),239);
                    Wheel(p,10.6,0x101D2A);
                    Wheel(p+Y*(i==0?-1:1),7.1,0x566270);
                    Wheel(p+Y*(i==0?-2:2),3.7,0x212B34);
                    Finish(897);
                }
                // A twisted sidewall joins the collapsed front bogie to
                // the surviving coach. Broken uprights show against the sky.
                double side=828+i*98;
                V P(double x,double z,double offset=0)=>new(x,side+(i==0?-offset:offset),z);
                Rod(P(1014,217),P(1081,245),10,0x623F39);
                Rod(P(1014,229),P(1071,252),4,Frost);
                Rod(P(1002,264),P(1101,315),7.4,0x42505A);
                Rod(P(1002,269),P(1101,320),3,Snow,0x9EAEBA);
                Rod(P(1033,259),P(1067,305),5.4,Rust);
                Rod(P(992,242),P(984,280),4.4,Black);
                Rod(P(959,235),P(947,265),3.7,Rust);
                Piece(0x643F39,P(1006,229),P(1059,246),P(1079,275),P(1011,251));
                Piece(0x905E51,P(1006,229,1),P(1018,249,1),P(1064,255,1));
                Rod(P(1013,233,2),P(1064,253,2),2.7,0x919EA6);
                Rod(P(1016,242,2),P(1068,262,2),1.6,Black);
                Rod(P(731,320),P(760,291,4),5.2,0x4B5968);
                Rod(P(760,291,4),P(779,287,8),3.8,0x90543C);
                Finish(2170);
                Icicles(460,714,816+106*i,325);
                Icicles(1090,1268,831+104*i,317);
                Icicles(413,707,789+162*i,219);
                Icicles(1122,1420,789+162*i,219);
            }
            // Dangling steel strands and the split ends of the deck rods.
            for(int i=0;i<13;i++)
            {
                var start=i%2==0?new V(874,800+i*5,Pick(180,198)):new V(991,878+i*5,Pick(173,190));
                var end=start+X*((i%2==0?1:-1)*Pick(19,43))+Y*Pick(-7,7)-Up*Pick(6,43);
                Rod(start,end,Pick(1.7,3.3),i%3==0?Rust:Steel);
                Rod(end,end-Up*Pick(5,15)+Y*4,1.4,Black);
            }
            Finish(1280);
        }

        private void Wheel(V p,double radius,int c)
        {
            var poly=new V[8];
            for(int j=0;j<poly.Length;j++)
            {
                double a=j*Math.Tau/poly.Length;
                poly[j]=p+(X*Math.Cos(a)+Up*Math.Sin(a))*radius;
            }
            Piece(c,poly);
        }
        private void SpanWire(V a,V b,double sag,double bend)
        {
            int steps=(b-a).Length>250?9:5;
            V last=a;
            for(int i=1;i<=steps;i++)
            {
                double t=(double)i/steps;
                var q=a+(b-a)*t+(Y*bend-Up*sag)*(4*t*(1-t));
                Rod(last,q,1.85,Black);
                last=q;
            }
            Finish(1630);
        }
        private void Truss(double start,double end,double y)
        {
            V a=new(start,y,143),b=new(end,y,143);
            Rod(a,b,7,Steel);
            Rod(a+Up*4,b+Up*4,2.1,0x788F9D);
            for(int i=0;i<8;i++)
            {
                var p=a+(b-a)*(i*.125);
                var q=a+(b-a)*((i+1)*.125);
                Rod(p+Up*(i%2==0?0:34),q+Up*(i%2==1?0:34),4.4,Steel);
            }
            Finish(2190);
        }
        private void Icicles(double a,double b,double y,double z)
        {
            for(double x=a+4;x<b-3;x+=Pick(32,57))
            {
                for(int i=0;i<5;i++)
                {
                    if(x+i*5>b)break;
                    var p=new V(x+i*5,y+(y<866?-1.35:1.35),z);
                    Ice(p,X,Pick(2.4,6),Pick(7,25));
                }
                Finish(1120);
            }
        }
    }
}
