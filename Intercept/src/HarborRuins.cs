namespace CadDustLab;

public sealed partial class Scene
{
    private sealed partial class ScenerySet
    {
        // Debris lies below a single step. Leave head-height cover and solid
        // barriers to the physics brushes, including the torn portal above.
        private void Splinters(V center,V along,int count)
        {
            var outwards=Up.Cross(along);
            for(int i=0;i<count;i++)
            {
                var a=center+along*Pick(-65,67)+outwards*Pick(-25,29);
                if(!scene.TryGroundAt(a+Up*64,out var floor)||floor.Z>73)continue;
                a=floor-Up*64.5;
                var u=Bearing(Pick(-1,1)*.84+Math.Atan2(along.Y,along.X));
                var v=Up.Cross(u);
                double l=Pick(10,44),w=Pick(5,14),h=Pick(4,17);
                var b=a+u*l+v*w;
                var c=a-u*l*.83+v*w;
                var d=a-u*l-v*w*.6;
                var e=a+u*l*.71-v*w;
                var edge=b+Up*h-u*3;
                var tip=c+Up*(h*.62)+u*5;
                Piece(i%3==0?0xBF9368:0x8D523A,d,e,edge,tip);
                Piece(i%3==0?0x89654A:Iron,e,b,edge);
                Piece(i%3==0?0x6E5545:Tar,d,c,tip);
                Piece(0x653F34,b,c,tip,edge);
                if(i%4==0)
                {
                    Rod(edge,tip,4,Oxide,Iron);
                    Rod(tip,tip-u*29+v*7-Up*4,3,Iron,Tar);
                }
            }
            Finish(1230);
        }

        private void Customs(int x,int a,int width,int b,int height)
        {
            V Face(double u,double v,double z)=>new(x+u,v,z);
            var beam=Face(30,a,153);
            var opposite=Face(31,b,153);
            Rod(beam+Up*17,opposite+Up*17,6,Tar);
            Rod(beam-X*13-Up*12,opposite-X*13-Up*12,5,Flake);
            // The inland half has fallen inwards. Sheared stretchers above
            // the two openings leave a head-height sight line all the way through.
            for(int i=0;i<5;i++)
            {
                var q=Face(21+i*(width-41)/4.0,a-3,height+4);
                var bend=q+Y*Pick(37,71)-Up*Pick(9,42);
                Rod(q,bend,10,Oxide,Iron);
                Rod(bend,bend+Y*Pick(6,42)-Up*Pick(12,30),7,Iron,Tar);
            }
            Cable(beam+Up*39,opposite-X*8,43,3.8);
            var west=Face(width-23,a,height-22);
            var east=Face(width-25,b,height-67);
            Cable(west,east,37,2.4);
            Rod(east,east-Y*31+Up*68,13,Iron,Oxide);
            Finish(3260);
            for(int s=0;s<2;s++)
            {
                int sign=s==0?1:-1;
                double z=s==0?height+10:height-50;
                double edge=s==0?a+11:b-6;
                for(int j=0;j<12;j++)
                {
                    var q=Face(width*j/12.0,edge,z);
                    var t=q+X*(width/12.0);
                    var point=q+X*Pick(2,31)+Y*(sign*Pick(10,55))-Up*Pick(11,56);
                    Piece(j%3==1?0x995436:0x684139,q,t,point);
                    Piece(0x513338,point,q,q-Up*8);
                    if(j%2==0)Rod(q-Up*6,point+Y*(sign*13),3.7,Tar);
                    var at=Face(Pick(-65,width+65),edge+sign*Pick(22,76),1);
                    var top=at+Up*Pick(4,17);
                    Piece(0x966B53,at-X*23,at+Y*10,top);
                    Piece(0x684843,at+Y*10,at+X*18,top);
                    Piece(0xBC8A61,at+X*18,at-Y*13,top);
                }
            }
            Finish(1720);
        }

        // A stranded inshore tug, with its mast snapped and nets hanging
        // down the bow. Short dark blue hull distinct from the ore carriers.
        private void Tug(V stern)
        {
            V At(double a,double b,double z)=>stern+X*a+Y*b+Up*z;
            var bow=At(435,0,103);
            var top=At(103,-46,260);
            var winch=At(68,-21,115);
            foreach(int s in new[]{-1,1})
            {
                var aft=At(-12,s*63,78);
                var breakAt=At(296,s*64,79);
                var tip=At(352,s*53,91);
                var edge=At(341,s*52,0);
                var toe=At(385,0,0);
                Piece(s<0?0x295662:0x487B7C,breakAt,tip,edge,At(286,s*58,0));
                Piece(s<0?0x356671:0x55908E,tip,bow,toe,edge);
                Piece(0xAB6B43,breakAt,tip,bow,At(293,0,74));
                Piece(0x30515A,At(2,s*58,56),aft,breakAt,At(292,s*58,58));
                Rod(aft,breakAt,7,Chalk,Iron);
                Rod(breakAt,tip,7,Chalk,Iron);
                Rod(tip,bow,6,Chalk,Iron);
                Cable(top,At(8,55*s,80),12);
                Cable(top,At(169,30*s,153),14);
                Cable(bow,At(247,s*40,151),19);
                Finish(3190);
                for(int i=0;i<6;i++)
                {
                    var p=At(5+51*i,61*s,78);
                    Rod(p,p+Up*24,3,Tar,Oxide);
                    if(i!=1)Rod(p+Up*23,p+Up*23+X*51,2.9,Tar);
                }
                for(int i=0;i<3;i++)
                {
                    var p=At(63+i*92,s*66,53);
                    Cable(p+Up*25,p+X*12+Up*23,18,3);
                    for(int j=0;j<8;j++)
                    {
                        V Tire(int k)=>p+X*(Math.Sin(Math.PI*k/4)*13)+Up*(Math.Cos(Math.PI*k/4)*13-8);
                        Rod(Tire(j),Tire(j+1),8,Tar,Black);
                    }
                }
                Finish(1490);
            }
            Rod(At(302,0,74),bow,8,Oxide,Iron);
            Rod(At(388,0,1),bow,7,Iron,Black);
            Rod(At(126,-26,64),top,10,Oxide,Tar);
            Rod(top-Y*54-Up*18,top+Y*54-Up*15,5,Iron);
            Rod(At(64,-22,65),winch,17,Iron);
            Rod(winch,top-X*72-Up*73,10,Yellow,Iron);
            Cable(top,top-X*72-Up*72,18);
            Cable(top-X*72-Up*72,At(-34,-75,2),18,4);
            Rod(At(260,0,151),At(260,0,185),14,Black);
            Rod(At(12,0,71),At(-25,-22,115),9,Iron);
            Finish(3260);
            for(int j=0;j<8;j++)
            {
                var p=At(279+7*j,-65,74);
                Cable(p,p+X*25-Y*42-Up*72,Pick(9,22),1.8);
                if(j%2==0)Rod(p,p+X*29-Y*35-Up*64,2.6,0xC0854F);
            }
            Finish(1390);
        }
    }
}
