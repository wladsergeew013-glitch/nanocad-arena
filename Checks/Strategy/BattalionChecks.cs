namespace CadDustLab;
public sealed partial class Combat
{
    // One static arrangement per map. No game loop, FPS benchmark or extra client.
    private static int CheckFormation()
    {
        int count=0;
        void Require(bool good,string message)
        {
            if(!good)throw new InvalidOperationException($"Formation / #{count+1} {message}");
            count++;
        }
        Require(BattleSize.Change(15,1,false,127)==23&&BattleSize.Change(23,-1,false,127)==15&&
            BattleSize.Change(15,1,true,127)==15&&BattleSize.Change(123,1,false,127)==127&&
            BattleSize.Change(127,-1,false,127)==123&&BattleSize.Change(127,1,false,127)==127,"large solo presets only");
        Require(Tech.RosterSize(127,false)=="64 × 64"&&Tech.RosterSize(123,false)=="62 → 64","roster label and ceiling");
        Require(Formation.Member(1)!=Formation.Member(33)&&Formation.Member(1)!=Formation.Member(65)&&
            Formation.Member(127)!=Formation.Member(63)&&Formation.Member(128)==0,"independent ids");
        foreach(var map in new[]{ArenaDefinition.Port,ArenaDefinition.Glacier})
        {
            var scene=Scene.Load(map);
            if(map.Snow)
            {
                foreach(var team in new[]{Team.T,Team.CT})
                foreach(bool resize in new[]{false,true})
                {
                    var pilot=new Player(scene);
                    var opening=new Combat(scene,true,new CombatPreferences(resize?15:127,1,4,10,team,UiLanguage.English,false),16044);
                    opening.RestartRound(pilot,true);
                    if(resize)
                    {
                        scene.UpdateBreaches(new BreachView[scene.BreachSites.Length]);
                        opening.SetBotCount(127,pilot);
                    }
                    Require(opening.Bots.Count==127&&scene.CollisionWalls.Length>=6,"restored walls in large match");
                    foreach(var b in opening.Bots)
                        Require(scene.CanOccupy(b.Home)&&scene.CanOccupy(b.Eye),$"initial position / {team} resize={resize} #{b.Id} {b.Eye}");
                }
            }
            bool east=map.Snow;
            var player=new Player(scene);
            var g=new Combat(scene,true,new CombatPreferences(east?123:127,1,4,10,east?Team.CT:Team.T,UiLanguage.English,false),185);
            g.RestartRound(player,true);
            if(east)
            {
                foreach(bool ally in new[]{true,false})
                {
                    var team=ally?g.home:g.rival;
                    team.HQ.Lab=3;team.Science=200;
                    g.Study(team,3,ally);
                    g.ExpandForce(team,ally);
                    Require(team.HQ.Additions==1,"reinforcements respect the production interval");
                    g.Time+=6.1;g.ExpandForce(team,ally);
                }
            }
            Require(g.Bots.Count==127&&g.Bots.Count(b=>b.Enemy)==64&&g.Squad().Count()==63,"127 bots plus the commander");
            foreach(bool ct in new[]{true,false})
            {
                var faction=g.BaseFor(ct);
                var soldiers=g.Bots.Where(b=>b.IsCt==ct).ToArray();
                Require(soldiers.Select(b=>b.SquadSlot).Distinct().Count()==soldiers.Length,"no aliased roster slots");
                Require(soldiers.All(b=>b.Alive&&scene.CanOccupy(b.Home)),"walkable positions");
                Require(g.InfantryUse(faction)<=g.InfantryCap(faction),"valid starting weight");
                Require(g.Recruit(ct==east,3)==0,"cap stops further manpower");
            }
            var homes=g.Bots.Select(b=>b.Home).Append(player.Eye).ToArray();
            Require(homes.Distinct().Count()==128,"separate deployment positions");
            var roster=g.Squad().ToArray();
            g.OpenCommand();g.Command('R');g.Command('1');
            Require(g.selection==roster[0].Id&&g.SquadPages==7,"seven command pages");
            g.Command('Z');g.Command('9');
            Require(g.selection==roster[^1].Id&&g.squadPage==6,"last unit selectable");
            var pins=g.LandingPins();
            var markers=roster.Skip(54).Select(b=>g.Badge(b,pins)).ToArray();
            Require(markers.All(a=>markers.Count(b=>(a-b).Length<25)==1),"separate last-page badges at staging");
            foreach(var unit in roster.Skip(54))
            {
                g.pointer=g.Badge(unit,pins);
                Require(g.MemberAtPointer()==unit,"mouse chooses the displayed soldier");
            }
            var set=Bit(roster[0])|Bit(roster[32])|Bit(roster[^1]);
            g.SelectGroup(set);g.UseGroup(1,true);g.ClearGroup();g.UseGroup(1,false);
            var panel=g.Snapshot();
            Require(panel.Field.Squad.Length==63&&panel.Field.GroupMask(1)==set&&
                panel.Field.Squad.Count(s=>panel.Field.Chosen(s.Id))==3,"multi-page control group");
            Require(panel.Strength(true) is {Count:64,Limit:64}&&panel.Strength(false) is {Count:64,Limit:64},"score ceiling");
            g.CloseMenu();g.score=true;
            Require(g.ScrollScores('Z')&&g.ScorePages==7&&g.scorePage==6,"score wraps to last page");
            var last=SquadBoard.Draw(g.Snapshot(),map);
            Require(last.Labels.Any(t=>t.Text.Contains("7 / 7")),"score page published");
            var sample=homes.Where((v,i)=>i%19==0).Append(new V(-3270,-1550,1800)).Append(new V(2560,640,64.03));
            foreach(var p in sample)
            {
                int reference=scene.Navigation.Areas.Values.MinBy(a=>(a.Closest(p)-p).Length)!.Id;
                Require(scene.Navigation.Nearest(p).Id==reference,"fast nearest-area query agrees with exhaustive scan");
            }
            foreach(var b in g.Bots){g.RequestPath(b);g.RequestPath(b);}
            Require(g.routes.Count==127,"one path request per actor");
            g.AssembleMarch(.016,true);
            Require(g.routes.Count<=125&&g.routes.Count>0,"bounded route processing");
            Require(g.activeColumns.Sum(list=>list.Count)==127,"spatial steering index");
            Console.WriteLine($"PASS {(east?"Glacier":"Port")} 64 vs 64, 128 placements, {panel.Field.Squad.Length} allies, {count} cumulative assertions");
        }
        return 0;
    }
}
