namespace CadDustLab;

public sealed partial class Scene
{
    private sealed partial class ScenerySet
    {
        private const int Tar=0x392D33,Iron=0x523837,Oxide=0x873E28,Flake=0xD0612E,
            Yellow=0xC47232,Chalk=0xE2B877,Rope=0x473634;

        internal SetCluster[] BakeHarbor(Harbor port)
        {
            foreach(var item in port.Details)
            {
                var a=item.Args;
                switch(item.Kind)
                {
                    case "wreck": Hull(new(a[0],a[1],0),new(a[5],a[6],0),a[2],a[3],a[4],a[7]!=0);break;
                    case "freighter": Freighter(a);break;
                    case "gantry": Portainer(a);break;
                    case "crane": SlewingCrane(a[0],a[1],a[2],a[3],a[4]);break;
                    case "shed": Hangar(a[0],a[1],a[2],a[3],a[4],a[5]);break;
                    case "pier": Bollards(a[0],a[1],a[2],a[3]);break;
                    case "tank": OilTank(a[0],a[1],a[2],a[3]);break;
                    case "truss": Gallery(a[0],a[1],a[2],a[3],a[4],a[5]);break;
                    case "light": Lighthouse(new(a[0],a[1],a[2]));break;
                    case "tug": Tug(new(a[0],a[1],0));break;
                    case "ruin": Customs(a[0],a[1],a[2],a[3],a[4]);break;
                    case "watch": Aerial(new(a[0],a[1],a[2]),113);break;
                }
            }
            BeachDebris();
            foreach(var at in new V[]{new(3245,1507,0),new(3490,1486,0),new(2310,2130,0),
                new(3835,711,0),new(-1726,1054,0),new(-2128,762,0),new(311,1999,0),
                new(1498,132,0),new(952,-2093,0),new(714,-1863,0),new(2997,-207,0),
                new(-735,133,0),new(1195,488,0),new(-1759,530,0),new(608,976,0)})
                Splinters(at,X,10);
            foreach(var at in new V[]{new(-1268,1809,0),new(2426,2546,0),new(168,1738,0),
                new(575,2289,0),new(211,3159,0),new(-649,2748,0),new(1201,1576,0),
                new(-1950,608,0),new(1376,2923,0),new(4520,3448,0),new(412,926,0)})
                Splinters(at,Y,8);
            return clusters.ToArray();
        }

        // All large opaque cover comes from solid brushes. Thin tubes, broken
        // railings and cables are clipped once into the existing leaves.
        private void Cable(V a,V b,double sag,double w=2)
        {
            V Point(double t)=>a+(b-a)*t-Up*(4*sag*t*(1-t));
            V last=a;
            for(int i=1;i<=5;i++)
            {
                var q=Point(i*.2);
                Rod(last,q,w,Rope,Tar);last=q;
            }
        }
        private void Aerial(V at,double h)
        {
            var top=at+Up*h;
            Rod(at,top,7,Iron,Tar);
            Rod(at+Up*(h*.62)-X*29,at+Up*(h*.62)+X*44,6,Tar);
            Rod(at+Up*(h*.82)-Y*25,at+Up*(h*.82)+Y*19,3,Iron);
            Rod(at+X*45,top,1.8,Tar);Rod(at-Y*37,top,2,Tar);
            Rod(top,top+Up*7,7,0xFF6538,0xFFBB55);
            Finish(3700);
        }

        private void Portainer(int[] a)
        {
            double x=a[0],y=a[1],X2=a[2],Y2=a[3],h=a[4];
            foreach(double q in new[]{x+17,X2-17})
            {
                var crown=new V(q,y+160,h+154);
                Rod(new(q,y+5,h),crown,17,Flake,Iron);
                Rod(crown,new(q,y+290,h),15,Yellow,Iron);
                Rod(crown,new(q,Y2+37,h),4,Tar);
                Rod(crown,new(q,764,h),3.6,Tar);
                Rod(crown,new(q,1418,h),2,Rope);
                Finish(4710);
            }
            Rod(new(x+17,y+160,h+154),new(X2-17,y+160,h+154),12,Yellow,Iron);
            for(int s=0;s<2;s++)
            {
                double q=s==0?x-1:X2+1;
                Rod(new(q,762,h+21),new(q,1700,h+21),2.7,Tar);
                for(int i=770;i<1700;i+=82)Rod(new(q,i,h),new(q,i,h+23),2.4,Iron);
            }
            Finish(2300);
        }

        private void SlewingCrane(double x,double y,int sign,double h,double jib)
        {
            V At(double a,double b,double rise)=>new(x+a*sign,y+b,h+rise);
            foreach(int s in new[]{-1,1})
            {
                bool torn=jib<300;
                var apex=At(torn?67:-18,34*s,torn?356:456);
                Rod(At(106,45*s,229),apex,19,Yellow,Oxide);
                Rod(At(-137,50*s,229),apex,20,Oxide,Iron);
                if(!torn)Rod(At(jib-62,24*s,232),apex,5,Tar,Oxide);
                Rod(At(-221,24*s,231),apex,4,Tar,Iron);
                if(jib>500)Rod(At(246,24*s,230),apex,2.4,Rope);
                else Cable(apex,At(jib-46,24*s,230),torn?37:64,3);
                Rod(At(-239,29*s,262),At(jib-8,29*s,262),8,Yellow,Oxide);
                if(jib<600)
                {
                    var q=At(jib-8,29*s,262);
                    var snap=At(jib+38,35*s,193);
                    var dangling=At(jib+58,45*s,torn?62:133);
                    Rod(q,snap,10,Oxide,Iron);
                    Rod(snap,dangling,9,Flake,Tar);
                    Rod(At(jib-17,28*s,209),dangling+Up*37,6,Iron);
                    Piece(s>0?Oxide:Iron,q,snap,At(jib-23,28*s,213));
                    Rod(dangling,dangling-X*25-Up*19,6,Oxide,Tar);
                    Cable(dangling,At(jib-126,43*s,202),98,3.8);
                }
                Finish(5700);
                for(int i=-238;i+49<jib;i+=84)
                {
                    if((i+238)/84%5==1&&s==-1)
                    {
                        Rod(At(i,29*s,230),At(i+32,36*s,197),5,Iron);
                        continue;
                    }
                    Rod(At(i,29*s,230),At(i+40,29*s,262),5,Flake,Iron);
                    Rod(At(i+40,29*s,262),At(Math.Min(jib,i+80),29*s,230),5,Yellow,Oxide);
                }
                Rod(At(-78,118*s,-86),At(79,118*s,0),12,Oxide,Tar);
                Rod(At(79,118*s,-86),At(-78,118*s,0),12,Yellow,Iron);
                Rod(At(-123,133*s,65),At(122,133*s,65),3,Iron,Tar);
                for(int i=-120;i<=120;i+=60)Rod(At(i,129*s,32),At(i,133*s,65),2,Tar);
                Finish(2203);
            }
            if(jib<300)
            {
                Rod(At(67,-45,356),At(67,45,356),21,Oxide,Iron);
                Rod(At(67,0,356),At(181,21,403),13,Flake,Tar);
                Cable(At(181,21,403),At(199,55,272),24,2.4);
                Cable(At(-113,-53,228),At(-193,-35,7),17,4.2);
                Finish(3870);return;
            }
            Rod(At(-18,-45,456),At(-18,45,456),21,Yellow,Iron);
            Rod(At(-24,0,456),At(-24,0,477),7,Flake,Chalk);
            double payout=sign>0?51:-37;
            for(int j=-1;j<2;j+=2)Rod(At(454,j*18,202),At(454,6*j,payout),2.5,Tar);
            Rod(At(454,0,payout),At(454,0,payout-19),17,Flake,Tar);
            Rod(At(454,0,payout-17),At(444,0,payout-29),5,Tar);
            Rod(At(444,0,payout-29),At(462,0,payout-34),5,Iron);
            Rod(At(462,0,payout-34),At(469,0,payout-23),6,Tar);
            Finish(3480);
        }
        private void Gallery(double x,double y,double x2,double y2,double h,int broken)
        {
            foreach(double row in new[]{y,y2})
            {
                if(broken!=0)
                {
                    double cut=broken>0?x2:x;
                    V Edge(double dx,double dz)=>new(cut+dx*broken,row,h+dz);
                    var loose=Edge(Pick(18,38),Pick(-70,-22));
                    Rod(Edge(-10,68),Edge(44,55),11,Oxide,Tar);
                    Rod(Edge(44,55),loose,10,Iron,Tar);
                    Rod(Edge(-37,1),loose,8,Oxide,Iron);
                    Rod(loose,loose+new V(14,28,-27),6,Iron);
                    Cable(Edge(-85,0),loose,56,4);
                    Piece(0x9E5537,Edge(-18,1),Edge(7,22),loose);
                }
                Rod(new(x,row,h+68),new(x2,row,h+68),10,Iron,Tar);
                int n=(int)Math.Round((x2-x)/109);
                var a=new V(x,row,h);
                for(int i=1;i<=n*2;i++)
                {
                    var q=new V(x+(x2-x)*i/(2*n),row,h+68*(i%2));
                    Rod(a,q,7,i%2==0?Oxide:Flake,Tar);
                    a=q;
                }
            }
            Finish(3300);
        }
        private void Bollards(int x,int y,int x2,int y2)
        {
            // Alternating damaged edge piles. The wide approach cuts stay clear.
            for(int s=0;s<2;s++)
            for(int j=y+87;j<y2;j+=306)
            {
                var p=new V(s==0?x+12:x2-12,j,0);
                double height=Pick(18,39);
                var q=p+new V(Pick(-5,5),0,height);
                Rod(p,q,21,Tar,Iron);
                Rod(q-Y*16,q+Y*16,9,Oxide,Iron);
                Rod(p+Up*11,p+Up*17,23,Flake,Tar);
                if((j+s)%5<2)
                {
                    var end=p+new V(s==0?-72:73,106,0);
                    Rod(q,end,3,Rope);
                    Rod(end,end+Up*7,16,Tar);
                }
                Finish(1120);
            }
        }
        private void Lighthouse(V p)
        {
            for(int i=0;i<8;i++)
            {
                var a=Bearing(i*Math.PI/4);var b=Bearing((i+1)*Math.PI/4);
                Piece(i<4?Oxide:Flake,p+a*78,p+b*78,p+Up*51);
                Rod(p+a*82-Up*32,p+b*82-Up*32,3.8,Iron);
                Rod(p+a*82-Up*32,p+a*82-Up*62,4,Iron);
                if(i%2==0)Rod(p+a*56,p+a*56-Up*58,6,Tar);
            }
            Rod(p+Up*51,p+Up*102,5,Tar);
            Rod(p+Up*101,p+Up*109,9,0xFFE996,Flake);
            Finish(4500);
        }

        // A fractured cage surrounds the solid, stepped collision core.
        // Make the welds and bands part of the skin instead of overlapping
        // coplanar sheets, which can disappear when the view changes sides.
        private void OilTank(int x,int y,int r,int height)
        {
            var p=new V(x,y,height+.2);
            const int count=12;
            bool breached=(x&1)==0;
            V At(int i)=>p+Bearing(i*Math.Tau/count)*(r*1.14);
            for(int i=0;i<count;i++)
            {
                var f=At(i);var g=At(i+1);
                var high=p+Up*(breached?4:26);
                bool tear=breached&&(i<3||i==11);
                int wall=i<4?0xAB6A48:i<9?0x694035:0x8B5037;
                if((x+i)%3==0)wall=i<4?0x924228:0x6E362C;
                Piece(tear?Tar:i<5?0xAF653C:0x834234,f,g,high);
                void Ring(double a,double b,int c)=>
                    Piece(c,f-Up*a,g-Up*a,g-Up*b,f-Up*b);
                Ring(0,8,Iron);Ring(8,33,wall);Ring(33,39,i%3==0?Oxide:0xD5A476);
                Ring(39,56,0x793329);Ring(56,height-17,wall);Ring(height-17,height,0x542B25);
                if(tear)
                {
                    var q=f+Up*Pick(18,66)+(f-p)*Pick(.07,.33);
                    var fold=q+(g-f)*Pick(.29,.83)-Up*Pick(6,23);
                    Piece(i%2==0?Oxide:Iron,f,g,fold,q);
                    Piece(0x743125,g,fold,fold+(g-p)*.08-Up*17);
                    Rod(f,q,5,Iron,Tar);
                    Rod(q,fold,3,Flake,Iron);
                }
            }
            Finish(3990);
            for(int i=0;i<count;i++)
            {
                var f=At(i);var g=At(i+1);
                var q=f+(f-p)*.014;var end=g+(g-p)*.014;
                var w=end-q;
                Rod(f,g,6,Iron,Tar);
                if(!breached||i is >2 and <11)
                {
                    Rod(f+Up*31,g+Up*31,2,Iron);
                    Rod(f,f+Up*31,3,Iron);
                }
                else Rod(f,f+(f-p)*.27+Up*Pick(-16,29),4,Oxide,Iron);
                Rod(q,q-Up*height,6,Oxide,Iron);
                var tip=q-Up*Pick(33,height-3)+w*Pick(.08,.33);
                Piece(0x623128,q,end-w*Pick(.31,.77),tip+w*.09+Up*16,tip);
                if(i%3!=2)Piece(0xA94C29,q+w*.37,end-w*.27,tip+w*.29+Up*18);
                if(i%2==0)
                {
                    var a=q-Up*(height-14);
                    Piece(0x793123,a,a-Up*7+w*.81,a+w*.68+Up*Pick(19,46),a+w*.36+Up*21);
                    Rod(a+w*.67,a+w*.42+Up*27,3,Iron,Tar);
                }
            }
            var vent=p+Up*(breached?18:67)+X*(breached?80:0);
            Rod(p,vent,14,Tar,Iron);
            Rod(vent,vent+X*35-Up*(breached?47:0),12,Oxide,Iron);
            Finish(2470);
        }

        private void Freighter(int[] a)
        {
            double x=a[0],y=a[1],x2=a[2],y2=a[3],h=a[4];
            V bow=new(x-139,(y+y2)*.5,h+23);
            foreach(double side in new[]{y-1,y2+1})
            {
                V q=new(x,side,h),p=new(x,side,4);
                V stem=bow+new V(48,0,-103);
                Piece(side>y?0x733930:0x502F2B,p,q,bow,stem);
                Piece(0xCD6738,p,stem,stem+Up*9,p+Up*11);
                Rod(q,bow,6,Iron,Tar);
                var edge=bow+(q-bow)*.38;
                Rod(edge,edge-Up*29,10,Oxide,Iron);
                var fairlead=edge-Up*29;
                Cable(fairlead,new(x-164,side+Pick(-68,68),1),21,4);
                Rod(new(x,side,h+25),new(1774,side,h+25),3.7,Iron);
                for(double i=x;i<1759;i+=72)Rod(new(i,side,h),new(i,side,h+25),3,Tar);
                Finish(2370);
                Rod(new(x2+1,side,h),new(x2-22,side,3),11,Iron,Tar);
                Cable(new(1896,1358,349),new(1758,side,h+27),22);
                Cable(new(1896,1358,325),new(x2,side,h+18),13);
                Finish(2520);
            }
            Rod(bow,bow+Up*100,7,Oxide,Iron);
            Rod(bow+Up*98,bow+Up*108,9,Chalk,Flake);
            Cable(bow+Up*97,new(1755,1348,268),41,2.4);
            Finish(2880);
        }

        private void Hull(V stern,V direction,double length,double radius,double deck,bool bridge)
        {
            V side=new(-direction.Y,direction.X,0);
            V At(double a,double b,double z)=>stern+direction*a+side*b+Up*z;
            var bow=At(length+26,0,deck+61);
            var toe=At(length-40,0,1);
            foreach(int s in new[]{-1,1})
            {
                var rim=At(length-129,s*(radius+2),deck+.1);
                var low=At(length-129,s*(radius+2),0);
                var prow=At(length-58,s*(radius-16),deck+29);
                var waterline=At(length-78,s*(radius-32),5);
                Piece(s>0?0x88422D:0x643428,rim,prow,waterline,low);
                Piece(s>0?0xB95531:0x7C3928,prow,bow,toe,waterline);
                Piece(0xD07946,rim,prow,bow,At(length-129,0,deck+.5));
                Rod(rim,prow,8,Oxide,Tar);Rod(prow,bow,8,Oxide,Tar);
                Rod(bow,toe,8,Iron,Oxide);
                if(bridge)
                {
                    var peak=At(57,0,deck+245);
                    Rod(peak-side*55,peak+side*55,6,Tar,Oxide);
                    Cable(peak,At(284,s*radius,deck+8),27);
                    Cable(peak,At(1,s*radius,deck+11),13);
                }
                else
                {
                    // Bent exposed ribs on the unsealed end of the broken ship.
                    for(int i=1;i<6;i++)
                    {
                        var root=At(i*31,s*radius,deck*.35);
                        var bend=At(i*31-3,s*(radius+11),deck+Pick(9,43));
                        Rod(root,bend,10,Iron,Tar);
                        Rod(bend,bend-side*(s*Pick(31,83))+Up*Pick(-16,37),9,Oxide,Iron);
                    }
                }
                Finish(3760);
                for(int i=1;i<length-141;i+=73)
                {
                    var post=At(i,(radius+3)*s,deck);
                    var top=post+Up*Pick(17,35);
                    Rod(post,top,4,Oxide,Tar);
                    if(i%4!=3)Rod(top,top+direction*70,3.8,Iron);
                    Rod(post-Up*14,post-Up*deck,6,Oxide,Iron);
                }
                var hawse=At(length-62,s*(radius-15),deck-6);
                Cable(hawse,At(length+66,s*(radius+38),1),18,4);
                // Faded corrosion below the torn deck, above the painted hull.
                for(int j=0;j<4;j++)
                {
                    var a=At(Pick(12,length-204),s*(radius+1),deck-.7);
                    Piece(0x59322B,a,a+direction*Pick(8,41),a+direction*4-Up*Pick(27,deck*.74));
                }
                Finish(1820);
            }
            var mast=bow+Up*(bridge?86:39)-direction*(bridge?31:61);
            Rod(bow,mast,7,Iron,Oxide);
            if(bridge)Cable(mast,At(57,0,deck+244),62,2.2);
            else
            {
                var corner=At(58,0,deck);
                Rod(corner,corner+Up*52+side*108,14,Oxide,Tar);
                Rod(corner+side*52,corner-side*57,12,Iron);
                Cable(corner+side*109+Up*50,At(220,radius,deck+21),47,2.6);
            }
            Finish(2240);
        }
        private void Hangar(int x,int y,int w,int d,int h,int roof)
        {
            V At(double a,double b,double z)=>new(x+a,y+b,z);
            var p=At(0,d*.5,h+109);
            foreach(int s in new[]{-1,1})
            {
                double edge=s<0?-13:d+13;
                var eave=At(-8,edge,h+14);
                var end=p+X*(roof+17);
                var tear=At(roof,edge,h+14);
                Piece(s<0?0x643D38:0xBB6D3F,eave,p,end,tear);
                Rod(eave,p,9,Iron,Tar);
                if(s<0)Rod(p,p+X*(w*.73),13,Oxide,Tar);
                Rod(At(w-24,edge,h+13),p+X*(w-24),10,Iron,Tar);
                if(s>0)
                {
                    Rod(p+X*(w-24),p+X*(w*.73),9,Iron);
                    Rod(p+X*(w-24),p+X*(w-24)-Up*88,7,Iron,Tar);
                }
                Finish(4620);
                for(int i=0;i<roof;i+=47)
                {
                    Rod(eave+X*i,p+X*i,4,Oxide,Iron);
                    if(i%3==0)
                        Piece(s<0?0x492F30:0x914932,eave+X*(i+3),eave+X*(i+11),
                            p+X*(i+11),p+X*(i+3));
                }
                for(int i=1;i<9;i++)
                {
                    double fraction=i/10.0;
                    var a=tear+(end-tear)*fraction;
                    var b=tear+(end-tear)*(fraction+.08);
                    var fall=X*Pick(22,99)-Up*Pick(8,54);
                    Piece(i%3==0?Oxide:Iron,a,b,b+fall*.85,a+fall);
                }
                Finish(1970);
                for(int j=1;j<=6;j++)
                {
                    V q=At(w-24,edge+(d*.5-edge)*j/7,h+16);
                    Rod(q,q+Up*(j*12),5,Oxide,Tar);
                }
                var right=At(w-55,s<0?12:d-12,h);
                Cable(right,At(roof-15,s<0?12:d-12,h),41);
                for(int j=0;j<6;j++)
                {
                    var edgeOfWall=At(s<0?w/3:w/2,s<0?15:d-15,h-12-j*21);
                    var bent=edgeOfWall+X*Pick(13,36)-Up*Pick(0,20);
                    Rod(edgeOfWall,bent,4,Iron,Tar);
                    Piece(j%2==0?0x7D5745:0x584241,edgeOfWall-Y*15,edgeOfWall+Y*15,
                        bent-Up*9,edgeOfWall-Y*15-Up*Pick(14,32));
                }
                Finish(1330);
            }
        }

        private void BeachDebris()
        {
            // Split piles, stranded nets, corroded metal ribs and driftwood
            // mark the former waterline. Leave the actual posts clear of flags.
            foreach(var at in new V[]{new(-3640,2430,0),new(-1018,3148,0),new(1040,1680,0),
                new(1844,2584,0),new(2824,1350,0),new(3723,3185,0),new(4467,3344,0),
                new(5105,3310,0),new(5803,3136,0),new(-1850,2609,0),new(321,3907,0)})
            {
                V? previous=null;
                for(int i=0;i<4;i++)
                {
                    var q=at+X*(i*67)+Y*Pick(-37,37);
                    if(!scene.TryGroundAt(q+Up*64,out var ground)||ground.Z>103)continue;
                    q=ground-Up*64;
                    var tip=q+X*Pick(-20,17)+Up*Pick(23,82);
                    Rod(q-Up*7,tip,13,0x855034,Iron);
                    Rod(tip-Up*9,tip-Up*5,15,0xC48A56,Oxide);
                    if(previous is {} p)Cable(p,tip,Pick(13,36),2.6);
                    previous=tip;
                    for(int j=0;j<3;j++)
                    {
                        var end=q+X*Pick(-32,33)+Y*Pick(-22,31);
                        var top=end+Up*Pick(4,17);
                        Piece(j==0?Oxide:0xB78252,end-X*22,end+Y*14,top);
                        Piece(0x7B5142,end+Y*14,end+X*13,top);
                    }
                }
                Finish(1340);
            }
        }
    }
}
