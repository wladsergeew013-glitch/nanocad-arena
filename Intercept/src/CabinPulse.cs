namespace CadDustLab;
public sealed partial class Combat
{
    // Use the same world targets and team filters as the match. The chase camera
    // picks a point on screen, but the emitter cannot send a pulse through cover.
    private void BastionPulse()
    {
        if(home.Unit!=4||Side<0||Time<home.NextAttack||!CanFight)return;
        V a=UnitCenter(home)+new V(0,0,9),axis=Heading(home.Course);
        bool Within(V p)=>(p-a).Length<176&&(p-a).Dot(axis)>0&&scene.Trace(a,p)>.999;
        foreach(var b in Bots)if(b.Enemy&&b.Alive&&Within(b.Eye))Damage(b,112,true,b.Eye,item:"BASTION");
        foreach(var unit in rival.Vehicles)if(unit.Unit!=0&&unit.AirUntil<=Time&&Within(UnitCenter(unit)))HitUnit(unit,72,true);
        for(int i=0;i<5;i++)
        {
            V target=a+Heading(home.Course+(i-2)*.46)*128;
            VehicleTrail(home,a,a+(target-a)*scene.Trace(a,target),0xFFAA51);
        }
        home.NextAttack=Time+1.65;Cue(Sound.Pulse);
    }
    private void CabinPulse()
    {
        bool heavy=home.Module==2,echo=home.Module==1;
        var origin=Emit(home,Side<0);
        var dir=new V(Math.Sin(chase.Yaw)*Math.Cos(chase.Pitch),
            Math.Cos(chase.Yaw)*Math.Cos(chase.Pitch),Math.Sin(chase.Pitch));
        V eye=chase.Eye,end=eye+dir*1640;
        double t=scene.Trace(eye,end);
        Action<V>? touched=null;
        void Consider(double at,Action<V> apply)
        {
            if(at>=1||at>t+.000001)return;
            t=at;touched=apply;
        }
        double value=home.GearSet.Impact(home.Unit);
        var flavor=heavy?DamageType.Siege:echo?DamageType.Rapid:DamageType.Standard;
        foreach(var unit in rival.Vehicles)
            if(unit.Unit!=0&&unit.AirUntil<=Time)
                Consider(VehicleHit(eye,end,unit),
                    _=>HitUnit(unit,value*Balance.Factor(flavor,Balance.Chassis(unit.Unit)),true));
        foreach(var b in Bots)
        {
            if(!b.Enemy||!b.Alive)continue;
            double at=HitBox(eye,end,b.Eye);
            if(at<t)Consider(at,p=>
            {
                Hits++;Damage(b,value*Balance.Factor(flavor,BotArmor(b)),true,p,item:"DRIVE");
                if(!echo)return;
                foreach(var n in Bots)
                    if(n!=b&&n.Enemy&&n.Alive&&(n.Eye-p).Length<87&&scene.Trace(p,n.Eye)>.999)
                        Damage(n,.45*value*Balance.Factor(flavor,BotArmor(n)),true,n.Eye,item:"ECHO");
            });
        }
        Consider(Strongholds.Intersect(eye,end,Side>0),_=>StrikeBase(Side>0,value,true));
        foreach(var s in sectors)
            if(s.Hull>0&&s.Owner!=Side)Consider(HitBox(eye,end,s.Center+new V(0,0,29)),_=>{BreakTower(s.Id,value);Confirm(value,false);});
        if(Side>0&&factory is {} site)Consider(HitBox(eye,end,site),_=>{HitFactory(value);Confirm(value,factory==null);});
        if(Side<0)for(int i=0;i<posts.Count;i++)
        {
            int index=i;
            if(posts[i].Hull>0)Consider(HitBox(eye,end,posts[i].Position),_=>{HitPost(index,value);Confirm(value,false);});
        }
        int station=TraceStation(eye,end,ref t);
        if(station>=0)touched=_=>HitStation(station,value,true);
        var point=eye+(end-eye)*t;
        double stop=scene.Trace(origin,point,out var normal);
        if(stop<.998){point=origin+(point-origin)*stop;touched=null;}
        if(touched!=null)touched(point);
        else if(stop<.998||t<1)
        {
            if(shelterMask!=0)HitCover(point,value);
            AddImpact(new(point,Time,false){Normal=normal});
        }
        VehicleTrail(home,origin,point,heavy?0xCDADFF:Side>0?0xFFB05D:0x5DFFDF);
        Cue(heavy?Sound.Pulse:Sound.Arc);
        home.NextAttack=Time+home.GearSet.Cycle(home.Unit);
    }
}
