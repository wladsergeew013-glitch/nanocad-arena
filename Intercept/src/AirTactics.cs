namespace CadDustLab;
public sealed partial class Combat
{
    // The player may guess a location. Bots need live intel and direct sight.
    private bool BotStrike(Bot caller,Player player)
    {
        caller.NextStrikeAt=Time+1.25;
        bool fleet=(caller.Rewards&CallRules.CruiserPass)!=0&&cruiser==null;
        if(!caller.Alive||caller.Pilot||caller==seat||Scout(caller))return false;
        int team=caller.IsCt?-1:1;
        bool run=(caller.Rewards&CallRules.StrikePass)!=0&&attacks.Count<4&&!attacks.Any(x=>x.Path.Side==team);
        if(!run&&!fleet)return false;
        var marks=new List<V>(8);
        bool Clear(V p)=>Across(caller.Eye,p)<846&&FirstSolid(caller.Eye,p,team).Fraction>=.999;
        foreach(var other in Bots)
        {
            if(other.IsCt==caller.IsCt||!other.Alive||other.Pilot||!SpotBot(other,caller.Eye)||!Clear(other.Eye))continue;
            marks.Add(other.Eye);
            if(marks.Count==12)break;
        }
        if(caller.Enemy&&!Dead&&!Driving&&SpotPlayer(caller.Eye)&&Clear(player.Eye))marks.Add(player.Eye);
        foreach(var unit in BaseFor(!caller.IsCt).Vehicles)
        {
            if(unit.Unit==0||unit.Unit==3||unit.AirUntil>Time||Across(caller.Eye,unit.Position)>930||
                !InSight(unit,caller.Eye,team))continue;
            marks.Add(unit.Position);marks.Add(unit.Position);
        }
        if(fleet)foreach(var mark in marks)
        {
            if(!DispatchCruiser(mark,caller))continue;
            caller.Stock.Spend(CallRules.CruiserPass);
            caller.NextShot=Math.Max(caller.NextShot,Time+.43);
            return true;
        }
        if(!run||marks.Count<3)return false;
        int best=2;
        AirPass path=default;
        void Consider(V a,V b,bool line)
        {
            var p=new AirPass(0,team,a,b,line,0,Array.Empty<V>(),0);
            if(p.Distance(caller.Eye)<p.Radius+60)return;
            int points=0;
            foreach(var spot in marks)if(p.Distance(spot)<p.Radius*.83)points++;
            if(points<=best)return;
            if(StrikeProblem(line?6:5,a,b,team,observer:true)!="")return;
            best=points;path=p;
        }
        for(int i=0;i<marks.Count;i++)
        {
            var center=marks[i] with{Z=64.03};
            Consider(center,center,false);
            for(int j=i+1;j<marks.Count;j++)
            {
                var other=marks[j] with{Z=64.03};
                if(Across(center,other)<AirPass.Minimum)continue;
                Consider(center,other,true);
            }
        }
        if(best<3||!DispatchStrike(path.Line?6:5,path.From,path.To,caller))return false;
        caller.Stock.Spend(CallRules.StrikePass);
        caller.NextShot=Math.Max(caller.NextShot,Time+.43);
        return true;
    }

    private bool EvadePod(Bot b,Player player,double dt)
    {
        if(b.Pilot||b.Project!=null||b.Helping>=0||b.Id==builder)return false;
        foreach(var pod in pods)
        {
            // Different reaction times. A late crossing can still be fatal.
            if(pod.Arrival-Time>1.41-b.Id%5*.119||!SameLevel(b.Eye,false,pod.Position))continue;
            var away=(b.Eye-pod.Position) with{Z=0};
            if(away.Dot(away)>82*82)continue;
            if(away.Length<4)away=CapsuleHull.Axis(b.Id%4);
            WalkBot(b,player,dt,away.Unit,190);
            return true;
        }
        return false;
    }

    private bool EvadeStrike(Bot b,Player player,double dt)
    {
        if(b.Pilot||b.Project!=null||b.Helping>=0||b.Id==builder)return false;
        if(cruiser is {Mark:V pin} ship&&ship.Side!=(b.IsCt?-1:1)&&ship.Fires-Time<.82-b.Id%5*.11)
        {
            var away=(b.Eye-pin) with{Z=0};
            if(away.Length<CruiserView.Blast+14)
            {
                if(away.Length<4)away=Heading(b.Id*2.39);
                WalkBot(b,player,dt,away.Unit,184*BotPace(b));
                return true;
            }
        }
        foreach(var attack in attacks)
        {
            var wave=attack.Path;
            if(wave.Side==(b.IsCt?-1:1)||wave.At-Time>2.42-b.Id%5*.21)continue;
            V outwards=(b.Eye-wave.Nearest(b.Eye)) with{Z=0};
            if(outwards.Length>wave.Radius+42)continue;
            if(outwards.Length<6)
            {
                V along=wave.To-wave.From;
                double direction=wave.Line?Math.Atan2(along.X,along.Y)+Math.PI*.5*(b.Id%2==0?1:-1):b.Id*2.39;
                outwards=new V(Math.Sin(direction),Math.Cos(direction),0);
            }
            WalkBot(b,player,dt,outwards.Unit,176*BotPace(b));
            return true;
        }
        return false;
    }
}
