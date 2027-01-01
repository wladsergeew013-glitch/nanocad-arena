namespace CadDustLab;

internal static partial class CommandScreen
{
    // One silhouette per study. Keep tier/name/price readable independently
    // of colour and avoid building detailed vehicle meshes in the list.
    internal static void StudyBadge(List<ScreenPolygon> list,int id,V p,int color,int paper)
    {
        const int recess=0x10212F;
        void Box(double x,double y,double w,double h,int c)=>PortHud.Box(list,p.X+x,p.Y+y,w,h,c);
        void Facet(int c,params int[] xy)
        {
            var a=new V[xy.Length/2];
            for(int j=0;j<a.Length;j++)a[j]=p+new V(xy[j*2],xy[j*2+1],0);
            list.Add(new(a,c));
        }
        void Bolt()=>Facet(paper,-3,14,9,14,2,3,10,3,-7,-15,-2,-3,-9,-3);
        void Cog(double x,double y,int d,int c)
        {
            var a=new V[8];
            for(int j=0;j<a.Length;j++)a[j]=p+new V(x+d*Math.Cos(j*Math.PI/4),y+d*Math.Sin(j*Math.PI/4),0);
            list.Add(new(a,c));
        }
        void Plus(int x,int y,int c){Box(x-6,y-2,12,4,c);Box(x-2,y-6,4,12,c);}
        void Wing(int s,int c)=>Facet(c,s*4,2,s*21,-8,s*21,-12,s*4,-7);
        switch(id)
        {
            case 0:case 1:case 2:
                Facet(color,-15,13,0,18,15,13,13,-5,0,-18,-13,-5);
                Facet(recess,-11,10,0,14,11,10,10,-3,0,-13,-10,-3);
                if(id==0)Facet(paper,-8,8,0,11,0,-9,-8,-2);
                if(id==1){Facet(paper,0,10,7,4,0,-2,-7,4);Facet(color,0,-5,6,0,0,-10,-6,0);}
                if(id==2)
                {
                    Box(-7,-3,14,7,paper);for(int k=-1;k<=1;k++)Box(5*k-2,4,4,4,paper);
                    Box(-2,-3,4,5,recess);Box(-1,-9,2,4,color);
                }
                break;
            case 3:
                Facet(color,-17,9,0,17,17,9,0,1);
                Facet(paper,-17,6,-2,-2,-2,-17,-17,-9);
                Facet(color,2,-2,17,6,17,-9,2,-17);
                Facet(recess,-10,13,-6,15,10,6,6,4);
                break;
            case 4:case 5:
                Box(-13,-1,22,7,color);Box(8,1,13,3,paper);
                Facet(paper,-19,5,-12,5,-10,1,-19,-5);
                Facet(color,-8,0,-4,0,-5,-9,-10,-9);
                Facet(paper,1,0,6,1,10,-9,4,-10);
                if(id==5){Box(-7,8,14,4,paper);Box(-9,7,4,6,color);Box(6,7,4,6,color);Box(12,1,9,3,color);}
                else {Box(-7,6,5,3,paper);Box(6,6,3,3,paper);Box(20,0,2,5,color);}
                break;
            case 6:
                Box(-15,-13,28,26,color);Box(-12,-10,22,20,recess);Box(13,-6,4,12,color);Bolt();
                break;
            case 7:
                Facet(paper,-19,1,15,1,19,-6,15,-11,-15,-11,-20,-6);
                Box(-15,-8,29,6,recess);for(int k=-1;k<=1;k++)Cog(k*9,-5,2,color);
                Facet(color,-13,3,-8,11,4,11,10,3);Box(7,6,14,3,paper);Box(18,5,4,5,color);break;
            case 8:
                Facet(paper,0,19,4,10,3,-12,0,-16,-3,-12,-4,10);
                for(int s=-1;s<=1;s+=2){Wing(s,color);Box(12*s-2,-9,4,11,paper);}
                Facet(color,0,-8,-9,-16,-9,-18,0,-15,9,-18,9,-16);break;
            case 9:
                Facet(color,-15,-15,-5,-2,5,-2,15,-15);Box(-4,-5,8,14,paper);
                Box(-11,5,22,8,color);Box(9,8,12,3,paper);Box(-7,7,7,3,recess);break;
            case 10:
                Facet(color,-19,-6,-16,5,-8,13,0,15,8,13,16,5,19,-6);
                Facet(recess,-15,-6,-13,4,-6,10,0,11,6,10,13,4,15,-6);
                Facet(paper,0,7,3,0,10,-4,10,-7,2,-5,0,-12,-2,-5,-10,-7,-10,-4,-3,0);Box(-16,-15,32,3,color);break;
            case 11:
                for(int j=-1;j<=1;j++)
                {
                    int x=j*11,y=j==0?4:-2;
                    Facet(color,x-3,y-9,x-3,y+8,x,y+14,x+3,y+8,x+3,y-9);
                    Box(x-2,y-14,4,4,paper);
                }
                break;
            case 12:
                Cog(0,0,17,color);Cog(0,0,13,recess);Bolt();break;
            case 13:
                Resources.Icon(list,Resources.Science,p.X,p.Y,16,color);Cog(13,11,3,paper);Cog(9,17,2,color);break;
            case 14:
                Facet(color,-12,-14,-2,14,2,14,12,-14,8,-14,0,7,-8,-14);
                Box(-16,5,32,3,paper);Box(-13,-3,26,3,paper);
                for(int s=-1;s<=1;s+=2)Box(15*s-1,1,2,5,color);break;
            case 15:
                Box(-17,-12,34,21,color);Box(-8,9,16,5,paper);Box(-5,9,10,3,recess);Plus(0,-1,recess);break;
            case 16:
                Facet(paper,-16,-10,5,11,10,6,-11,-15);Cog(9,8,8,color);
                Facet(recess,6,11,14,19,19,14,12,7);Cog(-12,-10,5,color);Cog(-12,-10,2,recess);break;
            case 17:
                Facet(paper,-18,4,0,17,18,4,18,0,0,12,-18,0);
                Box(-13,-13,26,14,color);Plus(0,-5,recess);break;
            case 18:
                Cog(-6,7,7,paper);Facet(color,-19,-12,-16,-4,-10,-1,-2,-1,4,-4,7,-12);
                Plus(12,3,paper);break;
            case 19:case 20:
                for(int k=-1;k<=1;k++)
                {
                    int x=9*k;
                    Facet(k==0?paper:color,x-3,-7,x-3,6,x,12,x+3,6,x+3,-7);
                    Box(x-3,-11,6,2,paper);
                }
                if(id==20){Box(-17,13,34,2,color);Box(-17,-15,34,2,color);}
                break;
            case Tech.Autopilot:
                for(int j=-1;j<=1;j++)for(int s=-1;s<=1;s+=2)
                {Box(s*14-3,j*7-1,6,2,color);Box(j*7-1,s*14-3,2,6,color);}
                Box(-12,-12,24,24,paper);Box(-9,-9,18,18,recess);Cog(0,0,6,color);break;
            case Tech.ContactFuse:
                Cog(-2,-4,12,color);Box(-6,7,9,5,paper);Box(-5,12,15,3,paper);
                Box(8,7,3,6,paper);Box(-4,-12,3,16,recess);Box(-10,-5,16,3,recess);
                break;
            case Tech.Guidance:
                for(int s=-1;s<=1;s+=2)for(int j=-1;j<=1;j+=2)
                {
                    Box(s<0?-15:6,j<0?-15:12,9,3,color);
                    Box(s<0?-15:12,j<0?-15:6,3,9,color);
                }
                Cog(0,0,9,paper);Cog(0,0,6,recess);Cog(0,0,3,color);break;
            case Tech.FactoryReserve:
                Facet(color,-17,-14,-17,14,-11,14,-11,3,0,9,0,3,12,9,12,2,17,2,17,-14);
                Box(-11,-9,9,7,recess);Plus(9,-5,paper);break;
            default:
                Resources.Icon(list,Resources.Cash,p.X,p.Y+3,16,color);
                Box(-13,-15,11,3,paper);if(id==Tech.InfluenceII)Box(2,-15,11,3,paper);break;
        }
    }
}
