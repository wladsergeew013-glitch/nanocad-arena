using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Reflection;

namespace CadDustLab;

// The lobby stages changes. The live world keeps its clock, replay and co-op
// connection until the player explicitly commits to a new match.
internal sealed partial class GameWindow
{
    private bool briefing=true;
    private int stagedRadio=2, radioMode=2;
    private MatchPlan plan;
    private MatchPlan? lastChoice;
    private bool stagedBomb=>plan.Map.Demolition;
    private bool stagedIce=>plan.Map.Snow;
    private bool stagedSound=>plan.Sound;
    private bool stagedDetail=>plan.Detail;
    private bool stagedFps=>plan.Fps;
    private DifficultyEditor? difficultyEditor;
    private void EditChallenge(int code)
    {
        if(difficultyEditor==null)difficultyEditor=new(plan,UiLanguage.Russian);
        else
        {
            int result=difficultyEditor.Input(code);
            if(result>0)plan=plan with{TeamSettings=difficultyEditor.Settings};
            if(result!=0)difficultyEditor=null;
        }
        hot=-1;Invalidate();
    }
    private CombatPreferences draft=>plan.TeamSettings;
    private int hot=-1, focus;
    private readonly Bitmap portraits=Artwork("advisors"), maps=Artwork("maps"), harbor=Artwork("port-dry");
    private static Bitmap Artwork(string title)
    {
        using var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("Art."+title)!;
        using var original=new Bitmap(stream);
        return new Bitmap(original);
    }

    private void PickMatch(bool bomb)
    {
        if(!briefing)
        {
            plan=MatchPlan.From(scene,game,showFps);stagedRadio=radioMode;
        }
        plan=plan.WithMap(bomb?ArenaDefinition.Foundry:ArenaDefinition.Port);briefing=true;hot=-1;focus=bomb?1:0;Invalidate();
    }

    private void BeginMatch(bool online)
    {
        if(online){if(!stagedBomb&&!verifying)OpenRoom(true);return;}
        StartPlan(plan,null);
    }

    private void OpenRoom(bool fromLobby)
    {
        SetPlaying(false);
        var draft=fromLobby?plan:MatchPlan.From(scene,game,showFps);
        using var picker=new RoomPicker(draft.Map.Snow,draft.TeamSettings.BotCount,game.RoomLink,!fromLobby);
        try
        {
            if(picker.ShowDialog(this)!=DialogResult.OK)return;
            if(picker.ExitRequested){game.Disconnect();return;}
            var session=picker.Take();
            if(session==null)return;
            try
            {
                if(!fromLobby&&session.Snow==scene.Arena.Snow)game.Attach(session);
                else StartPlan(draft with{Map=session.Snow?ArenaDefinition.Glacier:ArenaDefinition.Port},session);
            }
            catch{session.Dispose();throw;}
        }
        finally{down.Clear();if(!playing)Render();}
    }

    private void StartPlan(MatchPlan next,FolderMatch? session)
    {
        next=next with{RadioMode=briefing?stagedRadio:radioMode};
        var (level,pilot,match)=next.Create();
        if(session!=null)match.Attach(session);
        else
        {
            lastChoice=next;
            if(!verifying)MatchPreset.Save(next);
        }
        plan=next;
        if(!verifying)MatchPreset.FollowControls(match,next,saved=>lastChoice=saved);
        game.EndRecording();game.Disconnect();game.MixChanged-=audio.UpdateLevels;game.Played-=audio.Play;game.Stepped-=audio.Enqueue;
        game=match;scene=level;player=pilot;
        if(!verifying){if(audio.Levels!=game.Levels)audio.UpdateLevels(game.Levels);game.MixChanged+=audio.UpdateLevels;game.Played+=audio.Play;game.Stepped+=audio.Enqueue;game.ReadCameraChoice();game.UseGaragePresets();game.UseInfantryPresets();game.RecordMatches("EXE");}
        showFps=stagedFps;if(briefing)radioMode=stagedRadio;
        Text="Перехват   /   "+scene.Arena.Name(game.Language)+"     •     "+Application.ProductVersion.Split('+')[0];
        adviser.Clear();showRadio=false;radio.Silence();camera.Reset();briefing=false;hot=-1;
        SetPlaying(true);
    }

    private static readonly Rectangle[] Buttons={
        new(68,177,842,140),new(68,475,842,140),
        new(68,684,413,116),new(497,684,413,116),
        new(971,177,561,64),new(971,246,561,64),new(971,315,561,64),new(971,384,561,64),
        new(971,453,561,64),new(971,522,561,64),new(971,591,561,64),
        new(971,684,561,116),new(1024,44,244,56),new(1293,44,239,56),
        new(65,821,267,55),new(991,821,541,55),new(68,326,842,140),new(690,44,260,56),new(965,44,303,56),
        new(635,125,275,45),new(1300,126,112,44),new(1416,126,116,44)
    };
    private bool Available(int i)=>i is 20 or 21|| (i==19?lastChoice.HasValue:
        i>=0 && (i<17||stagedBomb)&&(i!=12||!stagedBomb)&&(i!=15||game.Time>0));
    private int LobbyButton(Point p,out int dir)
    {
        var q=canvas.Local(p);dir=1;
        if(difficultyEditor!=null)
        {
            if(Buttons[11].Contains((int)q.X,(int)q.Y))return 11;
            int code=difficultyEditor.Hit(q.X-971,q.Y-177);
            return code<0?-1:100+code;
        }
        if(q.X<1225&&Buttons[4].Contains((int)q.X,(int)q.Y))return 100;
        for(int i=0;i<Buttons.Length;i++)
            if(Available(i)&&Buttons[i].Contains((int)Math.Floor(q.X),(int)Math.Floor(q.Y)))
            {
                if(i>=4&&i<=10&&q.X<1285||i==17&&q.X<820)dir=-1;
                if(i==6&&q.X is >=1260 and <=1476)dir=MatchPlan.SensitivityAt(q.X,1268,201)-draft.MouseSensitivity;
                return i;
            }
        return -1;
    }
    private void Adjust(int id,int dir)
    {
        if(id>=100){EditChallenge(id-100);return;}
        if(!Available(id))return;
        focus=id;
        if(id==8&&!stagedSound&&stagedRadio==2)stagedRadio=1;
        int Step(int n,int max)=>(n+dir+max)%max;
        switch(id)
        {
            case 0:case 1:case 16:
                plan=plan.WithMap(id==1?ArenaDefinition.Foundry:id==16?ArenaDefinition.Glacier:ArenaDefinition.Port);
                break;
            case 2:case 3:plan=plan.WithSide(id==2?Team.T:Team.CT);break;
            case 8:stagedRadio=Step(stagedRadio,stagedSound?3:2);break;
            case 7:plan=plan with{Levels=plan.Levels.Toggle()};break;
            case 4:case 5:case 6:case 9:case 10:
                var option=id switch{4=>MatchOption.Skill,5=>MatchOption.Bots,6=>MatchOption.Sensitivity,
                    9=>MatchOption.Detail,_=>MatchOption.Fps};
                plan=plan.Step(option,dir,game.MaxBots);break;
            case 17:case 18:plan=plan.Step(id==17?MatchOption.Rounds:MatchOption.Switch,dir,game.MaxBots);break;
            case 11:
                if(difficultyEditor!=null)EditChallenge(13);
                BeginMatch(false);return;
            case 12:BeginMatch(true);return;
            case 13:ToggleFull();break;
            case 14:HelpWindow();break;
            case 15:briefing=false;Render();return;
            case 20:case 21:plan=plan with{TeamSettings=draft with{LeftHanded=id==20}};break;
            case 19:
                plan=lastChoice!.Value.WithAudio(game.Levels);
                stagedRadio=plan.RadioMode;
                focus=stagedBomb?1:stagedIce?16:0;
                break;
        }
        Invalidate();
    }
    private void LobbyKey(Keys key,bool shift)
    {
        if(difficultyEditor!=null||key==Keys.H){EditChallenge((int)key);return;}
        if(focus==7&&key==Keys.Space){OpenVolume();return;}
        if(focus==7&&key is Keys.Left or Keys.Right){plan=plan.Step(MatchOption.Sound,key==Keys.Left?-1:1,game.MaxBots);Invalidate();return;}
        switch(key)
        {
            case Keys.F6:case Keys.Enter:Adjust(11,1);break;
            case Keys.R:Adjust(19,1);break;
            case Keys.D9:Adjust(draft.LeftHanded?21:20,1);break;
            case Keys.D1:case Keys.D2:case Keys.D3:Adjust(key==Keys.D1?0:key==Keys.D2?16:1,1);break;
            case Keys.F4:Adjust(stagedBomb?0:stagedIce?1:16,1);break;
            case Keys.F2:Adjust(9,1);break;
            case Keys.F3:Adjust(10,1);break;
            case Keys.F8:Adjust(12,1);break;
            case Keys.Escape:Adjust(15,1);break;
            case Keys.Tab:case Keys.Up:case Keys.Down:
                int d=key==Keys.Up||key==Keys.Tab&&shift?-1:1;
                int[] order={0,16,1,17,18,2,3,4,5,6,20,21,7,8,9,10,19,11,12,13,14,15};
                do{focus=order[(Array.IndexOf(order,focus)+d+order.Length)%order.Length];}while(!Available(focus));
                hot=-1;Invalidate();break;
            case Keys.Left:case Keys.Right:case Keys.Space:Adjust(focus,key==Keys.Left?-1:1);break;
        }
    }

    private void DrawBriefing(Graphics g)
    {
        var saved=g.Save();
        g.Clear(Color.FromArgb(7,15,24));
        canvas.Logical(g);
        g.SmoothingMode=SmoothingMode.AntiAlias;g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
        g.InterpolationMode=InterpolationMode.HighQualityBicubic;
        const int mint=0x6AF3D4,fire=0xFF9163,white=0xF5FAFC,dim=0xA3B8C6,ink=0x0B1924;
        Color Tone(int rgb)=>Color.FromArgb(unchecked((int)0xFF000000)|rgb);
        void R(int x,int y,int w,int h,int c)
        {
            using var brush=new SolidBrush(Tone(c));g.FillRectangle(brush,x,y,w,h);
        }
        void T(float x,float y,string text,float size,int c=white,bool bold=false,bool mono=false,bool center=false)
        {
            using var font=new Font(mono?"Consolas":"Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);
            using var brush=new SolidBrush(Tone(c));
            using var fmt=new StringFormat(StringFormat.GenericTypographic){Alignment=center?StringAlignment.Center:StringAlignment.Near,LineAlignment=StringAlignment.Center};
            g.DrawString(text,font,brush,x,y,fmt);
        }
        bool Over(int id)=>hot==id||hot<0&&focus==id;
        void Border(int id,bool chosen,int color=mint)
        {
            var a=Buttons[id];
            if(chosen||Over(id))
            {
                using var pen=new Pen(Tone(chosen?color:dim),chosen?3:2){Alignment=PenAlignment.Inset};
                g.DrawRectangle(pen,a);
            }
            if(chosen)R(a.X,a.Y,6,a.Height,color);
        }
        for(int n=0;n<3;n++)
        {
            int x=69+n*21;
            using var b=new SolidBrush(Tone(n==2?fire:mint));
            g.FillPolygon(b,new Point[]{new(x,93),new(x+15,93),new(x+35,47),new(x+20,47)});
        }
        T(163,66,"ПЕРЕХВАТ",49,white,true);
        R(470,44,206,56,0x1C3344);
        T(483,71,"C   Расцветка",21,mint,true);
        R(68,119,1464,1,0x263947);
        if(stagedBomb)
        {
            for(int i=17;i<=18;i++)
            {
                var a=Buttons[i];
                R(a.X,a.Y,a.Width,a.Height,Over(i)?0x213748:0x12212F);
                T(a.X+a.Width/2,71,i==17?"‹    Раунды    "+plan.RoundLimit+"    ›":"Смена сторон    "+(plan.SwitchSides?"Вкл":"Выкл"),21,Over(i)?mint:white,true,false,true);
            }
        }
        for(int i=stagedBomb?13:12;i<=13;i++)
        {
            var a=Buttons[i];int c=Available(i)?(Over(i)?mint:white):0x536776;
            R(a.X,a.Y,a.Width,a.Height,Over(i)?0x213748:0x12212F);
            T(a.X+18,71,i==12?"F8":"F11",20,Available(i)?mint:c,true,true);
            T(a.X+69,70,i==12?"Сетевая игра":full?"В окно":"Во весь экран",21,c,true);
        }
        T(68,147,"01   РЕЖИМ И КАРТА",20,dim,true,true);
        if(Available(19))
        {
            var a=Buttons[19];
            R(a.X,a.Y,a.Width,a.Height,Over(19)?0x213748:0x12212F);
            T(a.X+18,147,"R   Прошлый выбор",20,mint,true);
        }
        T(971,147,"03   НАСТРОЙКИ",20,dim,true,true);
        T(1204,147,"Оружие",20,dim);
        for(int i=20;i<=21;i++)
        {
            var a=Buttons[i];
            bool chosen=draft.LeftHanded==(i==20);
            R(a.X,a.Y,a.Width,a.Height,chosen?0x194643:Over(i)?0x234556:0x122332);
            if(chosen)R(a.X,a.Bottom-3,a.Width,3,mint);
            T(a.X+a.Width/2,147,i==20?"Слева":"Справа",19,chosen?mint:dim,chosen,false,true);
        }
        foreach(int i in new[]{0,16,1})
        {
            var a=Buttons[i];bool bomb=i==1,ice=i==16,chosen=bomb==stagedBomb&&ice==stagedIce;
            var art=i==0?harbor:maps;
            int strip=art.Width/6,center=i==0?art.Height*3/5:art.Height*(bomb?3:1)/4;
            g.DrawImage(art,a,0,center-strip/2,art.Width,strip,GraphicsUnit.Pixel);
            using var fade=new LinearGradientBrush(a,Color.FromArgb(235,6,16,27),Color.FromArgb(0,6,16,27),0f);
            fade.Blend=new Blend {Positions=new[]{0f,.38f,.76f,1f},Factors=new[]{0f,.10f,1f,1f}};
            g.FillRectangle(fade,a);
            if(!chosen&&!Over(i))
            {
                using var dimmer=new SolidBrush(Color.FromArgb(63,7,17,28));g.FillRectangle(dimmer,a);
            }
            int c=bomb?fire:ice?0x95DEFF:mint,y=a.Y;
            Border(i,chosen,c);
            T(99,y+27,bomb?"03   /   ЗАКЛАДКА":ice?"02   /   ЗАВОЕВАНИЕ":"01   /   ЗАВОЕВАНИЕ",20,c,true,true);
            T(97,y+68,bomb?"Литейная":ice?"Белый квартал":"Порт 17",39,white,true);
            T(99,y+111,bomb?"Две точки. До "+(plan.RoundLimit/2+1)+" побед.":ice?"Виадук, ледяной канал и карьер.":"Пляж, сухая бухта и руины порта.",21);
            if(chosen){R(857,y+20,32,32,c);T(873,y+35,"✓",23,ink,true,false,true);}
        }
        T(68,650,"02   СТОРОНА",20,dim,true,true);
        for(int i=0;i<2;i++)
        {
            var a=Buttons[2+i];bool east=i==1,chosen=(draft.Side==Team.CT)==east;
            int c=east?mint:fire;
            R(a.X,a.Y,a.Width,a.Height,Over(i+2)||chosen?0x1B3041:0x11202D);
            if(!stagedBomb)DrawPortrait(g,new Rectangle(a.X+4,a.Y+2,112,112),east);
            else
            {
                R(a.X+5,a.Y+3,111,110,east?0x143B44:0x432C2D);
                void Mark(int tint,params (int x,int y)[] p)
                {
                    using var brush=new SolidBrush(Tone(tint));
                    g.FillPolygon(brush,p.Select(q=>new Point(a.X+q.x,a.Y+q.y)).ToArray());
                }
                if(east)
                {
                    Mark(c,(60,15),(95,28),(91,65),(80,81),(60,96),(40,81),(29,65),(25,28));
                    Mark(ink,(60,23),(87,33),(84,62),(74,77),(60,87),(46,77),(36,62),(33,33));
                    Mark(c,(43,42),(57,37),(57,75),(45,63));
                    Mark(white,(63,37),(77,42),(75,63),(63,75));
                }
                else
                {
                    Mark(white,(60,16),(98,73),(60,53),(22,73));
                    Mark(c,(60,61),(89,77),(80,89),(60,77),(40,89),(31,77));
                }
            }
            T(a.X+141,a.Y+42,stagedBomb?(east?"Защита":"Атака"):UiLanguage.Russian.Faction(east),30,white,true);
            T(a.X+142,a.Y+82,stagedBomb?(east?"Защищать A и B":"Заложить на A или B"):UiLanguage.Russian.AdviserName(east),20,c);
            Border(i+2,chosen,c);
        }
        string Yes(bool on)=>on?"Вкл":"Выкл";
        string[] names={"Сложность",plan.Map.Demolition||draft.BotCount<3?"Составы на старте":draft.BotCount>BattleSize.Network?"Старт · тест":"Старт / предел","Чувствительность","Звук","Адъютант","Графика","Счётчик FPS"};
        string[] values={Combat.BotSkills[draft.Difficulty].Name,Tech.RosterSize(draft.BotCount,plan.Map.Demolition),draft.MouseSensitivity.ToString(),
            Yes(stagedSound),stagedRadio==0?"Выкл":stagedRadio==1||!stagedSound?"Текст":"Голос + текст",stagedDetail?"Контуры":"Заливка",Yes(stagedFps)};
        for(int i=0;difficultyEditor==null&&i<names.Length;i++)
        {
            var a=Buttons[4+i];
            R(a.X,a.Y,a.Width,a.Height,Over(4+i)?0x20384A:0x122332);
            if(i==0)
            {
                int level=draft.Difficulty;
                R(a.X,a.Y,4,a.Height,mint);
                T(a.X+20,a.Y+17,"H   "+names[i]+"   ›",20,white);
                T(a.X+20,a.Y+45,"Реакция   "+Challenge.Response(level,UiLanguage.Russian),16,0xACCDDE);
                T(1251,a.Y+29,"‹",36,mint,true,false,true);T(1504,a.Y+29,"›",36,mint,true,false,true);
                T(1378,a.Y+19,values[i],20,mint,true,false,true);
                for(int j=0;j<4;j++)R(1304+j*39,a.Y+44,34,5,j<=level?mint:0x33536A);
                continue;
            }
            if(i==2)
            {
                int k=a.Y+32,fill=MatchPlan.SensitivityFill(draft.MouseSensitivity,201);
                T(a.X+20,k,"Чувств. мыши",20,0xC6D9E5);
                T(1180,k,values[i],24,white,true,true,true);
                T(1233,k-1,"−",27,mint,true,false,true);T(1504,k-1,"+",27,mint,true,false,true);
                R(1268,k-3,201,6,0x365466);R(1268,k-3,fill,6,mint);R(1264+fill,k-10,8,20,mint);
                continue;
            }
            if(i==3)
            {
                T(a.X+20,a.Y+30,"Громкость",23,0xC6D9E5);
                T(1212,a.Y+31,"Настроить",20,mint,true);
                T(1384,a.Y+31,plan.Levels.Master+"%",22,white,true,false,true);
                R(1450,a.Y+6,76,52,stagedSound?0x194643:0x49322F);
                T(1488,a.Y+31,Yes(stagedSound),19,stagedSound?mint:fire,true,false,true);continue;
            }
            T(a.X+20,a.Y+30,names[i],23,0xC6D9E5);
            T(1251,a.Y+29,"‹",36,mint,true,false,true);
            T(1378,a.Y+30,values[i],23,white,true,false,true);
            T(1504,a.Y+29,"›",36,mint,true,false,true);
        }
        if(difficultyEditor!=null)
        {
            R(971,177,561,478,ink);
            difficultyEditor.Draw(971,177,hot-100,R,(a,b,t,z,c)=>T(a,b,t,z,c));
        }
        R(971,684,561,116,Over(11)?0xA5FFE8:mint);
        T(1004,739,game.Time>0?"Начать заново":"Начать матч",35,ink,true);
        T(1375,742,"ENTER",21,0x22585A,true,true);
        T(1460,737,"→",42,ink,true);
        T(68,846,"F1   Как играть",21,Over(14)?mint:dim,true);
        T(750,846,"G   Галерея",22,mint,true);
        if(game.Time>0)T(1081,846,"Esc   Вернуться к текущему матчу",21,Over(15)?mint:dim,true);
        else T(971,846,"J  Камера     M  Карта     B  Магазин     H  Настройки",20,dim);
        g.Restore(saved);
    }
    private void DrawPortrait(Graphics g,Rectangle dest,bool east)
    {
        int w=portraits.Width/2;
        g.DrawImage(portraits,dest,east?w:0,0,w,portraits.Height,GraphicsUnit.Pixel);
    }
}
