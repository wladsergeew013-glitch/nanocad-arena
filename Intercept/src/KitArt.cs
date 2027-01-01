namespace CadDustLab;
internal static class KitArt
{
    internal static int Color(WeaponSpec model,int paint)=>paint switch{1=>0xFF764E,2=>0x46E2C3,3=>0xB89CFF,_=>model.Color};
    internal static int Enamel(WeaponSpec model)=>model.Color!=Combat.Kits[model.Id].Color?model.Color:
        model.MenuSlot switch{1=>0xEC6B3B,2=>0x359D9B,3=>0xB4C4CF,_=>0xCC653E};
    internal static int Signal(WeaponSpec model)=>model.MenuSlot switch
        {1=>0xFFE9A1,2=>0x97FFDE,3=>0xFFB63D,_=>0x50F5FF};
    // Side cards are projected once from the same rotating gallery model.
    // The small cache stores local vertices only, never screen-space cursors.
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<(string,int,bool),ScreenPolygon[]> Cards=new();
    private static ScreenPolygon[] Profile((string Key,int Paint,bool East) id)=>Profile(id,Module.None);
    private static ScreenPolygon[] Profile((string Key,int Paint,bool East) id,Module parts)
    {
        var spec=WeaponMesh.Resolve(id.Key);
        V sight=new V(-1,-.28,.22).Unit;
        if(spec.Id=="knife"&&id.East)sight=new V(-.41,-1,.05).Unit;
        var mesh=WorldArt.DisplayWeapon(spec,sight*218,0,id.East,id.Paint,parts);
        return Profile(mesh,sight,spec.Category==1?148:193,68);
    }
    internal static ScreenPolygon[] Profile(IEnumerable<Patch> mesh,V sight,double width,double height)
    {
        V across=sight.Cross(new(0,0,1)).Unit;
        V up=across.Cross(sight);
        V Project(V p)=>new(across.Dot(p),up.Dot(p),0);
        var items=mesh.Select(q=>new ScreenPolygon(Array.ConvertAll(q.Points,Project),q.Color){Finish=q.Finish}).ToArray();
        var verts=items.SelectMany(q=>q.Points).ToArray();
        double l=verts.Min(p=>p.X),r=verts.Max(p=>p.X),b=verts.Min(p=>p.Y),t=verts.Max(p=>p.Y);
        var center=new V((l+r)*.5,(t+b)*.5,0);
        double k=Math.Min(width/(r-l),height/(t-b));
        foreach(var q in items)
            for(int j=0;j<q.Points.Length;j++)q.Points[j]=(q.Points[j]-center)*k;
        return items;
    }
    // Bound the cache to one fitted profile per base model and faction.
    [ThreadStatic] private static Dictionary<(string,bool),(int Paint,Module Mods,ScreenPolygon[] Art)>? fitted;
    internal static void Model(List<ScreenPolygon> list,WeaponSpec w,double x,double y,double k,int paint=0,bool east=false,Module parts=Module.None)
    {
        parts&=Mounts.Visible;
        var id=(w.Id,Math.Clamp(paint,0,3),east);
        if(parts==Module.None){Place(list,Cards.GetOrAdd(id,Profile),x,y,k);return;}
        fitted??=new();
        var key=(w.Id,east);
        if(!fitted.TryGetValue(key,out var entry)||entry.Paint!=paint||entry.Mods!=parts)
            fitted[key]=entry=(paint,parts,Profile(id,parts));
        Place(list,entry.Art,x,y,k);
    }
    internal static void Place(List<ScreenPolygon> list,ScreenPolygon[] art,double x,double y,double k)
    {
        var p=new V(x,y,0);
        foreach(var q in art)
        {
            V[] row=new V[q.Points.Length];
            for(int i=0;i<row.Length;i++)row[i]=p+q.Points[i]*k;
            list.Add(q with{Points=row});
        }
    }
    internal static void Symbol(List<ScreenPolygon> list,int n,double x,double y,int c)
    {
        void R(int a,int b,int w,int h)=>PortHud.Box(list,x+a,y+b,w,h,c);
        void Ring(int k)
        {
            for(int i=0;i<12;i++)
            {
                V P(int j,int r)=>new(x+r*Math.Cos(j*Math.PI/6),y+r*Math.Sin(j*Math.PI/6),0);
                list.Add(new(new[]{P(i,k-4),P(i,k),P(i+1,k),P(i+1,k-4)},c));
            }
        }
        switch(n)
        {
            case 0:Ring(18);R(-2,-22,4,12);R(-2,10,4,12);R(-22,-2,12,4);R(10,-2,12,4);break;
            case 1:for(int i=0;i<3;i++)for(int j=-3;j<=3;j++)R(-19+i*12+Math.Abs(j)*3,j*5,6,5);break;
            case 2:Ring(19);R(-3,-10,6,20);R(-10,-3,20,6);R(-12,-12,24,4);break;
            case 3:R(-6,-19,12,38);R(-19,-6,38,12);break;
            case 4:Ring(18);R(-21,-7,11,6);R(10,4,11,6);R(-4,-5,8,10);break;
            case 5:Ring(21);Ring(11);R(-2,-3,4,6);break;
            case 8:R(-19,1,38,17);R(-15,-8,30,9);R(-9,-16,18,8);R(-4,-20,8,5);break;
            case 9:R(-22,-13,44,25);R(-11,13,5,6);R(6,13,5,6);R(-11,18,22,4);break;
            default:for(int i=0;i<(n==6?4:2);i++){R(-14+9*i,-15,6,27);R(-13+9*i,13,4,5);}break;
        }
    }
}
