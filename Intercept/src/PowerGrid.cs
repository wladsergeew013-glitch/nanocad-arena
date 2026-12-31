namespace CadDustLab;

public readonly record struct EnergyNode(V Point,int Owner,int Tier);
public sealed partial record CombatSnapshot
{
    public EnergyNode[] Grid {get;init;}=Array.Empty<EnergyNode>();
    public int Improved {get;init;}
    public V[] SentryTips {get;init;}=Array.Empty<V>();
}
public sealed partial class Combat
{
    internal const int GridSize=6;
    private readonly EnergyNode[] grid=new EnergyNode[GridSize];
    private readonly double[] postAction=new double[Sector.GridStart];
    private V[] sentryTips=Array.Empty<V>();
    internal static V SentryPivot(int id)=>Pad(id)+new V(0,0,112);
    private static V SentryMuzzle(V pivot,V target)
    {
        var aim=target-pivot;
        double span=Math.Sqrt(aim.X*aim.X+aim.Y*aim.Y);
        if(span<1)return pivot+new V(48,0,0);
        // The barrel clears its own roof even with a target at the doorway.
        return pivot+(aim with {Z=Math.Clamp(aim.Z,-.27*span,.5*span)}).Unit*48;
    }
    private void SetSentryTip(int id,V tip)
    {
        // Snapshots may still be rendering. Aiming must not invalidate road paths.
        if(sentryTips.Length>id&&sentryTips[id]==tip)return;
        var copy=sentryTips.Length==0?new V[Sector.GridStart]:(V[])sentryTips.Clone();
        copy[id]=tip;
        sentryTips=copy;
    }
    private int improved;
    private static readonly V WestGenerator=new(-3238,98,64.03);
    internal static V BaseGenerator(bool east)=>east?MirrorNode(WestGenerator):WestGenerator;
    private static V MirrorNode(V pos)=>new(1728-pos.X,1344-pos.Y,pos.Z);
    // Map hit testing and the economy share the same six fixed sockets.
    internal static V GeneratorSite(int i)
    {
        bool mirrored=i>=GridSize/2;
        V pos=(mirrored?GridSize-1-i:i) switch
        {
            0=>WestGenerator,
            1=>new(-2070,2478,64.03),
            _=>new(-96,-1474,64.03)
        };
        return mirrored?MirrorNode(pos):pos;
    }
    private void ResetGrid()
    {
        improved=0;sentryTips=Array.Empty<V>();Array.Clear(postAction,0,postAction.Length);
        Array.Clear(gateHold,0,gateHold.Length);Array.Clear(checkPort,0,checkPort.Length);
        ResetSalvage();
        // Both arenas reserve flat approaches on the 54 and 110 unit rings.
        for(int i=0;i<grid.Length;i++)grid[i]=new(GeneratorSite(i),0,0);
    }
    private double Generation(int side)
    {
        int mask=(side==Side?home:rival).Mask;
        double rate=PowerRate(grid,side,mask);
        double baseRate=Tech.Has(mask,14)?ReactorRate:0;
        return rate+(side==Side?0:(rate-baseRate)*OpponentBonus/100d);
    }
    internal const double ReactorRate=.30;
    internal static double GeneratorRate(int level,int mask)
        =>(level switch {1=>.60,2=>.85,3=>1.10,_=>0})*(Tech.Has(mask,12)?1.25:1);
    internal static double PowerRate(EnergyNode[] grid,int side,int mask)
    {
        double rate=Tech.Has(mask,14)?ReactorRate:0;
        foreach(var cell in grid)if(cell.Owner==side)rate+=GeneratorRate(cell.Tier,mask);
        return rate;
    }
    private Work? toolSite;
    private double toolTick;
    private bool releaseTool;
    private void QuickSite(int mode,bool nearest=false)
    {
        bool saved=delegateWork;
        int previous=buildMode;
        V anchor=cursor;
        if(nearest)
        {
            V depot=Strongholds.Position(Side<0);
            double best=double.MaxValue;
            foreach(var node in grid)
            {
                double d=Across(depot,node.Point);
                if(d>=best||node.Owner!=0||!Intel(node.Point,Side<0))continue;
                best=d;cursor=node.Point;
            }
            if(best==double.MaxValue){Show("Нет свободных узлов в зоне обзора","No free visible nodes");return;}
        }
        buildMode=mode;
        delegateWork=mode>4||Dead||Foreman() is {Alive:true,Priority:null,Pilot:false,Project:null}&&home.HQ.Engineers;
        BuildAtMark();
        cursor=anchor;buildMode=previous;delegateWork=saved;
    }
    private void BuildAtMark()
    {
        if(delegateWork){AssignSite();return;}
        var state=PreviewBuild(Language,out _,out int n);
        if(!state.Ready){Show(state.State,state.State);return;}
        if(Dead||!CanFight||state.Target is not {} site||buildMode is <1 or >4)return;
        var kind=WorkSpecs.Items[buildMode-1];
        MarkTool(kind,n,site);
        if(fieldBuild)CloseMenu();
    }
    private void MarkTool(Purchase kind,int n,V site)
    {
        toolSite=new(kind,n,site,true,ExpectedLevel(kind,n,Side<0));
        SelectClass(2);Cue(Sound.Order);
        string name=WorkSpecs.Title(kind,n,toolSite.Level,Language,Side<0);
        Show(name+"   /   Подойдите к метке и удерживайте E",name+"   /   Approach the marker and hold E");
    }
    // A personal blueprint is a marker, never a remote purchase. Validate
    // ownership, line of sight, clearance and budget again at the actual pad.
    private bool UseTool(bool use,double dt)
    {
        if(toolSite is not {} w)return false;
        int n=w.Slot;
        bool cell=w.Kind==Purchase.Grid;
        if(ExpectedLevel(w.Kind,n,Side<0)!=w.Level||SiteReserved(w.Kind,n)||
           (cell?grid[n].Owner==-Side:sectors[n].Owner!=Side)||
           w.Kind==Purchase.Flag&&sectors[n].Hull>0||
           w.Kind==Purchase.Bunker&&endurance[n]>0||
           w.Kind==Purchase.Cover&&endurance[n+Sector.Count]>0||
           w.Kind==Purchase.Upgrade&&((improved&(1<<n))!=0||!HasWall(n,Side)))
        {toolSite=null;return false;}
        if(classId!=2)return false;
        string L(string a,string b)=>Language.Pick(a,b);
        string name=WorkSpecs.Title(w.Kind,n,w.Level,Language,Side<0);
        var target=w.Site;
        double d=(lastEye-target).Length;
        if(d>(cell?154:185))return false;
        if(!cell&&sectors[n].Contested||damageUntil>Time)
        {hint=name+L("   /   Монтаж приостановлен","   /   Construction paused");return true;}
        double offset=w.Kind switch{Purchase.Grid=>65,Purchase.Flag=>48,Purchase.Cover=>35,_=>100};
        if(d<offset){hint=L("Освободите основание","Step off the pad");return true;}
        if(scene.Trace(lastEye,target+(lastEye-target).Unit*offset)<.999)
        {hint=L("Подойдите к площадке","Reach the site");return true;}
        var (cash,energy)=WorkSpecs.Price(w.Kind,w.Level);
        var held=MaterialsHeld();
        bool budget=TeamCredits-held.Cash>=cash&&home.Power-held.Energy>=energy&&home.HQ.Metal-held.Metal>=WorkSpecs.Metal(w.Kind);
        if(!budget)
        {hint=L("Нужно   ","Need   ")+WorkSpecs.Cost(w.Kind,cash,energy,Language);return true;}
        if(w.Kind==Purchase.Flag&&(sectors[n].Rebuild>Time||!FoundationClear(n)))
        {hint=L("Освободите основание башни","Clear the tower pad");return true;}
        if(use)
        {
            toolTick=Time;Scoped=false;
            if(AssembleSite(Side<0,w,dt*RoleRate(CareerRole.Engineer))>=w.Duration)
            {
                if(CompleteProject(w,null))
                {
                    CreditService(CareerRole.Engineer,35);
                    toolSite=null;releaseTool=true;Cue(Sound.Buy);hint="";
                    Show("Готово   /   "+name,"Completed   /   "+name);
                }
                else hint=L("Освободите площадку или проверьте требования","Clear the pad or check prerequisites");
                return true;
            }
        }
        hint=name+L("   /   Удерживайте E   ","   /   Hold E   ")+(int)(100*ProgressAt(Side<0,w)/w.Duration)+"%";
        return true;
    }
    private void BuildGrid(bool local,bool marked,int worker=0)
    {
        if(Demolition||local&&Dead&&!planning)return;
        int side=local?Side:-Side;
        var team=local?home:rival;
        var mark=marked?cursor:Strongholds.Position(side<0);
        int n=-1;double best=marked?235:double.MaxValue;
        for(int i=0;i<grid.Length;i++)
        {
            var c=grid[i];
            if(!marked&&(c.Owner!=0||!Intel(c.Point,side<0)))continue;
            double distance=(c.Point-mark).Length;
            if(distance<best){best=distance;n=i;}
        }
        void Note(string ru,string en){if(local)Show(ru,en);}
        if(n<0){Note("Наведитесь на узел E в зоне обзора","Point at an E node in sight");return;}
        var cell=grid[n];
        if(!Intel(cell.Point,side<0)||cell.Owner==-side||Time<damagedUntil[Sector.GridStart+n])
        {Note("Узел занят или вне обзора","Occupied or outside sight");return;}
        if(cell.Tier>=3||cell.Tier>0&&team.Research<=cell.Tier)
        {Note("Нужен следующий уровень техники","Research next vehicle tier");return;}
        if((local?TeamCredits:enemyCredits)<600){Note("Нужно 600 ВЛ","Need 600 influence");return;}
        if(cell.Tier==0&&(!Dead&&(lastEye-cell.Point).Length<65||Bots.Any(b=>b.Alive&&(b.Eye-cell.Point).Length<65)))
        {Note("Освободите площадку","Clear the pad");return;}
        if(!Pay(team,Purchase.Grid,600,item:n,worker:worker))return;
        if(cell.Tier==0)team.Generator++;
        int level=cell.Tier+1,slot=n+Sector.GridStart;
        grid[n]=cell with{Owner=side,Tier=level};
        endurance[slot]=160+80*level;
        shelterMask|=1<<slot;
        var pieces=scene.Shelters.Where(w=>w.Slot!=slot).ToList();
        V p=cell.Point-new V(0,0,64.03);
        void Slab(int z,int width,int h,int color)=>pieces.Add(new(p+new V(-width,-width,z),p+new V(width,width,z+h),color){Slot=slot,Side=side});
        Slab(0,26,12,0x354A59);
        int c1=side==1?0xFFA359:0x55FFD6;
        for(int j=0;j<level;j++){Slab(12+j*23,15,16,c1);Slab(28+j*23,21,7,0x527080);}
        Slab(12+23*level,11,7,0xD4FFEA);
        scene.Shelters=pieces.ToArray();
        Note($"Генератор {level}   +{GeneratorRate(level,team.Mask):0.##} Э/с",$"Generator {level}   +{GeneratorRate(level,team.Mask):0.##} E/s");Cue(Sound.Order);
    }
    private void UpgradeOutpost(int id,bool local=true,int worker=0)
    {
        int side=local?Side:-Side;
        var team=local?home:rival;
        void Note(string ru,string en){if(local)Show(ru,en);}
        if((improved&(1<<id))!=0){Note("Бункер улучшен","Upgraded");return;}
        if(sectors[id].Owner!=side||sectors[id].Contested||endurance[id]<=0||
            !scene.Shelters.Any(w=>w.Slot==id&&w.Side==side))
        {Note("Нужен свой бункер у безопасного флага","Secure a flag with an allied bunker");return;}
        var (cash,power)=WorkSpecs.Price(Purchase.Upgrade,2);
        if((local?TeamCredits:enemyCredits)<cash||team.Power<power){Note("Нужно 550 ВЛ и 10 Э","Need 550 INF and 10 E");return;}
        if(!Pay(team,Purchase.Upgrade,cash,power,item:id,worker:worker))return;
        endurance[id]+=170;improved|=1<<id;
        if(local)Cue(Sound.Order);
        V p=Pad(id);
        var pieces=scene.Shelters.ToList();
        void Cap(int z,int radius,int height,int color)=>pieces.Add(new(p+new V(-radius,-radius,z),p+new V(radius,radius,z+height),color){Slot=id,Side=side});
        Cap(94,24,8,0x2F4251);
        Cap(102,side<0?8:18,side<0?33:15,side<0?0x51F6DB:0xF89057);
        if(side<0){Cap(127,16,5,0xB4FFF0);Cap(138,6,9,0x96FFFF);}
        else SetSentryTip(id,SentryPivot(id)+new V(48,0,0));
        scene.Shelters=pieces.ToArray();
        Note(side>0?"Башня бункера активна":"Ремонтный узел активен",side>0?"Sentry online":"Repair relay online");
    }
    private void OutpostTick(Player player)
    {
        if(improved==0)return;
        for(int i=0;i<Sector.Count;i++)
        {
            int port=i+Sector.Count;
            if((improved&(1<<port))!=0&&Time>=checkPort[i])
            {
                checkPort[i]=Time+.10;
                UpdateShutter(i,player);
                if(i!=mannedPort&&Time>=postAction[port])GunportTick(i,player);
            }
            if((improved&(1<<i))==0||Time<postAction[i])continue;
            // The structure retains its builder's faction after a commander switch.
            int owner=0;
            foreach(var wall in scene.Shelters)if(wall.Slot==i){owner=wall.Side;break;}
            if(owner==0)continue;
            postAction[i]=Time+.5;
            if(sectors[i].Owner!=owner)continue;
            if(owner>0)
            {
                V pivot=SentryPivot(i),muzzle=default;
                Bot? target=null;
                double nearest=460;
                foreach(var b in Bots)
                {
                    if(!b.Alive||!b.IsCt)continue;
                    double range=(b.Eye-pivot).Length;
                    if(range>=nearest)continue;
                    var tip=SentryMuzzle(pivot,b.Eye);
                    if(FireTrace(tip,b.Eye)<=.999)continue;
                    nearest=range;target=b;muzzle=tip;
                }
                if(Side<0&&!Dead&&!Driving&&(player.Eye-pivot).Length<nearest)
                {
                    var tip=SentryMuzzle(pivot,player.Eye);
                    if(FireTrace(tip,player.Eye)>.999){target=null;muzzle=tip;}
                }
                if(muzzle==default)continue;
                SetSentryTip(i,muzzle);
                TraceLight(muzzle,target?.Eye??player.Eye,0xFFBB55,true);
                if(target==null)
                {
                    HurtPlayer(12,player,muzzle);
                    if(Dead)Record(-1,0,false,"BASTION");
                }
                else Damage(target,12,false,target.Eye,item:"BASTION",source:muzzle);
            }
            else
            {
                var p=Pad(i)+new V(0,0,152);
                var machines=BaseFor(true);
                void Link(V spot)=>TraceLight(p-new V(0,0,6),spot,0x69F8D4,style:"service");
                foreach(var b in Bots)if(b.IsCt&&b.Alive&&(b.Eye-p).Length<330&&b.Health<100+10*machines.Gear
                    &&(b.Health>=100||StationAt(b.Eye,-1)<0))
                {HealFoot(b,4,100+10*machines.Gear,AidSource.Relay);Link(b.Eye-new V(0,0,14));}
                if(Side<0&&!Dead&&(player.Eye-p).Length<330&&Armor<SuitArmor(suit))
                {Armor=Math.Min(SuitArmor(suit),Armor+5);Link(player.Eye-new V(0,0,18));}
                foreach(var v in machines.Vehicles)
                    if(v.Unit!=0&&(v.Position-p).Length<330&&RepairHull(v,true,3,AidSource.RelayRepair))Link(v.Position);
            }
        }
    }
}
