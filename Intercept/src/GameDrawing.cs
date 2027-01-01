namespace CadDustLab;

// HUD/menu text is emitted as native CAD text with ISOCPEUR by the CAD adapter.
// Table outlines carry the actual AutoCAD lineweight value 30 = 0.30 mm.
public static class GameDrawing
{
    public static void Draw(List<ScreenPolygon> shapes,CombatSnapshot game,List<ScreenLabel> labels,List<ScreenStroke> strokes,ArenaDefinition? arena=null,CameraPose? view=null)
    {
        if(game.Paused)game=game with{Menu=-1,Score=false};
        string Pick(string ru,string en)=>game.Language.Pick(ru,en);

        string selected=Pick("  [ВЫБРАНО]","  [SELECTED]");
        int ink=DraftGeometry.White,paper=0x101E31;
        double scale=Combat.InterfaceScale(game.InterfaceSize),sx=1,sy=1,ox=0,oy=0,shiftX=0,shiftY=0,rightEdge=800;
        V Ui(double x,double y,double z)=>new(ox+(x-ox)*sx+shiftX,oy+(y-oy)*sy+shiftY,z);
        void Panel(double x,double y,double w,double h)
        {
            sx=Math.Min(scale,1540/w);sy=Math.Min(scale,780/h);
            ox=x<-500?x:x+w>600?x+w:x+w/2;oy=y+h>280?y+h:y<-200?y:y+h/2;
            shiftX=shiftY=0;
            double left=ox+(x-ox)*sx,right=left+w*sx,bottom=oy+(y-oy)*sy,top=bottom+h*sy;
            shiftX=left < -780?-780-left:right>780?780-right:0;
            shiftY=bottom < -400?-400-bottom:top>400?400-top:0;
            rightEdge=right+shiftX;
        }
        void Shape(int color,params double[] xy){var p=new V[xy.Length/2];for(int i=0;i<p.Length;i++)p[i]=Ui(xy[i*2],xy[i*2+1],0);shapes.Add(new(p,color));}
        void Rect(double x,double y,double w,double h,int color)=>Shape(color,x,y,x+w,y,x+w,y+h,x,y+h);
        void Text(double x,double y,string text,double size=21,int? color=null)
        {
            var point=Ui(x,y,90);double height=size*Math.Min(scale,sy);
            double units=text.Sum(c=>c>0x2e80?1.0:char.IsWhiteSpace(c)?.3:.55);
            if(game.InterfaceSize!=4)height=Math.Min(height,Math.Max(8,rightEdge-point.X-10)/Math.Max(1,units));
            labels.Add(new(point,text,height,color??ink));
        }
        void Line(double x,double y,double x2,double y2)=>strokes.Add(new(new[]{Ui(x,y,85),Ui(x2,y2,85)},Color:ink));
        void Table(double x,double y,double w,double h)
        {
            Panel(x,y,w,h);Rect(x,y,w,h,paper);strokes.Add(new(new[]{Ui(x,y,85),Ui(x+w,y,85),Ui(x+w,y+h,85),Ui(x,y+h,85)},true,0x38556C,18));
        }
        if(game.Paused)
        {
            PortHud.Pause(shapes,labels,game);
            return;
        }
        if(game.Front.Flight is {} capsule&&game.RoundResult.Length==0)
        {
            DropDisplay.Draw(shapes,labels,game,capsule);
            return;
        }
        if(!game.ShoulderView&&!game.Drive.Active&&!game.Calls.Seated&&!game.Calls.Single)
        {
            int start=shapes.Count;
            ViewModels.Draw(shapes,game);
            Refraction.Hand(shapes,start,game);
        }
        bool optic=game.Scoped&&Optics.FullScreen(game.Weapon,game.Modules);
        if(optic&&!game.Dead&&!game.Calls.Single&&!game.Drive.Active&&!game.Calls.Seated)
            Optics.Draw(shapes,labels,game);
        if(!game.Dead&&!game.Score&&game.Menu<0&&!game.Drive.Active&&!game.Calls.Open&&!game.Calls.Seated)
        {
            if(!game.BeltGrenades.Active&&game.ShotMeters>0&&game.RocketHit.Until==0)
            {
                var value=game.ShotMeters.ToString("0.#")+Pick(" м"," m");
                bool shield=game.GuardHit||game.Contact==MossTarget.Shield;
                bool blocked=game.Deflected||game.Contact is MossTarget.Surface or MossTarget.Breach or MossTarget.Ally or MossTarget.Range;
                string verdict=game.Deflected?Pick("НЕ ПРОБИТО","NO PENETRATION"):shield?Pick("ЩИТ","SHIELD"):game.Contact switch
                {
                    MossTarget.Detonation=>Pick("ВЗРЫВ","BURST"),
                    MossTarget.Range=>Pick("ПРЕДЕЛ","LIMIT"),MossTarget.Surface=>Pick("ПРЕГРАДА","COVER"),
                    MossTarget.Breach=>Pick("КЛАДКА","INFILL"),MossTarget.Extractor=>Pick("ЭКСТРАКТОР","EXTRACTOR"),
                    MossTarget.Ally=>Pick("СВОИ","FRIENDLY"),MossTarget.Actor=>Pick("ЦЕЛЬ","HIT"),
                    MossTarget.Cruiser=>Pick("КРЕЙСЕР","CRUISER"),MossTarget.Hull=>Pick("БРОНЯ","HULL"),_=>Pick("ОБЪЕКТ","STRUCTURE")
                };
                int x=game.Scoped&&!optic?218:36;
                int tint=shield?0x6EDEFF:blocked?0xFFB05D:0x98EAD0;
                if(game.StructureLeft==0)verdict=Pick("РАЗРУШЕНО","DESTROYED");
                else if(game.StructureLeft>0)verdict+="   "+game.StructureLeft+" HP";
                var label=verdict+"   "+value;
                Rect(x,-74,label.Length*10+21,26,0x0B1926);
                Rect(x,-74,3,26,tint);
                Text(x+10,-68,label,15,tint);
            }
            if(game.Scoped&&!game.ShoulderView&&!game.Calls.Single&&!optic&&(game.Modules&Mounts.Optics)==Module.Focus)
            {
                int hot=Armory.Machine(game)?0x72FFF3:0xFF5223;
                Rect(-3,-3,6,6,0x141C25);Rect(-2,-2,4,4,hot);Rect(-1,-1,2,2,0xFFF6A7);
                for(int s=-1;s<=1;s+=2){Rect(14*s-4,-1.5,8,3,0x152B35);Rect(14*s-3,-.74,6,1.48,hot);}
            }
        }
        if(!game.Calls.Open&&game.HeatResult is {} heat&&!game.Score&&game.Menu<0&&!game.Dead)
        {
            int color=heat.Loss==0?0x78E6FF:heat.Knockout?0xFF9771:0xFFCF70;
            string label=heat.Loss==0?Pick("ЩИТ 0","SHIELD 0"):
                (heat.Count>1?Pick("ЦЕЛЕЙ ","TARGETS ")+heat.Count+"   ":"")+"-"+heat.Loss;
            Rect(29,22,18+12*label.Length,30,0x0B1926);
            Rect(29,22,4,30,color);Text(38,28,label,18,color);
            if(heat.Loss>0)for(int i=-1;i<=1;i+=2)
            {
                Shape(0x0B1926,i*23,0,i*12,12,i*12,3,i*16,0,i*12,-3,i*12,-12);
                Shape(color,i*21,0,i*13,8,i*17,0,i*13,-8);
            }
        }
        else if(!game.Calls.Open&&game.MossNotice is {} moss&&!game.Score&&game.Menu<0&&!game.Dead)
        {
            int color=moss.Blocked?0x72DEFF:moss.Finished?0xFF956B:0xCDFF6C;
            string label=moss.Blocked?Pick("ЩИТ  0","SHIELD  0"):
                (moss.Finished?Pick("ВЫБЫЛ  ","OUT  "):moss.Kind==MossTarget.Actor?"":Pick("КОРПУС  ","HULL  "))+moss.Loss;
            Rect(27,12,16+13*label.Length,30,0x0C2030);Rect(27,12,3,30,color);
            Text(35,19,label,18,color);
            if(moss.Blocked)
            {
                Shape(0x0C2030,-18,12,0,19,18,12,15,-9,0,-21,-15,-9);
                Shape(color,-16,11,0,17,16,11,13,9,0,13,-13,9);
                Shape(color,-16,11,-12,9,-10,-6,0,-15,0,-19,-14,-8);
                Shape(color,16,11,12,9,10,-6,0,-15,0,-19,14,-8);
                Shape(color,0,7,3,0,0,-7,-3,0);
            }
            else
            {
                Shape(color,-19,0,-10,8,-14,0,-10,-8);
                Shape(color,19,0,10,8,14,0,10,-8);
                Shape(color,0,19,-8,10,0,14,8,10);
                Shape(color,0,-19,-8,-10,0,-14,8,-10);
            }
        }
        else if(!game.Calls.Open&&game.HitMarker&&!game.Score&&game.Menu<0&&!game.Dead)
        {
            int hit=game.Elimination?0xFF704B:0xFFEFAC;
            if(game.Menu<0&&!game.Score&&game.RocketHit.Until==0)Text(26,21,(game.Elimination?Pick("ВЫБЫЛ ","OUT "):"")+game.Dealt,20,hit);
            Shape(hit,-16,-13,-13,-16,-4,-7,-7,-4);Shape(hit,16,-13,13,-16,4,-7,7,-4);
            Shape(hit,-16,13,-13,16,-4,7,-7,4);Shape(hit,16,13,13,16,4,7,7,4);
        }
        if(!game.Score&&game.Menu<0)PortHud.Play(shapes,labels,game,view);
        if(game.Menu==Combat.LanguageMenu&&!game.Score)
        {
            Table(-520,-90,1040,390);Text(-490,255,Pick("ЯЗЫК","LANGUAGE"),28);Line(-520,230,520,230);
            Text(-490,178,Pick("1  Русский","1  Russian")+(game.Language==UiLanguage.Russian?selected:""),24);
            Text(-490,126,"2  English"+(game.Language==UiLanguage.English?selected:""),24);
            Text(-490,-30,game.LanguageFromSettings?Pick("0 / Esc — назад. H — закрыть","0 / Esc — back. H — close"):Pick("0 / L / Esc — закрыть","0 / L / Esc — close"),18);
        }
        if(game.Menu==7&&!game.Score)
        {
            Table(-520,-60,1040,350);Text(-490,245,Pick("ВЫБОР КОМАНДЫ","CHOOSE TEAM"),28);Line(-520,220,520,220);
            Text(-490,165,"1  "+game.TeamTitle(false)+(game.PlayerTeam==Team.T?selected:""),24,0xFF956F);
            Text(-490,112,"2  "+game.TeamTitle(true)+(game.PlayerTeam==Team.CT?selected:""),24,0x73F4DA);
            Text(-490,48,Pick("Матч, ресурсы сторон и ваш прогресс сохранятся.","Keep the match, faction resources and your progress."),18);
            Text(-490,-20,Pick("Esc   Назад     H   Закрыть","Esc   Back     H   Close"),18);
        }
        if((game.Menu==Combat.SettingsMenu||game.Menu>=Combat.DifficultyMenu)&&!game.Score)
        {
            bool tune=game.Menu==Combat.DifficultyMenu&&!game.NetworkMatch;
            Table(-520,tune?-310:-145,1040,tune?620:455);
            string title=game.Menu switch{
                Combat.VolumeMenu=>Pick("ГРОМКОСТЬ","VOLUME"),
                Combat.DifficultyMenu=>Pick("СЛОЖНОСТЬ БОТОВ","BOT DIFFICULTY"),
                Combat.BotCountMenu=>Pick("КОЛИЧЕСТВО БОТОВ","BOT COUNT"),
                Combat.InterfaceMenu=>Pick("РАЗМЕР ИНТЕРФЕЙСА","INTERFACE SIZE"),
                Combat.SensitivityMenu=>Pick("ЧУВСТВИТЕЛЬНОСТЬ МЫШИ","MOUSE SENSITIVITY"),
                _=>Pick("НАСТРОЙКИ ИГРЫ","GAME SETTINGS")};
            Text(-490,270,title,26);Line(-520,250,520,250);
            if(game.Menu==Combat.SettingsMenu)
            {
                int hover=Challenge.Hit(game.Menu,game.ShopPointer);
                var skill=Combat.BotSkills[game.Difficulty];
                Rect(-500,190,1000,46,hover=='1'?0x26546A:0x17394B);
                Rect(-500,190,4,46,0x63E4D4);
                Text(-484,202,Pick("1  Сложность ботов","1  Bot difficulty"),24);
                Text(-86,202,Pick(skill.Name,skill.EnglishName),24,0x63E4D4);
                Text(200,204,Pick("Изменить  →","Change  →"),19,0xBED6E5);
                Text(-490,158,Pick("2  Количество ботов","2  Bot count")+$": {game.BotCount}",24);
                Text(-490,114,Pick("3  Цветные контуры: ","3  Team outlines: ")+
                    (game.TeamColorOutlines?Pick("ВКЛ.","ON"):Pick("ВЫКЛ.","OFF")),24);
                Text(-490,70,Pick("4  Размер интерфейса","4  Interface size")+$": {game.InterfaceSize}",24);
                Text(-490,26,Pick("5  Язык","5  Language")+": "+
                    Pick("Русский","English"),24);
                Text(-490,-18,Pick("6  Чувствительность мыши","6  Mouse sensitivity")+$": {game.MouseSensitivity}",24);
                Text(56,26,Pick("V  Тряска камеры   ","V  Camera shake   ")+(game.ShakePercent==0?Pick("ВЫКЛ.","OFF"):game.ShakePercent+"%"),23);
                Text(56,-18,Pick("9  Оружие   ","9  Weapon   ")+(game.LeftHanded?Pick("СЛЕВА","LEFT"):Pick("СПРАВА","RIGHT")),23);
                Text(56,-66,Pick("8  Выбор команды","8  Choose team"),23);
                Text(-490,-66,Pick("7  Громкость    ","7  Volume    ")+(game.SoundOn?game.Levels.Master+"%":Pick("ВЫКЛ.","OFF")),24);
            }
            else if(game.Menu==Combat.VolumeMenu)
            {
                string[] titles={Pick("Общая","Master"),Pick("Шаги","Footsteps"),Pick("Эффекты","Effects"),Pick("Окружение","Ambience"),Pick("Голос","Voice")};
                for(int i=0;i<Combat.VolumeCount;i++)
                {
                    int y=208-45*i,level=game.Levels.Value(i),color=game.VolumeRow==i?0x73F4DA:0xA6BFCF;
                    if(i==game.VolumeRow)Rect(-508,y-10,1014,39,0x203D52);
                    Text(-488,y,(i+1)+"   "+titles[i],22,color);
                    Rect(-152,y+4,508,9,0x405463);
                    if(level>0)Rect(-152,y+4,5.08*level,9,game.SoundOn?color:0x72818B);
                    Text(385,y,level+"%",22,color);
                }
                Text(-490,-22,Pick($"1-{Combat.VolumeCount}   Выбор      6 / 7   Тише / громче",$"1-{Combat.VolumeCount}   Select      6 / 7   Lower / raise"),20);
                Text(-490,-66,(game.SoundOn?Pick("8   Выключить звук","8   Mute"):Pick("8   Включить звук","8   Unmute"))+Pick("       9   Сброс","       9   Reset"),20);
            }
            else if(game.Menu==Combat.DifficultyMenu)
            {
                int hover=Challenge.Hit(game.Menu,game.ShopPointer);
                bool economy=game.Rounds&&!game.Bomb.Enabled&&game.MaxBots>BattleSize.Network&&game.BotCount>=3;
                Text(-479,204,Pick("УРОВЕНЬ","LEVEL"),16,0xB4CFDF);
                Text(-218,204,Pick("РЕАКЦИЯ","REACTION"),16,0xB4CFDF);
                Text(50,204,Pick("ОЧЕРЕДЬ","BURST"),16,0xB4CFDF);
                if(economy)Text(234,204,Pick("ДОХОД ПРИ АВТО","AUTO INCOME"),16,0xB4CFDF);
                for(int i=0;i<Combat.BotSkills.Length;i++)
                {
                    var skill=Combat.BotSkills[i];
                    int y=Challenge.Row(i),tone=i==game.Difficulty?0x63E4D4:ink;
                    Rect(-500,y,1000,48,hover=='1'+i?0x26546A:i==game.Difficulty?0x143C48:0x182B3D);
                    if(i==game.Difficulty)Rect(-500,y,4,48,tone);
                    Text(-480,y+14,$"{i+1}   "+Pick(skill.Name,skill.EnglishName),22,tone);
                    Text(-218,y+14,Challenge.Response(i,game.Language),20,tone);
                    Text(68,y+14,skill.Burst.ToString(),20,tone);
                    if(economy)Text(259,y+14,"+"+Challenge.Bonus(i,game.BotCount,true)+"%",20,i>0?0xFFCE79:tone);
                }
                Text(-490,-58,Pick("Реакция, точность и длина очереди меняются у ботов обеих команд.",
                    "Reaction, accuracy and burst length change for bots on both teams."),18,0xBED6E5);
                if(game.NetworkMatch)
                    Text(-490,-84,Pick("В сети у обеих сторон одинаковые множители здоровья и урона.",
                        "In multiplayer both sides use standard health and damage."),18,0xFFCE79);
                else
                {
                    void Adjust(int index,string name,string value,string note)
                    {
                        int y=Challenge.Adjustment(index),less='5'+index*2,more=index==2?'X':less+1;
                        Rect(-500,y,1000,46,0x142C3B);
                        Text(-480,y+15,name,19,ink);
                        Text(-200,y+15,note,16,0xA7C2D3);
                        Rect(145,y,77,46,hover==less?0x366680:0x254557);
                        Rect(410,y,85,46,hover==more?0x366680:0x254557);
                        Text(158,y+14,((char)less)+"  −",18,0x74E6DB);
                        Text(424,y+14,((char)more)+"  +",18,0x74E6DB);
                        Text(316-value.Length*6,y+14,value,20,0xFFDC87);
                    }
                    Adjust(0,Pick("Здоровье врагов","Enemy health"),game.EnemyHealth+"%",Pick("Пехота   /   50–200%","Infantry   /   50–200%"));
                    Adjust(1,Pick("Урон врагов","Enemy damage"),game.EnemyDamage+"%",Pick("Пехота   /   50–200%","Infantry   /   50–200%"));
                    if(economy)Adjust(2,Pick("Доход врагов","Enemy income"),
                        (game.EnemyIncome==null?Pick("Авто ","Auto "):"")+"+"+game.OpponentBonus+"%",
                        Pick("Влияние и металл сверх базы","Influence and metal above base"));
                    Rect(180,-292,320,44,hover=='R'?0x375667:0x233E53);
                    Text(197,-279,Pick("R    Сбросить множители","R    Reset modifiers"),18,ink);
                }
            }
            else if(game.Menu==Combat.BotCountMenu)
            {
                bool growing=game.Rounds&&!game.Bomb.Enabled&&game.MaxBots>BattleSize.Network&&game.PendingBotCount>=3;
                string heading=growing?Pick("Старт / предел на сторону    ","Start / limit per team    ")+
                    Tech.RosterSize(game.PendingBotCount,false).Replace("→","/"):
                    Pick($"Ботов: {game.PendingBotCount}  +  1 игрок",$"Bots: {game.PendingBotCount}  +  1 player");
                Text(-490,193,heading,28);
                Text(-490,131,Pick("1  Меньше     2  Больше","1  Fewer     2  More"),24);
                Text(-490,75,Pick("3  Применить и начать новый раунд","3  Apply and start a new round"),24);
                Text(-490,17,growing?Pick("Места открывают исследования. Штаб нанимает бойцов за влияние.","Research opens places. HQ hires troops for influence."):
                    Pick($"Диапазон: 1–{game.MaxBots}. Автобаланс включён.",$"Range: 1–{game.MaxBots}. Auto-balance is enabled."),18);
                Text(-490,-35,Pick("Нечётный состав: лишнее место получит случайная команда.","Odd total: the extra slot goes to a random team."),17);
            }
            else if(game.Menu==Combat.SensitivityMenu)
            {
                Text(-490,192,Pick($"Текущее значение: {game.MouseSensitivity}",$"Current value: {game.MouseSensitivity}"),25);
                Text(-490,142,Pick("Введите целое число 1–100. 10 — прежняя чувствительность.","Enter a whole number 1–100. 10 is the original sensitivity."),18);
                Text(-490,83,Pick("Новое значение: ","New value: ")+"[ "+game.SensitivityEntry+"_ ]",28);
                Text(-490,30,Pick("Цифры — ввод; Backspace — стереть цифру","Digits — type; Backspace — delete a digit"),18);
                Text(-490,-10,Pick("Enter — применить","Enter — apply"),20);
                if(game.SensitivityError)Text(-490,-66,Pick("Допустимое значение: целое число от 1 до 100.","Please enter a whole number from 1 to 100."),18);
            }
            else
            {
                for(int i=1;i<=Combat.MaximumInterfaceSize;i++)Text(-490,202-(i-1)*48,$"{i}  "+Pick($"Размер {i}",$"Size {i}")+
                    (i==Combat.MaximumInterfaceSize?Pick(" — максимальный, по умолчанию"," — maximum, default"):"")+(i==game.InterfaceSize?selected:""),23);
            }
            Text(-490,tune?-279:-118,game.Menu==Combat.SettingsMenu?Pick("H / Esc — закрыть","H / Esc — close"):
                game.Menu==Combat.SensitivityMenu?Pick("Esc — отменить. H — закрыть","Esc — cancel. H — close"):
                Pick("0 / Esc — назад. H — закрыть","0 / Esc — back. H — close"),18);
            if(game.Menu is Combat.SettingsMenu or Combat.DifficultyMenu)Shop.Pointer(shapes,game.ShopPointer);
        }
        if(game.Menu is >=0 and <6&&!game.Score){Shop.Draw(shapes,labels,game);return;}
        if(game.Dead&&game.Network.StartsWith("P2")){
            Table(-280,-320,560,72);
            Text(-245,-294,Pick("P2  Ожидание возвращения","P2  Awaiting respawn"),22);
            return;
        }
        if(game.Dead&&!game.Score&&game.Menu<0&&(game.Bomb.Enabled||!game.Rounds))
        {
            if(game.Rounds)
            {
                Table(-760,-310,1520,105);
                if(game.DeathCamera)
                {
                    Text(-742,-246,Pick("ВЫ УБИТЫ","YOU DIED"),21);
                    Text(-742,-284,game.AllyAvailable?Pick("E  Перехватить союзника","E  Take over ally"):Pick("Нет живых союзников","No allies available"),19);
                }
                else
                {
                    string mode=game.SpectatorMode switch{0=>Pick("ЗА БОТОМ","CHASE CAM"),1=>Pick("СВОБОДНЫЙ ПОЛЁТ","FREE CAMERA"),_=>Pick("ПЛАН","MAP")};
                    Text(-742,-246,$"{Pick("ВЫ УБИТЫ","YOU DIED")} | {mode} | {game.SpectatorName}",21);
                    Text(-742,-284,game.AllyAvailable?Pick("E / удержать пробел — занять союзника   |   Пробел — камера   |   ЛКМ / ПКМ — выбрать","E / hold Space — take ally   |   Space — camera   |   LMB / RMB — cycle"):Pick("Нет свободных союзников","No allies available"),19);
                }
                if(game.AllyAvailable&&game.RestartProgress>0)Rect(-742,-297,1480*game.RestartProgress,5,ink);
            }
            else{Table(-360,-60,720,130);Text(-325,22,Pick("ВЫ УБИТЫ","YOU DIED"),32);Text(-325,-26,Pick("Возвращение через 3 секунды","Respawning in 3 seconds"),22);}
        }
        if(game.Score)
        {
            Table(-620,-310,1240,670);
            if(game.Freeze<=0||!game.Rounds)Text(-590,321,(arena??ArenaDefinition.Port).Title(game.Language)+Pick(" / СЧЁТ"," / SCOREBOARD"),28);
            Text(-590,275,Pick("Игрок","Player"),22);Text(-388,275,game.Bomb.Enabled?Pick("Задача","Task"):Pick("Класс","Class"),20);Text(-194,275,Pick("Модель","Model"),20);Text(-18,275,game.Bomb.Enabled?Pick("КР","CR"):"XP",21,0xFFDA76);Text(129,275,Pick("Убито","Kills"),20);Text(260,275,Pick("Смерти","Deaths"),20);Text(435,275,Pick("Статус","Status"),20);Line(-620,261,620,261);
            double y=226,rowStep=Math.Min(32,378.0/Math.Max(1,game.Scores.Length)),rowFont=game.Scores.Length<=10?20:Math.Min(20,rowStep*.74);
            foreach(bool isCt in new[]{false,true})
            {
                int heading=game.TeamColorOutlines?Banner.Color(isCt):ink;
                Text(-590,y,game.TeamTitle(isCt),23,heading);y-=39;
                foreach(var row in game.Scores.Where(r=>r.IsCt==isCt).OrderByDescending(r=>r.Kills))
                {
                    int rowColor=game.TeamColorOutlines?Banner.Color(row.IsCt):ink;
                    Text(-583,y,row.Name,Math.Min(17,rowFont),rowColor);Text(-388,y,row.Job,Math.Min(17,rowFont),row.Working?0xFFDA76:ink);Text(-194,y,row.Kit,Math.Min(16,rowFont));Text(-18,y,row.Credits.ToString(),rowFont,0xFFDA76);Text(145,y,row.Kills.ToString(),rowFont);Text(290,y,row.Deaths.ToString(),rowFont);Text(435,y,row.Dead?Pick("Убит","Dead"):row.ProjectPercent>0?Pick("Монтаж ","Build ")+row.ProjectPercent+"%":row.ProjectPercent==0?Pick("В пути","En route"):Pick("В игре","Alive"),rowFont);
                    Line(-620,y-7,620,y-7);y-=rowStep;
                }
                y-=24;
            }
            Text(-590,-280,Pick("Tab — удерживать для просмотра","Hold Tab to view the scoreboard"),16);
            if(!game.Bomb.Enabled)Text(-590,-303,Pick("Оранжевый — Доминион     Бирюзовый — Коллектив","Orange — Dominion     Teal — Collective"),14);
        }
        // Draw last so preparation remains visible above B/Tab menus. The number
        // pulses twice per second while a continuous bar makes progress obvious.
        if(game.Rounds&&game.Freeze>0&&(game.Menu>=0||game.Score))
        {
            // Scoreboard header is replaced by the countdown; do not cover rows.
            if(game.Menu==Combat.SettingsMenu||game.Menu>=Combat.DifficultyMenu)
            {
                Table(-520,-280,1040,52);
                Text(-490,-263,Pick($"ПОДГОТОВКА: {Math.Ceiling(game.Freeze):0} СЕК.",$"WARMUP: {Math.Ceiling(game.Freeze):0} S"),24);
            }
            else if(game.Score)
            {
                Text(-590,321,Pick($"ПОДГОТОВКА РАУНДА — {Math.Ceiling(game.Freeze):0} СЕК. ДО СТАРТА",$"ROUND STARTS IN {Math.Ceiling(game.Freeze):0} S"),28);
                Rect(-590,305,1180*Compat.Clamp(game.Freeze/Combat.WarmupDuration,0,1),4,ink);
            }
            else
            {
            double offset=game.Menu==6?-455:game.Menu>=6?-400:0;
            Table(180,152+offset,590,145);
            Text(198,265+offset,Pick("ПОДГОТОВКА РАУНДА","ROUND WARMUP"),23);
            int color=(int)(game.Freeze*4)%2==0?ink:0x707070;
            Text(205,207+offset,Math.Ceiling(game.Freeze).ToString("0"),46,color);
            Text(270,230+offset,Pick("СЕК. ДО СТАРТА","SECONDS TO START"),20);Text(270,198+offset,Pick("B — ПОКУПКА","B — BUY"),20);
            Rect(198,166+offset,552*Compat.Clamp(game.Freeze/Combat.WarmupDuration,0,1),5,ink);
            }
        }
    }
}
