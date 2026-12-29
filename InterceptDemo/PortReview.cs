using System.Drawing.Imaging;

namespace CadDustLab;

internal sealed partial class GameWindow
{
    // Use the ordinary renderer, including visibility, HUD, fog and tactical
    // projection. No illustration is substituted for a frame from the map.
    internal void PortReview(string folder)
    {
        Directory.CreateDirectory(folder);
        using var bitmap=new Bitmap(1280,720);
        using var g=Graphics.FromImage(bitmap);
        var map=Scene.Load(ArenaDefinition.Port);
        var soldier=new Player(map);
        var game=new Combat(map,true);
        game.RestartRound(soldier);
        var view=game.Snapshot() with {Time=16,Freeze=0,Notice=""};
        using var log=new StreamWriter(Path.Combine(folder,"port.txt"));
        void Save(string key,Frame frame)
        {
            canvas.Paint(g,frame,false,null);
            bitmap.Save(Path.Combine(folder,key+".png"),ImageFormat.Png);
            log.WriteLine($"{key}  {frame.Polygons.Count} polygons");
        }
        void Look(string key,V at,V toward,bool foot=false)
        {
            V eye=foot?map.GroundNear(at):at;
            if(foot&&(!map.CanOccupy(eye)||(eye-at).Length>180))
                throw new InvalidDataException(key+" blocked at "+eye);
            var d=toward-eye;
            double yaw=Math.Atan2(d.X,d.Y),pitch=Math.Asin(d.Unit.Z);
            var pose=new CameraPose(eye,yaw,pitch);
            map.HideInterface=!foot;
            Save(key,map.Render(16,pose,foot?view with{PlayerEye=eye,PlayerYaw=yaw}:null));
            map.HideInterface=false;
            log.WriteLine($"eye {eye} / {yaw:F2} {pitch:F2}");
        }
        Look("bay",new(-1617,3812,737),new(486,1646,141));
        Look("port-17",new(3780,4066,881),new(575,1833,96));
        Look("harbor",new(-732,214,1242),new(1216,1865,112));
        Look("quays",new(1160,4312,1808),new(806,990,30));
        Look("approach",new(-2224,1513,583),new(624,2210,103));
        Look("ship",new(2238,745,64),new(1607,1362,110),true);
        Look("fracture",new(3080,2326,252),new(3390,1519,225));
        Look("drydock",new(3064,2873,278),new(2204,1946,205));
        Look("stern",new(-398,2937,64),new(-735,2945,105),true);
        Look("terminal",new(74,588,64),new(974,995,132),true);
        Look("pier",new(432,2888,64),new(590,1420,139),true);
        Look("salt",new(-1493,3301,64),new(-496,2490,92),true);
        Look("wreck",new(126,2429,64),new(-732,2401,113),true);
        Look("beach",new(4402,3127,64),new(5408,3296,125),true);
        Look("customs",new(-2321,576,64),new(-1994,683,96),true);
        Look("trawler",new(5207,3074,64),new(4866,3572,104),true);
        Look("depot",new(-1837,-313,64),new(-861,-138,105),true);
        Look("refinery",new(1572,-1648,64),new(850,-2080,108),true);
        Look("entry",Strongholds.Approach(false),new(-1036,982,150),true);
        Look("east",Strongholds.Approach(true),new(2675,1424,107),true);
        var overview=view with{Field=view.Field with{Open=true,View=new TacticalView(0,0,0)}};
        Save("plan",map.Render(16,soldier.Camera,overview));
        var port=new TacticalView(2,0,0).CenterAt(new V(1095,2220,0));
        Save("plan-piers",map.Render(16,soldier.Camera,overview with{Field=overview.Field with{View=port}}));
        DrawBriefing(g);
        bitmap.Save(Path.Combine(folder,"menu.png"),ImageFormat.Png);

        // A reproducible hands-off match. Capture actual skirmishes with an
        // observer camera, without moving units or triggering weapons.
        var battle=new Combat(map,true,new CombatPreferences(9,1,4,10,Team.T,UiLanguage.Russian,false),16044);
        battle.RestartRound(soldier,true);
        map.HideInterface=true;
        var coast=new PlanDrawing(ArenaDefinition.Port).Terrain.Coast!;
        double next=0;
        int taken=0;
        for(int tick=0;tick<150*40&&!battle.MatchComplete&&taken<12;tick++)
        {
            battle.Advance(soldier,default,.025);
            if(!battle.CanFight||battle.Time<next)continue;
            foreach(var bot in battle.Bots)
            {
                if(!bot.Alive||bot.Eye.Y<604||battle.Time-bot.FiredAt>.024)continue;
                var kind=coast.At(bot.Eye.X,bot.Eye.Y);
                if(kind is Harbor.Soil.Yard or Harbor.Soil.Sand or Harbor.Soil.Road)continue;
                var aim=(bot.AimPoint-bot.Eye) with{Z=0};
                if(aim.Length<82)continue;
                var side=new V(aim.Unit.Y,-aim.Unit.X,0)*(taken%2==0?1:-1);
                var eye=bot.Eye-aim.Unit*126+side*96+new V(0,0,taken%3==0?89:33);
                if(map.Trace(bot.Eye,eye)<.999)continue;
                var toward=bot.Eye+aim.Unit*150-new V(0,0,9);
                var v=toward-eye;
                var camera=new CameraPose(eye,Math.Atan2(v.X,v.Y),Math.Asin(v.Unit.Z));
                var shot=battle.Snapshot();
                var observer=shot with{Field=shot.Field with{Open=false},SpectatorMode=0,Menu=-1};
                Save($"battle-{++taken:00}",map.Render(battle.Time,camera,observer));
                log.WriteLine(FormattableString.Invariant($"match seed 16044 time {battle.Time:F3} / {kind} / bot {bot.Id} @ {bot.Eye}"));
                next=battle.Time+7;
                break;
            }
        }
        if(taken==0)throw new InvalidOperationException("No contact on the waterfront.");
    }
}
