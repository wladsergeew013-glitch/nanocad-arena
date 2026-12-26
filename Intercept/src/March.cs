namespace CadDustLab;
public sealed partial class Combat
{
    // Steering only needs local neighbours. Keep lists and reuse their storage,
    // including the cells traversed during the previous step.
    private const int CellWidth=112;
    private readonly Dictionary<(int x,int y),List<Bot>> columns=new();
    private readonly List<List<Bot>> activeColumns=new();
    private readonly Queue<Bot> routes=new();
    private readonly bool[] waitingPath=new bool[BattleSize.Max+1];
    private int scanTurn;
    private static int CellAt(double n)=>(int)Math.Floor(n/CellWidth);
    private void ClearMarch()
    {
        routes.Clear();Array.Clear(waitingPath,0,waitingPath.Length);scanTurn=0;
        columns.Clear();activeColumns.Clear();
    }
    private void AssembleMarch(double dt,bool assess)
    {
        if(assess)scanTurn=(scanTurn+1)%4;
        foreach(var list in activeColumns)list.Clear();
        activeColumns.Clear();
        foreach(var b in Bots)
        {
            if(!b.Alive)continue;
            var key=(CellAt(b.Eye.X),CellAt(b.Eye.Y));
            if(!columns.TryGetValue(key,out var list))columns[key]=list=new List<Bot>();
            if(list.Count==0)activeColumns.Add(list);
            list.Add(b);
        }
        // FIFO prevents a slot near the head of the roster from starving others.
        // Pull the current goal when the request runs. Direct vehicle hand-offs
        // remain synchronous because their caller needs a reachability answer.
        int allowance=Math.Clamp((int)Math.Ceiling(dt*62),2,5);
        while(allowance>0&&routes.Count>0)
        {
            var b=routes.Dequeue();
            waitingPath[b.Id]=false;
            if(!b.Alive||b==seat||EnRoute(b)||AtGoal(b))continue;
            Plan(b);allowance--;
        }
    }
    private void RequestPath(Bot b)
    {
        if(!LargeBattle){Plan(b);return;}
        if(waitingPath[b.Id])return;
        waitingPath[b.Id]=true;routes.Enqueue(b);
    }
    private V Spacing(Bot b)
    {
        V result=default;
        void Local(List<Bot> list)
        {
            foreach(var next in list)
            {
                if(next==b||!next.Alive||Math.Abs(next.Eye.Z-b.Eye.Z)>64)continue;
                double x=b.Eye.X-next.Eye.X,y=b.Eye.Y-next.Eye.Y,sq=x*x+y*y;
                if(sq<=1||sq>=34*34)continue;
                var d=new V(x,y,0);
                result+=d.Unit*((34-d.Length)/34);
            }
        }
        if(!LargeBattle)Local(Bots);
        else
        {
            int x=CellAt(b.Eye.X),y=CellAt(b.Eye.Y);
            for(int i=x-1;i<=x+1;i++)
            for(int j=y-1;j<=y+1;j++)
                if(columns.TryGetValue((i,j),out var list))Local(list);
        }
        return result;
    }
}
