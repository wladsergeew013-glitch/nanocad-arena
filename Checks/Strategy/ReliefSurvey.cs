namespace CadDustLab;

public sealed partial class Combat
{
    // Only the headless duel runner attaches this observer. It never feeds
    // decisions back to the simulation or writes any human player's data.
    private ReliefSurvey[]? reliefSurveys;
    partial void ObserveReceipt(bool east,Payment item)=>reliefSurveys?[east?1:0].Spend(item);

    private sealed class ReliefSurvey(bool east)
    {
        internal const string Header="map\tstart\tfaction\tseed\tside\tperiod\tretreats\treached\tstation_target\tstation_reached\tstation_recovered\tstation_attacked\trecovered\tattacked\tdown\tother\tongoing\tbuilder_orders\tbuilder_cash\tbuilder_energy\tbuilder_metal\tinfantry_orders\tinfantry_cash\tpaid_hulls\thull_cash\thull_energy\tbefore_station_early_down\tbefore_station_late_down\tbefore_station_other\tbefore_station_active\tretargeted";
        private sealed class Trip
        {
            public bool Active,Station,Reached,Visited,Monitor,Changed;
            public int Deaths;
            public double ReturnAt,StationAt;
        }

        private readonly Trip?[] visits=new Trip?[BattleSize.Max+1];
        private int starts,arrivals,stationTargets,stationVisits,stationRecovered,stationAttacks,
            recovered,attacks,down,other,ongoing,builds,construction,metal,orders,infantry,hulls,vehicles;
        private int earlyDown,lateDown,diverted,approach,retargeted;
        private double bill,engine;
        public void Spend(Payment p)
        {
            if(p.Kind==Purchase.Vehicle){hulls++;vehicles+=p.Influence;engine+=p.Energy;}
            else if(p.Kind==Purchase.Infantry){orders++;infantry+=p.Influence;}
            else if(p.Worker>0&&p.Kind!=Purchase.Reclaim)
            {
                builds++;construction+=p.Influence;bill+=p.Energy;metal+=p.Metal;
            }
        }
        public void Step(Combat sim)
        {
            int gear=sim.BaseFor(east).Gear;
            foreach(var b in sim.Bots)
                if(b.IsCt==east)Sample(b,sim.Time,gear);
        }
        internal void Sample(Bot b,double time,int gear)
        {
            var v=visits[b.Id];
            if(v==null)
            {
                if(!b.FallingBack||!b.Alive)return;
                visits[b.Id]=v=new Trip();
            }
            // A replacement in the same slot cannot finish its predecessor's trip.
            if(b.Deaths!=v.Deaths||!b.Alive)
            {
                if(v.Active)
                {
                    bool lost=b.Deaths!=v.Deaths||b.Health<=0;
                    if(lost)down++;
                    else other++;
                    if(v.Station&&!v.Visited)
                    {
                        approach--;
                        if(!lost)diverted++;
                        else if(time-v.StationAt<=2.00001)earlyDown++;
                        else lateDown++;
                    }
                    ongoing--;
                }
                v.Active=v.Monitor=false;
                if(!b.Alive)return;
            }
            if(b.FallingBack)
            {
                if(!v.Active)
                {
                    starts++;ongoing++;v.Active=true;v.Deaths=b.Deaths;
                    v.Monitor=v.Station=v.Reached=v.Visited=v.Changed=false;
                }
                if(!v.Station&&b.RefugeKind==Refuge.Station)
                {v.Station=true;v.StationAt=time;stationTargets++;approach++;}
                if(v.Station&&!v.Visited&&!v.Changed&&b.RefugeKind!=Refuge.Station)
                {v.Changed=true;retargeted++;}
                if(!v.Reached&&b.Resting){v.Reached=true;arrivals++;}
                if(!v.Visited&&b.Resting&&b.RefugeKind==Refuge.Station){v.Visited=true;stationVisits++;approach--;}
                return;
            }
            if(v.Active)
            {
                v.Active=false;ongoing--;
                if(v.Station&&!v.Visited){approach--;diverted++;}
                if(b.Health<.70*(100+gear*10)){other++;return;}
                recovered++;if(v.Visited)stationRecovered++;
                v.Monitor=true;v.ReturnAt=time;
            }
            if(v.Monitor&&Math.Max(b.FiredAt,Math.Max(b.SlashAt,b.ReleasedAt))>=v.ReturnAt)
            {
                attacks++;if(v.Visited)stationAttacks++;
                v.Monitor=false;
            }
        }
        internal string Row(string prefix,string period)
        {
            if(starts!=recovered+down+other+ongoing||attacks>recovered||stationAttacks>stationRecovered||
               stationTargets!=stationVisits+earlyDown+lateDown+diverted+approach||
               stationRecovered>stationVisits||stationVisits>stationTargets||stationVisits>arrivals)
                throw new InvalidOperationException("Inconsistent retreat outcomes");
            return FormattableString.Invariant($"{prefix}\t{(east?"E":"W")}\t{period}\t{starts}\t{arrivals}\t{stationTargets}\t{stationVisits}\t{stationRecovered}\t{stationAttacks}\t{recovered}\t{attacks}\t{down}\t{other}\t{ongoing}\t{builds}\t{construction}\t{bill:R}\t{metal}\t{orders}\t{infantry}\t{hulls}\t{vehicles}\t{engine:R}\t{earlyDown}\t{lateDown}\t{diverted}\t{approach}\t{retargeted}");
        }
    }

    private static void CheckReliefSurvey()
    {
        var survey=new ReliefSurvey(false);
        var b=new Bot{Id=BattleSize.Max,Health=15,RefugeKind=Refuge.Station};
        survey.Sample(b,1,0);
        b.Resting=true;survey.Sample(b,2,0);survey.Sample(b,3,0);
        b.Health=70;b.Resting=false;b.RefugeKind=Refuge.None;b.FiredAt=3;
        survey.Sample(b,4,0);
        b.FiredAt=5;survey.Sample(b,5,0);survey.Sample(b,6,0);
        b.Health=20;b.RefugeKind=Refuge.Depot;survey.Sample(b,7,0);
        b.Deaths++;b.Health=100;b.RefugeKind=Refuge.None;b.FiredAt=8;survey.Sample(b,8,0);
        b.Health=10;b.RefugeKind=Refuge.Station;survey.Sample(b,9,0);
        b.RefugeKind=Refuge.None;survey.Sample(b,10,0);
        b.RefugeKind=Refuge.Flag;survey.Sample(b,11,0);
        survey.Spend(new Payment(1,Purchase.Vehicle,1,500,40,0,true));
        survey.Spend(new Payment(5,Purchase.Station,0,200,6,0,true){Worker=2,Metal=50});
        survey.Spend(new Payment(6,Purchase.Infantry,1,105,0,0,true));
        survey.Spend(new Payment(7,Purchase.Reclaim,1,0,0,0,true){Worker=2,Metal=-25});
        string actual=survey.Row("test","end");
        if(actual!="test\tW\tend\t4\t1\t2\t1\t1\t1\t1\t1\t1\t1\t1\t1\t200\t6\t50\t1\t105\t1\t500\t40\t0\t0\t1\t0\t0")
            throw new InvalidOperationException("Relief totals "+actual);
        b.RefugeKind=Refuge.Station;survey.Sample(b,12,0);
        b.Health=0;survey.Sample(b,14,0);
        b.Health=19;survey.Sample(b,18,0);
        b.RefugeKind=Refuge.Depot;survey.Sample(b,20,0);
        b.Health=0;survey.Sample(b,21,0);
        b.Health=22;b.RefugeKind=Refuge.Station;survey.Sample(b,25,0);
        if(!survey.Row("test","end").EndsWith("\t1\t1\t1\t1\t1",StringComparison.Ordinal))
            throw new InvalidOperationException("Incomplete and diverted station routes");
    }
}
