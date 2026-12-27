namespace CadDustLab;

public sealed partial class Combat
{
    private static void CheckWaves(Scene scene,bool east,bool trial)
    {
        void Require(bool ok,string part)
        {
            if(!ok)throw new InvalidOperationException($"Returns / {(scene.Arena.Snow?"Winter":"Port")} / {(east?"E":"W")} / {part}");
        }

        var g=new Combat(scene,true,new CombatPreferences(9,1,4,10,east?Team.CT:Team.T,UiLanguage.English,false),16044);
        g.trialCollectiveFlanks=trial;
        var observers=g.fieldSurveys=new[]{new FrontSurvey(false),new FrontSurvey(true)};
        var survey=observers[east?1:0];
        var player=new Player(scene);
        g.RestartRound(player,true);
        g.Health=0;
        g.Time=g.freezeEnds+1;
        var unit=g.Squad().First(b=>b.Role==1);
        var enemy=g.Bots.First(b=>b.Enemy);
        foreach(var b in g.Bots)b.Eye=Strongholds.Approach(!east);
        enemy.Eye=Sector.Location(Sector.Control);
        var rear=Strongholds.Rear(east);
        int faction=east?-1:1;
        void Flush(FrontSurvey s,int phase,WaveExit? expected)
        {
            using var log=new StringWriter();
            s.Write(StreamWriter.Null,StreamWriter.Null,"map\t4\tT\t16044",phase,log);
            string row=log.ToString().TrimEnd();
            var counts=new int[8];
            if(expected is {} via)counts[(int)via]=1;
            string tail="\t"+phase+"\t"+(expected.HasValue?1:0)+"\t"+string.Join("\t",counts);
            Require(row.EndsWith(tail,StringComparison.Ordinal),$"expected {expected} in {phase}, got {row}");
        }
        // A return in the first tick of phase 180 must not leak into phase 0.
        survey.Step(g);
        unit.Priority=Sector.Location(1);
        bool blockCrew=true;
        void Revive()
        {
            unit.Health=0;unit.DeadAt=g.Time-10;
            // Put a new routing hint on this test wave only. The previous
            // soldier's hint must be cleared on return, even in a reused slot.
            if(unit.Priority==null&&blockCrew)unit.Priority=Sector.Location(1);
            g.ReturnToDuty(unit);
            Require(unit.Alive,"unit did not return");
        }
        Revive();
        Flush(survey,0,null);
        survey.Step(g);
        Flush(survey,180,WaveExit.Rear);
        Require(Across(unit.Eye,rear)<66,"rear location");
        void Expect(WaveExit via,V anchor)
        {
            Revive();
            survey.Step(g);
            Flush(survey,690,via);
            Require(Across(unit.Eye,anchor)<120,$"wrong location for {via}");
        }
        // Saturate all eight real landing candidates, including any tower offsets.
        void Block(V anchor)
        {
            for(int i=0;i<8&&g.FreeExit(anchor) is {} p;i++)
                g.Bots.Add(new Bot{Eye=p,IsCt=east,Id=g.Bots.Count+1});
            Require(g.FreeExit(anchor)==null,"blockers left a free spot");
        }
        foreach(int id in new[]{1,2,5,6})
        {
            V target=Sector.Location(id);
            unit.Priority=target;
            g.sectors[id]=new(id,faction,faction,false);
            var expected=Enum.Parse<WaveExit>(g.sectors[id].Name);
            Expect(!trial?WaveExit.Rear:expected,!trial?rear:target);
            g.sectors[id]=g.sectors[id] with{Contested=true};
            Expect(WaveExit.Rear,rear);
            g.sectors[id]=new(id,-faction,-faction,false);
            Expect(WaveExit.Rear,rear);
            g.sectors[id]=new(id,faction,faction,false);
            enemy.Eye=target;
            Expect(WaveExit.Rear,rear);
            enemy.Eye=Sector.Location(Sector.Control);
            g.sectors[id]=new(id,0,0,false);
        }
        V site=Sector.Location(1);
        unit.Priority=site;
        if(east)
        {
            g.factory=site;
            Expect(WaveExit.Plant,site);
            enemy.Eye=site;
            Expect(WaveExit.Rear,rear);
            enemy.Eye=Sector.Location(Sector.Control);
            // Same position, same score. Plant must win the tie and not count twice.
            g.sectors[1]=new(1,-1,-1,false);
            Expect(WaveExit.Plant,site);
        }
        else
        {
            blockCrew=false;unit.Priority=null;
            Require(g.NeedsCrewAtHome(unit),"crew setup");
            Expect(WaveExit.Crew,unit.Home);blockCrew=true;
            unit.Priority=site;
            g.sectors[1]=new(1,1,1,false);
        }
        unit.Health=0;
        Block(site);
        Expect(WaveExit.Rear,rear);
        unit.Health=0;
        Block(rear);
        Revive();survey.Step(g);Flush(survey,690,WaveExit.Rear);
        Require(Across(unit.Eye,rear)<550&&!g.sectors[Strongholds.Gate(east)].Contains(unit.Eye),"adjacent unblocked HQ exit");
        // Direct materialisation (hire / pod) and field aid bypass ReturnToDuty.
        g.ReturnBot(unit,unit.Home,false);
        g.ReturnBot(unit,unit.Home,true);
        survey.Step(g);
        Flush(survey,690,null);
        var other=observers[east?0:1];
        other.Step(g);
        Flush(other,0,null);
    }
}
