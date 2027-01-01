namespace CadDustLab;
internal static partial class WorldArt
{
    // All trajectories use match time and a stable seed. No local random
    // state, particles to replicate or allocation of a physics world.
    private static double UnitTime(double v)=>Math.Clamp(v,0,1);
    private static V Blend(V a,V b,double t)=>a+(b-a)*t;
    private static V Tangent(V v,V n)=>(v-n*v.Dot(n)).Unit;
    private static V Ground(Scene scene,V point,out V n)
    {
        V from=point+Z*19;
        double fraction=scene.Trace(from,from-Z*120,out n);
        if(fraction<=0||fraction>=1||n.Z<.46){n=Z;return point;}
        return from-Z*(fraction*120);
    }

    // Stop before a wall, then follow a ballistic arc to the actual ground.
    // The short restitution phase is continuous at both contacts.
    private static V Toss(Scene scene,V start,V goal,double age,double duration,double lift,double size,out double turn)
    {
        V d=goal-start;
        var hit=scene.Trace(start,goal);
        if(hit<1)goal=start+d*Math.Max(0,hit-(size+1)/Math.Max(1,d.Length));
        var end=Ground(scene,goal,out var n)+n*size;
        double t=UnitTime(age/duration);
        double rebound=UnitTime((age-duration)/.23);
        turn=t+rebound*.16;
        return Blend(start,end,t)+Z*(4*lift*t*(1-t)+lift*.39*rebound*(1-rebound));
    }

    // A fan of convex pieces adheres to the same plane as the body.
    // It precedes the mesh in the actor's BSP group, even from a low camera.
    private static IEnumerable<Patch> Pool(V at,V x,V y,int id,int seed,double radius,bool machine,bool fine)
    {
        int dark=machine?0x1B2635:0x73152B, mid=machine?0x182535:0x91162D;
        int count=fine?13:7;
        V Edge(int i)
        {
            double a=Math.Tau*(i%count)/count;
            double length=radius*(.91+.14*Math.Sin(a*4+seed)+.09*Math.Cos(a*6));
            return at+(x*Math.Cos(a)*1.31+y*Math.Sin(a))*length;
        }
        V last=Edge(0);
        for(int i=1;i<=count;i++)
        {
            var next=Edge(i);
            yield return new(new[]{at,last,next},i%5==1?mid:dark,FaceId:id);
            last=next;
        }
        if(!fine)yield break;
        for(int i=0;i<8;i++)
        {
            var center=at+(Edge(3*i+seed)-at)*(1.22+i*.105);
            var u=x*(radius*(i%2==0?.07:.15));
            var v=y*(radius*(i%3==0?.092:.055));
            yield return new(new[]{center+u,center+v,center-u,center-v},mid,FaceId:id);
        }
    }

    internal static IEnumerable<Patch> Fallen(Scene scene,ActorView actor,V eye,bool demolition,bool crowded,FallProfile? preview=null,GeometryScratch? scratch=null,double focal=780)
    {
        int id=-2000-actor.Id, seed=(actor.Id*3+actor.Variant)&15;
        int pose=seed%4, sign=(seed&1)==0?1:-1;
        if(!demolition&&actor.IsCt&&actor.Knock is {} k)
        {
            if((eye-actor.Eye).Length<890&&actor.FallAge<4.2)
            {
                foreach(var part in Knocked(scene,actor,k,eye,crowded,scratch))yield return part;
                yield break;
            }
            if(k.Caught)yield break;
        }
        if(actor.End==EndEffect.Crushed)
        {
            // The plate has already reached the floor. A standing ragdoll
            // would clip back up through the cabin, including its passenger.
            var time=actor.FallAge;
            if(time>2.8)yield break;
            var debris=new Mesh(eye,id,scratch:scratch);
            var origin=Ground(scene,actor.Eye-Z*64,out _);
            for(int i=0;i<(crowded?7:13);i++)
            {
                double theta=seed*.61+i*2.39996;
                V direction=new(Math.Cos(theta),Math.Sin(theta),0),side=Z.Cross(direction);
                double speed=118+((seed*19+i*11)%7)*19;
                double travel=speed*(1-Math.Exp(-2.61*time))/2.61;
                double arc=.21+.05*(i%4);
                double bounce=time<=arc?time*(arc-time)*424:
                    time<arc*1.35?(time-arc)*(arc*1.35-time)*390:0;
                V hub=origin+direction*(5+travel)+Z*(1.9+bounce);
                var axis=direction*Math.Cos(Math.Min(1,time/arc)*17+theta)+side*Math.Sin(Math.Min(1,time/arc)*17+theta);
                int paint=i%4==0?(actor.IsCt?0x59F6E1:0xFFA457):
                    i%2==0?0x253546:actor.IsCt?0x148A8A:0xC75536;
                debris.Part(hub-axis*3,hub+axis*(3+i%3),Z,1.3,1.5+i%3,paint,.47);
            }
            foreach(var shard in debris.Sorted())yield return shard;
            yield break;
        }
        var profile=preview??FallProfile.For(!demolition&&actor.IsCt,actor.End);
        double age=(actor.FallAge>0?actor.FallAge:actor.Fall*.6)*(600.0/profile.DurationMs);
        if(actor.End==EndEffect.Mist)
        {
            double progress=age/.6;
            if(progress<1.6)
                foreach(var mote in Evaporate(actor,eye,demolition,crowded,progress,profile,scratch))
                    yield return mote;
            yield break;
        }
        bool dissolve=actor.End==EndEffect.Acid;
        if(dissolve&&age>=.67)yield break;
        var foot=Ground(scene,actor.Eye-Z*64,out var n);
        double distance=(foot-eye).Length;
        // Keep the nearest fallen characters fully detailed. For clustered
        // groups reduce ring tessellation and secondary trim first.
        bool fine=distance<(crowded?185:360), near=distance<740;
        bool distant=distance>Math.Max(crowded?275:475,focal*(crowded?.45:.76));
        bool machine=!demolition&&actor.IsCt;
        bool burst=actor.End==EndEffect.Burst;
        bool split=burst||actor.End==EndEffect.Helmet;
        int armor=demolition?(actor.IsCt?0x316D92:0xBA5F3F):machine?0x149D99:0xC95A3C;
        int fabric=demolition?(actor.IsCt?0x243849:0x675342):machine?0x374C61:0x425976, dark=0x172434;
        int mark=actor.IsCt?(demolition?0x8DE4F0:0x5FFDD8):0xFFB559;
        int joint=machine?0x50F0E2:0xB01D36;
        if(actor.End==EndEffect.Heat&&age>.34){armor=0x553834;fabric=0x302937;}
        V forward=Tangent(new(Math.Sin(actor.Heading),Math.Cos(actor.Heading),0),n);
        var down=(forward*(pose<2?-1:1)+forward.Cross(n)*(sign*(.33+.13*(seed/4))*profile.Drift/100)).Unit;
        var start=foot+n*10;
        if(scene.Trace(start,start+down*51)<.94)
        {
            // Prefer a clear shoulder to rolling into the nearest wall.
            var side=down.Cross(n);
            double a=scene.Trace(start,start+side*50), b=scene.Trace(start,start-side*50);
            down=Math.Max(a,b)>.77?side*(a>b?1:-1):down*(-1);
        }
        V lateral=down.Cross(n);
        double t=UnitTime(age/.6), blend=t*t*(3-2*t);
        double impact=UnitTime((age-.5)/.21);
        double lift=4*impact*(1-impact)*profile.Rebound/100;
        var bent=UnitTime(t*1.16);
        double angle=blend*(Math.PI/2)-lift*.065;
        var spine=down*Math.Sin(angle)+n*Math.Cos(angle);
        V hip=foot+down*(blend*3)+n*(6.1+27.9*(1-bent*bent)+lift*1.4);
        V chest=hip+spine*18.5+n*(blend*3);
        V neck=chest+spine*6;
        V ax=lateral*(pose<2?-1:1);
        // Roll the trunk independently of the fall axis.
        var normal=spine.Cross(ax);
        double roll=sign*(pose is 0 or 3?.29:.77)*blend*profile.Roll/100;
        if(!demolition)roll*=actor.Suit==2?.27:.51;
        ax=ax*Math.Cos(roll)+normal*Math.Sin(roll);
        V face=spine.Cross(ax);
        int color=actor.Suit==2?0x647D8D:armor;
        Patch Shadow(V center,V direction,double w,double l,int tint=0x202B39)
        {
            V x=Tangent(direction,n), y=x.Cross(n);
            V q=center-n*((center-foot).Dot(n)-.13);
            return new(new[]{q+x*l,q+x*(l*.72)+y*w,q-x*(l*.72)+y*w,q-x*l,
                q-x*(l*.72)-y*w,q+x*(l*.72)-y*w},tint,FaceId:id);
        }
        if(near&&!dissolve)
        {
            yield return Shadow(foot+down*(blend*5),down,9+6*blend,16+18*blend);
        }
        if(near&&age>.26&&!dissolve)
        {
            var at=foot+down*(split?21:10)+n*.16;
            double r=(machine?13:burst?24:split?20:15)*Math.Sqrt(UnitTime((age-.26)/1.07));
            foreach(var patch in Pool(at,down,lateral,id,seed,r,machine,fine))yield return patch;
        }
        var mesh=new Mesh(eye,id,scratch:scratch);
        if(!demolition)
        {
            mesh.Coarseness=fine?0:crowded?2.45:1.55;
            RestingPose(scene,actor,mesh,foot,n,hip,ax,face,spine,down,lateral,blend,age,pose,sign,fine&&!distant,distant);
        }
        else
        {
            void Bone(V a,V b,double w,double r,int c,double tip=1)
            {
                if(near)mesh.Round(a,b,ax,w,r,c,tip,fine&&w>=6);
                else mesh.Part(a,b,ax,w,r,c,tip);
            }
            Bone(hip-spine*3,hip+spine*6,7,5,fabric);
            Bone(hip+spine*4,chest,8,7.1,color,1.37);
            Bone(chest,neck,10.8,7.6,armor,.62);
            if(near)
            {
                Bone(hip+spine*3,hip+spine*6,8.5,6.6,dark);
                mesh.Part(chest-face*6-spine*13,chest-face*6+spine,ax,8.8,4.1,fabric,.85);
                mesh.Part(chest+face*6-spine*9,chest+face*6+spine,ax,8.65,3,armor,.92);
                mesh.Part(chest+face*9-spine*5,chest+face*9-spine*3,ax,4,.65,machine?mark:0xFFEACB);
                mesh.Round(neck-spine*2,neck+spine,ax,7.3,7.5,machine?dark:0x9CAFB6,.92);
                if(split)mesh.Round(neck+spine,neck+spine*2,ax,4.7,4.7,joint);
            }
            var head=neck+spine*6;
            V crown=spine, gaze=face;
            if(split)
            {
                head=Toss(scene,foot+n*63,foot+down*44+lateral*(sign*39),age,.74,24,7,out var u);
                double a=u*(5.3+.23*(seed%5));
                crown=(n*Math.Cos(a)+down*Math.Sin(a)).Unit;
                gaze=crown.Cross(lateral);
            }
            Bone(head-crown*6,head+crown*4,6.9,7.4,machine?armor:0xA1B6C7,.92);
            if(near)
            {
                Bone(head+crown*4,head+crown*7,6.35,6.85,machine?armor:0xE2E5D6,.64);
                mesh.Round(head-crown*3,head+crown*1,ax,7.3,7.9,dark);
                mesh.Round(head-crown,head+crown*.45,ax,7.5,8,mark);
                if(split&&age>.73)
                    yield return Shadow(head,down,8.2,10,machine?0x132730:0x6C162B);
                if(fine)
                    mesh.Round(head+crown*6.8,head+crown*7.7,ax,3,3.8,machine?dark:fabric);
                mesh.Part(head+gaze*5-crown*3,head+gaze*5+crown*2,ax,5.8,3.2,dark);
                mesh.Part(head+gaze*8-crown,head+gaze*8+crown*.6,ax,4.1,.64,mark);
            }
            for(int s=-1;s<=1;s+=2)
            {
                bool raised=s==sign;
                V Rest(double a,double b,double h)=>foot+down*a+lateral*(b*s)+n*h;
                V Joint(double a,double b,double h,V target)=>
                    Blend(Rest(a,b,h),target,blend)+n*(Math.Sin(t*Math.PI)*(raised?4:1.75));
                var leg=hip+lateral*(4*s);
                var knee=Joint(1,5,18,Rest(raised?-8:-12,raised?14:7,raised?10:5));
                var ankle=Joint(-2,6,4,Rest(raised?-22:-27,raised?13:10,4));
                Bone(leg,knee,5.25,5.3,fabric,.81);
                if(near)Bone(knee+n*2,knee-n*2,4.6,4.5,armor);
                if(burst&&raised)
                {
                    if(near)Bone(knee,knee-down*1.6,4.6,4.35,joint);
                    knee=Toss(scene,foot+n*16+lateral*(s*6),Rest(-25,40,0),age,.68,35,5,out var u);
                    var a=u*Math.Tau*1.65;
                    ankle=knee+(down*Math.Cos(a)+lateral*Math.Sin(a))*15+n*Math.Sin(u*Math.PI/1.16)*4;
                }
                Bone(knee,ankle,4.75,4.45,machine?0x3D767A:0x566C80,.75);
                if(fine)
                {
                    Bone(leg+(knee-leg)*.59,leg+(knee-leg)*.81,5.25,4.9,dark,.95);
                    Bone(ankle+(knee-ankle)*.19,ankle+(knee-ankle)*.32,4.7,4.55,dark);
                    if(age>.63)yield return Shadow((knee+ankle)*.5,ankle-knee,5.35,14);
                    if(burst&&raised&&age>.7)
                    {
                        Bone(knee,knee+(ankle-knee)*.085,4.9,4.9,joint);
                        yield return Shadow(knee,down,4.4,6.3,machine?0x192832:0x911625);
                    }
                }
                V sole=(ankle-knee).Unit;
                mesh.Part(ankle-sole*3,ankle+sole*5,ax,4.5,4.2,dark,.91);
                if(near)
                {
                    V toe=(lateral*s+n*.26).Unit;
                    mesh.Part(ankle+sole*2,ankle+sole*3.5+toe*5,n,3.4,2.8,dark,.93);
                }
                var shoulder=chest+lateral*(s*10.8)+n*(s*sign*blend*1.8);
                var elbow=Joint(4,14,42,Rest(raised?23:9,raised?23:20,5));
                var wrist=Joint(14,7,48,Rest(raised?35:0,raised?(pose==0?18:28):(pose==2?10:29),4));
                var arm=elbow-shoulder;
                Bone(shoulder,elbow,4.45,4.8,fabric,.71);
                Bone(shoulder-arm*.3,shoulder+arm*.44,6.65,7,armor,1.04);
                if(near)
                {
                    Bone(shoulder-arm*.41,shoulder-arm*.23,5.8,6.4,machine?0x8ECACB:0xE2E5D6,1.13);
                    Bone(shoulder+arm*.37,shoulder+arm*.52,6.9,7.15,dark,.96);
                }
                if(burst||actor.Fragment&&raised)
                {
                    if(near)Bone(elbow,elbow+arm*.14,3.8,3.65,joint);
                    elbow=Toss(scene,foot+n*42+lateral*(s*13),Rest(raised?13:-9,raised?56:42,0),
                        age,raised?.81:.59,raised?27:18,4.5,out var u);
                    double a=(raised?8:11)*u;
                    wrist=elbow+(lateral*(s*Math.Cos(a))+down*Math.Sin(a))*13+n*Math.Sin(u*Math.PI/1.16)*4;
                    if(near)Bone(elbow,elbow+(wrist-elbow)*.14,4.45,4.45,joint);
                }
                Bone(elbow+(wrist-elbow)*.1,wrist,4.4,4.1,fabric,.8);
                Bone(wrist,wrist+(wrist-elbow)*.36,3.7,3.2,dark,.84);
                if(fine)
                {
                    var sleeve=wrist-elbow;
                    Bone(wrist-sleeve*.3,wrist-sleeve*.16,4.3,4.1,machine?armor:0xCDD7DC);
                    Bone(wrist-sleeve*.16,wrist-sleeve*.05,4.3,4.2,dark);
                    if(age>.78)yield return Shadow(elbow+sleeve*.65,sleeve,4.62,12.5);
                    if(burst||actor.Fragment&&raised)
                    {
                        if(age>.8)yield return Shadow(elbow,down,4.5,7,machine?0x192832:0x911625);
                        mesh.Part(elbow+sleeve*.08,elbow-sleeve*.08+n*1.3,ax,1.9,1.8,machine?mark:0xE84039,.67);
                    }
                    if(machine)
                    {
                        var hub=shoulder+n*5;
                        mesh.Round(hub,hub+n*2.7,lateral,4.35,4.35,dark);
                        mesh.Round(hub+n*2.7,hub+n*3,lateral,2.7,2.7,mark);
                    }
                }
            }
        }
        if(near&&age<1)
        {
            if(dissolve)Emit(mesh,foot+n*(t*20+5),t,0x9FE246,9);
            else if(actor.End==EndEffect.Heat)Emit(mesh,hip,age,0xFF6D24,8);
            else if(actor.Fragment||split)
            {
                int count=fine?14:6;
                for(int i=0;i<count;i++)
                {
                    double a=i*2.39+seed;
                    var direction=down*Math.Cos(a)+lateral*Math.Sin(a);
                    double flight=.45+i%5*.111;
                    var u=UnitTime(age/flight);
                    var p=foot+direction*(u*(19+i%6*8))+n*((split?55:33)*(1-u)+u*(1-u)*(66+i*4)+1.2);
                    var edge=(direction*Math.Sin(age*11+i)+n*Math.Cos(age*11+i)).Unit;
                    int tint=machine?(i%3==0?mark:i%3==1?0x568F90:0xFFBD5C):(i%3==0?0x84192B:i%3==1?0xFF4237:0xBD1E38);
                    if(u<1)mesh.Part(p,p+edge*(machine?6.8:4.7),direction.Cross(n),1.8,1.35,tint,.48);
                }
            }
        }
        foreach(var p in mesh.Sorted())
        {
            if(!dissolve||(p.Center-foot).Dot(n)>=t*t*62||p.Color is 0x8EEFFF or 0x9FE246)
                yield return p;
        }
    }

    internal static IEnumerable<Patch> Spray(Impact impact,double age,V eye,int serial)
    {
        if(age<0||age>.43)return Array.Empty<Patch>();
        var m=new Mesh(eye,-5100-serial);
        double seed=impact.Position.X*.38+impact.Position.Y*.15+impact.Time;
        for(int i=0;i<5;i++)
        {
            double a=seed+i*2.4;
            V d=new(Math.Cos(a),Math.Sin(a),0);
            V speed=d*(32+i*13)+Z*(31+i*17);
            var p=impact.Position+speed*age-Z*(age*age*213);
            double size=(.5+.15*i)*(1-.55*age);
            int c=impact.Spark?(i%2==0?0x71FFF4:0xFFCA64):i%2==0?0xFA4348:0xA31831;
            var tail=(speed-Z*(age*426)).Unit;
            m.Part(p,p+tail*(impact.Spark?8:4),Z.Cross(d),size,size,c,.32);
        }
        return m.Sorted();
    }
}
