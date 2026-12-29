namespace CadDustLab;

// Each major piece keeps its own joint, angular travel and floor contact.
// Cache the ballistic arc when the hull is lost. No per-frame scene traces.
internal readonly record struct ScrapPath(V Joint,V Rest,double Time,double Rise,double Turn,double Roll)
{
    internal V Position(double age)
    {
        double f=Math.Clamp(age/Time,0,1);
        double after=age-Time;
        double bounce=after>0&&after<.23?Math.Sin(after*Math.PI/.23)*Math.Min(Rise*.22,6):0;
        return Joint+(Rest-Joint)*f+new V(0,0,4*Rise*f*(1-f)+bounce);
    }
}
internal static class Fracture
{
    internal static ScrapPath[] Trace(Scene scene,ScrapHull loss,double yaw)
    {
        bool flyer=loss.Model==3,hive=loss is {East:true,Model:2},bastion=loss is {East:false,Model:4};
        int count=hive?8:bastion?6:5;
        V x=new(Math.Cos(loss.Course),Math.Sin(loss.Course),0),y=new(-x.Y,x.X,0),z=new(0,0,1);
        var at=loss.Origin;
        V floor=loss.Point-z*64.03;
        var array=new ScrapPath[count];
        for(int i=0;i<count;i++)
        {
            bool deck=i==0,head=i==1;
            int side=(i&1)==0?-1:1;
            double offset=hive?((i-2)/2-1)*35:i>3?-28:21;
            double distance=deck?0:head?17:flyer?46:bastion?37:30;
            V from=at+(deck?z*(-3):head?z*(flyer?11:25):x*offset+y*distance*side+z*(bastion&&i<4?18:-6));
            var d=deck?default:head?new V(Math.Cos(yaw),Math.Sin(yaw),0)*30+y*side*36:
                y*side*(37+i*7%30)+x*(offset*.74+Math.Sin(loss.Key*1.3+i*2.6)*33);
            // Keep the salvage centre at the original ground hit. Empty
            // space in front of a wall is usable by a detached wheel or leg.
            V high=from+z*16;
            if(scene.Trace(at,high)<.999){from=at;high=at;}
            if(!deck)
            {
                double lateral=scene.Trace(high,high+d);
                if(lateral<1)d*=Math.Max(0,lateral-.135);
            }
            V end=high+d;
            double down=scene.Trace(end,end-z*Scene.GroundProbe);
            double clearance=deck?11:head?14:flyer?7:hive?9:10;
            V rest=deck?floor+z*clearance:down>=1?floor+z*clearance:end+z*(clearance-Scene.GroundProbe*down);
            if(rest.Z>from.Z+9)rest=floor+z*clearance;
            double rise=deck?(flyer?22:5):head?83:43+(17*i+loss.Key*23)%49;
            double ceiling=scene.Trace(high,high+z*(rise+20));
            if(ceiling<1)rise=Math.Min(rise,Math.Max(0,ceiling*(rise+20)-9));
            double travel=Math.Sqrt((8*rise+2*Math.Max(0,from.Z-rest.Z))/625);
            array[i]=new(from,rest,Math.Max(.19,travel),rise,
                deck?.12:head?yaw-loss.Course+.93:side*(.42+.47*Math.Sin(i+loss.Key)),
                deck?-.08:(Math.Tau*(i%2+1)+.15*(i%4-2))*side);
        }
        return array;
    }
}
