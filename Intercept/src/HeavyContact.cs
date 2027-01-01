namespace CadDustLab;
public sealed partial class Combat
{
    // The full footprint only keeps traffic out of the joints. Shots use
    // separate volumes so they pass under the deck and through the leg gaps.
    private static double HeavyContact(V from,V end,Base hull,out V normal)
    {
        double scale=Strongholds.Scale(hull.Unit);
        V origin=UnitCenter(hull);
        V z=new(0,0,1),x=Heading(hull.Course),y=z.Cross(x);
        // The hull, both mounts and all four legs use the same local frame
        // as the visible vehicle. Cache the slope across rays in a single pose.
        bool fitted=hull.Floor!=null;
        if(fitted&&(hull.Position!=hull.FloorLocation||hull.Course!=hull.FloorCourse))
        {
            hull.FloorLocation=hull.Position;hull.FloorCourse=hull.Course;
            hull.FloorFrame=new(hull.Floor!,hull.Unit,hull.Unit==Titan.Colossus,hull.Position,hull.Course,0);
        }
        var support=hull.FloorFrame;
        if(fitted)origin=support.World(default);
        V a=(fitted?support.Local(from-origin):from-origin)*(1/scale);
        V d=(fitted?support.Local(end-from):end-from)*(1/scale);
        double radius=hull.Unit==Titan.Colossus?205:106;
        double closest=Math.Clamp(-a.Dot(d)/Math.Max(1e-8,d.Dot(d)),0,1);
        V toRay=a+d*closest;
        if(toRay.Dot(toRay)>radius*radius){normal=default;return 1;}
        double result=1;
        V n=default;
        void Section(V centre,V along,V across,double width,double depth,double height)
        {
            V relative=a-centre;
            double lo=0,hi=result;
            V contact=default;
            bool Clip(V axis,double radius)
            {
                double offset=relative.Dot(axis),speed=d.Dot(axis);
                if(Math.Abs(speed)<1e-8)return Math.Abs(offset)<=radius;
                double left=(-radius-offset)/speed,right=(radius-offset)/speed;
                double at=Math.Min(left,right);
                if(at>lo){lo=at;contact=axis*(speed<0?1:-1);}
                hi=Math.Min(hi,Math.Max(left,right));
                return hi>=lo;
            }
            if(Clip(along,width)&&Clip(across,depth)&&Clip(along.Cross(across),height)&&lo<result)
            {result=lo;n=contact;}
        }
        void Link(V start,V finish,double radius)
        {
            var axis=(finish-start).Unit;
            var side=(Math.Abs(axis.Z)>.97?x:z).Cross(axis).Unit;
            Section((start+finish)*.5,axis,side,(finish-start).Length*.5+radius*.38,radius,radius);
        }
        V f=Heading(hull.Azimuth),r=z.Cross(f);
        if(hull.Unit==Titan.Rampart)
        {
            Section(x*(-4),x,y,61,33,17);
            Section(z*33-f*17,f,r,33,27,15);
            for(int s=-1;s<=1;s+=2)
            {
                Section(y*(34*s)-z*6+x*37,x,y,33,13,19);
                Section(y*(40*s)-z*5-x*37,x,y,34,14,20);
                Section(y*(50*s)+z*12+x*4,x,y,12,10,14);
            }
        }
        else
        {
            Section(z*35,x,y,23,23,18);
            Section(z*79,x,y,14,14,29);
            Section(z*137,f,r,24,21,30);
            Link(z*153-f*3,z*187-f*26,13);
            for(int s=-1;s<=1;s+=2)
            {
                Section(z*129-f*5+r*(s*33),f,r,12,15,14);
                for(int j=-1;j<=1;j+=2)
                {
                    Titan.Leg(default,x,y,hull.Travel,scale,s,j,out var hip,out var knee,out var foot,out var tip);
                    Link(hip,knee,9.7);Link(knee,foot,7.8);Link(foot,tip,4.6);
                }
            }
        }
        normal=fitted?support.Vector(n):n;
        return result;
    }
}
