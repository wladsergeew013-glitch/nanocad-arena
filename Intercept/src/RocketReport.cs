namespace CadDustLab;

public readonly record struct RocketReport(double Until,MossTarget Kind,int Target,int Health,int Shield,
    bool Destroyed,int Others,int Splash,double Meters);

public sealed partial class Combat
{
    private void ReportRocket(RoundFlight r,MossTarget kind,int target,int hp,int shield,bool fatal,int others,int splash)
    {
        if(r.Owner==null)rocketHit=new(Time+1.55,kind,target,hp,shield,fatal,others,splash,r.Travel/36);
        if(reviewHost==null)return;
        var q=r.Center;
        string item=Armory.Name(r.Model,r.Side<0);
        JournalEvent(FormattableString.Invariant(
            $"{item} #{r.Owner?.Id??0} → {kind} #{target} ({q.X:F0},{q.Y:F0},{q.Z:F0}) {r.Travel/36:F1} м • HP −{hp}, щит −{shield}, рядом {others} (−{splash} HP)"));
    }
}

internal static class RocketHud
{
    internal static void Draw(List<ScreenPolygon> list,List<ScreenLabel> labels,CombatSnapshot game)
    {
        var hit=game.RocketHit;
        string L(string a,string b)=>game.Language.Pick(a,b);
        string result=hit.Kind switch
        {
            MossTarget.Actor=>hit.Destroyed?L("ЦЕЛЬ УСТРАНЕНА","ELIMINATED"):L("ПРЯМОЕ ПОПАДАНИЕ","DIRECT HIT"),
            MossTarget.Cruiser=>hit.Destroyed?L("КРЕЙСЕР СБИТ","CRUISER DOWN"):L("КРЕЙСЕР","CRUISER HIT"),
            MossTarget.Hull=>hit.Destroyed?L("ТЕХНИКА УНИЧТОЖЕНА","VEHICLE KILL"):L("БРОНЯ","HULL HIT"),
            MossTarget.Shield=>L("СИЛОВОЙ БАРЬЕР","BARRIER"),
            MossTarget.Breach=>hit.Destroyed?L("ПРОХОД ОТКРЫТ","BREACH OPEN"):L("СТЕНА ПОВРЕЖДЕНА","WALL DAMAGED"),
            MossTarget.Extractor=>hit.Destroyed?L("ЭКСТРАКТОР РАЗРУШЕН","EXTRACTOR DOWN"):L("ЭКСТРАКТОР","EXTRACTOR HIT"),
            MossTarget.Surface=>L("ПРЕГРАДА","COVER"),
            MossTarget.Range=>L("ВНЕ ДАЛЬНОСТИ","OUT OF RANGE"),
            MossTarget.Ally=>L("СВОИ","FRIENDLY"),
            _=>hit.Destroyed?L("ОБЪЕКТ РАЗРУШЕН","DESTROYED"):L("ОБЪЕКТ","STRUCTURE")
        };
        bool damaged=hit.Health+hit.Shield+hit.Splash>0;
        int accent=hit.Destroyed?0xFFB267:damaged?0x80F3D0:0xFF9C64;
        void Text(int x,int y,string text,int size,int color)=>labels.Add(new(new V(x,y,90),text,size,color));
        // Draw after the launch sight, and keep the eye line clear even on a miss.
        int x=40,y=-152;
        string range=hit.Meters.ToString("0.#")+L(" м"," m");
        string head=result+"   "+range;
        string line=hit.Health>0?"−"+hit.Health+" HP":"";
        if(hit.Shield>0)line+="  −"+hit.Shield+L(" ЩИТ"," SHIELD");
        if(hit.Others>0)line+=L("   ВЗРЫВ −","   BLAST −")+hit.Splash;
        int w=Math.Max(head.Length*10+24,line.Length*11+25);
        int h=damaged?58:32;
        PortHud.Box(list,x,y+58-h,w,h,0x0B1926);
        PortHud.Box(list,x,y+58-h,4,h,accent);
        Text(x+13,y+36,head,15,accent);
        if(damaged)Text(x+13,y+9,line.Trim(),17,0xF0F6FF);
    }
}
