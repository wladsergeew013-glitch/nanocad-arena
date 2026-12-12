namespace CadDustLab;

// A draft is a value. Neither host mutates the current arena or starts a replay
// while the player is still choosing the next match.
internal enum MatchOption { Skill, Bots, Sensitivity, Sound, Language, Detail, Fps, Rounds, Switch }
internal readonly record struct MatchPlan(ArenaDefinition Map,CombatPreferences TeamSettings,bool Sound,bool Detail,bool Fps)
{
    internal int RoundLimit {get;init;}=7;
    internal bool SwitchSides {get;init;}=true;
    internal static MatchPlan From(Scene scene,Combat game,bool fps)=>
        new(scene.Arena,game.Preferences,game.SoundOn,scene.DetailedLinework,fps){RoundLimit=game.RoundLimit,SwitchSides=game.SwitchSides};
    internal MatchPlan WithSide(Team side)=>this with{TeamSettings=TeamSettings with{Side=side}};
    internal MatchPlan Step(MatchOption setting,int dir,int limit)
    {
        var p=TeamSettings;
        return setting switch
        {
            MatchOption.Skill=>this with{TeamSettings=p with{Difficulty=(p.Difficulty+dir+Combat.BotSkills.Length)%Combat.BotSkills.Length}},
            MatchOption.Bots=>this with{TeamSettings=p with{BotCount=Math.Clamp(p.BotCount+dir,1,limit)}},
            MatchOption.Sensitivity=>this with{TeamSettings=p with{MouseSensitivity=Math.Clamp(p.MouseSensitivity+dir,1,Combat.MaximumSensitivity)}},
            MatchOption.Language=>this with{TeamSettings=p with{Language=p.Language==UiLanguage.Russian?UiLanguage.English:UiLanguage.Russian}},
            MatchOption.Sound=>this with{Sound=!Sound},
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
        var game=new Combat(scene,true,TeamSettings);
        game.RoundLimit=RoundLimit;game.SwitchSides=SwitchSides;
        game.EnableSound(Sound);
        game.RestartRound(player);
        return (scene,player,game);
    }
}
