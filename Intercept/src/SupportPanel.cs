namespace CadDustLab;

internal static partial class WorldArt
{
    // Reuse the silhouettes and colours of the actual drops. Project once
    // for the menu, independently of the current player's camera.
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<(int Slot,bool East),ScreenPolygon[]> CargoCards=new();
    private static ScreenPolygon[] CargoProfile((int Slot,bool East) key)
    {
        var sight=new V(-.91,.54,.43).Unit;
        var model=new Mesh(sight*470,-5840);
        if(key.Slot==7)
        {
            DrawCruiser(model,AirFrame.At(default,0,0,0),key.East,0,false,false,null,true);
            return KitArt.Profile(model.Sorted(true),sight,150,62);
        }
        if(key.Slot==2)DrawEmplacement(model,default,key.East,0,1,Banner.Color(key.East),false,true);
        else DrawKit(model,default,key.Slot==3,4,key.Slot==3?0xFF695E:0xFFD055,true,false);
        return KitArt.Profile(model.Sorted(),sight,132,72);
    }
    internal static void CargoCard(List<ScreenPolygon> list,int slot,bool east,double x,double y,double scale)
    {
        if(slot==1)KitArt.Model(list,WeaponMesh.Icebreaker,x,y,scale*.76,0,east);
        else KitArt.Place(list,CargoCards.GetOrAdd((slot,east),CargoProfile),x,y,scale);
    }
}

internal static class SupportPanel
{
    private const int Base=0x081521,Surface=0x13273A,Edge=0x304A60,Ink=0xF1F8FF,
        Muted=0xABBDD0,Mint=0x67F4D6,Gold=0xFFDA76,Coral=0xFF916A;
    private const int Width=566;
    private static (int X,int Y,int Height) Cell(int slot,bool west)
    {
        bool paid=slot is >=1 and <=4;
        int rows=paid&&!west?2:1;
        int row=paid?slot*rows:slot==0?1:slot-3;
        return (paid?-582:16,254-142*row,142*rows-10);
    }
    internal static int Hit(V pt,bool west)
    {
        for(int slot=1;slot<=7;slot++)
        {
            if(!west&&slot is 3 or 4)continue;
            var (x,y,h)=Cell(slot,west);
            if(pt.X>=x&&pt.X<x+Width&&pt.Y>=y&&pt.Y<y+h)return slot;
        }
        return 0;
    }
    private static void Scanner(List<ScreenPolygon> list,V p,double time,int color)
    {
        V Rim(double a,double r)=>p+new V(Math.Sin(a)*r,Math.Cos(a)*r,0);
        void Line(V a,V b,int c)=>DraftGeometry.AddLine(list,a,b,c,2);
        for(int j=0;j<24;j++)
        {
            double a=j*Math.Tau/24,b=(j+1)*Math.Tau/24;
            Line(Rim(a,24),Rim(b,24),color);
            if(j%2==0)Line(Rim(a,14),Rim(b,14),color);
        }
        Line(p,Rim(time*2.7,23),color);
        PortHud.Box(list,p.X-3,p.Y-3,6,6,color);
    }
    internal static void Draw(List<ScreenPolygon> list,List<ScreenLabel> labels,CombatSnapshot g)
    {
        var p=g.Calls;
        bool east=g.PlayerTeam==Team.CT;
        string L(string a,string b)=>g.Language.Pick(a,b);
        void R(double x,double y,double w,double h,int c)=>PortHud.Box(list,x,y,w,h,c);
        void T(int x,int y,string text,int size,int c=Ink)=>labels.Add(new(new(x,y,90),text,size,c));
        int hot=Hit(p.Pointer,!east);
        R(-612,-390,1224,782,Base);
        R(-612,387,1224,5,Banner.Color(east));
        T(-582,330,L("ПОЛЕВАЯ ПОДДЕРЖКА","FIELD SUPPORT"),31);
        T(331,335,L("Q    /    ЗАКРЫТЬ","Q    /    CLOSE"),18,Muted);
        R(-582,307,1164,2,Edge);
        Resources.Icon(list,Resources.Cash,-565,278,13);
        T(-535,267,L("ЗА ВЛИЯНИЕ","INFLUENCE"),22,Gold);
        T(-186,267,p.Budget.Available+L(" ВЛ"," INF"),22,Gold);
        T(16,267,L("СЕРИЯ УСТРАНЕНИЙ","KILL STREAK"),22,Mint);
        T(358,267,p.Run.ToString(),22,Mint);
        for(int j=0;j<7;j++)R(412+j*25,271,19,10,CallRules.Progress(p.Run)>j?Mint:Edge);
        for(int slot=0;slot<=7;slot++)
        {
            if(east&&slot is 3 or 4)continue;
            var (x,y,h)=Cell(slot,!east);
            int cost=CallRules.Price(slot),wait=p.Budget.Wait(slot);
            bool carried=slot==1&&p.Carried;
            bool paid=cost>0,hover=slot!=0&&slot==hot;
            int need=slot==0?CallRules.ScanAt:slot==7?CallRules.CruiserAt:CallRules.StrikeAt;
            bool ready=paid?carried||cost<=p.Budget.Available&&wait==0:slot==0?p.Radar.Online:
                (p.Tickets&(slot==7?CallRules.CruiserPass:CallRules.StrikePass))!=0;
            bool command=slot==7&&g.Cruiser is {} ship&&ship.Commandable(east?-1:1,g.Time);
            bool busy=slot==7&&g.Cruiser!=null&&!command;
            ready|=command;
            int tint=paid?Gold:Mint,accent=ready&&!busy?tint:Muted;
            R(x,y,Width,h,hover?accent:Edge);
            R(x+2,y+2,Width-4,h-4,hover?0x1D3A50:Surface);
            if(ready&&!busy)R(x,y,4,h,tint);
            if(slot!=0)
            {
                R(x+19,y+h-49,34,33,ready?tint:Edge);
                T(x+30,y+h-43,slot.ToString(),20,ready?Base:Ink);
            }
            else Scanner(list,new(x+39,y+h-37,0),g.Time,accent);
            T(x+71,y+h-43,CallRules.Name(slot,east,g.Language).ToUpperInvariant(),22);
            T(x+438,y+h-41,carried?L("В РАНЦЕ","PACKED"):paid?cost+L(" ВЛ"," INF"):command?L("ПРИКАЗ","ORDER"):L("СЕРИЯ ","STREAK ")+need,17,accent);
            string detail=slot switch
            {
                0=>L("Обзор карты на 3 с каждые 12 с","Full map for 3 s every 12 s"),
                1=>carried?L("ПКМ   Захват цели     ЛКМ   Пуск","RMB   Lock on     LMB   Launch"):
                    L("ЛКМ   Сброс капсулы    E   Подобрать","LMB   Drop pod    E   Pick up"),
                2=>east?L("Автоогонь   /   90 зарядов   /   50 с","Automatic   /   90 shots   /   50 s"):
                        L("E   Занять   /   90 зарядов","E   Operate   /   90 shots"),
                3=>L("4 заряда по 50 здоровья","4 uses of 50 health"),
                4=>L("4 заряда по 2 магазина","4 uses of 2 magazines"),
                5=>L("Круг радиусом 7 м   /   7 зарядов","7 m radius   /   7 charges"),
                6=>L("Полоса 7 м   /   длина 8–36 м","7 m lane   /   8–36 m long"),
                _=>command?L("Указать новый район патруля","Choose a new patrol area"):
                    L("Патруль 36 с   /   приоритет 25 м","36 s patrol   /   25 m priority")
            };
            T(x+20,y+54,detail,17);
            string status;
            if(paid)
            {
                if(east)WorldArt.CargoCard(list,slot,true,x+280,y+143,1.76);
                else WorldArt.CargoCard(list,slot,false,x+471,y+48,slot==2?.96:.9);
                status=carried?L("ДОСТАТЬ","EQUIP"):wait>0?L("ПОВТОР ЧЕРЕЗ ","READY IN ")+wait+L(" с"," s"):
                    !ready?L("НЕ ХВАТАЕТ ","NEED ")+(cost-p.Budget.Available)+L(" ВЛ"," INF"):
                    L("ОПЛАТА ПРИ СБРОСЕ","CHARGED ON DROP");
            }
            else
            {
                if(slot is 5 or 6)StrikeScreen.Symbol(list,new V(x+490,y+48,0),slot==6,accent);
                if(slot==7)WorldArt.CargoCard(list,7,east,x+474,y+47,1.04);
                status=command&&g.Cruiser is {} active?L("СМЕНИТЬ КУРС   /   ","SET COURSE   /   ")+active.Hull+" HP":
                    busy&&g.Cruiser is {} c?L("ЗАНЯТО    ","BUSY    ")+Math.Ceiling(c.Remaining(g.Time))+L(" с"," s")+
                        (ready?L("   /   ВЫЗОВ СОХРАНЁН","   /   REWARD HELD"):""):
                    !ready?L("ОСТАЛОСЬ   ","TO GO   ")+CallRules.Until(p.Run,need):
                    slot==0?p.Radar.Scanning?L("СКАНИРОВАНИЕ","SCANNING"):
                        L("ДО ИМПУЛЬСА   ","NEXT SWEEP   ")+Math.Ceiling(p.Radar.Next)+L(" с"," s"):
                    hover?L("ВЫБРАТЬ ЦЕЛЬ","SELECT TARGET"):L("ГОТОВО","READY");
            }
            int count=slot==7?p.Cruisers:slot is 5 or 6?p.Strikes:0;
            if(count>0)status+="   × "+count;
            T(x+20,y+18,status,16,paid&&!ready?Coral:accent);
        }
        T(-580,-361,L("ПКМ   Отмена без оплаты","RMB   Cancel without charge"),17,Muted);
        T(18,-361,L("Цикл 7   /   Обстрел общий для 5 и 6","Every 7 kills   /   5 and 6 share a strike"),17,Muted);
        Shop.Pointer(list,p.Pointer);
    }
}
