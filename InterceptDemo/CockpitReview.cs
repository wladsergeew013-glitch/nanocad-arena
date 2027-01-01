using System.Drawing.Imaging;
namespace CadDustLab;
internal sealed partial class GameWindow
{
    internal void CareReview(string folder)
    {
        Directory.CreateDirectory(folder);
        using var bitmap=new Bitmap(1280,720);
        using var painter=Graphics.FromImage(bitmap);
        AidChecks.Run(folder,(name,shot)=>{
            canvas.Paint(painter,shot,false,null);
            bitmap.Save(Path.Combine(folder,name+".png"),ImageFormat.Png);
        });
    }
    internal void CockpitReview(string folder)
    {
        Directory.CreateDirectory(folder);
        using var bitmap=new Bitmap(1280,720);
        using var painter=Graphics.FromImage(bitmap);
        using var report=new StreamWriter(Path.Combine(folder,"cabin-check.txt"),false){AutoFlush=true};
        PreviewChecks.Run(folder,(name,shot)=>{
            canvas.Paint(painter,shot,false,null);
            bitmap.Save(Path.Combine(folder,name+".png"),ImageFormat.Png);
        });
        AutopilotChecks.Run(folder,(name,shot)=>{
            canvas.Paint(painter,shot,false,null);
            bitmap.Save(Path.Combine(folder,name+".png"),ImageFormat.Png);
        });
        SquadChecks.Run(folder,(name,shot)=>{
            canvas.Paint(painter,shot,false,null);
            bitmap.Save(Path.Combine(folder,name+".png"),ImageFormat.Png);
        });
        AidChecks.Run(folder,(name,shot)=>{
            canvas.Paint(painter,shot,false,null);
            bitmap.Save(Path.Combine(folder,name+".png"),ImageFormat.Png);
        });
        GroupChecks.Run(folder,(name,shot)=>{
            canvas.Paint(painter,shot,false,null);
            bitmap.Save(Path.Combine(folder,name+".png"),ImageFormat.Png);
        });
        foreach(var map in new[]{ArenaDefinition.Port,ArenaDefinition.Glacier})
        {
            var world=Scene.Load(map);
            foreach(var team in new[]{Team.T,Team.CT})
            for(int i=1;i<=4;i++)
                Combat.CabinChecks(world,team,i,folder,report,(name,shot)=>{
                    canvas.Paint(painter,shot,false,null);
                    bitmap.Save(Path.Combine(folder,name+".png"),ImageFormat.Png);
                });
        }
    }
}
public sealed partial class Combat
{
    internal static void CabinChecks(Scene scene,Team team,int type,string folder,TextWriter report,Action<string,Frame> save)
    {
        var p=new Player(scene);
        bool east=team==Team.CT;
        string id=(scene.Arena.Snow?"snow":"port")+(east?"-east-":"-west-")+type;
        var g=new Combat(scene,true,new CombatPreferences(9,1,4,10,team,UiLanguage.Russian,false));
        g.RestartRound(p);g.Time=g.freezeEnds+1;
        var b=g.home;
        var input=new GameInput(Fire:true);
        int ShotsSeen()=>g.trails.Count+g.shells.Count;
        void Test(bool ok,string part)
        {
            if(!ok)throw new InvalidOperationException(id+" / "+part+" / "+b.Position+" / "+g.sight);
            report.WriteLine(id+" / "+part);
        }
        void Step(GameInput move=default)
        {
            g.Time+=.025;
            g.UpdateCabin(p,move,.025);
        }
        void Shot(string label)
        {
            var snap=g.Snapshot();
            save("cabin-"+id+"-"+label,scene.Render(g.Time,g.chase,snap));
        }
        b.Unit=type;b.Hull=HullCapacity(type);
        b.GearSet=new(new(0,2),new(1,1),type==1?default:new(2,1),type==4?new(3,1):default,new(2,1));
        b.Course=b.Azimuth=b.NextAttack=0;b.Burst=-100;
        b.Position=new V(852,328,64.03);
        bool valid=false;
        for(int i=0;i<60&&!valid;i++)
        {
            var point=new V(852-155*(i%6),328+149*(i/6),64.03);
            b.Position=g.Ride(type,point,0);
            if(!g.ClearHull(b.Position,0))continue;
            valid=true;
            if(type==3)
                for(double z=64.03;z<FlightCeiling+3;z+=3)
                    if(!g.ClearHull(b.Position with{Z=z},0)){valid=false;break;}
        }
        Test(valid&&g.CanFight,"clear test area");
        g.BeginDrive(p);
        Step(input);
        Test(g.cockpit&&g.EntryLeft>0&&ShotsSeen()==0,"entry interlock");
        g.entryEnds=0;
        if(Rig.Bastion(type,east))
        {
            b.GearSet=Rig.StandardArms;
            g.Bots.Clear();g.rival.Unit=0;
            g.drivePitch=-.12;g.orbit=0;
            foreach(var servo in b.Servos)servo.Reset(g.Time);
            for(int i=0;i<18;i++)Step();
            Step(input);
            Test(g.trails.Count==1&&g.trails[0].Kind==TrailKind.Bullet&&b.Servos[1].Next>g.Time&&b.Burst<0,
                "right gun has its own cooldown and no roof flash");
            Shot("mg");
            var frameArm=g.FrameFor(b,false);
            var elbow=frameArm.World(Hardpoint.Center(4,false,1));
            V axis=frameArm.Vector(Hardpoint.Direction(b.Course+b.Servos[0].Yaw,b.Servos[0].Pitch));
            var foe=new Bot{Id=91,Role=2,IsCt=true,Enemy=true,Eye=elbow+axis*110+new V(0,0,21),Health=100};
            var safe=new Bot{Id=92,IsCt=false,Enemy=false,Eye=foe.Eye+new V(0,15,0),Health=100};
            var line=new Bot{Id=93,IsCt=true,Enemy=true,Eye=foe.Eye+new V(0,-18,0),Health=100};
            g.Bots.Add(foe);g.Bots.Add(safe);g.Bots.Add(line);
            Step(new GameInput{RightHeld=true});
            Test(b.Servos[0].Punch&&foe.Health==100&&g.trails.Count==1,"left wind-up does not deal early damage");
            for(int i=0;i<9;i++){Step();g.PodTick(b,false,p,.025);}
            Test(!foe.Alive&&safe.Health==100&&!b.Servos[0].Punch,"fist contact and friendly protection");
            Test(g.BotArmor(line)==Plating.Medium&&line.Health==100-Math.Round(Rig.ArmDamage(b.GearSet.At(1))*.50,MidpointRounding.AwayFromZero),
                "line infantry resists half the same hit");
            Shot("punch");
            g.Bots.Clear();
            b.GearSet=b.GearSet with{Left=new(2,2)};
            foreach(var servo in b.Servos)servo.Reset(g.Time);
            g.BastionPulse();
            Test(!b.Servos[0].Punch&&!b.Servos[1].Punch,"no phantom melee with two guns");
            g.trails.Clear();
            for(int i=0;i<20;i++)Step();
            Step(new GameInput{Middle=true});
            Test(g.trails.Count==1&&g.shells.Count==1&&g.pilotTriggers==6&&b.Burst<0,"simultaneous independent arm weapons");
            g.preferCabin=false;g.SyncCamera();Shot("both");
            return;
        }
        if(type==3)
        {
            for(int i=0;i<320&&b.Position.Z<FlightCeiling;i++)Step(new GameInput(Jump:true));
            Test(b.Position.Z==FlightCeiling&&scene.CanOccupy(g.chase.Eye),"height "+b.Position.Z+" eye "+g.chase.Eye.Z);
        }
        g.drivePitch=.03;
        g.orbit=-1.52;
        b.Azimuth=0;b.Elevation=0;
        Step(input);
        Test(g.sight.State==DriveTracking.Turning&&b.Azimuth is >0 and <.11&&ShotsSeen()==0,"yaw waits");
        if(type==2)Shot("slew");
        bool aligned=false;
        for(int heading=0;heading<16&&!aligned;heading++)
        {
            g.orbit=-1.52+heading*Math.PI/8;
            for(int i=0;i<38;i++)Step();
            aligned=g.sight.State==DriveTracking.Ready;
        }
        Test(aligned,"clear sight");
        b.Elevation=-.55;Step(input);
        Test(g.sight.State==DriveTracking.Turning&&b.Elevation<-.43&&ShotsSeen()==0,"tilt waits");
        for(int i=0;i<38&&ShotsSeen()==0;i++)Step(input);
        Test(g.sight.State==DriveTracking.Ready&&ShotsSeen()==1&&b.Burst==g.Time,"fire after alignment");
        var marker=Dashboard.Marker(g.sight.Point,g.chase);
        Test(!marker.Offscreen&&Math.Abs(marker.X)+Math.Abs(marker.Y)<.001,"project center");
        var direction=Hardpoint.Direction(Math.PI/2-g.chase.Yaw,g.chase.Pitch);
        var behind=Dashboard.Marker(g.chase.Eye-direction*300,g.chase);
        Test(behind.Offscreen&&double.IsFinite(behind.X),"behind camera");
        var rig=Model(b,east);
        var frame=g.FrameFor(b,east);
        bool cannon=b.GearSet.Cannon(type,east);
        var tail=cannon?new Trail(g.shells.Single().Start,g.sight.Point,g.Time,0):g.trails[^1];
        if(cannon)
        {
            var round=g.shells.Single();
            Test(round.Axis.Dot((g.sight.Point-round.Start).Unit)>.99999&&g.sight.Limit==90,"round follows ranged reticle");
        }
        Test((tail.Start-frame.World(rig.Tip(b.Module,b.Hand))).Length<.001&&
             (tail.End-g.sight.Point).Length<.001&&frame.Vector(rig.Along).Dot((tail.End-frame.World(rig.Pivot)).Unit)>.99999,
             "socket, frame and trail");
        if(type==1)
        {
            Test(tail.Kind==TrailKind.Bullet&&tail.Machine==east&&tail.Duration<.12&&
                b.GearSet.Cycle(type)<.11,"scout burst, faction tracer, rate");
        }
        Step(input);
        Test(ShotsSeen()==1&&g.DriverState().Ready>0,"cooldown");
        if(type!=3)
        {
            g.drivePitch=-.88;Step(input);
            Test(g.sight.State==DriveTracking.Limit&&ShotsSeen()==1,"lower stop");
        }
        g.drivePitch=type==3?-.52:-.235;
        g.orbit=type==3?-.56:-.85;
        for(int i=0;i<46;i++)Step();
        Shot("pilot");
        string pref=Path.Combine(folder,"prefs","camera-"+id+".txt");
        g.ReadCameraChoice(pref);
        if(!g.preferCabin)g.Handle('V');
        g.Handle('V');
        var other=new Combat(scene,true);other.ReadCameraChoice(pref);
        Test(!other.preferCabin,"new instance reads chase");
        g.Handle('V');other.ReadCameraChoice(pref);
        Test(other.preferCabin,"new instance reads seat");
        File.WriteAllText(pref,"?");
        other.ReadCameraChoice(pref);
        Test(other.preferCabin,"invalid record defaults to seat");
        b.Module=3;b.Lock=0;b.Seeker=null;b.LookUntil=0;
        g.TrackAuto();
        Test(g.sight.State==DriveTracking.Scan,"auto tracking idle");
        b.Seeker=g.chase.Eye+direction*400;
        g.TrackAuto();
        Test(g.sight.State==DriveTracking.Flight&&g.sight.Point==b.Seeker,"auto effect marker");
        b.Seeker=null;
        if(type==3)
        {
            var enemy=g.rival;
            enemy.Unit=3;enemy.Hull=HullCapacity(3);enemy.AirUntil=0;
            enemy.Position=b.Position+new V(347,0,0);
            b.NextAttack=0;b.Azimuth=Math.PI;g.orbit=0;g.drivePitch=-.12;g.SyncCamera();
            bool acquired=false;
            for(int i=0;i<100&&b.Seeker==null;i++)
            {
                g.Time+=.025;g.TurnHead(b,.025);g.SkyTick(b,enemy,.025);g.TrackAuto();
                if(g.sight.State==DriveTracking.Locked&&g.sight.Point==UnitCenter(enemy))acquired=true;
                if(i==1)Test(g.sight.State==DriveTracking.Turning&&b.Lock==0,"auto turn waits");
            }
            Test(acquired&&g.sight.State==DriveTracking.Flight&&b.Seeker!=null,"tracks airborne unit");
            enemy.Unit=0;
            g.SkyTick(b,enemy,.025);g.TrackAuto();
            Test(g.sight.State==DriveTracking.Scan&&b.Seeker==null,"auto loses old contact");
        }
        if(east&&type is 1 or 2 or 4&&!scene.Arena.Snow)
        {
            // Validate actual gun geometry, including the two new hovercraft
            // and the wide walker arms, independently of the atelier samples.
            for(int kind=0;kind<4;kind++)
            for(int turn=0;turn<12;turn++)
            {
                double yaw=turn*Math.PI/6, pitch=-.16+.085*turn;
                var mount=new Mount(type,true,kind,.31,yaw,pitch);
                var mesh=WorldArt.Vehicle(mount.Pivot+mount.Along*400,true,type,default,.31,0,0,
                    yaw:yaw,elevation:pitch,equipment:default(Rig) with{Main=new(kind,1)}).ToArray();
                var rims=mesh.Where(q=>q.Points.Length>=6&&q.Points.All(p=>
                    Math.Abs((p-mount.Pivot).Dot(mount.Along)-mount.Span*mount.Width)<.001)).ToArray();
                foreach(int h in new[]{-1,1})
                {
                    var eye=mount.Tip(kind,h);
                    var rim=rims.Where(q=>(q.Points[0]-mount.Pivot).Dot(mount.Side)*h>0).ToArray();
                    Test(rim.Length==1&&(rim[0].Points.Aggregate(default(V),(a,q)=>a+q)*
                        (1.0/rim[0].Points.Length)-eye).Length<.01,"paired muzzle "+kind+" / "+turn+" / "+h);
                }
            }
        }
        if(type!=2)return;
        g.shells.Clear();g.SideChecks(p,east,Test,Shot);
        if(!scene.Arena.Snow)
        {
            // Compare the actual front rim vertices to both firing sockets.
            // A changed art asset must still match emission in every direction.
            for(int sample=east?3:0;sample<(east?7:3);sample++)
            {
                int kind=GalleryMesh.Kind(sample);
                for(int turn=0;turn<12;turn++)
                {
                    double yaw=turn*Math.PI/6, pitch=-.16+.085*turn;
                    var mount=new Mount(2,east,kind,.31,yaw,pitch);
                    var parts=new List<Patch>();
                    var model=GalleryMesh.Model(sample);
                    V flat=mount.Side.Cross(new(0,0,1));
                    model.Mounted(parts,mount.Pivot+mount.Along*400,0,mount.Pivot,flat,mount.Side,new(0,0,1),
                        mount.Along,mount.Up,mount.Width,kind,mount.Span,0,1);
                    var rim=parts.SelectMany(q=>q.Points).Where(q=>(q-mount.Pivot).Dot(mount.Along)>mount.Span*mount.Width-.001).Distinct().ToArray();
                    foreach(int h in new[]{-1,1})
                    {
                        var pts=rim.Where(q=>kind is 1 or 2||(q-mount.Pivot).Dot(mount.Side)*h>0).ToArray();
                        var centroid=pts.Aggregate(default(V),(a,q)=>a+q)*(1.0/pts.Length);
                        // "Sota" now has a wider cradle than the original
                        // K-series sample. Keep the sample contract as well.
                        var tip=east?mount.Local(mount.Span,h*GalleryMesh.Offset(sample)*GalleryMesh.Size):mount.Tip(kind,h);
                        Test(pts.Length>=6&&(centroid-tip).Length<.01,
                            GalleryMesh.Name(sample)+" muzzle "+turn+" / "+h);
                    }
                }
            }
        }
        if(!scene.Arena.Snow)
        {
            bool slope=false;
            for(int i=0;i<200&&!slope;i++)
            {
                b.Position=g.Ride(type,new V(-1212+219*(i%20),-413+206*(i/20),64.03),0);
                if(!g.ClearHull(b.Position,0))continue;
                V ground=UnitCenter(b);
                V up=WorldArt.GroundFrame(scene,type,b.Course,ref ground);
                if(up.Z>.998)continue;
                var sloped=g.FrameFor(b,east);
                var target=sloped.World(Model(b,east).Pivot)+new V(221,152,34);
                var angles=RelativeAim(b,east,sloped,target);
                var mount=new Mount(type,east,b.Module,b.Course,angles.Yaw,angles.Pitch);
                Test((sloped.Vector(mount.Along)-(target-sloped.World(mount.Pivot)).Unit).Length<1e-8,
                     "slope follows visible mount");
                slope=true;
            }
            Test(slope,"found hillside");
        }
        // Search actual scenery for a parapet visible beneath the chase camera.
        b.Module=2;b.NextAttack=0;
        g.preferCabin=false;g.drivePitch=-.185;
        for(int i=0;i<160;i++)
        {
            b.Position=g.Ride(type,new V(-940+216*(i%16),-325+207*(i/16),64.03),0);
            if(!g.ClearHull(b.Position,0))continue;
            for(int turn=0;turn<16;turn++)
            {
                g.orbit=turn*Math.PI/8;g.SyncCamera();
                if(g.cockpit)continue;
                g.TrackView(default,2);
                if(g.sight.State!=DriveTracking.Cover)continue;
                int prior=ShotsSeen();
                g.TrackView(input,.025);
                Test(g.sight.State==DriveTracking.Cover&&ShotsSeen()==prior&&b.NextAttack==0,"rear camera cannot bypass cover");
                Shot("cover");return;
            }
        }
        Test(false,"missing cover fixture");
    }
}
