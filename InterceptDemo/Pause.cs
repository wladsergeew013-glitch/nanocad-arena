using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace CadDustLab;
internal sealed partial class GameWindow
{
    private int pauseTab,pauseHover=-1;
    private static Rectangle PauseRect(int n)=>n switch
    {
        <5=>new(80,302+n*89,473,73),
        16=>new(689,463,481,73),
        17=>new(1216,139,116,54),
        18=>new(1336,139,127,54),
        14=>new(694,628,367,74),
        15=>new(1078,628,367,74),
        _=>new(683,217+(n-5)*67,780,57)
    };
    private int PauseHit(Point p,out int dir)
    {
        var q=canvas.Local(p);dir=q.X<1315?-1:1;
        if(pauseTab==1)
        {
            for(int i=17;i<=18;i++)if(PauseRect(i).Contains((int)q.X,(int)q.Y))return i;
            if(PauseRect(5).Contains((int)q.X,(int)q.Y)&&q.X is >=1010 and <=1167)
                dir=MatchPlan.SensitivityAt(q.X,1016,144)-game.MouseSensitivity;
        }
        if(pauseTab==0&&!game.Demolition&&PauseRect(16).Contains((int)q.X,(int)q.Y))return 16;
        for(int i=0;i<16;i++)
            if((i<5||pauseTab==1&&i is >=5 and <14||pauseTab==4&&i>=14)&&
                PauseRect(i).Contains((int)q.X,(int)q.Y))return i;
        return -1;
    }
    private void PauseCommand(int button,int dir)
    {
        switch(button)
        {
            case 0:SetPlaying(true);return;
            case 1:case 2:case 4:pauseTab=button;break;
            case 3:PickMatch(game.Demolition);plan=plan with{Map=scene.Arena};return;
            case 5:game.SetSensitivity(game.MouseSensitivity+dir);break;
            case 6:game.SetDifficulty((game.Difficulty+dir+Combat.BotSkills.Length)%Combat.BotSkills.Length);break;
            case 7:OpenVolume();return;
            case 8:radioMode=(radioMode+dir+3)%3;break;
            case 9:scene.DetailedLinework=!scene.DetailedLinework;break;
            case 10:showFps=!showFps;break;
            case 11:ToggleFull();break;
            case 12:game.NextHud(dir);break;
            case 13:
                game.ChangeTeam(game.PlayerTeam==Team.T?Team.CT:Team.T,player);camera.Reset();
                break;
            case 14:pauseTab=0;break;
            case 15:Close();return;
            case 17:case 18:game.SetHand(button==17);break;
            case 16:if(!verifying&&!game.Demolition)OpenRoom(false);return;
        }
        Invalidate();
    }
    private void DrawPause(Graphics g)
    {
        var saved=g.Save();g.Clear(Color.FromArgb(6,14,24));canvas.Logical(g);
        g.SmoothingMode=SmoothingMode.AntiAlias;g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
        g.InterpolationMode=InterpolationMode.HighQualityBicubic;
        const int mint=0x65F1D4,fire=0xFF946D,white=0xF5FAFC,dim=0xAFC3D0,ink=0x0B1924;
        Color ColorOf(int rgb,int a=255)=>Color.FromArgb(a,(rgb>>16)&255,(rgb>>8)&255,rgb&255);
        void R(Rectangle rect,int c,int a=255)
        {
            using var brush=new SolidBrush(ColorOf(c,a));g.FillRectangle(brush,rect);
        }
        void T(float x,float y,string text,float size,int c=white,bool bold=false,bool mono=false,bool center=false)
        {
            using var font=new Font(mono?"Consolas":"Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);
            using var brush=new SolidBrush(ColorOf(c));
            using var fmt=new StringFormat(StringFormat.GenericTypographic){Alignment=center?StringAlignment.Center:StringAlignment.Near,LineAlignment=StringAlignment.Center};
            g.DrawString(text,font,brush,x,y,fmt);
        }
        bool bomb=game.Demolition,ice=scene.Arena.Snow,east=game.PlayerTeam==Team.CT;
        var art=bomb||ice?maps:harbor;
        int h=art.Height/(art==maps?2:1);
        var rect=new Rectangle(0,0,1600,900);
        double zoom=Math.Max(1600d/art.Width,900d/h);
        int sx=(int)(1600/zoom),sy=(int)(900/zoom);
        g.DrawImage(art,rect,(art.Width-sx)/2,(bomb?h:0)+(h-sy)/2,sx,sy,GraphicsUnit.Pixel);
        using var fade=new LinearGradientBrush(rect,ColorOf(0x06121F,255),ColorOf(0x06121F,38),0f);
        fade.Blend=new Blend{Positions=new[]{0f,.26f,.64f,1f},Factors=new[]{0f,.04f,.93f,1f}};
        g.FillRectangle(fade,rect);
        using var baseFade=new LinearGradientBrush(new Rectangle(0,390,1600,510),ColorOf(ink,0),ColorOf(0x06101E,250),90f);
        g.FillRectangle(baseFade,0,390,1600,510);
        for(int n=0;n<3;n++)
        {
            float x=82+18*n;
            using var b=new SolidBrush(ColorOf(n==2?fire:mint));
            g.FillPolygon(b,new PointF[]{new(x,93),new(x+13,93),new(x+29,56),new(x+16,56)});
        }
        T(163,73,"ПЕРЕХВАТ",27,white,true);
        T(80,181,autoPaused?"Автопауза":"Пауза",68,white,true);
        T(83,250,autoPaused?"Окно снова активно. Матч приостановлен.":"Вы можете вернуться в любой момент.",21,dim);
        string[] labels={"Продолжить","Настройки","Управление","Новый матч","Выйти из игры"};
        for(int n=0;n<5;n++)
        {
            var a=PauseRect(n);bool over=n==pauseHover,selected=n==pauseTab;
            R(a,n==0?(over?0xABFFEC:mint):over?0x33536A:selected?0x234454:0x12283B,n==0?255:234);
            if(selected&&n!=0)R(new(a.X,a.Y,5,a.Height),n==4?fire:mint);
            T(a.X+24,a.Y+35,labels[n],27,n==0?ink:n==4?fire:white,true);
            T(a.Right-53,a.Y+35,n==0?"ESC":n==3?"F4":"›",n is 0 or 3?20:31,n==0?ink:dim,true,true,true);
        }
        T(81,825,"ESC   /   ENTER     Вернуться в бой",20,dim,true,true);
        string team=bomb?(east?"Защита":"Атака"):UiLanguage.Russian.Faction(east);
        if(pauseTab==0)
        {
            if(!bomb)
            {
                var a=PauseRect(16);
                R(a,pauseHover==16?0x285062:0x102436,245);
                T(a.X+25,a.Y+35,"F8",21,mint,true,true);
                T(a.X+90,a.Y+35,game.RoomLink==null?"Сетевая игра":game.IsGuest?"Комната   /   Второй игрок":"Комната   /   Ведущий",24,white,true);
            }
            R(new(689,558,835,244),0x071624,222);
            R(new(689,558,103,5),east?mint:fire);
            T(730,606,bomb?"ЗАКЛАДКА    /    РАУНД "+game.RoundNumber+" ИЗ "+game.RoundLimit:"ЗАВОЕВАНИЕ    /    "+team.ToUpperInvariant(),23,east?mint:fire,true,true);
            T(727,669,scene.Arena.Name(game.Language),50,white,true);
            int seconds=(int)game.Remaining;
            T(732,750,$"{seconds/60:00}:{seconds%60:00}      УСТРАНЕНИЯ   {game.Kills}      ПОТЕРИ   {game.Deaths}",23,dim,true,true);
        }
        else
        {
            R(new(635,81,879,770),0x091927,246);
            R(new(680,121,44,5),mint);R(new(732,121,11,5),fire);
            T(680,167,pauseTab==1?"Настройки матча":pauseTab==2?"Управление":"Завершить игру?",37,white,true);
            if(pauseTab==1)
            {
                T(1107,166,"Оружие",22,dim);
                for(int i=17;i<=18;i++)
                {
                    var r=PauseRect(i);bool selected=game.LeftHanded==(i==17);
                    R(r,selected?0x194643:pauseHover==i?0x234556:0x132A3C);
                    if(selected)R(new(r.X,r.Bottom-3,r.Width,3),mint);
                    T(r.X+r.Width/2,166,i==17?"Слева":"Справа",21,selected?mint:dim,selected,false,true);
                }
                string On(bool on)=>on?"Вкл":"Выкл";
                string[] titles={"Чувствительность мыши","Сложность","Громкость","Адъютант","Графика","Счётчик FPS","Во весь экран","Размер интерфейса","Смена стороны"};
                string[] values={game.MouseSensitivity.ToString(),Combat.BotSkills[game.Difficulty].Name,game.SoundOn?game.Levels.Master+"%":"Выкл",
                    radioMode==0?"Выкл":radioMode==1||!game.SoundOn?"Текст":"Голос + текст",
                    scene.DetailedLinework?"Контуры":"Заливка",On(showFps),On(full),game.InterfaceSize+" / 4",team};
                for(int n=0;n<titles.Length;n++)
                {
                    var a=PauseRect(n+5);
                    R(a,pauseHover==n+5?0x254556:0x132A3C);
                    T(a.X+20,a.Y+28,titles[n],23,dim);
                    if(n==0)
                    {
                        int k=a.Y+28,fill=MatchPlan.SensitivityFill(game.MouseSensitivity,144);
                        R(new(1016,k-3,144,6),0x365466);R(new(1016,k-3,fill,6),mint);R(new(1012+fill,k-10,8,20),mint);
                    }
                    if(n==2){T(1172,a.Y+28,"Настроить",21,mint,true);T(1400,a.Y+28,values[n],23,white,true,false,true);continue;}
                    T(1192,a.Y+27,"‹",32,mint,true,false,true);T(1315,a.Y+28,values[n],23,white,true,false,true);
                    T(1440,a.Y+27,"›",32,mint,true,false,true);
                }
            }
            else if(pauseTab==2)
            {
                string[] keys={"WASD   /   SHIFT","ЛКМ   /   ПКМ","B   /   R","TAB",bomb?"E":"M   /   I",bomb?"1  2  3":"F",bomb?"BACKSPACE":"Q",bomb?"G":"G   /   BACKSPACE","F11"};
                string[] hints={"Движение и рывок","Атака и прицеливание","Арсенал и перезарядка","Состав команд и статистика",
                    bomb?"Держать у цели или подхватить союзника":"Командная карта и инвентарь",
                    bomb?"Выбор снаряжения":"Войти в технику или выйти",
                    bomb?"Оставить предмет":"Вызов поддержки",
                    bomb?"Граната · отпустить ЛКМ для броска":"Граната · отпустить ЛКМ / Сброс оружия","Полноэкранный режим"};
                for(int n=0;n<keys.Length;n++)
                {
                    int y=246+n*66;
                    R(new(682,y-28,240,54),0x183449);
                    T(801,y,keys[n],20,mint,true,true,true);T(950,y,hints[n],22,white);
                }
            }
            else
            {
                T(683,250,"Текущий матч закончится. Чтобы остаться в игре,",24,dim);
                T(683,290,"нажмите «Отмена» или вернитесь в бой.",24,dim);
                for(int n=14;n<=15;n++)
                {
                    var a=PauseRect(n);R(a,n==14?0x234052:fire,pauseHover==n?255:207);
                    T(a.X+a.Width/2,a.Y+35,n==14?"Отмена":"Выйти",25,n==14?white:ink,true,false,true);
                }
            }
        }
        g.Restore(saved);
    }
}
