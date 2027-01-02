using CadDustLab;
using System.Security.Cryptography;
using System.Text;

internal static class Replay
{
    // One deterministic stream for both runtimes. Include all actors and sample
    // through strategic objectives, quantizing coordinates to 1/100 of a game unit.
    public static string Digest()
    {
        var scene = Scene.Load(ArenaDefinition.Port);
        var player = new Player(scene);
        var match = new Combat(scene, true);
        match.RestartRound(player);
        using var buffer = new MemoryStream();
        using var writer = new BinaryWriter(buffer, Encoding.UTF8, true);
        foreach (var name in new[] { "Intercept.port.json", "Intercept.plan.json" })
        {
            using var stream = typeof(Scene).Assembly.GetManifestResourceStream(name)!;
            using var sha = SHA256.Create();
            writer.Write(sha.ComputeHash(stream));
        }
        void Position(V p)
        {
            writer.Write((int)Math.Round(p.X * 100));
            writer.Write((int)Math.Round(p.Y * 100));
            writer.Write((int)Math.Round(p.Z * 100));
        }
        for (int i = 0; i < 4800; i++)
        {
            var keys = new GameInput(Forward: i is > 320 and < 406 ? 1 : 0, Strafe: i is > 405 and < 440 ? 1 : 0,
                Dx: i is >= 325 and < 385 ? -2 : 0, Jump: i == 350, Fire: i is > 400 and < 432,
                Actions: i switch { 0 => new int[] { 'B','4','1' }, 445 => new int[] { 'R' }, _ => null });
            bool reset = match.Advance(player, keys, .025);
            writer.Write(reset);
            if (i % 20 != 0) continue;
            Position(player.Eye);
            writer.Write(match.Ammo);
            writer.Write(match.Money);
            writer.Write(match.Health);
            writer.Write(match.Weapon.Id);
            writer.Write(match.RoundNumber);
            writer.Write(match.TWins);
            writer.Write(match.CtWins);
            var state=match.Snapshot();
            writer.Write(state.Economy.Home.Integrity);writer.Write(state.Economy.Rival.Integrity);
            writer.Write(state.Field.Budget);writer.Write(state.Economy.Rival.Mask);
            foreach(var s in state.Sectors){writer.Write(s.Owner);writer.Write((int)Math.Round(s.Lift*100));writer.Write(s.Contested);}
            foreach (var bot in match.Bots) { Position(bot.Eye); writer.Write((int)bot.Health); }
        }
        if (match.Snapshot().Economy.Rival.Mask==0||match.Bots.All(b=>(b.Eye-b.Home).Length<100)) throw new InvalidOperationException("Replay did not advance");
        // A second sequence covers both driver cameras and an exit, independent
        // of the infantry replay. Include vehicle state and the actual camera.
        foreach(bool east in new[]{false,true})
        {
            match.RestartRound(player,true);
            if(east)match.ChangeTeam(Team.CT,player);
            void Tap(int code)=>match.Advance(player,new GameInput(Actions:new[]{code}),.025);
            Tap('F');
            for(int i=0;i<330;i++)match.Advance(player,default,.025);
            var bay=Strongholds.Bay(east);
            for(int i=0;i<80&&(player.Eye-bay).Length>86;i++)
                match.Advance(player,new GameInput(Forward:-1,Strafe:1),.025);
            Tap('F');
            if(!match.Driving)throw new InvalidOperationException("Replay boarding failed");
            for(int i=0;i<144;i++)
            {
                var command=new GameInput(Forward:i<48?1:0,Walk:i<40,Strafe:i is >52 and <67?-1:0,
                    Dx:i is >=63 and <91?7:0,Fire:i is >=58 and <77,Actions:i is 85 or 114?new int[]{'V'}:null);
                match.Advance(player,command,.025);
                if(i%3!=0)continue;
                var state=match.Snapshot();
                var cam=match.RenderCamera(player);
                writer.Write(state.Drive.Active);writer.Write(state.Drive.Cockpit);
                writer.Write((int)Math.Round(state.Drive.Speed*100));writer.Write(state.Economy.Home.Hull);
                Position(state.Economy.Home.Position);Position(cam.Eye);
                writer.Write((int)Math.Round(cam.Yaw*10000));
            }
            Tap('F');
            if(match.Driving||match.Dead)throw new InvalidOperationException("Replay exit failed");
            Position(player.Eye);
        }
        return Convert.ToHexString(SHA256.HashData(buffer.ToArray()));
    }
}
