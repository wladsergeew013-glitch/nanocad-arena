namespace CadDustLab;
public sealed partial class Combat
{
    internal const double PlantSeconds=8;
    private V? buildSite;
    private bool AssemblingPlant=>buildSite.HasValue&&plantTouch>Time-.1;
    private double plantTouch=-1;
    private int builder=-1,workSector=-1;
    private double building,factoryReady,constructionUntil;
    private readonly double[] pointZap=new double[Sector.Count];
    private bool FactoryGround(V p)=>!Strongholds.Reserved(p,60)&&!ExtractorReserved(p,60)&&
        sectors.All(s=>(s.Center-p).Length>=265);
    private bool ValidFactory(V p)=>FactoryGround(p)&&!Threat(p,true,310);
    private bool StartFactory(V spot,bool local)
    {
        if(planning&&(local&&!home.HQ.Engineers||!WithinLimits(BaseFor(true),Purchase.Transit,FactoryCost,20)))return false;
        if(Strongholds.Reserved(spot,60))
        {
            if(local)Show("Оставьте проход к ядру","Keep the core approach clear");
            return false;
        }
        if(buildSite!=null||Time<factoryReady||!ValidFactory(spot)||BaseFor(true).Power<20)
        {
            if(local)Show("Нужны свободная площадка вдали от точек и врагов, 20 энергии","Need clear ground away from flags and enemies, 20 power");
            return false;
        }
        if(local&&!planning&&classId==2&&!Dead&&!Driving&&(spot-lastEye).Length<83)builder=0;
        else
        {
            var bot=Bots.Where(b=>b.IsCt&&b.Alive&&!NeedsRecovery(b)&&b!=seat&&!EnRoute(b)&&!b.Pilot&&b.Role==3&&b.Project?.Directed!=true&&(!planning||b.Enemy||!b.Priority.HasValue)).OrderBy(b=>(b.Eye-spot).Length).FirstOrDefault();
            if(bot==null){if(local)Show("Нужен инженер на площадке","Engineer required on site");return false;}
            StopWork(bot,"мини-завод");builder=bot.Id;
        }
        autoPlant=planning;buildSite=spot;building=0;plantTouch=-1;constructionUntil=Time+43;
        return true;
    }
    private void BuildTick(double dt)
    {
        if(buildSite is not {} spot)return;
        Bot? bot=builder==0?null:Bots.FirstOrDefault(b=>b.Id==builder);
        var team=BaseFor(true);
        bool local=Side<0;
        bool lost=builder==0?Dead||Driving||classId!=2:bot==null||!bot.Alive||bot==seat||bot.Pilot;
        if(lost||autoPlant&&(local&&!team.HQ.Engineers||!WithinLimits(team,Purchase.Transit,FactoryCost,20))||Time>constructionUntil||!ValidFactory(spot)||team.Power<20||(local?TeamCredits:enemyCredits)<FactoryCost)
        {
            buildSite=null;builder=-1;building=0;factoryReady=Time+6;
            if(local)Show("Сборка прервана. Ресурсы сохранены","Build interrupted. No charge");
            return;
        }
        var pos=bot?.Eye??lastEye;
        if((pos-spot).Length>84||scene.Trace(pos,spot)<.999||
            (bot==null?damageUntil>Time:bot.HitUntil>Time))return;
        if(building==0)ClearRuins(StructureSite.Plant,spot);
        plantTouch=Time;
        WorkSound(spot,building,building+dt,PlantSeconds);
        building+=dt;
        if(building<PlantSeconds)return;
        if(!Pay(team,Purchase.Transit,FactoryCost,20,automatic:autoPlant,worker:builder))return;
        factory=spot;factoryHull=260;
        StartFacility(StructureSite.Plant,spot,true,Purchase.Transit);
        buildSite=null;building=0;builder=-1;Cue(Sound.Order);
        if(local)Show("Мини-завод запущен","Assembly plant online");
    }
    private int FocusSector()
    {
        var forward=new V(Math.Sin(lastYaw),Math.Cos(lastYaw),0);
        foreach(var s in sectors)
        {
            V d=s.Center-lastEye;d=d with{Z=0};
            if(s.Owner==Side&&d.Length<=180&&(d.Length<24||d.Unit.Dot(forward)>.93)&&scene.Trace(lastEye,s.Center)>.999)return s.Id;
        }
        return -1;
    }
    private void FieldTick(double dt,Player player)
    {
        BuildTick(dt);
        for(int i=0;i<Sector.Count;i++)
        {
            var s=sectors[i];if(s.Hull<=0||Time<pointZap[i])continue;
            var mask=BaseFor(s.Owner<0).Mask;
            pointZap[i]=Time+(Tech.Has(mask,11)?.33:.46);
            var origin=s.Center+new V(0,0,24);
            Base? targetVehicle=null;
            double distance=680;
            foreach(var v in BaseFor(s.Owner>0).Vehicles)
            {
                if(v.Unit==0||v.AirUntil>Time||v.Unit==3&&!Tech.Has(mask,10))continue;
                var point=HullAim(v);var range=(point-origin).Length;
                if(range>=distance||v.Unit!=3&&range>=380||FireTrace(origin,point,target:v)<.999)continue;
                targetVehicle=v;distance=range;
            }
            if(targetVehicle is {} vehicle)
            {
                bool air=vehicle.Unit==3;
                // The tower, not its target, emits the report.
                RapidTrace(origin,HullAim(vehicle),s.Owner<0);
                WorldSound(s.Owner<0?Sound.Lattice:Sound.Coax,origin);
                HitUnit(vehicle,air?14:vehicle.Unit is 2 or 4?5:9,false);continue;
            }
            Bot? target=null;double nearest=Tech.Has(mask,9)?490:390;
            foreach(var b in Bots)
            {
                double d=(b.Eye-origin).Length;
                if(!b.Alive||b.IsCt==(s.Owner<0)||d>=nearest||!SpotBot(b,origin)||FireTrace(origin,b.Eye)<.999)continue;
                nearest=d;target=b;
            }
            bool you=!Dead&&!Driving&&Side!=s.Owner&&SpotPlayer(origin)&&(player.Eye-origin).Length<nearest&&FireTrace(origin,player.Eye)>.999;
            if(!you&&target==null)continue;
            var p=you?player.Eye:target!.Eye;
            RapidTrace(origin,p,s.Owner<0);
            WorldSound(s.Owner<0?Sound.Lattice:Sound.Coax,origin);
            if(s.Owner>0)FlyBy(origin,p);
            if(you)HurtPlayer(8,player,origin);else Damage(target!,8,false,p,item:"NODE",source:origin);
        }
    }
    private void BreakTower(int i,double damage)
    {
        var s=sectors[i];int hp=Math.Max(0,s.Hull-(int)Math.Ceiling(damage));
        sectors[i]=s with{Hull=hp,Rebuild=hp==0?Time+20:0};
        if(hp==0)
        {
            TowerState(i,false);
            Rubble(s.Center-new V(0,0,64),Sector.Facilities+i,Purchase.Flag,s.Owner<0);
            foreach(var b in Bots)if(b.Claim==i)b.DecideAt=0;
        }
    }
    private bool ContestTower(Bot b)
    {
        for(int i=0;i<Sector.Count;i++)
        {
            var s=sectors[i];
            if(s.Hull<=0||(s.Owner<0)==b.IsCt||(b.Eye-s.Center).Length>Math.Min(490,Discharge.Engage(Kits[b.WeaponId]))||FireTrace(b.Eye,s.Center)<.999)continue;
            b.Claim=i;
            b.Heading=Math.Atan2(s.Center.X-b.Eye.X,s.Center.Y-b.Eye.Y);
            if(Time>=b.NextShot)
            {
                b.NextShot=Time+.5;StructureShot(b,s.Center);BreakTower(i,16*Strongholds.Pressure(Remaining));
            }
            return true;
        }
        return false;
    }
    private void Interact(Player player,GameInput input,double dt)
    {
        hint="";
        if(releaseTool){hold=0;return;}
        if(Driving||MenuOpen||Dead||!CanFight){hold=0;return;}
        if(Progression&&patient==0&&input.UseHeld&&NearbyPatient()!=null){hold=0;return;}
        bool tap=input.Actions?.Contains((int)'E')==true;
        if(Progression&&patient==0&&(AccessStation(player,tap)||AccessGunport(player,tap)))return;
        int sector=Demolition?-1:FocusSector();
        if(workSector!=sector){workSector=sector;hold=0;}
        if(patient!=0)return;
        if(Progression&&MineInteraction(player,tap))return;
        int crate=Progression?NearbyBox():-1;
        if(crate>=0)
        {
            hold=0;
            var box=crates[crate];
            bool ordnance=OffersGrenade(box);
            hint=ordnance?Language.Pick("E   Патроны    X   +1 граната    ","E   Ammo    X   +1 grenade    ")+box.Uses+" / 4":
                box.Launcher?Language.Pick("E   ПОДОБРАТЬ   ","E   PICK UP   ")+CallRules.Name(1,box.East,Language):
                "E   "+ToolHud.Name(box.Health?1:0,Language,box.East)+"   "+box.Uses+" / 4";
            if(ordnance&&input.Actions?.Contains((int)'X')==true)
            {
                if(grenadeCount>=Payloads.Limit)Show("Гранаты в комплекте","Grenades full");
                else
                {
                    grenadeCount++;ConsumeCrate(crate,0);Cue(Sound.Buy);
                    Show("Граната получена   "+grenadeCount+" / 3","Grenade added   "+grenadeCount+" / 3");
                }
            }
            else if(tap)UseBox(crate);
            return;
        }
        if(Progression&&HelpCampus(input.UseHeld&&!input.Fire,dt))return;
        if(Progression&&UseTool(input.UseHeld&&!input.Fire,dt))return;
        if(Progression&&OfferCare(player,input.UseHeld&&!input.Fire,dt))return;
        if(!Demolition&&ServiceHint(tap,input.UseHeld&&!input.Fire,dt))return;
        if(sector>=0)
        {
            var s=sectors[sector];
            if(s.Hull>0)return;
            if(s.Contested||s.Rebuild>Time){hold=0;hint=s.Contested?Language.Pick("ТОЧКА ОСПАРИВАЕТСЯ","CONTESTED"):
                Language.Pick("ВОССТАНОВЛЕНИЕ ","REBUILD ")+Math.Ceiling(s.Rebuild-Time);return;}
            if(!FoundationClear(sector))
            {hold=0;hint=Language.Pick("ОСВОБОДИТЕ ОСНОВАНИЕ БАШНИ","CLEAR THE TOWER PAD");return;}
            bool can=TeamCredits>=800&&home.Power>=15&&home.HQ.Metal-MaterialsHeld().Metal>=WorkSpecs.Metal(Purchase.Flag);
            hint=Language.Pick("E   УДЕРЖАТЬ   /   БАШНЯ ","HOLD E   /   TOWER ")+s.Name+
                "   "+WorkSpecs.Cost(Purchase.Flag,800,15,Language)+(can?"":Language.Pick("   МАЛО РЕСУРСОВ","   NEED FUNDS"));
            if(input.UseHeld&&!input.Fire&&can&&!SiteReserved(Purchase.Flag,sector))
            {
                MarkTool(Purchase.Flag,sector,s.Center);
                UseTool(true,dt);
            }
            return;
        }
        hold=0;
        if(Demolition&&BombSite.At(lastEye)>=0)return;
        var drop=FocusedDrop();
        if(drop==null)return;
        if(!Demolition&&Side<0){hint=Kits[drop.Weapon].Name+Language.Pick("   /   ЧУЖАЯ ПЛАТФОРМА","   /   INCOMPATIBLE");return;}
        hint="E   /   "+Kits[drop.Weapon].Name+"     "+drop.Magazine+" / "+drop.Reserve;
        if(tap)PickupNearby(true,true,drop);
    }
    private DropView? FocusedDrop()
    {
        DropView? result=null;double best=double.MaxValue;
        var forward=new V(Math.Sin(lastYaw),Math.Cos(lastYaw),0);
        var foot=lastEye-new V(0,0,lastCrouched?30:64);
        foreach(var d in drops)
        {
            if(d.PickupAt>Time)continue;
            V delta=d.Position-foot;
            if(delta.Length>122)continue;
            var flat=delta with{Z=0};
            double dot=flat.Unit.Dot(forward);
            if(dot<.69&&flat.Length>28)continue;
            double score=(1-dot)*85+delta.Length;
            if(score>=best||scene.Trace(lastEye,d.Position+new V(0,0,7))<.999)continue;
            best=score;result=d;
        }
        return result;
    }
}
