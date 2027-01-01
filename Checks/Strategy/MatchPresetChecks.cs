namespace CadDustLab;

public sealed partial class Combat
{
    private static void CheckMatchPresets()
    {
        static void Expect(bool condition,string step)
        {
            if(!condition)throw new InvalidOperationException("Match preset / "+step);
        }
        string temp=Directory.CreateTempSubdirectory("Intercept-match-").FullName;
        string path=Path.Combine(temp,"match.json");
        var mix=new MixLevels(68,45,95,20,34,false);
        try
        {
            Expect(MatchPreset.Read(mix,path)==null,"no saved match");
            foreach(var map in new[]{ArenaDefinition.Port,ArenaDefinition.Glacier,ArenaDefinition.Foundry})
            foreach(var side in new[]{Team.T,Team.CT})
            {
                var prefs=new CombatPreferences(map.Demolition?15:23,3,2,47,side,UiLanguage.English,true);
                var draft=new MatchPlan(map,prefs,MixLevels.Default,true,false){RoundLimit=15,SwitchSides=false,RadioMode=1};
                Expect(MatchPreset.Save(draft,path),"save");
                var before=File.ReadAllText(path);
                Expect(!before.Contains("Mask")&&!before.Contains("Money")&&!before.Contains("Levels"),"lobby choices only");
                var loaded=MatchPreset.Read(mix,path)??throw new InvalidOperationException("Match preset / load");
                Expect(loaded==draft.WithAudio(mix),"round trip and current audio");
                var (_,_,old)=loaded.Create();
                Expect(old.Preferences==prefs&&old.Levels==mix&&old.RoundLimit==15&&!old.SwitchSides,"settings applied");
                old.home.Mask=old.rival.Mask=0xFFFF;
                old.home.Science=1234;old.Money=999;old.home.HQ.Additions=7;old.stock.Grant(CallRules.StrikePass);old.home.HQ.Calls.Player[0]=1000;
                var tune=new ModelMenu(loaded,old.MaxBots,true,loaded);
                Expect(tune.Read(new(Actions:new int[]{'H'}))==MenuChoice.Edit,"open difficulty panel");
                tune.Read(new(Actions:new[]{40,39,40,37,27}));
                Expect(tune.Draft==loaded,"Escape discards combat modifiers");
                tune.Read(new(Dx:137,Dy:-268,Fire:true));
                tune.Read(new(Actions:new[]{40,39,40,37,13}));
                Expect(tune.Draft.TeamSettings.EnemyHealth==110&&tune.Draft.TeamSettings.EnemyDamage==90,"apply combat modifiers");
                Expect(MatchPreset.Save(tune.Draft,path)&&MatchPreset.Read(mix,path)==tune.Draft,"enemy settings persist");
                Expect(MatchPreset.Save(loaded,path),"restore defaults");
                var menu=new ModelMenu(loaded,old.MaxBots,true,loaded);
                var change=new GameInput(Actions:new int[]{map.Demolition?'1':'3',side==Team.CT?'4':'5'});
                Expect(menu.Read(change)==MenuChoice.Edit&&menu.Draft!=loaded,"stage edits");
                Expect(menu.Read(new(Actions:new int[]{'R'}))==MenuChoice.Edit&&menu.Draft==loaded,"restore key");
                menu.Read(change);
                Expect(menu.Read(new(Dx:-430,Dy:391,Fire:true))==MenuChoice.Edit&&menu.Draft==loaded,"restore click");
                Expect(menu.Read(new(Actions:new[]{27}))==MenuChoice.Cancel&&before==File.ReadAllText(path)&&
                    old.home.Mask==0xFFFF&&old.Money==999,"no change to live match or saved file on cancel");
                Expect(menu.Read(new(Actions:new[]{13}))==MenuChoice.Start,"confirm");
                var (scene,_,game)=menu.Draft.Create();
                Expect(scene.Arena==map&&scene.DetailedLinework&&game.Preferences==prefs,"map and team");
                MatchPreset.FollowControls(game,draft,path:path);
                game.Handle('H');game.Handle('9');game.Handle('6');game.Handle('2');game.Handle('8');game.Handle(13);
                var revised=MatchPreset.Read(mix,path);
                Expect(revised is {} actual&&actual.TeamSettings==prefs with{LeftHanded=true,MouseSensitivity=28}
                    &&actual.Map==map&&actual.RoundLimit==15,"live controls survive relaunch");
                Expect(game.ShakePercent==StandardShake,"legacy shake setting");
                foreach(int value in new[]{100,0,35,70})
                {
                    if(game.Menu!=SettingsMenu)game.Handle('H');
                    game.Handle('V');
                    var saved=MatchPreset.Read(mix,path)??throw new InvalidOperationException("impact preset");
                    Expect(saved.TeamSettings==(revised!.Value.TeamSettings with{Impact=value==StandardShake?null:value})
                        &&saved.Create().Item3.ShakePercent==value,"shake and handedness after restart "+value);
                }
                var settings=new ModelMenu(revised!.Value,game.MaxBots,false);
                settings.Read(new(Actions:new[]{(int)'9'}));
                Expect(!settings.Draft.TeamSettings.LeftHanded,"model menu toggle");
                Expect(game.home.Mask==0&&game.rival.Mask==0&&game.home.HQ.Additions==0&&game.tickets==0&&game.BudgetView().Launcher==0&&
                    game.home.Science!=1234&&game.Money==(map.Demolition?OpeningBudget:0),"fresh economy");
            }
            foreach(string text in new[]{"","null","{","{}",new string('!',4097)})
            {
                File.WriteAllText(path,text);
                Expect(MatchPreset.Read(mix,path)==null,"invalid JSON or size");
            }
            var p=new CombatPreferences(9,1,4,10,Team.T,UiLanguage.Russian,false);
            var valid=new MatchPlan(ArenaDefinition.Foundry,p,mix,false,true);
            foreach(var invalid in new[]{valid with{RoundLimit=4},valid with{RadioMode=-1},valid with{TeamSettings=p with{BotCount=16}},
                valid with{TeamSettings=p with{Side=(Team)7}},valid with{TeamSettings=p with{Difficulty=-1}},
                valid with{TeamSettings=p with{Language=(UiLanguage)2}},valid with{TeamSettings=p with{MouseSensitivity=0}},
                valid with{TeamSettings=p with{InterfaceSize=5}}})
            {
                Expect(MatchPreset.Save(invalid,path)&&MatchPreset.Read(mix,path)==null,"validation");
            }
            Expect(!MatchPreset.Save(valid,temp)&&Directory.GetFiles(temp).Length==1,"failed write leaves no temp file");
        }
        finally{Directory.Delete(temp,true);}
        Console.WriteLine("PASS match settings / all maps, both sides, restore, cancel, validation and new economy");
    }
}
