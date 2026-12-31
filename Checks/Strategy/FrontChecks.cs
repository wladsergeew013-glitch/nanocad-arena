namespace CadDustLab;

public sealed partial class Combat
{
    private static int CheckFront()
    {
        int count=0;
        void Require(bool good,string title)
        {
            if(!good)throw new InvalidOperationException($"Front #{count+1}: {title}");
            count++;
        }
        Require(TacticalView.Width*TacticalView.Height==2d*8640*5376,"twice the playable area");
        Require(FrontSeconds(36960)==924&&FrontSeconds(36967)==924.175,"distinct regular and final ticks");
        Require(Tech.RosterSize(9,false)=="5 → 64"&&Tech.RosterSize(9,true)=="5 × 5","roster options");
        Require(BattleSize.Extra(9,true)==2&&Tech.Places(-1,true)==2&&BattleSize.Extra(1)==0,"network and practice caps");
        Require(Scene.Mist(0x33C482,1100,false)==0x33C482&&Scene.Mist(0x33C482,3200,false)!=0x33C482,"clear near field and mist");
        foreach(double x in new[]{TacticalView.West,TacticalView.East})
        foreach(double y in new[]{TacticalView.South,TacticalView.North})
        {
            var p=new V(x,y,0);
            foreach(bool expanded in new[]{false,true})
            {
                var chart=new TacticalView{Expanded=expanded};
                var icon=chart.Plot(p);
                Require(chart.Inside(icon)&&(chart.At(icon)-new V(Math.Clamp(x,TacticalView.West+38,TacticalView.East-38),
                    Math.Clamp(y,TacticalView.South+38,TacticalView.North-38),64.03)).Length<.01,"overview bounds and playable inset");
            }
        }
        foreach(var map in new[]{ArenaDefinition.Port,ArenaDefinition.Glacier})
        {
            var scene=Scene.Load(map);
            CheckPassages(scene,Require);
            var player=new Player(scene);
            var g=new Combat(scene,true,null,16044);
            g.RestartRound(player,true);
            string tag=map.Snow?"snow":"port";
            bool Flat(V p)=>scene.CanOccupy(p)&&scene.TryGroundAt(p,out var ground)&&(ground-p).Length<1;
            var nav=scene.Navigation;
            var visited=new HashSet<int>();
            var queue=new Queue<int>();
            queue.Enqueue(nav.Nearest(Strongholds.Approach(false)).Id);
            while(queue.TryDequeue(out int id))
            {
                if(!visited.Add(id))continue;
                foreach(var link in nav.Areas[id].Links)queue.Enqueue(link[0]);
            }
            Require(visited.Count==nav.Areas.Count,tag+" connected nav mesh");
            foreach(var p in g.sectors.Select(t=>t.Center).Concat(g.grid.Select(c=>c.Point))
                .Concat(new[]{false,true}.SelectMany(e=>new[]{Strongholds.Approach(e),Strongholds.Bay(e),Strongholds.Rear(e),Strongholds.FlightPad(e)})))
            {
                var cell=nav.Nearest(p);
                Require(Flat(p)&&visited.Contains(cell.Id)&&(cell.Closest(p)-p).Length<35,tag+" accessible exit, sector or pad "+p);
                var view=default(TacticalView);
                Require(TacticalView.Contains(view.Plot(p))&&Across(view.At(view.Plot(p)),p)<1,tag+" command map inverse "+p);
            }
            foreach(bool east in new[]{false,true})
            for(int slot=0;slot<BattleSize.TeamLimit;slot++)
            {
                var lane=AssaultLane(east,slot);
                var gate=g.sectors[Strongholds.Gate(east)];
                Require(!gate.Contains(lane)&&Flat(lane)&&Across(lane,Strongholds.Approach(east))<180&&
                    scene.Trace(lane,Strongholds.Beacon(east))>.999,
                    $"{tag} unobstructed assault lane {slot} outside gate {gate.Name} at {lane}");
            }
            if(map.Snow)
            {
                var sentries=new Combat(scene,true,null,16044);
                sentries.RestartRound(player,true);
                foreach(bool east in new[]{false,true})
                {
                    int id=Strongholds.Gate(east),owner=east?-1:1;
                    var post=sentries.Bots.Single(b=>b.IsCt==east&&b.SquadSlot==3);
                    sentries.sectors[id]=new(id,owner,owner,false);
                    sentries.Decide(post);
                    V flag=Sector.Location(id);
                    Require(post.Watch>=0&&Flat(post.Goal)&&scene.Trace(post.Goal,flag)>.999&&
                        nav.Path(post.Eye,post.Goal).Count>0,tag+" accessible watch with a clear view of "+id);
                    post.Eye=post.Goal;
                    sentries.sectors[id]=sentries.sectors[id] with{Contested=true};
                    sentries.Decide(post);
                    Require(post.Watch<0&&sentries.sectors[id].Contains(post.Goal),
                        tag+" guard leaves window on alarm at "+id);
                }
            }
            foreach(var node in g.grid)
            foreach(int radius in new[]{54,110})
            for(int i=0;i<12;i++)
                Require(Flat(node.Point+Heading(Math.PI*i/6)*radius),tag+" generator service "+node.Point);
            foreach(var h in new[]{0,85})
            {
                var up=new V(0,0,h);
                var a=Strongholds.Approach(false)+up;var b=Strongholds.Approach(true)+up;
                Require((b-a).Length<Scene.ClipDepth&&scene.Trace(a,b)<.8&&scene.Trace(b,a)<.8,
                    tag+" actual cover blocks base sightline inside the draw volume");
            }
            Require(scene.Trace(Sector.Location(0),Sector.Location(3))<.8,tag+" blocked A-D sightline");
            // Ordinary game, idle player. Keep the two accounts isolated while
            // exercising a failed purchase, the queue, the cooldown and all tiers.
            Require(g.BotCount==9&&g.Bots.Count==9&&g.Bots.Count(b=>!b.Enemy)==4&&g.Bots.Count(b=>b.Enemy)==5,tag+" starting population");
            var home=g.home;
            int first=g.TeamCredits;
            g.Record(1,2,false,"TEST");
            Require(g.TeamCredits==first,"kills do not finance new troops");
            Require(IncomeFor(Array.Empty<Sector>(),1,9,0)==320,"base income covers four basic soldiers per tick");
            Require(!Tech.Eligible(0,18)&&Tech.Eligible(1<<3,18),"reserves depend on logistics");
            home.Science=600;
            g.Study(home,3,true);
            Require(home.Mask==0&&g.TeamCredits==first&&home.Science==600&&g.Bots.Count==9,"no laboratory");
            home.HQ.Lab=1;g.TeamCredits=0;
            g.Study(home,3,true);
            var size=g.Snapshot().Strength(false);
            Require(size is {Count:5,Start:5,Limit:8}&&g.TeamCredits==0&&home.HQ.Additions==0,"no influence, no recruit");
            home.HQ.Training.Add(Troop.Engineer);
            g.TeamCredits=119;g.ExpandForce(home,true);
            Require(g.Bots.Count==9&&home.HQ.Training.Count==1&&g.TeamCredits==119,"manual specialist waits for full pay");
            g.TeamCredits=120;g.Time+=1.1;g.ExpandForce(home,true);
            Require(g.Bots.Count==10&&Deployed(g.Bots.Last())==Troop.Engineer&&g.TeamCredits==0&&home.HQ.Training.Count==0,"one engineer, one payment");
            g.TeamCredits=500;g.Time+=1.5;g.ExpandForce(home,true);
            Require(g.Bots.Count==10&&g.TeamCredits==500,"enlistment interval");
            g.Time+=.2;home.HQ.ReplaceLosses=false;g.ExpandForce(home,true);
            Require(g.Bots.Count==10&&g.TeamCredits==500,"automatic intake paused");
            home.HQ.ReplaceLosses=true;g.autoEconomy=false;g.ExpandForce(home,true);
            Require(g.Bots.Count==10&&g.TeamCredits==500,"player controls budget");
            g.autoEconomy=true;home.HQ.Lab=3;
            foreach(var step in new[]{(3,8),(18,16),(19,32),(20,64)})
            {
                g.Study(home,step.Item1,true);
                Require(g.Snapshot().Strength(false).Limit==step.Item2,"tech limit "+step.Item2);
                for(int i=g.Snapshot().Strength(false).Count;i<step.Item2;i++)
                {
                    g.TeamCredits=1000;g.Time+=1.6;
                    g.ExpandForce(home,true);
                    var b=g.Bots.Last();
                    Require(b.Alive&&!b.Enemy&&g.TeamCredits==1000-Army.Cost(Deployed(b),home.Mask)&&g.Snapshot().Strength(false).Count==i+1,"paid recruitment "+i);
                }
            }
            g.Time+=3;int saved=g.TeamCredits;g.ExpandForce(home,true);
            Require(g.TeamCredits==saved&&g.Bots.Count==68&&g.Snapshot().Strength(true).Count==5&&
                g.Bots.Select(b=>b.Id).Distinct().Count()==68,"cap, unique IDs, rival unaffected");
            g.RestartRound(player,true);
            Require(g.Bots.Count==9&&g.Snapshot().Strength(false) is {Start:5,Count:5,Limit:5}&&g.TeamCredits==first,"restart clears acquired places");
            g.SetBotCount(127,player);
            for(int i=0;i<14*40;i++)g.Advance(player,default,.025);
            foreach(bool east in new[]{false,true})
            {
                var feet=g.Bots.Where(b=>b.IsCt==east&&b.Alive).ToArray();
                int cluster=feet.Max(b=>feet.Count(p=>Across(b.Eye,p.Eye)<=200));
                int north=feet.Count(b=>b.Eye.Y>1232),south=feet.Count(b=>b.Eye.Y<112);
                Require(feet.Length>=45&&Math.Min(north,south)>=8&&feet.Length-north-south>=8&&cluster<=16,tag+" three independent approaches "+cluster);
                Console.WriteLine($"{tag} {(east?"east":"west")} sectors {north}/{feet.Length-north-south}/{south}, cluster {cluster}, nav {visited.Count}.");
            }
        }
        Console.WriteLine($"PASS {count} front, visibility, navigation, deployment and recruitment checks");
        return 0;
    }
}
