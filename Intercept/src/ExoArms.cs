namespace CadDustLab;
internal static partial class WorldArt
{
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

    private static V Socket(WeaponMesh plan,V mount,V barrel,V across,int hand=1)=>
        plan.Hip?Yoke.Hold(mount,barrel,across,hand).Wrist:
        plan.Collective?mount+barrel*7.33-across.Cross(barrel)*3.84:
        TriggerGrip(mount,barrel,across,hand).Wrist;

    private static GripFrame TriggerGrip(V mount,V barrel,V across,int hand)
    {
        V up=across.Cross(barrel);
        // Keep the index at the trigger. Knuckles wrap forward, thumb inboard.
        return new(mount+barrel*11.37-up*6.8+across*(hand*.83),
            (up+barrel*.16).Unit,(barrel-up*.16).Unit,across*hand);
    }

    private static void ArmMount(Mesh mesh,WeaponMesh plan,V mount,V barrel,V across,bool detail,int hand=1)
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
            PowerGrip(mesh,Yoke.Hold(mount,barrel,across,hand),detail);
            return;
        }
        if(!plan.Collective)
        {
            var palm=TriggerGrip(mount,barrel,across,hand);
            mesh.Bevel(palm.At(4.14,.42,0),palm.At(-3.52,-.13,0),across,1.52,1.37,Joint,.83);
            mesh.Bevel(palm.At(-3.31,-.13,0),palm.At(-4.4,-.14,0),across,1.73,1.47,AlloyEdge,.96);
            mesh.Bevel(palm.Wrist-barrel*3,palm.Wrist+barrel*.25,across,4.82,4.18,Joint,.97);
            mesh.Bevel(palm.Wrist-barrel*1.67,palm.Wrist-barrel*.22,across,4.87,4.31,Orange,.95);
            Fist(mesh,palm,detail);
            if(detail)
            {
                mesh.Bevel(palm.At(-2.87,-1.29,4.52),palm.At(2.26,-1.18,4.57),barrel,1.76,.56,Bone,.87);
                mesh.Bevel(palm.At(-1.48,-1.25,5.08),palm.At(-.59,-1.24,5.08),barrel,1.5,.19,Orange);
            }
            return;
        }
        mesh.Bevel(anchor-barrel*4.7,anchor+barrel*3.83,across,4.32,4.15,Ballast,.92);
        mesh.Bevel(anchor-barrel*1.14,anchor+barrel*1.23,across,4.76,4.35,Hazard,.95);
    }

    internal static ScreenPolygon[] LeftFist(double phase,ArmyPaint? color=null)
    {
        var arm=new DriveFist(phase);
        double advance=arm.Extend,wind=arm.Coil,pass=arm.Through;
        V eye=default,x=new(1,0,0),front=new(0,1,0);
        V wrist=new(-20.2-4.9*wind+16*advance+6.34*pass,27.7-5.8*wind+17*advance-7.5*pass,-18.48+11.6*advance+5.9*wind+3.16*pass);
        V elbow=new(-33.8-7*wind+18.7*advance+4*pass,1.5+14.3*advance,-32.2+14.7*advance+14.6*wind+5*pass);
        V along=(front+x*(.17+.23*advance+.31*pass)+Z*(.07+.14*advance+.24*wind)).Unit;
        V across=along.Cross(Z).Unit;
        var mesh=new Mesh(eye,-6179,pivot:wrist){Gear=true};
        mesh.Uniform(color);
        Ram(mesh,elbow,wrist,across,across.Cross(along),0xCF532D);
        Gauntlet(mesh,wrist,across.Cross(along),across,along*(-1),0xF57C32);
        LiveKnuckles(mesh,wrist,across.Cross(along),across,along*(-1),arm.Charge);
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
            int k=(int)Math.Clamp(Math.Round(arm.Punch*64),0,64);
            var style=ArmyPaint.Active;
            var cache=Fists.GetOrCreateValue(style);
            if(!cache.TryGetValue(k,out var fist))
                fist=cache.GetOrAdd(k,new Model(WorldArt.LeftFist(k/64d,style.For(false)),default));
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
