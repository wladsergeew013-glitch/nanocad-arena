namespace CadDustLab;
internal static partial class WorldArt
{
    private static void EngineerKit(Mesh m,ActorView actor,V foot,V f,V r,bool fine)
    {
        const int slate=0x20344B,amber=0xFFAB3D;
        int light=actor.IsCt?0x77FFF2:0xFFF0A3;
        V mount=foot-f*11+Z*(actor.Working?29:35);
        m.Part(mount,mount+Z*21,r,10,5.6,slate,.91);
        m.Part(mount+Z*4-f*2,mount+Z*16-f*2,r,8.5,4.6,amber,.94);
        m.Part(mount+Z*16,mount+Z*20,r,9.8,6,light,.87);
        if(fine)
        {
            for(int i=-1;i<=1;i+=2)
            {
                V pod=mount+r*(9*i);
                m.Round(pod,pod+Z*21,r,2.4,3.8,0x557483);
                m.Round(pod+Z*13,pod+Z*18,r,2.7,4,amber);
            }
            V label=mount+Z*10-f*6.9;
            m.Part(label-r*6-Z*3,label+Z*3,f,.45,1.3,slate);
            m.Part(label+r*6-Z*3,label+Z*3,f,.45,1.3,slate);
        }
        if(!actor.Working)return;
        // Two folding struts carry the construction head just in front of the hands.
        V grip=foot+f*20+Z*(actor.IsCt?20:29);
        V head=grip+f*10+Z*(Math.Sin(actor.WorkPhase)*2);
        m.Part(grip-f*5,grip+f*6,r,4.5,4,slate,.88);
        m.Part(grip-f,grip+f*5,r,4.8,4.2,amber);
        for(int i=-1;i<=1;i+=2)
            m.Part(grip+r*(i*4.5),head+r*(i*2.7),r,1,1.5,0x9CC1CC);
        m.Round(grip+f*5,head+f*3,r,2.7,2.7,light,.62);
    }

    private static IEnumerable<Patch> Assembly(JobView job,double time,V eye)
    {
        var m=new Mesh(eye,-8900-job.Worker);
        var (w,d,h)=job.Kind switch
        {
            Purchase.Bunker=>(77,70,91),Purchase.Cover=>(12,64,48),
            Purchase.Flag=>(46,46,74),Purchase.Tower=>(43,43,69),
            Purchase.Upgrade=>(32,32,49),_=>(34,34,81)
        };
        bool round=job.Kind is Purchase.Grid or Purchase.Tower or Purchase.Flag;
        int sides=round?6:4,glow=job.East?0x59FBE8:0xFFB343;
        var origin=job.Target+Z*(job.Kind==Purchase.Upgrade?28:job.Kind==Purchase.Tower?-28:-63);
        double t=job.Kind==Purchase.Reclaim?1-job.Progress*.01:job.Progress*.01,level=5+(h-5)*t;
        if(job.Kind==Purchase.Reclaim)glow=0xFFCA72;
        V offset(int index)
        {
            double a=Math.Tau*(index+.5)/sides,k=round?1:Math.Sqrt(2);
            return new(w*Math.Cos(a)*k,d*Math.Sin(a)*k,0);
        }
        var dir=(job.Feet-job.Target) with{Z=0};dir=dir.Length>.001?dir.Unit:new V(1,0,0);
        double phase=time*5+job.Worker;
        double closest=double.PositiveInfinity;
        V hot=origin;
        bool fine=(eye-job.Target).Length<480;
        for(int i=0;i<sides;i++)
        {
            V a=origin+offset(i),b=origin+offset(i+1),tangent=(b-a).Unit;
            V lift=Z*level;
            m.Part(a,a+lift,tangent,2.6,2.7,0x536980,.8);
            m.Part(a,b,Z,1.9,2,glow);
            m.Part(a+lift,b+lift,Z,1.35,1.55,glow);
            m.Part(a+lift-Z*4,a+lift+Z*3,tangent,3.5,3.6,0xD4FFFD,.6);
            if(fine||!round)
            {
                m.Part(a+Z*2,b+lift,Z,1.05,1.25,0x688EA1);
                if(level>24)m.Part(a+lift*.62,b+lift*.62,Z,1.35,1.7,0x7493A0);
            }
            var joint=(a+b)*.5+lift;
            if((job.Feet-joint).Length<closest)
            {closest=(job.Feet-joint).Length;hot=joint+(b-a)*(.33*Math.Sin(phase*.66));}
        }
        if(job.Paused||closest>248)return m.Sorted();
        var tool=job.Feet-dir*33+Z*((job.East?-44:-35)+2*Math.Sin(phase));
        m.Part(tool,hot,Z,.65,.65,0xA4FEFF,.55);
        m.Round(hot-Z*2,hot+Z*2,new V(1,0,0),3.7,3.7,0xFFFFC1);
        if(fine)for(int j=0;j<7;j++)
        {
            double age=time*2.9+j*.263;age-=Math.Floor(age);
            var away=new V(Math.Cos(j*2.39),Math.Sin(j*2.39),0);
            V spark=hot+away*(age*15)+Z*(age*(21+j*2)-42*age*age);
            m.Part(spark,spark+away*1.6+Z*(2.5-6*age),Z,.52,.52,j%2==0?glow:0xFFFFCC,.25);
        }
        return m.Sorted();
    }
}

internal static class CrewTags
{
    internal static void Draw(Scene scene,CombatSnapshot g,V eye,V forward,V right,V up,double focal,
        List<ScreenPolygon> list,List<ScreenLabel> labels)
    {
        foreach(var job in g.Projects)
        {
            if(job.East!=g.Economy.Home.East)continue;
            var diff=job.Feet+new V(0,0,job.Progress>0?23:30)-eye;
            double z=diff.Dot(forward);
            if(z<55||z>720)continue;
            double x=diff.Dot(right)*focal/z,y=diff.Dot(up)*focal/z;
            if(Math.Abs(x)>640||y< -239||y>(x< -375?110:248)||Math.Abs(x)<100&&Math.Abs(y)<48)continue;
            if(scene.Trace(eye,job.Feet)<.995)continue;
            int accent=job.Paused?0xFF7651:job.Directed?0xFFDA77:0x68F2DA;
            const int dark=0x0B1925;
            string title=(job.Worker==0?g.Language.Pick("ВЫ","YOU"):g.Language.Pick("ИНЖ ","ENG ")+job.Worker)+"   "+job.State(g.Language);
            double width=title.Length*10+19;
            x-=width/2;
            PortHud.Box(list,x,y,width,30,dark);
            PortHud.Box(list,x,y,4,30,accent);
            if(job.Progress>0)PortHud.Box(list,x,y,width*job.Progress/100,3,accent);
            labels.Add(new(new V(x+12,y+10,90),title,16,accent));
        }
    }
}
