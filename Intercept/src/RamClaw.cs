namespace CadDustLab;

// A single stroke clock controls the pose of the ram, contact and recovery.
// Undriven machines use exactly the same world pose as the cockpit.
internal static class RamStroke
{
    internal const double Jab=.21,Quick=.58,Load=.39,Hit=.58,Hold=.72,Duration=1.16,Reset=10;
    internal const double Incline=-.966;
    internal const double Contact=46.15;
    internal static double Ease(double t){t=Math.Clamp(t,0,1);return t*t*(3-2*t);}
    internal static (double Pitch,double Yaw,double Travel,double Grip) Latch(double yaw,double pitch,int side,double t)
    {
        double grab=Ease(t/.102),rise=Ease((t-.061)/.348);
        double snap=Ease((t-.385)/.08),recover=Ease((t-.502)/.364);
        double angle=pitch+(.728-pitch)*rise;
        return (angle+(.16*snap)+(pitch-angle-.16*snap)*recover,
            yaw+side*(.167*rise-.28*snap)*(1-recover),
            (21-5.3*grab-5.8*rise-3.1*snap)*(1-recover),
            (1-.43*grab+.43*snap)*(1-recover));
    }
    internal static (double Pitch,double Yaw,double Travel,double Grip) Pose(ServoPose pose,int side)
    {
        if(pose.Slam>0)
        {
            double t=(1-pose.Slam)*Duration;
            double up=Ease(t/Load),down=Ease((t-Load)/(Hit-Load)),back=Ease((t-Hold)/(Duration-Hold));
            double top=pose.Pitch+(.88-pose.Pitch)*up;
            double tilt=top+(Incline-top)*down;
            return (tilt+(pose.Pitch-tilt)*back,pose.Yaw*(1-up+back)+side*.21*(up-down),
                (-4.2*up+13.8*down)*(1-back),Ease((t-.32)/.23)*(1-back));
        }
        if(pose.Seize>0)return Latch(pose.Yaw,pose.Pitch,side,(1-pose.Seize)*BreakPose.Release);
        double age=(1-pose.Pulse)*Quick;
        double draw=Ease(age/.12),punch=Ease((age-.12)/(Jab-.12)),release=Ease((age-Jab-.03)/(Quick-Jab-.03));
        return (pose.Pitch+.26*(draw-punch),pose.Yaw+side*.24*(draw-punch),
            (-5*draw+26*punch)*(1-release),punch*(1-release));
    }
}
internal static partial class WorldArt
{
    private static void RamClaw(Mesh m,V baseArm,V f,V y,V z,int side,bool near,double grip,double shock)
    {
        const int carbon=0x172333,steel=0x51677C,metal=0xC2D3D7,panel=0x456789,
                  copper=0xBB4925,orange=0xFF8A3E;
        int hot=grip>.5?0xFFEE9B:0xFF9A37;
        V P(double d)=>baseArm+f*d;
        // A central pile driver strikes between three closing fingers.
        m.Round(P(-.35),P(4.6),y,9.3,9.3,carbon,1.08,true);
        m.Round(P(1.1),P(3.55),y,10.45,10.45,copper,1,true);
        m.Round(P(4.3),P(7.7+grip*5.25),y,6.99,6.99,steel,.79,true);
        m.Round(P(6.88+grip*5.25),P(8.7+grip*5.25),y,6.21,6.21,carbon,1,true);
        m.Round(P(8.71+grip*5.25),P(9.12+grip*5.25),y,4.78,4.78,hot,.88,true);
        m.Round(P(9.12+grip*5.25),P(9.62+grip*5.25),y,3.34,3.34,grip>.62?0xFFF9E2:carbon,1,true);
        for(int i=0;i<3;i++)
        {
            double angle=Math.Tau*(i-1)/3+.12;
            V r=(y*side)*Math.Cos(angle)+z*Math.Sin(angle),axle=f.Cross(r);
            V pivot=P(1.3)+r*8.81,knuckle=P(9.4+grip*1.6)+r*(14-6.5*grip);
            V tip=P(18.9-3.1*grip)+r*(12.7-7.5*grip);
            V tooth=P(21.3-7*grip)+r*(6.6-3.8*grip);
            m.Bevel(pivot,knuckle,axle,4.55,3.48,panel,.86);
            m.Bevel(pivot+r*2.7,knuckle+r*2.19,axle,3.44,1.22,orange,.93);
            m.Round(knuckle-axle*4.32,knuckle+axle*4.32,r,3.5,3.5,carbon,1,true);
            m.Bevel(knuckle,tip,axle,3.48,2.77,steel,.76);
            m.Bevel(knuckle+r*2.47,tip+r*1.72,axle,3.26,.84,copper,.72);
            m.Bevel(tip-f*1.26,tooth,axle,2.84,2.65,metal,.43);
            if(!near)continue;
            for(int j=-1;j<=1;j+=2)
            {
                V q=axle*j;
                m.Round(knuckle+q*4.27,knuckle+q*4.85,f,2.54,2.54,metal,.83);
                m.Round(knuckle+q*4.85,knuckle+q*5.11,f,1.42,1.42,panel,1);
                m.Round(pivot+q*4.13,pivot+q*5.06,r,2.71,2.71,carbon,.81);
            }
            m.Bevel(knuckle+f*2.7-r*2.5,tip-f*.69-r*1.85,axle,1.16,.52,hot);
        }
        if(shock>0)
            for(int i=0;i<10;i++)
            {
                double a=i*Math.Tau/10;
                var r=y*Math.Cos(a)+z*Math.Sin(a);
                m.Part(P(14)+r*5,P(15+shock*3)+r*(8+shock*(4+i%3*2)),r.Cross(f),.56,.74,i%2==0?0xFFEEAE:0xFF7E36,.06);
            }
    }
}
