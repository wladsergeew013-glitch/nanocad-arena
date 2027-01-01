namespace CadDustLab;
public sealed partial class Combat
{
    // Match coordinates and the real firing path. Exercise both bore signs,
    // a fixed turret and a slewing mount, including the retracted muzzle.
    private void RecoilReview(Player p,Action<string,Frame> save,TextWriter report)
    {
        bool east=Side<0;
        var up=new V(0,0,1);
        var forward=new V(1,1,0).Unit;
        var port=up.Cross(forward);
        void Test(bool ok,string part)
        {
            if(!ok)throw new InvalidOperationException("Recoil / "+part);
            report.WriteLine("OK   recoil / "+part);
        }
        foreach(int unit in east?new[]{2,4,Titan.Colossus}:new[]{2,Titan.Rampart})
        {
            foreach(int kind in Titan.Is(unit)?new[]{0}:new[]{0,2,1})
            {
                var fit=Titan.Is(unit)?Titan.Outfitting:new Rig(new(kind,1),default,default,default,default);
                var rig=new Mount(unit,east,kind,.27,.54,.11);
                foreach(int hand in new[]{-1,1})
                {
                    bool pair=rig.Port>0||unit==2&&kind==0;
                    string tag=unit+" "+east+" "+kind+" "+hand;
                    foreach(double t in new[]{0,.084,.27,BarrelMotion.Recovery})
                    {
                        double pulse=BarrelMotion.Pulse(t,true),slide=BarrelMotion.Slide(unit,kind,pulse);
                        var model=WorldArt.Vehicle(rig.Pivot+rig.Along*310+rig.Side*7,east,unit,default,.27,0,t,yaw:.54,elevation:.11,
                            flash:pulse,emitterSide:hand,equipment:fit).ToArray();
                        foreach(int j in new[]{hand,-hand})
                        {
                            if(!pair&&j!=hand)break;
                            V target=up*(Mount.Hover(unit,east)*Math.Sin(t*2.7))+rig.Tip(kind,j)-rig.Along*((j==hand?slide:0)*rig.Width);
                            // The barrel face has a small decorative lip on three chassis.
                            double miss=double.MaxValue;
                            foreach(var face in model)
                            {
                                if(face.Points.Length<6)continue;
                                V middle=default;
                                foreach(var vertex in face.Points)middle+=vertex;
                                miss=Math.Min(miss,(middle*(1.0/face.Points.Length)-target).Length);
                            }
                            // The four individual bores of the rotary mount surround the axis.
                            double lip=unit==Titan.Colossus?.82:kind==1&&!east?5.1:.34;
                            if(miss>lip)throw new InvalidOperationException($"Bore {tag} / {j} at {t} misses by {miss}");
                        }
                    }
                    Test(BarrelMotion.Slide(unit,kind,1)==0&&BarrelMotion.Slide(unit,kind,0)==0&&
                        BarrelMotion.Slide(unit,kind,.84)>BarrelMotion.Slide(unit,kind,.42),"stroke and return "+tag);
                }
            }
        }
        foreach(int unit in east?new[]{2,4}:new[]{2,Titan.Rampart})
        {
            ResetDrive();RestartRound(p,true);Time=freezeEnds+32;
            home.Unit=unit;home.Hull=HullCapacity(unit);home.Floor=Titan.Is(unit)?scene:null;
            home.GearSet=Titan.Is(unit)?Titan.Outfitting:default;
            home.Position=new(1284,-1256,64.03);
            home.Course=home.Azimuth=Math.PI/4;home.Elevation=.019;
            home.Burst=-100;home.Hand=1;home.NextAttack=0;
            home.Autonomous=true;home.AirUntil=0;home.Travel=0;home.Manual=false;entryEnds=0;pilotTriggers=0;
            rival.Unit=0;
            Bots.Clear();trails.Clear();shells.Clear();bursts.Clear();
            if(unit==Titan.Rampart)
                for(int s=-1;s<=1;s+=2)
                {
                    var place=home.Position+forward*485+port*(s*225);
                    Bots.Add(new Bot{Id=Bots.Count+1,IsCt=true,Enemy=true,Health=900,Eye=place with{Z=scene.RoadLevel(place)}});
                }
            foreach(var servo in home.Servos)servo.Reset(Time);
            scene.HideInterface=true;
            int firings=0;var ports=new int[2];
            string id="bore-"+(east?"ct":"t")+unit+"-";
            for(int i=0;i<111;i++)
            {
                const double dt=.02;
                Time+=dt;
                foreach(var b in Bots)b.Eye+=port*(b.Id==1?-.7:.7);
                if((i==19||i==79)&&Time>=home.NextAttack)
                {
                    var frame=FrameFor(home,east);
                    var mount=Model(home,east);int hand=-home.Hand;
                    V tip=Emit(home,east);
                    SendShell(home,tip,frame.Vector(mount.Along),true);
                    var shell=shells[^1];
                    Test((shell.Start-frame.World(mount.Tip(0,hand))).Length<.001&&shell.Point==shell.Start&&
                        home.View(east,Time).BarrelPulse==1,id+"origin "+hand);
                    firings++;
                }
                if(unit==Titan.Rampart)
                {
                    PodTick(home,east,p,dt);
                    for(int j=0;j<2;j++)
                    {
                        var servo=home.Servos[j];
                        if(servo.Burst!=Time)continue;
                        ports[j]|=servo.Bore<0?1:2;
                        var socket=Hardpoint.Turn(Hardpoint.Center(unit,east,j+1),home.Course);
                        var tip=Hardpoint.PodTip(socket,unit,1,home.Course+servo.Yaw,servo.Pitch,servo.Bore);
                        var world=FrameFor(home,east).World(tip);
                        if(!trails.Any(t=>t.Time==Time&&(t.Start-world).Length<.001))
                            throw new InvalidOperationException("Sponson trace lost its bore");
                    }
                }
                TickRounds(p,dt);
                if(i==19||i==23||i==42||i==83)
                {
                    var center=home.Position+up*(unit==Titan.Rampart?30:8)+forward*(unit==Titan.Rampart?73:39);
                    var eye=center+(port*.82+forward*.57)*(unit==Titan.Rampart?415:275)+up*(unit==Titan.Rampart?94:60);
                    var ray=(center-eye).Unit;
                    var snap=Snapshot() with{Drive=default,Hidden=true,PlayerEye=eye,Notice="",ShoulderView=false};
                    save(id+i.ToString("000"),scene.Render(Time,new CameraPose(eye,Math.Atan2(ray.X,ray.Y),Math.Asin(ray.Z)),snap));
                }
            }
            Test(firings==2&&home.View(east,Time).BarrelPulse==0,id+"both barrels and reset");
            if(unit==Titan.Rampart)Test(ports[0]==3&&ports[1]==3,id+"four machine gun muzzles");
            scene.HideInterface=false;
        }
    }
}
