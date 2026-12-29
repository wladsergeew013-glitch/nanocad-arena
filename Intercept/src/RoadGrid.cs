namespace CadDustLab;

// Derived once from the same BSP as TryWalk. A cell reserves the vehicle's
// turning circle, plus the 16-unit hull expansion already in CanOccupy.
internal sealed class RoadGrid
{
    private const int Step=16;
    private readonly int width,height;
    private readonly V origin;
    private readonly byte[] lanes;
    private readonly float[] floor;
    private readonly bool[] closed;
    private readonly byte[] obstacles;
    private readonly int[] parent;
    private readonly float[] cost;
    private readonly PriorityQueue<int,float> open=new(1024);
    private int Id(int x,int y)=>x+y*width;
    private V Point(int id)=>new(origin.X+id%width*Step,origin.Y+id/width*Step,floor[id]);
    private int X(double x)=>Math.Clamp((int)Math.Round((x-origin.X)/Step),0,width-1);
    private int Y(double y)=>Math.Clamp((int)Math.Round((y-origin.Y)/Step),0,height-1);
    public RoadGrid(Scene scene,V low,V high)
    {
        origin=low+new V(Step/2,Step/2,0);
        width=(int)((high.X-low.X)/Step);height=(int)((high.Y-low.Y)/Step);
        int n=width*height;
        lanes=new byte[n];floor=new float[n];obstacles=new byte[n];closed=new bool[n];
        parent=new int[n];cost=new float[n];
        for(int i=0;i<n;i++)
        {
            var p=Point(i);double z=scene.RoadLevel(p);
            floor[i]=(float)z;
            if(!scene.CanOccupy(p with{Z=z})||!scene.CanOccupy(p with{Z=z+18}))obstacles[i]|=1;
            if(!scene.CanOccupy(p with{Z=FlightRules.Deck+14*36}))obstacles[i]|=2;
        }
        // Sample an expanded disc. Inclines change the suspension height, while
        // actual walls exclude the whole outline of the chassis.
        var offsets=new List<(int step,int r)>();
        for(int j=-7;j<=7;j++)for(int i=-7;i<=7;i++)
        {
            int r=i*i+j*j;
            if(r<=49)offsets.Add((i+j*width,r));
        }
        for(int y=7;y<height-7;y++)for(int x=7;x<width-7;x++)
        {
            int id=Id(x,y);
            byte mask=31;
            foreach(var (step,r) in offsets)
            {
                int next=id+step;
                if((obstacles[next]&2)!=0)mask&=27;
                if((obstacles[next]&1)!=0)
                    mask&=(byte)(r<=9?4:r<=16?12:r<=25?28:29);
                if(mask==0)break;
            }
            lanes[id]=mask;
        }
    }

    private void Block(V low,V high,double pad,byte bits=3)
    {
        int left=Math.Max(0,(int)Math.Ceiling((low.X-pad-origin.X)/Step));
        int right=Math.Min(width-1,(int)Math.Floor((high.X+pad-origin.X)/Step));
        int bottom=Math.Max(0,(int)Math.Ceiling((low.Y-pad-origin.Y)/Step));
        int top=Math.Min(height-1,(int)Math.Floor((high.Y+pad-origin.Y)/Step));
        for(int y=bottom;y<=top;y++)
            for(int i=Id(left,y);i<=Id(right,y);i++)obstacles[i]|=bits;
    }

    // Sample a legal turning position without running A* for each candidate.
    // Dynamic obstacles are still checked against the selected route below.
    internal bool TryStation(V candidate,int type,out V point)
    {
        int id=Id(X(candidate.X),Y(candidate.Y));
        point=Point(id);
        int mask=type==1?1:type==3?4:2;
        return (lanes[id]&mask)!=0&&Math.Abs(point.X-candidate.X)<=Step&&Math.Abs(point.Y-candidate.Y)<=Step;
    }

    // Only the simulation thread searches this grid. The renderer gets an
    // immutable copy of the active part of the resulting path.
    internal List<V> Path(V from,V goal,int type,ShelterWall[] walls,V? detour=null,double radius=0,int towers=0,bool support=false)
    {
        if(type==4)type=2; // The two heavy chassis have the same clearance.
        int mask=1<<(type-1),narrow=type==1?8:type==2?16:0;
        Array.Clear(obstacles);Array.Clear(closed);Array.Fill(cost,float.PositiveInfinity);
        open.Clear();
        foreach(var w in walls)
        {
            if(type==3&&w.High.Z<14*36)continue;
            Block(w.Low,w.High,type==1?87:119,1);
            Block(w.Low,w.High,type==1?60:66);
        }
        if(type!=3)
        for(int i=0;towers!=0;i++,towers>>=1)
            if((towers&1)!=0){var c=Sector.Location(i);Block(c,c,type==1?148:178);}
        if(detour is {} at)Block(at,at,radius);
        // The extra cell keeps diagonals and line smoothing outside the
        // capture square. A crew taking over inside a flag may drive out.
        if(support)
        for(int i=0;i<Sector.Count;i++)
        {
            V c=Sector.Location(i);
            if(Math.Abs(from.X-c.X)<=Sector.Radius&&Math.Abs(from.Y-c.Y)<=Sector.Radius)continue;
            Block(c,c,Sector.Radius+Step);
        }
        int best=-1;
        double nearest=double.PositiveInfinity;
        bool Wide(int k)=>(lanes[k]&mask)!=0&&obstacles[k]==0;
        bool Walkable(int k)=>Wide(k)||(lanes[k]&narrow)!=0&&obstacles[k]!=3;
        // A manually parked vehicle may be off the central paths. Only choose
        // close entry cells, never jump directly from a blocked starting point.
        int cx=X(from.X),cy=Y(from.Y);
        for(int y=Math.Max(0,cy-8);y<=Math.Min(height-1,cy+8);y++)
        for(int x=Math.Max(0,cx-8);x<=Math.Min(width-1,cx+8);x++)
        {
            int k=Id(x,y);
            if(!Walkable(k))continue;
            double gap=((Point(k)-from) with{Z=0}).Length;
            if(gap<nearest){nearest=gap;best=k;}
        }
        if(best<0)return new();
        int start=best,finish=Id(X(goal.X),Y(goal.Y));
        if(!Walkable(finish))
        {
            double gap=225;
            for(int y=Math.Max(0,Y(goal.Y)-14);y<=Math.Min(height-1,Y(goal.Y)+14);y++)
            for(int x=Math.Max(0,X(goal.X)-14);x<=Math.Min(width-1,X(goal.X)+14);x++)
            {
                int k=Id(x,y);
                if(!Walkable(k))continue;
                double d=((Point(k)-goal) with{Z=0}).Length;
                if(d<gap){gap=d;finish=k;}
            }
            if(gap==225)return new();
        }
        int dx=finish%width,dy=finish/width;
        float Estimate(int id)
        {
            int a=Math.Abs(id%width-dx),b=Math.Abs(id/width-dy);
            return Math.Max(a,b)+.4142f*Math.Min(a,b);
        }
        float smallest=Estimate(start);
        cost[start]=0;open.Enqueue(start,0);
        while(open.TryDequeue(out int k,out _))
        {
            if(closed[k])continue;
            closed[k]=true;
            float left=Estimate(k);
            if(left<smallest){best=k;smallest=left;}
            if(k==finish)break;
            // Do not cut across two touching blocked cells at a diagonal.
            for(int j=-1;j<=1;j++)for(int i=-1;i<=1;i++)
            {
                int next=k+j*width+i;
                if(closed[next]||!Walkable(next))continue;
                bool diagonal=i!=0&&j!=0;
                if(diagonal&&(!Wide(k)||!Wide(next)||!Wide(k+i)||!Wide(k+j*width)))continue;
                float g=cost[k]+(diagonal?1.414214f:1f)*(Wide(next)?1:3.8f);
                if(g>=cost[next])continue;
                cost[next]=g;parent[next]=k;
                open.Enqueue(next,g+Estimate(next)*1.025f);
            }
        }
        var result=new List<V>();
        if(((Point(best)-goal) with{Z=0}).Length>225)return result;
        // Compress straight runs and use a supercover line test to remove
        // unnecessary bends. No corner may graze the forbidden cell.
        bool Clear(int a,int b)
        {
            int x=a%width,y=a/width,u=b%width-x,v=b/width-y;
            int nx=Math.Abs(u),ny=Math.Abs(v),sx=Math.Sign(u),sy=Math.Sign(v);
            for(int ix=0,iy=0;ix<nx||iy<ny;)
            {
                int compare=(1+2*ix)*ny-(1+2*iy)*nx;
                if(compare==0&&(!Walkable(Id(x+sx,y))||!Walkable(Id(x,y+sy))))return false;
                if(compare<=0){x+=sx;ix++;}
                if(compare>=0){y+=sy;iy++;}
                if(!Walkable(Id(x,y))||nx*ny!=0&&!Wide(Id(x,y)))return false;
            }
            return true;
        }
        int tail=best;
        result.Add(Point(best));
        for(int k=best;k!=start;)
        {
            int prev=parent[k];
            if(k!=tail&&(!Clear(tail,prev)||Wide(prev)!=Wide(k))){result.Add(Point(k));tail=k;}
            k=prev;
        }
        if(nearest>Step*.8)result.Add(Point(start));
        result.Reverse();
        return result;
    }
}
