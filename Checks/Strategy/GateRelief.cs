namespace CadDustLab;

public sealed partial class Combat
{
    // Lab only. After a gate is lost, test diverting the nearest available local
    // medic for as long as there is no guard and no friendly unit defending it.
    private bool trialGateRelief;
    private bool RelieveGuard(Bot medic)
    {
        // Compare to the historical siege rule in this opt-in experiment.
        // Live medics are never assault troops.
        if(medic.Role!=2||!Progression||Time-freezeEnds<=690||medic.FallingBack||
            LargeBattle&&Column(medic.SquadSlot) is not (0 or 3 or 7)||!Strongholds.Open(sectors,medic.IsCt))return false;
        var gate=sectors[Strongholds.Gate(medic.IsCt)];
        bool Free(Bot b)=>b.Role==2&&b.Alive&&b.Id!=builder&&b.Id!=rescuer&&b!=seat&&
            b.Helping<0&&b.Project==null&&!EnRoute(b)&&(b.Enemy||b.Priority==null&&RallyFor(b)==null);
        if(!Free(medic))return false;
        double distance=Across(medic.Eye,gate.Center);
        if(distance>1250)return false; // Covers the rear landing beside the gate.
        foreach(var b in Bots)
        {
            if(b==medic||b.IsCt!=medic.IsCt||!b.Alive)continue;
            if(b.Role==1||Across(b.Eye,gate.Center)<=340)return false;
            if(!Free(b))continue;
            double other=Across(b.Eye,gate.Center);
            if(other<distance||other==distance&&b.Id<medic.Id)return false;
        }
        return true;
    }

    private static void CheckRelief(Scene scene,bool east)
    {
        void Require(bool ok,string part)
        {
            if(!ok)throw new InvalidOperationException($"Relief / {scene.Arena.Snow} / {east} / {part}");
        }
        var g=new Combat(scene,true,new CombatPreferences(9,1,4,10,east?Team.CT:Team.T,UiLanguage.English,false),16044);
        g.RestartRound(new Player(scene),true);
        g.Health=0;
        var medic=g.Squad().First(b=>b.Role==2);
        var guard=g.Squad().First(b=>b.Role==1);
        int gate=Strongholds.Gate(east),foe=east?1:-1;
        V anchor=Sector.Location(gate),rear=Strongholds.Rear(east);
        foreach(var unit in g.Bots)unit.Eye=unit.Enemy?anchor:rear;
        g.sectors[gate]=new(gate,foe,foe,false);
        g.Time=g.freezeEnds+690;
        guard.Health=0;
        Require(!g.RelieveGuard(medic),"before siege");
        g.Time+=1;
        Require(g.RelieveGuard(medic),"uncovered gate");
        g.Decide(medic);
        Require(!g.sectors[gate].Contains(medic.Goal),"off by default");
        g.trialGateRelief=true;
        g.Decide(medic);
        Require(g.sectors[gate].Contains(medic.Goal),"lab goal");
        guard.Health=100;
        Require(!g.RelieveGuard(medic),"live guard");
        guard.Pilot=true;
        Require(g.RelieveGuard(medic),"guard in crew");
        medic.Helping=guard.Id;
        Require(!g.RelieveGuard(medic),"reviving patient");
        medic.Helping=-1;
        medic.Priority=Sector.Location(1);
        Require(!g.RelieveGuard(medic),"player order");
        medic.Priority=null;
        medic.Eye=anchor+new V(1251,0,0);
        Require(!g.RelieveGuard(medic),"far away");
        medic.Eye=rear;
        var closer=new Bot{Role=2,IsCt=east,Id=25,Eye=anchor+new V(420,0,0)};
        g.Bots.Add(closer);
        Require(!g.RelieveGuard(medic)&&g.RelieveGuard(closer),"nearest only");
        closer.Role=0;closer.Eye=anchor;
        Require(!g.RelieveGuard(medic),"infantry present");
        closer.Eye=rear;
        g.sectors[gate]=new(gate,-foe,-foe,true);
        Require(!g.RelieveGuard(medic),"contested but still shielded");
    }
}
