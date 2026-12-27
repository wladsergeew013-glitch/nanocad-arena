namespace CadDustLab;
public readonly record struct Remnant(V Base,V Normal,int Kind,int Slot,double Ends)
{
    public Purchase Structure {get;init;}=default;
    public bool East {get;init;}=false;
    public double Start {get;init;}=0;
}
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
    private void ClearRuins(int slot,V pos)
    {
        // A plant can be moved. Keep a remote pad's debris when appropriate.
        debris.RemoveAll(x=>x.Slot==slot&&(slot!=StructureSite.Plant||Across(pos,x.Base)<100));
    }
    private void Rubble(V ground,int slot,Purchase type,bool east)
    {
        ClearRuins(slot,ground);
        Remember(new(ground+new V(0,0,.4),new V(0,0,1),2,slot,Time+StructureSite.Lifetime)
            {Structure=type,Start=Time,East=east});
        WorldSound(Sound.Collapse,ground+SocketHeight,true);
    }
    private void WorkSound(V position,double before,double next,double duration,CombatSnapshot? listener=null)
    {
        if(!SoundOn||duration<=0||next<=before||next>=duration)return;
        int pulse=(int)(next*10/duration);
        if(pulse<1||pulse==(int)(before*10/duration))return;
        WorldSound(pulse is 1 or 3 or 6 or 8?Sound.Rivet:Sound.WeldArc,position,
            power:.66f,listener:listener?.PlayerEye,facing:listener?.PlayerYaw);
    }
    private void StartFacility(int slot,V at,bool east,Purchase kind)
    {
        if(slot<0)return;
        ClearRuins(slot,at);
        var ground=kind==Purchase.Tower?Strongholds.Defense(east)-new V(0,0,28):at-SocketHeight;
        Remember(new(ground,new V(0,0,1),3,slot,Time+.95){Structure=kind,Start=Time,East=east});
        WorldSound(east?Sound.OnlineEast:Sound.OnlineWest,at);
    }
    private void Remember(Remnant r)
    {
        // A firefight on snow must not evict an entire destroyed laboratory.
        if(debris.Count>=32)debris.RemoveAll(x=>x.Ends<=Time);
        int count=0,oldest=-1;
        for(int i=0;i<debris.Count;i++)
            if((debris[i].Kind<2)==(r.Kind<2)){if(oldest<0)oldest=i;count++;}
        if(count>=(r.Kind<2?32:44))debris.RemoveAt(oldest);
        debris.Add(r);
    }
    private bool VisibleRemnant(Remnant x)=>x.Ends>Time&&(x.Kind!=2||x.Slot<0||x.Slot>=Sector.Facilities||
        (shelterMask&(1<<x.Slot))==0);
    private Remnant[] DebrisView()
    {
        if(debris.Count==0)return Array.Empty<Remnant>();
        return debris.Where(VisibleRemnant).ToArray();
    }
}

internal static partial class WorldArt
{
    private static IEnumerable<Patch> Remains(V eye,Remnant p,double time,PlumeView air,bool snow)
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
        foreach(var part in RuinModel(eye,p,time-p.Start,seed,air,snow))yield return part;
    }
}
