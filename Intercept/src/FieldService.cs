namespace CadDustLab;

public sealed partial record CombatSnapshot
{
    public int[] FacilityHealth {get;init;}=Array.Empty<int>();
}
public sealed partial class Combat
{
    public static V Depot(bool east)=>Strongholds.Position(east)+new V(east?-97:97,east?-147:147,0);
    private double stockedAt;
    private void Supply()
    {
        if(Time<stockedAt)return;
        Health=LifeLimit;Armor=SuitArmor(suit);reloadEnds=0;
        foreach(var id in stored.Concat(new[]{primary,secondary}))
        {
            if(id.Length==0)continue;
            var w=Kits[id];magazines[id]=CapacityFor(w);reserves[w.Rule.Ammo.Id]=w.Rule.Ammo.Limit;
        }
        stockedAt=Time+12;Cue(Sound.Buy);Show("Запас, здоровье и щит восстановлены","Resupplied, health and shield restored");
    }
    private bool ServiceHint(bool tap,bool use,double dt)
    {
        if(StationAt(lastEye,Side)>=0)
        {
            hint=Language.Pick("СНАБЖЕНИЕ   /   ПАТРОНЫ","FIELD STATION   /   AMMO")+
                (Health>=LifeLimit?"":Time<damageUntil+2.16?Language.Pick("   /   ВЫЙДИТЕ ИЗ БОЯ","   /   BREAK CONTACT"):
                 Language.Pick("   +7 HP/с","   +7 HP/s"));
            return true;
        }
        if(scene.Arena.Snow&&Ward(lastEye)&&Health<LifeLimit)
        {
            hint=Language.Pick("МЕДПУНКТ   +10 HP/с","INFIRMARY   +10 HP/s");return true;
        }
        V station=Depot(Side<0)+new V(0,0,44);
        bool inDepot=(lastEye-station).Length<103&&scene.Trace(lastEye,station)>.999;
        bool depotFirst=false;
        if(inDepot&&AtGarage)
        {
            // The supply console sits at one corner of the assembly hall.
            // Compare horizontal aim, so the two prompts never fight over E.
            V forward=new(Math.Sin(lastYaw),Math.Cos(lastYaw),0);
            V pad=CampusPad(CampusSlot(Side<0,false));
            V delta=lastEye-pad;
            V edge=pad+new V(Math.Clamp(delta.X,-98,98),Math.Clamp(delta.Y,-79,79),lastEye.Z);
            var toward=station with{Z=lastEye.Z};
            depotFirst=(toward-lastEye).Unit.Dot(forward)>(edge-lastEye).Unit.Dot(forward);
        }
        if(!depotFirst&&AtGarage&&NearbyPatient()==null)
        {
            hint=Language.Pick("E   ЗАВОД   /   ВЫБРАТЬ ТЕХНИКУ И СЕСТЬ","E   FACTORY   /   CHOOSE AND BOARD");
            if(tap)
            {
                CancelFieldKit();
                OpenCommand();OpenDesk(Desk.Garage);
                factoryVisit=true;airdrop=false;
                pointer=default;
            }
            return true;
        }
        if(inDepot)
        {
            hint=Time<stockedAt?Language.Pick("СНАБЖЕНИЕ   /   ","SUPPLY   /   ")+Math.Ceiling(stockedAt-Time)+" s":
                Language.Pick("E   ЗДОРОВЬЕ   +   ЩИТ   +   БОЕЗАПАС","E   HEALTH   +   SHIELD   +   AMMO");
            if(tap)Supply();
            return true;
        }
        for(int i=0;i<grid.Length;i++)
        {
            var c=grid[i];var distance=(lastEye-c.Point).Length;
            if(distance>154)continue;
            if(c.Tier==0&&scene.Trace(lastEye,c.Point)<.999)continue;
            hint=c.Owner==-Side?Language.Pick("ГЕНЕРАТОР ПРОТИВНИКА","ENEMY GENERATOR"):
                c.Tier>=3?Language.Pick("ГЕНЕРАТОР III   /   МАКСИМУМ","GENERATOR III   /   MAX"):
                c.Tier==0&&distance<65?Language.Pick("ОТОЙДИТЕ С ПЛОЩАДКИ ЭНЕРГОУЗЛА","STEP OFF THE ENERGY PAD"):
                c.Tier>0&&home.Research<=c.Tier?Language.Pick("НУЖЕН УРОВЕНЬ ТЕХНИКИ ","NEED VEHICLE TIER ")+(c.Tier+1):
                Time<damagedUntil[Sector.GridStart+i]?Language.Pick("УЗЕЛ ВОССТАНАВЛИВАЕТСЯ","NODE REBUILDING"):
                TeamCredits<600?Language.Pick("ГЕНЕРАТОР   /   НУЖНО 600 ВЛ","GENERATOR   /   NEED 600 INF"):
                c.Tier>0?Language.Pick("E   УЛУЧШИТЬ ГЕНЕРАТОР   /   600 ВЛ","E   UPGRADE GENERATOR   /   600 INF"):
                Language.Pick("E   ПОСТРОИТЬ ГЕНЕРАТОР   /   600 ВЛ","E   BUILD GENERATOR   /   600 INF");
            if((tap||use)&&c.Owner!=-Side&&c.Tier<3&&(c.Tier==0||home.Research>c.Tier)&&
                Time>=damagedUntil[Sector.GridStart+i]&&distance>=65&&TeamCredits>=600&&!SiteReserved(Purchase.Grid,i))
            {
                MarkTool(Purchase.Grid,i,c.Point);
                UseTool(use,dt);
            }
            return true;
        }
        return false;
    }
}

internal static partial class WorldArt
{
    private static IEnumerable<Patch> DepotArt(V eye,bool east)
    {
        var p=Combat.Depot(east);
        if((eye-p).Length>1360)yield break;
        var m=new Mesh(eye,-5611);
        V x=new(east?-1:1,0,0),y=Z.Cross(x);
        const int carbon=0x172437,steel=0x4C6477,bone=0xDDE4E7,light=0x76FFBD;
        void Block(V pos,double length,double width,double height,int c)=>m.Part(pos,pos+Z*height,x,length,width,c);
        Block(p,22,44,7,carbon);Block(p+Z*7,20,39,50,steel);Block(p+Z*57,23,41,5,bone);
        for(int i=-1;i<=1;i+=2)
        {
            var d=p+x*(20*i);
            Block(d+Z*9,2,34,41,carbon);
            Block(d+Z*52,2,36,3,light);
            var cross=d+x*(3*i)+y*16;
            Block(cross+Z*16,1.3,4,26,light);Block(cross+Z*25,1.4,13,8,light);
            for(int j=0;j<3;j++)Block(d+x*(3*i)-y*(9+j*9)+Z*18,1.6,3,23,0xFFC26A);
            Block(p+y*(36*i)+Z*62,2,2,24,steel);
        }
        Block(p+Z*84,4,39,5,light);
        foreach(var part in m.Sorted())yield return part;
    }
}
internal static class InspectHud
{
    // Use the rendered eye (including camera smoothing) and the first visible surface.
    internal static void Draw(Scene scene,CombatSnapshot g,V eye,V ray,List<ScreenPolygon> shapes,List<ScreenLabel> labels)
    {
        if(g.Tools.Care!=null||g.Bomb.Enabled||g.Score||g.Menu>=0||g.Paused||g.Dead||g.Drive.Active||!g.Rounds)return;
        V end=eye+ray*(36*110);
        double best=Math.Min(1,scene.TraceTerrain(eye,end,out _)+.0001);
        int hp=0,max=1;bool machine=false;string label="",info="";Specialty badge=Specialty.None;
        string L(string a,string b)=>g.Language.Pick(a,b);
        void Pick(double t,int health,int capacity,bool east,string ru,string en,string description="",Plating? armor=null)
        {
            if(t<0||t>=best||t>=1||health<=0)return;
            label=L(ru,en);
            double modifier=armor.HasValue?Balance.Factor(Balance.Impact(g.Weapon),armor.Value):1;
            string effect=armor.HasValue?(modifier>=.9?L("Эффективно","Effective"):modifier<.5?L("Слабо","Weak"):L("Умеренно","Moderate"))+"  ×"+modifier.ToString("0.##"):
                g.Weapon.Id=="comet"?L("Усиленный урон","Boosted damage"):L("Обычный урон","Normal damage");
            if(armor is Plating.Scout or Plating.Tank or Plating.Flyer)
            {
                double hull=Balance.AgainstHull(g.Weapon,armor.Value);
                effect=g.Calls.Single?L("До 270 по корпусу","Up to 270 hull damage"):
                    g.ArcMode?L("До 140 по корпусу","Up to 140 hull damage"):
                    g.Weapon.Id=="salvo"?L("До 180 по корпусу","Up to 180 hull damage"):
                    hull<=0?L("Не пробивает","Cannot penetrate"):
                    hull<.5?L("Слабо","Weak")+"  ×"+hull.ToString("0.##"):effect;
            }
            info=description.Length>0?description:east==g.Economy.Home.East?L("Союзный объект","Friendly asset"):(g.Calls.Single?(Armory.Machine(g)?"RIFT":L("Ледокол","Icebreaker")):g.ArcMode?L("Дуга","Arc"):Armory.Name(g.Weapon,Armory.Machine(g)))+"    /    "+effect;
            best=t;hp=health;max=capacity;machine=east;
        }
        double Box(V p,double w,double h)=>new ShelterWall(p-new V(w,w,0),p+new V(w,w,h),0).Fraction(eye,end,out _);
        double coreDepth=double.PositiveInfinity;
        void Headquarters(BaseView b)
        {
            bool e=b.East;
            double prior=best;
            Pick(Strongholds.Intersect(eye,end,e),b.Integrity,b.MaxIntegrity,e,"СИЛОВОЕ ЯДРО","CORE",
                !Strongholds.Open(g.Sectors,e)?L("Щит активен    /    Точка ","Shield active    /    Site ")+(e?"D":"A"):"");
            if(best<prior)coreDepth=best;
            if(b.Tower>0&&!e)Pick(Box(Strongholds.Defense(e)-new V(0,0,28),30,53),b.Tower,320+170*(b.TowerLevel-1),e,"БАШНЯ БАЗЫ","BASE TOWER");
        }
        Headquarters(g.Economy.Home);Headquarters(g.Economy.Rival);
        foreach(var s in g.Sectors)if(s.Hull>0)
            Pick(Box(s.Center-new V(0,0,64),43,100),s.Hull,320,s.Owner<0,"РЕДУТ "+s.Name,"POST "+s.Name);
        bool infill=false;
        for(int i=0;i<Math.Min(g.Breaches.Length,scene.BreachSites.Length);i++)
        {
            var panel=g.Breaches[i];
            if(panel.Hull<=0)continue;
            double prior=best;
            Pick(scene.BreachSites[i].Fraction(eye,end,out _),panel.Hull,BreachView.Strength,false,
                "ХРУПКАЯ КЛАДКА","WEAK MASONRY",g.HasOrb?
                L("Граната [G], ракета, пушка или плазма","Grenade [G], rocket, cannon or plasma"):
                L("Ракета, пушка или плазма","Rocket, cannon or plasma"));
            if(best<prior)infill=true;
        }
        double neutralDepth=infill?best:-1,yardDepth=-1;
        for(int i=0;i<g.Yards.Length;i++)
        {
            var yard=g.Yards[i];
            if(yard.Hull<=0)continue;
            double t=yard.Housing.Fraction(eye,end,out _);
            if(t<0||t>=best||t>=1)continue;
            bool ours=yard.Owner==(g.Economy.Home.East?-1:1);
            string infoText=yard.Owner==0?L("Без владельца   /   Займите круг","Unclaimed   /   Capture the ring"):
                ours?yard.Disputed?L("Спор за точку   /   Добыча остановлена","Contested   /   Mining halted"):
                    L("Свой   /   +","Friendly   /   +")+Combat.YardYield+L(" металла за 5 с"," scrap per 5s"):
                    L("Захватите точку или разбейте установку","Capture the yard or destroy the extractor");
            Pick(t,yard.Hull,Combat.ExtractorHull,yard.Owner<0,"ЭКСТРАКТОР   М"+(i+1),"EXTRACTOR   M"+(i+1),infoText);
            if(yard.Owner==0)neutralDepth=best;
            if(ours&&i+1==g.YardNumber)yardDepth=best;
        }
        foreach(var w in g.Walls)
        {
            if((uint)w.Slot>=(uint)g.FacilityHealth.Length)continue;
            int k=w.Slot;
            if(Sector.IsCampus(k))
            {
                var team=g.Economy.Home.East==(w.Side<0)?g.Economy.Home:g.Economy.Rival;
                bool lab=Combat.LabSlot(k);
                int tier=lab?team.Campus.Lab:team.Campus.Works;
                Pick(Combat.CampusContact(w,eye,end,tier,out _),g.FacilityHealth[k],Combat.CampusHull(lab,tier),w.Side<0,
                    (lab?"ЛАБОРАТОРИЯ ":"ЗАВОД ")+tier,(lab?"LAB ":"FACTORY ")+tier,
                    lab?L("Производит очки исследований","Generates research points"):L("Обеспечивает выпуск техники","Enables vehicle production"));
                continue;
            }
            bool offline=!Sector.IsGrid(k)&&g.Sectors[Combat.FacilityId(k)].Owner!=w.Side;
            string status=(w.Side<0)!=g.Economy.Home.East?L("Без питания   /   M → N → 9   Разбор","Offline   /   M → N → 9   Salvage"):
                L("Без питания   /   Верните флаг","Offline   /   Retake this flag");
            if(k>=Sector.StationStart)
            {
                var s=g.Sectors[k-Sector.StationStart];
                Pick(w.Fraction(eye,end,out _),g.FacilityHealth[k],Combat.StationHull,w.Side<0,
                    "БОТ СНАБЖЕНИЯ","SUPPLY BOT",s.Owner!=w.Side||s.Contested?
                    offline?status:L("Станция отключена","Offline"):L("Патроны и лечение вне боя","Ammunition and healing out of combat"));
                continue;
            }
            if(k>=Sector.Count&&k<Sector.GridStart&&(g.Improved&(1<<k))!=0)
            {
                Pick(w.Fraction(eye,end,out _),g.FacilityHealth[k],Combat.PortHull,w.Side<0,
                    "ОГНЕВАЯ ЯЧЕЙКА","GUNPORT",offline?status:w.Shutter?L("Ворота пропускают своих","Opens for friendly infantry"):
                        (w.Side<0)==g.Economy.Home.East?L("E с тыла   /   ЛКМ огонь","E at rear   /   LMB fire"):L("Фронтальный огонь по пехоте","Frontal anti-infantry fire"));
                continue;
            }
            bool active=k<Sector.Count&&(g.Improved&(1<<k))!=0;
            int limit=k<Sector.Count?(active?690:520):k<Sector.GridStart?215:160+80*g.Grid[k-Sector.GridStart].Tier;
            string aid=offline?status:active&&(w.Side<0)==g.Economy.Home.East?
                w.Side<0?L("Восстанавливает бойцов и технику","Restores troops and vehicles"):
                    L("Прикрывает от пехоты","Covers against infantry"):"";
            Pick(w.Fraction(eye,end,out _),g.FacilityHealth[k],limit,w.Side<0,
                active?(w.Side<0?"РЕМОНТНЫЙ УЗЕЛ":"БУНКЕР С АВТОБАШНЕЙ"):k<Sector.Count?"БУНКЕР":k<Sector.GridStart?"УКРЫТИЕ":"ГЕНЕРАТОР",
                active?(w.Side<0?"REPAIR RELAY":"SENTRY BUNKER"):k<Sector.Count?"BUNKER":k<Sector.GridStart?"COVER":"GENERATOR",aid);
        }
        if(g.Support.Factory is {} station)Pick(Combat.AssemblyHull(station).Fraction(eye,end,out _),g.Support.Hull,260,true,"МИНИ-ЗАВОД","ASSEMBLY");
        foreach(var pod in g.Posts)if(pod.Hull>0)Pick(CapsuleHull.Hit(eye,end,pod.Position),pod.Hull,265,false,"КАПСУЛА","POD");
        void Vehicle(BaseView b)
        {
            if(b.Unit==0||b.AirTime>0||g.Drive.Active&&b.PilotId==-1)return;
            var center=b.Position+new V(0,0,Strongholds.HullOffset(b.Unit));
            var name=Combat.ChassisName(b.Unit,b.East,g.Language);
            Pick(Box(center-new V(0,0,38),b.Unit==1?49:67,93),b.Hull,Combat.HullCapacity(b.Unit),b.East,name,name,
              b.East!=g.Economy.Home.East?"":b.Autonomous?L("Автопилот   /   F   Взять управление","Autopilot   /   F   Take control"):b.PilotId==0?L("Свободна    /    F рядом с машиной","Empty    /    F to enter nearby"):L("Пилот #","Pilot #")+b.PilotId,
              Balance.Chassis(b.Unit));
        }
        foreach(var padView in g.Calls.Pads??Array.Empty<Emplacement>())
        {
            if(!padView.Active(g.Time))continue;
            string detail=L("Зарядов   ","Charges   ")+padView.Charge+(padView.East?
                "     /     "+Math.Ceiling(padView.Ends-g.Time)+L(" с"," s"):
                padView.Driver>=0?L("     /     Занята","     /     In use"):L("     /     Свободна","     /     Free"));
            Pick(padView.Intersect(eye,end),padView.Hull,Emplacement.Strength,padView.East,
                padView.East?"АВТОТУРЕЛЬ":"СТАНЦИЯ",padView.East?"SENTRY":"STATION",detail);
        }
        Vehicle(g.Economy.Home);Vehicle(g.Economy.Rival);
        foreach(var b in g.OtherVehicles)Vehicle(b);
        foreach(var a in g.Actors)
        {
            if(a.Fall>0||a.Life<=0||a.Veil>=.6&&a.IsCt!=g.Economy.Home.East)continue;
            var name=g.Language.BotName(a.IsCt,a.Id)+"   /   "+a.Job;
            double prior=best;
            Pick(Box(a.Eye-new V(0,0,64),15,76),a.Life,Math.Max(a.LifeLimit,a.Life),a.IsCt,name,name,
                a.IsCt==g.Economy.Home.East?(a.ProjectPercent>0?L("Строительство   ","Construction   ")+a.ProjectPercent+"%":a.ProjectPercent==0?L("Идёт к площадке","En route to site"):L("Союзник","Friendly")):"",
                (Plating)Math.Clamp(a.Suit,0,2));
            if(best<prior)badge=a.IsCt==g.Economy.Home.East?a.Class:Specialty.None;
        }
        // The pad panel already displays our own extractor while standing in its ring.
        if(hp==0||best==yardDepth)return;
        int accent=best==neutralDepth?0xF5BA72:Banner.Color(machine);
        PortHud.Box(shapes,-231,266,462,68,0x101C2B);
        // Keep the gate hint while aiming. The top strip owns core HP.
        if(best!=coreDepth)
        {
            PortHud.Box(shapes,-231,266,462d*hp/Math.Max(1,max),4,accent);
            labels.Add(new(new V(72,307,90),hp+" / "+max+" HP",15,0xEFF7FF));
        }
        if(badge!=Specialty.None)MapIcons.Badge(shapes,new V(-207,314,0),11,badge);
        labels.Add(new(new V(badge==Specialty.None?-215:-185,307,90),label,Math.Min(16,392d/Math.Max(1,label.Length)),accent));
        labels.Add(new(new V(-215,281,90),info,15,0xBCD3DD));
    }
}
