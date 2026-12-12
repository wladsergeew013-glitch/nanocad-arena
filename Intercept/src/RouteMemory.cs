namespace CadDustLab;

public sealed partial class Combat
{
    // Bounded, per-faction history of losses. Spread cost over linked navigation
    // cells only. A parallel street on the other side of a wall stays available.
    private sealed class RouteMemory
    {
        private readonly Dictionary<int,(double Peak,double Until)> events=new();
        private readonly Dictionary<int,double> prices=new();
        private readonly List<int> expired=new();
        private readonly Queue<(int Cell,int Distance)> frontier=new();
        private readonly HashSet<int> seen=new();
        private double nextUpdate;
        private const double Lifetime=16;
        public void Clear(){events.Clear();prices.Clear();nextUpdate=0;}
        public void Add(Navigation navigation,V point,double now)
        {
            int id=navigation.Nearest(point).Id;
            seen.Clear();frontier.Clear();seen.Add(id);frontier.Enqueue((id,0));
            while(frontier.Count>0)
            {
                var (cell,d)=frontier.Dequeue();
                var last=events.GetValueOrDefault(cell);
                double extra=last.Peak*Math.Max(0,last.Until-now)/Lifetime;
                events[cell]=(Math.Min(4,extra+(4-d)*.37),now+Lifetime);
                if(d==3)continue;
                foreach(var link in navigation.Areas[cell].Links)
                    if(seen.Add(link[0]))frontier.Enqueue((link[0],d+1));
            }
            nextUpdate=0;
        }
        public Dictionary<int,double>? At(double now)
        {
            if(events.Count==0)return null;
            if(now>=nextUpdate)
            {
                prices.Clear();expired.Clear();nextUpdate=now+.5;
                foreach(var (id,value) in events)
                {
                    if(value.Until<=now)expired.Add(id);
                    else prices[id]=value.Peak*(value.Until-now)/Lifetime;
                }
                foreach(int id in expired)events.Remove(id);
            }
            return prices.Count==0?null:prices;
        }
    }
    private readonly RouteMemory westRoutes=new(),eastRoutes=new();
    private RouteMemory MemoryFor(bool east)=>east?eastRoutes:westRoutes;
    private void NoteLoss(bool east,V position)
    {
#if STANDALONE
        if(controlRoute)return;
#endif
        if(Progression)MemoryFor(east).Add(scene.Navigation,position,Time);
    }
}
