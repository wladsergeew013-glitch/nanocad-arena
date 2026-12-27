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

    internal static IEnumerable<Patch> Assembly(JobView job,double time,V eye)
    {
        bool recovery=job.Kind==Purchase.Reclaim;
        var type=recovery?StructureSite.Type(job.Slot):job.Kind;
        var (w,d,h)=StructureSite.Span(type,job.Level);
        bool extension=type is Purchase.Upgrade or Purchase.Embrasure||
            (type is Purchase.Lab or Purchase.Works or Purchase.Grid)&&job.Level>1;
        V floor=job.Target-Z*64;
        if(type==Purchase.Tower)floor=job.Target-Z*29;
        if(type==Purchase.Upgrade)floor+=Z*90;
        if(type==Purchase.Embrasure)floor+=Z*47;
        if(extension&&type is Purchase.Lab or Purchase.Works or Purchase.Grid)
        {w+=7;d+=7;h+=14;}
        var m=new Mesh(eye,-8900-job.Worker,pivot:floor+Z*(h*.48));
        bool close=(eye-floor).Length<690,active=job.Progress>0&&!job.Paused;
        int glow=job.Paused?0xEC9653:recovery?0xFBCC72:job.East?0x59FBE8:0xFFAE4D;
        int plate=job.East?0x396879:0x475D76,ink=0x1C2A3A,trim=job.East?0x76BEBF:0xABC0CE;
        double p=(recovery?100-job.Progress:job.Progress)*.01;
        double Phase(double start,double stop)=>EaseInOut((p-start)/(stop-start));
        V x=new(1,0,0),y=new(0,1,0);
        bool round=type is Purchase.Flag or Purchase.Grid or Purchase.Tower;
        int sides=round?8:4;
        V Corner(int i)
        {
            if(round)
            {
                double a=(i+.5)*Math.Tau/sides;
                return floor+x*(w*Math.Cos(a))+y*(d*Math.Sin(a));
            }
            return floor+x*((i&3) is 0 or 3?w:-w)+y*((i&3)<2?d:-d);
        }
        double baseHeight=Math.Max(.7,Math.Min(16,h*.16)*Phase(.09,.25));
        double top=baseHeight+(h-baseHeight)*Phase(.25,.52);
        V hot=floor+Z*top;
        double closest=double.PositiveInfinity;
        double phase=time*5+job.Worker;
        // The pad, trusses and final panels all follow the actual work clock.
        // Animation time is used only for the live weld and running lamps.
        if(!recovery&&baseHeight>1&&!extension)
        {
            if(round)m.Round(floor+Z*.35,floor+Z*baseHeight,x,w*.98,d*.98,ink,.96,close);
            else m.Bevel(floor+Z*.35,floor+Z*baseHeight,x,w,d,ink,.96);
            if(baseHeight>4)m.Bevel(floor+Z*(baseHeight-2),floor+Z*baseHeight,x,w*.75,d*.75,plate);
        }
        for(int i=0;i<sides;i++)
        {
            V a=Corner(i),b=Corner(i+1),tangent=(b-a).Unit;
            double length=(b-a).Length;
            double mark=Math.Min(length*.495,9+length*.43*Phase(0,.1));
            V ledge=Z*(baseHeight+.53);
            m.Part(a+ledge,a+tangent*mark+ledge,Z,1.05,2.1,glow);
            m.Part(b+ledge,b-tangent*mark+ledge,Z,1.05,2.1,glow);
            if(top>baseHeight+.2)
            {
                var lift=Z*top;
                m.Bevel(a+Z*baseHeight,a+lift,tangent,3.3,3.1,trim,.85);
                m.Part(a+lift,b+lift,Z,2,2,plate);
                m.Part(a+lift-Z*2,a+lift+Z*3,tangent,3.5,3.6,glow,.7);
                if(close||!round)
                {
                    m.Part(a+Z*baseHeight,b+lift,Z,1,1.17,0x617689);
                    if(top>h*.55)m.Part(a+lift*.62,b+lift*.62,Z,1.1,1.6,0x8192A1);
                }
            }
            V joint=(a+b)*.5+Z*top;
            if(p>.51&&p<.82)joint=(a+b)*.5+Z*(baseHeight+(h-baseHeight)*Phase(.51,.82));
            if((job.Feet-joint).Length<closest)
            {closest=(job.Feet-joint).Length;hot=joint+(b-a)*(.31*Math.Sin(phase*.66));}
            if(recovery||p<.52)continue;
            // Keep the bunker doorway and the gantry throat open.
            bool opening=type==Purchase.Transit&&i==1||type==Purchase.Bunker&&i%2==1;
            int bands=close?3:2;
            for(int j=0;j<bands;j++)
            {
                double q=Phase(.52+.3*j/bands,.52+.3*(j+1)/bands);
                if(q<.015)continue;
                double z=baseHeight+(h-baseHeight)*j/bands;
                double lift=(h-baseHeight)/bands*q;
                double faceWidth=length*.47;
                V centre=(a+b)*.5+Z*z;
                if(opening&&j<bands-1)
                {
                    for(int end=-1;end<=1;end+=2)
                    {
                        V side=centre+tangent*(faceWidth*end*.84);
                        m.Part(side,side+Z*lift,tangent,faceWidth*.12,2,plate);
                    }
                }
                else
                {
                    int tint=type==Purchase.Grid&&j==1?0x223845:j%2==0?plate:0x344D63;
                    m.Bevel(centre,centre+Z*lift,tangent,faceWidth,2.7,tint);
                    V line=centre+Z*lift;
                    m.Part(line-tangent*faceWidth,line+tangent*faceWidth,Z,1,3.5,j==bands-1?glow:ink);
                    if(close&&lift>9)
                    {
                        V emblem=centre+Z*(lift*.46);
                        m.Part(emblem-tangent*(faceWidth*.45),emblem+tangent*(faceWidth*.45),Z,1.6,3.1,trim);
                    }
                }
            }
        }
        double fit=Phase(.82,.96);
        if(fit>.01&&!recovery)
        {
            V cap=floor+Z*(h+15*(1-fit));
            if(round||type is Purchase.Lab or Purchase.Station)
            {
                m.Round(cap-Z*5,cap+Z*3,x,w*.96,d*.96,ink,.87,close);
                m.Round(cap+Z*3,cap+Z*(3+11*fit),x,w*.65,d*.65,trim,.73,close);
                m.Round(cap+Z*4,cap+Z*6,x,w*.7,d*.7,glow,.94);
            }
            else
            {
                m.Bevel(cap-Z*5,cap+Z*3,x,w,d,0x637889,.92);
                for(int s=-1;s<=1;s+=2)
                {
                    V row=cap+y*(s*d*.56)+Z*4;
                    m.Part(row-x*(w*.64),row+x*(w*.64),Z,2,3,glow);
                }
            }
            if(p>=.96)
            {
                V stripe=floor+Z*(baseHeight+(h-baseHeight)*Phase(.96,1));
                for(int i=0;i<sides;i++)
                {
                    V step=stripe-floor;
                    m.Part(Corner(i)+step,Corner(i+1)+step,Z,1.6,5.6,0xABFFEB);
                }
            }
        }
        var dir=(job.Feet-job.Target) with{Z=0};dir=dir.Length>.001?dir.Unit:new V(1,0,0);
        if(!active||closest>290)return m.Sorted(close);
        var tool=job.Feet-dir*33+Z*((job.East?-44:-35)+2*Math.Sin(phase));
        m.Part(tool,hot,Z,.65,.65,0xA4FEFF,.55);
        m.Round(hot-Z*2,hot+Z*2,new V(1,0,0),3.7,3.7,0xFFFFC1);
        if(close)for(int j=0;j<7;j++)
        {
            double age=time*2.9+j*.263;age-=Math.Floor(age);
            var away=new V(Math.Cos(j*2.39),Math.Sin(j*2.39),0);
            V spark=hot+away*(age*15)+Z*(age*(21+j*2)-42*age*age);
            m.Part(spark,spark+away*1.6+Z*(2.5-6*age),Z,.52,.52,j%2==0?glow:0xFFFFCC,.25);
        }
        return m.Sorted(close);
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
            string title=(job.Worker<0?job.Title(g.Language):job.Worker==0?g.Language.Pick("ВЫ","YOU"):g.Language.Pick("ИНЖ ","ENG ")+job.Worker)+"   "+job.State(g.Language);
            double width=title.Length*10+19;
            x-=width/2;
            PortHud.Box(list,x,y,width,30,dark);
            PortHud.Box(list,x,y,4,30,accent);
            if(job.Progress>0)PortHud.Box(list,x,y,width*job.Progress/100,3,accent);
            labels.Add(new(new V(x+12,y+10,90),title,16,accent));
        }
    }
}
