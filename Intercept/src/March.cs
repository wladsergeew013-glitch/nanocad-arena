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
        routedWalls=routedTowers=-1;
        routes.Clear();Array.Clear(waitingPath,0,waitingPath.Length);scanTurn=0;
        columns.Clear();activeColumns.Clear();
    }
    // A unit can walk at full speed on alternating steps without leaving a
    // doorway. Count only sustained movement towards a distant assignment.
    // Pauses, close work and exchanges of fire do not imply a blocked route.
    private bool Circling(Bot b,double dt)
    {
        if(b.Resting||b.Waypoint>=b.Path.Count||!b.FallingBack&&Time-b.LastSeen<.55||Across(b.Eye,b.Goal)<115)
        {b.MarchTime=0;return false;}
        if(b.MarchTime==0||Time-b.LastStride>.3||Time<b.LastStride||Across(b.Eye,b.MarchMark)>41)
        {b.MarchMark=b.Eye;b.MarchTime=0;}
        b.LastStride=Time;b.MarchTime+=dt;
        return b.MarchTime>=1.2;
    }

    private void AvoidPassage(Bot b)
    {
        if(b.Waypoint>=b.Path.Count)return;
        // A portal has two points, one on each side. Blacklisting our own
        // cell does nothing because A* already starts there.
        var nav=scene.Navigation;
        int here=nav.Nearest(b.Eye).Id;
        for(int i=b.Waypoint;i<b.Path.Count;i++)
        {
            int next=nav.Nearest(b.Path[i]).Id;
            if(next==here)continue;
            b.Avoid.Add(next);break;
        }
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
    private bool BodyBlocked(Bot b,V to)
    {
        bool Touch(List<Bot> cells)
        {
            foreach(var other in cells)
            {
                if(b==other||!other.Alive||other.Pilot||Math.Abs(to.Z-other.Eye.Z)>57)continue;
                double x=to.X-other.Eye.X,y=to.Y-other.Eye.Y,r=x*x+y*y;
                if(r>=26*26)continue;
                x=b.Eye.X-other.Eye.X;y=b.Eye.Y-other.Eye.Y;
                if(r<x*x+y*y-.0001)return true;
            }
            return false;
        }
        if(!LargeBattle)return Touch(Bots);
        int x=CellAt(to.X),y=CellAt(to.Y);
        for(int i=x-1;i<=x+1;i++)for(int j=y-1;j<=y+1;j++)
            if(columns.TryGetValue((i,j),out var list)&&Touch(list))return true;
        return false;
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
                if(sq>=46*46)continue;
                if(sq<=1){result+=new V(b.Id<next.Id?-2:2,0,0);continue;}
                var d=new V(x,y,0);
                result+=d.Unit*((46-d.Length)/25);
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
