namespace CadDustLab;
public readonly record struct Emplacement(V Eye,bool East,double Ready,double Ends,int Driver,double Heading,int Charge);
public readonly record struct SupportCalls(int Run,int Tickets,bool Open,bool Single,bool Seated,int Left,Emplacement[] Pads);
public sealed partial record CombatSnapshot { public SupportCalls Calls {get;init;} public V? Projection {get;init;} public bool ClearPad {get;init;} }
public sealed partial class Combat
{
    private int run,tickets;
    private bool callsOpen,singleReady,projecting,clearPad;
    private V projection;
    private void UpdateProjection(CameraPose camera)
    {
        if(!projecting)return;
        var forward=new V(Math.Sin(camera.Yaw),Math.Cos(camera.Yaw),0);
        V delta=forward*Math.Clamp(63/Math.Max(.05,-Math.Tan(camera.Pitch)),74,266);
        clearPad=scene.TryWalk(camera.Eye,delta,out projection,138)&&scene.Trace(camera.Eye,projection)>.999&&
            postsInPlay.Count<8&&!postsInPlay.Any(p=>(projection-p.Eye).Length<90)&&
            scene.Trace(projection,projection with{Z=352})>.999&&!Bots.Any(b=>b.Alive&&(b.Eye-projection).Length<44);
    }
    private void ConfirmPad()
    {
        if(!clearPad||!PlaceStation(projection,lastYaw,null))
        {Show("Площадка занята","Pad blocked");return;}
        projecting=false;tickets&=~2;Cue(Sound.Order);JournalEvent("Вы   /   Станция");
    }
    private Emplacement? chair;
    private readonly List<Emplacement> postsInPlay=new(8);
    private void EndRun()
    {
        if(chair is {} held)
        {
            int idx=postsInPlay.IndexOf(held);
            if(idx>=0)postsInPlay[idx]=held with{Driver=-1};
        }
        run=tickets=0;projecting=singleReady=callsOpen=false;chair=null;
    }
    private void ResetCalls(){EndRun();postsInPlay.Clear();}
    private SupportCalls CallView()=>new(run,tickets,callsOpen,singleReady,chair.HasValue,chair?.Charge??0,postsInPlay.ToArray());
    internal void Earn(Bot? actor)
    {
        if(!Progression)return;
        int n=actor==null?++run:++actor.Streak;
        int prize=n==3?1:n==5?2:0;
        if(prize==0)return;
        JournalEvent($"#{actor?.Id??0}   Серия {n}   /   "+(prize==1?"Ледокол":"Станция"));
        if(actor!=null){actor.Rewards|=prize;return;}
        tickets|=prize;
        Show(n==3?"Серия 3   /   Q  1   Ледокол":"Серия 5   /   Q  2   Станция",
             n==3?"Streak 3   /   Q  1   Icebreaker":"Streak 5   /   Q  2   Station");
        Cue(Sound.Order);
    }
    private bool PlaceStation(V eye,double yaw,Bot? driver)
    {
        if(postsInPlay.Count>=8||postsInPlay.Any(p=>(eye-p.Eye).Length<90)||
            !scene.TryWalk(eye,new(),out var spot,64)||Math.Abs(spot.Z-eye.Z)>5||
            scene.Trace(spot,spot with{Z=352})<.999)return false;
        postsInPlay.Add(new(spot,driver?.IsCt??Side<0,Time+1.6,Time+51.6,driver?.Id??-1,yaw,90));
        return true;
    }
    private void StationTick()
    {
        for(int i=postsInPlay.Count-1;i>=0;i--)
        {
            var p=postsInPlay[i];
            if(p.Ends<=Time||p.Charge<=0)
            {
                if(p.Driver==0)chair=null;
                postsInPlay.RemoveAt(i);continue;
            }
            if(p.Driver>0&&!Bots.Any(b=>b.Id==p.Driver&&b.Alive&&b.IsCt==p.East&&!b.Pilot&&(b.Eye-p.Eye).Length<60))
                postsInPlay[i]=p with{Driver=-1};
        }
    }
    private bool AccessStation(bool tap)
    {
        if(Infiltrator)return false;
        for(int i=0;i<postsInPlay.Count;i++)
        {
            var p=postsInPlay[i];
            if(p.Driver!=-1||p.East!=(Side<0)||(lastEye-p.Eye).Length>85||scene.Trace(lastEye,p.Eye)<.999)continue;
            if(Time<p.Ready){hint=Language.Pick("СБРОС   /   ","INBOUND   /   ")+Math.Ceiling(p.Ready-Time);return true;}
            hint=Language.Pick("E   ЗАНЯТЬ ТУРЕЛЬ","E   MAN STATION");
            if(tap)
            {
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
        if(singleReady&&key is 'G' or 'Q' or 27)
        {
            singleReady=false;tickets|=1;return true;
        }
        if(singleReady)return true;
        if(key=='Q'&&(!MenuOpen||callsOpen)){callsOpen=!callsOpen;Scoped=false;return true;}
        if(!callsOpen)return false;
        if(key==27||key=='0'){callsOpen=false;return true;}
        if(!CanFight||key is not ('1' or '2'))return true;
        int cost=key-'0';
        if((tickets&cost)==0)return true;
        if(cost==1)
        {
            if(suit!=2){callsOpen=false;Show("Нужен тяжёлый костюм   B / 8 / 3","Heavy suit required   B / 8 / 3");return true;}
            singleReady=true;WeaponHidden=false;reloadEnds=0;
        }
        else
        {
            projecting=true;callsOpen=false;Scoped=false;return true;
        }
        JournalEvent(cost==1?"Вы   /   Ледокол":"Вы   /   Станция");
        tickets&=~cost;callsOpen=false;Cue(Sound.Order);return true;
    }
    private bool SupportFire(CameraPose camera)
    {
        bool solo=singleReady;
        if(!solo&&chair==null)return false;
        V a=camera.Eye,dir=new(Math.Sin(camera.Yaw)*Math.Cos(camera.Pitch),Math.Cos(camera.Yaw)*Math.Cos(camera.Pitch),Math.Sin(camera.Pitch));
        V end=a+dir*2250;double hit=scene.Trace(a,end);Bot? target=null;
        if(!solo)foreach(var b in Bots)
        {
            if(!b.Alive||!b.Enemy||b.Pilot)continue;
            double t=HitBox(a,end,b.Eye);
            if(t<hit){target=b;hit=t;}
        }
        bool vehicle=false;
        if(rival.Unit!=0&&rival.AirUntil<=Time)
        {
            var center=UnitCenter(rival);
            double f=(center-a).Dot(dir)/2250;
            if(f>0&&f<hit&&(a+dir*(f*2250)-center).Length<(rival.Unit is 2 or 4?68:47))
            {vehicle=true;target=null;hit=f;}
        }
        V point=a+dir*(hit*2250);
        if(trails.Count>=24)trails.RemoveAt(0);
        trails.Add(new(a+dir*26-new V(0,0,7),point,Time,solo?0xFFAE48:0x5EFFE5){Size=solo?8:3});
        nextShot=Time+(solo?.65:.115);Shots++;lastShot=Time;
        Cue(solo?Sound.Pulse:Sound.Heavy);
        if(solo)singleReady=false;
        else if(chair is {} seat)
        {
            int i=postsInPlay.IndexOf(seat);
            if(i>=0){postsInPlay[i]=seat with{Charge=seat.Charge-1,Heading=camera.Yaw};chair=postsInPlay[i];}
        }
        if(vehicle){Hits++;HitUnit(rival,solo?270:12,true);}
        else if(target!=null){Hits++;Damage(target,36,true,point,item:"STATION");}
        else AddImpact(new(point,Time,false){Spark=true});
        return true;
    }
    private bool BotCall(Bot b,Player player)
    {
        if(b.Id==builder||b.Pilot||b==seat)return false;
        var enemy=BaseFor(!b.IsCt);
        if((b.Rewards&1)!=0&&BotArmor(b)!=Plating.Heavy&&Math.Max(b.Rank,BaseFor(b.IsCt).Gear)>=2)
        {
            b.WeaponId="m249";Restock(b);
        }
        if((b.Rewards&1)!=0&&BotArmor(b)==Plating.Heavy&&enemy.Unit!=0&&enemy.AirUntil<=Time)
        {
            var target=UnitCenter(enemy);
            if((target-b.Eye).Length<920&&scene.Trace(b.Eye,target)>.999)
            {
                JournalEvent($"#{b.Id}   /   Ледокол");
                b.Rewards&=~1;if(trails.Count>=24)trails.RemoveAt(0);trails.Add(new(b.Eye,target,Time,0xFFC455){Size=8});HitUnit(enemy,270,false);b.NextShot=Time+.7;return true;
            }
        }
        if(!b.Enemy&&b.Priority.HasValue)
        {
            int occupied=postsInPlay.FindIndex(x=>x.Driver==b.Id);
            if(occupied>=0)postsInPlay[occupied]=postsInPlay[occupied] with{Driver=-1};
            return false;
        }
        if((b.Rewards&2)!=0&&sectors.Any(s=>s.Contains(b.Eye))&&PlaceStation(b.Eye,b.Heading,b))
        {b.Rewards&=~2;JournalEvent($"#{b.Id}   /   Станция");}
        int n=postsInPlay.FindIndex(x=>x.Driver==b.Id);
        if(n<0)return false;
        var post=postsInPlay[n];
        if(Time<post.Ready||Time<b.NextShot)return true;
        bool human=!Dead&&b.Enemy&&!Driving;
        Bot? victim=null;
        double best=670;
        V aim=default;
        void Consider(V p,Bot? unit)
        {
            double dist=(p-b.Eye).Length;
            if(dist>=best||scene.Trace(b.Eye,p)<.999)return;
            aim=p;victim=unit;best=dist;
        }
        if(human&&SpotPlayer(b.Eye))Consider(player.Eye,null);
        foreach(var other in Bots)if(other.IsCt!=b.IsCt&&other.Alive&&!other.Pilot&&SpotBot(other,b.Eye))Consider(other.Eye,other);
        if(best>=670)
        {
            if(Time-post.Ready>7){postsInPlay[n]=post with{Driver=-1};return false;}
            return true;
        }
        b.Heading=Math.Atan2(aim.X-b.Eye.X,aim.Y-b.Eye.Y);b.NextShot=Time+.25;
        postsInPlay[n]=post with{Charge=post.Charge-1,Heading=b.Heading};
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
