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
            // Stowed open-end spanner and a high-contrast strap, readable
            // from behind even when the engineer has shouldered a rifle.
            V toolBase=mount-r*6-f*8+Z*2;
            V handle=(r*11+Z*14).Unit,across=handle.Cross(f).Unit;
            V jaw=toolBase+handle*18;
            m.Part(toolBase,toolBase+handle*9,f,1.4,1.6,slate);
            m.Part(toolBase+handle*8,jaw,f,1.17,1.28,0xC4DAE4);
            m.Part(jaw-handle,jaw+handle,f,1.32,3.8,0xA7BEC7,.87);
            for(int s=-1;s<=1;s+=2)
                m.Part(jaw+across*(s*2.7),jaw+handle*4+across*(s*2.3),f,1.34,1.21,0xC4DAE4,.8);
            V label=mount+Z*10-f*6.9;
            m.Part(label-r*6-Z*3,label+Z*3,f,.45,1.3,slate);
            m.Part(label+r*6-Z*3,label+Z*3,f,.45,1.3,slate);
        }
        if(!actor.Working)return;
        V grip=foot+f*20+Z*(actor.IsCt?20:29);
        V along=(f+Z*(Math.Sin(actor.WorkPhase)*.17)).Unit;
        V lift=(Z-along*Z.Dot(along)).Unit;
        var tool=new Gear(m,grip,along*(-1),lift,.57,fine?1:0);
        V head=tool.Builder(actor.IsCt);
        if(actor.RepairPoint is not {} weld)return;
        // The arc ends on this particular hull. Sparks fan out from the
        // contact, following a short falling path away from the plates.
        V tip=weld-f*2;
        double flash=2.2+1.3*Math.Abs(Math.Sin(actor.WorkPhase*5.7));
        if((tip-head).Length>3)m.Part(head,tip,r,.85,.85,0x8BECFF,.5);
        m.Round(tip-f*1.1,tip+f*1.1,r,flash*.65,flash*.65,0xEAFCFF,.52,fine);
        if(!fine)return;
        for(int i=0;i<8;i++)
        {
            double angle=i*Math.PI/4+actor.WorkPhase*.75;
            var ray=r*Math.Cos(angle)+Z*Math.Sin(angle);
            m.Part(tip,tip+ray*(flash*(i%2==0?2.45:1.26)),f,.46,.68,i%2==0?0xB4F7FF:0xFFFFCF,.05);
        }
        for(int i=0;i<6;i++)
        {
            double t=(actor.WorkPhase*.61+i*.38)%1;
            V ray=r*(i%2==0?1:-1)*(8+2*i)-f*(3+i)+Z*(7+(i*7)%14);
            V p=tip+ray*t-Z*(31*t*t);
            m.Part(p,p+(ray-Z*(62*t))*.085,f,.35,.4,t<.5?0xFFF9B3:0xFF933C);
        }
    }

    internal static IEnumerable<Patch> Assembly(JobView job,double time,V eye,double scale=0)
    {
        if(scale<=0)scale=720/Math.Max(1,(job.Target-eye).Length);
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
        bool close=scale>1.04,active=job.Progress>0&&!job.Paused;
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
        // Open the panels before the handoff so the installed device and
        // the hoist occupy the same space. During retrofits the old core stays live.
        double fold=type==Purchase.Grid&&!recovery?Phase(.82,1):0;
        if(fold>0)
        {
            top=baseHeight+(top-baseHeight)*(1-fold);
            if(!extension)GeneratorModel(m,floor,job.Level,job.East,time,close);
        }
        if(scale<.43)
        {
            // Keep the construction phase and open frame visible to pilots.
            if(!extension&&!recovery)m.Part(floor,floor+Z*baseHeight,x,w,d,ink);
            for(int i=0;i<sides;i++)
            {
                var a=Corner(i);var b=Corner(i+1);
                m.Part(a+Z*top,b+Z*top,Z,1.8,2.4,glow);
                if(top>baseHeight+.2)m.Part(a+Z*baseHeight,a+Z*top,x,3,3,trim);
                double rise=(top-baseHeight)*Phase(.54,.89);
                if(rise>1)m.Part(a+Z*(baseHeight+rise*.5),b+Z*(baseHeight+rise*.5),Z,rise*.5,2,plate);
            }
            return m.Sorted();
        }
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
                double z=baseHeight+(top-baseHeight)*j/bands;
                double lift=(top-baseHeight)/bands*q;
                if(lift<.1)continue;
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
        if(fit>.01&&!recovery&&type!=Purchase.Grid)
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
            if(job.East!=g.Economy.Home.East||job.Worker==0&&g.Tools.Assembling)continue;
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
