namespace CadDustLab;

internal sealed partial class UpdatePanel
{
    private enum Hit { None, Main, Close, Options, Automatic, Build, Reset }
    private readonly UpdateFeed feed;
    private Hit hover;
    private bool options,confirm;
    private bool canReset;
    internal bool Open {get;private set;}
    internal UpdateState? Preview {get;set;}
    internal UpdateState State=>Preview??feed.State;
    internal bool Ended {get;private set;}
    internal UpdatePanel(UpdateFeed feed)=>this.feed=feed;

    internal void Match(bool complete)
    {
        Ended=complete;
        feed.Match(complete);
    }

    internal void Toggle()
    {
        Open=!Open;
        options=confirm=false;
        hover=Hit.None;
        if(Open)canReset=feed.CanReset;
    }

    internal bool Compact {get;set;}
    internal bool BadgeHit(double x,double y,bool lobby)
    {
        var (left,top)=BadgeAt(lobby);
        return x>=left&&x<left+360&&y>=top&&y<top+54;
    }

    private (int,int) BadgeAt(bool lobby)
    {
#if LINUX
        if(lobby)return Compact?(520,33):(1176,33);
#else
        if(lobby)return (352,819);
#endif
        return (1180,36);
    }

    private Hit Target(double x,double y)
    {
        if(x is >=1200 and <1260&&y is >=190 and <250)return Hit.Close;
        if(x is >=365 and <1235&&y is >=515 and <601)return Hit.Main;
        if(x is >=365 and <1030&&y is >=632 and <702)return Hit.Automatic;
        if(x is >=1045 and <1235&&y is >=632 and <702)return Hit.Options;
        if(options&&x is >=365 and <1235)
        {
            if(y is >=307 and <398)return Hit.Build;
            if(canReset&&y is >=404 and <493)return Hit.Reset;
        }
        return Hit.None;
    }

    internal void Move(double x,double y)=>hover=Target(x,y);
    internal void Click(double x,double y)=>Select(Target(x,y));

    internal void Key(int key)
    {
        if(key==27||key==0x78)
        {
            if(options&&key==27)options=confirm=false;
            else Toggle();
        }
        else if(key is 13 or 32)Select(Hit.Main);
    }

    private void Select(Hit hit)
    {
        if(hit==Hit.Close){Toggle();return;}
        if(Preview!=null)return;
        switch(hit)
        {
            case Hit.Automatic: feed.Configure(!feed.Automatic,feed.Build);break;
            case Hit.Build: feed.Configure(feed.Automatic,!feed.Build);break;
            case Hit.Options: options=!options;confirm=false;break;
            case Hit.Reset: if(!State.Busy)confirm=!confirm;break;
            case Hit.Main:
                if(options)
                {
                    if(confirm)feed.Reset();
                    options=confirm=false;
                }
                else if(State.Phase==UpdatePhase.Available)feed.Download();
                else if(State.Phase is UpdatePhase.Installed or UpdatePhase.Reset)Toggle();
                else if(!State.Busy)feed.Check(manual:true);
                break;
        }
    }

    internal abstract class Surface
    {
        internal abstract void Rect(double x,double y,double w,double h,int color,double alpha=1);
        internal abstract void Poly(int color,params double[] coords);
        internal abstract void Line(double x,double y,double x2,double y2,double width,int color);
        internal abstract void Circle(double x,double y,double radius,int color,double stroke=0);
        internal abstract void Text(double x,double y,string text,int size,int color,bool bold=false,bool mono=false,bool center=false);
    }

    private const int White=0xF1F8FF,Mint=0x65F4D6,Orange=0xFF995D,Muted=0xABC4D3,Navy=0x0B1927;
    private static int Blend(int a,int b,double t)
    {
        int Part(int shift)=>(int)Math.Round(((a>>shift)&255)*(1-t)+((b>>shift)&255)*t);
        return Part(16)<<16|Part(8)<<8|Part(0);
    }

    internal void Draw(Surface g,bool lobby,bool badge)
    {
        var s=State;
        if(!Open)
        {
            if(!badge)return;
            var (x,y)=BadgeAt(lobby);
            var (label,color)=s.Phase switch
            {
                UpdatePhase.Available=>("Есть обновление",Mint),
                UpdatePhase.Installed=>("Установлено",Mint),
                UpdatePhase.Checking=>("Проверка…",Muted),
                UpdatePhase.Downloading=>("Загрузка…",Mint),
                UpdatePhase.Building=>("Сборка…",Mint),
                UpdatePhase.Offline=>("Нет сети",Orange),
                UpdatePhase.Failed=>("Ошибка обновления",Orange),
                UpdatePhase.Current=>("Версия актуальна",Muted),
                _=>("Обновления",Muted)
            };
            g.Rect(x,y,360,54,s.Phase==UpdatePhase.Available?0x123C40:0x112434);
            g.Rect(x+12,y+10,51,34,0x203C4A);
            g.Text(x+37,y+27,"F9",19,Mint,true,true,true);
            g.Circle(x+85,y+27,4.5,color);
            g.Text(x+102,y+27,label,21,color,true);
            return;
        }

        g.Rect(0,0,1600,900,0x010913,.78);
        g.Rect(326,188,960,548,0x000508,.54);
        g.Rect(319,175,962,550,0x375261);
        g.Rect(320,176,960,548,Navy);
        if(!options)Landscape(g,s.Phase);
        g.Rect(320,176,960,3,0x33596A);
        g.Rect(320,176,172,3,Mint);
        for(int i=0;i<3;i++)
        {
            int x=365+i*14;
            g.Poly(i==2?Orange:Mint,x,235,x+9,235,x+22,205,x+13,205);
        }
        g.Text(435,220,"ПЕРЕХВАТ",22,White,true,true);
        g.Text(573,220,options?"/   ПАРАМЕТРЫ":"/   ОБНОВЛЕНИЯ",19,Muted,false,true);
        g.Rect(1207,197,46,46,hover==Hit.Close?0x366273:0x0A1B2A,.92);
        g.Line(1221,211,1239,229,2.4,White);
        g.Line(1239,211,1221,229,2.4,White);

        if(options)Options(g,s);
        else Status(g,s);

        g.Rect(365,622,870,1,0x233B4A);
        Switch(g,366,667,feed.Automatic,hover==Hit.Automatic);
        g.Text(450,667,"Проверять при запуске и после матча",22,hover==Hit.Automatic?White:Muted);
        int gear=hover==Hit.Options?Mint:Muted;
        for(int i=0;i<3;i++)
        {
            int y=658+i*9,x=i==1?1085:1097;
            g.Line(1078,y,1104,y,2,gear);
            g.Circle(x,y,3.8,gear);
        }
        g.Text(1121,667,options?"Назад":"Настройки",20,gear,true);
    }

    private static void Switch(Surface g,int x,int y,bool on,bool hot)
    {
        int c=on?(hot?0xACFFEB:Mint):(hot?0x547285:0x304656);
        g.Rect(x+15,y-15,33,30,c);
        g.Circle(x+15,y,15,c);g.Circle(x+48,y,15,c);
        g.Circle(x+(on?48:15),y,10,on?Navy:White);
    }

    private void Options(Surface g,UpdateState s)
    {
        g.Text(366,278,"Способ установки",31,White,true);
        g.Rect(365,307,870,90,hover==Hit.Build?0x1B3648:0x122839);
        g.Text(389,334,"Собирать из исходников",23,White,true);
        g.Text(389,370,"Нужен .NET SDK 10.0.203. При ошибке загрузится готовая версия.",18,Muted);
        Switch(g,1140,352,feed.Build,hover==Hit.Build);
        if(canReset)
        {
            g.Rect(365,404,870,89,hover==Hit.Reset?0x263646:0x122839);
            g.Text(389,433,"Вернуться к исходной версии",22,confirm?Orange:White,true);
            g.Text(389,469,"После перезапуска откроется исходная сборка. Проверки отключатся.",18,Muted);
            g.Text(1173,448,confirm?"✓":"›",31,Orange,true,false,true);
        }
        else g.Text(366,450,"Исходная сборка уже используется.",20,Muted);
        Button(g,confirm?"Подтвердить возврат":"Готово",confirm?Orange:Mint);
    }

    private void Button(Surface g,string label,int fill,bool download=false)
    {
        int color=hover==Hit.Main?Blend(fill,White,.32):fill;
        g.Poly(color,365,515,1235,515,1235,584,1218,601,365,601);
        g.Text(download?825:800,558,label,28,Navy,true,false,true);
        if(download)
        {
            g.Line(615,541,615,562,3,Navy);
            g.Line(605,553,615,563,3,Navy);g.Line(625,553,615,563,3,Navy);
            g.Line(600,562,600,572,3,Navy);g.Line(630,562,630,572,3,Navy);
            g.Line(599,572,631,572,3,Navy);
        }
    }

    private void Status(Surface g,UpdateState s)
    {
        var (title,description,button)=s.Phase switch
        {
            UpdatePhase.Checking=>("Проверяем версию","Ищем новые выпуски на GitHub.",""),
            UpdatePhase.Available=>("Есть обновление",feed.Build?"Соберём игру из проверенных исходников.":"Изменения вступят в силу после перезапуска.","Скачать и установить"),
            UpdatePhase.Current=>("Версия актуальна","Установлен последний выпуск игры.","Проверить ещё раз"),
            UpdatePhase.Building=>("Собираем игру","Можно закрыть панель и продолжить игру.",""),
            UpdatePhase.Downloading=>("Загружаем файлы","Можно закрыть панель и продолжить игру.",""),
            UpdatePhase.Installed=>("Обновление готово","Новая версия запустится при следующем входе.","Закрыть"),
            UpdatePhase.Reset=>("Возврат настроен","Перезапустите игру для возврата к исходной версии.","Закрыть"),
            UpdatePhase.Offline=>("Нет связи с GitHub","Можно продолжить игру без подключения.","Повторить проверку"),
            UpdatePhase.Failed=>("Ошибка обновления","Текущая версия игры осталась на месте.","Повторить проверку"),
            _=>("Обновления игры","Проверка по запросу. Можно играть без сети.","Проверить сейчас")
        };
        bool error=s.Phase is UpdatePhase.Offline or UpdatePhase.Failed;
        int accent=error?Orange:Mint;
        g.Circle(372,292,5,accent);
        g.Text(392,292,(OperatingSystem.IsWindows()?"WINDOWS":"LINUX")+" x64   /   "+Updates.Version,19,accent,true,true);
        g.Text(363,350,title,41,White,true);
        g.Text(367,403,description,21,0xC4D8E3);
        string current=Updates.Current==0?"Локальная сборка":$"Сборка {Updates.Current}";
        if(s.Phase==UpdatePhase.Current&&s.Release!=null)current="Сборка "+s.Release.Number;
        g.Text(367,460,current,20,Muted,true,true);
        if(s.Release is {} r&&s.Phase!=UpdatePhase.Current)
        {
            int x=Updates.Current==0?596:540;
            g.Line(x,460,x+29,460,2,Mint);g.Line(x+21,452,x+29,460,2,Mint);g.Line(x+21,468,x+29,460,2,Mint);
            g.Text(x+48,460,"Сборка "+r.Number,20,Mint,true,true);
        }
        if(!s.Busy){Button(g,button,accent,s.Phase==UpdatePhase.Available);return;}
        g.Rect(365,515,870,86,0x122A3B);
        string stage=s.Phase switch{UpdatePhase.Checking=>"Проверка выпуска",UpdatePhase.Building=>"Локальная сборка",_=>"Скачивание и установка"};
        g.Text(390,544,stage,21,White,true);
        g.Rect(390,574,820,5,0x294351);
        if(s.Total>0)
        {
            double progress=Math.Clamp((double)s.Bytes/s.Total,0,1);
            g.Rect(390,574,820*progress,5,Mint);
            g.Text(1128,544,$"{progress:P0}",21,Mint,true,true);
        }
        else g.Rect(390+335*(1+Math.Sin(Environment.TickCount64*.003)),574,150,5,Mint);
    }
}
