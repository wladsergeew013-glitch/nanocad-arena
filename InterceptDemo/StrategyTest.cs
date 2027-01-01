using System.Diagnostics;
namespace CadDustLab;

public sealed partial class Combat
{
    // One idle player, same seed and tick as --verify. Record a censored match at
    // the time limit rather than invent a winner. This does not measure paint FPS.
    private bool controlRoute;
    private sealed class ArmySurvey
    {
        private readonly bool east;
        private int steps,live,foot,pilots,held,near,stations,starved,gaps,quick,previous;
        private double began=-1,delay,auto=-1,heavy=-1;
        public ArmySurvey(bool east)=>this.east=east;
        public void Step(Combat sim)
        {
            var b=sim.BaseFor(east);
            int side=east?-1:1;
            steps++;
            stations+=b.Generator;
            held+=Held(sim.sectors,side);
            foreach(var unit in sim.Bots)
            {
                if(unit.IsCt!=east)continue;
                if(unit.Pilot)pilots++;
                if(!unit.Alive)continue;
                foot++;
                foreach(var post in sim.sectors)
                    if(Across(unit.Eye,post.Center)<=300){near++;break;}
            }
            int deployed=0;
            foreach(var v in b.Vehicles)
            {
                if(v.Unit==0)continue;
                deployed++;
                if(v.Unit is 2 or 4&&heavy<0)heavy=sim.Remaining;
            }
            live+=deployed;
            if(auto<0&&sim.Equipped(b))auto=sim.Remaining;
            // Time from losing the last chassis until the next paid rollout.
            if(deployed==0&&previous>0)began=sim.Remaining;
            if(began>=0&&deployed>0)
            {
                double d=sim.Remaining-began;
                delay+=d;gaps++;
                if(d<10)quick++;
                began=-1;
            }
            previous=deployed;
            if(deployed==0&&b.Generator!=0&&b.Power<Energy[7])starved++;
        }
        public string Row(Combat g,string period)
        {
            var b=g.BaseFor(east);
            var f=b.HQ.GridAccount;
            if(Math.Abs(30+f.Produced+f.Battery+f.Refunded-f.Spent-b.Power)>.001)
                throw new InvalidOperationException($"Power imbalance at {period} east={east}");
            // Initial buggy, paid production and free reserve lines share losses.
            if(1+f.Built+f.ReserveBuilt-f.Destroyed!=previous)
                throw new InvalidOperationException($"Fleet imbalance at {period} east={east}: 1+{f.Built}+{f.ReserveBuilt}-{f.Destroyed} != {previous}");
            double Mean(int n)=>n/(double)Math.Max(steps,1);
            return FormattableString.Invariant($"{(east?"E":"W")}\t{period}\t{g.Remaining:F2}\t{f.Produced:F2}\t{f.Battery:F2}\t{f.Spent:F2}\t{f.Factory:F2}\t{f.Modules:F2}\t{f.Refunded:F2}\t{b.Power:F2}\t{f.Built}\t{f.Destroyed}\t{Mean(live):F3}\t{Mean(foot):F3}\t{Mean(held):F3}\t{Mean(pilots):F3}\t{Mean(near):F3}\t{Mean(stations):F3}\t{starved*.08:F2}\t{delay:F2}\t{gaps}\t{quick}\t{auto:F2}\t{heavy:F2}\t{f.ReserveBuilt}\t{previous}");
        }
    }
    // Observational counters only. Don't sample the random stream, change
    // decisions or include individual player data in synthetic duel reports.
    // Only the synthetic match runner attaches observers. Stage events until
    // Step so the tick crossing 180 or 690 is counted in the new phase.
    private FrontSurvey[]? fieldSurveys;
    partial void ObserveWave(bool east,WaveExit source)=>fieldSurveys?[east?1:0].Wave(source);
    private TextWriter? constructionLog;
    private string? matchKey;
    partial void ObserveBuild(bool east,Purchase kind,int slot)
    {
        constructionLog?.WriteLine(FormattableString.Invariant($"{matchKey}\t{(east?"E":"W")}\t{Remaining:F2}\t{kind}\t{slot}"));
    }
    partial void ObserveAid(bool east,AidSource source,int id,double amount)
    {
        if(amount>0)fieldSurveys?[east?1:0].Received(source,id,amount);
    }

    private sealed class FrontSurvey
    {
        private readonly bool east;
#if STRATEGY_LAB
        public readonly GateStudy Gates=new();
#endif
        private readonly int[] waves=new int[(int)WaveExit.Fallback+1];
        private readonly int[] waveTick=new int[(int)WaveExit.Fallback+1];
        private readonly double[] care=new double[(int)AidSource.Medic+1];
        private readonly double[] careTick=new double[(int)AidSource.Medic+1];
        private bool hasEvents;
        private Formation patients;
        private int treatedTicks;
        public void Wave(WaveExit via){waveTick[(int)via]++;hasEvents=true;}
        public void Received(AidSource source,int id,double amount)
        {
            careTick[(int)source]+=amount;
            hasEvents=true;
            if(source is AidSource.Ward or AidSource.Flag or AidSource.Crate or AidSource.Relay or AidSource.Station or AidSource.Depot or AidSource.Medic)
            {
                if(id is <1 or >BattleSize.Max)throw new InvalidOperationException("Unexpected patient slot");
                patients|=Formation.Member(id);
            }
        }
        private int steps,open,contested,exposed,guardDown,guardCrew,guardNear,reinforcing,inZone,
            attacking,enemyZone,held,roster,foot,dead,kills,losses,prism,scouts;
        private int ownedFlanks,safeFlanks,safeTicks,footTicks,lowHpTicks,plantTicks;
        private int previousKills,previousDeaths,previousPrism;
        public FrontSurvey(bool east)=>this.east=east;
        public void Step(Combat sim)
        {
            if(hasEvents)
            {
                for(int i=0;i<waves.Length;i++){waves[i]+=waveTick[i];waveTick[i]=0;}
                for(int i=0;i<care.Length;i++){care[i]+=careTick[i];careTick[i]=0;}
                treatedTicks+=System.Numerics.BitOperations.PopCount(patients.Low)+System.Numerics.BitOperations.PopCount(patients.High);
                patients=0;hasEvents=false;
            }
            steps++;
            int side=east?-1:1;
            int owned=0,safe=0,footNow=0,lowNow=0;
            foreach(var s in sim.sectors)
            {
                if(!Sector.IncomePoint(s.Id))continue;
                if(s.Owner==side)owned++;
                if(sim.SafeSector(s.Id,east))safe++;
            }
            ownedFlanks+=owned;safeFlanks+=safe;
            if(safe!=0)safeTicks++;
            // Collective only: a live assembly plant outside enemy reach. No landing check.
            if(east&&sim.factory is {} plant&&!sim.Threat(plant,true,190))plantTicks++;
            var gate=sim.sectors[Strongholds.Gate(east)];
            var other=sim.sectors[Strongholds.Gate(!east)];
            held+=Held(sim.sectors,side);
            bool unsafeGate=gate.Contested||gate.Owner==-side;
            if(unsafeGate)contested++;
            if(gate.Owner==-side)open++;
            int near=0,nowKills=0,nowDeaths=0,nowPrism=0;
            foreach(var b in sim.Bots)
            {
                if(b.IsCt!=east)continue;
                roster++;nowKills+=b.Kills;nowDeaths+=b.Deaths;
                if(sim.SpecialtyOf(b)==Specialty.Prism){nowPrism+=b.Kills;if(b.Alive)scouts++;}
                if(!b.Alive){if(!b.Pilot)dead++;if(b.Role==1){if(b.Pilot)guardCrew++;else guardDown++;}continue;}
                foot++;footNow++;
                if(b.Health<=65)lowNow++;
                if(other.Contains(b.Eye))enemyZone++;
                if(other.Contains(b.Goal)||b.Covering==other.Id)attacking++;
                if(!unsafeGate)continue;
                if(gate.Contains(b.Goal)||b.Covering==gate.Id)reinforcing++;
                if(gate.Contains(b.Eye))inZone++;
                if(Across(gate.Center,b.Eye)>340)continue;
                near++;if(b.Role==1)guardNear++;
            }
            if(unsafeGate&&near==0)exposed++;
#if STRATEGY_LAB
            Gates.Sample(sim,east,gate,unsafeGate&&near==0);
#endif
            footTicks+=footNow;lowHpTicks+=lowNow;
            kills+=nowKills-previousKills;losses+=nowDeaths-previousDeaths;prism+=nowPrism-previousPrism;
            previousKills=nowKills;previousDeaths=nowDeaths;previousPrism=nowPrism;
        }
        public void Write(StreamWriter output,StreamWriter flanks,string prefix,int phase,TextWriter? returns=null,TextWriter? support=null)
        {
            if(steps==0)return;
            output.WriteLine(prefix+"\t"+(east?"E":"W")+"\t"+phase+"\t"+string.Join("\t",new[]{
                steps,open,contested,exposed,guardDown,guardCrew,guardNear,reinforcing,inZone,
                attacking,enemyZone,held,roster,foot,dead,kills,losses,prism,scouts}));
            flanks.WriteLine(prefix+"\t"+(east?"E":"W")+"\t"+phase+"\t"+string.Join("\t",new[]{
                steps,ownedFlanks,safeFlanks,safeTicks,footTicks,lowHpTicks,plantTicks}));
            returns?.WriteLine(prefix+"\t"+(east?"E":"W")+"\t"+phase+"\t"+waves.Sum()+"\t"+string.Join("\t",waves));
            support?.WriteLine(prefix+"\t"+(east?"E":"W")+"\t"+phase+"\t"+treatedTicks+"\t"+
                string.Join("\t",care.Select(v=>v.ToString("R",System.Globalization.CultureInfo.InvariantCulture))));
            Array.Clear(waves,0,waves.Length);
            Array.Clear(care,0,care.Length);treatedTicks=0;
            steps=open=contested=exposed=guardDown=guardCrew=guardNear=reinforcing=inZone=
                attacking=enemyZone=held=roster=foot=dead=kills=losses=prism=scouts=0;
            ownedFlanks=safeFlanks=safeTicks=footTicks=lowHpTicks=plantTicks=0;
        }
    }

    internal static void StrategyTest(string folder,bool equal,bool control,int seed=16044,Action<Combat>? configure=null)
    {
        Directory.CreateDirectory(folder);
        using var report=new StreamWriter(Path.Combine(folder,"strategy.tsv"),false);
        report.AutoFlush=true;
        using var power=new StreamWriter(Path.Combine(folder,"economy.tsv"),false){AutoFlush=true};
        power.WriteLine("map\tstart\tfaction\tseed\tside\tperiod\tseconds\tproduced\tbattery\tspent\tvehicles\tmodules\trefund\tbalance\tbuilt\tlost\tlive_avg\tfoot_avg\tflag_avg\tpilot_avg\tinfantry_at_flags\tgrid_avg\tpower_starved_s\tproduction_gap_s\tgaps\tquick_refits\tautopilot_at_s\tfirst_heavy_s\treserve_built\tlive_end");
        using var front=new StreamWriter(Path.Combine(folder,"front.tsv"),false){AutoFlush=true};
#if STRATEGY_LAB
        using var gates=new StreamWriter(Path.Combine(folder,"gates.tsv"),false);
        gates.WriteLine(GateStudy.Header);
        using var relief=new StreamWriter(Path.Combine(folder,"relief.tsv"),false){AutoFlush=true};
        relief.WriteLine(ReliefSurvey.Header);
#endif
        front.WriteLine("map\tstart\tfaction\tseed\tside\tfrom_s\tsteps\topen\tunsafe\tno_response\tguard_down\tguard_crew\tguard_near\tresponding\tinside\tattacking\tat_enemy\theld\troster\tfoot\tdead\tkills\tlosses\tprism_kills\tscouts");
        using var flanks=new StreamWriter(Path.Combine(folder,"flanks.tsv"),false){AutoFlush=true};
        using var returns=new StreamWriter(Path.Combine(folder,"returns.tsv"),false){AutoFlush=true};
        returns.WriteLine("map\tstart\tfaction\tseed\tside\tfrom_s\ttotal\trear\tplant\tB\tC\tF\tG\tcrew\tfallback");
        using var support=new StreamWriter(Path.Combine(folder,"support.tsv"),false){AutoFlush=true};
        using var builds=new StreamWriter(Path.Combine(folder,"construction.tsv"),false);
        builds.WriteLine("map\tstart\tfaction\tseed\tside\tseconds\tkind\tslot");
        support.WriteLine("map\tstart\tfaction\tseed\tside\tfrom_s\ttreated_ticks\tward_hp\tflag_hp\tcrate_hp\trelay_hp\trevives\tservice_hull\trelay_hull\tstation_hp\tdepot_hp\tmedic_hp");
        flanks.WriteLine("map\tstart\tfaction\tseed\tside\tfrom_s\tsteps\towned_flanks\tsafe_flanks\tsafe_ticks\tfoot_ticks\tlow_hp_ticks\tplant_ticks");
        using var traffic=new StreamWriter(Path.Combine(folder,"fleets.tsv"),false){AutoFlush=true};
        traffic.WriteLine("map\tstart\tfaction\tside\tempty_s\tcrew_s\tdelay_s\toncoming_s\tdetours\tshield_s\tsector_s\tautopilot_s");
        report.WriteLine("map\tstart\tfaction\ttime_s\tfinal\tflags\tkills\tdeaths\trepeats\tmove_pct\tsite_pct\thouse_pct\twatch_pct\twest_hp\teast_hp\twall_ms");
        foreach(var map in new[]{ArenaDefinition.Glacier,ArenaDefinition.Port})
        {
            var scene=Scene.Load(map);
            foreach(int count in equal?new[]{4,6,8}:new[]{5,9,15})
            foreach(var side in new[]{Team.T,Team.CT})
            {
                var sim=new Combat(scene,true,new CombatPreferences(equal?count+1:count,1,4,10,side,UiLanguage.English,false),seed);
                configure?.Invoke(sim);
                sim.controlRoute=control;
                var player=new Player(scene);
                if(equal)
                {
                    // The commander stays on the deployment screen. Remove the opposing
                    // spare and compact the ids before spawning, not during the match.
                    sim.Bots.Remove(sim.Bots.Last(x=>x.Enemy));
                    for(int i=0;i<sim.Bots.Count;i++)sim.Bots[i].Id=i+1;
                    if(sim.Bots.Count(x=>x.Enemy)!=count/2||sim.Bots.Count!=count)
                        throw new InvalidOperationException("Unequal initial armies");
                }
                sim.RestartRound(player);
                if(equal){sim.Health=0;sim.deadAt=-100;sim.OpenCommand();}
                var timer=Stopwatch.StartNew();
                var recent=new List<(double time,V p,bool ct)>();
                int captures=0,dead=0,repeat=0,move=0,samples=0,site=0,inside=0,watch=0;
                var deaths=new int[BattleSize.Max+1];
                var previous=new int[Sector.Count];
                var west=new ArmySurvey(false);
                var eastArmy=new ArmySurvey(true);
#if STRATEGY_LAB
                var journeys=sim.reliefSurveys=new[]{new ReliefSurvey(false),new ReliefSurvey(true)};
#endif
                void Summary(string period)
                {
#if STRATEGY_LAB
                    foreach(var watchTeam in journeys)relief.WriteLine(watchTeam.Row(sim.matchKey,period));
#endif
                    foreach(var army in new[]{west,eastArmy})
                        power.WriteLine($"{(map.Snow?"Winter":"Port")}\t{count}\t{side}\t{seed}\t"+army.Row(sim,period));
                }
                int phase=0;
                sim.constructionLog=builds;
                sim.matchKey=$"{(map.Snow?"Winter":"Port")}\t{count}\t{side}\t{seed}";
                var sentries=sim.fieldSurveys=new[]{new FrontSurvey(false),new FrontSurvey(true)};
                void FlushFront()
                {
                    foreach(var army in sentries)
                    {
#if STRATEGY_LAB
                        army.Gates.Flush(gates,sim.matchKey,phase);
#endif
                        army.Write(front,flanks,sim.matchKey,phase,returns,support);
                    }
                }
                bool sampled=false;
                for(int i=0;i<22500&&!sim.MatchComplete;i++)
                {
                    sim.Advance(player,default,.08);
                    if(!sim.CanFight&&!sim.MatchComplete)continue;
                    int window=sim.Remaining>=690?690:sim.Remaining>=180?180:0;
                    if(window!=phase){FlushFront();phase=window;}
                    foreach(var army in sentries)army.Step(sim);
#if STRATEGY_LAB
                    foreach(var watchTeam in journeys)watchTeam.Step(sim);
#endif
                    west.Step(sim);eastArmy.Step(sim);
                    if(!sampled&&sim.Remaining>=180){Summary("180");sampled=true;}
                    foreach(var s in sim.sectors)
                    {
                        if(s.Owner!=0&&s.Owner!=previous[s.Id])captures++;
                        previous[s.Id]=s.Owner;
                    }
                    foreach(var b in sim.Bots)
                    {
                        if(deaths[b.Id]!=b.Deaths)
                        {
                            deaths[b.Id]=b.Deaths;dead++;
                            recent.RemoveAll(x=>sim.Time-x.time>15);
                            if(recent.Any(x=>x.ct==b.IsCt&&(x.p-b.Eye).Length<180))repeat++;
                            recent.Add((sim.Time,b.Eye,b.IsCt));
                        }
                        if(!b.Alive||i%4!=0)continue;
                        samples++;
                        if(b.Speed>=20)move++;
                        foreach(var s in sim.sectors)if(s.Contains(b.Eye)){site++;break;}
                        foreach(var r in scene.Rooms)
                            if(b.Eye.X>r.X+18&&b.Eye.X<r.Right-18&&b.Eye.Y>r.Y+18&&b.Eye.Y<r.Top-18&&b.Eye.Z<134){inside++;break;}
                        if(sim.Posted(b))watch++;
                    }
                }
                FlushFront();
                builds.Flush();
                Summary("end");
                if(equal&&!sim.Dead)throw new InvalidOperationException("Observer entered the match");
                foreach(bool east in new[]{false,true})
                    traffic.WriteLine($"{(map.Snow?"Winter":"Port")}\t{count}\t{side}\t{(east?"E":"W")}\t"+sim.BaseFor(east).Log.Row());
                int kills=sim.Bots.Sum(b=>b.Kills);
                if(captures==0||kills==0||samples==0)throw new InvalidOperationException("Immobile teams");
                double P(int v)=>100d*v/samples;
                string result=sim.MatchComplete?sim.RoundResult:"LIMIT";
                report.WriteLine(FormattableString.Invariant($"{(map.Snow?"Winter":"Port")}\t{count}\t{side}\t{sim.Time:0.0}\t{result}\t{captures}\t{kills}\t{dead}\t{repeat}\t{P(move):0.0}\t{P(site):0.0}\t{P(inside):0.0}\t{P(watch):0.0}\t{sim.BaseFor(false).Integrity}\t{sim.BaseFor(true).Integrity}\t{timer.ElapsedMilliseconds}"));
            }
        }
    }
}
