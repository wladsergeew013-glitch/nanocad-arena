namespace CadDustLab;
internal static partial class WorldArt
{
    // One phase for the view model and the shoulder camera. Knuckles arrive at
    // the hit plane after 180 ms, then the actuator draws back more slowly.
    private static double Extension(double phase)
    {
        if(phase<=0||phase>=1)return 0;
        const double hit=.18/.57;
        double t=phase<hit?phase/hit:(1-phase)/(1-hit);
        return t*t*(3-2*t);
    }

    private static void Ram(Mesh m,V elbow,V wrist,V x,V up,int paint)
    {
        V shaft=wrist-elbow;
        m.Bevel(elbow,wrist-shaft*.32,x,5.97,5.09,0x29354A,1.12);
        m.Bevel(elbow+shaft*.22,wrist-shaft*.26,x,6.52,5.77,paint,1.04);
        m.Bevel(wrist-shaft*.27,wrist-shaft*.1,x,5.93,5.07,0x91ABB0,.94);
        m.Bevel(wrist-shaft*.12,wrist+shaft*.09,x,6.28,5.42,Ballast,.88);
        for(int i=-1;i<=1;i+=2)
        {
            V rail=up*4.86+x*(i*2.7);
            m.Round(elbow+shaft*.33+rail,wrist-shaft*.09+rail,x,.81,.81,ShellPlate,.97,true);
            m.Round(elbow+shaft*.32+rail,wrist-shaft*.33+rail,x,1.11,1.09,Joint,.94,true);
        }
    }

    private static V Socket(WeaponMesh plan,V mount,V barrel,V across)=>
        mount+barrel*(plan.Hip?3.5:7.33)-across.Cross(barrel)*(plan.Hip?.4:3.84);

    private static void ArmMount(Mesh mesh,WeaponMesh plan,V mount,V barrel,V across,bool detail)
    {
        V up=across.Cross(barrel);
        V anchor=mount+barrel*7.33-up*3.84;
        if(plan.Hip)
        {
            // Ring lock between forearm and motor. The shell follows the
            // bore on both arms and ends before the first rotating bearing.
            V At(double d,double z=0,double x=0)=>mount+barrel*d+up*z+across*x;
            mesh.Bevel(At(.64,-.42),At(6.7),across,5.74,5.32,Ballast,1.09);
            mesh.Bevel(At(2.92,-.28),At(5),across,6.41,5.87,ShellPlate,.97);
            mesh.Bevel(At(5),At(10.3),across,6.01,5.58,0xCC532D,.93);
            if(!plan.SideGrip)
            {
                mesh.Bevel(At(8,3.35),At(19.05,4.38),across,5.34,2.88,0xE15E2D,.84);
                mesh.Bevel(At(18.9,4.55),At(23.12,4.17),across,4.6,2.4,0xCF532D,.75);
                mesh.Bevel(At(10.85,6.7),At(18.41,7.36),across,3.17,.45,Ballast,.91);
                if(detail)
                {
                    for(int i=0;i<5;i++)
                    {
                        V fin=At(11.63+1.35*i,7.2+.122*i);
                        mesh.Bevel(fin-across*2.35,fin+across*2.35,barrel,.34,.19,0x839BB1);
                    }
                    for(int s=-1;s<=1;s+=2)
                    {
                        mesh.Bevel(At(9,4.88,s*4.29),At(19,5.94,s*3.86),across,.47,.65,ShellPlate);
                        mesh.Round(At(5.1,2.23,s*5.36),At(13.71,2.3,s*5.15),up,.84,.91,Joint);
                        mesh.Round(At(6.12,2.23,s*5.37),At(9.71,2.26,s*5.3),up,1.03,1.06,0x506178);
                    }
                    mesh.Bevel(At(19.45,6.81),At(20.32,6.61),across,2.19,.28,Ballast);
                    mesh.Bevel(At(19.54,7.12),At(20.22,6.95),across,1.72,.094,0xFFCD68);
                }
            }
            return;
        }
        mesh.Bevel(anchor-barrel*4.7,anchor+barrel*3.83,across,4.32,4.15,Ballast,.92);
        mesh.Bevel(anchor-barrel*1.14,anchor+barrel*1.23,across,4.76,4.35,Hazard,.95);
    }

    internal static ScreenPolygon[] LeftFist(double phase,ArmyPaint? color=null)
    {
        double advance=Extension(phase);
        V eye=default,x=new(1,0,0),front=new(0,1,0);
        V wrist=new(-20.2+16.58*advance,27.7+17*advance,-18.48+13.54*advance);
        V elbow=new(-33.8+9*advance,1.5+9.3*advance,-32.2+13.4*advance);
        V along=(front+x*(.17+.12*advance)+Z*(.07+.07*advance)).Unit;
        V across=along.Cross(Z).Unit;
        var mesh=new Mesh(eye,-6179,pivot:wrist){Gear=true};
        mesh.Uniform(color);
        Ram(mesh,elbow,wrist,across,across.Cross(along),0xCF532D);
        Gauntlet(mesh,wrist,across.Cross(along),across,along*(-1),0xF57C32);
        var panels=new List<ScreenPolygon>(140);
        foreach(var face in mesh.Sorted(true))
        {
            var poly=face.Points;
            if(poly.Any(p=>p.Y<2))poly=Clip(poly,p=>p.Y-2);
            if(poly.Length<3)continue;
            var points=Array.ConvertAll(poly,p=>new V(p.X*571/p.Y,p.Z*571/p.Y,0));
            ViewModels.AddPanel(panels,new(points,face.Color){Finish=face.Finish});
        }
        return panels.ToArray();
    }
}

public static partial class ViewModels
{
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<ArmyPaint.Rack,
        System.Collections.Concurrent.ConcurrentDictionary<int,Model>> Fists=new();
    private static void OffHand(List<ScreenPolygon> shapes,CombatSnapshot game)
    {
        var arm=game.Arm;
        if(!arm.Active||game.Scoped||arm.Precision)return;
        if(arm.Left is not {} id)
        {
            int k=(int)Math.Clamp(Math.Round(arm.Punch*38),0,38);
            var style=ArmyPaint.Active;
            var cache=Fists.GetOrCreateValue(style);
            if(!cache.TryGetValue(k,out var fist))
                fist=cache.GetOrAdd(k,new Model(WorldArt.LeftFist(k/38d,style.For(false)),default));
            shapes.AddRange(game.LeftHanded?fist.Left:fist.Panels);
            return;
        }
        var gun=WeaponMesh.Resolve(id);
        double age=arm.Kick>0?(1-arm.Kick)*Discharge.RecoilTime(gun):2;
        DrawGun(shapes,game with{Weapon=gun,Scoped=false,LeftHanded=!game.LeftHanded,
            Ammo=arm.Ammo,Reload=arm.Load,Recoil=arm.Kick,Modules=arm.Parts,ShotAge=age,
            Front=game.Front with{Paint=arm.Paint},Flash=age<.047,ArcMode=false,Shift=0});
    }
}
