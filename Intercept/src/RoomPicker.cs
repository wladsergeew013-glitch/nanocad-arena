#if !LINUX
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;

namespace CadDustLab;

// One modal picker for the two Windows hosts. A room belongs to the picker
// until the player accepts. The caller only then commits a map change.
internal sealed partial class RoomPicker : Form
{
    private enum Page { Role, Create, Find, Session }
    private Page page;
    private readonly bool originalSnow,replaceMatch;
    private bool snow,subfolder;
    private readonly int bots;
    private readonly FolderMatch? original;
    private FolderMatch? pending;
    private FolderMatch? Current=>original??pending;
    internal bool ExitRequested {get;private set;}
    internal FolderMatch? Take(){var result=pending;pending=null;return result;}
    private string location="",message="",child="";
    private bool error;
    private RoomInfo[] rooms=Array.Empty<RoomInfo>();
    private int selected=-1,offset,focus,hover=-1;
    private const int Rows=4;
    private readonly List<(Rectangle Rect,Action Run)> hits=new();
    private const int Ink=0x08131E,Dark=0x0F202D,Tile=0x162D3E,Line=0x284252,
        White=0xF2F9FF,Soft=0xABBFCE,Mint=0x6AF3D4,Fire=0xFF986E;
    private static Color C(int rgb)=>Color.FromArgb(rgb>>16,(rgb>>8)&255,rgb&255);
    private float Zoom=>ClientSize.Width/800f;
    private string Map=>snow?"Белый квартал":"Порт 17";
    private readonly System.Windows.Forms.Timer poll=new(){Interval=75};
    private readonly CancellationTokenSource cancel=new();
    private Func<bool>? collect;
    private Action? abandon;
    private bool lastConnected;

    private readonly Dictionary<(int,bool,bool),Font> cache=new();

    internal RoomPicker(bool ice,int count,FolderMatch? active=null,bool replace=false)
    {
        originalSnow=snow=ice;bots=count;original=active;replaceMatch=replace;
        Text="Перехват   /   Сетевая игра";
        StartPosition=FormStartPosition.CenterParent;
        AutoScaleMode=AutoScaleMode.None;
        FormBorderStyle=FormBorderStyle.FixedDialog;
        MinimizeBox=MaximizeBox=ShowInTaskbar=ShowIcon=false;
        KeyPreview=DoubleBuffered=true;BackColor=C(Ink);
        var bounds=Screen.FromPoint(Cursor.Position).WorkingArea;
        float z=Math.Min(DeviceDpi/96f,Math.Min((bounds.Width-32)/800f,(bounds.Height-64)/548f));
        ClientSize=new((int)(800*z),(int)(548*z));
        page=active==null?Page.Role:Page.Session;
        poll.Tick+=Poll;
    }
    protected override void OnShown(EventArgs e){base.OnShown(e);poll.Start();}
    protected override void Dispose(bool disposing)
    {
        if(disposing&&!IsDisposed)
        {
            poll.Dispose();cancel.Cancel();abandon?.Invoke();abandon=null;collect=null;
            pending?.Dispose();pending=null;cancel.Dispose();
            foreach(var font in cache.Values)font.Dispose();
        }
        base.Dispose(disposing);
    }
    private void Poll(object? sender,EventArgs e)
    {
        if(collect is {} tick&&tick()){collect=null;abandon=null;Invalidate();}
        if(Current is {} session&&session.Connected!=lastConnected){lastConnected=session.Connected;Invalidate();}
    }
    // SMB can be slow. Polling keeps all WinForms / CAD calls on the UI thread.
    private void Work<T>(string text,Func<CancellationToken,T> doWork,Action<T> done)
    {
        var token=cancel.Token;
        var job=Task.Run(()=>doWork(token),token);
        Message(text);
        abandon=()=>job.ContinueWith(t=>{
            if(t.IsCompletedSuccessfully&&t.Result is IDisposable resource)resource.Dispose();
            else _=t.Exception;
        },TaskScheduler.Default);
        collect=()=>{
            if(!job.IsCompleted)return false;
            try{Message("");done(job.GetAwaiter().GetResult());}
            catch(Exception e){Message(FolderMatch.Explain(e),true);}
            return true;
        };
    }
    private void Message(string text,bool warning=false){message=text;error=warning;Invalidate();}
    private void MoveTo(Page next)
    {
        page=next;focus=0;hover=-1;offset=0;selected=-1;location="";
        rooms=Array.Empty<RoomInfo>();Message("");hits.Clear();
    }
    private void Back()
    {
        if(collect!=null||page is Page.Role or Page.Session){DialogResult=DialogResult.Cancel;Close();return;}
        MoveTo(Page.Role);
    }
    private void Browse(bool file=false)
    {
        if(file)
        {
            using var f=new OpenFileDialog{Title="Приглашение в игру",Filter="Матч Перехвата (*.room)|*.room",RestoreDirectory=true};
            if(f.ShowDialog(this)==DialogResult.OK)Choose(f.FileName);
            return;
        }
        using var d=new FolderBrowserDialog{UseDescriptionForTitle=true,ShowNewFolderButton=page==Page.Create,
            Description=page==Page.Create?"Куда сохранить новый матч?":"Папка матча или общий каталог игр"};
        if(d.ShowDialog(this)==DialogResult.OK)Choose(d.SelectedPath);
    }
    private void Paste()
    {
        try{Choose(Clipboard.GetText().Trim().Trim('"'));}
        catch(Exception){Message("Не удалось вставить путь. Выберите папку вручную.",true);}
    }
    private void Choose(string path)
    {
        if(string.IsNullOrWhiteSpace(path)||!Path.IsPathFullyQualified(path))
        {Message("Укажите полный путь к общей папке или файлу матча.",true);return;}
        location=path;focus=0;hover=-1;
        if(page==Page.Find){RefreshRooms();return;}
        child="Intercept-"+DateTime.Now.ToString("yyyyMMdd-HHmmss");
        Message("");
    }
    private void RefreshRooms()
    {
        var path=location;
        if(path.Length==0){Browse();return;}
        var current=selected>=0?rooms[selected]:null;
        rooms=Array.Empty<RoomInfo>();offset=0;selected=-1;
        Work("Проверяем доступность матчей…",token=>FolderMatch.Find(path,token),found=>{
            rooms=found;
            if(rooms.Length==0){Message("Матчей нет. Уточните папку или попросите у ведущего путь к файлу .room.",true);return;}
            selected=Array.FindIndex(rooms,r=>r.Folder==current?.Folder);
            if(selected<0)selected=0;
            offset=selected/Rows*Rows;
            SelectRow(selected);
        });
    }
    private void SelectRow(int index)
    {
        selected=index;var r=rooms[index];
        if(r.Status!=RoomStatus.Available)Message(r.Problem,true);
        else if(r.Snow!=originalSnow)Message("У ведущего другая карта. При входе откроется «"+r.Map+"»."+
            (replaceMatch?" Текущая партия завершится.":""));
        else Message("Второе место свободно. Вы будете играть за союзника ведущего.");
    }
    private void SwitchPage(int delta)
    {
        offset+=delta*Rows;focus=0;hover=-1;
        SelectRow(offset);
    }
    private string Destination=>subfolder?Path.Combine(location,child):location;
    private void Host()
    {
        if(bots>BattleSize.Network){Message("Большие составы доступны в одиночной игре. Для сети выберите до 8 на 8.",true);return;}
        if(bots<3){Message("Для матча нужны минимум 3 бота. Измените состав в меню.",true);return;}
        if(location.Length==0){Browse();return;}
        string folder=Destination;
        bool nested=subfolder,ice=snow;
        string parent=location;
        Work("Создаём комнату…",token=>{
            token.ThrowIfCancellationRequested();
            if(nested)
            {
                if(!Directory.Exists(parent))throw new DirectoryNotFoundException();
                if(Directory.Exists(folder)||File.Exists(folder))throw new IOException("Такое имя уже занято. Выберите другую папку.");
                Directory.CreateDirectory(folder);
            }
            token.ThrowIfCancellationRequested();
            return FolderMatch.Create(folder,ice,bots);
        },Connected);
    }
    private void Join()
    {
        if(selected<0)return;
        var r=rooms[selected];
        if(r.Status!=RoomStatus.Available){Message(r.Problem,true);return;}
        Work("Проверяем место…",token=>FolderMatch.Join(r),Connected);
    }
    private void Connected(FolderMatch session)
    {
        pending=session;snow=session.Snow;MoveTo(Page.Session);
        if(!session.Host)AcceptRoom();
    }
    private void AcceptRoom(){DialogResult=DialogResult.OK;}
    private void CopyInvite()
    {
        try{Clipboard.SetText(Current!.Folder);Message("Путь скопирован. Передайте его второму игроку.");}
        catch(Exception){Message("Буфер обмена занят. Повторите попытку.",true);}
    }
    private int Hit(Point pt)=>hits.FindIndex(h=>h.Rect.Contains((int)(pt.X/Zoom),(int)(pt.Y/Zoom)));
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);int over=Hit(e.Location);
        if(hover!=over){hover=over;Cursor=over>=0?Cursors.Hand:Cursors.Default;Invalidate();}
    }
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if(e.Button==MouseButtons.Left&&collect==null)ActivateHit(Hit(e.Location));
    }
    private void ActivateHit(int index)
    {
        if(index<0||index>=hits.Count||collect!=null)return;
        var run=hits[index].Run;hover=-1;focus=index;
        run();
        if(!IsDisposed&&DialogResult==DialogResult.None){Invalidate();Update();}
    }
    protected override bool ProcessCmdKey(ref Message msg,Keys keys)
    {
        if(keys==Keys.Escape){Back();return true;}
        if(collect!=null)return true;
        if(keys==(Keys.Control|Keys.V)&&page is Page.Find or Page.Create){Paste();return true;}
        if(keys==Keys.F5&&page==Page.Find){RefreshRooms();return true;}
        if(hits.Count>0)
        {
            if(keys is Keys.Enter or Keys.Space){ActivateHit(focus);return true;}
            if(keys is Keys.Tab or (Keys.Shift|Keys.Tab) or Keys.Up or Keys.Down or Keys.Left or Keys.Right)
            {
                int d=keys is Keys.Up or Keys.Left or (Keys.Shift|Keys.Tab)?-1:1;
                hover=-1;focus=(focus+d+hits.Count)%hits.Count;Invalidate();return true;
            }
        }
        return base.ProcessCmdKey(ref msg,keys);
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var state=e.Graphics.Save();
        var g=e.Graphics;g.ScaleTransform(Zoom,Zoom);
        g.SmoothingMode=SmoothingMode.AntiAlias;
        g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        hits.Clear();
        void Box(int x,int y,int w,int h,int fill,int edge=0)
        {
            using var brush=new SolidBrush(C(fill));g.FillRectangle(brush,x,y,w,h);
            if(edge>0){using var pen=new Pen(C(edge));g.DrawRectangle(pen,x,y,w,h);}
        }
        void TextAt(int x,int y,int w,string s,int size=15,int col=White,bool bold=false,bool mono=false,bool center=false)
        {
            if(!cache.TryGetValue((size,bold,mono),out var f))
            {
                f=new Font(mono?"Consolas":"Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);
                cache[(size,bold,mono)]=f;
            }
            using var brush=new SolidBrush(C(col));
            using var format=new StringFormat(StringFormat.GenericTypographic){Alignment=center?StringAlignment.Center:StringAlignment.Near,
                LineAlignment=StringAlignment.Center,Trimming=StringTrimming.EllipsisCharacter,FormatFlags=StringFormatFlags.NoWrap};
            g.DrawString(s,f,brush,new RectangleF(x,y-20,w,40),format);
        }
        bool Hot(int x,int y,int w,int h,Action run)
        {
            if(collect!=null)return false;
            hits.Add((new Rectangle(x,y,w,h),run));
            return hits.Count-1==(hover<0?focus:hover);
        }
        void Button(int x,int y,int w,string name,Action run,bool primary=false,bool enabled=true,bool marked=false)
        {
            bool over=enabled&&Hot(x,y,w,42,run);
            Box(x,y,w,42,!enabled?Dark:primary?over?0xA7FFE5:Mint:over||marked?0x20404A:Tile,
                over||marked?Mint:primary&&enabled?Mint:Line);
            TextAt(x,y+21,w,name,15,!enabled?0x728B9B:primary?Ink:marked?Mint:White,true,false,true);
        }
        void Role(int x,bool host)
        {
            int color=host?Mint:Fire;
            bool over=Hot(x,147,354,235,()=>MoveTo(host?Page.Create:Page.Find));
            Box(x,147,354,235,over?0x173645:Dark,over?color:Line);
            Box(x,147,354,4,over?color:Line);
            using var pen=new Pen(C(color),2.6f);
            int k=x+48;
            g.DrawPolygon(pen,new Point[]{new(k,177),new(k+23,190),new(k+23,216),new(k,229),new(k-23,216),new(k-23,190)});
            g.DrawLine(pen,k-10,203,k+10,203);
            if(host)g.DrawLine(pen,k,193,k,213);
            else{g.DrawLine(pen,k+2,195,k+10,203);g.DrawLine(pen,k+2,211,k+10,203);}
            TextAt(x+88,203,220,host?"01   /   ВЕДУЩИЙ":"02   /   ВТОРОЙ ИГРОК",15,color,true,true);
            TextAt(x+22,265,321,host?"Создать матч":"Присоединиться к матчу",23,White,true);
            TextAt(x+22,303,310,host?"Выбери карту и общую папку.":"Открой папку ведущего или",16,Soft);
            TextAt(x+22,326,310,host?"Передай путь второму игроку.":"выбери его файл .room.",16,Soft);
            TextAt(x+22,357,280,host?"Настроить матч    →":"Найти матч    →",15,color,true);
        }
        void PathBox(int y,string path)
        {
            Box(36,y,728,38,Dark,Line);
            TextAt(50,y+19,698,path.Length==0?"Путь пока не выбран":path.Length<=78?path:"…"+path[^76..],14,Soft,false,true);
        }
        Box(0,0,800,548,Ink);
        for(int i=0;i<3;i++)
        {
            using var b=new SolidBrush(C(i==2?Fire:Mint));int x=36+i*12;
            g.FillPolygon(b,new Point[]{new(x+9,27),new(x+18,27),new(x+9,50),new(x,50)});
        }
        TextAt(91,38,375,"ПЕРЕХВАТ    /    СЕТЕВАЯ ИГРА",15,White,true,true);
        TextAt(555,38,218,"2 ИГРОКА   •   ОБЩАЯ ПАПКА",13,Mint,true,true);
        TextAt(36,96,734,page switch{Page.Role=>"Как будем играть?",Page.Create=>"Создать матч",Page.Find=>"Присоединиться к матчу",_=>Current!.Host?"Твой матч":"Ты в матче"},29,White,true);
        if(page==Page.Role)
        {
            Role(36,true);Role(410,false);
            TextAt(36,418,727,"Подойдёт общая сетевая папка с доступом на чтение и запись у обоих игроков.",16,Soft);
        }
        else if(page==Page.Create)
        {
            void PickMap(bool ice){snow=ice;Message(replaceMatch&&snow!=originalSnow?"Смена карты завершит текущую партию после подтверждения.":"");}
            Button(36,138,212,"Порт 17",()=>PickMap(false),marked:!snow);
            Button(260,138,212,"Белый квартал",()=>PickMap(true),marked:snow);
            TextAt(490,159,270,"Ботов в начале    "+bots,16,bots<3?Fire:Soft);
            TextAt(36,213,728,"Куда сохранить матч",17,White,true);
            Button(36,239,222,"Выбрать папку",()=>Browse());
            Button(270,239,190,"Вставить путь",Paste);
            Button(472,239,292,subfolder?"✓   Новая подпапка":"+   Новая подпапка",()=>{subfolder=!subfolder;Message("");},marked:subfolder);
            PathBox(298,location.Length==0?"":Destination);
            TextAt(36,369,726,subfolder?"В указанной папке появится отдельный каталог для этой партии.":"Выбери пустую папку или включи «Новая подпапка».",16,Soft);
            TextAt(36,397,726,bots>BattleSize.Network?"Для сети выберите до 8 на 8 в начальном составе.":bots<3?"Сначала увеличь число ботов в настройках матча до трёх или больше.":"После создания можно скопировать приглашение.",15,bots<3?Fire:Soft);
            Button(492,483,272,"Создать матч",Host,true,location.Length>0&&bots is >=3 and <=BattleSize.Network);
        }
        else if(page==Page.Find)
        {
            Button(36,130,206,location.Length==0?"Выбрать папку":"Другая папка",()=>Browse());
            Button(252,130,165,"Файл .room",()=>Browse(true));
            Button(427,130,172,"Вставить путь",Paste);
            Button(609,130,155,"Обновить   F5",RefreshRooms,enabled:location.Length>0);
            PathBox(184,location);
            if(rooms.Length==0)
            {
                TextAt(36,290,728,location.Length>0?"Здесь пока нет доступных матчей":"Получил путь от ведущего?",21,White,true,false,true);
                TextAt(36,326,728,"Можно выбрать саму комнату или папку, где лежат все матчи.",16,Soft,false,false,true);
                TextAt(36,357,728,"Поиск ничего не создаёт.",15,Mint,false,false,true);
            }
            for(int i=offset;i<Math.Min(rooms.Length,offset+Rows);i++)
            {
                int row=i,y=237+(i-offset)*46;
                var r=rooms[i];bool active=i==selected;
                bool over=Hot(36,y,728,41,()=>SelectRow(row));
                Box(36,y,728,41,active?0x174047:over?Tile:Dark,active?Mint:over?Soft:Line);
                TextAt(49,y+20,331,r.Name,16,White,true);
                TextAt(390,y+20,175,r.Map,15,Soft);
                TextAt(568,y+20,186,r.Label,15,r.Status==RoomStatus.Available?Mint:Fire,true);
            }
            if(rooms.Length>Rows)
            {
                Button(177,483,52,"←",()=>SwitchPage(-1),enabled:offset!=0);
                TextAt(230,504,91,$"{offset/Rows+1} / {(rooms.Length+Rows-1)/Rows}",14,Soft,true,true,true);
                Button(322,483,52,"→",()=>SwitchPage(1),enabled:offset+Rows<rooms.Length);
            }
            bool canJoin=selected>=0&&rooms[selected].Status==RoomStatus.Available;
            Button(436,483,328,canJoin&&rooms[selected].Snow!=originalSnow?"Сменить карту и войти":"Войти в матч",Join,true,canJoin);
        }
        else if(Current is {} session)
        {
            Box(36,138,728,112,Dark,Line);
            TextAt(56,170,690,session.Host?"ВЕДУЩИЙ   /   "+Map:"ВТОРОЙ ИГРОК   /   "+Map,16,Mint,true,true);
            TextAt(56,214,686,session.Name,21,White,true);
            TextAt(36,284,719,session.Connected?"Подключено":session.Host?"Ждём второго игрока":"Ожидание ведущего",20,session.Connected?Mint:Fire,true);
            PathBox(315,session.Folder);
            Button(36,371,268,"Скопировать путь к матчу",CopyInvite);
            TextAt(323,391,442,"Передай путь через локальную сеть.",15,Soft);
            if(original!=null)Button(36,483,220,"Выйти из комнаты",()=>{ExitRequested=true;AcceptRoom();});
            else TextAt(36,504,356,"Esc    Закрыть созданную комнату",14,Soft);
            Button(492,483,272,original==null?"К игре   →":"Вернуться",()=>{if(original==null)AcceptRoom();else Back();},true);
        }
        if(message.Length>0)TextAt(36,450,728,message,15,error?Fire:Mint);
        else if(page==Page.Role)TextAt(36,450,728,"Завоевание    /    "+Map,14,Mint,true,true);
        else if(page==Page.Session)TextAt(36,450,728,"При необходимости нажми F6 для продолжения игры после закрытия окна.",15,Soft);
        if(page!=Page.Session)Button(36,483,130,page==Page.Role?"Закрыть":"←   Назад",Back);
        if(focus>=hits.Count)focus=0;
        g.Restore(state);
    }
}
#endif
