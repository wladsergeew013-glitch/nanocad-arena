namespace CadDustLab;
public readonly record struct Emplacement(V Eye,bool East,double Ready,double Ends,int Driver,double Heading,int Charge)
{
    public const int Capacity=90,Strength=360;
    internal bool Landed {get;init;}=false;
    public double Turned {get;init;}=-1;
    internal double VacateAt {get;init;}=0;
    internal int Claimant {get;init;}=-1;
    internal double ApproachBy {get;init;}=0;
    public int Hull {get;init;}=Strength;
    public double Fold {get;init;}=0;
    public double Blink {get;init;}=0;
    public double Next {get;init;}=0;
    public bool Active(double now)=>Fold==0&&Ready<=now&&Charge>0&&Hull>0&&(!East||Ends>now);
    public bool Covers(V origin)
    {
        if(East||Driver<0)return false;
        V offset=origin-Eye;
        var flat=new V(offset.X,offset.Y,0);
        return flat.Length>.01&&flat.Unit.Dot(new V(Math.Sin(Heading),Math.Cos(Heading),0))>=.55;
    }
    public double Intersect(V a,V b)
    {
        double top=Driver<0||Covers(a)?15:-37;
        return new ShelterWall(Eye-new V(21,21,64),Eye+new V(21,21,top),0).Fraction(a,b,out _);
    }
}
public readonly record struct SupportCalls(int Run,int Tickets,bool Open,bool Single,bool Seated,int Left,Emplacement[] Pads)
{
    public bool Carried {get;init;}=false;
    public int Strikes {get;init;}=0;
    public int Cruisers {get;init;}=0;
    public int Integrity {get;init;}=0;
    public GunportView? Gunport {get;init;}=null;
    public CallBudget Budget {get;init;}=default;
    public RadarSignal Radar {get;init;}=default;
    public StrikeSelection Strike {get;init;}=default;
    public LaunchSight Optic {get;init;}=default;
    public double Discard {get;init;}=0;
    public int Selection {get;init;}=default;
    public V Pointer {get;init;}=default;
    public string Problem {get;init;}="";
}
public sealed partial record CombatSnapshot { public SupportCalls Calls {get;init;} public V? Projection {get;init;} public bool ClearPad {get;init;} }
public sealed partial class Combat
{
    private int run;
    private RewardStock stock;
    private int tickets=>stock.Mask;
    // Escape lowers an active optic. At the hip it pauses the game,
    // leaving the unspent one-shot weapon in the operator's hands.
    internal bool EscapeHandledBySupport=>holdingBelt||Throwing||IsGuest&&link!.Latest?.Frame.BeltGrenades.Active==true||placingKit||projecting||(singleReady&&sightUp)||WatchingShot||AtGun;
    internal bool InSupport=>projecting||singleReady||WatchingShot||AtGun;
    private V callPointer;
    private int callSlot;
    private string problem="";
    private void SupportPointer(GameInput input)
    {
        double scale=input.PointerScale>0?input.PointerScale:1;
        callPointer=new(Math.Clamp(callPointer.X+input.Dx*scale,-784,784),Math.Clamp(callPointer.Y-input.Dy*scale,-404,404),0);
        if(strike.Slot>0){StrikePointer(input);return;}
        if(input.Aim)callsOpen=false;
        else if(input.Fire&&!mouseHeld)
        {
            latchFire=true;
            int slot=SupportPanel.Hit(callPointer,Side>0);
            if(slot!=0)CallKey('0'+slot);
        }
    }
    private bool callsOpen,singleReady,tubeCarried,projecting,clearPad;
    private void EquipTube()
    {
        ClearSight();noticeUntil=0;spentLauncher=-5;singleReady=true;
        Scoped=false;WeaponHidden=false;reloadEnds=0;
        latchFire=true;Cue(Sound.Order);
    }
    private V projection;
    private void UpdateProjection(CameraPose camera)
    {
        if(!projecting)return;
        // A landing site is expressed as a standing eye. A crouched eye
        // starts below that hull, even on an entirely flat street.
        double height=lastCrouched?30:64;
        double slope=Math.Max(.05,-Math.Tan(camera.Pitch));
        var forward=new V(Math.Sin(camera.Yaw),Math.Cos(camera.Yaw),0);
        V stand=camera.Eye+new V(0,0,64-height);
        double length=Math.Clamp(height/slope,74,266);
        for(int i=0;;i++)
        {
            V target=stand+forward*length;
            if(!scene.TryWalk(target,default,out projection,138)&&!scene.TryGroundAt(target,out projection))
            {
                projection=target;problem=Language.Pick("Нет опоры","No ground");clearPad=false;return;
            }
            double corrected=Math.Clamp((camera.Eye.Z-projection.Z+64)/slope,74,266);
            if(i==2||Math.Abs(corrected-length)<.5)break;
            length=corrected;
        }
        problem=CallProblem(callSlot);
        if(problem.Length==0)problem=callSlot!=2?Airspace(camera.Eye,projection,callSlot==1,Side<0):StationProblem(camera.Eye,projection);
        clearPad=problem.Length==0;
    }
    private string StationProblem(V observer,V spot,Bot? caller=null)
    {
        string L(string a,string b)=>Language.Pick(a,b);
        if(!StationSpace(caller?.IsCt??Side<0))return L("Уже 4 станции","4 active stations");
        if(Strongholds.Reserved(spot,30))return L("Оставьте проход к ядру","Keep the core approach clear");
        if(ExtractorReserved(spot,24))return L("Площадка экстрактора","Extractor site");
        if(postsInPlay.Any(post=>Across(spot,post.Eye)<112))return L("Рядом станция","Station nearby");
        if(PodNearby(spot,CapsuleHull.Turret))return L("Сброс капсулы","Pod landing");
        if(sectors.Any(s=>Across(spot,s.Center)<(s.Hull>0?122:66)))return L("Рядом редут","Outpost nearby");
        if(crates.Any(b=>Across(spot,b.Ground)<66))return L("Рядом ящик","Crate nearby");
        if(caller!=null&&NearCommander(spot)&&Across(lastEye,spot)<44||
           Bots.Any(b=>b!=caller&&(b.Alive||HelpWindow(b)>0)&&SameLevel(spot,false,b.Eye)&&Across(b.Eye,spot)<44)||
           HelpWindow(null)>0&&Across(CarePoint(null),spot)<44)return L("Зона занята","Area occupied");
        for(int i=0;i<2;i++)foreach(var v in (i==0?home:rival).Vehicles)
            if(v.Unit>0&&v.AirUntil<=Time&&Math.Abs(v.Position.Z-spot.Z)<110&&Across(v.Position,spot)<Clearance(v.Unit)+24)
                return L("Рядом техника","Vehicle nearby");
        if(!scene.CanOccupy(spot)||FireTrace(observer,spot-new V(0,0,38))<.999)
            return L("Цель за преградой","Blocked view");
        if(!scene.OpenColumn(spot))return L("Под крышей","Roof overhead");
        return "";
    }
    private void ConfirmPad()
    {
        if(!CanFight||Dead||Driving||MatchComplete){projecting=false;return;}
        if(callSlot is <1 or >4||Side<0&&callSlot>2||callSlot==1&&tubeCarried){projecting=false;return;}
        if(clearPad)
        {
            problem=CallProblem(callSlot);
            if(problem.Length==0)problem=callSlot!=2?Airspace(lastEye,projection,callSlot==1,Side<0):StationProblem(lastEye,projection);
            clearPad=problem.Length==0;
        }
        if(clearPad&&callSlot==2&&!PlaceStation(projection,lastYaw,null))
        {
            problem=Language.Pick("Площадка занята","Pad blocked");clearPad=false;
        }
        if(clearPad&&callSlot!=2&&!PayCall(callSlot))
        {
            problem=Language.Pick("Нет свободного влияния","Insufficient available influence");clearPad=false;
        }
        if(!clearPad)
        {
            Cue(Sound.Locked);
            JournalEvent($"Сброс {callSlot}   /   отказ   /   {projection.X:0} {projection.Y:0}   /   {problem}");
            return;
        }
        if(callSlot==1)
        {
            SendTube(projection,Side<0,0,lastYaw);
            Show("Капсула в пути","Pod inbound");
            noticeUntil=Math.Min(noticeUntil,Time+FallTime);
        }
        else if(callSlot>=3)SendCrate(projection,callSlot==3,0);
        else JournalEvent((Side<0?"Вы   /   Автотурель":"Вы   /   Станция")+$"   /   {projection.X:0} {projection.Y:0}");
        projecting=false;Cue(Sound.Order);
    }
    private Emplacement? chair;
    private double spentLauncher=-5;
    private readonly List<Emplacement> postsInPlay=new(8);
    private void EndRun()
    {
        if(chair is {} held)
        {
            int idx=postsInPlay.IndexOf(held);
            if(idx>=0)postsInPlay[idx]=held with{Driver=-1};
        }
        EndChain();ClearSight();strike=default;spentLauncher=-5;run=0;stock=default;projecting=singleReady=tubeCarried=callsOpen=false;chair=null;mannedPort=-1;
    }
    private void ResetCalls(){EndRun();ResetMerit();postsInPlay.Clear();attacks.Clear();departing.Clear();deckRounds.Clear();gunRounds=0;cruiser=null;cruiserCaller=null;}
    private bool DroppingTube=>Time>=spentLauncher&&Time-spentLauncher<.38;
    private SupportCalls CallView()=>new(run,tickets,callsOpen,singleReady||WatchingShot||DroppingTube,AtGun,chair?.Charge??0,postsInPlay.ToArray())
    {Carried=tubeCarried,Strikes=stock.Strikes,Cruisers=stock.Cruisers,Budget=callsOpen||projecting||singleReady?BudgetView():default,Radar=Progression?Radar(Side<0):default,
        Strike=strike,Optic=ScopeView(),Discard=DroppingTube?Math.Max(.0001,(Time-spentLauncher)/.38):0,Gunport=PortView(),
        Integrity=mannedPort>=0?endurance[Sector.Count+mannedPort]:chair?.Hull??0,Selection=projecting?callSlot:0,Pointer=callPointer,Problem=projecting?problem:""};
    private bool PlaceStation(V eye,double yaw,Bot? driver)
    {
        if(!scene.TryWalk(eye,new(),out var spot,64)||Math.Abs(spot.Z-eye.Z)>5||
            StationProblem(driver?.Eye??lastEye,spot,driver).Length!=0)return false;
        if(!PayCall(2,driver))return false;
        bool auto=driver?.IsCt??Side<0;
        postsInPlay.Add(new(spot,auto,Time+1.6,auto?Time+51.6:0,-1,yaw,Emplacement.Capacity)
            {Claimant=auto?-1:driver?.Id??-1,ApproachBy=Time+2.35});
        return true;
    }
    private void StationTick()
    {
        for(int i=postsInPlay.Count-1;i>=0;i--)
        {
            var p=postsInPlay[i];
            if(p.Fold>0)
            {
                if(Time>=p.Fold+1.2)postsInPlay.RemoveAt(i);
                continue;
            }
            if(p.Charge<=0||p.East&&Time>=p.Ends){Retire(i);continue;}
            if(!p.Landed&&Time>=p.Ready)
            {
                if(Time-p.Ready<.24)WorldSound(Sound.Plant,p.Eye);
                p=postsInPlay[i]=p with{Landed=true};
            }
            if(p.Claimant>0)
            {
                var operatorBot=Bots.Find(b=>b.Id==p.Claimant);
                if(operatorBot==null||!CanMan(operatorBot,p)||Time>p.ApproachBy)
                {
                    if(operatorBot is {Alive:true})AbandonSeat(operatorBot);
                    p=postsInPlay[i]=p with{Claimant=-1};
                }
                else if(p.Active(Time)&&TryMount(operatorBot,p))
                    p=postsInPlay[i]=p with{Driver=operatorBot.Id,Claimant=-1,VacateAt=Time+7};
            }
            if(p.Driver==0&&chair!=null)chair=postsInPlay[i]=p with{Heading=lastYaw};
            if(p.Driver>0&&!Bots.Any(b=>b.Id==p.Driver&&b.Alive&&b.IsCt==p.East&&!b.Pilot&&(b.Eye-p.Eye).Length<60))
                postsInPlay[i]=p with{Driver=-1};
        }
    }
    private bool AccessStation(Player player,bool tap)
    {
        if(Infiltrator)return false;
        for(int i=0;i<postsInPlay.Count;i++)
        {
            var p=postsInPlay[i];
            if(p.Fold>0||p.East||Side<0||p.Driver!=-1||(lastEye-p.Eye).Length>85||scene.Trace(lastEye,p.Eye)<.999)continue;
            if(p.Claimant>0||!SpaceFor(null,p.Eye,true))
            {hint=Language.Pick("Место стрелка занято","Operator position occupied");return true;}
            if(Time<p.Ready){hint=Language.Pick("СБРОС   /   ","INBOUND   /   ")+Math.Ceiling(p.Ready-Time);return true;}
            hint=Language.Pick("E   ЗАНЯТЬ ТУРЕЛЬ","E   MAN STATION")+$"   /   {p.Hull} HP    ·    {p.Charge}";
            if(tap)
            {
                if(!scene.CanOccupy(p.Eye))return true;
                player.Place(scene,p.Eye,lastYaw);lastEye=player.Eye;
                postsInPlay[i]=p with{Driver=0,Heading=lastYaw};
                chair=postsInPlay[i];hint="";Scoped=WeaponHidden=false;reloadEnds=0;Cue(Sound.Seat);
            }
            return true;
        }
        return false;
    }
    private bool CallKey(int key)
    {
        if(callsOpen&&strike.Slot>0)return StrikeKey(key);
        if(Infiltrator||!Progression||Dead||Driving||MatchComplete)return false;
        if(projecting)
        {
            if(key is 27 or 'Q' or '0')projecting=false;
            return true;
        }
        if(mannedPort>=0)
        {
            if(key=='E'||key==27)LeaveGunport();
            return true;
        }
        if(chair is {} mount)
        {
            if(key=='E'||key==27)
            {
                int i=postsInPlay.IndexOf(mount);if(i>=0)postsInPlay[i]=mount with{Driver=-1};
                chair=null;Cue(Sound.Order);
            }
            return true;
        }
        if(WatchingShot)
        {
            LowerTube();
            if(key is 'Q' or 27)return true;
        }
        if(singleReady&&key==27)
        {
            if(sightUp)Cue(Sound.Snap);
            sightUp=false;focus=null;focusCruiser=0;focusTime=0;
            return true;
        }
        if(singleReady&&key=='Q')
        {
            singleReady=false;ClearSight();
            Show(Side>0?"Ледокол   ·   Вернуть X":"RIFT   ·   Вернуть X",Side>0?"Icebreaker   ·   Equip X":"RIFT   ·   Equip X");
            return true;
        }
        if(key==WeaponRing.Tube&&RingAvailable)
        {
            // The contextual grenade action shown on a supply case takes
            // priority over the shortcut. The wheel still selects the tube.
            int box=NearbyBox();
            if(!singleReady&&box>=0&&OffersGrenade(crates[box]))return false;
            SwitchHand(key);
            return true;
        }
        if(singleReady&&key is '1' or '2' or '3' or '4' or '0'){SwitchHand(key);return true;}
        if(singleReady&&key is KeyActions.NextWeapon or KeyActions.PreviousWeapon)
        {
            var next=WeaponRing.Key(MoveRing(key==KeyActions.NextWeapon?1:-1));
            if(next>=0)SwitchHand(next);
            return true;
        }
        if(singleReady)return true;
        if(key=='Q'&&(!MenuOpen||callsOpen)){callsOpen=!callsOpen;callPointer=default;Scoped=false;return true;}
        if(!callsOpen)return false;
        if(key==27||key=='0'){callsOpen=false;return true;}
        if(!CanFight||key<'1'||key>'7'||Side<0&&key is '3' or '4')return true;
        callSlot=key-'0';
        if(callSlot>=5)
        {
            if(callSlot==7&&cruiser!=null){BeginCruiserOrder();return true;}
            int award=callSlot==7?CallRules.CruiserPass:CallRules.StrikePass;
            if((tickets&award)==0){Cue(Sound.Locked);return true;}
            var zoom=new TacticalView(2,0,0).CenterAt(lastEye);
            callPointer=StrikeSelection.FromChart(zoom.Plot(lastEye));
            strike=new(callSlot,zoom,null,null,null,"");
            AimStrike();Cue(Sound.Panel);return true;
        }
        if(callSlot==1&&tubeCarried){callsOpen=false;EquipTube();return true;}
        if(CallProblem(callSlot).Length!=0){Cue(Sound.Locked);return true;}
        callsOpen=false;Scoped=false;projecting=true;
        return true;
    }
    private bool SupportFire(CameraPose camera)
    {
        if(!singleReady&&chair==null)return false;
        V a=camera.Eye,dir=SightAxis(camera.Yaw,camera.Pitch);
        if(singleReady){ShootTube(a,dir);return true;}
        V end=a+dir*2250;double hit=scene.Trace(a,end);Bot? target=null;
        foreach(var b in Bots)
        {
            if(!b.Alive||!b.Enemy||b.Pilot)continue;
            double t=HitBox(a,end,b.Eye);
            if(t<hit){target=b;hit=t;}
        }
        Base? vehicle=FirstHull(a,end,ref hit);
        if(vehicle!=null)target=null;
        int station=TraceStation(a,end,ref hit);
        V point=a+dir*(hit*2250);
        if(trails.Count>=24)trails.RemoveAt(0);
        var muzzle=a+dir*26+new V(Math.Cos(camera.Yaw),-Math.Sin(camera.Yaw),0)*((chair!.Value.Charge&1)==0?6:-6)-new V(0,0,7);
        EmplacedTrace(muzzle,point,false,true);
        nextShot=Time+.115;Shots++;lastShot=Time;
        if(chair is {} seat)
        {
            int i=postsInPlay.IndexOf(seat);
            if(i>=0)SpendPulse(i,camera.Yaw);
        }
        if(station>=0)HitStation(station,36,true);
        else if(vehicle!=null&&!Allied(vehicle)){Hits++;HitUnit(vehicle,12,true);}
        else if(target!=null){Hits++;Damage(target,36,true,point,item:"STATION");}
        else AddImpact(new(point,Time,false){Spark=true});
        return true;
    }
    private bool BotCall(Bot b,Player player)
    {
        if(b.Id==builder||b.Pilot||b==seat)return false;
        int n=-1;
        for(int i=0;i<postsInPlay.Count;i++)
        {
            var pad=postsInPlay[i];
            if(pad.Claimant==b.Id)return true;
            if(pad.Driver==b.Id){n=i;break;}
        }
        if(!b.Enemy&&b.Priority.HasValue)
        {
            if(n>=0){postsInPlay[n]=postsInPlay[n] with{Driver=-1};AbandonSeat(b);}
            return false;
        }
        // Never order a second emplacement or launch from the operator seat.
        if(n<0)
        {
            if((b.Rewards&(CallRules.StrikePass|CallRules.CruiserPass))!=0&&Time>=b.NextStrikeAt&&BotStrike(b,player))return true;
            if(Time>=b.NextCallAt&&b.Project==null&&b.Tasks.Count==0)
            {
                b.NextCallAt=Time+1.1;
                var team=BaseFor(b.IsCt);
                if(cruiser!=null&&CounterCruiser(b,player))return true;
                // Use the observer's acquired target. Do not spend influence on
                // parked chassis or replace a counter already carried by this unit.
                if(b.TargetId< -1&&b.WeaponId!="knife"&&Time>=b.NextShot&&(b.HasTube||StaffCanOrder(team,1))&&
                    TrackedVehicle(b) is {} enemy)
                {
                    var target=HullAim(enemy);
                    double range=(target-b.Eye).Length;
                    if(range is >145 and <920&&!CanEngage(b,enemy,range)&&InSight(enemy,b.Eye,b.IsCt?-1:1))
                    {
                        if(!b.HasTube)return RequestTube(b);
                        b.HasTube=false;
                        JournalEvent($"#{b.Id}   /   "+(b.IsCt?"RIFT":"Ледокол"));
                        LaunchRound(b,b.Eye,(target-b.Eye).Unit,enemy,WeaponMesh.Icebreaker,WeaponMesh.Icebreaker.Damage);
                        b.NextShot=Time+.7;return true;
                    }
                }
                if(StaffCanOrder(team,2)&&StationSpace(b.IsCt)&&sectors.Any(s=>s.Contains(b.Eye)&&s.Attacked(b.IsCt?-1:1))&&
                    PlaceStation(b.Eye,b.Heading,b))
                {
                    JournalEvent($"#{b.Id}   /   "+(b.IsCt?"Автотурель":"Станция"));
                    if(!b.IsCt)return true;
                }
            }
        }
        if(n<0&&Time>=b.StationRetry&&!b.IsCt&&(b.Project==null||b.Role==3&&b.Project.Directed==false)&&b.Tasks.Count==0&&Time>=b.NextShot)
            for(int j=0;j<postsInPlay.Count;j++)
            {
                var ready=postsInPlay[j];
                if(ready.East||!ready.Active(Time)||ready.Driver!=-1||ready.Claimant>0||(ready.Eye-b.Eye).Length>68||
                   scene.Trace(b.Eye,ready.Eye)<.999||Side>0&&!Dead&&(lastEye-ready.Eye).Length<120)continue;
                n=j;break;
            }
        if(n<0)return false;
        var post=postsInPlay[n];
        bool guest=post.Driver==-1;
        if(Time<post.Ready||Time<b.NextShot)return !guest;
        bool human=!Dead&&b.Enemy&&!Driving;
        Bot? victim=null;
        double best=670;
        V aim=default;
        void Consider(V p,Bot? unit)
        {
            double dist=(p-b.Eye).Length;
            if(dist>=best||FireTrace(b.Eye,p)<.999)return;
            aim=p;victim=unit;best=dist;
        }
        if(human&&SpotPlayer(b.Eye))Consider(player.Eye,null);
        foreach(var other in Bots)if(other.IsCt!=b.IsCt&&other.Alive&&!other.Pilot&&SpotBot(other,b.Eye))Consider(other.Eye,other);
        if(best>=670)
        {
            if(guest)return false;
            if(Time>Math.Max(post.Ready+7,post.VacateAt)){postsInPlay[n]=post with{Driver=-1};AbandonSeat(b);return false;}
            return true;
        }
        if(guest)
        {
            if(!CanMan(b,post)||!SpaceFor(b,post.Eye,true)){AbandonSeat(b);return false;}
            postsInPlay[n]=post with{Claimant=b.Id,ApproachBy=Time+.55};
            return true;
        }
        b.Heading=Math.Atan2(aim.X-b.Eye.X,aim.Y-b.Eye.Y);b.NextShot=Time+.25;
        SpendPulse(n,b.Heading);
        EmplacedTrace(b.Eye+(aim-b.Eye).Unit*26,aim,false);
        if(victim!=null)Damage(victim,17,false,aim,b,"STATION");
        else HurtPlayer(17,player,b.Eye);
        if(victim==null?Dead:!victim.Alive)
        {
            if(victim==null){Earn(b);Record(b.Id,0,b.IsCt,"STATION");}
            b.Kills++;PayBot(b,280);
        }
        return true;
    }
}
