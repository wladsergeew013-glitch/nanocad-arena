namespace CadDustLab;

public sealed partial record CombatSnapshot { internal Bulletin? Transmission {get;init;} }
internal sealed record Bulletin(string Key,string Head,string Text,string Line,int Priority,double At);
// A short, replaceable queue. It consumes snapshots on both sides of a co-op
// game and never changes decisions, input, or the simulation's random stream.
internal sealed class Adviser
{
    internal Bulletin? Current {get;private set;}
    internal double Started {get;private set;}
    internal bool East {get;private set;}
    private CombatSnapshot? last;
    private readonly Dictionary<string,double> expires=new();
    private readonly List<Bulletin> pending=new(4);
    internal static readonly string[] Callsigns={"Альфа","Браво","Чарли","Дельта","Эхо","Фокстрот","Гольф"};
    private double urgentAfter;
    public void Clear()
    {
        last=null;Current=null;Started=-20;urgentAfter=0;pending.Clear();expires.Clear();
    }

    internal Bulletin? Read(CombatSnapshot g)
    {
        double now=g.Time;
        bool east=!g.Bomb.Enabled&&g.PlayerTeam==Team.CT;
        var old=last;
        if(old==null||east!=East||old.Round!=g.Round||now<old.Time||g.Freeze>old.Freeze+.1||old.Language!=g.Language)
        {
            Clear();last=g;East=east;return null;
        }
        last=g;
        if(g.MatchComplete||g.RoundResult.Length!=0){Current=null;pending.Clear();return null;}
        string L(string a,string b)=>g.Language.Pick(a,b);
        void Send(string key,string head,string text,string line,int priority=1)
        {
            pending.RemoveAll(m=>m.Key==key);
            if(expires.TryGetValue(key,out double until)&&now<until)return;
            if(g.Language==UiLanguage.Russian)
            {
                string cue=key;
                if(key=="site")cue="plant"+g.Bomb.Site;
                else if(key.StartsWith("take"))cue="taken"+key[4..];
                else if(key.StartsWith("flag"))cue="under"+key[4..];
                else if(key.StartsWith("call")&&int.TryParse(key[4..],out int bits))
                    cue=(bits&32)>0?"line":(bits&16)>0?"air":(bits&2)>0?"turret":(bits&1)>0?"launcher":(bits&4)>0?"med":"ammo";
                line=RadioBank.Cue(east,cue);
            }
            pending.Add(new(key,head,text,line,priority,now));
            if(pending.Count>3)pending.Remove(pending.MinBy(m=>m.Priority)!);
        }
        if(g.Bomb.Enabled)
        {
            if(g.Bomb.Site>=0&&old.Bomb.Site<0)
            {
                string name=BombSite.Key(g.Bomb.Site);
                Send("site",L("ЗАКЛАДКА","PLANTED"),L($"Бомба на точке {name}",$"Site {name} armed"),L($"Закладка на точке {name}.",$"Device planted at {name}."),3);
            }
        }
        else
        {
            var h=g.Economy.Home;var was=old.Economy.Home;
            int side=east?-1:1;
            if(h.Alert&&!was.Alert)
            {
                string site=east?L("Ядро","Core"):L("Штаб","HQ");
                Send("base",L("ТРЕВОГА","ALERT"),site+L(" под ударом"," under attack"),
                    east?L("Внимание. Ядро под ударом.","Warning. Core under attack."):L("Наш штаб атакован!","Our headquarters is under attack!"),4);
            }
            if(!h.Alert)pending.RemoveAll(m=>m.Key=="base");
            foreach(var s in g.Sectors)
            {
                if(s.Id>=old.Sectors.Length)continue;
                Sector prev=old.Sectors[s.Id];
                var key="flag"+s.Id;
                var point=L("ТОЧКА ","POINT ")+s.Name;
                if(g.Language==UiLanguage.Russian&&s.Id is >=0 and <7)
                    point+="   "+Callsigns[s.Id];
                if(s.Owner!=prev.Owner)
                {
                    pending.RemoveAll(m=>m.Key==key);
                    if(s.Owner==side)Send("take"+s.Id,point,L("Под контролем","Secured"),
                        east?L($"Узел {s.Name} подключён.",$"Node {s.Name} linked."):L($"Мы взяли точку {s.Name}.",$"Point {s.Name} secured."),2);
                    else if(prev.Owner==side)Send("lost"+s.Id,point,L("Контроль потерян","Control lost"),
                        L($"Потеряна точка {s.Name}.",$"Point {s.Name} lost."),3);
                    else if(s.Id==Strongholds.Gate(east)&&s.Owner==-side)
                        Send("shield",point,L("Щит базы отключён","Base shield offline"),L("Щит базы отключён.","Base shield offline."),3);
                }
                else if(s.Contested&&!prev.Contested&&s.Owner==side)
                    Send(key,point,L("Идёт захват врагом","Under attack"),
                        L($"Противник у точки {s.Name}.",$"Point {s.Name} under attack."),3);
                else if(!s.Contested)pending.RemoveAll(m=>m.Key==key);
                if(s.Owner==side)pending.RemoveAll(m=>m.Key=="lost"+s.Id);
                else pending.RemoveAll(m=>m.Key=="take"+s.Id);
            }
            if(g.Rescue is {Called:true,Medic:>0}&&old.Rescue is not {Called:true,Medic:>0})
                Send("care",L("СИГНАЛ ПРИНЯТ","REQUEST ACCEPTED"),east?L("Механик в пути","Mechanic on the way"):L("Медик в пути","Medic on the way"),"Help is on the way.",4);
            if(!g.Rescue.Called||g.Rescue.Medic<=0)pending.RemoveAll(m=>m.Key=="care");
            int prize=g.Calls.Tickets&~old.Calls.Tickets;
            if(old.Calls.Single)prize&=~1;
            if(prize!=0)
            {
                bool station=(prize&2)!=0;
                if((prize&48)!=0)
                {
                    bool line=(prize&32)!=0;
                    Send("call"+prize,L("АВИАЦИЯ","AIR SUPPORT"),line?L("Проход   Q  6","Strafing run   Q  6"):L("Налёт   Q  5","Area strike   Q  5"),
                        line?L("Проход готов.","Strafing run available."):L("Авиация на связи.","Air support ready."),2);
                }
                else if((prize&3)==0)
                {
                    bool med=(prize&4)!=0;
                    Send("call"+prize,L("ПОДДЕРЖКА","SUPPORT"),med?L("Аптечка   Q  3","Medkit   Q  3"):L("Боезапас   Q  4","Ammo   Q  4"),
                        med?L("Доступна аптечка.","Medkit ready."):L("Доступен боезапас.","Ammo ready."),1);
                }
                else
                Send("call"+prize,L("ПОДДЕРЖКА","SUPPORT"),station?(g.PlayerTeam==Team.CT?L("Автотурель   Q  2","Sentry   Q  2"):L("Станция   Q  2","Station   Q  2")):east?"RIFT   Q  1":L("Ледокол   Q  1","Icebreaker   Q  1"),
                    station?L("Доступна турель.","Station available."):L("Доступен Ледокол.","Icebreaker ready."),2);
            }
            int changed=h.Mask&~was.Mask;
            for(int i=0;i<Tech.Count;i++)if(Tech.Has(changed,i))
            {
                var what=i switch{
                    0=>L("Усилена броня","Armor improved"),1=>L("Открыты бастионы","Bastions ready"),2=>L("Цитадель готова","Citadel ready"),
                    3=>L("Логистика готова","Logistics ready"),4 or 5=>L("Открыт ","Unlocked ")+Tech.Topic(i,east,g.Language),
                    6=>L("Батарея готова","Battery ready"),7=>east?L("Открыта «Сота»","Hive unlocked"):L("Доступен танк","Tank unlocked"),
                    8=>east?L("Открыт «Свод»","Vault unlocked"):L("Доступен «Летун»","Flyer unlocked"),
                    _=>Tech.Topic(i,east,g.Language)};
                Send("tech"+i,L("ИССЛЕДОВАНИЕ","RESEARCH"),what,L("Исследование завершено. ","Research complete. ")+what+".",i is 4 or 5 or 7 or 8?2:1);
            }
        }
        if(now-Started>4.35)Current=null;
        pending.RemoveAll(m=>now-m.At>(m.Key.StartsWith("tech")?14:7));
        if(pending.Count==0)return null;
        var next=pending.MaxBy(m=>m.Priority)!;
        if(now-Started<5.4&&!(next.Priority==4&&now>=urgentAfter&&now-Started>2.25))return null;
        pending.Remove(next);
        expires[next.Key]=now+(next.Priority>=3?24:11);
        if(next.Priority==4)urgentAfter=now+20;
        Current=next;Started=now;return next;
    }
}
