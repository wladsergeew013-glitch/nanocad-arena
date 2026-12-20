using System.Text.Json;
namespace CadDustLab;

// This partial class is only compiled by the authoring tool.
internal sealed partial class ModelGallery
{
    private Dictionary<string,FallProfile> library=new(FallProfile.Library);
    private readonly Stack<(bool East,int Effect,FallProfile Value)> history=new();
    private static readonly string[] Effects={"Падение","Критическое","Взрыв","Огонь","Кислота","Распад"};
    private static readonly string[] Props={"Время, мс","Отклонение","Крен","Отскок"};
    private static readonly int[] Min={300,0,0,0},Max={1200,200,180,200};
    private string Slot=>FallProfile.Key(east,(EndEffect)selection[3]);
    internal bool Unsaved {get;private set;}
    internal string? Filename {get;private set;}
    private double cursor=.81;
    private double previous=Now;
    private bool run=true;
    internal void Begin(){tab=3;page=Page.Falls;tilt=.32;zoom=1.3;previous=Now;}
    internal void Load(string file)
    {
        using var input=File.OpenRead(file);
        library=FallProfile.Read(input);history.Clear();Filename=file;Unsaved=false;
    }
    internal void Write(string file)
    {
        string json=JsonSerializer.Serialize(library,new JsonSerializerOptions{WriteIndented=true})+"\n";
        string temp=file+"."+Guid.NewGuid().ToString("N")+".tmp";
        File.WriteAllText(temp,json);File.Move(temp,file,true);
        Filename=file;Unsaved=false;
    }
    private bool dragging;
    private void Store(FallProfile p)
    {
        if(p==library[Slot])return;
        if(!dragging)history.Push((east,selection[3],library[Slot]));library[Slot]=p;Unsaved=true;
    }
    internal void Undo()
    {
        if(!history.TryPop(out var entry))return;
        east=entry.East;selection[3]=entry.Effect;library[Slot]=entry.Value;Unsaved=true;
    }
    internal void Toggle()=>run=!run;
    internal void FrameStep(int step){run=false;cursor=Math.Clamp(cursor+step/30.0,0,2.499);}
    internal int ClickAt(double x,double y)
    {
        if(y>=36&&y<96)
        {
            if(x>=931&&x<1108)Undo();
            if(x>=1125&&x<1302)return 10;
            if(x>=1319&&x<1548)return 11;
        }
        if(x>=50&&x<390)
        {
            if(y>=141&&y<202){east=!east;cursor=.32;}
            if(y>=222&&y<291){selection[3]=(selection[3]+(x<220?5:1))%6;cursor=.32;}
            if(y>=342&&y<695)
            {
                int row=(int)((y-342)/89);
                int v=(int)Math.Round((x-68)/305*(Max[row]-Min[row])/5)*5+Min[row];
                v=Math.Clamp(v,Min[row],Max[row]);var p=library[Slot];
                if(!dragging){history.Push((east,selection[3],library[Slot]));dragging=true;}
                Store(row switch{0=>p with{DurationMs=v},1=>p with{Drift=v},2=>p with{Roll=v},_=>p with{Rebound=v}});
                dragging=false;return row;
            }
            if(y>=710&&y<773)Store(FallProfile.Library[Slot]);
        }
        if(x>=426&&x<1548)
        {
            if(y>=139&&y<695)return 5;
            if(y>=710&&y<=778)
            {
                if(x<576)Toggle();
                else if(x<733)slow=!slow;
                else{Seek(x);return 4;}
            }
        }
        return -1;
    }
    private void Seek(double x){run=false;cursor=Math.Clamp((x-760)/785,0,.9996)*2.5;}
    internal void Motion(int drag,double x,double dx,double dy)
    {
        if(drag==5)Drag(dx,dy);
        if(drag==4)Seek(x);
        if(drag is >=0 and <4)
        {
            dragging=true;
            ClickAt(Math.Clamp(x,68,373),350+89*drag);
            dragging=false;
        }
    }
    internal Frame Design(double? exact=null)
    {
        var stamp=Now;
        if(run)cursor=(cursor+Math.Clamp(stamp-previous,0,.12)*(slow?.25:1))%2.5;
        previous=stamp;
        double time=exact??cursor;
        var f=new Frame(new(),default,0,0);
        const int mint=0x70F4D3,white=0xEBF4FB,soft=0xACC1D3,panel=0x142536,dark=0x09131F;
        void R(double x,double y,double w,double h,int c)=>PortHud.Box(f.Polygons,x-800,450-y-h,w,h,c);
        void T(int x,int y,string text,int size=20,int c=white)=>f.Labels.Add(new(new V(x-800,450-y,90),text,size,c));
        R(0,0,1600,900,dark);
        R(50,41,9,47,mint);R(65,41,9,47,0xF0874F);
        T(95,79,"ПЕРЕХВАТ",38);T(398,77,"/   АНИМАЦИЯ ПАДЕНИЯ",25,mint);
        R(931,36,177,60,panel);T(968,75,"Отменить",21,history.Count==0?soft:white);
        R(1125,36,177,60,panel);T(1164,75,"Открыть",21);
        R(1319,36,229,60,mint);T(1348,75,"Сохранить JSON",21,dark);
        R(50,141,340,61,panel);T(70,181,"T",20,mint);T(121,181,east?"Коллектив":"Доминион",24);
        R(50,222,340,69,0x224653);T(68,263,"<",26,mint);T(116,264,Effects[selection[3]],22);T(354,263,">",26,mint);
        var p=library[Slot];int[] values={p.DurationMs,p.Drift,p.Roll,p.Rebound};
        for(int i=0;i<4;i++)
        {
            int y=342+89*i;
            T(64,y+20,Props[i],20,soft);T(308,y+20,values[i].ToString(),21,mint);
            double fill=305.0*(values[i]-Min[i])/(Max[i]-Min[i]);
            R(68,y+46,305,5,0x25445D);if(fill>0)R(68,y+46,fill,5,mint);R(63+fill,y+39,10,19,white);
        }
        R(50,710,340,68,panel);T(82,752,"Вернуть исходное",22);
        DrawSubject(f,time,p);
        R(426,710,149,68,panel);T(466,752,run?"Пауза":"Старт",21,mint);
        R(587,710,145,68,panel);T(623,752,slow?"0.25x":"1.0x",21);
        double width=785*time/2.5;
        R(760,744,785,6,0x25445D);if(width>0)R(760,744,width,6,mint);
        R(756+width,734,8,26,white);
        T(52,851,Unsaved?"Есть изменения":Filename!=null?"Проект сохранён":"Встроенные профили",19,Unsaved?0xFFAB66:soft);
        T(427,851,"Мышь   Поворот     Колесо   Масштаб     Пробел   Пауза     ,  /  .   Кадр",19,soft);
        T(1330,851,$"{time:F2} / 2,50 с",21,mint);
        return f;
    }
}
