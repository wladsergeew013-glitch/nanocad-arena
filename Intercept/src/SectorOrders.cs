namespace CadDustLab;

internal enum SectorTask { None, Take, Retake, Cover, Hold, Sweep }
internal readonly record struct SectorOrder(SectorTask Task,int Site)
{
    internal string Action(UiLanguage lang)=>Task switch
    {
        SectorTask.Take=>lang.Pick("Захват","Capture"),
        SectorTask.Retake=>lang.Pick("Отбить","Retake"),
        SectorTask.Cover=>lang.Pick("Прикрыть","Cover"),
        SectorTask.Sweep=>lang.Pick("Зачистка","Clear"),
        SectorTask.Hold=>lang.Pick("Защита","Defend"),
        _=>""
    };
    internal string Label=>((char)('A'+Site)).ToString();
}

public sealed partial class Combat
{
    // Resolve from the actual waypoint after flanking logic. Never send rival
    // intentions or replace a player's explicit order with an inferred one.
    private SectorOrder OrderFor(Bot b)
    {
        if(!Progression||b.Enemy||!b.Alive||b.FallingBack||b.Id==builder||b.Project!=null||b.Helping>=0||
            b.Watch>=0||b.Priority!=null||rally!=null||EnRoute(b))return default;
        if(b.Covering>=0)return new(b.ApproachSite==b.Covering?SectorTask.Sweep:SectorTask.Cover,b.Covering);
        foreach(var s in sectors)
        {
            if(!s.Contains(b.Goal))continue;
            return new(s.Owner==(b.IsCt?-1:1)?SectorTask.Hold:
                s.Owner!=0&&s.Id==Strongholds.Gate(b.IsCt)?SectorTask.Retake:SectorTask.Take,s.Id);
        }
        return default;
    }

    // One defender per approach. Keep the others free to attack and to work.
    private bool HomeDuty(Bot b)
    {
        if(!Progression)return false;
        var gate=sectors[Strongholds.Gate(b.IsCt)];
        if(gate.Owner==(b.IsCt?-1:1)&&!gate.Contested&&Math.Abs(gate.Lift)>=.99)return false;
        if(b.Role==1)return true;
        if(b.Role!=2||Siege(b))return false;
        foreach(var a in Bots)
        {
            if(a==b||a.IsCt!=b.IsCt||!a.Alive||a.FallingBack||a.Id==builder||a.Project!=null||EnRoute(a)||
                a.Priority!=null||a.Helping>=0)continue;
            if(a.Role==1||a.Role==2&&a.SquadSlot<b.SquadSlot||gate.Contains(a.Eye))return false;
        }
        return true;
    }

    private V ReturnTarget(Bot b)
    {
        if(b.Id==builder&&buildSite is {} site)return site;
        if(!b.Enemy&&b.Priority is {} personal)return personal;
        if(b.Project is {Directed:true} directJob)return directJob.Site;
        if(!b.Enemy&&rally is {} mark)return mark;
        if(b.Project is {} job)return job.Site;
        if(SplitFront&&!Siege(b))return sectors[FrontObjective(b)].Center;
        if(b.Role==1||HomeDuty(b))return sectors[Strongholds.Gate(b.IsCt)].Center;
        if(Strongholds.Open(sectors,!b.IsCt))return Strongholds.Approach(!b.IsCt);
        if(!Siege(b)&&b.Role==2&&SelectSector(b) is {} flank)return flank;
        return sectors[Strongholds.Objective(sectors,b.IsCt)].Center;
    }

    private enum WaveExit { Rear, Plant, B, C, F, G, Crew, Fallback }
    partial void ObserveWave(bool east,WaveExit source);

    private V ExitFor(Bot b)
    {
        V? best=FreeExit(Strongholds.Rear(b.IsCt));
        var source=WaveExit.Rear;
        V target=ReturnTarget(b);
        double cost=best is {} start?Across(start,target):double.MaxValue;
        void Consider(V anchor,WaveExit via)
        {
            if(FreeExit(anchor) is not {} spot)return;
            double score=Across(spot,target);
            foreach(var a in Bots)
                if(a.Alive&&a.IsCt==b.IsCt&&Across(a.Eye,spot)<135)score+=90;
            if(score<cost){best=spot;cost=score;source=via;}
        }
        if(b.IsCt&&factory is {} plant&&!Threat(plant,true,190))Consider(plant,WaveExit.Plant);
        bool useFlanks=!b.IsCt;
#if STRATEGY_LAB
        useFlanks|=trialCollectiveFlanks;
#endif
        if(useFlanks)foreach(var s in sectors)
            if(Sector.IncomePoint(s.Id)&&SafeSector(s.Id,b.IsCt))
                Consider(s.Center,s.Id switch {1=>WaveExit.B,2=>WaveExit.C,5=>WaveExit.F,6=>WaveExit.G,
                    _=>throw new InvalidOperationException("Unknown reinforcement site")});
        ObserveWave(b.IsCt,best.HasValue?source:WaveExit.Fallback);
        return best??FreeExit(b.Home)??b.Home;
    }
}
