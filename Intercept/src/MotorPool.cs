namespace CadDustLab;
public sealed partial record CombatSnapshot
{
    public BaseView[] OtherVehicles {get;init;}=Array.Empty<BaseView>();
    public BaseView? BoardingTarget {get;init;}
}
public sealed partial class Combat
{
    private bool Allied(Base b)=>b.HQ==home.HQ;
    private static Base? Chassis(Base team,int unit)
    {
        foreach(var v in team.Vehicles)if(v.Unit==unit&&unit!=0)return v;
        return null;
    }
    private Base? RideOf(Bot b)
    {
        if(b.Pilot)foreach(var v in BaseFor(b.IsCt).Vehicles)if(v.Driver==b)return v;
        return null;
    }
    private bool SelectChassis(int unit)
    {
        if(Driving||Chassis(home,unit) is not {} next)return false;
        home=next;
        return true;
    }
    private BaseView[] MotorPool()
    {
        int count=home.Vehicles.Count+rival.Vehicles.Count-2;
        if(count==0)return Array.Empty<BaseView>();
        var units=new BaseView[count];int i=0;
        foreach(var v in home.Vehicles)if(v!=home)units[i++]=v.View(Side<0,Time) with{Progress=TravelStatus(v),CourseLine=CoursePreview(v)};
        foreach(var v in rival.Vehicles)if(v!=rival)units[i++]=v.View(Side>0,Time);
        return units;
    }
    private bool ParkingClear(int unit,V p,Base? ignore=null)
    {
        bool Clear(Base team)
        {
            foreach(var v in team.Vehicles)
                if(v!=ignore&&v.Unit!=0&&Math.Abs(p.Z-v.Position.Z)<=120&&
                   Across(p,v.Position)<Clearance(v.Unit)+Clearance(unit)+4)return false;
            return true;
        }
        return Clear(home)&&Clear(rival);
    }
    // Use the visible hull instead of an infantry-sized box at the pivot.
    private static double VehicleHit(V from,V end,Base chassis)
    {
        var offset=from-UnitCenter(chassis);var delta=end-from;
        var axis=Heading(chassis.Course);V across=new(-axis.Y,axis.X,0);
        double width=chassis.Unit==1?43:chassis.Unit==3?76:62;
        double reach=chassis.Unit==1?69:chassis.Unit==3?91:87;
        double lo=0,hi=1;
        bool Clip(double value,double move,double radius)
        {
            if(Math.Abs(move)<1e-8)return Math.Abs(value)<=radius;
            double low=(-radius-value)/move,high=(radius-value)/move;
            lo=Math.Max(lo,Math.Min(low,high));hi=Math.Min(hi,Math.Max(low,high));
            return hi>=lo;
        }
        return Clip(offset.Dot(axis),delta.Dot(axis),reach)&&Clip(offset.Dot(across),delta.Dot(across),width)&&
            Clip(offset.Z-9,delta.Z,chassis.Unit==1?38:chassis.Unit==3?33:56)?lo:1;
    }
    private Base? NearestVehicle(Base team,V eye,double range,bool sight=true)
    {
        Base? best=null;
        foreach(var candidate in team.Vehicles)
        {
            if(candidate.Unit==0||candidate.AirUntil>Time)continue;
            var center=UnitCenter(candidate);
            double distance=(center-eye).Length;
            if(distance>=range||sight&&scene.Trace(eye,center)<.999)continue;
            best=candidate;range=distance;
        }
        return best;
    }
    private bool FindPad(int unit,bool east,out V spawn,Base? ignore=null)
    {
        var bay=Strongholds.Bay(east);
        double direction=east?-1:1;
        if(unit==3)
        {
            var pad=Strongholds.FlightPad(east);
            if(scene.TryWalk(pad,default,out spawn,64)&&ParkingClear(unit,spawn,ignore)&&
               VehicleSpace(unit,spawn,east?Math.PI:0))return true;
        }
        foreach(var offset in new (int X,int Y)[]{(0,0),(184,-336),(0,432),(445,-374),(228,666),(650,-228),(670,240)})
        {
            if(unit==3&&offset.X==0)continue;
            var target=bay+new V(direction*offset.X,direction*offset.Y,0);
            if(!scene.TryWalk(target,default,out var p,64)||!ParkingClear(unit,p,ignore)||
               !VehicleSpace(unit,p,east?Math.PI:0))continue;
            spawn=p;return true;
        }
        spawn=default;return false;
    }
    private BaseView? NearbyChassis(V eye)
    {
        if(Driving||Dead||Demolition||!Rounds)return null;
        BaseView? best=null;double score=double.MaxValue;
        void Consider(BaseView v)
        {
            if(v.Unit==0||v.AirTime>0||v.Unit==3&&v.Position.Z-eye.Z>48)return;
            var d=v.Position-eye;
            double distance=d.Length;
            if(distance>Clearance(v.Unit)+53||scene.Trace(eye,v.Position)<.999)return;
            double rank=distance-.42*(d.X*Math.Sin(lastYaw)+d.Y*Math.Cos(lastYaw));
            if(rank<score){score=rank;best=v;}
        }
        foreach(var v in home.Vehicles)Consider(v.View(Side<0,Time));
        return best;
    }
}
