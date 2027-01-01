using System.Reflection;
using CadDustLab;

internal static class AidChecks
{
    private const BindingFlags Flags=BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Public;
    private static void Put(object host,string name,object value)
    {
        if(host.GetType().GetField(name,Flags) is {} f)f.SetValue(host,value);
        else host.GetType().GetProperty(name,Flags)!.SetValue(host,value);
    }
    private static object Read(object host,string name)=>host.GetType().GetField(name,Flags)!.GetValue(host)!;
    public static void Matches(string folder)
    {
        foreach(var map in new[]{ArenaDefinition.Port,ArenaDefinition.Glacier})
        {
            var s=Scene.Load(map);
            var p=new Player(s);
            var g=new Combat(s,true);
            g.RestartRound(p,true);g.SetBotCount(15,p);
            if(map.Snow)g.ChangeTeam(Team.CT,p);
            var output=Path.Combine(folder,map.Snow?"snow":"port");
            g.RecordMatches("Benchmark",output);
            var key=new GameInput(Actions:new[]{13});
            int samples=0;
            for(int i=0;i<4800&&!g.MatchComplete;i++)
            {
                g.Advance(p,g.Dead&&!g.MapOpen?new GameInput(Actions:new[]{(int)'M'}):g.Dead&&g.Snapshot().Support.Respawn<=0?key:default,.05);
                if(i%20==0)
                {
                    var snap=g.Snapshot();
                    foreach(var b in snap.Actors)
                        if(b.CareGoal!=null&&(b.Fall!=0||b.CareProgress<=0||!b.Working))
                            throw new InvalidOperationException("invalid rescue pose");
                    samples++;
                }
            }
            g.EndRecording();
            Console.WriteLine($"{map.Name(UiLanguage.English)} {samples} seconds, {g.Bots.Count} at end, {g.Bots.Sum(b=>b.Deaths)} bot losses");
        }
    }

    public static void Run(string folder,Action<string,Frame> save)
    {
        Directory.CreateDirectory(folder);
        using var log=new StreamWriter(Path.Combine(folder,"aid-check.txt"),false){AutoFlush=true};
        foreach(var map in new[]{ArenaDefinition.Port,ArenaDefinition.Glacier})
        foreach(bool east in new[]{false,true})
        {
            string tag=(map.Snow?"snow":"port")+(east?"-east":"-west");
            var scene=Scene.Load(map);
            var p=new Player(scene);
            var g=new Combat(scene,true);
            void Start()
            {
                p=new Player(scene);g=new Combat(scene,true);g.RestartRound(p,true);
                if(east)g.ChangeTeam(Team.CT,p);
                // Keep the starting vehicle parked outside this isolated rescue drill.
                Put(Read(Read(g,"home"),"HQ"),"AutoCrew",false);
                Put(g,"Time",12d);Put(g,"planAt",1000d);Put(g,"aiAt",1000d);g.Bots.Clear();
            }
            Start();
            V origin=p.Eye;
            var path=Enumerable.Range(0,32).Select(i=>new V(Math.Sin(Math.PI*i/16),Math.Cos(Math.PI*i/16),0))
                .First(d=>Enumerable.Range(1,14).All(k=>scene.TryWalk(origin,d*(k*14),out var pos,25)&&
                    scene.CanOccupy(pos)&&scene.Trace(origin,pos)>.999));
            double yaw=Math.Atan2(path.X,path.Y);
            V Spot(double distance)=>scene.GroundNear(origin+path*distance);
            Combat.Bot Bot(int id,double distance,bool medical=false,bool enemy=false)
            {
                var b=new Combat.Bot{Id=id,Home=Spot(distance),Eye=Spot(distance),IsCt=east!=enemy,Enemy=enemy,
                    Role=medical?2:0,NextShot=999,Health=100,WeaponId="arc",Heading=yaw+Math.PI};
                Put(b,"DecideAt",999d);Put(b,"Goal",b.Eye);
                g.Bots.Add(b);return b;
            }
            void Check(bool ok,string part)
            {
                if(!ok)throw new InvalidOperationException(tag+" / "+part+" / "+g.Snapshot().Support+" / "+g.Snapshot().Notice);
                log.WriteLine("OK "+tag+" / "+part);
            }
            void Step(int n=1,bool hold=false)
            {
                for(int i=0;i<n;i++)g.Advance(p,new GameInput(){UseHeld=hold},.025);
            }
            void Key(int key)=>g.Advance(p,new GameInput(Actions:new[]{key}),.025);
            void Down(Combat.Bot b,bool critical=false)
            {
                typeof(Combat).GetMethod("Damage",Flags)!.Invoke(g,new object?[]{b,500d,false,b.Eye,null,null,critical,null,null,null,null,null});
            }
            Frame Shot(string key)
            {
                var frame=scene.Render(g.Time,g.RenderCamera(p),g.Snapshot());
                save("aid-"+tag+"-"+key,frame);
                return frame;
            }
            AidView Self()=>g.Snapshot().Support.Self;
            AidView Status(int id)=>g.Snapshot().Actors.First(x=>x.Id==id).Aid;

            p.Place(scene,origin,yaw);
            g.HurtPlayer(500,p);Step(56);
            Check(g.Dead&&!g.MapOpen&&Self().Stage==CareStage.Waiting&&Self().Seconds>8,"body view stays after fall");
            Key('M');Check(g.MapOpen,"map on demand");
            Key('0');Key('7');
            Check(g.MapOpen&&g.Snapshot().Front.ClassId==0,"preview kit while waiting for aid");
            Key(13);Key('M');Step(68);
            Check(!g.MapOpen&&g.Dead&&!g.DeathScene.Active&&g.Snapshot().DeathCamera&&
                (g.RenderCamera(p).Eye-origin).Length<188,"M keeps the camera at the body");
            var after=g.RenderCamera(p);
            g.Advance(p,new GameInput(1,0,false,284,190,true,true),.05);
            var turned=g.RenderCamera(p);
            Check(g.Dead&&!g.MapOpen&&after.Yaw!=turned.Yaw&&after.Pitch!=turned.Pitch&&g.Shots==0&&
                (turned.Eye-origin).Length<188,"mouse orbits body, no movement or firing");
            Check(Shot("waiting").Labels.Any(l=>l.Text.Contains("КАРТА")),"field shortcut");
            Key('M');
            Check(g.MapOpen&&g.Snapshot().Front.ClassId==1,"M returns to previous selection");
            Key('M');
            Check(g.RenderCamera(p).Yaw==turned.Yaw&&g.RenderCamera(p).Pitch==turned.Pitch,"map preserves both orbit angles");
            Step(170);
            Check(g.Dead&&!g.MapOpen&&Self().Seconds is >1.9 and <3,"aid lasts until wave");
            Step(120);
            Check(g.Dead&&!g.MapOpen&&Self().Stage==CareStage.Deploy&&Self().Seconds==0,"no spontaneous deployment");
            Key('M');Key(13);
            Check(!g.MapOpen&&!g.Dead&&g.Health==100&&Self()==default,"confirmed wave");

            Start();
            p.Place(scene,origin,yaw);
            string kit=g.Weapon.Id;
            ((Dictionary<string,int>)Read(g,"magazines"))[kit]=4;
            Put(g,"grenadeCount",0);
            if(map.Snow&&east)g.RecordMatches("Benchmark",Path.Combine(folder,"aid-demo"));
            g.HurtPlayer(500,p);Step(54);Key('M');
            var a=Bot(2,184,true);var backup=Bot(3,169,true);
            Step(12);
            Check(Self().Stage==CareStage.Coming&&Self().Helper==2&&(int)Read(backup,"Helping")==-1,"one medic per patient");
            Check(Shot("map").Labels.Count(l=>l.Text==(east?"Механик в пути":"Медик в пути"))==1,"one explicit responder on map");
            Key('M');Step(49);
            Check(Self().Stage==CareStage.Treating&&Self().Helper==a.Id&&Self().Progress>0&&
                  (a.Eye-origin).Length<85,$"medic walked to target, gap {(a.Eye-origin).Length:F1}, backup {(backup.Eye-origin).Length:F1}");
            Check(g.Snapshot().Actors.Count(x=>x.CareGoal!=null&&x.Working&&x.CareProgress>0)==1,"one active aid animation");
            Check(Shot("treating").Labels.Any(l=>l.Text.Contains(east?"РЕМОНТ":"ПОМОЩЬ")),"care visible over field");
            Key('M');Step(10);
            Check(g.MapOpen&&Self().Progress>.28,"changing views preserves progress");
            for(int i=0;i<100&&g.Dead;i++)Step();
            Check(!g.Snapshot().Actors.Any(x=>x.CareGoal!=null),"animation cleared");
            Check(!g.Dead&&g.Health==50&&g.Armor==0&&!g.MapOpen&&g.Deaths==1&&(p.Eye-origin).Length<3,"medic returns player in place");
            Check(g.Weapon.Id==kit&&g.Ammo==4&&!g.HasOrb&&g.Snapshot().BeltGrenades.Count==0&&g.Drops.Count==0,"kit and consumables conserved");
            Check((double)Read(a,"NextCare")>g.Time+13&&(int)Read(a,"Helping")==-1,"medic cooldown");
            if(map.Snow&&east)
            {
                Step(23);g.EndRecording();
                var sample=Directory.GetFiles(Path.Combine(folder,"aid-demo"),"*.html").OrderBy(name=>name).Last();
                var rows=File.ReadAllLines(sample).Where(line=>line.StartsWith("<script>frames.push(")).ToArray();
                Check(rows.Count(line=>line.Contains("\"aidLog\":[[0,-1,-1,0]"))==1&&
                    rows.Count(line=>line.Contains("\"aidLog\":[[0,-1,2,"))==1&&rows.Any(line=>line.Contains("\"care\":[[0,2,")),"one injury and one rescue in replay");
            }
            if(!east)
            {
                Start();g.HurtPlayer(500,p);Step(60);
                var stolen=g.Drops.Single(d=>d.Weapon==kit);
                ((List<DropView>)Read(g,"drops")).Remove(stolen);
                Bot(5,44);Step(82,true);
                Check(!g.Dead&&!g.Owns(kit)&&g.Drops.Count==0,"a collected drop stays with its new owner");
            }

            Start();p.Place(scene,origin,yaw);
            var ally=Bot(1,157);Down(ally);Step(44);
            Check(Status(1).Open&&Status(1).Seconds>8,"friendly casualty marked");
            var marked=Shot("marker");
            Check(marked.Labels.Any(l=>l.Text=="9")&&marked.Labels.Any(l=>l.Text=="8.9"||l.Text=="8,9"),"radar and world countdown");
            var responder=Bot(4,119,true);
            Step(20);
            Check(Status(1).Stage==CareStage.Treating&&Status(1).Helper==4,"bot tends bot");
            for(int i=0;i<90&&!ally.Alive;i++)Step();
            Check(ally.Alive&&ally.Health==50&&ally.Deaths==1&&!Status(1).Open,"restored bot leaves no marker");
            Start();p.Place(scene,origin,yaw);
            var friend=Bot(3,52);Down(friend);Step(42);var medic=Bot(2,113,true);Step(23);
            Check(Status(3).Stage==CareStage.Treating,"initial bot claim");
            Step(9,true);
            Check(Status(3).Helper==0&&Status(3).Progress>0&&(int)Read(medic,"Helping")==-1,"player can take over");
            Step(1);Check(!friend.Alive&&g.Snapshot().Support.Progress==0,"release cancels");
            Step(82,true);
            Check(friend.Alive&&friend.Deaths==1&&friend.Health==50,"player returns ally once");

            Start();g.HurtPlayer(500,p);Step(56);
            var nearby=Bot(2,45);
            Step(35,true);
            Check(!g.MapOpen&&g.Dead&&Self().Stage==CareStage.Treating&&Self().Helper==2,"E on field view");
            Step();
            Check(Self().Stage==CareStage.Waiting&&Self().Progress==0,"no hidden progress");
            Step(85,true);
            Check(!g.Dead&&g.Deaths==1&&!g.MapOpen,"manual aid on field view");

            Start();g.HurtPlayer(500,p);Step(55);
            var first=Bot(2,52,true);var reserve=Bot(4,51,true);
            Step(19);
            Check(Self().Helper==2,"first medic assigned");
            Down(first);Step(15);
            Check(Self().Helper==4&&(int)Read(first,"Helping")==-1,"another medic takes over");
            g.ChangeTeam(east?Team.T:Team.CT,p);
            Check(g.Dead&&Self().Stage==CareStage.Deploy&&Self().Loss==LossKind.Transferred&&(int)Read(reserve,"Helping")==-1,"side change clears old claim");
            g.RestartRound(p,true);
            Check(!g.Dead&&Self()==default&&!g.Snapshot().Actors.Any(x=>x.Aid.Open),"restart clears aid");

            Start();g.HurtPlayer(500,p);Step(56);
            var heard=new List<Sound>();
            g.Played+=heard.Add;
            Put(g,"SoundOn",true);
            Key('Q');Key('Q');
            Check(heard.Count(s=>s==Sound.HelpPing)==1&&Self().Stage==CareStage.Waiting&&
                Shot("request").Labels.Any(l=>l.Text.Contains("Нет свободных")),"one request, no available medic");
            var far=Bot(4,181,true);var near=Bot(8,67,true);
            Step(13);Key('Q');
            Check(Self().Helper==8&&(int)Read(far,"Helping")==-1&&heard.Count(s=>s==Sound.HelpReply)==1,"nearest free medic, one radio answer");
            Down(near);Step(14);
            Check(Self().Helper==4&&(int)Read(near,"Helping")==-1,"signal passes to surviving medic");
            Shot("incoming");
            for(int i=0;i<200&&g.Dead;i++)Step();
            Check(!g.Dead&&g.DeathScene.HasBody==false&&g.RenderCamera(p).Eye==p.Eye&&Self()==default,"restored aim after field rescue");
            Start();Bot(1,50,true);Bot(4,80,true);
            Put(g,"Health",51);
            Put(g,"damageUntil",g.Time+1);
            Step(34);Check(g.Health==51,"incoming fire delays healing");
            Step(67);
            Check(g.Health is >=57 and <=60&&g.Snapshot().Actors.Count(x=>x.CareGoal!=null)==1&&
                Shot("dress").Labels.Any(l=>l.Text.StartsWith("+")&&l.Text.Contains("HP")),"one active dressing and visible healing");
            Step(140);
            Check(g.Health==75,"maximum 24 health per patient per treatment");
            Step(90);Check(g.Health==75,"second medic cannot skip recipient cooldown");
            Start();var cut=Bot(4,71,true);Put(g,"Health",61);Step(36);
            int partialHP=g.Health;cut.HitUntil=g.Time+2;Step(80);
            Check(partialHP==64&&g.Health==partialHP&&(int)Read(cut,"Helping")==-1,"wounded medic stops active treatment");
            Start();var allyPatient=Bot(1,73);allyPatient.Health=52;Bot(3,154,true);Step(48);
            Check(allyPatient.Health==58,"healing a living ally");
            Start();var critical=Bot(1,47);Down(critical,true);
            Check(Status(1).Loss==LossKind.Critical&&!Status(1).Open,"critical casualty excluded");
            critical.End=EndEffect.None;Step(85,true);
            Check(!critical.Alive&&!Status(1).Open&&g.Snapshot().Support.Patient==0,"visual change never enables aid");
            foreach(var end in new[]{EndEffect.Helmet,EndEffect.Burst,EndEffect.Acid,EndEffect.Mist})
            {
                Start();g.HurtPlayer(500,p,ending:end);Step(58);Bot(3,55,true);Step(89,true);
                Check(g.Dead&&Self().Stage==CareStage.Deploy&&g.Snapshot().Support.Patient==0&&
                    g.Snapshot().Actors.All(b=>!b.Aid.Open),"final loss "+end);
            }
            Start();var enemy=Bot(4,121,false,true);Down(enemy);Step(39);
            Check(!Status(enemy.Id).Open,"no enemy care signal");
            Bot(5,163,true,true);Step(99);
            Check(enemy.Alive&&enemy.Deaths==1,"opponents revive their own");
        }
        var foundry=Scene.Load(ArenaDefinition.Foundry);
        var body=new Player(foundry);var round=new Combat(foundry,true);
        round.RestartRound(body,true);round.HurtPlayer(500,body);
        if(round.Snapshot().Support.Self!=default||round.Snapshot().Actors.Any(x=>x.Aid.Open))
            throw new InvalidOperationException("Foundry must use its own rules");
        log.WriteLine("OK Foundry / no field aid");
        Console.WriteLine("Field aid checks passed.");
    }
}
