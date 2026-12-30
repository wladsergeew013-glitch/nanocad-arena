namespace CadDustLab;

internal static partial class CommandScreen
{
    internal static string ExitLabel(CombatSnapshot g,int selection)=>selection switch
    {
        0=>g.Language.Pick("Тыл базы","HQ"),
        5=>g.Economy.Home.East?g.Language.Pick("Мини-завод","Assembly plant"):g.Language.Pick("Капсула","Drop pod"),
        _=>g.Language.Pick("Точка ","Point ")+(char)('A'+Sector.SpawnSite(selection))
    };
    private static (int X,int Y,int Span) SpawnButton(int i,bool east)=>east?
        (85+(i==5?334:0),52,326):(85+i%3*223,92-i/3*70,215);
    internal static int SpawnHit(V p,bool east)
    {
        for(int i=0;i<6;i++)
        {
            if(east&&i is >=1 and <=4)continue;
            var (x,y,w)=SpawnButton(i,east);
            if(p.X>=x&&p.X<x+w&&p.Y>=y&&p.Y<y+62)return i;
        }
        return -1;
    }
    internal static int KitAt(V p)
    {
        if(p.Y< -119||p.Y>=-51||p.X<85||p.X>=745)return -1;
        int x=(int)(p.X-85);
        return x%167<159?x/167:-1;
    }
    internal static bool LaunchAt(V p,bool waiting)=>p.X>=85&&p.X<(waiting?375:745)&&p.Y>=-303&&p.Y< -224;
    internal static bool RescueAt(V p)=>p.X>=386&&p.X<737&&p.Y>=-296&&p.Y< -231;
    private static void DrawDeployment(CombatSnapshot g,List<ScreenPolygon> shapes,List<ScreenLabel> labels)
    {
        string L(string a,string b)=>g.Language.Pick(a,b);
        void R(double x,double y,double w,double ht,int c)=>PortHud.Box(shapes,x,y,w,ht,c);
        void T(double x,double y,string text,double size=17,int c=ink)=>labels.Add(new(new(x,y,90),text,size,c));
        var h=g.Economy.Home;var front=g.Front;var p=front.Pointer;
        T(91,254,g.MatchClock(),20,ink);
        T(301,254,L("ТОЧКИ","SITES"),16,soft);
        T(442,254,L("В СТРОЮ","ACTIVE"),16,soft);
        T(617,254,L("ПОТЕРИ","LOSSES"),16,soft);
        for(int i=0;i<2;i++)
        {
            bool east=i!=0;
            int y=218-i*32;
            var team=g.Strength(east);
            int color=east?cold:hot;
            R(91,y-1,5,21,color);
            T(110,y,g.Language.Faction(east),19,color);
            T(312,y,g.Sectors.Count(s=>s.Owner==(east?-1:1))+" / "+Sector.Count,18);
            T(464,y,(team.Foot+team.Pilots)+" / "+team.Count,18);
            T(638,y,g.Scores.Where(row=>row.IsCt==east).Sum(row=>row.Deaths).ToString(),18);
        }
        R(85,168,660,2,raised);
        int hit=SpawnHit(p,h.East);
        for(int i=0;i<6;i++)
        {
            if(h.East&&i is >=1 and <=4)continue;
            var (x,y,w)=SpawnButton(i,h.East);
            bool ok=(front.Available&(1<<i))!=0,on=front.Selected==i;
            R(x,y,w,62,on?0x2C4E63:i==hit?0x28455B:raised);
            if(on)R(x,y,4,62,gold);
            Glyph(shapes,ok?DeskGlyph.Ready:DeskGlyph.Locked,x+w-21,y+44,on?gold:ok?cold:soft,9);
            T(x+14,y+35,i+"   "+ExitLabel(g,i),18,on?gold:ink);
            string status=ok?L("Доступно","Ready"):L("Закрыто","Blocked");
            if(!ok&&i is >=1 and <=4)
            {
                var site=g.Sectors[Sector.SpawnSite(i)];
                status=site.Contested?L("Спорная","Contested"):
                    site.Owner==0?L("Нейтральна","Neutral"):
                    site.Owner<0?L("У противника","Enemy held"):L("Небезопасно","Unsafe");
            }
            T(x+14,y+10,status,15,ok?cold:soft);
            if(!h.East&&i==5)
            {
                Resources.Price(g,shapes,labels,x+134,y+9,Combat.Fare);
            }
        }
        if(!h.East)
        {
            int face=g.Field.Armored?0x2C4E63:OverSupport(p)?raised:card;
            R(85,-35,660,47,face);
            T(101,-19,g.Field.Armored?L("X   Убрать поддержку","X   Remove escort"):L("X   Поддержка капсулы","X   Add pod escort"),17,g.Field.Armored?gold:soft);
            Resources.Price(g,shapes,labels,408,-19,Combat.GuardFee,Combat.GuardPower,size:17);
        }
        else T(98,-9,L("Возврат на базе или у действующего мини-завода","Return at HQ or an active assembly plant"),17,soft);
        for(int i=0;i<4;i++)
        {
            int x=85+167*i;
            bool on=i==front.ClassId,over=KitAt(p)==i;
            int face=on?cold:over?0x2C4E63:raised;
            R(x,-119,159,68,face);
            if(i<3)ToolHud.Icon(shapes,i,x+131,-74,15,on?bg:cold,face,h.East);
            else Glyph(shapes,DeskGlyph.Kit,x+131,-74,on?bg:cold);
            T(x+12,-78,(i+6).ToString(),16,on?bg:soft);
            T(x+12,-105,Combat.ClassName(g.Language,i,h.East),17,on?bg:ink);
        }
        bool legal=(front.Available&(1<<front.Selected))!=0;
        bool pod=front.Selected==5&&!h.East,queued=g.BoardingUnit>0;
        bool ready=!queued&&g.Support.Respawn<=0&&legal;
        string detail=queued?L("Бронь    ","Reserved    ")+Combat.ChassisName(g.BoardingUnit,h.East,g.Language):
            front.Issue.Length>0?front.Issue:ExitLabel(g,front.Selected)+(pod?(front.Pinned?L("    /    Метка закреплена","    /    Site pinned"):L("    /    По курсору","    /    At pointer")):
            L("    /    Без затрат","    /    Free"));
        T(96,-159,detail,Math.Min(18,980d/Math.Max(1,detail.Length)),queued||!legal?gold:ink);
        string info=pod?L("Время полёта   3 с","Flight time   3 s"):L("Выбранный набор","Selected kit")+"   "+Combat.ClassName(g.Language,front.ClassId,h.East);
        T(96,-194,info,16,soft);
        T(611,-194,g.Pilot.XP+" XP",17,gold);
        bool showAid=g.Support.Respawn>0;
        R(85,-303,showAid?290:660,79,ready?cold:raised);
        if(showAid)
        {
            R(85,-303,290*Math.Clamp(1-g.Support.Respawn/10,0,1),5,cold);
            AidHud.Card(shapes,labels,g,true);
        }
        Glyph(shapes,showAid?DeskGlyph.Timer:ready?DeskGlyph.Ready:DeskGlyph.Locked,112,-264,ready?bg:soft);
        T(141,-271,showAid?L("Выход через  ","Deploy in  ")+Math.Ceiling(g.Support.Respawn)+L(" с"," s"):
            queued?L("Место зарезервировано","Seat reserved"):ready?L("ENTER    Высадиться","ENTER    Deploy"):L("Выберите доступную точку","Select an available site"),21,ready?bg:soft);
    }
}
