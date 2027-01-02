namespace CadDustLab;
internal sealed partial class GameWindow
{
    private static void SuperheavyReview(Action<string,Frame> save,TextWriter report)
    {
        foreach(var map in new[]{ArenaDefinition.Port,ArenaDefinition.Glacier})
        foreach(bool east in new[]{false,true})
        {
            var scene=Scene.Load(map);
            var game=new Combat(scene,true,new CombatPreferences(9,1,4,10,east?Team.CT:Team.T,
                map.Snow?UiLanguage.English:UiLanguage.Russian,false));
            game.ReviewMerit(new Player(scene),save,report);
        }
    }
}
public sealed partial class Combat
{
    internal void ReviewMerit(Player p,Action<string,Frame> save,TextWriter report)
    {
        bool east=Side<0;
        int big=Titan.Model(east);
        var key=(scene.Arena.Snow?"snow":"port")+(east?"-ct-":"-t-");
        void Check(bool ok,string part)
        {
            if(!ok)throw new InvalidOperationException($"{key} {part}, {Time}, {home.Unit} / {home.Position} / {vouchers} / {FactoryTicket()} / {Driving} {sight} ({home.NextAttack}) / {pilotTriggers} shells={shells.Count}");
            report.WriteLine($"OK   {key} {part}");
        }
        void Start()
        {
            ResetDrive();RestartRound(p,true);Time=freezeEnds+15;
            autoEconomy=false;incomeAt=aiAt=planAt=Time+500;
            home.HQ.Queue.Clear();home.Generator=2;home.Mask=7<<6;home.HQ.Works=2;
            rival.Unit=home.Unit=0;home.Power=100;TeamCredits=4900;home.HQ.Metal=160;
            Bots.Clear();CloseMenu();noticeUntil=0;
        }
        void LineClick(int row,int column)
        {
            pointer=new(column==4?528:Hangar.ChipX(column)+61,Hangar.RowY(row)+35,0);
            MapClick();
        }
        Start();
        void Terminal()
        {
            p.Place(scene,CampusPad(CampusSlot(east,false))+new V(east?-185:185,0,64.03),east?Math.PI/2:-Math.PI/2);
            Advance(p,default,.025);
            Advance(p,new GameInput(Actions:new[]{(int)'E'}),.025);
            Check(MapOpen&&garageOpen&&factoryVisit,"on site terminal");
        }
        Terminal();
        LineClick(0,1);
        Check(garageOpen&&!treeOpen&&Snapshot().Notice.Contains("M → 5"),"locked line explains research in place");
        home.Mask|=1<<Tech.FactoryReserve;
        int balance=TeamCredits;
        double charge=home.Power;
        pointer=default;
        if(!scene.Arena.Snow)save(key+"factory-open",scene.Render(Time,RenderCamera(p),Snapshot()));
        LineClick(0,2);LineClick(1,1);
        var lines=home.HQ.Factories;
        Check(bench==0&&lines[0].Unit==Hangar.Model(2,east)&&lines[1].Unit==Hangar.Model(1,east)&&
            lines[0].Manual&&lines[1].Manual&&TeamCredits==balance&&home.Power==charge,"two free orders, no budget or crew changes");
        double readyAt=lines[0].ReadyAt;
        Time+=21;LineClick(0,3);
        Check(lines[0].Unit==3&&lines[1].Unit==Hangar.Model(1,east)&&lines[0].ReadyAt==readyAt,"change free aircraft with progress");
        if(!scene.Arena.Snow)save(key+"factory-timer",scene.Render(Time,RenderCamera(p),Snapshot()));
        Time=readyAt+.1;FactoryTick(home,.1);
        Check(lines[0].Active!=null&&lines[1].Active!=null&&lines[1].Active!.FactoryWaiting,"ready seats");
        pointer=new(560,283,0);MapClick();
        Check(manageFleet,"crew tab");
        if(!scene.Arena.Snow)save(key+"factory-crew",scene.Render(Time,RenderCamera(p),Snapshot()));
        MapClick();Check(!manageFleet,"return to free orders");
        LineClick(0,0);
        Check(lines[0].Unit==1&&lines[0].Active?.Unit==3,"replacement preserves current vehicle");
        if(!scene.Arena.Snow)save(key+"factory-board",scene.Render(Time,RenderCamera(p),Snapshot()));
        LineClick(1,4);
        Check(awaitingSeat==lines[1].Active&&TeamCredits==balance&&home.Power==charge,"one click free seat");
        bool firstVisit=true;
        void Visit()
        {
            Terminal();
            int k=Hangar.Action(new V(215,297,0),east);
            Check(k=='L',"visible special orders button");
            Check(Hangar.Action(new V(605,102,0),east)=='L',"fifth factory chassis opens the superheavy");
            if(firstVisit)
            {
                save(key+"factory-five",scene.Render(Time,RenderCamera(p),Snapshot()));
                k=Hangar.Action(new V(605,102,0),east);firstVisit=false;
            }
            Advance(p,new GameInput(Actions:new[]{k}),.025);
            Check(SpecialPanel&&specialOrder==big,"factory panel and model");
        }
        void Shoot(string name)
        {
            save(key+name,scene.Render(Time,RenderCamera(p),Snapshot()));
        }
        Start();
        int cash=TeamCredits,score=xp;
        for(int i=1;i<=5;i++)
        {
            Time+=i<=2?.84:4.1;
            var target=new Bot{Id=i,IsCt=!east,Health=1,Enemy=true,Eye=p.Eye+new V(76+i,0,0)};
            Damage(target,870,true,target.Eye,item:"STRUT");
            Check(!target.Alive&&run==i,"credited elimination "+i);
        }
        Check(vouchers==625&&xp==score+5*35+40&&medal.Kind==Citation.Streak&&TeamCredits==cash,"direct and rapid rewards");
        Time+=.25;Shoot("streak");
        EndRun();
        Check(run==0&&medal.Kind==Citation.None&&vouchers==625,"personal points survive death");
        int held=vouchers;
        Earn(new Bot{Id=6,Health=100});
        Check(held==vouchers,"no bot rewards");
        var enemy=rival;enemy.Unit=2;enemy.Hull=10;
        enemy.Position=Strongholds.Bay(!east);Time+=.9;
        HitUnit(enemy,100,true);HitUnit(enemy,100,true);
        Check(enemy.Unit==0&&vouchers==held+200&&medal.Kind==Citation.Vehicle&&xp==score+260,"one bonus for a wreck");
        Time+=.27;Shoot("wreck");
        Visit();
        if(!scene.Arena.Snow)save(key+"insufficient",Hangar.Draw(Snapshot()));
        int before=vouchers;
        Command(13);
        Check(vouchers==before&&awaitingSeat==null,"insufficient balance");
        vouchers=2200;TeamCredits=0;home.Power=0;home.HQ.Metal=0;
        home.HQ.Works=1;
        Command(13);Check(vouchers==2200&&awaitingSeat==null,"factory II required");
        home.HQ.Works=2;home.Mask=3<<6;
        Command(13);Check(vouchers==2200&&awaitingSeat==null,"chassis III required");
        home.Mask=7<<6;noticeUntil=0;
        for(int i=0;i<5;i++)
        {
            int target=PassScreen.Action(new V(-665,156-109*i,0));
            Command(target);
            Check(FactoryTicket().Model==OrderPass.Index(i,east),"select "+i);
            if(i==4||i==2)save(key+"order-"+i,Hangar.Draw(Snapshot()));
        }
        Check(FactoryTicket().Denied.Length==0,"personal funding with empty HQ budget");
        Command(PassScreen.Action(new V(-36,-313,0)));
        Check(vouchers==400&&TeamCredits==0&&home.Power==0&&home.HQ.Metal==0&&awaitingSeat==home&&home.Unit==big,"debit and deploy");
        Check(FactoryBlock(home,big,Language).Length>0&&home.GearSet==Titan.Outfitting,"one superheavy at a time");
        BoardDelivery(p);Check(Driving,"enter own machine");
        entryEnds=0;home.NextAttack=0;
        Check(home.Hull==HullCapacity(big)&&CountGround(home,false)==6,"six slots and full hull");
        foreach(bool inside in new[]{true,false})
        {
            preferCabin=inside;SyncCamera();
            Advance(p,default,.025);
            Shoot(inside?"cab":"chase");
        }
        for(int i=0;i<32&&shells.Count==0;i++)Advance(p,new GameInput(Fire:true),.025);
        Check(shells.Count==1&&shells[0].Unit==big&&shells[0].Personal,"real trigger");
        V from=shells[0].Start;
        Check(from.Z>home.Position.Z+(east?186:42),"muzzle height");
        Check(Math.Abs(home.GearSet.Radius(big)-(east?396:234))<.01,"blast radius");
        Shoot("fire");
        for(int i=0;i<115;i++)Advance(p,default,.025);
        Check(shells.Count==0,"projectile finishes");
        var forward=new V(1,1,0).Unit;var up=new V(0,0,1);var port=up.Cross(forward);
        home.Course=home.Azimuth=Math.PI/4;home.Elevation=0;
        var origin=UnitCenter(home);double scale=Strongholds.Scale(big);
        bool Crosses(V where,V direction)
        {
            V spot=origin+where*scale;
            var hit=VehicleHit(spot-direction*720,spot+direction*720,home,out var normal);
            return hit<1&&normal.Length>.99&&normal.Dot(direction)<0;
        }
        Check(Crosses(up*(east?137:33),forward),"turret volume");
        if(east)
        {
            Check(Crosses(up*78,port),"mast");
            for(int s=-1;s<=1;s+=2)
            for(int j=-1;j<=1;j+=2)
            {
                Titan.Leg(default,forward,port,home.Travel,scale,s,j,out _,out var knee,out var foot,out _);
                Check(Crosses((knee+foot)*.5,port),"support leg "+s+"/"+j);
            }
            Check(VehicleHit(origin-forward*650,origin+forward*650,home)==1,"empty arch under body");
        }
        else
        {
            Check(Crosses(port*37-up*17,forward)&&Crosses(port*(-37)-up*17,forward),"outer track");
            Check(!Crosses(up*115,forward),"clear above turret");
        }
        if(!scene.Arena.Snow)
        {
            home.Position=new(1284,-1256,64.03);home.Travel=0;
            home.Manual=false;home.Selected=0;entryEnds=0;pilotTriggers=0;
            Bots.Clear();trails.Clear();
            for(int i=-1;i<=1;i+=2)
            {
                var place=home.Position+forward*494+port*(i*144);
                var b=new Bot{Id=i+4,IsCt=!east,Enemy=true,Health=900,Heading=-Math.PI*.75,
                    Eye=place with{Z=scene.RoadLevel(place)}};
                Bots.Add(b);
            }
            foreach(var servo in home.Servos)servo.Reset(Time);
            int pairs=0;bool live=false;
            void ObserveWeapons()
            {
                var mark=home.Position+forward*216+up*(east?124:32);
                var eye=mark+port*533+forward*256+up*(east?73:102);
                var ray=(mark-eye).Unit;
                var snapshot=Snapshot() with{Drive=default,Hidden=true,PlayerEye=eye,Notice="",ShoulderView=false};
                save(key+"defence",scene.Render(Time,new CameraPose(eye,Math.Atan2(ray.X,ray.Y),Math.Asin(ray.Z)),snapshot));
            }
            for(int i=0;i<111;i++)
            {
                Time+=.025;
                PodTick(home,east,p,.025);
                if(home.Servos[0].Victim>0&&home.Servos[1].Victim>0&&home.Servos[0].Victim!=home.Servos[1].Victim)pairs++;
                if(!live&&trails.Count(t=>Time-t.Time<.107&&(!east||t.Kind==TrailKind.Laser))>=2&&Bots.All(b=>b.Health<900))
                {ObserveWeapons();live=true;}
            }
            Check(pairs>12&&live,"two independently aiming sponsons "+pairs+" / "+string.Join(",",Bots.Select(b=>b.Health))+" / "+trails.Count);
            Check(Bots.All(b=>b.Health<=870),"both ground targets damaged");
            if(east)Check(trails.All(t=>t.Kind==TrailKind.Laser&&t.Start.Z>238),"two high mounted heat rays");
            // The same street, weapons, turret servos and damage as the match.
            // Fixed movement of the two test vehicles makes shots reproducible.
            var start=home.Position;
            rival.Unit=2;rival.Hull=HullCapacity(2);rival.GearSet=default;rival.AirUntil=0;
            rival.Position=start+forward*570;
            rival.Position=rival.Position with{Z=scene.RoadLevel(rival.Position)};
            rival.Course=rival.Azimuth=home.Course-Math.PI;
            foreach(var b in Bots)
            {
                b.Health=680;b.HitUntil=0;
                var place=b.Eye-forward*135;b.Eye=place with{Z=scene.RoadLevel(place)};
            }
            foreach(var servo in home.Servos)servo.Reset(Time+.18);
            home.NextAttack=0;home.Hand=1;home.Burst=-100;home.Travel=0;
            home.Elevation=0;home.Azimuth=home.Course-.27;
            bool fired=false,detonated=false,hitVehicle=false;
            trails.Clear();shells.Clear();bursts.Clear();
            scene.HideInterface=true;
            const double step=.02;
            for(int i=0;i<186;i++)
            {
                double t=i*step;
                Time+=step;
                double travel=Math.Min(t,1.56)*MaxVelocity(big)*.88;
                home.Position=start+forward*(travel-153);
                home.Position=home.Position with{Z=scene.RoadLevel(home.Position)};
                home.Travel=travel;
                var aim=HullAim(rival)+up*4;
                home.Look=aim;home.LookUntil=Time+.5;
                TurnHead(home,step);
                if(!fired&&i>=78&&Aligned(home,aim))
                {
                    var muzzle=Emit(home,east);
                    SendShell(home,muzzle,(aim-muzzle).Unit,true);
                    fired=true;
                }
                PodTick(home,east,p,step);
                double a=Bots[0].Health,beforeSplash=Bots[1].Health;
                TickRounds(p,step);
                bool contact=!detonated&&bursts.Count>0;
                if(contact)
                {
                    Check(bursts[^1].Radius==home.GearSet.Radius(big),"blast size at contact");
                    hitVehicle=rival.Hull<HullCapacity(2);
                    var blast=bursts[^1].Center;
                    report.WriteLine($"Blast {big} {blast} against {rival.Position} hull {rival.Hull}. Feet {Bots[0].Eye} {Bots[1].Eye}.");
                    foreach(var victim in Bots)
                    {
                        V chest=victim.Eye-up*21;
                        var wall=FirstSolid(blast,chest,Side>0?1:-1);
                        report.WriteLine($"    {(chest-blast).Length} {wall.Fraction} {wall.Kind}");
                    }
                    Check(Bots[0].Health<a&&Bots[1].Health<beforeSplash,"collateral damage "+a+"/"+beforeSplash+" now "+Bots[0].Health+"/"+Bots[1].Health);
                    detonated=true;
                }
                if(i==63||i==82||contact)
                {
                    var mark=start+forward*205+up*(east?138:42);
                    double pan=.57-.21*t;
                    var eye=mark+(port*Math.Cos(pan)+forward*Math.Sin(pan))*(east?752:688)+up*(east?72:120);
                    var ray=(mark-eye).Unit;
                    var snapshot=Snapshot() with{Drive=default,Hidden=true,PlayerEye=eye,Notice="",ShoulderView=false};
                    save(key+"salvo-"+i.ToString("000"),scene.Render(Time,new CameraPose(eye,Math.Atan2(ray.X,ray.Y),Math.Asin(ray.Z)),snapshot));
                }
            }
            scene.HideInterface=false;
            Check(fired&&detonated&&hitVehicle,"aim, fire and hit enemy vehicle");
        }
        if(!scene.Arena.Snow)RecoilReview(p,save,report);
        Start();Check(vouchers==0,"new round clears personal orders");
        Visit();Command('B');
        Check(home.Unit==big&&TeamCredits==1700&&home.Power==5&&vouchers==0&&awaitingSeat==home,"explicit HQ purchase");
        for(int i=0;i<4;i++)
        {
            Start();Visit();vouchers=2200;TeamCredits=0;home.Power=0;home.HQ.Metal=0;
            Command('1'+i);
            int model=OrderPass.Index(i,east);
            Command(13);
            Check(home.Unit==model&&vouchers==2200-OrderPass.Price(model)&&awaitingSeat==home&&
                TeamCredits==0&&home.Power==0&&home.HQ.Metal==0,"personal chassis "+model);
        }
    }
}