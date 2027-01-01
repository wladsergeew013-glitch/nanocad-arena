namespace CadDustLab;
internal sealed partial class ModelGallery
{
    private ArmyStudio? studio;
    internal void Customize(bool collective,bool fromLobby=false,string? destination=null)
    {
        studio=new(language,collective,fromLobby,destination);
        changed=true;
    }
}

// Lobby editor. All controls address materials, not saved equipment slots.
internal sealed class ArmyStudio
{
    private readonly UiLanguage language;
    private readonly string? destination;
    internal readonly bool FromLobby;
    private readonly int[] body={1,1};
    private ArmyScheme applied=ArmyPaint.Active.Book;
    internal ArmyScheme Draft {get;private set;}
    private ArmyPaint.Rack preview;
    private bool east;
    private bool fleet;
    private int channel,slider,unit=2;
    private double angle=.51,pitch=.078,zoom=1;
    private bool failed,saved;
    private const int DragBase=0x5000,PickColor=0x2700,PickPreset=0x2740;
    private const int SliderX=978,SliderW=476;
    private static readonly int[] Swatches={0xE9E8DA,0x151F31,0x8293A4,0xC59852,0xF86931,0xAF293F,
        0x7B569E,0x3347B4,0x2099CE,0x12BBAA,0x4C7757,0xD5B834};
    private static readonly int[][] Patterns={
        new[]{0xC8D6D9,0xECBD5C,0x576779,0x223447},
        new[]{0x4F6F60,0xC4BB91,0x323A38,0x6B6853},
        new[]{0x8B273D,0xE3BB73,0x243044,0x111722},
        new[]{0x34304C,0xA7EDF2,0x7763BA,0x222836}};
    private int Body=>body[east?1:0];
    private Uniform Choice=>Draft.For(east);
    private Lacquer Paint=>Choice.At(channel);
    private string L(string a,string b)=>language.Pick(a,b);
    private string Slot(int n)=>n switch{0=>L("Броня","Armor"),1=>L("Вставки","Inlays"),
        2=>L("Каркас","Frame"),_=>fleet?L("Ходовая","Drive"):east?L("Шарниры","Joints"):L("Ткань","Fabric")};
    internal ArmyStudio(UiLanguage ui,bool collective,bool lobby,string? file=null)
    {
        language=ui;east=collective;FromLobby=lobby;destination=file;
        Draft=applied;preview=ArmyPaint.Active;
    }
    private void Apply(Uniform tint)
    {
        if(tint==Choice)return;
        Draft=Draft.Set(east,tint);preview=new(Draft);failed=saved=false;
    }
    internal int Hit(double x,double y)
    {
        if(x>=1332&&x<1554&&y>=32&&y<99)return 27;
        if(y>=36&&y<100&&x>=605&&x<1145)return x<875?0x2601:0x2602;
        if(x>=38&&x<=890)
        {
            if(y>=128&&y<196)return x<238?'Q':x>=692?'E':0;
            if(y>=807&&y<869&&x>=371)return x<584?'V':'R';
        }
        if(x<948||x>1554)return 0;
        if(y>=139&&y<227)return '1'+Math.Clamp((int)(x-950)/151,0,3);
        if(y>=253&&y<302)return PickColor+Math.Clamp((int)(x-959)/49,0,11);
        for(int i=0;i<4;i++)
            if(y>=318+79*i&&y<394+79*i&&x>=SliderX-18&&x<SliderX+SliderW+22)
                return DragBase+512*i+Math.Clamp((int)Math.Round(x-SliderX),0,SliderW);
        if(y>=664&&y<722)return PickPreset+Math.Clamp((int)(x-961)/146,0,3);
        if(y>=746&&y<=782)return x<1260?'X':'H';
        if(y>=805&&y<873)return 13;
        return 0;
    }
    internal void Drag(double dx,double dy)
    {
        angle=Math.IEEERemainder(angle+dx*.009,Math.Tau);
        pitch=Math.Clamp(pitch+dy*.006,-.19,1.04);
    }
    internal void Press(int key)
    {
        if(key>=DragBase&&key<DragBase+4*512)
        {
            slider=(key-DragBase)/512;
            int value=(int)Math.Round(Math.Min(SliderW,(key-DragBase)%512)*(slider==0?359d:100d)/SliderW);
            Apply(Choice.Change(channel,Paint.Move(slider,value)));
        }
        else if(key>=PickColor&&key<PickColor+Swatches.Length)
            Apply(Choice.Change(channel,Lacquer.From(Swatches[key-PickColor],Paint.Gloss)));
        else if(key>=PickPreset&&key<PickPreset+Patterns.Length)
        {
            var set=Patterns[key-PickPreset];
            Apply(new(Lacquer.From(set[0],52),Lacquer.From(set[1],73),Lacquer.From(set[2],28),Lacquer.From(set[3],6),15));
        }
        else if(key is >= '1' and <= '4')channel=key-'1';
        else switch(key)
        {
            case 'T':case 0x2601:case 0x2602:east=key=='T'?!east:key==0x2602;if(Titan.Is(unit))unit=Titan.Model(east);break;
            case 'V':fleet=!fleet;zoom=1;break;
            case 'Q':case 'E':
                if(fleet)
                {
                    int next=((Titan.Is(unit)?4:unit-1)+(key=='Q'?4:1))%5;
                    unit=next==4?Titan.Model(east):next+1;
                    break;
                }
                int count=east?4:6;
                body[east?1:0]=(Body+(key=='Q'?count-1:1))%count;break;
            case 38:case 40:slider=(slider+(key==38?3:1))%4;break;
            case 37:case 39:
                Apply(Choice.Change(channel,Paint.Move(slider,Paint.At(slider)+(key==37?-1:1))));break;
            case KeyActions.NextWeapon:case KeyActions.PreviousWeapon:
                zoom=Math.Clamp(zoom*(key==KeyActions.PreviousWeapon?1.12:1/1.12),.76,1.7);break;
            case 'X':Apply(Uniform.Factory(east));break;
            case 'H':Apply(applied.For(east));failed=saved=false;break;
            case 'R':angle=.51;pitch=.078;zoom=1;break;
            case 13:
                failed=!ArmyPaint.Apply(Draft,destination);saved=!failed;
                if(saved)applied=Draft;
                break;
        }
    }
    internal Frame Draw(V? pointer)
    {
        const int mint=0x65F1D3,white=0xE9F4FD,dim=0x98B2C7,sky=0x192F43,dark=0x091521;
        var frame=new Frame(new(),default,0,0);
        int hot=pointer is {} v?Hit(v.X,v.Y):0;
        void R(double x,double y,double w,double h,int c)=>PortHud.Box(frame.Polygons,x-800,450-y-h,w,h,c);
        void T(int x,int y,string text,int h=20,int c=white)=>frame.Labels.Add(new(new V(x-800,450-y,90),text,h,c));
        void Button(int x,int y,int w,int h,string text,int key,bool on=false,int size=20)
        {
            bool over=key==hot;
            R(x,y,w,h,on?mint:over?0x285069:sky);
            T(x+17,y+h/2+size/3,text,size,on?dark:over?mint:white);
        }
        R(0,0,1600,900,dark);
        int banner=east?Banner.Machine:Banner.Human;
        for(int i=0;i<3;i++)R(47+i*14,40,9,47,i==2?banner:mint);
        T(111,77,L("РАСЦВЕТКА АРМИИ","ARMY COLORS"),34);
        Button(605,36,266,64,L("  ДОМИНИОН","  DOMINION"),0x2601,!east,23);
        Button(879,36,266,64,L(" КОЛЛЕКТИВ"," COLLECTIVE"),0x2602,east,23);
        Button(1332,32,222,67,L("Esc    Назад","Esc    Back"),27);
        R(42,123,852,659,0x112436);
        for(int i=0;i<15;i++)R(48+i*59,202,1,549,0x192F40);
        for(int i=0;i<10;i++)R(46,205+i*59,842,1,0x192F40);
        string name=fleet?Combat.ChassisName(unit,east,language):Body switch{0=>L("Лёгкая","Light"),1=>L("Средняя","Medium"),
            2=>L("Тяжёлая","Heavy"),3=>east?L("Призма","Prism"):L("Медик","Medic"),
            4=>L("Инженер","Engineer"),_=>L("Пилот","Pilot")};
        Button(49,134,176,58,L("Q    Назад","Q    Prev"),'Q');
        Button(705,134,181,58,L("E    Далее","E    Next"),'E');
        T(455-name.Length*7,174,name,27);
        R(339,189,250,3,banner);
        Mannequin(frame);
        T(51,831,L("ЛКМ   Вращать","Drag   Rotate"),18,dim);
        T(51,862,L("Колесо   Масштаб","Wheel   Zoom"),18,dim);
        Button(371,807,202,60,fleet?L("V    Пехота","V   Infantry"):L("V   Техника","V   Vehicles"),'V');
        Button(589,807,298,60,L("R   Сбросить вид","R   Reset view"),'R');

        R(932,123,622,659,0x112436);
        for(int i=0;i<4;i++)
        {
            int x=949+i*151;
            R(x,139,142,88,channel==i?0x295160:hot=='1'+i?0x243E56:sky);
            R(x+9,148,124,36,Choice.At(i).Ink);
            T(x+11,213,(i+1)+"  "+Slot(i),17,channel==i?mint:white);
            if(channel==i)R(x,225,142,3,mint);
        }
        for(int i=0;i<Swatches.Length;i++)
        {
            int x=957+49*i;
            R(x,253,45,46,hot==PickColor+i?white:0x314657);
            R(x+3,256,39,40,Swatches[i]);
        }
        var paint=Paint;
        for(int i=0;i<4;i++)
        {
            int y=345+i*79;
            string label=i switch{0=>L("Цветовой тон","Hue"),1=>L("Насыщенность","Saturation"),
                2=>L("Яркость","Brightness"),_=>L("Блеск","Gloss")};
            bool active=slider==i;
            int color=active?mint:dim;
            T(967,y,label,20,color);
            if(i==0)T(1283,y,"#"+paint.Ink.ToString("X6"),17,dim);
            if(i==3)T(1188,y,L("Матовый    /    Глянец","Matte    /    Gloss"),16,dim);
            int steps=i==0?68:34,max=i==0?359:100,value=paint.At(i);
            T(1460,y+1,value+(i==0?"°":"%"),19,color);
            for(int j=0;j<steps;j++)
            {
                int n=j*max/(steps-1);
                int ink=i switch{0=>new Lacquer(n,76,94,0).Ink,
                    3=>new Lacquer(210,24-n/6,30+n*64/100,0).Ink,_=>paint.Move(i,n).Ink};
                R(SliderX+j*SliderW/steps,y+16,SliderW/steps,14,ink);
            }
            int marker=SliderX+SliderW*value/max;
            R(marker-6,y+9,13,28,dark);R(marker-4,y+11,9,24,active?mint:white);
        }
        T(962,647,L("Быстрые схемы","Schemes"),18,dim);
        for(int i=0;i<4;i++)
        {
            int x=960+i*146;
            R(x,663,135,58,hot==PickPreset+i?0x33616D:sky);
            for(int j=0;j<4;j++)R(x+7+j*30,671,30,18,Patterns[i][j]);
            string label=i switch{0=>L("Полюс","Polar"),1=>L("Тайга","Forest"),2=>L("Багрянец","Crimson"),_=>L("Сумерки","Dusk")};
            T(x+12,712,label,16);
        }
        T(962,770,L("X    Заводская","X    Factory"),19,hot=='X'?white:dim);
        T(1277,770,L("H    Отменить","H    Revert"),19,hot=='H'?white:dim);
        R(932,804,622,67,failed?0xB44A39:mint);
        T(953,847,failed?L("Ошибка записи","Save failed"):saved?L("Сохранено","Saved"):L("Применить","Apply"),24,failed?white:dark);
        T(1379,846,"ENTER",19,failed?white:dark);
        if(!failed&&!saved&&Draft!=applied)R(1524,826,7,23,0x236D69);
        if(pointer is {} cursor&&!OperatingSystem.IsLinux())Shop.Pointer(frame.Polygons,new V(cursor.X-800,450-cursor.Y,0));
        return frame;
    }
    private void Mannequin(Frame frame)
    {
        int suit=!east&&Body>=3?0:Body;
        Specialty role=Body switch{1=>Specialty.Assault,2=>Specialty.Heavy,3 when !east=>Specialty.Medic,
            4=>Specialty.Engineer,5=>Specialty.Pilot,_=>Specialty.None};
        var a=new ActorView(7,new V(0,0,64),east,0,0,false)
        {
            Life=100,Carry=1,Suit=suit,Class=role,Medic=role==Specialty.Medic,Engineer=role==Specialty.Engineer,
            Kit=suit==2?"cyclone":suit==3?"knife":role==Specialty.Pilot?"glock":"ak47",PreviewPaint=preview
        };
        V up=new(0,0,1);
        double incline=fleet?pitch+.21:pitch;
        V sight=new V(Math.Sin(angle)*Math.Cos(incline),Math.Cos(angle)*Math.Cos(incline),Math.Sin(incline));
        V across=up.Cross(sight).Unit;
        up=sight.Cross(across);
        V target=fleet?new V(0,0,unit switch{1=>8,2=>8,3=>0,Titan.Colossus=>78,Titan.Rampart=>14,_=>11}):new V(0,1,37+Math.Max(0,zoom-1)*21);
        double scale=(fleet?unit switch{1=>6.13,2=>5.34,3=>4.65,Titan.Colossus=>2.27,Titan.Rampart=>3.79,_=>east?5.06:5.77}:east?6.18:suit==2?6.44:7.09)*zoom;
        V Project(V q)=>new V(-335+(q-target).Dot(across)*scale,-37+(q-target).Dot(up)*scale,0);
        var pieces=fleet?WorldArt.Vehicle(target+sight*369,east,unit,default,Math.PI*.5,0,0,
            equipment:Titan.Is(unit)?Titan.Outfitting:default,previewPaint:preview):WorldArt.Soldier(a,target+sight*184,null);
        foreach(var part in pieces)
        {
            var p=Array.ConvertAll(part.Points,Project);
            p=WorldArt.Clip(p,q=>q.X+753);p=WorldArt.Clip(p,q=>91-q.X);
            p=WorldArt.Clip(p,q=>q.Y+328);p=WorldArt.Clip(p,q=>242-q.Y);
            if(p.Length>=3)frame.Polygons.Add(new(p,part.Color){Finish=part.Finish});
        }
    }
}
