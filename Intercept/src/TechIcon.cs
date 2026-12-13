namespace CadDustLab;
internal static partial class CommandScreen
{
    // One emblem for each branch. The three bars show the tier independently of colour.
    private static void TechIcon(List<ScreenPolygon> shapes,V p,int node,int color)
    {
        double x=p.X+40,y=p.Y+43;
        void Bar(int dx,int dy,int w,int h,int c)=>PortHud.Box(shapes,x+dx,y+dy,w,h,c);
        void Shape(int c,params int[] pts)
        {
            var v=new V[pts.Length/2];
            for(int j=0;j<v.Length;j++)v[j]=new(x+pts[2*j],y+pts[2*j+1],0);
            shapes.Add(new(v,c));
        }
        Bar(-26,-28,52,55,bg);
        switch(node/3)
        {
            case 0:
                Shape(color,-16,13,0,18,16,13,14,-4,0,-18,-14,-4);
                Shape(bg,0,12,10,9,9,-2,0,-11);break;
            case 1:
                Shape(color,-17,9,0,17,17,9,0,1);
                Shape(color,-17,5,-2,-2,-2,-18,-17,-10);
                Shape(color,2,-2,17,5,17,-10,2,-18);break;
            case 2:
                Bar(-18,-12,9,24,color);Bar(9,-12,9,24,color);Bar(-6,-9,12,18,color);Bar(-2,9,4,10,color);
                for(int j=-7;j<=7;j+=7){Bar(-18,j,6,2,bg);Bar(12,j,6,2,bg);}break;
            case 3:
                Bar(-13,-12,26,4,color);Bar(-2,-8,4,23,color);
                Shape(color,0,14,16,14,16,2,0,2);Bar(14,6,5,5,bg);break;
            case 4:
                Shape(color,-15,-2,3,19,10,19,1,3);
                Shape(color,-2,-2,1,3,15,3,-7,-19);Bar(-7,-2,16,5,color);break;
            case 5:Bar(-16,-5,32,10,color);Bar(-5,-16,10,32,color);break;
            default:
                Bar(-13,4,12,11,color);Shape(color,-19,-12,-15,0,1,0,5,-12);
                Bar(7,-3,13,4,color);Bar(12,-8,4,14,color);break;
        }
        for(int t=0;t<3;t++)Bar(-20+t*14,-24,11,4,t<=node%3?color:raised);
    }
}
