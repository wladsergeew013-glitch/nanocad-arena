namespace CadDustLab;
public readonly record struct DropPod(int Id,V Position,double Arrival,bool Guarded)
{
    public const double Duration=3;
    // The pilot view and the exterior mesh use the same braking curve.
    public double Remaining(double time)=>Math.Clamp((Arrival-time)/Duration,0,1);
    public double Height(double time)
    {
        double u=Remaining(time);
        return (354-Position.Z)*u*u*(3-2*u);
    }
    public CameraPose Inside(double time)
    {
        double u=Remaining(time);
        double tilt=Math.Clamp((1-u-.52)/.48,0,1);
        tilt=tilt*tilt*(3-2*tilt);
        return new(Position+new V(0,0,Height(time)),Math.PI/2,-1.57+1.50*tilt);
    }
}
public readonly record struct Outpost(V Position,int Hull,double Next,double Expire);
public sealed partial record CombatSnapshot
{
    public DropPod[] Pods {get;init;}=Array.Empty<DropPod>();
    public Outpost[] Posts {get;init;}=Array.Empty<Outpost>();
}
public sealed partial class Combat
{
    private readonly List<DropPod> pods=new();
    private readonly List<Outpost> posts=new();
    private readonly Dictionary<int,double> podReady=new();
    private const int Fare=450,GuardFee=600,GuardPower=15;
    private double Ready(int id)=>podReady.GetValueOrDefault(id);
    private DropPod? Inbound
    {
        get
        {
            if(landingPlayer)
                foreach(var pod in pods)if(pod.Id==0)return pod;
            return null;
        }
    }

    private enum PadStatus { Open,Unknown,Covered,Busy,Contested,NoExit }
    private PadStatus CheckPad(V mark,out V spot)
    {
        spot=default;
        if(!Intel(mark))return PadStatus.Unknown;
        if(BlockedLanding(mark))return PadStatus.Contested;
        if(!LandingPoint(mark,false,out spot))return PadStatus.Covered;
        foreach(var p in pods)if((p.Position-spot).Length<100)return PadStatus.Busy;
        foreach(var p in posts)if(p.Hull>0&&(p.Position-spot).Length<85)return PadStatus.Busy;
        return PodExit(spot).HasValue?PadStatus.Open:PadStatus.NoExit;
    }
    private V? PodExit(V spot)
    {
        if(BlockedLanding(spot)||scene.Trace(spot,spot with{Z=378})<.999)return null;
        return FreeExit(spot,true);
    }
    private string PadMessage(PadStatus result)=>result switch
    {
        PadStatus.Unknown=>Language.Pick("Туман войны. Выберите открытую зону","Fog of war. Pick a visible area"),
        PadStatus.Busy=>Language.Pick("Площадка занята другой капсулой","Another pod is using this site"),
        PadStatus.Contested=>Language.Pick("Точка под атакой. Смените место","Point under attack. Choose another site"),
        PadStatus.NoExit=>Language.Pick("Нет места для выхода. Выберите другую метку","No room to exit. Choose another site"),
        PadStatus.Covered=>Language.Pick("Нужна открытая площадка вдали от ядра","Pick open ground away from the core"),
        _=>""
    };
    private void RequestPod(V mark,bool local)
    {
        void Note(string ru,string en){if(local)Show(ru,en);}
        int id=0;
        if(planning||!Dead||Side!=1||!local)
        {
            var ally=Bots.FirstOrDefault(b=>!b.IsCt&&!b.Alive&&!b.Pilot&&b!=seat&&!b.Taken&&b.DeadAt>=0&&Ready(b.Id)<=Time);
            if(ally==null){Note("Нет ожидающих бойцов","Nobody waiting");return;}
            id=ally.Id;
        }
        bool guard=local&&id==0&&armored;
        if(Ready(id)>Time){Note("Капсула заряжается","Pod recharging");return;}
        var pad=CheckPad(mark,out var spot);
        if(pad!=PadStatus.Open){if(local){string message=PadMessage(pad);Show(message,message);}return;}
        // Route search is deliberately on confirmation, never in the map render loop.
        if(scene.Navigation.Path(spot,Strongholds.Approach(false)).Count==0)
        {Note("Нет пути с площадки","No path from landing site");return;}
        if(guard&&(TeamCredits<GuardFee+Fare||home.Power<GuardPower))
        {Note("Для поддержки нужно 600 влияния и 15 энергии","Support requires 600 influence and 15 power");return;}
        if(local)
        {
            if(TeamCredits<Fare){Note("Нужно 450 влияния","Need 450 influence");return;}
            TeamCredits-=Fare;
        }
        if(!local)
        {
            if(enemyCredits<Fare)return;
            enemyCredits-=Fare;
        }
        if(guard){TeamCredits-=GuardFee;home.Power-=GuardPower;}
        pods.Add(new(id,spot,Time+DropPod.Duration,guard));podReady[id]=Time+20;
        if(id==0){landingPlayer=true;Cue(Sound.Drop);score=false;}
        if(local&&!planning){CloseMenu();if(id!=0)Cue(Sound.Order);Note("Капсула в пути","Capsule inbound");}
    }
    private void PodTick(Player player)
    {
        for(int i=pods.Count-1;i>=0;i--)
        {
            var pod=pods[i];if(pod.Arrival>Time)continue;
            pods.RemoveAt(i);
            var exit=PodExit(pod.Position);
            var b=pod.Id==0?null:Bots.FirstOrDefault(t=>t.Id==pod.Id);
            bool arrived=exit.HasValue;
            if(pod.Id==0)
            {
                if(!Dead||!landingPlayer)continue;
                if(arrived)ReturnPlayer(player,exit!.Value,false);
                else
                {
                    TeamCredits=Math.Min(5000,TeamCredits+Fare);podReady.Remove(0);landingPlayer=false;
                    if(pod.Guarded){TeamCredits=Math.Min(5000,TeamCredits+GuardFee);home.Power=Math.Min(100,home.Power+GuardPower);}
                    OpenCommand();Show("Посадка отменена. Ресурсы возвращены","Landing canceled. Refunded");
                    continue;
                }
            }
            else if(arrived&&b!=null&&!b.Alive&&!b.Pilot&&!b.Taken)ReturnBot(b,exit!.Value,false);
            else {if(Side>0)TeamCredits=Math.Min(5000,TeamCredits+Fare);else enemyCredits=Math.Min(5000,enemyCredits+Fare);podReady.Remove(pod.Id);continue;}
            posts.Add(new(pod.Position,pod.Guarded?265:0,Time+.55,pod.Guarded?0:Time+6));
            Cue(pod.Guarded?Sound.Order:Sound.Pulse);
        }
        for(int i=posts.Count-1;i>=0;i--)
        {
            var post=posts[i];
            if(post.Hull==0){if(Time>=post.Expire)posts.RemoveAt(i);continue;}
            if(Time<post.Next)continue;
            posts[i]=post with{Next=Time+.5};
            V source=post.Position-new V(0,0,4);
            var target=Bots.FirstOrDefault(t=>t.Alive&&t.IsCt&&(t.Eye-source).Length<395&&scene.Trace(source,t.Eye)>.999);
            if(target!=null)
            {
                TraceLight(source,target.Eye,0xFFC55C,true);
                Damage(target,9,false,target.Eye,item:"POD");
            }
            else if(!Dead&&Side<0&&(player.Eye-source).Length<395&&scene.Trace(source,player.Eye)>.999)
            {
                TraceLight(source,player.Eye,0xFFC55C,true);
                HurtPlayer(9,player,source);
                if(Dead)Record(-1,0,false,"POD");
            }
        }
    }
    private void HitPost(int index,double damage)
    {
        var p=posts[index];int hp=Math.Max(0,p.Hull-(int)Math.Ceiling(damage));
        posts[index]=p with{Hull=hp,Expire=hp==0?Time+6:0};
        if(hp==0)Cue(Sound.Pulse);
    }
    private bool AttackPost(Bot b)
    {
        if(!b.IsCt)return false;
        for(int i=0;i<posts.Count;i++)
        {
            var p=posts[i];var d=p.Position-b.Eye;
            if(p.Hull<=0||d.Length>460||scene.Trace(b.Eye,p.Position)<.999)continue;
            b.Heading=Math.Atan2(d.X,d.Y);
            if(Time>=b.NextShot){b.NextShot=Time+.5;TraceLight(b.Eye,p.Position,0x70DCCC,true);HitPost(i,16);}
            return true;
        }
        return false;
    }
}
