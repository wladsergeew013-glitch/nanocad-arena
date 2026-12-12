namespace CadDustLab;
public sealed partial record CombatSnapshot
{
    public BaseView[] ParkedUnits {get;init;}=Array.Empty<BaseView>();
    public BaseView? BoardingTarget {get;init;}
}
public sealed partial class Combat
{
    // One crew in motion per faction. Idle chassis stay where they were left.
    private readonly record struct ParkedChassis(BaseView View,double NextAttack,bool Custom);
    private void Stow(Base b,bool east)
    {
        if(b.Unit==0)return;
        var view=b.View(east,Time) with{Wreck=null,Seeker=null,Lock=0,PilotId=0};
        b.Parked.Add(new(view,b.NextAttack,b.CustomModule));
    }
    private bool SelectChassis(int unit)
    {
        if(Driving||home.AirUntil>Time)return false;
        int idx=home.Parked.FindIndex(p=>p.View.Unit==unit);
        if(idx<0)return false;
        if(home.Driver!=null)
        {
            if(home.Unit==3&&!CanLand(out _))return false;
            LeaveVehicle(home,false);
            if(home.Driver!=null)return false;
        }
        CancelPickup(home);
        var saved=home.Parked[idx];home.Parked.RemoveAt(idx);
        Stow(home,Side<0);
        var v=saved.View;
        home.SetTrip(Strongholds.Approach(Side>0));
        home.Position=v.Position;home.Course=v.Course;home.Travel=v.Travel;home.Scar=v.Scar;
        home.Unit=v.Unit;home.Hull=v.Hull;home.Module=v.Module;home.CustomModule=saved.Custom;
        home.NextAttack=saved.NextAttack;home.Returning=false;home.Lock=0;home.Seeker=null;home.AirUntil=0;
        ResetDrive();waitUntil=Math.Max(Time,freezeEnds)+60;
        return true;
    }
    private BaseView[] MotorPool()
    {
        int count=home.Parked.Count+rival.Parked.Count;
        if(count==0)return Array.Empty<BaseView>();
        var units=new BaseView[count];int i=0;
        foreach(var p in home.Parked)units[i++]=p.View;
        foreach(var p in rival.Parked)units[i++]=p.View;
        return units;
    }
    private bool ParkingClear(int unit,V p,Base? ignore=null)
    {
        bool Apart(int type,V other)=>type==0||Math.Abs(p.Z-other.Z)>120||Across(p,other)>=Clearance(type)+Clearance(unit)+4;
        bool Clear(Base b)
        {
            if(b!=ignore&&!Apart(b.Unit,b.Position))return false;
            foreach(var old in b.Parked)if(!Apart(old.View.Unit,old.View.Position))return false;
            return true;
        }
        return Clear(home)&&Clear(rival);
    }
    private bool FindPad(int unit,bool east,out V spawn,Base? ignore=null)
    {
        var bay=Strongholds.Bay(east);
        double direction=east?-1:1;
        foreach(var offset in new (int X,int Y)[]{(0,0),(0,-216),(207,0),(213,-216),(428,0),(428,-218),(435,225),(650,0),(650,-214)})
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
        Consider(home.View(Side<0,Time));
        foreach(var p in home.Parked)Consider(p.View);
        return best;
    }
}
