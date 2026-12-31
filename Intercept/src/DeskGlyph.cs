namespace CadDustLab;

// Draw simple filled strokes. The nanoCAD and desktop font sets differ.
internal enum DeskGlyph { Attack, Defend, Cancel, Kit, Pilot, Ping, Queue, Pod, Plant, Budget, Timer, Locked, Ready, Back, Team, Infantry, Roster, Hand, Auto, Gear, Focus, Orbit }

internal static partial class CommandScreen
{
    internal static void Glyph(List<ScreenPolygon> list,DeskGlyph id,double x,double y,int color,double size=12)
    {
        double k=size/12;
        V At(double a,double b)=>new(x+a*k,y+b*k,0);
        void R(double a,double b,double w,double h)=>PortHud.Box(list,x+a*k,y+b*k,w*k,h*k,color);
        void L(double a,double b,double d,double e,double w=3)
        {
            V u=At(a,b),v=At(d,e);
            var n=new V(b-e,d-a,0).Unit*(w*k*.5);
            list.Add(new(new[]{u+n,u-n,v-n,v+n},color));
        }
        void Arc(int radius,int count=12)
        {
            for(int i=0;i<count;i++)
            {
                double a=(i-.5)*Math.Tau/count,b=(i+.5)*Math.Tau/count;
                L(Math.Cos(a)*radius,Math.Sin(a)*radius,Math.Cos(b)*radius,Math.Sin(b)*radius);
            }
        }
        switch(id)
        {
            case DeskGlyph.Attack:
                for(int j=-7;j<=3;j+=10){L(-11,j,1,j+8,4);L(-1,j+8,11,j,4);}
                break;
            case DeskGlyph.Defend:
                L(-10,8,0,11);L(0,11,10,8);L(-9,9,-9,-3);L(9,9,9,-3);
                L(-10,-2,1,-11);L(-1,-11,10,-2);R(-1.5,-5,3,11);break;
            case DeskGlyph.Cancel:
                L(-9,-9,9,9,4);L(-9,9,9,-9,4);break;
            case DeskGlyph.Kit:
                R(-11,-9,22,6);R(-11,0,22,6);R(-6,6,3,5);R(3,6,3,5);R(-4,9,8,2);R(-2,-5,4,6);break;
            case DeskGlyph.Pilot:
                Arc(10);L(-10,3,0,-1);L(10,3,0,-1);R(-2,-10,4,11);break;
            case DeskGlyph.Ping:
                L(-9,0,0,11);L(0,11,9,0);L(-9,0,0,-11);L(0,-11,9,0);R(-2,-2,4,4);break;
            case DeskGlyph.Queue:
                R(-12,7,23,3);R(-12,0,13,3);R(-12,-7,11,3);R(2,-7,12,3);R(6,-11,4,12);break;
            case DeskGlyph.Pod:
                L(-10,3,-4,10);L(-5,10,5,10);L(4,10,10,3);R(-11,1,22,3);
                L(-9,2,-3,-5,2);L(9,2,3,-5,2);R(-5,-11,10,7);break;
            case DeskGlyph.Plant:
                R(-12,-10,24,4);R(-12,-7,4,17);R(-5,-8,3,12);R(2,-8,3,12);R(9,-8,3,12);
                L(-11,-1,-3,4);L(-3,-1,4,4);L(4,-1,11,4);break;
            case DeskGlyph.Budget:
                R(-11,-11,22,3);R(-10,-5,5,9);R(-2,-5,5,15);R(6,-5,5,11);break;
            case DeskGlyph.Timer:
                Arc(10);R(-1,0,3,7);L(-.5,1,5,-4,3);break;
            case DeskGlyph.Locked:
                R(-10,-10,20,12);R(-7,1,3,9);R(4,1,3,9);R(-5,8,10,3);break;
            case DeskGlyph.Ready:
                L(-10,0,-3,-7,4);L(-5,-7,11,8,4);break;
            case DeskGlyph.Back:
                R(-9,-2,20,4);L(-10,-1,-1,9,4);L(-10,1,-1,-9,4);break;
            case DeskGlyph.Team:
                R(-4,3,8,8);R(-6,-9,12,9);R(-13,2,6,6);R(-14,-8,6,8);R(7,2,6,6);R(8,-8,6,8);break;
            case DeskGlyph.Infantry:
                MapIcons.Infantry(list,new V(x,y,0),size,color);break;
            case DeskGlyph.Roster:
                for(int j=-8;j<=6;j+=7){R(-11,j,4,4);R(-3,j,14,4);}break;
            case DeskGlyph.Hand:
                R(-7,-7,17,11);R(-7,4,3,6);R(-2,4,3,9);R(3,4,3,7);R(8,3,2,4);R(-4,-11,12,3);
                L(-12,2,-5,-6,4);break;
            case DeskGlyph.Auto:
                R(-10,6,19,3);R(-10,-9,19,3);L(4,12,10,7);L(10,9,4,2);L(-4,-12,-10,-7);L(-10,-9,-4,-2);break;
            case DeskGlyph.Gear:
                R(-3,-9,6,18);R(-9,-3,18,6);L(-9,-7,-5,-12);L(9,-7,5,-12);L(-9,7,-5,12);L(9,7,5,12);break;
            case DeskGlyph.Orbit:
                for(int i=0;i<15;i++)
                {
                    double a=i*Math.PI/9,b=(i+1)*Math.PI/9;
                    L(13*Math.Cos(a),7*Math.Sin(a),13*Math.Cos(b),7*Math.Sin(b),2.6);
                }
                L(1,-12,8,-6,2.4);L(8,-7,1,-1,2.4);break;
            case DeskGlyph.Focus:
                for(int j=-1;j<2;j+=2){R(j*10-1.5,-5,3,10);R(-5,j*10-1.5,10,3);}R(-2,-2,4,4);break;
        }
    }
}
