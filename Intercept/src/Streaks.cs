namespace CadDustLab;
public readonly record struct Emplacement(V Eye,bool East,double Ready,double Ends,int Driver,double Heading,int Charge)
{
    public const int Capacity=90,Strength=360;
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
    public int Integrity {get;init;}=0;
    public LaunchSight Optic {get;init;}=default;
    public double Discard {get;init;}=0;
    public int Selection {get;init;}=default;
    public V Pointer {get;init;}=default;
    public string Problem {get;init;}="";
}
public sealed partial record CombatSnapshot { public SupportCalls Calls {get;init;} public V? Projection {get;init;} public bool ClearPad {get;init;} }
public sealed partial class Combat
{
    private int run,tickets;
    internal bool InSupport=>projecting||singleReady||WatchingShot||chair!=null;
    private V callPointer;
    private int callSlot;
    private string problem="";
    private void SupportPointer(GameInput input)
    {
        double scale=input.PointerScale>0?input.PointerScale:1;
        callPointer=new(Math.Clamp(callPointer.X+input.Dx*scale,-540,540),Math.Clamp(callPointer.Y-input.Dy*scale,-315,315),0);
        if(input.Aim)callsOpen=false;
        else if(input.Fire&&!mouseHeld)
        {
            latchFire=true;
            int slot=CallHud.Hit(callPointer,Side>0);
            if(slot!=0)CallKey('0'+slot);
        }
    }
    private bool callsOpen,singleReady,projecting,clearPad;
    private V projection;
    private void UpdateProjection(CameraPose camera)
    {
        if(!projecting)return;
        var forward=new V(Math.Sin(camera.Yaw),Math.Cos(camera.Yaw),0);
        V delta=forward*Math.Clamp(63/Math.Max(.05,-Math.Tan(camera.Pitch)),74,266);
        var candidate=camera.Eye+delta;
        bool walked=scene.TryWalk(camera.Eye,delta,out projection,138);
        if(!walked)projection=candidate;
        problem="";
        if(callSlot>=3)
        {
            problem=walked?Airspace(camera.Eye,projection):Language.Pick("Нет опоры","No ground");
            clearPad=problem.Length==0;
            return;
        }
        if(!StationSpace(Side<0))problem=Language.Pick("Уже 4 станции","4 active stations");
        clearPad=walked&&scene.Trace(camera.Eye,projection)>.999&&
            !crates.Any(b=>Across(projection,b.Ground)<66)&&StationSpace(Side<0)&&StationClear(projection)&&
            scene.Trace(projection,projection with{Z=352})>.999&&!Bots.Any(b=>b.Alive&&(b.Eye-projection).Length<44);
    }
    private void ConfirmPad()
    {
        if(!CanFight||Dead||Driving||MatchComplete){projecting=false;return;}
        if(callSlot>=3)
        {
            int flag=1<<(callSlot-1);
            if(!clearPad||Side<0||(tickets&flag)==0||Airspace(lastEye,projection).Length!=0)return;
            SendCrate(projection,callSlot==3,0);
            projecting=false;tickets&=~flag;Cue(Sound.Order);return;
        }
        if(!clearPad||!PlaceStation(projection,lastYaw,null))
        {Show("Площадка занята","Pad blocked");return;}
        projecting=false;tickets&=~2;Cue(Sound.Order);JournalEvent(Side<0?"Вы   /   Автотурель":"Вы   /   Станция");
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
        ClearSight();spentLauncher=-5;run=tickets=0;projecting=singleReady=callsOpen=false;chair=null;
    }
    private void ResetCalls(){EndRun();postsInPlay.Clear();}
    private bool DroppingTube=>Time>=spentLauncher&&Time-spentLauncher<.38;
    private SupportCalls CallView()=>new(run,tickets,callsOpen,singleReady||WatchingShot||DroppingTube,chair.HasValue,chair?.Charge??0,postsInPlay.ToArray())
    {Optic=ScopeView(),Discard=DroppingTube?Math.Max(.0001,(Time-spentLauncher)/.38):0,Integrity=chair?.Hull??0,Selection=projecting?callSlot:0,Pointer=callPointer,Problem=projecting?problem:""};
    internal void Earn(Bot? actor)
    {
        if(!Progression)return;
        int n=actor==null?++run:++actor.Streak;
        bool dominion=actor==null?Side>0:!actor.IsCt;
        int prize=n switch{2 when dominion=>4,3=>1,4 when dominion=>8,5=>2,_=>0};
        if(prize==0)return;
        JournalEvent($"#{actor?.Id??0}   Серия {n}   /   "+(prize switch{1=>dominion?"Ледокол":"RIFT",2=>dominion?"Станция":"Автотурель",4=>"Аптечка",_=>"Боезапас"}));
        if(actor!=null){actor.Rewards|=prize;return;}
        tickets|=prize;
        if(n==2)Show("Серия 2   /   Q  3   Аптечка","Streak 2   /   Q  3   Medkit");
        else if(n==4)Show("Серия 4   /   Q  4   Боезапас","Streak 4   /   Q  4   Ammo");
        else Show(n==3?"Серия 3   /   Q  1   "+(dominion?"Ледокол":"RIFT"):dominion?"Серия 5   /   Q  2   Станция":"Серия 5   /   Q  2   Автотурель",
             n==3?"Streak 3   /   Q  1   "+(dominion?"Icebreaker":"RIFT"):dominion?"Streak 5   /   Q  2   Station":"Streak 5   /   Q  2   Sentry");
        Cue(Sound.Order);
    }
    private bool StationClear(V spot)=>
        !postsInPlay.Any(p=>Across(spot,p.Eye)<112)&&
        !sectors.Any(s=>s.Hull>0&&Across(spot,s.Center)<122);
    private bool PlaceStation(V eye,double yaw,Bot? driver)
    {
        if(!StationSpace(driver?.IsCt??Side<0)||crates.Any(b=>Across(eye,b.Ground)<66)||!StationClear(eye)||
            !scene.TryWalk(eye,new(),out var spot,64)||Math.Abs(spot.Z-eye.Z)>5||
            scene.Trace(spot,spot with{Z=352})<.999)return false;
        bool auto=driver?.IsCt??Side<0;
        postsInPlay.Add(new(spot,auto,Time+1.6,auto?Time+51.6:0,auto?-1:driver?.Id??-1,yaw,Emplacement.Capacity));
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
            if(Time<p.Ready){hint=Language.Pick("СБРОС   /   ","INBOUND   /   ")+Math.Ceiling(p.Ready-Time);return true;}
            hint=Language.Pick("E   ЗАНЯТЬ ТУРЕЛЬ","E   MAN STATION")+$"   /   {p.Hull} HP    ·    {p.Charge}";
            if(tap)
            {
                if(!scene.CanOccupy(p.Eye))return true;
                player.Place(scene,p.Eye,lastYaw);lastEye=player.Eye;
                postsInPlay[i]=p with{Driver=0,Heading=lastYaw};
                chair=postsInPlay[i];hint="";Scoped=WeaponHidden=false;reloadEnds=0;Cue(Sound.Order);
            }
            return true;
        }
        return false;
    }
    private bool CallKey(int key)
    {
        if(Infiltrator||!Progression||Dead||Driving||MatchComplete)return false;
        if(projecting)
        {
            if(key is 27 or 'Q' or '0')projecting=false;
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
        if(singleReady&&key is 'G' or 'Q' or 27)
        {
            singleReady=false;ClearSight();tickets|=1;return true;
        }
        if(singleReady)return true;
        if(key=='Q'&&(!MenuOpen||callsOpen)){callsOpen=!callsOpen;callPointer=default;Scoped=false;return true;}
        if(!callsOpen)return false;
        if(key==27||key=='0'){callsOpen=false;return true;}
        if(!CanFight||key<'1'||key>(Side>0?'4':'2'))return true;
        callSlot=key-'0';
        int cost=1<<(callSlot-1);
        if((tickets&cost)==0)return true;
        if(cost==1)
        {
            if(suit!=2){callsOpen=false;Show("Нужен тяжёлый костюм   B / 8 / 3","Heavy suit required   B / 8 / 3");return true;}
            ClearSight();spentLauncher=-5;singleReady=true;Scoped=false;WeaponHidden=false;reloadEnds=0;
        }
        else
        {
            projecting=true;callsOpen=false;Scoped=false;return true;
        }
        JournalEvent("Вы   /   "+(Side>0?"Ледокол":"RIFT"));
        tickets&=~cost;callsOpen=false;Cue(Sound.Order);return true;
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
        trails.Add(new(muzzle,point,Time,0x5EFFE5){Size=3});
        nextShot=Time+.115;Shots++;lastShot=Time;
        Cue(Sound.Heavy);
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
        // A streak cannot silently convert a medic or a rifleman into heavy infantry.
        if((b.Rewards&1)!=0&&Time>=b.NextShot&&BotArmor(b)==Plating.Heavy&&NearestVehicle(BaseFor(!b.IsCt),b.Eye,920) is {} enemy)
        {
            var target=UnitCenter(enemy);
            if((target-b.Eye).Length<920&&InSight(enemy,b.Eye,b.IsCt?-1:1))
            {
                JournalEvent($"#{b.Id}   /   "+(b.IsCt?"RIFT":"Ледокол"));
                b.Rewards&=~1;
                LaunchRound(b,b.Eye,(target-b.Eye).Unit,enemy,WeaponMesh.Icebreaker,WeaponMesh.Icebreaker.Damage);
                b.NextShot=Time+.7;return true;
            }
        }
        if(!b.Enemy&&b.Priority.HasValue)
        {
            int occupied=postsInPlay.FindIndex(x=>x.Driver==b.Id);
            if(occupied>=0)postsInPlay[occupied]=postsInPlay[occupied] with{Driver=-1};
            return false;
        }
        if((b.Rewards&2)!=0&&StationSpace(b.IsCt)&&sectors.Any(s=>s.Contains(b.Eye))&&PlaceStation(b.Eye,b.Heading,b))
        {b.Rewards&=~2;JournalEvent($"#{b.Id}   /   "+(b.IsCt?"Автотурель":"Станция"));}
        int n=postsInPlay.FindIndex(x=>x.Driver==b.Id);
        if(n<0&&!b.IsCt&&(b.Project==null||b.Role==3&&b.Project.Directed==false)&&b.Tasks.Count==0&&Time>=b.NextShot)
            for(int j=0;j<postsInPlay.Count;j++)
            {
                var ready=postsInPlay[j];
                if(ready.East||!ready.Active(Time)||ready.Driver!=-1||(ready.Eye-b.Eye).Length>54||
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
            if(Time-post.Ready>7){postsInPlay[n]=post with{Driver=-1};return false;}
            return true;
        }
        if(guest)
        {
            if(!scene.CanOccupy(post.Eye)||BodyBlocked(b,post.Eye))return false;
            if(b.Project is {Directed:false})StopWork(b,"защита позиции");
            b.Eye=post.Eye;postsInPlay[n]=post with{Driver=b.Id};
        }
        b.Heading=Math.Atan2(aim.X-b.Eye.X,aim.Y-b.Eye.Y);b.NextShot=Time+.25;
        SpendPulse(n,b.Heading);
        TraceLight(b.Eye,aim,0xFFE080,true);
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
