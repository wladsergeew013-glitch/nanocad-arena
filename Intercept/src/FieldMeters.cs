namespace CadDustLab;

// Geometry and text share one 1600 x 900 coordinate system across the three hosts.
// In Conquest Armor is the charge on a shield. The plate is permanent, not a second health pool.
internal static class FieldMeters
{
    const int Night=0x0B1825, Slate=0x172D3E, Rail=0x2A4051, Ink=0xF5FAFF, Ash=0xACC1CF;
    const int Mint=0x63E9C0, Blue=0x69CBFF, Gold=0xFFD084, Red=0xFF795C;
    private readonly struct InkLayer
    {
        private readonly List<ScreenPolygon> list;
        private readonly List<ScreenLabel> labels;
        internal InkLayer(List<ScreenPolygon> s,List<ScreenLabel> t){list=s;labels=t;}
        internal void Box(double x,double y,double w,double h,int c)=>PortHud.Box(list,x,y,w,h,c);
        internal void Say(double x,double y,string s,double h,int c)=>labels.Add(new(new(x,y,90),s,h,c));
        internal void Shape(int c,params double[] xy)
        {
            var a=new V[xy.Length/2];
            for(int i=0;i<a.Length;i++)a[i]=new V(xy[i*2],xy[i*2+1],0);
            list.Add(new(a,c));
        }
        internal void Bar(double x,double y,double span,double value,int n,int c)
        {
            double length=(span+2)/n;
            for(int i=0;i<n;i++)
            {
                double lit=Math.Clamp(n*value-i,0,1);
                Box(x+length*i,y,length-2,7,Rail);
                if(lit>0)Box(x+length*i,y,(length-2)*lit,7,c);
            }
        }
        internal void Shield(int x,int y,int c)
        {
            Shape(c,x,y+11,x+10,y+7,x+8,y-4,x,y-11,x-8,y-4,x-10,y+7);
            Shape(Night,x,y+7,x+6,y+4,x+5,y-2,x,y-7,x-5,y-2,x-6,y+4);
            Shape(c,x,y+4,x+3,y+2,x+3,y-1,x,y-4);
        }
        internal void Vest(int x,int y,int c)
        {
            Shape(c,x-11,y+10,x-5,y+11,x-2,y+5,x-8,y+1,x-10,y+2);
            Shape(c,x+11,y+10,x+5,y+11,x+2,y+5,x+8,y+1,x+10,y+2);
            Shape(c,x-8,y+2,x,y+6,x+8,y+2,x+8,y-8,x,y-11,x-8,y-8);
            Box(x-5,y-5,10,3,Night);
        }
        internal void Grenade(int x,int y,int color)
        {
            Shape(color,x-9,y+6,x-5,y+10,x+5,y+10,x+9,y+6,x+9,y-7,x+5,y-12,x-5,y-12,x-9,y-7);
            Box(x-4,y+10,8,4,color);Box(x-6,y+14,14,3,color);
            Shape(color,x+5,y+16,x+9,y+17,x+15,y+5,x+12,y+4);
            Box(x-1,y-11,2,20,Slate);Box(x-9,y+2,18,2,Slate);Box(x-9,y-5,18,2,Slate);
        }
    }

    internal static void Defense(List<ScreenPolygon> shapes,List<ScreenLabel> labels,CombatSnapshot game)
    {
        var g=new InkLayer(shapes,labels);
        string L(string a,string b)=>game.Language.Pick(a,b);
        int suit=game.Pilot.Suit;
        bool duel=game.Bomb.Enabled;
        int hp=game.Health<30?Red:Mint;
        int capacity=duel?100:Combat.SuitArmor(suit);
        int plate=(int)Math.Round(100*(1-Balance.Factor(DamageType.Standard,suit==2?Plating.Heavy:suit==1?Plating.Medium:Plating.Light)));
        int bottom=duel?-391:-406;
        g.Shape(Night,-766,bottom,-438,bottom,-422,bottom+16,-422,-321,-438,-305,-766,-305);
        g.Box(-766,bottom,4,-305-bottom,hp);
        int row=duel?-329:-324;
        g.Box(-747,row-11,7,22,hp);g.Box(-754,row-3.5,21,7,hp);
        g.Say(-721,row-8,L("Здоровье","Health"),16,Ink);
        g.Say(-491,row-10,game.Health.ToString(),21,hp);
        g.Bar(-626,row-4,120,game.Health/100d,5,hp);
        row-=duel?38:31;
        int charge=game.Armor>0?Blue:Ash;
        if(duel)g.Vest(-744,row,charge);else g.Shield(-744,row,charge);
        g.Say(-721,row-8,duel?L("Броня","Vest"):L("Щит","Shield"),16,Ink);
        g.Bar(-626,row-4,120,game.Armor/(double)Math.Max(1,capacity),capacity>=160?8:5,charge);
        g.Say(-491,row-10,game.Armor.ToString(),21,charge);
        if(duel)return;
        row-=32;
        g.Vest(-744,row,Gold);
        string kind=suit switch{
            2=>L("Тяжёлая","Heavy"),1=>L("Средняя","Medium"),3=>L("Призма","Prism"),_=>L("Лёгкая","Light")};
        g.Say(-721,row-8,L("Броня","Plate"),16,Ink);
        g.Say(-626,row-8,kind,16,Gold);
        // Flat resistance against standard rounds, not the damage from other weapon families.
        for(int i=0;i<3;i++)
        {
            int x=-557+i*12;
            g.Shape(i<=(suit==3?0:suit)?Gold:Rail,x,row-6,x+7,row-6,x+12,row+6,x+5,row+6);
        }
        g.Say(-491,row-8,plate+"%",17,Gold);
    }

    internal static void Yard(List<ScreenPolygon> shapes,List<ScreenLabel> labels,CombatSnapshot game)
    {
        var g=new InkLayer(shapes,labels);
        string L(string a,string b)=>game.Language.Pick(a,b);
        int n=game.YardNumber;
        var yard=game.Yards[n-1];
        int side=game.PlayerTeam==Team.CT?-1:1;
        double lift=yard.Lift*side;
        bool ours=yard.Owner==side&&lift>=.9999;
        bool removing=lift<0,cooling=yard.Cooldown>0,built=yard.Hull>0;
        var progress=cooling?1-yard.Cooldown/Combat.ExtractorDelay:removing?1+lift:lift;
        int color=yard.Locked||cooling||yard.Waiting?Red:removing?Gold:Mint;
        g.Shape(Night,-216,-255,203,-255,216,-242,216,-170,-203,-170,-216,-183);
        g.Box(-215,-255,4,70,color);
        g.Box(-200,-239,60,54,Slate);
        Resources.Icon(shapes,Resources.Metal,-170,-209,20);
        g.Say(-124,-201,(built?L("ЭКСТРАКТОР   М","EXTRACTOR   M"):L("МЕТАЛЛ   М","SCRAP   M"))+n,18,Ink);
        if(built)g.Say(71,-201,yard.Hull+" / "+Combat.ExtractorHull+" HP",16,yard.Hull<Combat.ExtractorHull*.46?Red:Ink);
        else if(!cooling)g.Say(72,-201,"+"+Combat.YardYield+L(" за 5 с"," per 5s"),17,Gold);
        if(ours&&!yard.Locked)
            g.Bar(-124,-219,318,(double)yard.Hull/Combat.ExtractorHull,12,yard.Hull<Combat.ExtractorHull*.46?Red:color);
        else g.Bar(-124,-219,318,progress,12,color);
        string status=cooling?L("Разрушен. Захват через ","Destroyed. Capture in ")+Math.Ceiling(yard.Cooldown)+L(" с"," s"):
            yard.Waiting?L("Освободите основание в круге","Clear the base inside the ring"):
            yard.Locked?L("Спор за точку. Добыча остановлена","Contested. Mining halted"):
            ours?L("Добыча   +","Mining   +")+Combat.YardYield+L(" металла за 5 с"," scrap per 5s"):
            removing?L("Отключение добычи врага","Disabling enemy extractor"):
            built?L("Перехват экстрактора","Taking over extractor"):
            L("Монтаж. Оставайтесь в круге","Building. Stay in the ring");
        g.Say(-124,-244,status,15,color);
        if(!yard.Locked&&!ours&&!cooling&&!yard.Waiting)g.Say(143,-244,progress.ToString("0%"),15,Ink);
    }
    internal static void Supply(List<ScreenPolygon> shapes,List<ScreenLabel> labels,CombatSnapshot game)
    {
        var g=new InkLayer(shapes,labels);
        string L(string a,string b)=>game.Language.Pick(a,b);
        bool blade=game.Weapon.Shape=="knife",prism=game.Pilot.Suit==3,machine=Armory.Machine(game);
        int side=machine?Banner.Machine:Banner.Human;
        if(game.Disrupted>0)g.Say(-164,-197,L("ЗАМЕДЛЕНИЕ  ·  СБОЙ ПРИЦЕЛА   ","SLOWED  ·  AIM DISRUPTED   ")+game.Disrupted.ToString("0.0"),18,Gold);
        if(game.Turbines is {Fitted:true} jet&&!game.Dead&&!game.Drive.Active)
        {
            int signal=jet.Charge<.08?Red:jet.Burning?Gold:Mint;
            g.Shape(Night,-766,-297,-466,-297,-452,-283,-452,-247,-766,-247);
            g.Box(-766,-297,4,50,signal);
            string state=jet.Burning?L("ТЯГА","THRUST"):jet.Charge>=1?L("РАНЕЦ","JET PACK"):
                jet.Grounded?L("ЗАРЯД","CHARGE"):L("СПУСК","DESCENT");
            g.Say(-750,-270,state,16,signal);
            if(jet.Release)g.Say(-659,-270,L("Отпусти пробел","Release Space"),14,Gold);
            else g.Say(-604,-270,L("Пробел","Space"),15,Ink);
            g.Say(-514,-270,(jet.Charge*JumpPack.Capacity(jet.Modules)).ToString("0.0")+L(" с"," s"),16,Ink);
            g.Box(-750,-286,282,7,0x354D60);
            int length=(int)Math.Round(282*jet.Charge);
            if(length>0)g.Box(-750,-286,length,7,signal);
            // The ring is on its own cooldown even if the fuel tank is full.
            bool charging=jet.WaitForPulse>0;
            int color=charging?Gold:jet.Armed?Mint:Blue;
            g.Shape(Night,-448,-297,-331,-297,-317,-283,-317,-247,-448,-247);
            g.Shape(color,-432,-257,-420,-257,-426,-266);
            for(int i=0;i<2;i++)
            {
                double d=8+i*5,y=-268-i*6;
                g.Shape(color,-426-d,y,-426,y-3,-426+d,y,-426+d,y-2,-426,y-5,-426-d,y-2);
            }
            g.Say(-403,-268,L("ВОЛНА","PULSE"),14,color);
            g.Say(-403,-286,charging?jet.WaitForPulse.ToString("0.0")+L(" с"," s"):
                jet.Armed?L("Спуск","Dive"):jet.Grounded?L("Готова","Ready"):L("От 3 м","3 m min"),14,Ink);
        }
        if(game.Arm is { Active:true } arm)
        {
            string armLabel=arm.Precision?L("Прицел","Sight"):arm.Left==null?L("Силовой кулак","Power fist"):
                Armory.Name(WeaponMesh.Resolve(arm.Left),machine);
            int tone=arm.Load>0?Gold:arm.Ammo==0&&arm.Left!=null?Red:side;
            g.Shape(Night,110,-391,126,-406,412,-406,412,-315,126,-315,110,-331);
            g.Box(127,-347,47,22,tone);
            g.Say(133,-344,L("ПКМ","RMB"),16,Night);
            g.Say(187,-344,armLabel,17,Ink);
            g.Say(127,-378,"Z",18,Mint);
            g.Say(150,-378,L("Сменить","Cycle"),15,Ash);
            if(arm.Left!=null)g.Say(252,-378,arm.Ammo.ToString("00")+" / "+arm.Supply,21,Ink);
            else if(!arm.Precision)g.Say(267,-378,arm.Wait>0?arm.Wait.ToString("0.0")+L(" с"," s"):L("Готов","Ready"),18,arm.Wait>0?Gold:Mint);
            double fill=arm.Load>0?arm.Load:arm.Left==null?1-arm.Wait/.84:
                arm.Ammo/(double)Math.Max(1,Mounts.Capacity(WeaponMesh.Resolve(arm.Left),arm.Parts));
            g.Bar(127,-397,266,fill,arm.Left!=null&&arm.Load<=0?9:1,tone);
        }
        int shots=game.Ammo;
        int capacity=Mounts.Capacity(game.Weapon,game.Modules);
        int lit=game.Reload>0?Gold:shots<=Math.Max(1,capacity*.18)?Red:Ink;
        string model=prism?Combat.EdgeName(game.EdgeKit,game.Language):
            game.Hidden?L("Убрано","Holstered"):blade?machine?L("Клинки","Blades"):L("Нож","Knife"):Armory.Name(game.Weapon,machine);
        g.Shape(Night,422,-390,438,-406,766,-406,766,-315,438,-315,422,-331);
        g.Box(762,-406,4,91,side);
        if(!prism)
        {
            int grenade=game.HasOrb?Payloads.Color(game.BeltGrenades.Kind,machine):Ash;
            g.Box(437,-394,70,68,Slate);
            g.Grenade(455,-350,grenade);
            g.Say(480,-361,game.BeltGrenades.Count.ToString(),23,grenade);
            g.Box(443,-389,58,14,grenade);
            g.Say(468,-389,"G",13,Night);
        }
        int left=prism?452:525;
        if(!game.Bomb.Enabled&&!prism&&game.Belt.Index(game.Weapon.Id) is int binding&&binding>=0)
        {
            g.Box(left,-345,20,20,side);
            g.Say(left+5,-343,binding.ToString(),16,Night);
            g.Say(left+27,-343,model,17,Ink);
        }
        else g.Say(left,-343,model,18,Ink);
        if(prism||blade||game.Hidden)
        {
            if(prism)g.Say(left,-379,L("1–3    Сменить модуль","1–3    Change kit"),16,Mint);
            else if(!game.Hidden)
            {
                g.Shape(side,526,-373,695,-362,710,-365,695,-371,561,-382);
                g.Box(701,-382,4,25,side);g.Box(705,-373,39,9,Ash);
            }
            return;
        }
        g.Say(left,-383,shots.ToString("00"),34,lit);
        g.Shape(Rail,606,-383,609,-383,620,-353,617,-353);
        // Reserve count is always separate from the rounds currently in the magazine.
        g.Say(635,-379,game.Reserve.ToString(),22,game.Reserve==0?Red:Ash);
        for(int i=0;i<3;i++)
        {
            int x=711+11*i;
            g.Box(x,-377,7,11,side);g.Box(x,-380,7,2,side);
            g.Shape(side,x,-365,x+3.5,-359,x+7,-365);
        }
        double level=game.Reload>0?game.Reload:shots/(double)Math.Max(1,capacity);
        g.Bar(left,-397,220,level,game.Reload>0?1:Math.Clamp(capacity,1,15),game.Reload>0?Gold:lit==Red?Red:side);
    }
}
