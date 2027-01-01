using System.Diagnostics;
namespace CadDustLab;

// Navigation owns its loadout and clock. No live match, wallet or campaign
// state is written from a preview. Both game hosts use this exact tree.
internal sealed partial class ModelGallery
{
    private enum Page { Infantry, Fleet, Arms, Faction, Armor, Families, Arsenal, Animation, Falls, Chassis, Slots, Parts, Samples, Edges }
    private readonly Stack<(Page Page,int Row)> path=new();
    private Page root,page;
    private readonly record struct Row(string Title,string Value="",Page? Child=null,int Id=0,bool Chosen=false);
    private static double Now=>Stopwatch.GetTimestamp()/(double)Stopwatch.Frequency;
    private readonly UiLanguage language;
    private Scene? scene;
    private PortColumn? column;
    private readonly int[] selection={1,1,0,0,0};
    private readonly Rig[] rigs=Enumerable.Range(0,8).Select(i=>i==3?Rig.StandardArms:new Rig(new(0,1),new(1,1),
        i%4==0?default:new(2,1),i%4==3?new(3,1):default,default)).ToArray();
    private int edge;
    private bool swinging;
    private int tab,weapon=Array.FindIndex(Combat.Catalog,w=>w.Id=="aug"),family=3,focus,slot;
    private bool east,paused,slow,walking=true,mounted;
    internal V? Hover {get;set;}
    private double angle=.62,tilt=.21,zoom=1,last=Now,elapsed,next;
    private bool changed=true;
    internal bool Due=>changed||!paused&&Now>=next;
    private string L(string a,string b)=>language.Pick(a,b);
    private int Unit=>selection[1]==4?Titan.Model(east):selection[1]+1;
    private bool Blade=>east&&selection[0]==3&&root==Page.Infantry;
    private WeaponSpec Kit=>Blade?Combat.Kits["knife"]:Combat.Catalog[weapon];
    private string MainName(int kind)
    {
        if(Titan.Is(Unit))return Titan.Primary(east,language);
        if(Rig.Bastion(Unit,east))return Rig.Name(1,Gear.Left.Kind,4,language)+"  /  "+Rig.Name(2,Gear.Right.Kind,4,language);
        int sample=GalleryMesh.Sample(Unit,east,kind);
        return (sample<0?"":GalleryMesh.Name(sample)+"   ")+Rig.Name(0,kind,Unit,language,east);
    }
    private int PreviousSample;
    private int SampleId=>selection[4]+(east?3:0);
    private int RigId=>(east?4:0)+selection[1];
    private Rig Gear=>Titan.Is(Unit)?Titan.Outfitting:rigs[RigId];
    private string Side=>east?L("Коллектив","Collective"):L("Доминион","Dominion");
    private Specialty lightRole;
    private Specialty GalleryRole=>east||selection[0]!=0?Specialty.None:lightRole;
    private int ArmorRow=>GalleryRole switch{Specialty.Medic=>3,Specialty.Engineer=>4,Specialty.Pilot=>5,_=>selection[0]};
    private string ArmorTitle(int row)=>!east&&row>=3?row switch
    {
        3=>L("Лёгкая · Медик","Light · Medic"),
        4=>L("Лёгкая · Инженер","Light · Engineer"),
        _=>L("Лёгкая · Пилот","Light · Pilot")
    }:Suit(row);
    private string Suit(int i)=>i switch{0=>L("Лёгкая","Light"),1=>L("Средняя","Medium"),2=>L("Тяжёлая","Heavy"),_=>L("Призма","Prism")};
    private string Fall(int i)=>i switch{0=>L("Падение","Fall"),1=>L("Критическое","Critical"),2=>L("Взрыв","Blast"),3=>L("Огонь","Heat"),4=>L("Кислота","Acid"),_=>L("Распад","Dissolve")};
    private string Sample(int i)=>i switch{
        0=>L("D12   Спаренный","D12   Twin"),1=>L("C9   Импульсный","C9   Pulse"),2=>L("P8   Зенитный","P8   Air defense"),
        3=>L("K2   Иглы","K2   Needles"),4=>L("K4   Вихрь","K4   Vortex"),5=>L("K7   Разряд","K7   Arc"),_=>L("K8   Веер","K8   Fan")};
    private string Family(int i)=>east&&i<6?Armory.Family(i,language):i switch{0=>L("Пистолеты","Pistols"),1=>L("Дробовики","Shotguns"),2=>L("Пистолеты-пулемёты","Submachine guns"),
        3=>L("Винтовки","Rifles"),4=>L("Снайперские винтовки","Snipers"),5=>L("Тяжёлое оружие","Heavy weapons"),_=>L("Ближний бой","Melee")};
    private static int ClassOf(WeaponSpec w)=>w.Shape=="sniper"?4:w.Category switch{0=>6,5=>5,_=>w.Category-1};
    private string Category(Page p)=>p switch{
        Page.Infantry=>L("Пехота","Infantry"),Page.Fleet=>L("Техника","Vehicles"),Page.Arms=>L("Оружие","Weapons"),
        Page.Faction=>L("Сторона","Faction"),Page.Armor=>L("Броня","Armor"),Page.Families=>L("Вооружение","Weapons"),
        Page.Arsenal=>Family(family),Page.Animation=>L("Анимации","Animations"),Page.Falls=>L("Падения","Falls"),
        Page.Edges=>L("Ближний бой","Melee"),Page.Chassis=>L("Шасси","Chassis"),Page.Slots=>L("Оснащение","Equipment"),
        Page.Parts=>Rig.Socket(slot,Unit,east,language),_=>L("Образцы модулей","Module samples")};
    private string BladeName=>Combat.EdgeName(edge,language);
    private bool CloseWeapon=>Kit.Shape=="knife";
    private string EdgeAction=>!Blade?(east?L("Удар клинками","Blade attack"):L("Удар ножом","Knife attack")):edge switch{0=>L("Двойной удар","Double cut"),1=>L("Выпад","Lunge"),_=>L("Взмах","Sweep")};
    private string ClipName=>tab==3?Fall(selection[3]):CloseWeapon&&swinging?EdgeAction:tab==2&&!CloseWeapon?L("Перезарядка","Reload"):walking?L("Ходьба","Walk"):L("Стойка","Idle");
    private readonly bool leftHand;
    internal ModelGallery(UiLanguage lang,Scene? field=null):this(lang,field,false){}
    internal ModelGallery(UiLanguage lang,Scene? field,bool leftHanded){language=lang;scene=field;leftHand=leftHanded;}
    private Row[] Options()
    {
        Row Open(Page child,string value="")=>new(Category(child),value,child);
        switch(page)
        {
            case Page.Infantry:return new[]{Open(Page.Faction,Side),Open(Page.Armor,ArmorTitle(ArmorRow)),Blade?Open(Page.Edges,BladeName):Open(Page.Families,Armory.Name(Kit,east)),Open(Page.Animation,ClipName)};
            case Page.Fleet:return new[]{Open(Page.Faction,Side),Open(Page.Chassis,Combat.ChassisName(Unit,east,language)),
                Titan.Is(Unit)?new Row(L("Штатные орудия","Fixed weapons"),MainName(0),Id:-1):Open(Page.Slots,MainName(Gear.Main.Kind)),Open(Page.Samples,east?"K2   K4   K7   K8":"D12   C9   P8")};
            case Page.Faction:return new Row[]{new(L("Доминион","Dominion"),Chosen:!east),new(L("Коллектив","Collective"),Id:1,Chosen:east)};
            case Page.Armor:return Enumerable.Range(0,east?4:6).Select(i=>new Row(ArmorTitle(i),Id:i,Chosen:i==ArmorRow)).ToArray();
            case Page.Edges:return Enumerable.Range(0,3).Select(i=>new Row(Combat.EdgeName(i,language),
                i switch{0=>L("Быстрая серия","Quick strikes"),1=>L("Дальний выпад","Long reach"),_=>L("Удар по группе","Area sweep")},Id:i,Chosen:i==edge)).ToArray();
            case Page.Animation:if(CloseWeapon)return new Row[]{new(L("Стойка","Idle"),Id:0,Chosen:tab!=3&&!swinging&&!walking),
                new(L("Ходьба","Walk"),Id:1,Chosen:tab!=3&&!swinging&&walking),
                new(EdgeAction,Blade?BladeName:Armory.Name(Kit,east),Id:2,Chosen:tab!=3&&swinging),Open(Page.Falls,tab==3?Fall(selection[3]):"")};
                return new Row[]{new(L("Стойка","Idle"),Id:0,Chosen:tab==0&&!walking),new(L("Ходьба","Walk"),Id:1,Chosen:tab==0&&walking),
                new(L("Перезарядка","Reload"),L("От первого лица","First person"),Id:2,Chosen:tab==2),Open(Page.Falls,tab==3?Fall(selection[3]):"")};
            case Page.Falls:return Enumerable.Range(0,6).Select(i=>new Row(Fall(i),Id:i,Chosen:tab==3&&selection[3]==i)).ToArray();
            case Page.Chassis:return Enumerable.Range(0,5).Select(i=>new Row(Combat.ChassisName(i==4?Titan.Model(east):i+1,east,language),Id:i,Chosen:selection[1]==i)).ToArray();
            case Page.Slots:return Rig.Sockets(Unit,east).Select(i=>new Row(Rig.Socket(i,Unit,east,language),Rig.Name(i,Gear.At(i).Kind,Unit,language,east),Page.Parts,i)).ToArray();
            case Page.Parts:return Enumerable.Range(0,Rig.Count(slot)).Select(i=>new Row(slot==0?MainName(i):Rig.Name(slot,i,Unit,language,east),Id:i,Chosen:Gear.At(slot).Kind==i)).ToArray();
            case Page.Samples:return Enumerable.Range(0,east?4:3).Select(i=>new Row(Sample(i+(east?3:0)),Id:i,Chosen:selection[4]==i)).ToArray();
            case Page.Arsenal:return Combat.Catalog.Select((w,i)=>(w,i)).Where(x=>ClassOf(x.w)==family)
                .Select(x=>new Row(Armory.Name(x.w,east),Id:x.i,Chosen:x.w.Id==Kit.Id)).ToArray();
            default:return Enumerable.Range(0,7).Select(i=>
                new Row(Family(i),Combat.Catalog.Count(w=>ClassOf(w)==i).ToString(),Page.Arsenal,i,i==ClassOf(Kit))).ToArray();
        }
    }
    private void Root(Page section)
    {
        if(section==Page.Arms&&east&&selection[0]==3)selection[0]=Combat.Catalog[weapon].Category==5?2:1;
        path.Clear();page=root=section;focus=0;View(section==Page.Arms?5:section==Page.Fleet?1:0);
    }
    private void View(int mode)
    {
        if(mode is 4 or 6)
        {
            if(tab!=4||mode==ActiveView){zoom=1;angle=1.04;tilt=.32;}
            mounted=mode==6;tab=4;return;
        }
        tab=mode;zoom=1;elapsed=0;
        angle=tab==5?1.18:tab==1?-.82:.62;tilt=tab==5?.16:tab==3?.36:tab==1?.26:.21;
    }
    private void Back()
    {
        if(!path.TryPop(out var parent))return;
        if(page==Page.Samples)View(1);
        (page,focus)=parent;focus=Math.Min(focus,Options().Length-1);
    }
    private void SetFaction(bool collective)
    {
        if(east!=collective)
        {
            (selection[4],PreviousSample)=(PreviousSample,selection[4]);
            if(tab==4)focus=selection[4];
        }
        east=collective;if(east){lightRole=Specialty.None;if(selection[0]==1&&Kit.Category==5)selection[0]=2;}
        if(!east&&selection[0]==3)selection[0]=Combat.Catalog[weapon].Category==5?2:1;
        if(!Blade&&page==Page.Edges)Back();
        focus=Math.Min(focus,Options().Length-1);
        if(root==Page.Fleet&&tab!=4)View(1);
        if(page==Page.Parts&&!Rig.Sockets(Unit,east).Contains(slot))Back();
    }
    private void Choose(int row)
    {
        var list=Options();if((uint)row>=list.Length)return;
        focus=row;
        var item=list[row];int id=item.Id;
        if(item.Child is {} target)
        {
            path.Push((page,focus));page=target;
            if(page==Page.Arsenal)family=id;
            if(page==Page.Parts)
            {
                slot=id;
                angle=slot switch{1=>-.57,2=>Math.PI+.57,3=>.4,4=>-1.11,_=>-.94};
                tilt=Unit==3&&slot!=3?-.07:slot==3?.6:.27;
                zoom=1;
            }
            if(tab==3&&page!=Page.Animation&&page!=Page.Falls)View(0);
            if(page==Page.Edges){swinging=true;walking=false;elapsed=0;}
            if(page==Page.Falls)View(3);
            if(page==Page.Samples){elapsed=0;View(4);}
            focus=Math.Max(0,Array.FindIndex(Options(),r=>r.Chosen));return;
        }
        switch(page)
        {
            case Page.Faction:SetFaction(id==1);break;
            case Page.Armor:
                lightRole=east?Specialty.None:id switch{3=>Specialty.Medic,4=>Specialty.Engineer,5=>Specialty.Pilot,_=>Specialty.None};
                selection[0]=lightRole==Specialty.None?id:0;
                if(!Combat.SupportsHeavy(east,selection[0])&&Combat.Catalog[weapon].Category==5)weapon=Array.FindIndex(Combat.Catalog,w=>w.Id=="aug");
                break;
            case Page.Edges:edge=id;swinging=true;walking=false;break;
            case Page.Animation:
                walking=id==1;swinging=CloseWeapon&&id==2;
                View(CloseWeapon?(tab==2?2:0):id==2?2:0);break;
            case Page.Falls:selection[3]=id;if(tab!=3)View(3);break;
            case Page.Chassis:selection[1]=id;break;
            case Page.Parts:rigs[RigId]=Gear.With(slot,new(id,1));break;
            case Page.Samples:selection[4]=id;break;
            case Page.Arsenal:
                weapon=id;
                swinging=CloseWeapon;
                if(swinging)walking=false;
                if(Combat.Catalog[id].Category==5&&!Combat.SupportsHeavy(east,selection[0]))selection[0]=2;
                if(tab==3)View(0);
                break;
        }
        elapsed=0;
    }
    private const int SelectRow=0x2000,SelectView=0x2100;
    internal int Hit(double x,double y)
    {
        if(column!=null)return column.Hit(x,y);
        if(studio!=null)return studio.Hit(x,y);
        if(root==Page.Fleet&&page==root&&x>=50&&x<400&&y>=634&&y<694)return 'L';
        if(y>=26&&y<108)
        {
            if(x>=1169&&x<1334)return 'C';
            if(x>=1334&&x<1554)return 'G';
            if(x>=419&&x<1169)return '1'+(int)((x-419)/250);
        }
        if(x>=44&&x<402)
        {
            if((tab==4||root==Page.Arms)&&y>=713&&y<779&&x<392)return 'T';
            if(y>=113&&y<214&&path.Count!=0)
            {
                if(path.Count>1&&y<164&&x<186)return '1'+(int)root;
                return 8;
            }
            if(y>=220&&y<712)
            {
                int i=(int)((y-220)/RowHeight);
                if(i<Options().Length)return SelectRow+i;
            }
        }
        if(y>=145&&y<209&&x>=1495-ViewModes.Length*176&&x<1495)return SelectView+(int)((x-1495+ViewModes.Length*176)/176);
        if(y>=714&&y<=782)
        {
            if(x>=437&&x<562)return 'P';
            if(x>=573&&x<677)return 'Z';
            if(x>=677&&x<=1214)return 0x3000+(int)Math.Clamp(x-687,0,513);
            if(x>=1282&&x<1390)return 0xbc;
            if(x>=1390&&x<=1537)return 0xbe;
        }
        if(x>=46&&x<382&&y>=805&&y<=874)return 'R';
        return 0;
    }
    private double RowHeight=>page is Page.Arsenal or Page.Families or Page.Arms or Page.Falls?69:94;
    private static readonly int[] SoldierViews={0,2},WeaponViews={5,0,2},ModuleViews={4,6};
    private int ActiveView=>tab==4&&mounted?6:tab;
    private int[] ViewModes=>root switch{Page.Infantry=>SoldierViews,Page.Arms=>WeaponViews,Page.Fleet when tab==4=>ModuleViews,_=>Array.Empty<int>()};
    internal void Drag(double dx,double dy)
    {
        if(column!=null){column.Drag(dx,dy);changed=true;return;}
        if(studio!=null){studio.Drag(dx,dy);changed=true;return;}
        if(tab==2||dx==0&&dy==0)return;
        angle=Math.IEEERemainder(angle+dx*.009,Math.Tau);tilt=Math.Clamp(tilt+dy*.006,-.08,1.26);changed=true;
    }
    internal bool Press(int key)
    {
        if(studio!=null)
        {
            changed=true;
            if(key is 27 or 8 or 'G')
            {
                bool close=studio.FromLobby;
                studio=null;last=Now;return !close;
            }
            studio.Press(key);return true;
        }
        if(column!=null)
        {
            changed=true;
            if(key is 27 or 8 or 'G' or 'L'){column=null;last=Now;return true;}
            column.Press(key);return true;
        }
        if(key=='L'){column=new PortColumn(language);changed=true;last=Now;return true;}
        if(key=='C'){Customize(east);return true;}
        if(key=='G')return false;
        int n=Options().Length;
        if(key>=0x3000&&key<0x3000+514)
        {
            elapsed=(key-0x3000)/514.0*(tab==4?4:2.5);
            paused=true;
        }
        else if(key is 27 or 8 or 0x25)
        {
            if(key==27&&path.Count==0)return false;
            Back();
        }
        else if(key>=SelectView&&key<SelectView+ViewModes.Length)View(ViewModes[key-SelectView]);
        else if(key>=SelectRow&&key<SelectRow+n)Choose(key-SelectRow);
        else switch(key)
        {
            case >= '1' and <= '3':
                if(key=='1'+(int)root&&path.Count>0)
                {
                    while(path.Count>0)Back();
                }
                else Root((Page)(key-'1'));
                break;
            case 0x26:case 0x28:focus=(focus+(key==0x26?n-1:1))%n;break;
            case 0x27:case 13:Choose(focus);break;
            case 'J' when ViewModes.Length!=0:View(ViewModes[(Array.IndexOf(ViewModes,ActiveView)+1)%ViewModes.Length]);break;
            case 'T':SetFaction(!east);break;
            case 'P':paused=!paused;break;
            case 'Z':slow=!slow;break;
            case 0xBC:case 0xBE:paused=true;elapsed=Math.Max(0,elapsed+(key==0xBC?-1:1)/30.0);break;
            case 'X':
                if(Blade){edge=(edge+1)%3;if(page==Page.Edges)focus=edge;elapsed=0;}
                else if(tab==4)Choose((selection[4]+1)%n);
                else if(page==Page.Parts)Choose((Gear.At(slot).Kind+1)%n);
                else if(tab==1&&Titan.Is(Unit)){column=new PortColumn(language);last=Now;}
                else if(tab==1&&Rig.Bastion(Unit,east))
                {
                    int arm=page==Page.Slots&&focus==0?1:2;
                    rigs[RigId]=Gear.With(arm,new((Gear.At(arm).Kind+1)%4,1));
                }
                else if(tab==1)rigs[RigId]=Gear.With(0,new((Gear.Main.Kind+1)%4,1));
                else if(page==Page.Arsenal)Choose((Array.FindIndex(Options(),r=>r.Chosen)+1)%n);
                else if(!Blade)
                {
                    weapon=(weapon+1)%Combat.Catalog.Length;
                    swinging=CloseWeapon;if(swinging)walking=false;
                    if(Kit.Category==5&&!Combat.SupportsHeavy(east,selection[0]))selection[0]=2;
                    else if(selection[0]==3&&Kit.Category!=0)selection[0]=1;
                }
                break;
            case 'R':View(ActiveView);break;
            case KeyActions.NextWeapon:case KeyActions.PreviousWeapon:
                zoom=Math.Clamp(zoom*(key==KeyActions.PreviousWeapon?1.12:1/1.12),.67,1.48);break;
        }
        changed=true;return true;
    }
    internal Frame Draw(double? exact=null,V? pointer=null)
    {
        if(studio!=null){changed=false;next=Now+.04;return studio.Draw(pointer??Hover);}
        if(column!=null)
        {
            changed=false;next=Now+.08;
            return column.Draw(exact??(Now-last),pointer??Hover);
        }
        double now=Now;
        if(!paused)elapsed+=Math.Clamp(now-last,0,.12)*(slow?.25:1);
        last=now;next=now+1.0/30;changed=false;
        double t=exact??elapsed,duration=tab==4?4:2.5;
        int hover=(pointer??Hover) is {} p?Hit(p.X,p.Y):0;
        const int mint=0x70F4D3,white=0xEBF4FB,soft=0xA7BECF,dark=0x09131F,line=0x273C4F;
        var f=new Frame(new(),default,0,0);
        void R(double x,double y,double w,double h,int c)=>PortHud.Box(f.Polygons,x-800,450-y-h,w,h,c);
        void T(int x,int y,string text,int size=20,int c=white)=>f.Labels.Add(new(new V(x-800,450-y,90),text,size,c));
        void Arrow(int x,int y,int c,int dir=1)
        {
            V Pt(int dx,int dy)=>new(x-800+dx*dir,450-y-dy,0);
            f.Polygons.Add(new(new[]{Pt(-5,-9),Pt(4,0),Pt(0,0),Pt(-9,-9)},c));
            f.Polygons.Add(new(new[]{Pt(4,0),Pt(-5,9),Pt(-9,9),Pt(0,0)},c));
        }
        R(0,0,1600,900,dark);
        R(53,42,9,46,mint);R(68,42,9,46,0xF0874F);
        T(102,80,L("ГАЛЕРЕЯ","GALLERY"),38);
        R(50,108,1498,1,line);
        for(int i=0;i<3;i++)
        {
            bool active=(int)root==i;
            int x=430+i*250;
            T(x,76,"0"+(i+1),19,active?mint:soft);
            T(x+50,78,Category((Page)i),26,active?mint:hover=='1'+i?white:soft);
            if(active)R(x,105,207,4,mint);
        }
        R(1172,36,157,60,hover=='C'?0x255762:0x173142);
        T(1184,75,L("C  Цвета","C  Colors"),20,mint);
        T(1361,76,L("G   В меню","G   Exit"),23,hover=='G'?white:mint);
        if(path.Count!=0)
        {
            // The deepest pages show both ancestors. Each is a separate destination.
            if(path.Count>1)
            {
                T(53,152,Category(root),18,hover=='1'+(int)root?white:mint);
                Arrow(170,145,soft);
                T(193,152,Category(path.Peek().Page),18,hover==8?white:mint);
            }
            else
            {
                Arrow(61,145,mint,-1);
                T(87,152,Category(root),18,hover==8?white:mint);
            }
            R(59,168,2,24,line);R(59,191,17,2,line);
            T(88,199,Category(page),21);
        }
        else T(53,173,root switch{Page.Infantry=>L("ЭКИПИРОВКА","LOADOUT"),Page.Fleet=>L("КОНФИГУРАЦИЯ","CONFIGURATION"),_=>L("КЛАСС ОРУЖИЯ","WEAPON CLASS")},19,soft);
        var options=Options();
        int h=(int)RowHeight;
        for(int i=0;i<options.Length;i++)
        {
            Row row=options[i];int y=220+h*i;
            bool over=hover==SelectRow+i||hover==0&&focus==i;
            if(over)R(46,y,346,h-1,0x11283A);
            R(50,y+h-1,343,1,line);
            if(row.Chosen||over)R(46,y+15,4,h-30,row.Chosen?mint:0x578397);
            bool sub=row.Value.Length>0&&h>70;
            int ink=row.Chosen?mint:over?white:0xC2D3E1;
            T(68,y+(sub?38:h/2+8),row.Title,row.Title.Length>18?19:22,ink);
            if(sub)T(68,y+70,row.Value,19,soft);
            else if(row.Value.Length>0)T(332,y+h/2+7,row.Value,18,soft);
            if(page==Page.Arsenal)KitArt.Model(f.Polygons,Combat.Catalog[row.Id],325-800,450-(y+h/2),.59,east:east);
            if(row.Child!=null)Arrow(374,y+h/2,over?mint:soft);
            else if(row.Chosen&&page!=Page.Arsenal)R(369,y+h/2-4,8,8,mint);
        }
        if(page==Page.Parts)T(58,680,L("X   Сменить модуль","X   Cycle module"),19,soft);
        if(page==root&&root!=Page.Arms)
        {
            if(root==Page.Fleet)
            {
                R(50,638,350,55,hover=='L'?0x255762:0x173142);
                T(65,674,L("L   Сравнить в порту","L   Compare in port"),20,mint);
                T(57,727,L("ЛКМ   Вращать   /   Зум колёсиком","Drag to rotate   /   Wheel to zoom"),16,soft);
            }
            else
            {
                T(57,687,L("ЛКМ   Вращать","Drag   Rotate"),18,soft);
                T(57,727,L("Колесо   Масштаб","Wheel   Zoom"),18,soft);
            }
            T(57,767,root==Page.Infantry?L("J   Сменить вид","J   Switch view"):Titan.Is(Unit)?L("X   Сравнить в порту","X   Compare in port"):L("X   Сменить орудие","X   Next gun"),18,soft);
        }
        if(page==Page.Edges)
        {
            T(58,573,L("X   Сменить оружие","X   Cycle weapon"),18,mint);
            T(58,617,L("J   Сменить вид","J   Switch view"),18,soft);
            T(58,661,L("Z   Замедлить","Z   Slow motion"),18,soft);
        }
        if(page==Page.Arsenal&&family==5)T(57,682,L("Комплект   /   Тяжёлая броня","Kit   /   Heavy armor"),18,0xFFB36B);
        DrawSubject(f,t);
        R(426,139,1122,73,0x0F1D2B);
        string title=tab switch{1=>Combat.ChassisName(Unit,east,language),4=>Sample(SampleId),5=>Armory.Name(Kit,east),
            _=>root==Page.Arms?Armory.Name(Kit,east):Side+"   /   "+ArmorTitle(ArmorRow)};
        T(453,186,title,25);
        var modes=ViewModes;
        for(int i=0;i<modes.Length;i++)
        {
            int m=modes[i],x=1495-(modes.Length-i)*176;
            bool selected=m==ActiveView||m==0&&tab==3;
            T(x+17,184,m switch{4=>L("Модуль","Module"),6=>east?L("На Соте","On Hive"):L("На танке","On tank"),0=>L("3-е лицо","3rd person"),2=>L("1-е лицо","1st person"),_=>L("Модель","Model")},21,
                selected?mint:hover==SelectView+i?white:soft);
            if(selected)R(x+12,208,139,3,mint);
        }
        if(root==Page.Fleet&&tab!=4)T(1256,184,Side,21,soft);
        if(tab==4||root==Page.Arms)
        {
            R(46,713,346,66,hover=='T'?0x1C4351:0x122C39);
            T(61,754,"T   "+Side,21,mint);
            Arrow(364,744,mint,1);
            if(tab==4)T(55,640,Rig.Name(0,GalleryMesh.Kind(SampleId),2,language),22,mint);

        }
        R(426,696,1122,90,0x0F1D2B);
        T(451,750,paused?L("Старт","Play"):L("Пауза","Pause"),22,mint);
        T(586,750,slow?"0.25x":"1.0x",20,soft);
        double width=514*(t%duration)/duration;
        R(687,741,514,4,line);if(width>0)R(687,741,width,4,mint);R(682+width,735,10,16,white);
        Arrow(1325,743,soft,-1);Arrow(1449,743,soft);
        T(53,850,L("R   Сбросить вид","R   Reset view"),21,soft);
        if(root==Page.Fleet)
        {
            if(tab==4)
            {
                T(443,850,L("J   Сменить вид","J   Switch view"),20,soft);
                T(777,850,L("X   Далее","X   Next"),20,soft);
                var rig=new Rig(new(GalleryMesh.Kind(SampleId),1),default,default,default,default);
                T(1045,850,L("Урон  ","Damage  ")+rig.Impact(2).ToString("F0"),20,mint);
                T(1303,850,L("Цикл  ","Cycle  ")+rig.Cycle(2).ToString("F2")+L(" с"," s"),20,soft);
            }
            else
            {
                if(page==Page.Parts&&slot>0)
                {
                    Part part=Gear.At(slot);
                    T(443,850,Rig.Name(slot,part.Kind,Unit,language,east),23,mint);
                    if(slot==4)T(802,850,L("Защита  ","Guard  ")+Gear.Guard.ToString("+0%;-0%;0%"),20);
                    else if(part.Kind==0&&!Rig.Bastion(Unit,east))T(802,850,L("Крепление свободно","Empty mount"),20,soft);
                    else
                    {
                        T(802,850,L("Урон  ","Damage  ")+(Rig.Bastion(Unit,east)?Rig.ArmDamage(part):Rig.Pulse(part)).ToString("F0"),21);
                        T(1045,850,L("Цикл  ","Cycle  ")+(Rig.Bastion(Unit,east)?Rig.ArmCycle(part):Rig.Interval(part,Unit)).ToString("F2")+L(" с"," s"),20,soft);
                    }
                }
                else
                {
                    T(443,850,MainName(Gear.Main.Kind),Rig.Bastion(Unit,east)?18:23,mint);
                    T(802,850,L("Урон  ","Damage  ")+(Rig.Bastion(Unit,east)?Rig.ArmDamage(Gear.Right):Gear.Impact(Unit)).ToString("F0"),21);
                    T(1045,850,L("Цикл  ","Cycle  ")+(Rig.Bastion(Unit,east)?Rig.ArmCycle(Gear.Right):Gear.Cycle(Unit)).ToString("F2")+L(" с"," s"),20,soft);
                }
                T(1303,850,L("Скорость  ","Speed  ")+Gear.Speed.ToString("P0"),19,soft);
            }
        }
        else if(Blade)
        {
            var edgeData=Combat.EdgeStats(edge);
            T(444,850,BladeName,23,mint);
            T(702,850,ClipName,20,soft);
            T(1010,850,L("Урон  ","Damage  ")+edgeData.Power,20);
            T(1260,850,L("Цикл  ","Cycle  ")+edgeData.Delay.ToString("F2")+L(" с"," s"),20,soft);
        }
        else
        {
            T(444,850,Armory.Name(Kit,east),23,mint);
            T(739,850,tab==5?Family(ClassOf(Kit)):ClipName,20,soft);
            T(1107,850,L("Урон  ","Damage  ")+(Kit.Pellets>1?Kit.Pellets+"x":"")+Kit.Damage.ToString("0.#"),20);
            if(Kit.Category>0)T(1340,850,(east?L("Заряд  ","Charge  "):L("Магазин  ","Ammo  "))+Kit.Magazine,20,soft);
        }
        if(pointer is {} cursor&&!OperatingSystem.IsLinux())Shop.Pointer(f.Polygons,new V(cursor.X-800,450-cursor.Y,0));
        return f;
    }
    // Clip zoomed faces against the preview pane without deforming the mesh.
    private void DrawSubject(Frame f,double t,FallProfile? profile=null)
    {
        void R(double x,double y,double w,double h,int c)=>PortHud.Box(f.Polygons,x-800,450-y-h,w,h,c);
        R(426,139,1122,648,0x122334);
        for(int i=0;i<12;i++)R(430,153+i*49,1114,1,0x192F40);
        for(int i=0;i<22;i++)R(475+i*49,145,1,550,0x192F40);
        int current=tab==5?weapon:tab==4?SampleId:selection[tab],unit=tab==1?Unit:current+1;
        double tick=t%2.5;
        var kit=Kit;
        double age=kit.Shape=="rotor"&&tick<.94?tick%kit.Interval:tick;
        bool melee=kit.Id=="knife";
        double since=tick%1.25-.3;
        bool cut=melee&&(swinging||root==Page.Arms)&&tab!=3;
        double hit=melee&&(!cut||since<0)?0:Math.Max(0,1-(melee?since:age)/Discharge.RecoilTime(kit));
        double motion=Blade&&cut?Combat.SweepPose(since-Combat.Windup,edge):
            !Blade&&melee?Math.Sin(hit*Math.PI):0;
        bool left=tick>=1.25;
        var fall=(EndEffect)selection[3];
        if(tab==2)
        {
            var snap=new CombatSnapshot(t,Array.Empty<ActorView>(),Array.Empty<Impact>(),kit,kit.Magazine,
                !melee&&tick>1.3?(tick-1.3)/1.2:0,hit,!melee&&Discharge.Visible(kit,age),false,100,100,0,-1,false,false,"",Array.Empty<string>())
                {LeftHanded=leftHand,ShotAge=age,ShotIndex=(int)(t/kit.Interval),SpentBrass=!melee&&!east&&age<.52?new[]{age}:Array.Empty<double>(),
                 PlayerTeam=east?Team.CT:Team.T,MoveSpeed=melee&&!walking?0:60,WalkPhase=t*.9,
                 Arm=!east&&selection[0]==2&&kit.Category==5?new(true,null,0,0,0,0,0,false):default,
                 Pilot=new Pilot(Blade?3:selection[0],0,0,0,0,1,Array.Empty<string>(),false),EdgeKit=Blade?edge:0,EdgeMotion=motion,LeftEdge=left};
            var parts=new List<ScreenPolygon>();ViewModels.Draw(parts,snap);
            foreach(var part in parts)
            {
                var pts=part.Points.Select(p=>melee?new V(185+p.X*.685,62+p.Y*.685,0):new V(15+p.X*.85,136+p.Y*.85,0)).ToArray();
                if(pts.Any(p=>p.X< -369))pts=WorldArt.Clip(pts,p=>p.X+369);
                if(pts.Any(p=>p.X>743))pts=WorldArt.Clip(pts,p=>743-p.X);
                if(pts.Length>=3)f.Polygons.Add(part with{Points=pts});
            }
        }
        else
        {
            V target=tab==5?default:tab==4&&!mounted?new(21,0,24):tab is 1 or 4?new(0,0,east&&(tab==4||unit==2)?12:5):new(0,0,tab==3?24:37);
            double distance=tab==5?kit.Shape switch{"pistol"=>37,"knife"=>east?83:42,"sniper"=>74,_=>64}:tab==4&&!mounted?230:tab is 1 or 4?east&&(tab==4||unit==2)?345:288:tab==3?202:181;
            if(tab==3)
            {
                scene??=Scene.Load(ArenaDefinition.Port);
                target=scene.Position(0)-new V(0,0,40);
            }
            double azimuth=tab==4?angle+Math.PI:angle;
            V axis=new(Math.Sin(azimuth),-Math.Cos(azimuth),0);
            if(tab==1&&Titan.Is(unit))
            {
                target=new V(0,0,east?79:14);
                distance=east?715:396;
            }
            var toward=axis*Math.Cos(tilt)-new V(0,0,Math.Sin(tilt));
            V eye=target-toward*distance,right=new(Math.Cos(azimuth),Math.Sin(azimuth),0);
            V up=toward.Cross(right);
            V Project(V p){
                var d=p-eye;
                double s=(tab==4?1210:tab==1?1240:tab==3?900:1020)*zoom/Math.Max(8,d.Dot(toward));
                return new V(184+d.Dot(right)*s,(profile==null?-2:28)+d.Dot(up)*s,0);
            }
            IEnumerable<Patch> body;
            if(tab==5)body=WorldArt.DisplayWeapon(kit,eye,t,east);
            else if(tab==4&&!mounted)body=GalleryMesh.Draw(current,t,eye);
            else if(tab==4)
            {
                // A temporary test stand, independent from the selected chassis and paid rig.
                var rig=new Rig(new(GalleryMesh.Kind(current),1),default,default,default,default);
                double phase=t%2;
                int hand=phase<.91?-1:1;
                double fromShot=phase-(hand<0?.63:.91);
                double pulse=fromShot>=0&&!(rig.Main.Kind is 1 or 2&&hand==1)?BarrelMotion.Pulse(fromShot,rig.Cannon(2,east)):0;
                body=WorldArt.Vehicle(eye,east,2,default,0,0,t,yaw:.57596*Math.Sin(t*Math.PI*.5),
                    elevation:.10472+.08727*Math.Sin(t*Math.PI),equipment:rig,flash:pulse,emitterSide:hand);
            }
            else if(tab==1)
            {
                var gear=Gear;
                // Exercise each installed socket on its own cycle. The test
                // never fires an empty mount or spends a player's ammunition.
                double Flash(int socket)
                {
                    if(page==Page.Parts&&slot is >=0 and <=3&&socket!=slot)return 0;
                    var part=gear.At(socket);
                    if(Rig.Bastion(unit,east))
                {
                    if(socket is not (1 or 2))return 0;
                    double period=Rig.ArmCycle(part);
                    return Math.Max(0,1-((t+period*socket*.29)%period)/(part.Kind==0?.58:.1));
                }
                if(socket!=0&&part.Kind==0)return 0;
                    double interval=socket==0?gear.Cycle(unit):Rig.Interval(part,unit);
                    return BarrelMotion.Pulse((t+interval*socket*.23)%interval,socket==0&&gear.Cannon(unit,east));
                }
                ServoPose Pod(int i,double yaw)=>new(yaw,.1,Flash(i))
                {Bore=unit==Titan.Rampart&&((int)(t/Rig.Interval(gear.At(i),unit)+i*.23)&1)!=0?-1:1};
                var pods=new Pods(Pod(1,.35*Math.Sin(t)),Pod(2,-.4*Math.Sin(t)),new(0,0,Flash(3)));
                body=WorldArt.Vehicle(eye,east,unit,default,0,t*65,t,yaw:.46*Math.Sin(t),elevation:.12+.1*Math.Sin(1.7*t),
                    equipment:gear,poses:pods,flash:Flash(0),emitterSide:(int)(t/gear.Cycle(unit))%2==0?-1:1);
            }
            else
            {
                var actor=new ActorView(1,tab==3?target+new V(0,0,40):new V(0,0,64),east,t*.85,tab==3?Math.Clamp((tick-.45)/.6,0,1):0,false)
                {
                    Carry=hit>0?0:1,Class=GalleryRole,Medic=GalleryRole==Specialty.Medic,Engineer=GalleryRole==Specialty.Engineer,
                    Kit=kit.Id,Heading=0,Speed=tab==0&&walking?130:0,Suit=selection[0],EdgeKit=Blade?edge:0,EdgeMotion=motion,EdgeTime=t,LeftEdge=left,End=fall,
                    GunMotion=WeaponMotion.At(kit,t,tab==3?0:hit),
                    FallAge=Math.Max(0,tick-.45),Variant=2,Fragment=fall==EndEffect.Burst
                };
                body=actor.Fall>0?WorldArt.Fallen(scene!,actor,eye,false,false,profile):WorldArt.Soldier(actor,eye,null);
            }
            foreach(var part in body)
            {
                V[] pts=part.Points.Select(Project).ToArray();
                if(pts.Any(p=>p.X< -369||p.X>743||p.Y< -245||p.Y>304))
                {
                    pts=WorldArt.Clip(pts,p=>p.X+369);pts=WorldArt.Clip(pts,p=>743-p.X);
                    pts=WorldArt.Clip(pts,p=>p.Y+245);pts=WorldArt.Clip(pts,p=>304-p.Y);
                }
                if(pts.Length>=3)f.Polygons.Add(new(pts,part.Color){Opacity=part.Opacity,Finish=part.Finish});
            }
        }
    }
}
