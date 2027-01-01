namespace CadDustLab;
public readonly record struct DropPod(int Id,V Position,double Arrival,bool Guarded)
{
    public const double Duration=3;
    public bool Staff {get;init;}=default;
    // The pilot view and the exterior mesh use the same braking curve.
    public double Remaining(double time)=>Math.Clamp((Arrival-time)/Duration,0,1);
    public double Height(double time)
    {
        double u=Remaining(time);
        // Keep a real touchdown velocity. A long ease-out parked the
        // bottom plate inside standing infantry for almost a second.
        return (Scene.DropCeiling-CapsuleHull.Cannon+64-Position.Z)*u*(1.9-.9*u);
    }
    public CameraPose Inside(double time)
    {
        double u=Remaining(time);
        double tilt=Math.Clamp((1-u-.52)/.48,0,1);
        tilt=tilt*tilt*(3-2*tilt);
        return new(Position+new V(0,0,Height(time)),Math.PI/2,-1.57+1.50*tilt);
    }
}
public readonly record struct Outpost(V Position,int Hull,double Next,double Expire)
{
    public int Rider {get;init;}=-1;
    public V Exit {get;init;}=default;
    public double Elevation {get;init;}=0;
    public double Landed {get;init;}=-100;
    public double Heading {get;init;}=0;
    public double Fired {get;init;}=-100;
    public bool Guarded {get;init;}=false;
}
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
    internal const int Fare=450,GuardFee=600,GuardPower=15;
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

    private enum PadStatus { Open,Unknown,Covered,Busy,Obstructed,Contested,NoExit }
    private bool PodNearby(V spot,double radius)
    {
        foreach(var p in pods)if(Across(p.Position,spot)<radius)return true;
        foreach(var p in posts)if((p.Hull>0||p.Expire>Time)&&Across(p.Position,spot)<radius)return true;
        return false;
    }
    private bool PadConflict(V spot)
    {
        if(Strongholds.Reserved(spot,CapsuleHull.Body))return true;
        foreach(var yard in yards)if(CapsuleHull.Intersects(spot,yard.Housing))return true;
        foreach(var p in postsInPlay)if(Across(p.Eye,spot)<CapsuleHull.Turret)return true;
        foreach(var c in crates)if(Across(c.Ground,spot)<CapsuleHull.Box)return true;
        foreach(var s in sectors)if(Across(s.Center,spot)<(s.Hull>0?CapsuleHull.Tower:CapsuleHull.Pole))return true;
        return false;
    }
    private PadStatus CheckPad(V mark,out V spot)
    {
        spot=default;
        if(!Intel(mark,radar:false))return PadStatus.Unknown;
        if(BlockedLanding(mark))return PadStatus.Contested;
        if(!LandingPoint(mark,false,out spot))return PadStatus.Covered;
        if(PodNearby(spot,CapsuleHull.Separation))return PadStatus.Busy;
        if(PadConflict(spot))return PadStatus.Obstructed;
        if(!OpenForPod(spot))return PadStatus.Covered;
        return FreeExit(spot,true).HasValue?PadStatus.Open:PadStatus.NoExit;
    }
    private V? PodExit(V spot)
    {
        // Once committed, a late arrival in the sector cannot cancel a descending hull.
        if(PadConflict(spot)||!OpenForPod(spot))return null;
        return FreeExit(spot,true,true);
    }
    private string PadMessage(PadStatus result)=>result switch
    {
        PadStatus.Unknown=>Language.Pick("Туман войны. Выберите открытую зону","Fog of war. Pick a visible area"),
        PadStatus.Obstructed=>Language.Pick("Рядом флаг, турель или ящик. Сместите метку","Move away from the flag, turret or crate"),
        PadStatus.Busy=>Language.Pick("Площадка занята другой капсулой","Another pod is using this site"),
        PadStatus.Contested=>Language.Pick("Точка под атакой. Смените место","Point under attack. Choose another site"),
        PadStatus.NoExit=>Language.Pick("Нет места для выхода. Выберите другую метку","No room to exit. Choose another site"),
        PadStatus.Covered=>Language.Pick("Нужна открытая площадка вдали от ядра","Pick open ground away from the core"),
        _=>""
    };
    private Bot? WaitingPassenger()=>Bots.FirstOrDefault(b=>!b.IsCt&&!b.Alive&&!b.Pilot&&b!=seat&&!b.Taken&&b.DeadAt>=0&&
        Time+DropPod.Duration>=b.DeadAt+b.WaveDelay&&Ready(b.Id)<=Time&&(!planning||!NeedsCrewAtHome(b)));

    private void RequestPod(V mark,bool local)
    {
        void Note(string ru,string en){if(local)Show(ru,en);}
        int id=0;
        if(planning||!Dead||Side!=1||!local)
        {
            var h=BaseFor(false).HQ;
            if(!h.ReplaceLosses&&h.Training.Count==0)
            {Note("Нет заказа на пополнение   /   J","Queue a replacement   /   J");return;}
            var ally=WaitingPassenger();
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
        if(!Pay(local?home:rival,Purchase.Transit,Fare+(guard?GuardFee:0),guard?GuardPower:0,item:guard?1:0))
        {Note("Нужно 450 влияния","Need 450 influence");return;}
        pods.Add(new(id,spot,Time+DropPod.Duration,guard){Staff=planning||!local});podReady[id]=Time+20;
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
                if(arrived)
                {
                    TouchDown(pod,player);
                    ReturnPlayer(player,exit!.Value,false,inCabin:true);
                    var dir=exit.Value-pod.Position;
                    player.Place(scene,pod.Position,Math.Atan2(dir.X,dir.Y));lastYaw=player.Yaw;
                    nextShot=Math.Max(nextShot,Time+CapsuleHull.RampTime);
                }
                else
                {
                    RefundPod(pod);landingPlayer=false;
                    OpenCommand();Show("Посадка отменена. Ресурсы возвращены","Landing canceled. Refunded");
                    continue;
                }
            }
            else if(arrived&&b!=null&&!b.Alive&&!b.Pilot&&!b.Taken&&PurchaseReplacement(b))
            {
                TouchDown(pod,player);
                ReturnBot(b,exit!.Value,false,fromPod:true);
            }
            else {RefundPod(pod);continue;}
            posts.Add(new(pod.Position,pod.Guarded?265:0,Time+.55,pod.Guarded?0:Time+6)
                {Landed=Time,Guarded=pod.Guarded,Rider=pod.Id,Exit=exit!.Value});
            if(pod.Id==0)Cue(Sound.Footing);else WorldSound(Sound.Footing,pod.Position,true);
        }
        for(int i=posts.Count-1;i>=0;i--)
        {
            var post=posts[i];
            if(post.Rider>=0)posts[i]=post=Unload(post,player);
            if(post.Hull==0){if(Time>=post.Expire)posts.RemoveAt(i);continue;}
            if(Time<post.Next)continue;
            posts[i]=post with{Next=Time+.5};
            V source=CapsuleHull.Mount(post.Position);
            var target=Bots.FirstOrDefault(t=>t.Alive&&t.IsCt&&(t.Eye-source).Length<395&&FireTrace(source,t.Eye)>.999);
            if(target!=null)
            {
                FirePod(i,source,target.Eye);
                Damage(target,9,false,target.Eye,item:"POD",source:source);
            }
            else if(!Dead&&Side<0&&(player.Eye-source).Length<395&&scene.Trace(source,player.Eye)>.999)
            {
                FirePod(i,source,player.Eye);
                HurtPlayer(9,player,source);
                if(Dead)Record(-1,0,false,"POD");
            }
        }
    }
    private void FirePod(int index,V source,V target)
    {
        var line=target-source;
        posts[index]=posts[index] with{Heading=Math.Atan2(line.Y,line.X),Elevation=Math.Asin(Math.Clamp(line.Unit.Z,-1,1)),Fired=Time};
        EmplacedTrace(source+line.Unit*42,target,false);
    }
    private void HitPost(int index,double damage)
    {
        var p=posts[index];int hp=Math.Max(0,p.Hull-(int)Math.Ceiling(damage));
        posts[index]=p with{Hull=hp,Expire=hp==0?Time+6:0};
        if(hp==0)WorldSound(Sound.Pulse,p.Position,true);
    }
    private bool AttackPost(Bot b)
    {
        if(!b.IsCt)return false;
        for(int i=0;i<posts.Count;i++)
        {
            var p=posts[i];var d=p.Position-b.Eye;
            if(p.Hull<=0||d.Length>Math.Min(460,Discharge.Engage(Kits[b.WeaponId]))||FireTrace(b.Eye,p.Position)<.999)continue;
            b.Heading=Math.Atan2(d.X,d.Y);
            if(Time>=b.NextShot){b.NextShot=Time+.5;StructureShot(b,p.Position);HitPost(i,16);}
            return true;
        }
        return false;
    }
}
