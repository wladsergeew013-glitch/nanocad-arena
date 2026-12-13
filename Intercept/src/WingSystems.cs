namespace CadDustLab;

// Coordinates in the same model frame as Fleet. The slot guide projects these
// points directly, so it remains attached when the player rotates the preview.
internal static class Hardpoint
{
    internal static V Center(int unit,bool east,int slot,int main=0)
    {
        if(slot==0)return new Mount(unit,east,main,0,0,0).Local(16);
        if(slot==4)return unit switch{1=>new(24,0,0),3=>new(29,0,0),4 when !east=>new(15,0,10),_=>new(30,0,6)};
        if(slot==3)return east?new(-32,0,29):new(-17,0,43);
        int k=slot==1?1:-1;
        return unit switch{1=>new(4,east?28:24,east?12:9),
            2=>east?new(9,31*k,19):new(9,32*k,7),
            3=>new(5,24*k,-6),
            _=>east?new(11,33*k,14):new(12,33*k,13)};
    }
    internal static double Span(int kind)=>kind==1?23:kind==2?31:16;
    internal static V Direction(double yaw,double pitch)=>new(Math.Cos(yaw)*Math.Cos(pitch),Math.Sin(yaw)*Math.Cos(pitch),Math.Sin(pitch));
    internal static V Turn(V v,double yaw)
    {
        double c=Math.Cos(yaw),s=Math.Sin(yaw);
        return new(c*v.X-s*v.Y,s*v.X+c*v.Y,v.Z);
    }
}
public sealed partial class Combat
{
    private sealed class Servo
    {
        public double Yaw,Pitch,Next,Scan,Burst=-100,GoalYaw,GoalPitch;
        public void Reset(double time){Yaw=Pitch=GoalYaw=GoalPitch=0;Scan=Next=time;Burst=-100;}
        public ServoPose Pose(double time)=>new(Yaw,Pitch,Math.Clamp(1-(time-Burst)*8,0,1));
    }
    private void PodTick(Base v,bool east,Player player,double dt)
    {
        if(!v.GearSet.Armed||v.Unit==0||v.AirUntil>0||v.Driver is not {Pilot:true,Health:>0}&&!(v==home&&Driving))return;
        V center=UnitCenter(v),up=default;
        if(v.Unit!=3)up=WorldArt.GroundFrame(scene,v.View(east,Time),ref center);
        double wave=v.Unit==3?2.5:v.Unit==1&&east?1.9:0;
        V ToWorld(V p)
        {
            p+=new V(0,0,wave*Math.Sin(Time*2.7));
            if(up.Z>0&&up.Z<=.99995)
            {
                V x=new V(up.Z,0,-up.X).Unit;
                p=x*p.X+up.Cross(x)*p.Y+up*p.Z;
            }
            return center+p*Strongholds.Scale(v.Unit);
        }
        bool local=Allied(v);
        for(int i=1;i<=3;i++)
        {
            Part part=v.GearSet.At(i);
            if(part.Kind==0)continue;
            var servo=v.Servos[i-1];
            double step=dt*4.4;
            servo.Yaw+=Math.Clamp(AngleTo(servo.Yaw,servo.GoalYaw),-step,step);
            servo.Pitch+=Math.Clamp(servo.GoalPitch-servo.Pitch,-step,step);
            if(Time<servo.Scan)continue;
            servo.Scan=Time+.17;
            V socket=Hardpoint.Turn(Hardpoint.Center(v.Unit,east,i),v.Course),origin=ToWorld(socket);
            V target=default;
            Bot? infantry=null;Base? hull=null;bool commander=false;
            double range=part.Kind switch{1=>350,2=>545,_=>805};
            double yaw=0,pitch=0;
            void Pick(V p,Bot? bot,Base? vehicle)
            {
                V d=p-origin;
                double length=d.Length;if(length>=range||length<1)return;
                double angle=AngleTo(v.Course,Math.Atan2(d.Y,d.X));
                if(i!=3&&(Math.Abs(angle)>2.04||(i==1?angle:-angle)<-.4))return;
                if(scene.Trace(origin,p)<.999)return;
                infantry=bot;hull=vehicle;target=p;range=length;
                commander=bot==null&&vehicle==null;
                yaw=angle;pitch=Math.Asin(Math.Clamp(d.Z/length,-1,1));
            }
            if(part.Kind==1)
            {
                foreach(var bot in Bots)
                    if(bot.Alive&&bot.IsCt!=east&&SpotBot(bot,origin))Pick(bot.Eye-new V(0,0,16),bot,null);
                if(!local&&!Dead&&!Driving&&SpotPlayer(origin))Pick(player.Eye-new V(0,0,16),null,null);
            }
            else foreach(var other in BaseFor(!east).Vehicles)
                if(other.Unit>0&&other.AirUntil<=0&&InFlight(other)==(part.Kind==3))Pick(UnitCenter(other),null,other);
            servo.GoalYaw=yaw;servo.GoalPitch=pitch;
            if(hull==null&&infantry==null&&!commander||Time<servo.Next)continue;
            if(Math.Abs(AngleTo(servo.Yaw,yaw))>.16||Math.Abs(servo.Pitch-pitch)>.16)
            {servo.Scan=Time+.05;continue;}
            V tip=ToWorld(socket+Hardpoint.Direction(v.Course+servo.Yaw,servo.Pitch)*Hardpoint.Span(part.Kind));
            if(scene.Trace(origin,tip)<.999||scene.Trace(tip,target)<.999)continue;
            servo.Burst=Time;servo.Next=Time+Rig.Interval(part);servo.Scan=servo.Next;
            var type=Rig.Effect(part.Kind);double amount=Rig.Pulse(part);
            int color=part.Kind==1?0xFFBD5C:part.Kind==2?0xD6A4FF:0x74E8FF;
            TraceLight(tip,target,color,true,part.Kind==2?"pulse":"vapor");
            if(hull!=null)HitUnit(hull,amount*Balance.Factor(type,Balance.Chassis(hull.Unit)),false);
            else if(infantry!=null)Damage(infantry,amount*Balance.Factor(type,BotArmor(infantry)),false,target,item:"POD",source:tip);
            else HurtPlayer((int)Math.Round(amount),player,tip,type);
        }
    }
}
