namespace CadDustLab;

public sealed partial class Combat
{
    private static void ExpectArms(bool pass,string name)
    {
        if(!pass)throw new InvalidOperationException("Arsenal / "+name);
    }

    private static int CheckArsenal()
    {
        var clips=new Dictionary<Sound,short[]>();
        var geometries=new HashSet<string>();
        var names=new HashSet<string>();
        var scene=Scene.Load(ArenaDefinition.Glacier);
        var g=Range(scene,false,out var player);
        var prototype=g.Snapshot();
        var view=new List<ScreenPolygon>();
        foreach(var kit in Catalog.Append(WeaponMesh.Icebreaker))
        foreach(bool machine in new[]{false,true})
        {
            string label=Armory.Name(kit,machine);
            var shot=Discharge.For(kit,machine);
            var shape=WeaponMesh.Get(kit,0,machine);
            ExpectArms(names.Add(label)&&shot.Tone!=0,label+" identity");
            ExpectArms(!machine||shot.Casing==0,label+" battery");
            ExpectArms(shape.Length>2&&shape.Parts.Length>1,label+" geometry");
            // Ignore palette changes. A different gun needs a different 3D assembly.
            var assembly=string.Join("|",shape.Parts.Select(p=>$"{p.A} {p.B} {p.Width} {p.Depth} {p.Tip} {p.Corners}"));
            ExpectArms(geometries.Add(assembly),label+" separate silhouette");
            var report=Armory.Report(kit,machine);
            var pcm=GameAudio.Clip(report);
            ExpectArms(pcm.Length>100&&pcm.Any(x=>Math.Abs((int)x)>300),label+" sound");
            ExpectArms(!clips.ContainsKey(report)&&!clips.Values.Any(w=>w.SequenceEqual(pcm)),label+" individual report");
            clips.Add(report,pcm);
            var frame=prototype with{Weapon=kit,Flash=true,Recoil=.8,ShotAge=.02,
                PlayerTeam=machine?Team.CT:Team.T,ShotIndex=4,SpentBrass=new[]{.02,.08}};
            view.Clear();
            if(kit.Id=="icebreaker")ViewModels.DrawLauncher(view,frame);
            else ViewModels.Draw(view,frame);
            ExpectArms(view.Count>=12&&view.All(p=>p.Points.Length>=3&&p.Points.All(a=>
                Math.Abs(a.X)<=800.001&&Math.Abs(a.Y)<=450.001)),label+" first person");
            foreach(var angle in new[]{0,1.8,3.8,5.2})
            {
                var eye=new V(Math.Sin(angle)*124,Math.Cos(angle)*124,36);
                var mesh=WorldArt.DisplayWeapon(kit,eye,.4,machine).ToArray();
                ExpectArms(mesh.Length>5&&mesh.All(p=>double.IsFinite(p.Center.Length)),label+" rack");
                if(kit.Id=="icebreaker")continue;
                var actor=new ActorView(11,new V(0,0,64),machine,.2,0,false)
                    {Kit=kit.Id,Heading=0,GunMotion=WeaponMotion.At(kit,.4,.7),Suit=kit.Category==5?2:1,EdgeTime=.4};
                var soldier=WorldArt.Soldier(actor,eye,null).ToArray();
                ExpectArms(soldier.Length>20&&soldier.All(p=>double.IsFinite(p.Center.Length)),label+" third person");
            }
        }
        ExpectArms(clips.Count==2*(Catalog.Length+1)&&geometries.Count==clips.Count,"unique weapon pairs");
        ExpectArms(WeaponMesh.Get(Kits["aurora"]).SideGrip&&WeaponMesh.Get(Kits["cyclone"]).Hip&&
            !WeaponMesh.Get(Kits["cyclone"]).SideGrip,"carry handles");
        ExpectArms(Discharge.Retained(Kits["tmp"],50)==1&&Discharge.Retained(Kits["tmp"],1400)<.5&&
            Discharge.Retained(Kits["scout"],1400)==1,"damage follows range and family");
        Console.WriteLine($"PASS {geometries.Count} distinct assemblies, four turntable angles each, {clips.Count} distinct clips and first-person poses");
        foreach(int fps in new[]{30,60,144})
        {
            g=Range(scene,false,out player);
            g.Equip(Kits["cyclone"],true);g.nextShot=0;
            int ammo=g.Ammo;
            // Compare the same [first trigger, first trigger + 2 s] window.
            // Advancing time before the first shot shortens it by a frame.
            double start=g.Time;
            for(int i=0;i<=fps*2;i++)
            {
                g.Time=start+(double)i/fps;
                g.Fire(player.Camera);
            }
            ExpectArms(g.Shots==42&&g.Ammo==ammo-42&&g.spentCases.Count==10,$"rotor {fps} fps / {g.Shots} shots");
            g.Equip(Kits["m3"],true);g.nextShot=0;g.trails.Clear();
            ExpectArms(g.Fire(player.Camera)&&g.spentCases.Count==1,"one shell per shot");
            ExpectArms(g.trails.Count==7&&g.trails.All(t=>t.Gun=="m3")&&g.trails.Select(t=>t.End).Distinct().Count()==7,"buckshot pattern");
            g.Time+=1;
            ExpectArms(g.Brass(g.Weapon).Length==0,"casings expired");
            Console.WriteLine($"PASS rotor {fps} fps / 42 rounds in two seconds, RAM / 7 pellets per shell");
        }
        CheckFieldWeapons(scene);
        CheckRockets(scene);
        foreach(bool east in new[]{false,true})CheckHeavyPods(scene,east);
        return 0;
    }
    private static Combat Range(Scene scene,bool east,out Player player)
    {
        var g=new Combat(scene,true,new CombatPreferences(9,1,4,10,east?Team.CT:Team.T,UiLanguage.English,false),205);
        player=new Player(scene);
        g.RestartRound(player,true);
        g.Time=g.freezeEnds+16;
        g.suit=2;
        g.Bots.Clear();
        return g;
    }
    private static void CheckFieldWeapons(Scene scene)
    {
        var g=Range(scene,false,out var player);
        player.Place(scene,new(888,1395,64),0);
        g.lastEye=player.Eye;
        var enemy=g.rival;
        enemy.Unit=2;enemy.Hull=550;enemy.Position=player.Eye+new V(0,389,0);
        enemy.NextAttack=enemy.ReassignAt=enemy.ReservedUntil=1e6;
        foreach(string id in new[]{"moss","comet"})
        {
            int before=enemy.Hull;
            g.Equip(Kits[id],true);
            V aim=(UnitCenter(enemy)-player.Eye).Unit;
            if(id=="moss")g.LaunchMoss(null,player.Eye,aim,Kits[id].Damage);
            else g.LaunchRound(null,player.Eye,aim,null,Kits[id],Kits[id].Damage);
            ExpectArms(enemy.Hull==before,id+" no hitscan");
            for(int step=0;step<24;step++)g.Advance(player,new GameInput(),1d/30);
            ExpectArms((id=="moss"?enemy.Hull==before:enemy.Hull<before)&&enemy.Hull>0&&g.roundsInFlight.Count==0&&g.mossBolts.Count==0,id+" swept hit");
        }
        var snap=g.Snapshot();
        ExpectArms(snap.SpentBrass.Length==0,"no shell after switching");
        Console.WriteLine("PASS delayed acid blocked, heavy plasma penetrates armour");
    }
    private static void CheckHeavyPods(Scene scene,bool east)
    {
        var g=Range(scene,east,out var player);
        var kit=Kits["salvo"];
        g.xp=260;g.TeamCredits=1250;g.licenses|=7;
        if(!east)
        {
            var assault=Range(scene,false,out _);
            assault.suit=1;assault.xp=260;assault.TeamCredits=1250;assault.licenses|=7;
            ExpectArms(assault.Buy(kit)&&assault.TeamCredits==1250-Army.EquipmentCost(kit.Id)&&
                assault.Owns(kit.Id)&&assault.MaxSpeed<170,"two-handed medium launcher at full cost");
        }
        foreach(int suit in east?new[]{0,1}:new[]{0})
        {
            g.suit=suit;
            ExpectArms(!g.Buy(kit)&&g.TeamCredits==1250&&!g.Owns(kit.Id),"no free launcher");
        }
        g.SuitAction('3');
        ExpectArms(g.suit==2&&g.Buy(kit)&&g.TeamCredits==1250-Army.EquipmentCost(kit.Id),"heavy purchase");
        g.SuitAction('1');
        ExpectArms(g.suit==2&&g.Ammo==3&&g.Reserve==6,"carry restriction");
        player.Place(scene,new(888,1395,64),0);
        g.lastEye=player.Eye;
        var enemy=g.rival;
        enemy.Unit=2;enemy.Hull=600;enemy.Position=player.Eye+new V(0,389,0);
        enemy.NextAttack=enemy.ReassignAt=enemy.ReservedUntil=1e6;
        g.nextShot=0;
        var aim=player.Camera with{Yaw=0,Pitch=Math.Asin((UnitCenter(enemy)-player.Eye).Unit.Z)};
        for(int i=1;i<=3;i++)
        {
            int before=enemy.Hull;
            ExpectArms(g.Fire(aim)&&!g.Fire(aim)&&g.Ammo==3-i&&g.FlightView() is [{Rocket:true,Guided:false}],
                "one dumb rocket at a time");
            ExpectArms(before==enemy.Hull,"missile travel");
            for(int step=0;step<40;step++)g.Advance(player,new GameInput(),1d/30);
            ExpectArms(enemy.Hull==before-180&&g.Hits==i,$"pod impact {i} / {before} -> {enemy.Hull}");
        }
        ExpectArms(!g.Fire(aim)&&g.reloadEnds>g.Time&&g.Ammo==0,"empty cassette");
        g.Time=g.reloadEnds-.1;g.Advance(player,default,.04);
        ExpectArms(!g.Fire(aim)&&g.Ammo==0,"await reload");
        g.Advance(player,default,.075);
        ExpectArms(g.Ammo==3&&g.Reserve==3&&g.Shots==3,"reload from reserve");
        ExpectArms(g.DropCurrent()&&!g.Owns("salvo"),"drop or detach");
        g.SuitAction('1');g.Time+=1.3;
        ExpectArms(g.suit==0,"light allowed after detach");
        if(east)ExpectArms(g.Drops.All(d=>d.Weapon!="salvo"),"platform stays integrated");
        else
        {
            var pod=g.Drops.Single(d=>d.Weapon=="salvo");
            ExpectArms(!g.PickupNearby(true,true,pod),"no light pickup");
            g.SuitAction('3');
            ExpectArms(g.PickupNearby(true,true,pod)&&g.Ammo==3&&g.Reserve==3,"heavy pickup and reserve");
        }
        Console.WriteLine("PASS "+Armory.Name(kit,east)+" 3 flights, 540 armour, 3 reserve after reload, outfit and recovery");
    }
    private static void CheckRockets(Scene scene)
    {
        // This straight stretch of frozen canal is long enough for an
        // unassisted round to miss a laterally moving vehicle.
        for(int armor=0;armor<=2;armor++)
        foreach(var mode in new[]{"direct","optic","lock","air","lost","armour","rift"})
        {
            bool east=mode=="rift",direct=mode=="direct";
            var g=Range(scene,east,out var player);
            g.suit=armor;
            bool assisted=!direct&&mode!="optic";
            if(assisted)g.home.Mask|=1<<Tech.Guidance;
            g.SendTube(g.lastEye,east,0,0);
            g.Time+=FallTime+.1;g.UseBox(0);
            ExpectArms(g.tubeCarried&&g.singleReady,"pickup before launcher trial");
            g.nextShot=0;
            var enemy=g.rival;
            enemy.Unit=mode=="air"?3:2;enemy.Hull=mode=="armour"?550:255;
            enemy.NextAttack=enemy.ReassignAt=enemy.ReservedUntil=1e6;
            V from=new(888,1395,64),point=from+new V(0,1190,0),across=new(1,0,0);
            player.Place(scene,from,0);
            player.Look(0,-Math.Asin((point+new V(0,0,Strongholds.HullOffset(enemy.Unit))-from).Unit.Z)/.0024);
            bool raised=false,locked=false,tracking=false,dropped=false;
            for(int frame=0;frame<156;frame++)
            {
                if(enemy.Unit!=0)
                {
                    double distance=(frame-62)*(frame<62?2.36:5.72);
                    // The replacement leaves by a different lane. A fast rocket
                    // already leading the first hull may hit a replacement
                    // that stays on the exact same course even with no lock.
                    if(mode=="lost"&&frame>=80)distance+=240;
                    enemy.Position=point+across*distance;
                    enemy.Travel+=frame<62?2.36:5.72;
                }
                if(mode=="lost"&&frame==80)enemy.LostAt=g.Time;
                g.Advance(player,new GameInput(Aim:!direct&&frame==24,Fire:frame>=71&&frame<101),1d/30);
                raised|=g.liftTime is >.01 and <.94;
                locked|=g.focusTime>=FocusTime;
                if(g.roundsInFlight.Count!=0)
                {
                    tracking|=g.roundsInFlight[0].Tracking!=null;
                    dropped|=tracking&&g.roundsInFlight[0].Tracking==null;
                }
            }
            string report=$"{mode} / armor {armor} / {g.Shots} shot / {g.Hits} hits / {enemy.Hull} HP / {g.salvage.Count} wrecks";
            ExpectArms(g.Shots==1&&!g.singleReady&&raised!=direct&&locked==assisted&&tracking==assisted,report+" scope");
            if(mode=="lost")ExpectArms(dropped&&g.Hits==0,report+" no reacquire on replacement");
            else if(!assisted)ExpectArms(g.Hits==0&&enemy.Hull==255,report+" evasion");
            else if(mode=="armour")ExpectArms(g.Hits==1&&enemy.Hull==280&&g.salvage.Count==0,report);
            else ExpectArms(g.Hits==1&&enemy.Unit==0&&g.salvage.Count==1&&g.salvage[0].Value>0&&g.salvage[0].Paths is {Length:>2},report);
            Console.WriteLine("PASS "+report);
        }
    }
}
