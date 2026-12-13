using System.Drawing.Imaging;
namespace CadDustLab;
internal sealed partial class GameWindow
{
    internal void FieldReview(string folder)
    {
        using var bitmap=new Bitmap(1280,720);
        using var g=Graphics.FromImage(bitmap);
        Combat.CheckField((name,shot)=>{
            canvas.Paint(g,shot,false,null);
            bitmap.Save(Path.Combine(folder,name+".png"),ImageFormat.Png);
        });
        File.WriteAllText(Path.Combine(folder,"field.txt"),"Port and snow / 8 towers / mixed approach / 16 to 20 participants / two reload tiers / turn rate and 8 module views");
    }
}
public sealed partial class Combat
{
    internal static void CheckField(Action<string,Frame> save)
    {
        static void Check(bool ok,string context){if(!ok)throw new InvalidOperationException("Field review / "+context);}
        {
            var level=Scene.Load(ArenaDefinition.Foundry);
            var view=new Player(level);
            var game=new Combat(level,true);game.RestartRound(view);game.ChangeTeam(Team.CT,view);game.SetBotCount(1,view);
            var actor=game.Bots.Single();
            var center=BombSite.Area(0).Center;
            game.lastEye=center-new V(85,0,0);actor.Eye=center+new V(65,0,0);
            game.carrier=actor.Id;game.lastCharge=actor.Eye;game.Time=10;
            game.lastYaw=-Math.PI*.5;game.ReportSight();
            Check(!game.sightings.Any(s=>s.Visible)&&game.BombView().Marker==null,"no contact behind viewer");
            game.lastYaw=Math.PI*.5;game.Time+=.15;game.ReportSight();
            Check(game.sightings.Length==1&&game.sightings[0].Visible&&game.alertSite==0&&game.reportedCharge==actor.Eye,"report A");
            game.Handle('M');save("contact",level.Render(game.Time,view.Camera,game.Snapshot()));
            var known=actor.Eye;actor.Eye=game.lastCharge=BombSite.Area(1).Center;
            game.Time+=.15;game.ReportSight();
            Check(!game.sightings.Any(s=>s.Visible)&&game.reportedCharge==known&&game.alertSite==0,"cannot track through walls");
            game.Time+=4;game.ReportSight();
            Check(game.reportedCharge==null&&game.alertSite==-1,"expire");
            game.armed=1;Check(game.BombView().Marker==BombSite.Area(1).Center,"planted for both teams");
        }
        foreach(var arena in new[]{ArenaDefinition.Port,ArenaDefinition.Glacier})
        {
            var scene=Scene.Load(arena);var p=new Player(scene);
            var g=new Combat(scene,true);g.RestartRound(p);g.SetBotCount(15,p);
            double basic=g.ReloadTime;
            foreach(bool local in new[]{true,false})
            {
                var faction=local?g.home:g.rival;
                faction.Science=200;
                g.Study(faction,19,local);Check(!Tech.Has(faction.Mask,19),"prerequisite");
                foreach(int index in new[]{3,18,19,20})
                {
                    g.Study(faction,index,local);
                    if(local&&index==19)Check(Math.Abs(g.ReloadTime-basic*.85)<.0001,"reload tier one");
                }
                g.Study(faction,18,local);
            }
            Check(g.Bots.Count==19&&g.Bots.Count(b=>b.Enemy)==10,"recruit past initial limit");
            Check(g.Bots.Select(b=>b.Home).Distinct().Count()==19,"unique homes");
            Check(Math.Abs(g.ReloadTime-basic*.75)<.0001,"reload tier two");
            for(int i=0;i<4;i++)
            {
                var c=Sector.Location(i);Check(scene.CanOccupy(c),"clear site");
                g.sectors[i]=new(i,-1,-1,false);g.TowerState(i,true);
                Check(!scene.CanOccupy(c)&&!scene.CanOccupy(c+new V(65,0,0)),"solid pad");
                foreach(int unit in new[]{1,2,4})
                    Check(!g.VehicleSpace(unit,c,.77),"vehicle cannot cross");
                Check(!scene.InTower(c+new V(0,0,300)),"flight");
                g.BreakTower(i,500);
                Check(scene.CanOccupy(c)&&scene.TowerMask==0,"open after removal");
            }
            Check(g.Wave(-1)==8&&g.Wave(1)==10&&Math.Abs(ScienceRate(0,Held(g.sectors,-1))-1.6)<.00001,"flag income");
            g.sectors[0]=g.sectors[0] with{Contested=true};
            Check(g.Wave(-1)==8.5,"disputed flags do not accelerate deployment");
            g.sectors[0]=g.sectors[0] with{Contested=false};
            var a=g.Bots.Where(b=>!b.Enemy).Take(2).ToArray();
            var flag=Sector.Location(0);g.Time=30;
            for(int i=0;i<2;i++)
            {
                a[i].Eye=flag-new V(196+i*50,0,0);a[i].Role=0;a[i].Watch=-1;
                a[i].LastKnown=flag;a[i].LastSeen=g.Time;a[i].Goal=flag;
            }
            g.FlagApproach(a[0],flag);var wall=g.FlagApproach(a[1],flag);
            Check(!g.sectors[0].Contains(wall)&&a[1].Covering==0,"support holds");
            g.Time+=2;var close=g.FlagApproach(a[0],flag);
            Check(g.sectors[0].Contains(close),"first actor advances");
            a[0].Eye=close;g.Time+=5;
            Check(!g.sectors[0].Contains(g.FlagApproach(a[1],flag)),"cover while taking flag");
            g.RestartRound(p,true);Check(g.Bots.Count==15,"reset");
            // Use an actual hull in the open. After a reset Unit is zero and
            // the navigation anchor can lie inside the scenery.
            var chassis=g.home;
            chassis.Unit=2;chassis.Course=chassis.Azimuth=0;chassis.Position=new V(852,328,64.03);
            V AimPoint()=>g.FrameFor(chassis,false).World(Model(chassis,false).Pivot)+new V(0,290,0);
            var spot=AimPoint();
            // A correctly aligned mount can still have a wall in its path.
            if(!arena.Snow)
            {
                chassis.Azimuth=Math.PI/2;
                Check(!g.Aligned(chassis,spot),"obstruction at port");
                chassis.Azimuth=0;
            }
            bool open=false;
            for(int i=0;i<80;i++)
            {
                var point=new V(-940+216*(i%16),-325+207*(i/16),64.03);
                chassis.Position=g.Ride(2,point,0);
                if(!g.ClearHull(chassis.Position,0))continue;
                spot=AimPoint();
                var line=g.FrameFor(chassis,false);
                if(line.Vector(new V(0,0,1)).Z<.99999||scene.Trace(spot-new V(0,290,0),spot)<1)continue;
                open=true;break;
            }
            Check(open,"level test lane");
            Check(!g.Aligned(chassis,spot),"no sideways flash");
            g.TurnHead(chassis,.025);
            Check(chassis.Azimuth>0&&chassis.Azimuth<.11,"bounded yaw");
            // This tank crosses a quarter turn in 26 ticks. Test the rate as
            // well as the final orientation even when the frame overshoots.
            for(int j=1;j<25;j++)g.TurnHead(chassis,.025);
            Check(Math.Abs(chassis.Azimuth-25*.025*2.45)<.00001,"tank slew rate");
            g.TurnHead(chassis,.025);
            Check(Math.Abs(chassis.Azimuth-Math.PI/2)<.00001,"tank settles");
            Check(g.Aligned(chassis,spot),$"alignment {arena.Snow} {chassis.Azimuth} {chassis.Elevation} {spot}");
            if(arena.Snow)continue;
            var state=g.Snapshot() with{Freeze=0,Hidden=true,Notice="",Actors=Array.Empty<ActorView>(),BoardingTarget=null,OtherVehicles=Array.Empty<BaseView>()};
            var cam=new CameraPose(new V(803,-480,188),.19,-.37);
            for(int team=0;team<2;team++)
            for(int module=0;module<4;module++)
            {
                var v=state.Economy.Home with{East=team==1,Position=scene.GroundNear(new V(863,-173,64)),
                    Unit=2,Hull=HullCapacity(2),Course=-1.24,Azimuth=-.88,Elevation=module==3?.39:.085,Module=module};
                save("head-"+team+"-"+module,scene.Render(0,cam,state with{PlayerEye=cam.Eye,PlayerYaw=0,Economy=state.Economy with{Home=v}}));
            }
        }
    }
}
