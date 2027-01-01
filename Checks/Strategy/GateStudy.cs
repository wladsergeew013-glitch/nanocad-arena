namespace CadDustLab;

public sealed partial class Combat
{
    // One observation per army tick, never per soldier. Exhaustive partitions
    // are tied to the exact "unsafe && no infantry within 340" test in front.tsv.
    private sealed class GateStudy
    {
        public const string Header="map\tstart\tfaction\tseed\tside\tfrom_s\tempty\topen_empty\tno_guard\tdown\tcrew\treturning\telsewhere\tclosing\tmedic\tother\tno_goal\tno_foot\tidle_reserve";
        private int steps,empty,open,absent,down,crew,returning,elsewhere,closing,medic,other,noGoal,noFoot,reserve;
        private bool east;
        private readonly double[] previous=new double[BattleSize.Max+1];
        private Formation previousLive;

        public void Sample(Combat sim,bool isEast,Sector gate,bool uncovered)
        {
            east=isEast;
            steps++;
            bool roster=false,pilot=false,walking=false,aimed=false,closer=false;
            bool infantry=false,aid=false,reinforcements=false,available=false;
            Formation live=default;
            foreach(var b in sim.Bots)
            {
                if(b.IsCt!=east)continue;
                bool guard=b.Role==1;
                if(guard){roster=true;pilot|=b.Pilot;}
                if(!b.Alive)continue;
                infantry=true;
                bool directed=gate.Contains(b.Goal)||b.Covering==gate.Id;
                if(guard)
                {
                    if(b.Id is <1 or >BattleSize.Max)throw new InvalidOperationException("Unexpected guard slot");
                    var bit=Bit(b);
                    double range=Across(b.Eye,gate.Center);
                    walking=true;
                    aimed|=directed;
                    closer|=directed&&previousLive.Contains(b.Id)&&previous[b.Id]-range>.1;
                    previous[b.Id]=range;
                    live|=bit;
                }
                else if(directed)
                {
                    if(b.Role==2)aid=true;
                    else reinforcements=true;
                }
                else if(uncovered&&b.Role==2&&b.Id!=sim.builder&&b.Project==null&&b.Priority==null&&
                        b.Helping<0&&!sim.EnRoute(b)&&(b.Enemy||sim.RallyFor(b)==null))available=true;
            }
            previousLive=live;
            if(!uncovered)return;
            empty++;
            if(gate.Owner==(east?1:-1))open++;

            // Several guards can be present in large squads. Rank: directed
            // infantry, other live guard, crew, dead, no guard in this roster.
            if(aimed){returning++;if(closer)closing++;}
            else if(walking)elsewhere++;
            else if(pilot)crew++;
            else if(roster)down++;
            else absent++;

            // A second view of those same ticks. Avoid counting a medic as a
            // relief unit when a guard is already tasked with the gate.
            if(aimed)return;
            if(aid)medic++;
            else if(reinforcements)other++;
            else if(infantry){noGoal++;if(available)reserve++;}
            else noFoot++;
        }

        public void Flush(TextWriter output,string prefix,int phase)
        {
            if(steps==0)return;
            output.WriteLine(prefix+"\t"+(east?"E":"W")+"\t"+phase+"\t"+string.Join("\t",new[]{
                empty,open,absent,down,crew,returning,elsewhere,closing,medic,other,noGoal,noFoot,reserve}));
            steps=empty=open=absent=down=crew=returning=elsewhere=closing=medic=other=noGoal=noFoot=reserve=0;
            // Keep the previous live positions across the 180 / 690 s boundary.
        }
    }

    private static void CheckGates(Scene scene,bool east)
    {
        var g=new Combat(scene,true,new CombatPreferences(9,1,4,10,east?Team.CT:Team.T,UiLanguage.English,false),16044);
        g.RestartRound(new Player(scene),true);
        g.Bots.Clear();
        g.Health=0;
        var log=new FrontSurvey(east);
        int id=Strongholds.Gate(east),sign=east?-1:1;
        V at=Sector.Location(id),far=at+new V(800,0,0);
        var guard=new Bot{Role=1,Id=BattleSize.Max,IsCt=east,Health=0,Eye=far,Goal=far};
        var backup=new Bot{Role=2,Id=1,IsCt=east,Eye=far,Goal=far};
        var enemy=new Bot{Role=1,Id=3,IsCt=!east,Eye=at,Goal=at};
        const string prefix="test\t4\tT\t16044";
        void Verify(int phase,string values)
        {
            using var logFile=new StringWriter();
            log.Gates.Flush(logFile,prefix,phase);
            var expected=values.Length==0?"":prefix+(east?"\tE":"\tW")+"\t"+phase+"\t"+values;
            if(logFile.ToString().TrimEnd()!=expected)
                throw new InvalidOperationException($"Gate study {scene.Arena.Snow} {east} [{logFile}] vs [{expected}]");
        }
        Verify(0,"");
        g.Bots.AddRange(new[]{backup,enemy});
        g.sectors[id]=new(id,sign,sign,false);
        log.Step(g); // Safe.
        g.sectors[id]=new(id,sign,sign,true);
        log.Step(g); // Free medic, no guard.
        g.Bots.Add(guard);
        backup.Goal=at;
        log.Step(g); // Guard down, medic covering.
        backup.Role=0;
        guard.Pilot=true;
        log.Step(g); // Crew, other unit covering.
        backup.Health=0;
        guard.Pilot=false;
        log.Step(g); // Nobody on foot.
        Verify(0,"4\t0\t1\t2\t1\t0\t0\t0\t1\t1\t1\t1\t1");
        g.sectors[id]=new(id,-sign,-sign,false);
        guard.Health=100;
        log.Step(g); // Guard alive but away.
        guard.Covering=id;
        log.Step(g); // Covering counts even outside the square.
        Verify(180,"2\t2\t0\t0\t0\t1\t1\t0\t0\t0\t1\t0\t0");
        var extra=new Bot{IsCt=east,Role=1,Id=4,Eye=far,Goal=far,Pilot=true};
        g.Bots.Add(extra);
        guard.Eye=at+new V(780,0,0);
        log.Step(g); // Closer across phase boundary. A second guard must not double count.
        backup.Health=100;
        backup.Eye=at+new V(340,0,0);
        log.Step(g); // Exact boundary is protected.
        Verify(690,"1\t1\t0\t0\t0\t1\t0\t1\t0\t0\t0\t0\t0");
        Verify(690,"");

        // A low-slot guard cannot make the returning high-slot guard look
        // continuously present. Both slots would share a single-word bit.
        backup.Health=0;
        extra.Pilot=false;
        extra.Id=guard.Id-64;
        extra.Goal=at;
        guard.Health=0;
        log.Step(g);
        guard.Health=100;
        guard.Eye=at+new V(700,0,0);
        log.Step(g);
        Verify(690,"2\t2\t0\t0\t0\t2\t0\t0\t0\t0\t0\t0\t0");
        guard.Eye=at+new V(640,0,0);
        log.Step(g);
        Verify(690,"1\t1\t0\t0\t0\t1\t0\t1\t0\t0\t0\t0\t0");
    }
}
