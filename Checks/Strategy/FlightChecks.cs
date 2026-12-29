namespace CadDustLab;

public sealed partial class Combat
{
    private static int FlightChecks()
    {
        foreach(var map in new[]{ArenaDefinition.Port,ArenaDefinition.Glacier})
        {
            var scene=Scene.Load(map);
            foreach(bool east in new[]{false,true})
            {
                var game=Range(scene,east,out var p);
                game.AerialGuns(p);
            }
        }
        return 0;
    }

    private void AerialGuns(Player player)
    {
        int count=0;
        void Require(bool good,string message)
        {
            if(!good)throw new InvalidOperationException($"Weapons / {scene.Arena.Name(Language)} side {Side} #{count} {message}");
            count++;
        }
        autoEconomy=false;planAt=aiAt=incomeAt=1e6;
        home.Unit=rival.Unit=3;home.Hull=rival.Hull=HullCapacity(3);
        home.Course=0;home.AirUntil=rival.AirUntil=0;
        home.Position=new(TacticalView.West+290,TacticalView.South+295,FlightRules.Ceiling);
        rival.Position=new(TacticalView.East-320,TacticalView.North-340,980);
        double diagonal=(UnitCenter(home)-UnitCenter(rival)).Length;
        Require(diagonal/36>360&&FlightRules.WeaponRange>Math.Sqrt(TacticalView.Width*TacticalView.Width+
            TacticalView.Height*TacticalView.Height+Scene.SkyCeiling*Scene.SkyCeiling),"diagonal reach");
        cabin=player;entryEnds=0;
        void Face(V aim)
        {
            var origin=UnitCenter(home)+new V(0,0,45);
            var toward=(aim-origin).Unit;
            chase=new(origin,Math.Atan2(toward.X,toward.Y),Math.Asin(toward.Z));
        }
        void Fire()
        {
            for(int i=0;i<36;i++){Time+=.02;TrackView(new GameInput(Fire:true),.02);}
        }
        PilotConfig.Selected=0;
        foreach(int kind in new[]{0,1,2})
        {
            home.Module=kind;home.NextAttack=0;
            int before=rival.Hull=HullCapacity(3);
            Face(UnitCenter(rival));Fire();
            Require(rival.Hull<before&&sight.State==DriveTracking.Ready&&sight.Meters>360,
                $"pilot gun range / {kind} {sight}");
        }
        home.GearSet=new(default,default,default,new(3,1),default);
        PilotConfig.Selected=3;
        rival.Hull=HullCapacity(3);
        Face(UnitCenter(rival));Fire();
        Require(rival.Hull<HullCapacity(3)&&home.Servos[2].State==DriveTracking.Ready,"anti-air pod across map");
        PilotConfig.Selected=0;home.GearSet=default;
        // Interception over the entire map including missile travel, not just
        // a lock indicator on the HUD. A stationary test target isolates range.
        void AntiAir(bool ground)
        {
            home.Unit=ground?1:3;home.Module=3;home.NextAttack=0;
            int before=rival.Hull=HullCapacity(3);
            bool launched=false;
            for(int i=0;i<690&&rival.Hull==before;i++)
            {
                Time+=.025;
                TurnHead(home,.025);SkyTick(home,rival,.025);
                launched|=home.Seeker!=null;
            }
            Require(launched&&rival.Hull<before,$"air lock and hit / ground {ground} / {home.Lock} {home.Elevation}");
        }
        AntiAir(false);
        home.Position=new(888,1395,64.03);
        rival.Position=home.Position with{Z=FlightRules.Ceiling};
        AntiAir(true);
        // Fire down at an actual target from the ceiling and ensure a newly
        // built solid roof occludes exactly the same line of fire.
        home.Unit=3;home.Module=0;home.NextAttack=0;home.GearSet=default;
        home.Position=rival.Position+new V(50,-56,0);
        rival.Unit=0;
        var enemy=new Bot{Id=8,Enemy=true,IsCt=Side>0,Eye=new(888,1395,64.03),Health=100};
        Bots.Add(enemy);
        V chest=enemy.Eye-new V(0,0,24);
        Face(chest);
        var previous=scene.Shelters;
        try
        {
            scene.Shelters=new[]{new ShelterWall(enemy.Eye-new V(111,111,-50),enemy.Eye+new V(111,111,81),0)};
            Fire();
            Require(enemy.Health==100,"cover stops plunging fire");
        }
        finally{scene.Shelters=previous;}
        Fire();
        Require(enemy.Health<100,$"fire straight down from high altitude / {sight}");
        Console.WriteLine($"PASS {scene.Arena.Name(Language)} side {Side} / {count} flight weapon checks / target {diagonal/36:0} m");
    }
}
