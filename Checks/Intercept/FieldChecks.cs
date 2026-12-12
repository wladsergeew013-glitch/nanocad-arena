using CadDustLab;

internal static class FieldChecks
{
    internal static void Run(Scene scene)
    {
        void Assert(bool passed,string title)
        {
            if(!passed)throw new InvalidOperationException(title);
        }
        var p=new Player(scene);
        var g=new Combat(scene,true);
        g.RestartRound(p);
        var tones=new List<Sound>();
        g.Played+=tones.Add;
        void Keys(params int[] keys)=>g.Advance(p,new GameInput(Actions:keys),.025);
        void Wait(int ticks){for(int i=0;i<ticks;i++)Keys();}
        foreach(var type in Enum.GetValues<Sound>())
        {
            var pcm=GameAudio.Clip(type);
            Assert(pcm.Length>1000&&pcm.Any(x=>x>800)&&pcm.Any(x=>x< -800),"PCM "+type);
        }
        Keys('B','E','2');
        Assert(g.ReloadTime<g.Weapon.Reload&&g.Installed.HasFlag(CadDustLab.Module.Tempo),"Module installed");
        int budget=g.Money;
        Keys('2');
        Assert(g.Money==budget,"No duplicate module fee");
        Keys(27,27);
        g.ToggleScope();Assert(g.Scoped&&g.Fov<90,"Default aim");
        Keys('V');Assert(g.WeaponHidden&&!g.Scoped&&!g.Fire(p.Camera),"Holster");
        Keys('V','B','9');Assert(!g.WeaponHidden&&g.Installed==0,"Per-model upgrades");
        int purse=g.Money;
        Keys('C','8');
        Assert(g.MapOpen&&g.TeamCredits==2400,"Vehicle locked");
        Keys('4','6','5');
        var home=g.Snapshot().Economy.Home;
        Assert(home.Generator==1&&home.Research==2&&home.Gear==1&&g.Money==purse&&g.TeamCredits==250,"Two economies");
        Keys('2');Assert(!g.MapOpen&&g.Snapshot().Field.Rally.HasValue,"Rally order");
        Keys('C','1');Assert(g.Snapshot().Field.Rally==null,"Return to flag");
        foreach(var b in g.Bots)b.NextShot=double.PositiveInfinity;
        Wait(322);
        g.Advance(p,new GameInput(Forward:1,Walk:true),.05);Assert(g.Sprinting,"Sprint");
        g.HurtPlayer(20,p,p.Eye+new V(100,0,0));
        Assert(g.Snapshot().DamageFrom.HasValue&&g.Snapshot().Lost==10,"Damage and bearing");
        g.HurtPlayer(500,p);Wait(4);
        int alive=g.Bots.Count(b=>b.Alive);
        for(int i=0;i<30;i++)g.Advance(p,new GameInput(Jump:true){SpaceHeld=true},.025);
        Assert(!g.Dead&&g.FreezeRemaining==0&&g.RoundNumber==1&&g.Money==purse&&
            g.Bots.Count(b=>b.Alive)==alive-1&&g.Snapshot().Actors.All(a=>a.Id!=g.Bots.First(b=>b.Taken).Id),"Takeover preserves the round");
        Assert(tones.Contains(Sound.Buy)&&tones.Contains(Sound.Hurt)&&tones.Contains(Sound.Order),"Audio dispatch");

        g=new Combat(scene,true);g.RestartRound(p);g.SetBotCount(1,p);
        var rival=g.Bots.Single();
        rival.NextShot=double.PositiveInfinity;
        void Park(V pos,int count){for(int i=0;i<count;i++){rival.Eye=pos;Keys();}}
        var far=new V(1440,930,64.03);
        p.Place(scene,g.Terminal.Center);
        Park(far,486);
        Assert(g.Snapshot().Field.Owner==1,"Flag raised");
        Keys('C','3');
        Assert(g.Snapshot().Field.Tower==Orders.MaxHealth&&!g.MapOpen,"Build tower");
        Park(far,245);
        Keys('C','5','3');
        Assert(g.Snapshot().Economy.TowerTier==2,"Upgrade tower");
        if(g.MapOpen)Keys(27);
        p.Place(scene,new V(200,650,64.03));
        rival.NextShot=double.PositiveInfinity;
        Park(g.Terminal.Center,64);
        Assert(g.Snapshot().Field.Owner==1&&g.Terminal.East==0,"Tower blocks enemy capture");
        g.RestartRound(p,true);
        rival.NextShot=double.PositiveInfinity;
        Park(g.Terminal.Center,540);
        Assert(g.Snapshot().Field.Tower>0,"AI builds tower");
        p.Place(scene,g.Terminal.Center-new V(85,0,0),Math.PI/2);
        // Keep the other actor out of this isolated tower test.
        rival.Eye=far;
        for(int i=0;i<18&&g.Snapshot().Field.Tower>0;i++)
        {
            g.Fire(p.Camera);Park(far,9);
        }
        Assert(g.Snapshot().Field.Tower==0,"Destroy tower");
        g.RestartRound(p);
        Assert(g.Ammo==g.Weapon.Magazine&&g.Reserve>0,"Round refills ammo");
        Assert(scene.CanOccupy(new V(840,-180,64.03))&&scene.CanOccupy(new V(888,1524,64.03)),"Service lanes");
        Console.WriteLine("Field checks passed: sound, modules, economy, rally, sprint, handover, flag, tower, ammo, lanes.");
    }
}
