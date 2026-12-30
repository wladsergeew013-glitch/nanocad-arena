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
                (int count,int tint) Draw(V eye,V goal,bool away,bool zoom=false,CombatSnapshot? sceneState=null)
                {
                    var delta=goal-eye;
                    V axis=delta.Unit*(away?-1:1);
                    var camera=new CameraPose(eye,Math.Atan2(axis.X,axis.Y),Math.Asin(axis.Z));
                    var state=(sceneState??g.Snapshot()) with{PlayerEye=eye,PlayerYaw=camera.Yaw,Scoped=zoom,Fov=zoom?22:90};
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
                        // Every object occupies the same unobstructed site,
                        // one per frame. A distant target must not be visible
                        // through an absent wall or tower that blocks its shot.
                        target.Unit=0;
                        var state=g.Snapshot();
                        void Building(int id,CombatSnapshot display,bool detailed)
                        {
                            face=id;
                            var first=Draw(eye,pad,false,sceneState:display);
                            Check(first.count>0,$"missing structure {id} from {eye}");
                            Check(Draw(eye,pad,true,sceneState:display).count==0,"structure behind camera");
                            Check(Draw(eye,pad,false,sceneState:display)==first,"turn to structure "+id);
                            if(detailed)Check(Draw(eye,pad,false,true,display).count>first.count,"zoomed structure "+id);
                        }
                        int slot=Sector.Slot(1,1);
                        var cover=new ShelterWall(pad-new V(9,65,64),pad+new V(9,65,14),0x52607A){Slot=slot,Side=g.Side};
                        Building(-5800-slot,state with{Walls=new[]{cover}},false);
                        var job=new JobView(1,east,pad,pad,Purchase.Bunker,1,1,70,false,false,0,0);
                        Building(-8901,state with{Projects=new[]{job}},true);
                        Building(-5280,state with{Posts=new[]{new Outpost(pad,160,1e6,1e6){Guarded=true,Exit=pad+new V(140,0,0)}}},true);
                        Building(-18600-(int)pad.X,state with{Yards=new[]{new MetalYard(pad,0,0,false)}},true);
                        var extractor=new MetalYard(pad,g.Side,g.Side,false){Hull=ExtractorHull};
                        Building(-18600-(int)pad.X,state with{Yards=new[]{extractor}},true);
                        var scrap=new ScrapHull(32,east,2,pad-new V(0,0,34),pad,.7,12,42);
                        Building(-19700-scrap.Key,state with{Wrecks=new[]{scrap}},true);
                        found=true;break;
                    }
                }
                Check(found,"visible ground lane");
                var yard=g.yards[1] with{Hull=112,Owner=-g.Side,Lift=-g.Side};
                var inRing=g.Snapshot() with{Yards=new[]{yard},YardNumber=1,Menu=-1};
                var panels=new List<ScreenPolygon>();
                var words=new List<ScreenLabel>();
                var at=yard.Point-new V(38,0,0);
                InspectHud.Draw(scene,inRing,at,(yard.Extractor+new V(0,0,39)-at).Unit,panels,words);
                Check(words.Any(w=>w.Text.Contains("EXTRACTOR"))&&words.Any(w=>w.Text.Contains("112 / 260")),"inspect enemy extractor");
                words.Clear();panels.Clear();
                InspectHud.Draw(scene,inRing,at,new V(-1,0,0),panels,words);
                Check(!words.Any(w=>w.Text.Contains("EXTRACTOR")),"extractor behind camera");
                foreach(var (installation,text) in new (MetalYard,string)[]
                {
                    (yard,"Disabling"),(yard with{Lift=g.Side,Owner=g.Side},"Mining"),
                    (yard with{Disputed=true,Locked=true},"Contested"),
                    (new(yard.Point,0,0,false){Changed=g.Time,Cooldown=2.1},"Capture in 3"),
                    (new(yard.Point,0,0,false){Waiting=true},"Clear the base"),
                    (new(yard.Point,0,0,false),"Building")
                })
                {
                    words.Clear();panels.Clear();
                    FieldMeters.Yard(panels,words,inRing with{Yards=new[]{installation}});
                    Check(words.Any(w=>w.Text.Contains(text)),"yard message "+text);
                }
                // An infantry model has one set of geometry. Verify all classes
                // from either side of the former range thresholds.
                foreach(bool medic in new[]{true,false})
                foreach(int suit in new[]{0,1,2})
                foreach(int size in new[]{12,24,52,100,180})
                {
                    var model=new ActorView(17,new V(0,0,64),east,.13,0,false)
                    {
                        Heading=0,Kit="moss",Suit=suit,Speed=68,Medic=medic,Engineer=!medic
                    };
                    V eye=new V(-50,158,9).Unit*(72.0*720/size)+model.Eye;
                    var shapes=WorldArt.Soldier(model,eye,null,scratch:new GeometryScratch()).ToArray();
                    string role=$"role medic={medic} size={size} suit={suit}";
                    Check(shapes.Length>0&&shapes.All(t=>t.Points.All(p=>double.IsFinite(p.Length))),role+" geometry");
                    // Mesh.Part shades RGB together according to the face normal.
                    Check(shapes.Count(t=>{
                        int r=t.Color>>16,g=(t.Color>>8)&255,b=t.Color&255;
                        return medic?r>=130&&g>r&&b>=g-4&&b<=g:r>=140&&g>r*.64&&g<r*.77&&b<r*.23;
                    })>=4,role+" missing plate");
                    if(medic)Check(shapes.Any(t=>t.Color==0x078964),role+" missing badge");
                }
                // No generic dark infantry proxy at the detail transition.
                foreach(int suit in new[]{0,1,2})
                foreach(int size in new[]{12,24,52,79,80,81,120})
                foreach(double facing in new[]{0d,1.35,Math.PI})
                {
                    var model=new ActorView(17,new V(0,0,64),east,.13,0,false)
                        {Heading=facing,Kit="galil",Suit=suit,Speed=68};
                    V eye=new V(-50,158,9).Unit*(72.0*720/size)+model.Eye;
                    var shapes=WorldArt.Soldier(model,eye,null,scratch:new GeometryScratch()).ToArray();
                    int accents=shapes.Count(t=>{
                        int r=t.Color>>16,g=(t.Color>>8)&255,b=t.Color&255;
                        return east?g>r*1.6&&g>87&&b>68&&b<=g*1.12:
                            r>=125&&g>=52&&r>g*1.17&&b<r*.57;
                    });
                    Check(accents>=2,$"unit armour lost / {suit} / {size}px / {facing} / {accents}");
                }
                foreach(int repairer in new[]{19,0})
                {
                    words.Clear();panels.Clear();
                    var unit=inRing.Economy.Home with{Unit=2,Hull=150,RepairEngineer=repairer};
                    Dashboard.Draw(panels,words,inRing with{
                        Economy=inRing.Economy with{Home=unit},Drive=inRing.Drive with{Active=true},BoardingTarget=null},null);
                    Check(words.Any(w=>w.Text.Contains("ENGINEER #19"))==(repairer==19),"driver repair status");
                }
                Console.WriteLine($"PASS {map.Name(UiLanguage.English)} east={east} / {count} range, contrast and camera checks");
            }
        }
        return 0;
    }
}
