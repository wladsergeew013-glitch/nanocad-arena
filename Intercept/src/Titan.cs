namespace CadDustLab;

// 5 identifies the cruiser on lock-on displays. The two superheavy hulls
// have distinct identifiers because their height and undercarriage differ.
internal static class Titan
{
    private static readonly V Z=new(0,0,1);
    internal const int Rampart=6,Colossus=7;
    internal static bool Is(int type)=>type is Rampart or Colossus;
    internal static int Model(bool east)=>east?Colossus:Rampart;
    internal static string Name(bool east,UiLanguage lang)=>east?lang.Pick("КОЛОСС","COLOSSUS"):lang.Pick("ИСПОЛИН","BEHEMOTH");
    internal static string Primary(bool east,UiLanguage lang)=>east?lang.Pick("Плазменное ядро","Plasma core"):lang.Pick("Спаренная «Гром»","Twin Thunder");
    internal static Rig Outfitting=>new(new(0,1),new(1,1),new(1,1),default,default);
    internal static double Height(int model)=>model==Rampart?121:419;
    internal static double Length(int model)=>model==Rampart?146:104;
    internal static double Width(int model)=>model==Rampart?116:99;
    internal static double Camera(int model)=>model==Rampart?97:Bridge*2.22+30;
    internal static void Leg(V v,V x,V y,double travel,double scale,int s,int j,out V hip,out V knee,out V foot,out V tip)
    {
        double phase=travel/(64*scale)+(s==j?.5:0);
        phase-=Math.Floor(phase);
        double t=Math.Max(0,(phase-.65)/.35);
        double slice=20.8-phase*64+64*t*t*(3-2*t);
        double lift=16*Math.Pow(Math.Sin(t*Math.PI),2);
        V radial=(x*j+y*(s*.9)).Unit;
        hip=v+radial*19+Z*37.6;
        tip=v+radial*73+x*slice+Z*(-25.88+lift);
        foot=tip+Z*20-radial*4;
        V vector=foot-hip;
        double length=vector.Length;
        const double femur=46,tibia=73;
        double along=(length*length+femur*femur-tibia*tibia)/(2*length);
        V axis=vector.Unit,perp=(Z-axis*axis.Z).Unit;
        knee=hip+axis*along+perp*Math.Sqrt(Math.Max(0,femur*femur-along*along));
    }
    internal const double Bridge=129;
    internal static V Pivot(int model,V forward)=>model==Rampart?forward*-13+new V(0,0,35):new V(0,0,Bridge);
    internal static double Span(int model)=>model==Rampart?103:37;
    internal static double Port(int model)=>model==Rampart?11.2:0;
}
