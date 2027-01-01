using System.IO;
using System.Text.Json;

namespace CadDustLab;

// Only lobby choices cross the match boundary. Audio has its own live settings file.
// Keep the map a stable key, never a path or a serialized Scene/Combat.
internal sealed record MatchPreset(int Version,string Map,CombatPreferences TeamSettings,
    bool Detail,bool Fps,int RoundLimit,bool SwitchSides,int RadioMode)
{
    private static string FileName=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Intercept","match.json");

    internal static MatchPlan? Read(MixLevels levels,string? path=null)
    {
        try
        {
            var file=new FileInfo(path??FileName);
            if(!file.Exists||file.Length is <2 or >4096)return null;
            var saved=JsonSerializer.Deserialize<MatchPreset>(File.ReadAllText(file.FullName));
            if(saved is not {Version:1,RoundLimit:>=3 and <=15,RadioMode:>=0 and <=2}||saved.RoundLimit%2==0)return null;
            var map=saved.Map switch{"port"=>ArenaDefinition.Port,"glacier"=>ArenaDefinition.Glacier,
                "foundry"=>ArenaDefinition.Foundry,_=>null};
            var p=saved.TeamSettings;
            if(map==null||p.BotCount<1||p.BotCount>(map.Demolition?BattleSize.Network:BattleSize.Max)||
               !Challenge.Valid(p.EnemyHealth)||!Challenge.Valid(p.EnemyDamage)||!Challenge.ValidBonus(p.EnemyIncome)||
               (uint)p.Difficulty>=Combat.BotSkills.Length||p.InterfaceSize is <1 or >Combat.MaximumInterfaceSize||
               p.MouseSensitivity is <1 or >Combat.MaximumSensitivity||p.Side is not (Team.T or Team.CT)||
               p.Language is not (UiLanguage.Russian or UiLanguage.English))return null;
            return new MatchPlan(map,p,levels,saved.Detail,saved.Fps)
                {RoundLimit=saved.RoundLimit,SwitchSides=saved.SwitchSides,RadioMode=saved.RadioMode};
        }
        catch(Exception e) when(e is IOException or UnauthorizedAccessException or JsonException or System.Security.SecurityException)
        {return null;}
    }

    // Live input preferences are local even when the game belongs to a host.
    // Do not replace the previous map, roster or side with values from a room.
    internal static void FollowControls(Combat game,MatchPlan initial,Action<MatchPlan>? remember=null,string? path=null)
    {
        game.ControlsChanged+=()=>
        {
            var match=Read(game.Levels,path)??initial;
            var revised=match with{TeamSettings=match.TeamSettings with{
                MouseSensitivity=game.MouseSensitivity,LeftHanded=game.LeftHanded,Impact=game.Preferences.Impact}};
            if(game.LocalChallenge)
            {
                var prefs=game.Preferences;
                revised=revised with{TeamSettings=revised.TeamSettings with{EnemyHealth=prefs.EnemyHealth,
                    EnemyDamage=prefs.EnemyDamage,EnemyIncome=prefs.EnemyIncome,Difficulty=prefs.Difficulty}};
            }
            Save(revised,path);
            remember?.Invoke(revised);
        };
    }

    internal static bool Save(MatchPlan plan,string? path=null)
    {
        var preset=new MatchPreset(1,plan.Map.Snow?"glacier":plan.Map.Demolition?"foundry":"port",
            plan.TeamSettings,plan.Detail,plan.Fps,plan.RoundLimit,plan.SwitchSides,plan.RadioMode);
        return LocalSettings.WriteJson(path??FileName,preset);
    }
}
