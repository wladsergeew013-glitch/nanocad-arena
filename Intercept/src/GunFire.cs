namespace CadDustLab;

public sealed partial record CombatSnapshot
{
    public double ShotAge {get;init;}=100;
    public int ShotIndex {get;init;}
}

public sealed partial class Combat
{
    // One cadence per trigger, regardless of pellet count. Near reports
    // are spatial voices on the same mixer as footsteps on all three hosts.
    private void NearbyShot(Bot b,V contact,WeaponSpec kit)
    {
        b.FiredAt=kit.Shape=="flare"?-100:Time;
        if(!SoundOn)return;
        var sound=Armory.Report(kit,!Demolition&&b.IsCt);
        WorldSound(sound,b.Eye,emitter:b.Id);
        if(kit.Shape is "rifle" or "smg" or "sniper" or "pistol")FlyBy(b.Eye,contact);
    }

    // Base and emplacement attacks have their own damage and cadence.
    // Use the ordinary muzzle, recoil and report for the visible shot as well.
    private void StructureShot(Bot bot,V contact)
    {
        bot.RunningBlade=false;
        var kit=Kits[bot.WeaponId];
        GunLight(bot,bot.Eye,contact,kit);
    }

    private void GunLight(Bot? b,V origin,V target,WeaponSpec kit,int pellet=0,bool human=false,bool contact=true)
    {
        if(kit.Shape=="knife")return;
        bool machine=!Demolition&&(b?.IsCt??(Side<0));
        var profile=Discharge.For(kit,machine);
        var kind=kit.Shape switch{"shotgun"=>TrailKind.Scatter,"pulse"=>TrailKind.Plasma,
            "vapor"=>TrailKind.Laser,_=>TrailKind.Spark};

        KeepTrail(new(origin,target,Time,profile.Tone){Source=b?.Id??0,Gun=kit.Id,Machine=machine,Size=profile.Width,
            Kind=kind,Life=human&&Discharge.Direct(kit)?Math.Max(profile.Life,.147+.066*Math.Min(1,(target-origin).Length/3960)):profile.Life,
            Secondary=pellet>0,Human=human,Miss=!contact,Bearing=b?.Heading??lastYaw});
        if(b!=null&&pellet==0)NearbyShot(b,target,kit);
    }
}

internal static partial class WorldArt
{
    // Visual origin only. Hit detection always keeps the original unshifted
    // segment. The first-person tip is projected by the actual animated rig.
    private static V GunTip(Trail t,CombatSnapshot g,V eye,V right,V up,WeaponSpec kit)
    {
        if(t.Source==g.Viewer&&!g.ShoulderView&&!g.Dead&&!g.Hidden&&g.Weapon.Id==kit.Id)
        {
            var f=up.Cross(right);
            double distance=(t.End-eye).Dot(f);
            if(distance<6)return t.End;
            var p=g.Scoped&&kit.Shape=="sniper"?new V(0,-170,0):ViewModels.Muzzle(g);
            if(g.Scoped&&Math.Abs(p.X)+Math.Abs(p.Y)<55)p=new V(p.X,-112,0);
            double focal=g.Scoped?720/Math.Tan(g.Fov*Math.PI/360):720;
            return eye+(f+(right*p.X+up*p.Y)*(1/focal))*Math.Min(32,distance*.68);
        }
        var plan=WeaponMesh.Get(kit,0,t.Machine);
        V along=new(Math.Sin(t.Bearing),Math.Cos(t.Bearing),0);
        V side=along.Cross(Z);
        var shift=t.Machine?new V(10,6,-14):plan.Hip?
            new V(plan.SideGrip?8.7:11.2,4.4,plan.SideGrip?-26:-35):new V(2,0,-12);
        var anchor=plan.Mouth+shift;
        if(t.Source==g.Viewer&&g.Weapon.Id==kit.Id)anchor+=new V(0,Mounts.Extension(g.Modules),0);
        var offset=side*anchor.X+along*anchor.Y+Z*anchor.Z;
        return t.Start+offset*Math.Min(1,(t.End-t.Start).Length/Math.Max(1,offset.Length+1));
    }

    private static IEnumerable<Patch> GunTrail(Trail t,CombatSnapshot g,V eye,V right,V up,double focal,double u)
    {
        if(u>=1||!Combat.Kits.TryGetValue(t.Gun!,out var kit))return Array.Empty<Patch>();
        V p=GunTip(t,g,eye,right,up,kit),d=t.End-p;
        double length=d.Length;
        if(length<.1)return Array.Empty<Patch>();
        var shot=Discharge.For(kit,t.Machine);
        var shape=shot.Path;
        bool local=t.Source==g.Viewer&&!g.ShoulderView&&!g.Dead;
        if(local&&shape is ShotShape.Round or ShotShape.Quiet or ShotShape.Chain or ShotShape.Needle or ShotShape.Buck)
            return VisibleRound(t,p,eye,right,up,focal,u,true);
        bool near=local||(p-eye).Length<810;
        var mesh=new Mesh(eye,-6500-t.Source);
        V n=d.Cross(eye-p).Unit;
        if(n.Length<.25)n=right;
        V cross=d.Unit.Cross(n);
        double seed=t.Time*37+t.Source*1.35;
        double alpha=1-u*u;
        double width=t.Size*(near?1:1.55)*(.42+.58*alpha);
        int color=t.Color;
        if(!t.Secondary&&!local&&u<.55)
        {
            double flash=shot.Flash*.103*(1-u/.56);
            mesh.Haze(p,right,up,flash*1.9,color,111*(1-u),seed);
            mesh.Haze(p,right,up,flash*.74,0xFFFAEA,248*(1-u),seed+1);
            mesh.Streak(p+d.Unit*(flash*2.35),p,flash*.57,color);
        }
        // Project both ends of a local tracer to a bounded angular width.
        // A 3-unit beam should not cover half the screen at 32 units away.
        V forward=up.Cross(right);
        double behind=(p-eye).Dot(forward),far=(t.End-eye).Dot(forward);
        double scale=g.Scoped?Math.Tan(g.Fov*Math.PI/360):1;
        double WidthAt(V point)=>local?Math.Max(1,(point-eye).Dot(forward))*scale/370:1;
        V At(double k)=>p+d*(local?k*behind/Math.Max(1,far*(1-k)+k*behind):k);
        void Ray(V from,V to,V side,double radius,int tone,double opacity,double tip=1)
        {
            var r=side*(radius*WidthAt(from));
            var end=side*(radius*tip*WidthAt(to));
            mesh.Ribbon(from-r,from+r,to+end,to-end,tone,opacity*alpha);
        }
        switch(shape)
        {
            case ShotShape.Arc:
            case ShotShape.Fork:
            {
                bool split=shape==ShotShape.Fork;
                int count=near?9:4;
                V prev=p,extra=p;
                for(int j=1;j<=count;j++)
                {
                    double a=(double)j/count;
                    V b=At(a);
                    double swing=Math.Min(7.5,length*.025)*Math.Sin(Math.PI*a)*WidthAt(b);
                    double wave=split?1:Math.Sin(seed*2+j*9.67+Math.Floor(u*5)*3);
                    V q=b+n*(wave*swing)+cross*(.42*swing*Math.Cos(seed+j*1.8));
                    Ray(prev,q,n,width*2.86,color,78);
                    Ray(prev,q,n,width,color,255);
                    if(near)Ray(prev,q,n,width*.34,0xF5FFFF,250);
                    if(split)
                    {
                        V next=b-(q-b);
                        Ray(extra,next,n,width*1.27,color,238);
                        extra=next;
                    }
                    prev=q;
                }
                break;
            }
            case ShotShape.Ring:
            case ShotShape.Beam:
            case ShotShape.Lance:
            {
                bool hot=shape==ShotShape.Lance;
                if(local&&!t.Secondary)Ray(p,t.End,n,width*2.35,t.Machine?0x043661:0x43205B,190);
                Ray(p,t.End,n,width*3.4,color,hot?93:54);
                Ray(p,t.End,n,width*1.4,color,234);
                Ray(p,t.End,n,width*.45,0xECFFFF,255);
                if(shape==ShotShape.Ring||hot&&near)
                {
                    double k=Math.Min(.99,u*1.3+.06);
                    V c=At(k);
                    double radius=width*(shape==ShotShape.Ring?5.7:2.48)*Math.Min(1,length*.012)*WidthAt(c);
                    V prev=c+n*radius;
                    for(int i=1;i<=10;i++)
                    {
                        double a=i*(Math.Tau/10);
                        V next=c+(n*Math.Cos(a)+cross*Math.Sin(a))*radius;
                        Ray(prev,next,(prev+next-c*2).Unit,width*.58,color,211);
                        prev=next;
                    }
                }
                break;
            }
            default:
            {
                bool needle=shape==ShotShape.Needle;
                double travel=Math.Min(1,u*1.25+(local?.48:.14));
                double l=Math.Min(needle?115:178,length*(needle?.276:.384));
                V head=At(travel),tail=At(Math.Max(0,travel-(local?.52:l/length)));
                Ray(tail,head,n,width*(needle?2:1.22),color,shape==ShotShape.Quiet?152:246,.35);
                if(near&&!t.Secondary)
                    Ray(tail+(head-tail)*.37,head,n,width*.51,0xFFFFEE,237);
                break;
            }
        }
        return mesh.Sorted();
    }
    private sealed partial class Mesh
    {
        internal void Ribbon(V a,V b,V c,V d,int color,double opacity)
        {
            if(opacity<2)return;
            Quad(a,b,c,d,color);
            // Keep a solid core (including the quiet tracer) in the RGB-only CAD
            // vector batch. Glow and the fading tail still blend in raster views.
            surfaces[^1].Opacity=opacity>=144?byte.MaxValue:(byte)opacity;
        }
    }
}
