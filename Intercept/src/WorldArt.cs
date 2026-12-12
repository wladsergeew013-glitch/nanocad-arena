namespace CadDustLab;

internal static class WorldArt
{
    private static readonly V Z=new(0,0,1);
    // Closed tapered prisms with camera-facing surfaces only. The BSP still
    // splits these facets where an object crosses an occluding world plane.
    private sealed class Mesh
    {
        private readonly V eye;
        private readonly int id;
        private readonly List<Patch> surfaces=new(88);
        public Mesh(V eye,int id){this.eye=eye;this.id=id;}
        public IEnumerable<Patch> Sorted()
        {
            surfaces.Sort((a,b)=>(b.Center-eye).Dot(b.Center-eye).CompareTo((a.Center-eye).Dot(a.Center-eye)));
            return surfaces;
        }
        public void Part(V a,V b,V across,double width,double depth,int color,double tip=1)
        {
            V axis=(b-a).Unit;
            V y=axis.Cross(across).Unit;
            if(y.Length<.1)y=axis.Cross(Z).Unit;
            V x=y.Cross(axis).Unit;
            void Face(V normal,V i,V j,V k,V l)
            {
                if(normal.Dot(eye-i)<=0)return;
                double light=.81+.24*normal.Z-.12*normal.Y-.075*normal.X;
                int Shade(int v)=>Math.Clamp((int)((v&255)*light),0,255);
                surfaces.Add(new(new[]{i,j,k,l},Shade(color>>16)<<16|Shade(color>>8)<<8|Shade(color),FaceId:id));
            }
            V u=x*width,v=y*depth,m=u*tip,n=v*tip;
            Face(axis,b-m-n,b+m-n,b+m+n,b-m+n);
            Face(axis*(-1),a-u-v,a-u+v,a+u+v,a+u-v);
            Face(x,a+u-v,a+u+v,b+m+n,b+m-n);
            Face(x*(-1),a-u+v,a-u-v,b-m-n,b-m+n);
            Face(y,a+u+v,a-u+v,b-m+n,b+m+n);
            Face(y*(-1),a-u-v,a+u-v,b+m-n,b-m-n);
        }
    }

    public static IEnumerable<Patch> Soldier(ActorView actor,V eye,int? outline)
    {
        var mesh=new Mesh(eye,-2000-actor.Id);
        double h=actor.Heading;
        V f=new(Math.Sin(h),Math.Cos(h),0),r=new(f.Y,-f.X,0);
        V foot=actor.Eye-Z*64;
        double t=actor.Fall,t2=t*t*(3-2*t);
        int sign=actor.Id%2==0?1:-1;
        V down=(f*(actor.Id%3==0?-1:1)+r*(sign*.48)).Unit;
        V side=new(down.Y,-down.X,0);
        double phase=actor.WalkPhase*Math.Tau;
        double stride=actor.Speed<8?0:Math.Sin(phase);
        V Pose(V start,V end)=>foot+start*(1-t2)+end*t2-Z*(5*Math.Sin(t*Math.PI));
        bool mutant=actor.IsCt,detail=(eye-foot).Length<330;
        int shell=actor.Hit?0xFFCE94:mutant?0x149D99:0xC95A3C;
        int glow=mutant?0x86FFE0:0xFFAC64,cloth=mutant?0x374C61:0x425976,matte=0x1D2838;
        double bob=Math.Abs(stride)*2;
        V hip=Pose(Z*(33-bob),Z*7);
        V chest=Pose(Z*(53-bob)+f*(mutant?6:2),down*18+Z*8);
        V neck=Pose(Z*(58-bob)+f*(mutant?8:3),down*23+Z*8);
        V head=Pose(Z*(69-bob)+f*(mutant?10:4),down*35+Z*7+side*sign*3);
        V ax=(r*(1-t2)+side*t2).Unit;
        mesh.Part(hip,chest,ax,8,6,cloth,mutant?1.63:1.32);
        mesh.Part(hip+(chest-hip)*.28,chest,ax,9,7.3,shell,1.21);
        mesh.Part(hip,hip+(chest-hip)*.18,ax,9,7,matte);
        mesh.Part(chest,neck,ax,6,5,matte);
        mesh.Part(neck,head,ax,5.4,6,mutant?0x69948A:matte,1.14);
        V face=f*(1-t2)+Z*t2;
        mesh.Part(neck+face*6.2+(head-neck)*.39,neck+face*6.2+(head-neck)*.66,ax,5.45,1.05,glow);
        if(!mutant)mesh.Part(neck+(head-neck)*.73,head+Z*(1-t),ax,7,7.5,0x69798A,.85);
        if(detail)
        {
            mesh.Part(hip-face*7+(chest-hip)*.35,chest-face*7,ax,6.8,3,matte);
            mesh.Part(hip+face*7+(chest-hip)*.53,chest+face*7,ax,6.25,1.5,matte);
            mesh.Part(chest+face*8-Z*2,chest+face*8-Z*.6,ax,4,1,glow);
        }
        for(int s=-1;s<=1;s+=2)
        {
            double lift=Math.Max(0,s*Math.Cos(phase))*Math.Min(1,actor.Speed/85)*6;
            V knee=Pose(r*s*5+Z*(18+lift)+f*(4+stride*7*s),down*(-13)+side*s*(9+sign*s*4)+Z*(s==sign?12:5));
            V ankle=Pose(r*s*6+Z*(5+lift)+f*(stride*12*s-1),down*(-26+sign*s*5)+side*s*12+Z*4);
            mesh.Part(hip+ax*s*4,knee,ax,4.6,4.8,cloth,.89);
            mesh.Part(knee,ankle,ax,3.8,3.8,matte,.82);
            mesh.Part(ankle-f*3,ankle+f*7,ax,3.7,3.1,matte);
            if(detail)mesh.Part(knee-Z*3+face*3,knee+Z*3+face*3,ax,3.8,1.7,0x708092);
            V shoulder=chest+ax*s*(mutant?13:11);
            V elbow=Pose(r*s*14+f*6+Z*(41-bob),down*10+side*s*(22+s*sign*4)+Z*5);
            V wrist=Pose(f*(s<0?22:13)+r*2+Z*(49-bob),down*(s==sign?2:24)+side*s*30+Z*4);
            mesh.Part(shoulder,elbow,ax,4.7,4.6,shell,.74);
            mesh.Part(shoulder,shoulder+(elbow-shoulder)*.39,ax,5.5,5.6,outline??glow);
            if(mutant)mesh.Part(shoulder,shoulder+ax*s*6+Z*(10-7*t),ax,3.2,3.6,0xA6ECBC,.07);
            if(actor.Fragment&&s==1&&t>.24)
            {
                V separated=side*(15*t)+Z*(14*Math.Sin(t*Math.PI));
                elbow+=separated;wrist+=separated;
                mesh.Part(elbow,elbow+(wrist-elbow)*.18,ax,3.6,3.8,0xAE2336);
            }
            mesh.Part(elbow,wrist,ax,3.6,3.4,cloth,.88);
            mesh.Part(wrist,wrist+face*4,ax,3,3,matte);
        }
        if(t==0)
        {
            var grip=foot+Z*(50-bob)+r*2;
            mesh.Part(grip+f*7,grip+f*28,r,2.4,3.2,matte);
            mesh.Part(grip+f*27,grip+f*36,r,1.5,1.6,0x61778B);
            mesh.Part(grip+f*14,grip+f*14-Z*8,r,1.6,2.2,matte);
        }
        else if(t>.45)
            mesh.Part(foot+down*10+Z*.15,foot+down*10+Z*.32,side,13*t,22*t,0x762638);
        return mesh.Sorted();
    }

    public static IEnumerable<Patch> Field(CombatSnapshot g,V eye,V right,V up)
    {
        var o=g.Field;var basePos=g.Terminal.Center-Z*64;
        V x=new(1,0,0),y=new(0,1,0);
        int color=o.Lift>0?0xFF8557:o.Lift<0?0x4FF4C5:0xFFDA73;
        var post=new Mesh(eye,-5001);
        post.Part(basePos,basePos+Z*137,x,1.65,1.65,0xDCE6ED);
        post.Part(basePos,basePos+Z*7,x,16,16,0x253447,.8);
        if(o.Tower>0)
        {
            post.Part(basePos+Z*6,basePos+Z*41,x,17,17,0x354A65,.74);
            post.Part(basePos+Z*31,basePos+Z*36,x,15,15,color);
            post.Part(basePos+Z*42,basePos+Z*61,x,12,12,0x65768B);
            var head=basePos+Z*54;
            V aim=new(Math.Sin(o.Heading),Math.Cos(o.Heading),0);
            post.Part(head,head+aim*30,Z,4,4,0x203046);
            post.Part(head+aim*25,head+aim*31,Z,4.3,4.3,color);
        }
        foreach(var p in post.Sorted())yield return p;
        V Flag(double u)=>basePos+y*(u*47)+x*(Math.Sin(g.Time*4-u*6)*u*6)+Z*(64+68*Math.Abs(o.Lift)-3*u);
        for(int i=0;i<5;i++)
        {
            var a=Flag(i*.2);var b=Flag((i+1)*.2);
            yield return new(new[]{a,b,b-Z*24,a-Z*24},i==1?0xF5F4DD:color,FaceId:-5002);
        }
        foreach(var b in new[]{g.Economy.Home,g.Economy.Rival})
        {
            if(b.Research==0)continue;
            int c=b.East?0x49E9C0:0xFF8055;
            V spawn=b.East?new V(1678,872,0):new V(50,472,0);
            var m=new Mesh(eye,b.East?-5004:-5003);
            m.Part(spawn,spawn+Z*(55+b.Research*12),x,26,26,0x394E64,.7);
            for(int i=0;i<b.Research;i++)m.Part(spawn+Z*(42+i*12),spawn+Z*(48+i*12),x,24,24,c);
            for(int i=0;i<b.Generator;i++)
            {
                V a=spawn+y*((b.East?-1:1)*(58+37*i));
                m.Part(a,a+Z*46,x,15,15,0x253448);
                m.Part(a+Z*46,a+Z*59,x,11,11,0xFFDD78);
            }
            foreach(var p in m.Sorted())yield return p;
            if(b.Unit==0)continue;
            var car=new Mesh(eye,b.East?-5010:-5011);
            V v=b.Position+Z*(b.Unit==3?62:-38);
            car.Part(v-Z*9,v+Z*7,x,26,18,0x283548,.85);
            car.Part(v+Z*7,v+Z*15,x,16,12,c,.72);
            foreach(int s in new[]{-1,1})
            {
                var a=v+y*(s*18);
                if(b.Unit==3)car.Part(a-x*12,a+x*12,y,13,3,c);
                else if(b.Unit==2)car.Part(a-x*27-Z*14,a+x*27-Z*14,y,6,10,0x151F2B);
                else foreach(int k in new[]{-1,1})car.Part(a+x*k*17-Z*16-y*4,a+x*k*17-Z*16+y*4,x,9,9,0x151F2B);
            }
            foreach(var p in car.Sorted())yield return p;
        }
        foreach(var trace in g.Trails)
        {
            double u=Compat.Clamp((g.Time-trace.Time)/.145,0,1);
            var line=trace.End-trace.Start;
            V a=trace.Start+line*(.84*u),b=trace.Start+line*Math.Min(1,.38+u);
            var width=line.Cross(eye-a).Unit*Math.Clamp((a-eye).Length*.002,.14,1.8);
            yield return new(new[]{a-width,b-width*.4,b+width*.4,a+width},trace.Color,FaceId:-5013);
        }
        if(g.Pulse is {} orb)
        {
            var p=orb.Position;double radius=orb.Burst?7+orb.Age*310:5;
            for(int i=0;i<14;i++)
            {
                V Ray(int k)=>right*Math.Cos(k*Math.PI/7)+up*Math.Sin(k*Math.PI/7);
                double inner=orb.Burst?radius*.88:0;
                yield return new(new[]{p+Ray(i)*radius,p+Ray(i+1)*radius,p+Ray(i+1)*inner,p+Ray(i)*inner},
                    i%2==0?0x72FFE8:0xFFE599,FaceId:-5014);
            }
        }
    }
}
