namespace CadDustLab;

// A draft is a value. Neither host mutates the current arena or starts a replay
// while the player is still choosing the next match.
internal enum MatchOption { Skill, Bots, Sensitivity, Sound, Language, Detail, Fps, Rounds, Switch, Hand }
internal readonly record struct MatchPlan(ArenaDefinition Map,CombatPreferences TeamSettings,MixLevels Levels,bool Detail,bool Fps)
{
    internal static int SensitivityAt(double x,double left,double width)=>
        1+(int)Math.Round((Combat.MaximumSensitivity-1)*Math.Clamp((x-left)/width,0,1));
    internal static int SensitivityFill(int value,int width)=>
        (int)Math.Round((value-1d)*width/(Combat.MaximumSensitivity-1));
    internal int RadioMode {get;init;}=2;
    internal bool Sound=>Levels.Audible;
    internal int RoundLimit {get;init;}=7;
    internal bool SwitchSides {get;init;}=true;
    internal static MatchPlan From(Scene scene,Combat game,bool fps)=>
        new(scene.Arena,game.Preferences,game.Levels,scene.DetailedLinework,fps){RoundLimit=game.RoundLimit,SwitchSides=game.SwitchSides};
    internal MatchPlan WithMap(ArenaDefinition map)=>this with{Map=map,TeamSettings=TeamSettings with{
        BotCount=map.Demolition?Math.Min(BattleSize.Network,TeamSettings.BotCount):TeamSettings.BotCount}};
    internal MatchPlan WithSide(Team side)=>this with{TeamSettings=TeamSettings with{Side=side}};
    internal MatchPlan WithAudio(MixLevels levels)=>this with{Levels=levels};
    internal MatchPlan Step(MatchOption setting,int dir,int limit)
    {
        var p=TeamSettings;
        return setting switch
        {
            MatchOption.Skill=>this with{TeamSettings=p with{Difficulty=(p.Difficulty+dir+Combat.BotSkills.Length)%Combat.BotSkills.Length}},
            MatchOption.Bots=>this with{TeamSettings=p with{BotCount=BattleSize.Change(p.BotCount,dir,Map.Demolition,!Map.Demolition&&limit==BattleSize.Network?BattleSize.Max:limit)}},
            MatchOption.Sensitivity=>this with{TeamSettings=p with{MouseSensitivity=Math.Clamp(p.MouseSensitivity+dir,1,Combat.MaximumSensitivity)}},
            MatchOption.Hand=>this with{TeamSettings=p with{LeftHanded=!p.LeftHanded}},
            MatchOption.Language=>this with{TeamSettings=p with{Language=p.Language==UiLanguage.Russian?UiLanguage.English:UiLanguage.Russian}},
            MatchOption.Sound=>this with{Levels=Levels.Set(0,Math.Clamp((Sound?Levels.Master:0)+dir*10,0,100))},
            MatchOption.Detail=>this with{Detail=!Detail},
            MatchOption.Rounds=>this with{RoundLimit=3+(RoundLimit-3+dir*2+14)%14},
            MatchOption.Switch=>this with{SwitchSides=!SwitchSides},
            MatchOption.Fps=>this with{Fps=!Fps},
            _=>throw new ArgumentOutOfRangeException(nameof(setting))
        };
    }
    internal (Scene Scene,Player Player,Combat Game) Create()
    {
        var scene=Scene.Load(Map);
        scene.DetailedLinework=Detail;
        var player=new Player(scene);
        var game=new Combat(scene,true,TeamSettings,Map.Demolition?Random.Shared.Next():16044);
        game.RoundLimit=RoundLimit;game.SwitchSides=SwitchSides;
        game.SetLevels(Levels);
        game.RestartRound(player);
        return (scene,player,game);
    }
}
