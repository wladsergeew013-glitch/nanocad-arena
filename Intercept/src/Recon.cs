namespace CadDustLab;
public readonly record struct Recon(V Center,double Radius)
{
    internal bool Covers(V v)
    {
        double a=v.X-Center.X,b=v.Y-Center.Y;
        return a*a+b*b<=Radius*Radius;
    }
    // Merge horizontal intervals of allied sight. Draw only the gaps, not a grid per pixel.
    internal static void Shade(List<ScreenPolygon> shapes,Recon[] sight,Func<V,V> project,int rows,TacticalView? view=null,Harbor? coast=null)
    {
        var spans=new (double l,double r)[sight.Length];
        double step=TacticalView.Height/rows;
        var mask=coast?.Fog(rows);
        int first=0,last=rows;
        if(view is {} window)
        {
            double half=TacticalView.Height/(2*window.Zoom);
            first=Math.Max(0,(int)((window.Center.Y-half-TacticalView.South)/step)-1);
            last=Math.Min(rows,(int)((window.Center.Y+half-TacticalView.South)/step)+2);
        }
        for(int i=first;i<last;i++)
        {
            double y=TacticalView.South+i*step;
            int n=0;
            foreach(var s in sight)
            {
                double d=y+step*.5-s.Center.Y,w=s.Radius*s.Radius-d*d;
                if(w<=0)continue;
                double r=Math.Sqrt(w);
                spans[n++]=(s.Center.X-r,s.Center.X+r);
            }
            Array.Sort(spans,0,n);
            void ShadeRun(double left,double right,int color)
            {
                V a=project(new(left,y,0)),b=project(new(right,y+step,0));
                if(view!=null&&(a.X>TacticalView.Right||b.X<TacticalView.Left))return;
                PortHud.Box(shapes,a.X,a.Y,b.X-a.X,b.Y-a.Y+.4,color);
            }
            void Gap(double left,double right)
            {
                if(left>=right)return;
                if(mask==null){ShadeRun(left,right,0x0F1D2B);return;}
                foreach(var run in mask[i])
                {
                    if(run.L>=right)break;
                    if(run.R>left)ShadeRun(Math.Max(left,run.L),Math.Min(right,run.R),run.Color);
                }
            }
            double x=TacticalView.West;
            for(int j=0;j<n;j++)
            {
                Gap(x,Math.Min(TacticalView.East,spans[j].l));
                x=Math.Max(x,spans[j].r);
            }
            Gap(x,TacticalView.East);
        }
    }
}
public sealed partial record CombatSnapshot
{
    public Recon[] Sight {get;init;}=Array.Empty<Recon>();
    internal bool Seen(V point)
    {
        foreach(var zone in Sight)if(zone.Covers(point))return true;
        return Bomb.Enabled;
    }
}
public sealed partial class Combat
{
    private IEnumerable<Recon> Scouts(bool east,bool radar=true)
    {
        if(radar&&Radar(east).Scanning)
        {
            yield return new(TacticalView.WorldMid,TacticalView.Width);
            yield break;
        }
        yield return new(Strongholds.Position(east),640);
        yield return new(Strongholds.Core(east),330);
        yield return new(Strongholds.Approach(east),330);
        yield return new(Strongholds.Rear(east),500);
        if(!Dead&&(Side<0)==east)yield return new(lastEye,545);
        foreach(var b in Bots)if(b.Alive&&b.IsCt==east)yield return new(b.Eye,545);
        foreach(var s in sectors)if(s.Owner==(east?-1:1))yield return new(s.Center,s.Hull>0?485:330);
        var team=BaseFor(east);
        foreach(var v in team.Vehicles)
            if(v.Unit!=0&&v.AirUntil<=Time&&(v.Autonomous||v.Driver!=null||v==home&&Driving))yield return new(v.Position,540);
        if(east&&factory is {} plant)yield return new(plant,350);
        if(!east)foreach(var post in posts)if(post.Hull>0)yield return new(post.Position,375);
    }
    private bool Intel(V point,bool east=false,bool radar=true)
    {
        foreach(var area in Scouts(east,radar))if(area.Covers(point))return true;
        return false;
    }
    private bool LandingPoint(V mark,bool vehicle,out V spot)
    {
        spot=default;
        if(!Intel(mark,radar:false)||BlockedLanding(mark)||!CommandScreen.OnMap(CommandScreen.MapPoint(mark)))return false;
        var point=scene.Navigation.Nearest(mark).Closest(mark);
        if(Math.Abs(point.X-mark.X)>18||Math.Abs(point.Y-mark.Y)>18||
            !scene.CanOccupy(point)||!scene.TryWalk(point,new V(),out spot,32)||!scene.OpenColumn(spot)||
            (spot-Strongholds.Position(true)).Length<420||Strongholds.Reserved(spot,vehicle?90:CapsuleHull.Body)||
            BlockedLanding(spot)||!Intel(spot,radar:false))return false;
        if(vehicle)
        {
            for(int i=0;i<8;i++)
            {
                var off=new V(Math.Cos(i*Math.PI/4)*51,Math.Sin(i*Math.PI/4)*51,0);
                if(!scene.TryWalk(spot,off,out _,32)||scene.Trace(spot,spot+off)<.999)return false;
            }
        }
        return true;
    }
}
