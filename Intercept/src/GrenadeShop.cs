namespace CadDustLab;

public sealed partial class Combat
{
    private void OpenGrenadeShop()
    {
        if(!CanBuy||Driving||Infiltrator||InSupport||DroppingTube)return;
        grenadeShop=true;browseGrenade=selectedGrenade;grenadeUnits=Math.Max(1,grenadeCount);
        noticeUntil=0;Cue(Sound.Panel);
    }
    private void GrenadeShopKey(int key)
    {
        if(key is 'B' or 27){CloseMenu();return;}
        if(key is 'G' or '0'){grenadeShop=false;return;}
        if(key is >=Shop.Tab and <Shop.Tab+6)
        {
            grenadeShop=false;
            int tab=key-Shop.Tab;
            precisionMenu=tab==4;Menu=tab==5?5:Math.Min(4,tab+1);return;
        }
        if(key is >= '1' and <= '3')
        {browseGrenade=(Payload)(key-'1');noticeUntil=0;Cue(Sound.Panel);return;}
        if(key is Shop.Less or Shop.More or 37 or 39)
        {
            grenadeUnits=Math.Clamp(grenadeUnits+(key is 37 or Shop.Less?-1:1),Math.Max(1,grenadeCount),Payloads.Limit);
            noticeUntil=0;return;
        }
        if(key!=13||!CanBuy||Infiltrator||Driving||InSupport||DroppingTube)return;
        int amount=Math.Max(0,grenadeUnits-grenadeCount)*(Progression?Payloads.FieldPrice:Payloads.CreditPrice);
        if(amount>0)
        {
            if(Progression)
            {
                if(!Pay(home,Purchase.Grenades,amount,item:(int)browseGrenade,automatic:false))
                {Show("Недостаточно свободного влияния","Insufficient available influence");return;}
                Cue(Sound.Buy);
            }
            else if(!Spend(amount,"гранаты"))return;
        }
        selectedGrenade=browseGrenade;grenadeCount=Math.Max(grenadeCount,grenadeUnits);
        CloseMenu();
        string name=Payloads.Name(selectedGrenade,!Demolition&&Side<0,Language);
        Show("Гранаты   "+name+" × "+grenadeCount,"Grenades   "+name+" × "+grenadeCount);
    }
}

internal static partial class Shop
{
    internal const int Less=0x5050,More=0x5051;
    internal static int GrenadeAt(V p)
    {
        bool In(double x,double y,double w,double h)=>p.X>=x&&p.Y>=y&&p.X<x+w&&p.Y<y+h;
        for(int i=0;i<6;i++)if(In(-748+173*i,244,168,48))return Tab+i;
        if(In(313,244,435,48))return 'G';
        for(int i=0;i<3;i++)if(In(-748+i*505,-180,486,399))return '1'+i;
        if(In(-748,-304,65,84))return Less;
        if(In(-530,-304,65,84))return More;
        if(In(307,-305,441,86))return 13;
        if(In(-748,-408,189,63))return 'B';
        if(In(-547,-408,189,63))return '0';
        return 0;
    }

    private static void DrawGrenadeShop(List<ScreenPolygon> list,List<ScreenLabel> labels,CombatSnapshot game)
    {
        const int bg=0x091521,well=0x0C1E2C,slate=0x132637,over=0x23455A,soft=0xA6BFD1,mint=0x64EED2,ink=0xEDF6FF,gold=0xFFCE72;
        string L(string a,string b)=>game.Language.Pick(a,b);
        void R(double x,double y,double w,double h,int c)=>PortHud.Box(list,x,y,w,h,c);
        void T(double x,double y,string value,double size=19,int c=ink,double max=900)
        {
            if(value.Length>0)labels.Add(new(new V(x,y,90),value,Math.Min(size,max*1.52/value.Length),c));
        }
        int hover=GrenadeAt(game.ShopPointer);
        var chosen=game.ShopGrenade!.Value;
        bool east=Armory.Machine(game),credits=game.Bomb.Enabled;
        int current=game.BeltGrenades.Count,total=game.ShopUnits;
        int price=credits?Payloads.CreditPrice:Payloads.FieldPrice;
        int due=Math.Max(0,total-current)*price;
        string unit=credits?L(" кр."," CR"):L(" ВЛ"," INF");
        R(-800,-450,1600,900,bg);
        R(-748,376,47,8,mint);R(-692,376,16,8,0xFF8559);
        T(-748,307,L("ГРАНАТЫ","GRENADES"),39);
        T(-285,321,L("На поясе","Equipped"),17,soft);
        T(-135,316,Payloads.Name(game.BeltGrenades.Kind,east,game.Language)+"  × "+current,24,ink);
        T(331,348,credits?L("ЛИЧНЫЙ СЧЁТ","PERSONAL WALLET"):L("ВЛИЯНИЕ","INFLUENCE"),16,soft);
        T(329,301,(credits?game.Money:game.Field.Budget)+unit,32,gold);
        string[] tabs={L("Пистолеты","Pistols"),L("Дробовики","Shotguns"),L("ПП","SMGs"),L("Штурмовые","Assault"),L("Снайперские","Precision"),L("Тяжёлое","Heavy")};
        for(int i=0;i<6;i++)
        {
            int x=-748+i*173;
            R(x,244,168,48,hover==Tab+i?over:slate);T(x+14,260,tabs[i],17,soft);
        }
        R(313,244,435,48,mint);ToolHud.Icon(list,3,342,268,16,bg,mint,east);
        T(372,260,L("G   Гранаты","G   Grenades"),18,bg);
        for(int i=0;i<3;i++)
        {
            var kind=(Payload)i;
            int x=-748+i*505,tint=Payloads.Color(kind,east);
            bool on=chosen==kind;
            R(x,-180,486,399,on?0x1C4047:hover=='1'+i?over:slate);
            R(x,214,486,5,on?mint:tint);
            R(x+12,-65,462,218,well);
            for(int j=1;j<=9;j++)R(x+12+j*46,-65,1,218,0x112A3A);
            for(int j=1;j<=4;j++)R(x+12,-65+j*44,462,1,0x112A3A);
            T(x+20,175,(i+1).ToString("00"),17,soft);
            T(x+78,170,Payloads.Name(kind,east,game.Language),26,on?mint:ink);
            if(on)CommandScreen.Glyph(list,DeskGlyph.Ready,x+449,183,mint,14);
            list.AddRange(GrenadePanel(kind,east));
            T(x+23,-108,Payloads.Tag(kind,game.Language),20,tint);
            T(x+310,-108,(Payloads.Radius(kind)/36).ToString("0.#")+L(" м радиус"," m radius"),16,soft);
            T(x+23,-151,Payloads.Detail(kind,game.Language),17,ink,442);
        }
        R(-748,-304,65,84,hover==Less?over:slate);R(-530,-304,65,84,hover==More?over:slate);
        T(-725,-276,"−",31,total>Math.Max(1,current)?mint:soft);
        T(-510,-276,"+",31,total<Payloads.Limit?mint:soft);
        T(-652,-277,total+" / "+Payloads.Limit,31);
        T(-427,-249,L("Ещё одна  ","One more  ")+price+unit,20,gold);
        T(-427,-289,L("Смена типа без доплаты","Change type at no cost"),17,soft);
        R(307,-305,441,86,hover==13?0xA1FFED:mint);
        T(333,-272,due>0?L("Взять за ","Buy for ")+due+unit:L("Применить","Equip"),23,bg);
        T(643,-270,"ENTER",18,bg);
        R(-748,-408,189,63,hover=='B'?over:slate);R(-547,-408,189,63,hover=='0'?over:slate);
        T(-722,-383,L("B    Закрыть","B    Close"),18,soft);T(-520,-383,L("0    Назад","0    Back"),18,soft);
        T(-322,-383,game.Notice.Length>0?game.Notice:
            L("G   Достать     ЛКМ   Подготовить и отпустить     ПКМ   Убрать до взведения",
              "G   Equip     LMB   Hold to prepare and release to throw     RMB   Holster before arming"),18,game.Notice.Length>0?gold:soft,1059);
        Pointer(list,game.ShopPointer);
    }

    private static readonly System.Collections.Concurrent.ConcurrentDictionary<(Payload Kind,bool East),ScreenPolygon[]> grenades=new();
    private static ScreenPolygon[] GrenadePanel(Payload kind,bool east)=>grenades.GetOrAdd((kind,east),static key=>
    {
        int n=(int)key.Kind;
        var card=WorldArt.FieldGearProfile(4+n,key.East,362,202,2);
        foreach(var face in card)
            for(int i=0;i<face.Points.Length;i++)face.Points[i]+=new V(-505+n*505,44,0);
        return card;
    });
}
