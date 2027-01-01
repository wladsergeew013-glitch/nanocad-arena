namespace CadDustLab;

internal sealed partial class WeaponMesh
{
    // Common latches, irons and rails. Distances are local to the same breech
    // and trigger, even for weapons with the magazine behind the grip.
    private void Butt(double end,bool open=false,double rise=0,int tone=Iron)
    {
        if(open)
        {
            Strut(P(1.42,.51+rise),P(end,.75),X,.75,.53,tone,mount:Stock.Shoulder);
            Strut(P(1.42,-3.09+rise),P(end,-.84),X,.69,.46,Alloy,mount:Stock.Shoulder);
        }
        else
        {
            Strut(P(1.37,-1.28+rise),P(end+.3,0),X,1.58,2.52,tone,.72,mount:Stock.Shoulder,sides:8);
            Shell(2.15,end-.35,1.04+rise,1.51,.59,Seal,level:1,mount:Stock.Shoulder);
        }
        Strut(P(1.2,-4+rise),P(1.2,1.51+rise),X,1.75,.79,Black,.95,mount:Stock.Shoulder,sides:8);
        Strut(P(1.82,-3.2+rise),P(1.82,.81+rise),X,1.81,.27,Plate,.88,1,Stock.Shoulder);
    }
    private void BoxMag(double y,double length,double slant,int skin=Iron,double breadth=2)
    {
        V A(double t)=>P(y+t*slant,-1-length*t);
        int first=pieces.Count;
        FeedPoint=A(1.11);FeedWidth=1.77;
        Strut(A(0),A(.97),X,1.26,breadth,skin,.96,sides:8);
        Strut(A(.91),A(1.04),X,1.44,breadth+.2,Seal);
        Strut(A(.86),A(.92),X,1.34,breadth+.09,trim,level:1);
        for(int s=-1;s<=1;s+=2)
        {
            Strut(A(.19)+X*(1.24*s),A(.74)+X*(1.21*s),X,.1,breadth*.62,Seal,level:1);
            Strut(A(.27)+X*(1.35*s),A(.54)+X*(1.32*s),X,.07,.29,Brass,level:2);
        }
        MagazineParts(first,A(0));
    }
    private void Rib(double a,double b,double h,double width,int count,int tone=Alloy)
    {
        Box(a,b,h,width,.29,Seal,level:1);
        double length=(b-a)/count;
        for(int j=0;j<count;j++)
            Shell(a+(j+.07)*length,a+(j+.64)*length,h+.34,width+.16,.23,tone,level:2);
    }
    private void Muzzle(double at,double end,double r,bool port=false)
    {
        Tube(at,end,r,Seal);
        Tube(at+.15,at+.51,r+.13,Alloy,level:1);
        if(port)
        {
            double length=end-at-.66;
            for(int j=0;j<3;j++)
            {
                double d=at+.42+j*length/3;
                Tube(d,d+length*.16,r*1.28,Iron,level:1);
                Box(d,d+length*.145,r*1.19,r*.56,.21,Alloy,level:2);
            }
        }
        Tube(end-.56,end,r*1.1,Alloy,level:1);
        Tube(end,end+.08,r*.69,Black,level:1);
    }
    private void Post(double at,double high,int tone=Brass)
    {
        FrontPost=at;
        Shell(at-.72,at+.68,high*.54,.64,high*.46,Seal,tip:.68,level:1);
        Box(at-.35,at+.11,high-.35,.29,.075,tone,level:1);
    }
    private void Catch(double at,double h,int side,double offset,double radius=.74)
    {
        Disc(at,h,offset*side,side*1.6,radius*.6,Plate,drive:Mechanism.Bolt);
        Disc(at,h,(offset+1.5)*side,side*1.1,radius,Seal,drive:Mechanism.Bolt);
        Disc(at,h,(offset+2.6)*side,side*.11,radius*.61,Brass,level:2,drive:Mechanism.Bolt);
    }
    private void Window(double from,double to,double h,double x,int tone)
    {
        Shell(from,to,h,.17,.89,Black,x,level:1);
        Shell(from+.52,to-.38,h,.18,.51,tone,x+Math.Sign(x)*.13,level:2,drive:Mechanism.Bolt);
        Box(from+.56,to-1.42,h+.19,.18,.14,Plate,x+Math.Sign(x)*.31,level:2,drive:Mechanism.Bolt);
    }
}
