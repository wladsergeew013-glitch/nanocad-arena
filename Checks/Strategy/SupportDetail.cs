namespace CadDustLab;
public sealed partial class Combat
{
    private static void CheckSupportDetail(Scene scene,bool east)
    {
        void Require(bool pass,string label)
        {
            if(!pass)throw new InvalidOperationException($"Escort / {scene.Arena.Snow} / {east} / {label}");
        }
        var g=new Combat(scene,true,new CombatPreferences(127,1,4,10,east?Team.CT:Team.T,UiLanguage.English,false),16044);
        var p=new Player(scene);
        g.RestartRound(p,true);g.Time=g.freezeEnds+4;g.Health=0;
        int mine=east?-1:1,gate=Strongholds.Gate(east),enemy=Strongholds.Gate(!east);
        for(int i=0;i<7;i++)g.sectors[i]=new(i,i==enemy?-mine:mine,i==enemy?-mine:mine,false);
        var side=g.Bots.Where(b=>b.IsCt==east).ToArray();
        foreach(var b in side){b.Project=null;b.Pilot=false;b.Taken=false;b.Health=100;}
        var soldiers=side.Where(b=>b.Role is 0 or 1).ToArray();
        var counts=soldiers.GroupBy(g.FrontObjective).ToDictionary(z=>z.Key,z=>z.Count());
        for(int i=0;i<7;i++)
        {
            if(i==enemy)continue;
            int sentries=counts.GetValueOrDefault(i);
            Require(sentries>0&&sentries<=(i==gate||i==Sector.Control?2:1),$"safe flag {i}: {sentries} guards");
        }
        g.sectors[gate]=g.sectors[gate] with{Contested=true};
        Require(soldiers.Count(b=>g.FrontObjective(b)==gate)>2,"reinforce on alarm");
        g.sectors[gate]=g.sectors[gate] with{Contested=false};
        var pair=side.Where(b=>b.Role==2).Take(2).ToArray();
        var lead=side.Where(b=>b.Role==0&&!g.Scout(b)).Take(2).ToArray();
        foreach(var a in side)
        {
            a.Escort=-1;a.Helping=-1;
            if(!lead.Contains(a)&&!pair.Contains(a))a.Health=0;
        }
        for(int i=0;i<2;i++)
        {
            var b=lead[i];var medic=pair[i];
            b.Eye=Strongholds.Rear(east)+new V(0,200*i,0);
            b.Goal=b.Eye+new V(mine*500,0,0);
            medic.Eye=b.Eye+new V(-mine*240,0,0);
            g.Decide(medic);
            Require(medic.Escort==b.SquadSlot,"distributed escorts");
            Require((medic.Goal.X-b.Eye.X)*mine< -59,"behind rifleman");
            Require(!g.CanReinforce(medic)&&!g.FreeToAssault(medic),"no assigned assault");
        }
        g.Time=g.freezeEnds+710;
        foreach(var b in lead)b.Health=0;
        g.Decide(pair[0]);
        Require(!g.Siege(pair[0])&&pair[0].Escort<0&&Across(pair[0].Goal,pair[0].Home)<43,"no solo charge");
        pair[0].Priority=Sector.Location(enemy);g.Decide(pair[0]);
        Require(Across(pair[0].Goal,Sector.Location(enemy))<1,"direct order preserved");
        var job=new Work(Purchase.Bunker,4,Sector.Location(4));
        g.DelaySite(east,job);
        Require(g.WaitingForSite(east,job)&&!g.WaitingForSite(!east,job)&&!g.WaitingForSite(east,job with{Directed=true}),"one-team cooldown and manual bypass");
        Require(!g.WaitingForSite(east,job with{Slot=5})&&!g.WaitingForSite(east,job with{Kind=Purchase.Cover}),"other pads independent");
        g.Time+=12.01;Require(!g.WaitingForSite(east,job),"retry");
        g.DelaySite(east,job);g.Time+=13;Require(g.WaitingForSite(east,job),"longer cooldown after repeated failure");
        Console.WriteLine($"PASS escort and sentries / {scene.Arena.Snow} / {east} / {side.Length} infantry");
    }
}
