namespace CadDustLab;
internal static partial class WorldArt
{
    internal static void CabinArms(List<ScreenPolygon> shapes,BaseView b,CameraPose view)
    {
        // The cockpit reuses the fitted 3D forearms and the live servo
        // animation. Project in seat space so the windshield clips the cuffs.
        V right=new(1,0,0),forward=new(0,1,0);
        var mesh=new Mesh(default,-5701);
        mesh.Uniform(ArmyPaint.Active.For(false));
        for(int i=1;i<=2;i++)
        {
            var pose=b.Pods.At(i);
            int sign=i==1?1:-1;
            double yaw=Math.IEEERemainder(b.Course+pose.Yaw+view.Yaw-Math.PI/2,Math.Tau);
            double pitch=pose.Pitch-view.Pitch;
            if(Math.Abs(yaw)>1.1)continue;
            var at=new V(-sign*33-19*yaw,13,-16+Math.Clamp(pitch,-.3,.22)*12);
            BastionArm(mesh,at,Math.PI/2,sign,b.Fitted.At(i),pose with{
                Yaw=yaw*.48-sign*.135,Pitch=Math.Clamp(pitch*.38,-.31,.23)},true);
        }
        foreach(var face in mesh.Sorted())
        {
            var poly=Scene.ProjectPoints(face.Points,default,right,Z,forward);
            if(poly.Length>=3)shapes.Add(new(poly,face.Color));
        }
    }

    // Geometry starts at the same trunnion that AimArm uses. Local +Y
    // faces the left shoulder. An upgrade adds a visible rib at the cuff.
    private static void BastionArm(Mesh m,V root,double course,int side,Part p,ServoPose pose,bool near)
    {
        const int carbon=0x172333,steel=0x51677C,alloy=0xC2D3D7,plate=0x456789,
            rim=0xFF8A3E,light=0xFFE198;
        var ram=RamStroke.Pose(pose,side);
        var f=Hardpoint.Direction(course+(p.Kind==0?ram.Yaw:pose.Yaw),p.Kind==0?ram.Pitch:pose.Pitch);
        var y=Hardpoint.Direction(course+(p.Kind==0?ram.Yaw:pose.Yaw)+Math.PI*.5,0);
        var z=f.Cross(y);
        V At(double d,double w=0,double h=0)=>root+f*d+y*w+z*h;
        double pulse=pose.Pulse;
        double time=pose.Slam>0?(1-pose.Slam)*RamStroke.Duration-RamStroke.Hit:(1-pulse)*RamStroke.Quick-RamStroke.Jab;
        double offset=p.Kind==0?ram.Travel:-pulse*(p.Kind==2?4.5:1.75);
        double wrist=18+offset;
        m.Round(root,At(wrist),y,6.6,6.6,carbon,.91,near);
        m.Round(At(2),At(11),y,8.9,8.9,plate,.91,near);
        if(near)
        {
            for(int i=-1;i<=1;i+=2)
            {
                m.Round(At(4,i*6,3),At(wrist+1,i*6,3),y,1.5,1.5,alloy);
                m.Round(At(5,i*6,3),At(11,i*6,3),y,2,2,steel);
            }
        }
        m.Round(At(wrist-5),At(wrist+1),y,8,8,steel,1.17,near);
        for(int i=0;i<p.Grade;i++)m.Round(At(wrist-2-i*2.35),At(wrist-.8-i*2.35),y,9.25,9.25,rim);
        if(p.Kind==0)
        {
            RamClaw(m,At(wrist),f,y,z,side,near,ram.Grip,time>=0?Math.Max(0,1-time/.116):0);
            return;
        }
        double end=Rig.ArmSpan(p.Kind)+offset;
        if(p.Kind==1)
        {
            m.Round(At(wrist),At(wrist+10),y,8.5,8.5,carbon,.85,near);
            m.Round(At(wrist+1,side*6),At(wrist+10,side*6),z,6.6,7.1,steel);
            m.Round(At(wrist+2,side*6),At(wrist+4,side*6),z,6.86,7.3,rim);
            int barrels=near?6:3;
            for(int j=0;j<barrels;j++)
            {
                double a=Math.Tau*j/barrels+pulse*1.047;
                var r=y*Math.Cos(a)+z*Math.Sin(a);
                m.Round(At(wrist+9)+r*4.2,At(end)+r*4.2,r,1.73,1.73,steel);
                if(near){
                    m.Round(At(end)+r*4.2,At(end+.44)+r*4.2,r,1.73,1.73,alloy);
                    m.Round(At(end+.44)+r*4.2,At(end+.52)+r*4.2,r,1.24,1.24,carbon);
                }
            }
            m.Round(At(end-6),At(end-2),y,6.5,6.5,carbon);
            m.Round(At(end-13),At(end-11),y,6.5,6.5,rim);
            if(near)
            {
                m.Round(At(wrist+6,side*9),At(wrist+6,side*14),f,5.1,5.1,carbon,.88,true);
                m.Round(At(wrist+6,side*14),At(wrist+6,side*14.9),f,3.65,3.65,steel,1,true);
                m.Round(At(wrist+6,side*14.9),At(wrist+6,side*15.3),f,2.11,2.11,carbon);
                for(int j=0;j<10;j++)
                {
                    double a=Math.PI*j/9;
                    var c=At(wrist-3-Math.Cos(a)*9,side*6.7,-6-Math.Sin(a)*7);
                    var t=f*Math.Sin(a)-z*Math.Cos(a);
                    m.Part(c-t*1.32,c+t*1.32,y,2.45,1.24,j%2==0?steel:carbon);
                }
            }
        }
        else if(p.Kind==2)
        {
            m.Bevel(At(wrist),At(wrist+13),y,10,9,plate,.83);
            if(near)
            {
                m.Bevel(At(wrist+1,side*9.3),At(wrist+11,side*8.54),y,1.32,6.5,0xE15E2D,.82);
                for(int j=0;j<3;j++)
                    m.Part(At(wrist+4+j*2.31,side*(10.3-j*.17),-2.5),At(wrist+5+j*2.31,side*(10.3-j*.17),2.5),y,.69,.58,carbon);
                m.Round(At(wrist+13),At(wrist+15),y,7.2,7.2,carbon,.89,true);
                m.Round(At(end-.6),At(end+.26),y,7.1,7.1,steel,.89,true);
            }
            m.Part(At(wrist,0,9),At(wrist+14,0,8),y,6,2.1,alloy,.67);
            m.Round(At(wrist+11),At(end),y,5,5,steel,.8,near);
            m.Round(At(end-10),At(end),y,6,6,carbon,1.15,near);
            m.Round(At(end-9),At(end-6),y,6.84,6.84,rim,1,near);
            m.Round(At(end+.26),At(end+.5),y,4.85,4.85,0x08121E,.97);
        }
        else
        {
            m.Part(At(wrist),At(end-1),y,10.4,10.3,plate,.96);
            m.Part(At(end-6),At(end-5),y,10.5,10.5,rim);
            for(int j=-1;j<=1;j+=2)for(int h=-1;h<=1;h+=2)
            {
                m.Round(At(end-1,j*4.65,h*4.65),At(end,j*4.65,h*4.65),y,4.5,4.5,carbon);
                m.Round(At(end,j*4.65,h*4.65),At(end+2,j*4.65,h*4.65),y,2.9,2.9,0x79F7FF,.15);
            }
        }
        if(pulse>.16)
        {
            double length=(p.Kind==2?28:16)*pulse;
            m.Round(At(end),At(end+length),y,6*pulse,6*pulse,p.Kind==3?0x52FFFF:rim,.06);
            m.Round(At(end+2),At(end+length*.64),y,7*pulse,7*pulse,light,.06);
        }
    }
}
