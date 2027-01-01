namespace CadDustLab;

public sealed partial class Combat
{
    // Use real facilities and real health caps. Only one soldier needs care.
    private static void CheckRecovery(Scene scene,bool east)
    {
        void Require(bool ok,string part)
        {
            if(!ok)throw new InvalidOperationException($"Care / {(scene.Arena.Snow?"Winter":"Port")} / {(east?"E":"W")} / {part}");
        }
        var g=new Combat(scene,true,new CombatPreferences(9,1,4,10,east?Team.CT:Team.T,UiLanguage.English,false),16044);
        var player=new Player(scene);
        g.RestartRound(player,true);
        g.Time=g.freezeEnds+1;
        g.Health=0;
        var observers=g.fieldSurveys=new[]{new FrontSurvey(false),new FrontSurvey(true)};
        var survey=observers[east?1:0];
        var unit=g.Squad().First(b=>b.Role==1);
        var medic=g.Squad().First(b=>b.Role==2);
        foreach(var b in g.Bots)b.Eye=Strongholds.Rear(b.IsCt);
        void Flush(int phase,string expected)
        {
            using var support=new StringWriter();
            using var returns=new StringWriter();
            survey.Write(StreamWriter.Null,StreamWriter.Null,"map\t4\tT\t16044",phase,returns,support);
            string row=support.ToString().TrimEnd();
            Require(row.EndsWith("\t"+phase+"\t"+expected+"\t0\t0\t0",StringComparison.Ordinal),row);
            Require(returns.ToString().TrimEnd().EndsWith("\t0\t0\t0\t0\t0\t0\t0\t0\t0",StringComparison.Ordinal),"revive counted as wave");
        }
        const string none="0\t0\t0\t0\t0\t0\t0\t0";
        int side=east?-1:1;
        g.home.Mask|=(1<<15)|(1<<16);
        g.sectors[1]=new(1,side,side,false);
        unit.Eye=Sector.Location(1);
        unit.Health=east?95.5:49;
        var vehicle=g.home;
        vehicle.Position=unit.Eye;
        int limit=HullCapacity(vehicle.Unit);
        vehicle.Hull=limit-7;
        survey.Step(g);
        g.FacilitiesTick();
        Require(unit.Health==(east?98.5:52)&&vehicle.Hull==limit-2,"flag and service increments");
        if(east)
        {
            g.improved=1<<1;
            var saved=scene.Shelters;
            try
            {
                scene.Shelters=new[]{new ShelterWall(default,default,0){Slot=1,Side=-1}};
                g.OutpostTick(player);
            }
            finally{scene.Shelters=saved;}
            Require(vehicle.Hull==limit,"repair capped at remaining hull");
        }
        else
        {
            g.crates.Add(new(unit.Eye-BoxHeight,true,2){Source=unit.Id,Ready=g.Time});
            g.FieldSupport(unit);
            Require(g.crates[0].Uses==1,"aid box charge");
        }
        Require(unit.Health==100,"combined care capped at 100");
        Flush(0,none);
        survey.Step(g);
        // Two sources heal one patient in one step. Count their exact gains only once.
        Flush(180,east?"1\t0\t3\t0\t1.5\t0\t5\t2":"1\t0\t3\t48\t0\t0\t5\t0");
        unit.Health=0;
        unit.DeadAt=g.Time-1;
        unit.Loss=LossKind.Cabin;
        Require(!g.RestoreAt(player,unit,medic.Id),"fatal casualty");
        unit.Loss=LossKind.Ordinary;
        medic.Eye=unit.Eye+new V(0,82,0);
        Require(!g.RestoreAt(player,unit,medic.Id)&&!unit.Alive,"no revival inside a vehicle");
        vehicle.Position=Strongholds.Bay(east);
        Require(g.RestoreAt(player,unit,medic.Id)&&unit.Health==50,"ordinary casualty");
        Require(!g.RestoreAt(player,unit,medic.Id),"repeat revival");
        survey.Step(g);
        Flush(690,"0\t0\t0\t0\t0\t1\t0\t0");
        unit.Eye=new V(400,1700,64);
        unit.Health=95;
        vehicle.Hull=limit;
        g.Time+=2;
        g.FacilitiesTick();
        Require(unit.Health==(scene.Arena.Snow?100:95),"hospital and cap");
        survey.Step(g);
        Flush(690,scene.Arena.Snow?"1\t5\t0\t0\t0\t0\t0\t0":none);
        g.Time+=2;
        g.FacilitiesTick();
        survey.Step(g);
        Flush(690,none);

        // Synthetic simultaneous care across both 64-bit halves. More than
        // one source contributes HP, but never a second patient in this tick.
        for(int id=1;id<=BattleSize.Max;id++)survey.Received(AidSource.Flag,id,1);
        survey.Received(AidSource.Crate,BattleSize.Max,2);
        survey.Step(g);
        Flush(690,$"{BattleSize.Max}\t0\t{BattleSize.Max}\t2\t0\t0\t0\t0");
        survey.Received(AidSource.Flag,64,1);
        survey.Step(g);
        Flush(690,"1\t0\t1\t0\t0\t0\t0\t0");
    }
}
