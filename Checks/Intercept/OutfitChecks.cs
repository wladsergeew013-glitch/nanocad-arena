using CadDustLab;
using BindingFlags=System.Reflection.BindingFlags;

// Exercise both the desktop executable and the public surface of the loaded
// nanoCAD assembly. Route persistence to an isolated profile before shopping.
internal static class OutfitChecks
{
    internal static void Run(string folder,Action<string,Frame> save)
    {
        Directory.CreateDirectory(folder);
        using var report=File.CreateText(Path.Combine(folder,"outfit-check.txt"));
        var enable=typeof(Combat).GetMethod("UseInfantryPresets",BindingFlags.NonPublic|BindingFlags.Instance)!;
        foreach(var map in new[]{ArenaDefinition.Port,ArenaDefinition.Glacier})
        {
            var field=Scene.Load(map);
            foreach(var team in new[]{Team.T,Team.CT})
            {
                string tag=(map.Snow?"snow-":"port-")+(team==Team.T?"west":"east");
                var dir=Directory.CreateDirectory(Path.Combine(folder,"outfit-"+Guid.NewGuid().ToString("N")));
                try
                {
                    var p=new Player(field);
                    Combat Start()
                    {
                        var g=new Combat(field,true);
                        if(g.PlayerTeam!=team)g.ChangeTeam(team,p);
                        else g.RestartRound(p);
                        enable.Invoke(g,new object[]{dir.FullName});
                        return g;
                    }
                    var game=Start();
                    void Keys(params int[] keys)=>game.Advance(p,new GameInput(Actions:keys),.025);
                    void Check(bool ok,string part)
                    {
                        if(!ok)throw new InvalidOperationException(tag+" / "+part+" / "+game.Snapshot().Notice);
                        report.WriteLine(tag+" / "+part);
                    }
                    Keys('B','4','2','B','E','1',40,13,'6',40,13,'B');
                    Check(game.Weapon.Id=="ak47"&&game.Installed==Module.Focus&&game.Snapshot().Front.Paint==1,"issue and tune");
                    Keys('B','R','2','X','B');game.EndRecording();
                    var files=dir.GetFiles("*.json");
                    Check(files.Length==2,"two private lists");
                    foreach(var f in files.OrderBy(f=>f.Name,StringComparer.Ordinal))
                        report.WriteLine(f.Name+" "+File.ReadAllText(f.FullName));
                    game=Start();
                    int budget=game.TeamCredits;
                    Check(game.Weapon.Id=="galil"&&game.Installed==Module.None&&game.Snapshot().Pilot.XP==0,"fresh match");
                    Keys('B','R','2');
                    var frame=field.Render(game.Time,game.RenderCamera(p),game.Snapshot());
                    Check(frame.Labels.Any(t=>t.Text=="ENTER")&&frame.Labels.Any(t=>t.Text.Contains("×1")),"real armory labels");
                    save("outfit-"+tag,frame);
                    Keys(13,13);
                    Check(!game.MenuOpen&&game.Weapon.Id=="ak47"&&game.Snapshot().Belt.One=="ak47"&&
                        game.Installed==Module.Focus&&game.Snapshot().Front.Paint==1&&game.TeamCredits==budget,"reissue and spend");
                    Keys('B','R','4','E',27,27,'B');
                    Check(!game.MenuOpen&&game.Snapshot().Belt.Next=="ak47","bench and back");
                    game.EndRecording();
                }
                finally
                {
                    foreach(var file in dir.GetFiles("*.json"))file.Delete();
                    dir.Delete();
                }
            }
        }
    }
}
