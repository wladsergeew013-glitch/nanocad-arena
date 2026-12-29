namespace CadDustLab;
public sealed partial record CombatSnapshot
{
    public BaseView[] OtherVehicles {get;init;}=Array.Empty<BaseView>();
    public BaseView? BoardingTarget {get;init;}
}
public sealed partial class Combat
{
    private bool Allied(Base b)=>b.HQ==home.HQ;
    private bool Engaged(Base vehicle)=>vehicle.Unit!=0&&vehicle.AirUntil<=Time&&
        (vehicle.Autonomous||vehicle.Driver is {Pilot:true,Health:>0}||Driving&&vehicle==home);
    // The slot belongs to a faction. Unit identifies the model, never a
    // specific vehicle. Serial distinguishes successive lives in this slot.
    private static Base? VehicleById(Base team,int id)
    {
        if(id<=0||id>team.Vehicles.Count)return null;
        var vehicle=team.Vehicles[id-1];
        return vehicle.Unit==0?null:vehicle;
    }
    private static Base? Chassis(Base team,int unit)
    {
        if(team.Unit==unit&&unit!=0)return team;
        foreach(var v in team.Vehicles)if(v.Unit==unit&&unit!=0)return v;
        return null;
    }
    private Base? RideOf(Bot b)
    {
        if(b.Pilot)foreach(var v in BaseFor(b.IsCt).Vehicles)if(v.Driver==b)return v;
        return null;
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
    private Base? NearestVehicle(Base team,V eye,double range,bool sight=true,Base? source=null)
    {
        Base? best=null;
        foreach(var candidate in team.Vehicles)
        {
            if(candidate.Unit==0||candidate.AirUntil>Time)continue;
            var center=UnitCenter(candidate);
            double distance=(center-eye).Length;
            if(distance>=range||sight&&FireTrace(eye,center,source,candidate)<.999)continue;
            best=candidate;range=distance;
        }
        return best;
    }
    private bool DepartureClear(V pad,double yaw)
    {
        for(double z=pad.Z;z<FlightRules.Departure;z+=24)
            if(!VehicleSpace(3,pad with{Z=z},yaw))return false;
        return VehicleSpace(3,pad with{Z=FlightRules.Departure},yaw);
    }
    private bool FindPad(int unit,bool east,out V spawn,Base? ignore=null)
    {
        var bay=Strongholds.Bay(east);
        double direction=east?-1:1;
        if(unit==3)
        {
            var pad=Strongholds.FlightPad(east);
            if(scene.TryWalk(pad,default,out spawn,64)&&ParkingClear(unit,spawn,ignore)&&
               DepartureClear(spawn,east?Math.PI:0))return true;
        }
        foreach(var offset in new (int X,int Y)[]{(0,0),(184,-336),(0,432),(445,-374),(228,666),(650,-228),(670,240)})
        {
            if(unit==3&&offset.X==0)continue;
            var target=bay+new V(direction*offset.X,direction*offset.Y,0);
            if(!scene.TryWalk(target,default,out var p,64)||!ParkingClear(unit,p,ignore)||
               !VehicleSpace(unit,p,east?Math.PI:0))continue;
            if(unit==3&&!DepartureClear(p,east?Math.PI:0))continue;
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
