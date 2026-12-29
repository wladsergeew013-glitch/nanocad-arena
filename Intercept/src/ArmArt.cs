namespace CadDustLab;
internal static partial class WorldArt
{
    internal static void CabinArms(List<ScreenPolygon> shapes,BaseView b,CameraPose view)
    {
        // The cockpit reuses the fitted 3D forearms and the live servo
        // animation. Project in seat space so the windshield clips the cuffs.
        V right=new(1,0,0),forward=new(0,1,0);
        var mesh=new Mesh(default,-5701);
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
        const int carbon=0x142332,steel=0x647D8D,alloy=0xB6CFDA,plate=0x3B5875,
            rim=0xFF8A35,light=0xFFE198;
        var f=Hardpoint.Direction(course+pose.Yaw,pose.Pitch);
        var y=Hardpoint.Direction(course+pose.Yaw+Math.PI*.5,0);
        var z=f.Cross(y);
        V At(double d,double w=0,double h=0)=>root+f*d+y*w+z*h;
        double pulse=pose.Pulse;
        double time=(1-pulse)*.58;
        double strike=p.Kind!=0||pulse<=0?0:time<.10?-5*time/.10:time<.21?
            -5+30*(time-.10)/.11:25*Math.Pow(1-(time-.21)/.37,2);
        double offset=p.Kind==0?strike:-pulse*(p.Kind==2?4.5:1.75);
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
            m.Part(At(wrist),At(wrist+9),y,9.6,10.4,carbon,1.09);
            m.Part(At(wrist,side*7.7),At(wrist+9,side*8.6),y,3.8,11,plate,.89);
            for(int j=0;j<4;j++)
            {
                double h=(j-1.5)*5.35;
                m.Part(At(wrist+6,side*3,h),At(wrist+14,side*1.6,h),y,7.8,2.52,alloy,.84);
                m.Part(At(wrist+12,side*1.6,h),At(wrist+15,side*1.4,h),y,7.6,2.2,steel,.8);
                m.Part(At(wrist+15,side*1.4,h),At(wrist+15.65,side*1.4,h),y,4,.68,pulse>0?0xFFFFCE:rim);
            }
            m.Part(At(wrist+2,-side*7,8),At(wrist+9,-side*9,2),y,4.2,4.8,plate,.82);
            m.Part(At(wrist+9,-side*9,2),At(wrist+12,-side*7,-2),y,3.7,4.3,rim,.8);
            if(Math.Abs(time-.21)<.067)
                for(int i=0;i<8;i++)
                {
                    var r=y*Math.Cos(i*.7854)+z*Math.Sin(i*.7854);
                    m.Part(At(wrist+14)+r*7,At(wrist+20)+r*(17+i%3*3),r.Cross(f),1.1,1.7,light,.04);
                }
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
                if(near)m.Round(At(end)+r*4.2,At(end+.3)+r*4.2,r,1.24,1.24,carbon);
            }
            m.Round(At(end-6),At(end-2),y,6.5,6.5,carbon);
            m.Round(At(end-13),At(end-11),y,6.5,6.5,rim);
        }
        else if(p.Kind==2)
        {
            m.Part(At(wrist),At(wrist+13),y,10,9,plate,.83);
            m.Part(At(wrist,0,9),At(wrist+14,0,8),y,6,2.1,alloy,.67);
            m.Round(At(wrist+11),At(end),y,5,5,steel,.8,near);
            m.Round(At(end-10),At(end),y,6,6,carbon,1.15,near);
            m.Round(At(end-9),At(end-6),y,6.4,6.4,rim,1,near);
            m.Round(At(end),At(end+.2),y,4.6,4.6,0x08121E,.92);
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
