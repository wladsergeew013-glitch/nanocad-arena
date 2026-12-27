namespace CadDustLab;

internal static partial class WorldArt
{
    // PHASE consumes the actual posed armour. A wave crosses the surface and
    // releases each facet from its own centre before it drifts upwards. Use
    // model coordinates for noise so turning the camera never reseeds it.
    private static IEnumerable<Patch> Evaporate(ActorView actor,V eye,bool demolition,bool crowded,
        double t,FallProfile profile,GeometryScratch? scratch)
    {
        static int Mix(int a,int b,double u)
        {
            int k=(int)(255*UnitTime(u));
            int C(int x,int y)=>((x&255)*(255-k)+(y&255)*k+127)/255;
            return C(a>>16,b>>16)<<16|C(a>>8,b>>8)<<8|C(a,b);
        }
        var centre=actor.Eye-Z*20;
        var view=(eye-centre).Unit;
        var cross=Z.Cross(view);
        var side=cross.Length>.01?cross.Unit:new V(1,0,0);
        var up=view.Cross(side);
        bool detail=(eye-centre).Length<(crowded?300:850);
        var pose=actor with{Fall=0,FallAge=0,End=EndEffect.None,Hit=false,Veil=0};
        foreach(var face in Soldier(pose,eye,null,demolition,detail,scratch))
        {
            V d=face.Center-centre;
            uint hash=unchecked((uint)((int)(d.X*4)*73856093^(int)(d.Y*4)*19349663^
                (int)(d.Z*4)*83492791^actor.Id*15731^actor.Variant*2039));
            hash=unchecked((hash^(hash>>16))*0x7feb352du);
            hash^=hash>>15;
            double n=(hash&255)/255.0,m=((hash>>8)&255)/255.0,k=((hash>>16)&255)/255.0;
            // Compress the leg distance so no pair of boots survives the flash.
            double wave=Math.Sqrt(d.X*d.X+d.Y*d.Y+d.Z*d.Z*(d.Z<0?.42:.86));
            double onset=.08+.43*UnitTime(wave/32)+.135*n;
            double u=t-onset;
            int edge=k<.19?0xA886FF:0x34D5FA;
            if(u<0)
            {
                double heat=UnitTime(1+u/.22)*UnitTime(t/.065);
                if(heat==0){yield return face;continue;}
                int tint=Mix(Mix(face.Color,edge,heat*1.52),0xF5FFFF,heat*2.7-1.69);
                yield return scratch?.Facet(face.Points,tint,face.FaceId)??new(face.Points,tint,FaceId:face.FaceId);
                continue;
            }

            // Distance LOD keeps a bright rim even when only a few motes remain.
            double age=u/(.47+.45*m);
            if(age>=1)continue;
            double lift=age*(17+k*44-Math.Min(d.Z,0)*.62)*(1.53-.53*age);
            double angle=6.283*n+age*(m-.5)*profile.Roll*.055;
            var offset=new V(Math.Cos(angle),Math.Sin(angle),0);
            var point=face.Center+Z*lift+(offset*(.25+.75*m)+new V(d.X,d.Y,0)*.021)*
                (age*25*profile.Drift/100);
            int color=Mix(Mix(0xF9FFFF,edge,age*3.2),0x514BE4,age*1.44-.42);
            if(u<.115)
            {
                var old=face.Points;
                var verts=scratch?.Vertices(old.Length)??new V[old.Length];
                double scale=1-u/.115;
                for(int i=0;i<verts.Length;i++)verts[i]=point+(old[i]-face.Center)*scale;
                yield return scratch?.Facet(verts,color,face.FaceId)??new(verts,color,FaceId:face.FaceId);
            }
            if(u<.048||hash%(crowded?5u:detail?2u:3u)!=0)continue;
            double radius=(detail?.25:.62)+.72*k;
            var across=side*(radius*(1-age));
            var along=up*(radius*(1-age)*(1+4.5*m))+side*((k-.5)*(1-age));
            var p=scratch?.Vertices(4)??new V[4];
            p[0]=point+along;p[1]=point+across;p[2]=point-along;p[3]=point-across;
            var mote=scratch?.Facet(p,color,face.FaceId)??new(p,color,FaceId:face.FaceId);
            mote.Opacity=(byte)(255*UnitTime(1.7-age*1.7));
            yield return mote;
        }
    }
}
