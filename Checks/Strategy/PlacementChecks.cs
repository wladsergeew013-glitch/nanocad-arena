namespace CadDustLab;
public sealed partial class Combat
{
    // One observer, one fixed patch of ground. Reuse it from four sides,
    // standing and crouched, with the same horizontal distance for each offer.
    static int CheckPads(string root)
    {
        Directory.CreateDirectory(root);
        using var rows=new StreamWriter(Path.Combine(root,"placements.tsv"));
        rows.WriteLine("map\tside\tband\tangle\tposture\titem\twantedX\twantedY\tactualX\tactualY\tdistance\tstage\treason");
        foreach(var map in new[]{ArenaDefinition.Port,ArenaDefinition.Glacier})
        {
            var scene=Scene.Load(map);
            foreach(bool east in new[]{false,true})
            {
                var g=Range(scene,east,out var p);
                foreach(var craft in g.home.Vehicles.Concat(g.rival.Vehicles))craft.Unit=0;
                g.suit=0;g.Health=100;
                string tag=(map.Snow?"snow":"port")+(east?"-east":"-west");
                void Check(bool good,string part)
                {
                    if(!good)throw new InvalidOperationException(tag+" / "+part+" / "+g.projection+" / "+g.problem);
                }
                for(int band=-1;band<=1;band++)
                {
                    int[] tested=new int[2],allow=new int[2],delivered=new int[2];
                    var reasons=new Dictionary<string,int>();
                    for(int i=-3;i<=3;i++)
                    for(int j=-4;j<=4;j++)
                    {
                        V desired=new(TacticalView.WorldMid.X+band*3840+i*402,TacticalView.WorldMid.Y+j*638,64.03);
                        if(!scene.TryGroundAt(desired,out V point))continue;
                        for(int view=0;view<4;view++)
                        {
                            double yaw=view*Math.PI*.5;
                            var delta=new V(Math.Sin(yaw),Math.Cos(yaw),0);
                            double length=170;
                            if(!scene.TryGroundAt(point-delta*length,out V origin)||Math.Abs(origin.Z-point.Z)>3)continue;
                            if(scene.Trace(origin,point-new V(0,0,45))<.999)continue;
                            for(int pose=0;pose<=1;pose++)
                            {
                                V eye=origin;
                                if(pose!=0&&!scene.TryStance(origin,true,true,out eye))continue;
                                g.lastEye=eye;g.lastYaw=yaw;g.lastCrouched=pose!=0;
                                double pitch=-Math.Atan((eye.Z-point.Z+64)/length);
                                for(int slot=2;slot<=(east?2:4);slot++)
                                {
                                    var camera=new CameraPose(eye,yaw,pitch);
                                    int price=CallRules.Price(slot);
                                    g.TeamCredits=2400;g.home.HQ.Calls.Player[slot-1]=0;
                                    g.stock.Grant(CallRules.StrikePass);g.callsOpen=true;
                                    g.CallKey('0'+slot);
                                    Check(g.projecting&&g.TeamCredits==2400,"select free preview");
                                    g.UpdateProjection(camera);
                                    tested[pose]++;
                                    var at=g.projection;
                                    bool valid=g.clearPad;
                                    if(valid)allow[pose]++;
                                    var note=g.problem;
                                    g.ConfirmPad();
                                    bool ok=g.TeamCredits==2400-price;
                                    Check(g.tickets==CallRules.StrikePass,"independent strike award");
                                    Check(valid==ok,"preview and commit disagree");
                                    Check(!ok||Across(at,point)<9,"projected site drift");
                                    Check(ok||!string.IsNullOrWhiteSpace(note),"missing rejection hint");
                                    var stage=ok?"arrived":valid?"commit":"preview";
                                    if(ok)
                                    {
                                        delivered[pose]++;
                                        Check(!g.projecting&&g.BudgetView().Wait(slot)>0,"paid and cooling down");
                                        Check(slot==2?g.postsInPlay.Count==1:g.crates.Count==1,"one delivery");
                                    }
                                    else
                                    {
                                        Check(g.projecting&&g.TeamCredits==2400&&g.BudgetView().Wait(slot)==0,"denied order is free");
                                        reasons[note]=reasons.GetValueOrDefault(note)+1;
                                    }
                                    rows.WriteLine(FormattableString.Invariant($"{tag.Split('-')[0]}\t{tag.Split('-')[1]}\t{band}\t{view}\t{pose}\t{slot}\t{point.X:0}\t{point.Y:0}\t{at.X:0.0}\t{at.Y:0.0}\t{Across(at,point):0.0}\t{stage}\t{note}"));
                                    g.projecting=false;g.postsInPlay.Clear();g.crates.Clear();
                                }
                            }
                        }
                    }
                    Check(tested[0]>0&&tested[0]==tested[1],"missing stance");
                    Check(allow[0]==allow[1]&&allow[0]*5>tested[0]*4,"unexpected blocked region "+band);
                    Console.WriteLine($"{tag} {band} stand {delivered[0]}/{tested[0]}, crouch {delivered[1]}/{tested[1]}, allowed {allow[0]}/{allow[1]} | "+
                        string.Join(", ",reasons.OrderByDescending(x=>x.Value).Select(x=>x.Key+"="+x.Value)));
                }
            }
        }
        return 0;
    }
}
