namespace CadDustLab;
internal static partial class WorldArt
{
    // One rigid frame per joint group. Build the actual armour with a camera
    // in the group's coordinates, then place its visible faces in the scene.
    private readonly record struct BodyAxis(V Origin,V X,V Y,V Up)
    {
        internal V At(V p)=>Origin+X*p.X+Y*p.Y+Up*p.Z;
        internal V Local(V p)
        {
            V d=p-Origin;return new(d.Dot(X),d.Dot(Y),d.Dot(Up));
        }
    }

    private sealed partial class Mesh
    {
        private BodyAxis bodyFrame,component;
        private BodyAxis? visor,forearm,shin;
        private V view,ground,normal;
        private bool grounded;
        internal void FallenFrame(BodyAxis frame,V floor,V n)
        {
            view=eye;ground=floor;normal=n;grounded=true;bodyFrame=frame;Section(0);
        }
        internal void Debris(BodyAxis? head,BodyAxis? arm,BodyAxis? leg)
        {
            visor=head;forearm=arm;shin=leg;
        }
        internal void Section(int i)
        {
            if(!grounded)return;
            component=(i switch{1=>visor,2=>forearm,3=>shin,_=>null})??bodyFrame;
            eye=component.Local(view);
        }
        private void SetDown(V[] vertices)
        {
            for(int i=0;i<vertices.Length;i++)
            {
                V q=component.At(vertices[i]);
                double clearance=(q-ground).Dot(normal);
                vertices[i]=clearance<.21?q+normal*(.21-clearance):q;
            }
        }
        internal void EndBody()
        {
            grounded=false;eye=view;
        }
    }

    // Shared armour, helmets, equipment and paint. The joints relax to
    // different targets on the two sides. Firearms dropped on death are
    // already rendered by the pickup system.
    private static void RestingPose(Scene scene,ActorView actor,Mesh m,V foot,V n,V hip,V ax,V face,V spine,
        V down,V lateral,double t,double age,int pose,int sign,bool fine,bool distant)
    {
        bool robot=actor.IsCt,heavy=actor.Suit==2,light=actor.Suit==0,blade=actor.Suit==3;
        bool blast=actor.End==EndEffect.Burst,broken=blast||actor.End==EndEffect.Helmet;
        bool scorch=actor.End==EndEffect.Heat&&age>.34;
        bool aid=actor.Medic||actor.Engineer;
        double height=robot?(heavy?38:35):34;
        V x=new(1,0,0), f=new(0,1,0);
        // Keep the pack above the terrain when the wearer falls backwards.
        double rest=pose<2?(heavy?15.7:aid?11.8:9.6):(heavy?13.5:9.1);
        hip+=n*((rest-6.1)*t);
        var frame=new BodyAxis(hip,ax,face,spine);
        m.FallenFrame(frame,foot,n);
        V chest=Z*(robot?17:19)+f*(robot?4:3.1),neck=Z*24.5+f*4.4,head=Z*35.5+f*5.8;
        V floor=f*(robot?2:1.1)-Z*height;
        int paint=scorch?0x603E34:robot?(blade?0x30435F:HullTeal):Orange;
        int glow=age>.56?0x316171:blade?0x82FFFF:0x86FFE0;
        var uniform=(actor.PreviewPaint??ArmyPaint.Active).For(robot);
        m.Gear=true;
        BodyAxis Spin(V anchor,V at,double spin)
        {
            double c=Math.Cos(spin),s=Math.Sin(spin);
            V y=face*c-spine*s,z=spine*c+face*s;
            return new(at-ax*anchor.X-y*anchor.Y-z*anchor.Z,ax,y,z);
        }
        BodyAxis? helmet=null;
        if(broken)
        {
            V anchor=robot?chest+Z*17+f:heavy?chest+f*8.6+Z*11.7:head-Z*4;
            V landed=Toss(scene,foot+n*(height+anchor.Z),foot+down*44+lateral*(sign*39),age,.74,24,7.6,out var turn);
            helmet=Spin(anchor,landed,turn*(5.3+.23*(pose%4)));
        }
        m.Debris(helmet,null,null);
        if(!distant)
        {
            if(actor.Engineer)EngineerKit(m,actor,floor,f,x,fine);
            if(actor.Medic)MedicCase(m,actor,floor+Z*35,f,x,fine);
        }
        m.Uniform(scorch?null:uniform);
        if(distant)
        {
            m.Part(Z*(-1),Z*9,x,heavy?10:6,heavy?8:5,Boot);
            m.Part(Z*5,chest+Z*5,x,heavy?11:6.5,heavy?8:5.7,paint,1.56);
            m.Part(chest-f*6-Z*9,chest-f*6+Z*3,x,heavy?12:7,heavy?7:4,ShellPlate);
            int colour=actor.Medic?Porcelain:actor.Engineer?SignalYellow:actor.Class==Specialty.Pilot?0x609BC1:paint;
            m.Section(1);
            V h=robot?chest+Z*17+f:heavy?chest+f*8.6+Z*11.7:head-Z*4;
            m.Part(h-Z*6,h+Z*5,x,6.21,6.65,colour,.86);
            m.Part(h+f*6.24-Z,h+f*6.24+Z*2,x,5.13,1.22,robot?glow:0xF5A235);
            m.Section(0);
        }
        else if(robot)
        {
            m.Round(x*(-8),x*8,Z,4.8,5,Servo,.96);
            m.Round(default,Z*9,x,4.6,4.6,SpindleInk,.61);
            if(heavy)m.Bevel(Z*(-4),Z*3.4,x,5.34,6.26,paint,1.38);
            Shell(m,chest,Z,f,x,paint,glow,actor.Suit,fine,false,actor.PodMask,false,0);
            if(aid)
            {
                m.Section(1);
                V cap=chest+Z*17.64+f;
                m.Bevel(cap+f*5.36+Z*.38,cap-f*4.86+Z*5.73,x,1.37,2.01,actor.Medic?Surgical:SignalYellow,.81);
                if(actor.Engineer)Lens(m,cap+f*6.92+Z*2.15,f,Z,1.77,0xFFCE94,fine);
                m.Section(0);
            }
        }
        else if(heavy)Mantle(m,default,chest,x,f,Z,paint,fine,actor.Id);
        else DominionTorso(m,actor,default,chest,neck,head,x,f,Z,paint,light,fine);

        for(int s=-1;s<=1;s+=2)
        {
            bool raised=sign==s;
            V side=x*s;
            double bulk=heavy?1.32:light||blade?.86:1;
            double reach=heavy?17:13;
            V thigh=side*(robot?(heavy?8.21:5.86):heavy?6.1:3.8);
            V shoulder=chest+side*(robot?(light?10:heavy?18.52:13):heavy?13.5:light?10:12)+(robot?Z*2:default);
            // Settle onto the ground plane without extending the joints into
            // the floor. Use the actual transverse axis after the torso roll.
            V Rest(V joint,double wide,double along,double lift)
            {
                var outwards=lateral*(Math.Sign(lateral.Dot(ax))*s);
                var p=foot+outwards*wide+down*along+n*lift;
                return Blend(joint,frame.Local(p),t);
            }
            double legWidth=heavy?11:7;
            V knee=Rest(thigh-Z*14+f*3,legWidth+(raised?6:1),-10,bulk*(raised&&pose<2?11.5:6.3));
            V ankle=Rest(floor+side*legWidth+Z*4,legWidth+(raised?11:4),raised?-22:-26,bulk*(pose<2?4.7:7.7));
            V elbow=Rest(shoulder+side*2-Z*12,Math.Abs(shoulder.X)+reach*.75,raised?17:10,5.4*bulk);
            V wrist=Rest(shoulder+side*5-Z*21+f*7,Math.Abs(shoulder.X)+reach*(raised?1.34:1.14),
                raised?(pose==1?29:9):-1,4.1*bulk);
            BodyAxis? arm=null,leg=null;
            if(blast||actor.Fragment&&raised)
            {
                V landed=Toss(scene,foot+n*42+lateral*(s*13),foot+down*(raised?13:-9)+lateral*(s*(raised?56:42)),
                    age,raised?.81:.59,raised?27:18,5.4*bulk,out var spin);
                arm=Spin(elbow,landed,spin*(raised?8:11));
            }
            if(blast&&raised)
            {
                V landed=Toss(scene,foot+n*16+lateral*(s*6),foot-down*25+lateral*(s*40),age,.68,35,6*bulk,out var spin);
                leg=Spin(knee,landed,spin*10.36);
            }
            m.Debris(helmet,arm,leg);
            m.Section(0);
            if(distant)
            {
                m.Part(thigh,knee,x,5.2*bulk,5.3*bulk,ShellPlate);
                m.Section(3);m.Part(knee,ankle,x,4.6*bulk,4.93*bulk,robot?paint:Ballast);
                m.Section(0);m.Part(shoulder,elbow,f,5.42*bulk,5.4*bulk,paint,.72);
                m.Section(2);m.Part(elbow,wrist,f,4.3*bulk,4.6*bulk,Ballast,.81);
                continue;
            }
            if(robot)
            {
                Strut(m,thigh,knee,ankle,side,f,x,actor.Suit,paint,glow,fine,false);
                m.Section(0);ShoulderPlate(m,shoulder,f,side,x,actor.Suit,paint,glow,fine);
                if(aid)RolePlate(m,actor,shoulder,f,x,s,fine);
                MotionLink(m,shoulder,side,f,4.4*bulk,4.3*bulk,glow,fine);
                m.Bevel(shoulder,elbow,f,3.54*bulk,3.6*bulk,SpindleInk,.81);
                m.Section(2);
                V dir=(wrist-elbow).Unit;
                if(heavy)
                {
                    MotionLink(m,elbow,side,f,4.71,5.1,glow,fine);
                    var rail=dir.Cross(f).Unit;
                    FlightGun(m,elbow,dir,rail*s,rail,paint,glow,s>0,0);
                    continue;
                }
                m.Bevel(elbow,wrist,f,3.32*bulk,3.51*bulk,paint,.79);
                if(blade)m.Bevel(wrist,wrist+dir*11.52,f,2.13,4.42,glow,.08);
            }
            else if(heavy)FrameLimb(m,shoulder,elbow,wrist,thigh,knee,ankle,x,f,Z,s,paint,fine,x,f);
            else PatrolLimb(m,actor,shoulder,elbow,wrist,thigh,knee,ankle,x,f,Z,s,paint,light,fine);
            m.Section(2);
            var grip=(wrist-elbow).Unit;
            m.Bevel(wrist-grip*.8,wrist+grip*4.6*bulk,f,2.75*bulk,3.25*bulk,robot?Servo:Boot,.84);
            if(fine)
                for(int j=0;j<4;j++)
                {
                    var finger=wrist+grip*(3.46*bulk)+grip.Cross(f).Unit*((j-1.5)*1.31*bulk);
                    m.Round(finger,finger+grip*(2.63*bulk)-f*.77,f,.63*bulk,.68*bulk,Ballast,.76);
                }
        }
        m.EndBody();
    }
}