namespace CadDustLab;

public sealed partial class Combat
{
    // Both hosts submit one input sample per tick. A discontinuity also invalidates
    // pending CAD batches, so report it even when the player was already stationary.
#if NANOCAD26
    internal FrameDiagnostics? Diagnostics { private get; set; }
#endif

    public bool Advance(Player player, GameInput keys, double dt)
    {
        if(IsGuest){SendControls(keys);return false;}
        // Tab also covers the support chart opened directly from Q.
        rosterHeld&=MapOpen&&keys.Fire;
        bool covered=Progression&&(MapOpen||callsOpen)&&(keys.Score||rosterHeld);
        bool held=keys.Fire;
        if(covered)
        {
            // A covered map cannot commit a held order, box selection or drag.
            targetHeld=mapPanning=false;
            dragTask=null;dragOrigin=null;pressedMember=null;
            int[]? pages=LargeBattle?keys.Actions?.Where(k=>k is KeyActions.NextWeapon or KeyActions.PreviousWeapon or 'Q' or 'Z').ToArray():null;
            keys=new GameInput(Score:true,Actions:pages);
        }
        dt = Compat.Clamp(dt, 0, .08);
        if(Throwing)
        {
            if(localThrow.Pressed>=0)
                keys=keys with{Actions=null,Aim=false,Middle=false,UseHeld=false,ToolHeld=false,WeaponHeld=false,Walk=false};
            else if(keys.Aim||keys.Actions?.Any(k=>k is 27 or 'G')==true)
            {
                localThrow.Lifted=false;
                latchFire|=keys.Fire;
                keys=keys with{Actions=null,Fire=false,Aim=false,Middle=false,UseHeld=false,ToolHeld=false,WeaponHeld=false};
                mouseHeld=true;
            }
            else if(keys.Actions?.Any(k=>k!='J')==true)localThrow.Lifted=false;
        }
        var raw=keys;
        bool kitInput=ReadWeaponRing(ref keys,dt)||ReadFieldKit(ref keys,dt);
        int aimPort=mannedPort;
        bool entered=Driving,hadMap=MapOpen,inFlight=landingPlayer;var previousSide=PlayerTeam;
        bool language = LanguageMenuInput(keys);
        bool restart = !language && Menu != SensitivityMenu && keys.Actions?.Contains(0x74) == true;
        if (restart) RestartRound(player, true);
        if (!language && !Dead && !Driving && !MenuOpen && mannedPort<0) player.Look(keys.Dx * MouseScale, keys.Dy * MouseScale);
        Sprinting = !Throwing && !Demolition && (!Progression||suit!=2) && !language && CanMove && keys.Walk && keys.Forward>0 && !keys.Duck &&
            !keys.Fire && !keys.Aim && !Scoped && reloadEnds<=Time;
        V startEye=player.Eye;
        double distanceBefore=player.DistanceMoved;
        bool airborne=!player.Grounded;
        double lift=JetControl(player,keys,dt,!language&&CanMove);
        if (!language && CanMove)
            player.Move(scene, keys.Forward, keys.Strafe, false, dt, Sprinting?MaxSpeed*1.52:MaxSpeed, keys.Jump, keys.Duck,this,lift);
        else
        {
            player.StopMotion();
            if(Progression&&!Dead&&!Driving&&!AtGun&&!landingPlayer&&!player.Grounded)
                player.Move(scene,0,0,false,dt,MaxSpeed,false,player.Crouched,this);
        }

        CheckTouchdown(player,dt);
        if(player.Grounded&&CanMove)
            StepSound(startEye,player.Eye,0,PlayerTeam==Team.CT,distanceBefore,dt,player.Crouched,airborne,veiled:Veil>.5,suitIndex:suit);
        int round = RoundNumber;
        bool dead = Dead, deathCamera = ShowingFall;
#if NANOCAD26
        using var measure = Diagnostics?.Measure("combat_simulation");
#endif
        bool hadShoulder=UseShoulder;
        Step(dt, player, keys);
        if(Dead)FinishFilm();
        // A button pressed under Tab must be released before it can click a map.
        if(covered)mouseHeld=held;
        if(kitInput)
        {
            // A click used by the wheel cannot fire, place a second item,
            // or click a panel underneath until the button comes up.
            mouseHeld=raw.Fire;middleWasHeld=raw.Middle;
            latchFire|=raw.Fire;releaseTool|=raw.UseHeld;
        }
        ShoulderTick(player,dt);
        PublishPeer(player);
        return aimPort!=mannedPort||hadShoulder!=UseShoulder||inFlight!=landingPlayer || entered!=Driving || hadMap!=MapOpen || previousSide!=PlayerTeam || restart || round != RoundNumber || dead != Dead || deathCamera != ShowingFall;
    }
}
