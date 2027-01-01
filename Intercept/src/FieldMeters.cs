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
        internal void Value(int right,int y,string text,int height,int color)=>
            Say(right-text.Length*height*.61,y-height*.42,text,height,color);
        internal void Panel(int x,int y,int width,int height,bool right)
        {
            int l=x,r=x+width,t=y+height;
            V[] p=right?new V[]{new(l,y,0),new(r,y,0),new(r,t,0),new(l+9,t,0),new(l,t-9,0)}:
                new V[]{new(l,y,0),new(r,y,0),new(r,t-9,0),new(r-9,t,0),new(l,t,0)};
            list.Add(new(p,Night){Opacity=226});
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
        int top=duel?-364:-337;
        g.Panel(-780,-425,186,top+425,false);
        g.Box(-780,-425,3,top+425,hp);
        int y=top-18;
        g.Box(-762,y-9,6,18,hp);g.Box(-768,y-3,18,6,hp);
        g.Bar(-741,y-4,85,game.Health/(double)(!duel&&game.PlayerTeam==Team.CT&&suit==2?Combat.InterceptorLife:100),5,hp);
        g.Value(-606,y,game.Health.ToString(),21,hp);
        y-=27;
        int charge=game.Armor>0?Blue:Ash;
        if(duel)g.Vest(-759,y,charge);else g.Shield(-759,y,charge);
        g.Bar(-741,y-4,85,game.Armor/(double)Math.Max(1,capacity),capacity>=160?8:5,charge);
        g.Value(-606,y,game.Armor.ToString(),20,charge);
        if(duel)return;
        y-=26;
        g.Vest(-759,y,Gold);
        string kind=suit switch{
            2=>L("Тяжёлая","Heavy"),1=>L("Средняя","Medium"),3=>L("Призма","Prism"),_=>L("Лёгкая","Light")};
        g.Say(-741,y-6,kind,14,Gold);
        for(int i=0;i<3;i++)
        {
            int x=-678+i*9;
            g.Shape(i<=(suit==3?0:suit)?Gold:Rail,x,y-5,x+5,y-5,x+9,y+5,x+4,y+5);
        }
        g.Value(-606,y,plate+"%",16,Gold);
        if(game.Turbines is not {Fitted:true} jet||game.Dead||game.Drive.Active)return;
        int signal=jet.Charge<.08?Red:jet.Burning?Gold:Mint;
        g.Panel(-780,-297,186,57,false);
        int pulse=jet.WaitForPulse>0?Gold:jet.Armed?Mint:Blue;
        for(int i=0;i<2;i++)
        {
            int x=-770+12*i;
            g.Shape(signal,x,-261,x,-252,x+3,-248,x+8,-248,x+8,-261);
            g.Shape(signal,x,-263,x+8,-263,x+4,-269);
        }
        string state=jet.Release?L("Отпусти пробел","Release Space"):jet.Burning?L("ТЯГА","THRUST"):
            jet.Charge>=1?L("Ранец","Jet pack"):jet.Grounded?L("Заряд","Charge"):L("Снижение","Coasting");
        g.Say(-741,-260,state,15,signal);
        if(!jet.Release)g.Value(-606,-254,(jet.Charge*JumpPack.Capacity(jet.Modules)).ToString("0.0")+L(" с"," s"),15,Ink);
        g.Box(-741,-271,134,5,Rail);
        if(jet.Charge>0)g.Box(-741,-271,134*jet.Charge,5,signal);
        for(int j=0;j<2;j++)
        {
            int k=-279-5*j;
            g.Shape(pulse,-770,k,-760,k-3,-750,k,-750,k-3,-760,k-6,-770,k-3);
        }
        g.Say(-741,-291,L("Волна","Pulse"),14,pulse);
        g.Value(-606,-285,jet.WaitForPulse>0?jet.WaitForPulse.ToString("0.0")+L(" с"," s"):
            jet.Armed?L("Спуск","Dive"):jet.Grounded?L("Готова","Ready"):L("От 3 м","3 m min"),14,Ink);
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
    // Slots grow vertically along the screen edge. Both grips must stay in
    // view even when weapon #2, a launcher and the jet gauges are all active.
    internal static int SupportRow(CombatSnapshot game)=>
        -354+(game.Arm.Active?63:0)+(game.Calls.Carried?33:0)+
        (game.Weapon.Shape=="flare"?45:(game.Modules&Module.Arc)==0?0:game.ArcMode?48:30);

    internal static void Supply(List<ScreenPolygon> shapes,List<ScreenLabel> labels,CombatSnapshot game)
    {
        var g=new InkLayer(shapes,labels);
        string L(string a,string b)=>game.Language.Pick(a,b);
        bool blade=game.Weapon.Shape=="knife",prism=game.Pilot.Suit==3,machine=Armory.Machine(game);
        int side=machine?Banner.Machine:Banner.Human;
        if(game.Disrupted>0)g.Say(-164,-197,L("ЗАМЕДЛЕНИЕ  ·  СБОЙ ПРИЦЕЛА   ","SLOWED  ·  AIM DISRUPTED   ")+game.Disrupted.ToString("0.0"),18,Gold);
        if(!prism)
        {
            int grenade=game.HasOrb?Payloads.Color(game.BeltGrenades.Kind,machine):Ash;
            int y=game.Bomb.Enabled?-343:-316;
            g.Panel(-780,y-16,89,32,false);
            g.Box(-773,y-10,20,20,grenade);
            g.Say(-768,y-6,"G",15,Night);
            g.Grenade(-734,y-2,grenade);
            g.Value(-700,y,game.BeltGrenades.Count.ToString(),18,grenade);
        }
        int shots=game.Ammo;
        int capacity=Mounts.Capacity(game.Weapon,game.Modules);
        int lit=game.Reload>0?Gold:shots<=Math.Max(1,capacity*.18)?Red:Ink;
        string model=prism?Combat.EdgeName(game.EdgeKit,game.Language):
            game.Hidden?L("Убрано","Holstered"):blade?machine?L("Клинки","Blades"):L("Нож","Knife"):Armory.Name(game.Weapon,machine);
        g.Panel(579,-425,201,67,true);
        g.Box(777,-425,3,67,side);
        int binding=game.Belt.Index(game.Weapon.Id);
        if(!game.Bomb.Enabled&&!prism&&binding>=0)
        {
            g.Box(592,-382,20,18,side);
            g.Say(598,-380,binding.ToString(),15,Night);
            g.Say(620,-379,model,Math.Min(16,234d/Math.Max(1,model.Length)),Ink);
        }
        else g.Say(592,-380,model,16,Ink);
        if(prism||blade||game.Hidden)
        {
            if(prism)g.Say(592,-411,L("1–3   Сменить модуль","1–3   Change kit"),14,Mint);
            else if(!game.Hidden)
            {
                g.Shape(side,592,-408,713,-396,727,-399,713,-404,618,-413);
                g.Box(720,-413,4,22,side);g.Box(724,-406,40,9,Ash);
            }
            return;
        }
        g.Say(592,-410,shots.ToString("00"),28,lit);
        g.Shape(Rail,655,-409,658,-409,667,-387,664,-387);
        g.Say(676,-408,game.Reserve.ToString(),20,game.Reserve==0?Red:Ash);
        for(int i=0;i<3;i++)
        {
            int x=738+10*i;
            g.Box(x,-405,6,9,side);g.Box(x,-408,6,2,side);
            g.Shape(side,x,-395,x+3,-390,x+6,-395);
        }
        double level=game.Reload>0?game.Reload:shots/(double)Math.Max(1,capacity);
        g.Bar(592,-421,172,level,game.Reload>0?1:Math.Clamp(capacity,1,15),game.Reload>0?Gold:lit==Red?Red:side);
        int row=-354;
        if(game.Arm is { Active:true } arm)
        {
            string armLabel=arm.Precision?L("Прицел","Sight"):arm.Left==null?L("Силовой кулак","Power fist"):
                Armory.Name(WeaponMesh.Resolve(arm.Left),machine);
            int tone=arm.Load>0?Gold:arm.Ammo==0&&arm.Left!=null?Red:side;
            g.Panel(579,row,201,59,true);
            g.Box(777,row,3,59,tone);
            g.Box(592,row+34,38,19,tone);g.Say(598,row+37,L("ПКМ","RMB"),14,Night);
            g.Say(637,row+37,armLabel,Math.Min(15,207d/armLabel.Length),Ink);
            if(arm.Left!=null)
            {
                g.Say(592,row+12,arm.Ammo.ToString("00"),22,arm.Ammo==0?Red:Ink);
                g.Say(644,row+13,"/ "+arm.Supply,17,Ash);
            }
            else if(!arm.Precision)g.Say(592,row+14,arm.Wait>0?arm.Wait.ToString("0.0")+L(" с"," s"):L("Готов","Ready"),16,arm.Wait>0?Gold:Mint);
            g.Box(743,row+11,21,18,Rail);g.Say(749,row+13,"Z",15,Ink);
            double fill=arm.Load>0?arm.Load:arm.Left==null?1-arm.Wait/.84:
                arm.Ammo/(double)Math.Max(1,Mounts.Capacity(WeaponMesh.Resolve(arm.Left),arm.Parts));
            g.Bar(592,row+3,172,fill,arm.Left!=null&&arm.Load<=0?9:1,tone);
            row+=63;
        }
        if(game.Calls.Carried)
        {
            g.Panel(579,row,201,29,true);
            g.Box(592,row+5,20,19,Gold);g.Say(597,row+8,"X",15,Night);
            g.Say(620,row+8,machine?"RIFT":L("Ледокол","Icebreaker"),15,Ink);
            g.Value(764,row+15,"1",17,Gold);
        }
    }
}
