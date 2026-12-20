namespace CadDustLab;
public readonly record struct Remnant(V Base,V Normal,int Kind,int Slot,double Ends);
public sealed partial record CombatSnapshot { public Remnant[] Debris {get;init;}=Array.Empty<Remnant>(); }
public sealed partial class Combat
{
    private readonly List<Remnant> debris=new(32);
    internal void MarkGround(V eye,bool machine)
    {
        if(!scene.Arena.Snow)return;
        var end=eye-new V(0,0,320);
        double t=scene.Trace(eye,end,out var normal);
        if(t<=0||t>=1||normal.Z<.55)return;
        Remember(new(eye+(end-eye)*t+normal*.42,normal,machine?1:0,-1,Time+39));
    }
    private void Rubble(V ground,int slot)
    {
        debris.RemoveAll(x=>x.Slot==slot);
        Remember(new(ground+new V(0,0,.4),new V(0,0,1),2,slot,Time+30));
    }
    private void Remember(Remnant r)
    {
        if(debris.Count>=32)debris.RemoveAt(0);
        debris.Add(r);
    }
    private bool VisibleRemnant(Remnant x)=>x.Ends>Time&&(x.Slot<0||x.Slot>=Sector.Facilities||(shelterMask&(1<<x.Slot))==0);
    private Remnant[] DebrisView()
    {
        if(debris.Count==0)return Array.Empty<Remnant>();
        return debris.Where(VisibleRemnant).ToArray();
    }
}

internal static partial class WorldArt
{
    private static IEnumerable<Patch> Remains(V eye,Remnant p)
    {
        var grid=p.Base;var n=p.Normal;V u=Tangent(new(1,0,0),n),v=n.Cross(u);
        int seed=(int)Math.Abs(grid.X*3+grid.Y)%13;
        if(p.Kind<2)
        {
            foreach(var q in Pool(grid,u,v,-5891,seed,p.Kind==1?23:19,p.Kind==1,(grid-eye).Length<480))yield return q;
            if(p.Kind==1)
            {
                V q=grid+v*7+n*.2;
                yield return new(new[]{q-u*13,q+u*5+v*2,q+u*18,q+u*4-v},0x495A83,FaceId:-5891);
            }
            yield break;
        }
        var pile=new Mesh(eye,-5890);
        pile.Round(grid,grid+n*1.7,u,54,51,0x293543,.86);
        for(int i=0;i<10;i++)
        {
            double a=seed+i*2.39;
            V d=u*Math.Cos(a)+v*Math.Sin(a),side=n.Cross(d);
            V start=grid+d*(14+5*(i%7))+n*(3+i%3);
            V end=start+side*(12+i%4*6)+n*(i==1?32:i%3*4);
            pile.Part(start,end,d,6+i%4,4,i%4==0?0xB96538:i%3==0?0x596574:0x394756,.75);
            if(i%3==1)pile.Part(end,end+side*7+n*15,d,1,1,0x1C2836);
        }
        foreach(var part in pile.Sorted())yield return part;
    }
}
