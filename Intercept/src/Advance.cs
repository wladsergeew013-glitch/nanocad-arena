namespace CadDustLab;

public sealed partial class Combat
{
    // Both hosts submit one input sample per tick. A discontinuity also invalidates
    // pending CAD batches, so report it even when the player was already stationary.
#if NANOCAD26
    internal FrameDiagnostics? Diagnostics { private get; init; }
#endif

    public bool Advance(Player player, GameInput keys, double dt)
    {
        dt = Compat.Clamp(dt, 0, .08);
        bool language = LanguageMenuInput(keys);
        bool restart = !language && Menu != SensitivityMenu && keys.Actions?.Contains(0x74) == true;
        if (restart) RestartRound(player, true);
        if (!language && !Dead && !MenuOpen) player.Look(keys.Dx * MouseScale, keys.Dy * MouseScale);
        if (!language && CanMove)
            player.Move(scene, keys.Forward, keys.Strafe, keys.Walk, dt, MaxSpeed, keys.Jump, keys.Duck);
        else player.StopMotion();

        int round = RoundNumber;
        bool dead = Dead, deathCamera = DeathScene.Active;
#if NANOCAD26
        using var measure = Diagnostics?.Measure("combat_simulation");
#endif
        Step(dt, player, keys);
        return restart || round != RoundNumber || dead != Dead || deathCamera != DeathScene.Active;
    }
}
