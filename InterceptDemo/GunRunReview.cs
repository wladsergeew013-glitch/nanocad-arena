namespace CadDustLab;

public sealed partial class Combat
{
    // Exercise both pilot cameras via the actual trigger and aim controller,
    // including the range where a tracer used to project to less than a pixel.
    private void CheckGunRun(Player p,Action<bool,string> check,Action<string,Frame> save)
    {
        RestartRound(p,true);Time=freezeEnds+1;Bots.Clear();
        foreach(var car in home.Vehicles.Concat(rival.Vehicles))car.Unit=0;
        var b=home;
        b.Unit=3;b.Hull=HullCapacity(3);
        b.GearSet=new(new(0,1),default,default,default,default);
        b.Course=b.Azimuth=b.NextAttack=0;b.Burst=-100;b.Position=new V(-670,168,713);
        BeginDrive(p);
        void Step(bool fire=false){Time+=.02;UpdateCabin(p,new GameInput(Fire:fire),.02);}
        var tag=(scene.Arena.Snow?"snow":"port")+(Side>0?"-west-":"-east-");
        for(int i=0;i<70;i++)Step();
        foreach(bool seat in new[]{true,false})
        for(int kind=0;kind<3;kind++)
        {
            b.GearSet=b.GearSet with{Main=new Part(kind,1)};
            b.NextAttack=0;preferCabin=seat;drivePitch=-.50;orbit=.26;
            for(int i=0;i<56;i++)Step();
            check(cockpit==seat&&sight.State==DriveTracking.Ready,"flight firing solution "+seat+" / "+kind+" "+sight.State);
            trails.Clear();
            Step(true);
            check(trails is [{Human:true,Aerial:true,Miss:false}],"pilot fired actual charge");
            var beam=trails.Single();
            var socket=FrameFor(b,Side<0).World(Model(b,Side<0).Tip(b.Module,b.Hand));
            check((socket-beam.Start).Length<.001&&(beam.End-sight.Point).Length<.001,"muzzle and exact contact");
            for(int i=0;i<128;i++)KeepTrail(new(b.Position,b.Position+new V(24,16,0),Time,42){Secondary=(i&1)==0});
            check(trails.Count==32&&trails[0]==beam,"pilot survives a saturated tracer pool");
            trails.RemoveAll(s=>!s.Human);
            foreach(double age in new[]{.08,.32,.71,.88})
            {
                Time=beam.Time+beam.Duration*age;
                var visual=scene.Render(Time,chase,Snapshot());
                var strips=visual.Polygons.Where(f=>f.FaceId==-5967).ToArray();
                check(strips.Length>=2,"pilot tracer at "+age+" / "+seat+" / "+kind);
                if(Language==UiLanguage.Russian&&(age==.32||kind==0&&age==.71))
                    save(tag+(seat?"cockpit":"chase")+"-"+kind+(age==.71?"-hit":""),visual);
            }
            Time=beam.Time+beam.Duration+.01;
            check(!scene.Render(Time,chase,Snapshot()).Polygons.Any(f=>f.FaceId==-5967),"pilot tracer expires");
        }
    }
}
