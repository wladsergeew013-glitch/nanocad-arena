namespace CadDustLab;

internal static partial class WorldArt
{
    // At 30-60 projected pixels a visor, pack, and armour silhouette still read,
    // but grille slots, finger joints and small weapon hardware are subpixel.
    // Keep an articulated volume so other objects can pass in front or behind.
    internal static IEnumerable<Patch> DistantTroop(ActorView a,V eye,GeometryScratch arena,bool small)
    {
        bool robot=a.IsCt,heavy=a.Suit==2,blade=robot&&a.Suit==3;
        var m=new Mesh(eye,-2000-a.Id,pivot:a.Eye-Z*17,scratch:arena);
        if(!a.Hit)m.Uniform(ArmyPaint.Active.For(robot));
        int coat=a.Hit?0xFFCE94:robot?blade?0x30435F:HullTeal:Orange;
        int dark=robot?Servo:0x233349,edge=robot?HullTrim:0xDFE8DD;
        int role=a.Medic?0x39D9A6:a.Engineer?0xFFBA36:a.Class==Specialty.Pilot?0x74C9FF:coat;
        V f=new(Math.Sin(a.Heading),Math.Cos(a.Heading),0),r=new(f.Y,-f.X,0);
        double stride=a.Speed<8||a.Thrust?0:Math.Sin(a.WalkPhase*Math.Tau);
        double shift=a.Working||a.CareGoal!=null?7:2*Math.Abs(stride);
        double w=heavy?1.26:a.Suit==0?.81:1;
        V foot=a.Eye-Z*64;
        V hip=foot+Z*((robot&&heavy?38:34)-shift)-f*1.25;
        V chest=hip+Z*18+f*(shift>5?6:3.5);
        V head=chest+Z*12+f*2;
        m.Part(hip-Z*4,chest-Z*4,r,7*w,5*w,dark,1.14);
        m.Round(chest-Z*9,chest+Z*6,r,9.1*w,6.8*w,coat,1.25);
        if(!small)
        {
            m.Part(chest+f*(7*w)-Z*6,chest+f*(7*w)+Z*4,r,6*w,1.65,robot?dark:coat,1.34);
            m.Part(hip-Z*3,hip+Z*2,r,8.35*w,6*w,dark);
        }
        m.Round(head-Z*6,head+Z*6,r,robot?5.4:5.7,6,robot||heavy?dark:role,.87);
        m.Part(head+f*5-Z,head+f*5+Z*2.35,r,4.4,1.32,robot?Cold:0x151F2B);
        if(!small||a.Medic||a.Engineer)
            m.Part(head+Z*2,head+Z*6.4,r,5.51,5.15,a.Medic?edge:role,.8);
        if(!robot||!heavy)
            m.Part(hip-f*6,chest-f*(heavy?11:8)+Z*3,r,(heavy?9:6)*w,heavy?6:4,heavy?dark:role);
        for(int s=-1;s<=1;s+=2)
        {
            V side=r*s;
            double swing=stride*s;
            V thigh=hip+side*(4.6*w);
            V ankle=foot+side*(7.2*w)+f*(swing*11-s*3.5-(a.Thrust?8:0))+
                Z*(4+Math.Max(0,swing*5)+(a.Thrust?5:0));
            V knee=(thigh+ankle)*.5+f*(robot?6.2:3.5)+side*1.1;
            m.Part(thigh,knee,r,3.8*w,4.3*w,heavy?coat:dark,.88);
            m.Part(knee,ankle,r,3.72*w,3.86*w,robot||heavy?coat:dark,.81);
            if(!small||heavy)m.Part(ankle-Z*3.7,ankle+Z*2,r,3.5*w,5.55*w,dark);
            V shoulder=chest+side*(10.3*w);
            V elbow=shoulder+side*2.7-Z*12-f*(swing*2.2);
            V hand=blade?elbow+side*1.5-Z*12+f*6:
                heavy?elbow+f*12-Z*4:chest+f*(s>0?8:17)-Z*6+r*4;
            m.Part(shoulder,elbow,f,4*w,3.8*w,dark,.76);
            m.Part(elbow,hand,r,(heavy?5:3.2)*w,(heavy?5:3.2)*w,coat,.83);
            m.Round(shoulder-Z*5,shoulder+Z*5,r,5.95*w,6.52*w,role,.81);
            if(blade)
            {
                m.Part(hand,hand+f*11-Z*16,r,2.1,3.1,Cold,.06);
                m.Part(shoulder,shoulder+side*8+Z*13,f,3,4,coat,.04);
            }
            if(robot&&heavy)
            {
                V pack=chest+side*11-f*11;
                m.Part(pack-Z*12,pack+Z*11,r,4.9,6.5,coat);
                if(a.Thrust)m.Part(pack-Z*12,pack-Z*32,r,3.25,3,Cold,.04);
            }
            if(heavy&&(s>0||a.Arm.Left!=null))
                m.Part(hand-f*5,hand+f*19,r,4.1,4.2,dark,.79);
        }
        if(!blade&&!heavy&&!a.Working&&a.CareGoal==null)
        {
            V gun=chest+r*4+f*8-Z*(a.Launcher?0:4);
            m.Part(gun-f*7,gun+f*13,r,a.Launcher?3.5:2,a.Launcher?3.5:3,dark);
            m.Part(gun+f*12,gun+f*26,r,a.Launcher?3:1.2,a.Launcher?3:1.2,dark);
        }
        return m.Sorted();
    }
}
