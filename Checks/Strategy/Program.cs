namespace CadDustLab;

public sealed partial class Combat
{
    private bool trialCollectiveFlanks;

    // Match the desktop duel runner. With no arguments only the fast checks run.
    static int Main(string[] args)
    {
        if((args.Length==2||args.Length==3&&args[2]=="--collective-flanks")&&int.TryParse(args[1],out int seed))
        {
            StrategyTest(args[0],true,false,seed,g=>g.trialCollectiveFlanks=args.Length==3);
            return 0;
        }
        if(args.Length!=0){Console.Error.WriteLine("Strategy [NEW_DIRECTORY SEED [--collective-flanks]]");return 2;}
        foreach(var map in new[]{ArenaDefinition.Port,ArenaDefinition.Glacier})
        {
            var scene=Scene.Load(map);
            foreach(bool east in new[]{false,true})
            {
                CheckFlanks(scene,east);
                CheckWaves(scene,east,false);
                CheckWaves(scene,east,true);
                CheckRecovery(scene,east);
                CheckSites(scene,east);
                CheckOutpost(scene,east,true);
                CheckOutpost(scene,east,false);
            }
        }
        Console.WriteLine("PASS flanks, return sites, healing, revivals, repairs, engineer sites and budgets / both maps and factions");
        return 0;
    }

    static void CheckFlanks(Scene scene,bool east)
    {
        var g=new Combat(scene,true);
        g.RestartRound(new Player(scene));
        g.Health=0;
        g.Bots.Clear();
        int side=east?-1:1;
        // A, D and E must be ignored. B and C are safe, F is contested, G is hostile.
        for(int i=0;i<7;i++)g.sectors[i]=new(i,i==6?-side:side,0,i==5);
        var plant=Sector.Location(4);
        g.factory=plant;
        var rear=Strongholds.Rear(east);
        void Add(int hp,bool pilot=false,bool taken=false) =>
            g.Bots.Add(new Bot{IsCt=east,Health=hp,Pilot=pilot,Taken=taken,Eye=rear});
        Add(65);Add(66);Add(0);Add(12,pilot:true);Add(10,taken:true);
        var enemy=new Bot{IsCt=!east,Eye=Sector.Location(6),Health=30};
        g.Bots.Add(enemy);
        var survey=new FrontSurvey(east);
        using var buffer=new MemoryStream();
        using var writer=new StreamWriter(buffer);
        string prefix="test\t4\tT\t16044";
        void Flush(int phase,string expected)
        {
            survey.Write(StreamWriter.Null,writer,prefix,phase);
            writer.Flush();
            string actual=System.Text.Encoding.UTF8.GetString(buffer.ToArray()).TrimEnd();
            if(actual!=expected)throw new InvalidOperationException($"Expected [{expected}], got [{actual}]");
            buffer.SetLength(0);
        }
        string start=prefix+(east?"\tE":"\tW");
        Flush(0,"");
        survey.Step(g);
        enemy.Eye=Sector.Location(1); // B unsafe despite nominal ownership.
        survey.Step(g);
        Flush(0,start+"\t0\t2\t6\t3\t2\t4\t2\t"+(east?2:0));
        enemy.Eye=plant;
        g.sectors[1]=g.sectors[1] with {Contested=true};
        g.sectors[2]=g.sectors[2] with {Owner=0};
        survey.Step(g);
        Flush(180,start+"\t180\t1\t2\t0\t0\t2\t1\t0");
        g.factory=null;
        g.Bots.Clear();
        survey.Step(g);
        Flush(690,start+"\t690\t1\t2\t0\t0\t0\t0\t0");
    }
}
