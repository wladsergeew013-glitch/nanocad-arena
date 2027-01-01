namespace CadDustLab;

// Keys 0..30 are the persistent damage slots. Flags, a mobile plant
// and the two core defences must never alias the six generator slots.
internal static class StructureSite
{
    internal const int Plant=Sector.Facilities+Sector.Count;
    internal const double Lifetime=52;
    internal static int Key(Purchase kind,int index,bool east)=>kind switch
    {
        Purchase.Bunker or Purchase.Upgrade or Purchase.Lab or Purchase.Works=>index,
        Purchase.Grid=>Sector.GridStart+index,
        Purchase.Cover or Purchase.Embrasure=>Sector.Slot(index,1),
        Purchase.Station=>Sector.Slot(index,2),
        Purchase.Flag=>Sector.Facilities+index,
        Purchase.Tower=>Plant+(east?2:1),Purchase.Transit=>Plant,
        _=>-1
    };
    internal static Purchase Type(int slot)=>slot switch
    {
        <Sector.Count=>Purchase.Bunker,<Sector.GridStart=>Purchase.Cover,
        <Sector.StationStart=>Purchase.Grid,<Sector.CampusStart=>Purchase.Station,
        <Sector.Facilities=>Combat.LabSlot(slot)?Purchase.Lab:Purchase.Works,
        <Plant=>Purchase.Flag,Plant=>Purchase.Transit,_=>Purchase.Tower
    };
    internal static string Stage(int progress,UiLanguage lang)=>progress switch
    {
        <10=>lang.Pick("Разметка","Layout"),
        <25=>lang.Pick("Основание","Foundation"),
        <52=>lang.Pick("Каркас","Frame"),
        <82=>lang.Pick("Панели","Panels"),
        <96=>lang.Pick("Монтаж","Fitting"),
        _=>lang.Pick("Пуск","Startup")
    };
    internal static (double W,double D,double H) Span(Purchase kind,int level=1)=>kind switch
    {
        Purchase.Lab=>(68,66,117+14*level),Purchase.Works=>(98,79,126),
        Purchase.Bunker=>(77,70,91),Purchase.Cover=>(12,64,48),
        Purchase.Station=>(34,34,72),Purchase.Transit=>(28,34,81),
        Purchase.Flag=>(46,46,99),Purchase.Tower=>(34,34,52),
        Purchase.Upgrade=>(46,42,38),Purchase.Embrasure=>(16,43,33),
        Purchase.Grid=>(39,39,GeneratorHousing.Height(level)-14-(level>1?14:0)),_=>(34,34,74)
    };
}
