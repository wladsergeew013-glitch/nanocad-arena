namespace CadDustLab;

public sealed partial class Combat
{
    // Same pair of display buffers as the CAD worker. Alternate directions
    // without advancing the simulation or giving the next frame a warmup.
    private static int CheckVisibility()
    {
        foreach(var map in new[]{ArenaDefinition.Port,ArenaDefinition.Glacier})
        {
            var scene=Scene.Load(map);
            scene.HideInterface=true;
            foreach(bool east in new[]{false,true})
            {
                var g=Range(scene,east,out _);
                int count=0;
                void Check(bool good,string message)
                {
                    if(!good)throw new InvalidOperationException($"{map.Name(UiLanguage.English)} east={east} #{count} {message}");
                    count++;
                }
                Check(Scene.ClipDepth>Math.Sqrt(TacticalView.Width*TacticalView.Width+
                    TacticalView.Height*TacticalView.Height+Scene.SkyCeiling*Scene.SkyCeiling),"diagonal truncated");
                for(int d=500;d<=14800;d+=500)
                {
                    int black=Scene.Mist(0x102033,d,map.Snow,true);
                    int white=Scene.Mist(0xF5FAFF,d,map.Snow,true);
                    Check((white&255)-(black&255)>150,"far silhouette lost contrast at "+d);
                }
                var buffers=new[]{new DisplayProjection(),new DisplayProjection()};
                var target=g.rival;
                g.home.Unit=0;
                target.Unit=3;target.Hull=HullCapacity(3);
                target.AirUntil=target.ReservedUntil=0;
                target.Position=new(5550,1780,1260);
                int face=east?-5011:-5010;
                int turn=0;
                (int count,int tint) Draw(V eye,V goal,bool away,bool zoom=false)
                {
                    var delta=goal-eye;
                    V axis=delta.Unit*(away?-1:1);
                    var camera=new CameraPose(eye,Math.Atan2(axis.X,axis.Y),Math.Asin(axis.Z));
                    var state=g.Snapshot() with{PlayerEye=eye,PlayerYaw=camera.Yaw,Scoped=zoom,Fov=zoom?22:90};
                    var frame=buffers[turn++%2].Draw(scene,g.Time,camera,state);
                    int n=0,color=0;
                    foreach(var patch in frame.Polygons)
                        if(patch.FaceId==face){n++;color=unchecked(color*31+patch.Color);}
                    return(n,color);
                }
                foreach(int d in new[]{1100,2200,3299,3350,3851,5100,8300,10700})
                {
                    V center=UnitCenter(target),eye=center-new V(d,.31*d,-157);
                    var first=Draw(eye,center,false);
                    Check(first.count>1,$"absent at {d} / {first}");
                    Check(Draw(eye,center,true).count==0,"behind camera");
                    Check(Draw(eye,center,false)==first,"180 degree turn left stale model");
                    if(d is 3350 or 5100 or 8300)
                        Check(Draw(eye,center,false,true).count>first.count,"scope did not restore detail "+d);
                }
                target.Unit=1;target.Hull=HullCapacity(1);
                var site=Sector.Location(Sector.Control);
                bool found=false;
                for(int j=0;j<20&&!found;j++)
                {
                    var where=site+Heading(j*2.39)*(320+53*j);
                    if(!scene.TryGroundAt(where,out V pad)||!g.VehicleSpace(1,pad,0))continue;
                    target.Position=pad;
                    var aim=UnitCenter(target);
                    for(int k=0;k<12;k++)
                    {
                        V eye=aim-Heading(Math.PI*k/6)*4130+new V(0,0,1800);
                        if(!scene.CanOccupy(eye)||scene.Trace(eye,aim)<.999)continue;
                        var before=Draw(eye,aim,false);
                        Check(before.count>0,"ground vehicle disappeared "+where);
                        Check(Draw(eye,aim,true).count==0&&Draw(eye,aim,false)==before,"Glint/buggy reappears immediately");
                        Check(Draw(eye,aim,false,true).count>before.count,"ground silhouette through sight");
                        found=true;break;
                    }
                }
                Check(found,"visible ground lane");
                Console.WriteLine($"PASS {map.Name(UiLanguage.English)} east={east} / {count} range, contrast and camera checks");
            }
        }
        return 0;
    }
}
