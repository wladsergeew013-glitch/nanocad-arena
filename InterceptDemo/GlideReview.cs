namespace CadDustLab;
public sealed partial class Combat
{
    internal void ReviewGlide(Player p,Action<string,Frame> save,TextWriter report)
    {
        foreach(int unit in new[]{1,4})
        {
            RestartRound(p,true);Time=freezeEnds+10;Bots.Clear();rival.Unit=0;
            autoEconomy=false;incomeAt=aiAt=planAt=Time+500;
            var b=home;
            b.Unit=unit;b.Hull=HullCapacity(unit);b.GearSet=default;
            b.Course=b.Azimuth=b.NextAttack=0;b.Burst=-100;b.AirUntil=0;
            b.GlideReady=b.GlideRetry=0;b.Glide=null;
            void Check(bool ok,string part)
            {
                if(!ok)throw new InvalidOperationException($"Glide {unit} / {part} / {Time} / {b.Position} / {b.Glide} / {Driving}");
                report.WriteLine($"Glide {unit} / {part}");
            }
            b.Position=Ride(unit,new V(852,328,64.03),0);
            BeginDrive(p);entryEnds=0;preferCabin=false;SyncCamera();
            bool found=false;
            for(int i=0;i<16&&!found;i++)
            {
                b.Course=b.Azimuth=i*Math.PI/8;
                if(!VehicleSpace(unit,b.Position,b.Course))continue;
                found=TraceGlide(b,Ride(unit,b.Position+Heading(b.Course)*(unit==1?565:468),b.Course),
                    unit==1?232:197,2,out _);
            }
            Check(found,"open line for jump");
            var site=b.Position;
            var press=new GameInput(Actions:new[]{(int)'G'});
            Advance(p,press,.025);
            Check(b.Glide!=null,"G begins");
            var path=b.Glide!.Value;
            double height=0;
            for(int frame=0;frame<100;frame++)
            {
                if(frame==6)BoardOrExit(p);
                if(frame==8)StartGlide();
                if(frame==9)Check(Driving&&b.Glide==path,"no relaunch or ejection in the air");
                var before=b.Position;
                Advance(p,default,.025);
                if(!GravFree(b,b.Position)||(b.Position-before).Length>24)Check(false,"continuous collision path");
                height=Math.Max(height,b.Position.Z-site.Z);
                if(frame==31)
                {
                    Check(DriverState().Speed>200&&Math.Abs(DriverState().Speed-Across(before,b.Position)/.025)<.01,"actual horizontal speed");
                    foreach(bool inside in new[]{true,false})
                    {
                        preferCabin=inside;SyncCamera();
                        var camera=RenderCamera(p);
                        Check((camera.Eye-p.Eye).Length>18,"mounted camera "+inside);
                        for(int kind=0;kind<4;kind++)
                        {
                            b.Module=kind;
                            var shot=scene.Render(Time,camera,Snapshot() with{Notice=""});
                            save((inside?"glide-cab-":"glide-")+unit+(kind==0?"":"-"+kind),shot);
                        }
                        b.Module=0;
                    }
                    var pivot=FrameFor(b,true).World(default);
                    Check(pivot.Z>site.Z+110,"muzzle frame follows chassis");
                }
            }
            Check(height>177&&b.Glide==null&&(b.Position-path.To).Length<.1,"soft touchdown");
            Check(CurrentWave==null&&tremors.Count==0&&waveTime<path.Start,"no pulse or debuff");
            Advance(p,press,.025);
            Check(b.Glide==null&&b.GlideReady>Time,"cooldown blocks G");
            b.Position=site;Time=b.GlideReady+.01;StartGlide();
            Check(b.Glide!=null,"ready after delay");
            var occupied=b.Glide!.Value.To;
            Bots.Add(new Bot{Id=1,Health=100,Eye=occupied,Enemy=true});
            for(int j=0;j<175;j++){Time+=.025;FlyGlider(b);}
            Check(b.Glide==null&&Across(b.Position,occupied)>55&&Bots[0].Health==100,"divert from occupied landing");
            Bots.Clear();ResetDrive();
        }
    }
}
