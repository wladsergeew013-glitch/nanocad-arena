namespace CadDustLab;

// Pose and view selection only happen once per actor. Mesh projection, shading
// and surface ordering are baked at startup, outside nanoCAD's draw callback.
public static class ActorSlides
{
    private readonly record struct Facet(V[] Points, int Color, int Level,bool IsProp);
    private const int Directions = 16, Poses = 9;
    private const int Band = -1, Jacket = -2, Highlight = -3, Lens = -4, Accent=-5, Sensor=-6;
    private const int Cloth = 0x253448, Armour = 0x384A60, Rubber = 0x111C2C;
    private static readonly Facet[][] Cache = Enumerable.Range(0, Directions * Poses * 2)
        .Select(i => Bake(i % Directions, i / Directions % Poses, i >= Directions * Poses)).ToArray();
    public static (double Left,double Bottom,double Right,double Top) Bounds => (-56,-4,56,78);
    public static int FrameCount => Cache.Length;
    public static void WarmUp() => _ = Cache.Length;

    private static Facet[] Bake(int direction, int pose, bool tide)
    {
        double angle = direction * (2 * Math.PI / Directions);
        double lateral = Math.Sin(angle), facing = -Math.Cos(angle);
        double phase = pose == 0 ? 0 : (pose - 1) * Math.PI / 4;
        double stride = pose == 0 ? .48 * Math.Sign(lateral) : Math.Sin(phase);
        double bob = pose == 0 ? 0 : 1.7 * Math.Abs(Math.Cos(phase));
        double shoulder = tide ? 12 : 13;
        double head = 1.9 * lateral;
        var result = new List<Facet>(78);bool isProp=false;
        void Polygon(int color, int level, params (double x,double y)[] points)
        {
            result.Add(new(points.Select(p => new V(p.x,p.y,0)).ToArray(),color,level,isProp));
        }
        void Plate(double x,double y,double w,double h,int color,int level=0,double bevel=.22)
        {
            if(Math.Min(w,h)<2 || level==2)
            {
                Polygon(color,level,(x-w,y-h),(x+w,y-h),(x+w,y+h),(x-w,y+h));
                return;
            }
            double b=Math.Min(w,h)*bevel;
            Polygon(color,level,(x-w+b,y-h),(x+w-b,y-h),(x+w,y-h+b),(x+w,y+h-b),
                (x+w-b,y+h),(x-w+b,y+h),(x-w,y+h-b),(x-w,y-h+b));
        }
        void Limb(double x1,double y1,double x2,double y2,double first,double last,int color)
        {
            var axis = new V(y1-y2,x2-x1,0).Unit;
            double u=axis.X, v=axis.Y;
            Polygon(color,0,(x1+u*first,y1+v*first),(x2+u*last,y2+v*last),
                (x2-u*last,y2-v*last),(x1-u*first,y1-v*first));
            Polygon(Armour,1,(x1+u*first,y1+v*first),(x2+u*last,y2+v*last),
                (x2+u*last*.38,y2+v*last*.38),(x1+u*first*.38,y1+v*first*.38));
        }

        if(tide)
        {
            double hullY=52-bob;
            for(int s=-1;s<=1;s+=2)
            {
                double knee=s*10+lateral*(6+4*s*stride),toe=s*9+lateral*12*s*stride;
                double lift=pose==0?0:Math.Max(0,s*Math.Cos(phase))*6;
                Limb(s*6,34-bob,knee,22,4.7,3.8,Jacket);
                Limb(knee,22,toe-lateral*5,10+lift,3.4,1.9,Armour);
                Limb(toe-lateral*5,10+lift,toe,3+lift,1.5,2.4,Rubber);
                Plate(toe,3+lift,5,2.6,0xBEDCE4);Plate(knee,22,3.7,3.7,Rubber);
                Limb(s*6,hullY,s*15,hullY+15,2.4,1.8,Rubber);
                Limb(s*15,hullY+15,s*20,hullY+8,2.6,1,Highlight);
                Limb(s*13,hullY+2,s*17,hullY-10,3.7,2.9,Armour);
                Plate(s*13,hullY+2,5,5,Jacket);
                Limb(s*17,hullY-10,s*11+lateral*16,hullY-3,3.6,3.2,Jacket);
            }
            Plate(0,37-bob,6,5,Rubber);Plate(0,42-bob,6,1.45,Lens);
            Plate(0,hullY,12,10,Jacket,0,.53);
            Plate(head,hullY+13,8.5,8,0xBEDCE4,0,.55);
            Plate(head,hullY+12,7,6,Rubber,0,.5);
            if(facing>-.1)Plate(head+lateral*4,hullY+12,4,4,Lens,0,.5);
            else Plate(head,hullY,7,1.6,Lens);
            isProp=true;Limb(11+lateral*12,hullY-3,10+lateral*27,hullY-1,4.7,3.2,Rubber);
            Plate(10+lateral*24,hullY-1,2,3,Accent);
            return result.ToArray();
        }
        int far = lateral >= 0 ? 1 : -1;
        foreach (int side in new[] {far,-far})
        {
            double hip=side*(4.4+Math.Abs(facing)*.7);
            double bend=side*stride;
            double knee=side*(2.2+4*Math.Abs(facing))+lateral*(4+7*bend);
            double foot=side*(5.8*Math.Abs(facing)+2.4)+lateral*(12*bend-2);
            double lift=pose==0 ? 0 : Math.Max(0,side*Math.Cos(phase))*5;
            double shin=18.5+lift-bob;
            Limb(hip,34-bob,knee,shin,5.25,4,Cloth);
            Limb(knee,shin,foot,4+lift,3.8,3.1,Cloth);
            Plate(knee,shin,4.2,4.6,Rubber);
            Plate(knee+.25,shin+.65,3.45,3.1,0x4C5F70,1);
            Plate(knee-.3,shin+2.6,2.4,.42,0x93A5AB,2);
            Plate(foot,5+lift,3.95,3.2,0x192737);
            Plate(foot+lateral*1.6,2.5+lift,4.3+Math.Abs(lateral)*1.5,2.5,Rubber);
            Plate(foot+lateral*1.6,1+lift,4.1+Math.Abs(lateral)*1.5,.7,0x435467,1);
        }

        double torso=9.4+1.6*Math.Abs(facing), top=55-bob;
        double pack=-lateral*7.6;
        void Pack()
        {
            Plate(pack,top-9,7.8,10.6,Rubber);
            Plate(pack,top-8,6.8,9.3,Armour,1);
            Plate(pack,top-5,5.8,4.1,Cloth,1);
            Plate(pack,top-4,4,.85,Highlight,1);
            for(int i=0;i<3;i++)Plate(pack,top-10-1.6*i,3.9,.36,Rubber,2);
        }
        void Arm(int side)
        {
            double x=side*shoulder*(.6+.4*Math.Abs(facing));
            double elbow=x*1.18+lateral*3, hand=lateral*(side<0?16:9)+side*2.7;
            Limb(x,top-2,elbow,top-12,4.4,3.4,Cloth);
            Plate(x,top-3,4.4,4.6,Jacket);
            Plate(x,top-2.1,3.9,1.9,Highlight,1);
            Plate(x,top-5.2,4,1.05,Band);
            if(!tide)
            {
                Plate(x,top-3,6.6,6.5,Rubber);
                Plate(x,top-1,6.3,5.8,Jacket);
                Plate(x,top+3,4.8,1.25,0xBDCDD1);
            }
            Plate(elbow,top-11,3.7,3.6,Rubber,1);
            Limb(elbow,top-12,hand,top-6,3.4,2.85,Cloth);
            Plate(hand,top-5.4,3.3,3.4,Rubber);
            Plate(hand-.3,top-4.1,2.7,.83,0x6C7E81,2);
        }
        void Prop()
        {
            isProp=true;
            double sign=lateral<0?-1:1;
            double extent=5+Math.Abs(lateral)*27;
            double gx=lateral*4;
            double X(double fraction) => gx+sign*extent*fraction;
            int casing=Accent;
            Plate(X(.54),top-3.1,extent*.49,1.25,0x0B1421);
            Plate(X(.32),top-3.7,extent*.36+1.6,2.8,Rubber);
            Plate(X(.48),top-2.95,extent*.24+1,1.9,casing,0);
            Plate(X(.32),top-1.15,extent*.37, .44,0xA9BCC3,1);
            Plate(X(.12),top+.05,2.5,1.8,0x101923,1);
            Plate(X(.12),top+.53,1.15,.62,Lens,1);
            Plate(X(.97),top-3.1,2.45,1.8,0x111C27);
            Plate(X(1.02),top-3.1,1,.92,0x57687B,1);
            if(Math.Abs(lateral)>.3)
            {
                Polygon(0x162231,0,(X(.19),top-5),(X(.4),top-5),(X(.33),top-12),(X(.15),top-11));
                for(int i=0;i<3;i++)Plate(X(.43+i*.09),top-3,.62,.86,0x172836,2);
            }
            isProp=false;
        }
        if(facing<-.45)Prop();
        if(facing>=0)Pack();
        if(!tide)
        {
            Plate(pack,top-4,9,13,Armour);
            Plate(0,top+3,10,3.5,0x77919C);
        }
        Arm(far);
        Polygon(Cloth,0,(-9,30-bob),(9,30-bob),(torso+1,top-3),(7,top+2),(-7,top+2),(-torso-1,top-3));
        Plate(0,top-10,torso-1,10.4,Jacket);
        Polygon(Armour,1,(-torso+2,top-5),(-4,top),(5,top),(torso-2,top-5),
            (torso-4,top-14),(0,top-17),(-torso+4,top-14));
        Plate(0,top-7,4.6,1.3,Highlight,1);
        Plate(0,top-7,2.8,.46,0xF9EBD7,2);
        Plate(0,top-22,10,2.2,Rubber);
        for(int i=-1;i<=1;i++)
        {
            Plate(5.4*i,top-17,2.35,3.7,0x1B2B3E,1);
            Plate(5.4*i,top-15.3,2.05,1.45,0x526074,2);
        }
        if(facing<0)Pack();
        if(facing>=-.45)Prop();
        else if(Math.Abs(lateral)<.39)
        {
            Plate(-8,top-5,1.3,8.5,Rubber,1);
            Plate(-8,top+3,1.3,1.3,Highlight,1);
        }
        Arm(-far);

        Plate(head,top+2,5.2,3.4,Rubber);
        Plate(head,top+8.8,6.35,7.45,0x101C29);
        Plate(head,top+12.1,6.95,5.6,tide?0x38596B:0x514339,0,.65);
        Polygon(tide?0x668594:0xB88A5C,1,(head-6.7,top+13),(head-3,top+17.6),
            (head+2.3,top+17.6),(head+5.9,top+14.7),(head+.3,top+15.3));
        Plate(head,top+12.2,7.25,1.1,tide?0x223342:0x302C2D);
        if(tide)Plate(head-4,top+17,1.05,2.4,0x22384C,1);
        else Plate(head+.5,top+15,2.35,2.3,Armour,1);
        if(facing>-.15)
        {
            double visor=head+lateral*2.2, w=3.6+Math.Max(0,facing)*2.1;
            Polygon(Lens,0,(visor-w,top+11),(visor+w,top+11),(visor+w-.9,top+7.7),
                (visor+.3,top+7.1),(visor-w+1,top+8));
            Plate(visor-.4,top+10.2,w-.9,.43,0xF8FFE5,1);
            Plate(visor+.2,top+4.4,3.5,2.5,0x334557,1);
            for(int i=-1;i<=1;i++)Plate(visor+i*1.45,top+4.3,.32,1.35,Rubber,2);
        }
        else
        {
            Plate(head,top+9,4.5,2.15,Armour,1);
            Plate(head,top+9,2.8,.72,Highlight,1);
        }
        Plate(head-5.5*Math.Sign(lateral+.01),top+7.8,1.8,3.2,0x182737,1);
        Plate(head-5.5*Math.Sign(lateral+.01),top+8,1,1.7,Armour,2);
        if(tide)
        {
            Plate(head,top+15,4,3.8,Sensor);
            Plate(head+lateral*3,top+9,2,2,Sensor);
            Plate(0,top-9,2.4,2.4,Sensor);
        }
        return result.ToArray();
    }

    public static IEnumerable<Patch> Draw(ActorView actor,V eye,V right,int? outlineColor=null,GeometryScratch? scratch=null,bool demolition=false)
    {
        V delta=actor.Eye-eye;
        double angle=actor.Heading-Math.Atan2(delta.X,delta.Y);
        int heading=((int)Math.Round(angle*Directions/(2*Math.PI))%Directions+Directions)%Directions;
        int pose=actor.Speed<8||actor.Fall>0?0:1+(int)(actor.WalkPhase*8)%8;
        var facets=Cache[((actor.IsCt&&!demolition?Poses:0)+pose)*Directions+heading];
        int level=delta.Dot(delta) switch { > 260000=>0, > 76000=>1, _=>2 };
        V feet=actor.Eye-new V(0,0,64);
        double tilt=actor.Fall*Math.PI/2, c=Math.Cos(tilt), s=Math.Sin(tilt);
        var kit=actor.Model;
        (double length,double height)=kit.Shape switch{
            "sniper"=>(1.38,.86),"machinegun"=>(1.16,1.66),"shotgun"=>(1.09,1.22),
            "smg"=>(.87,1.22),"pistol"=>(.71,.76),_=>(1d,1d)};
        foreach(var facet in facets)
        {
            if(facet.Level>level||actor.Suit==3&&facet.IsProp)continue;
            int color=facet.Color switch
            {
                Accent=>kit.Color,Sensor=>0xA6FFF6,
                Jacket=>actor.Hit?0xFFE6A5:actor.Suit==3?0x30435F:demolition?(actor.IsCt?0x316D92:0xBA5F3F):actor.IsCt?0x168492:0xBB4934,
                Highlight=>actor.IsCt&&demolition?0x69A8CB:actor.IsCt?0x49C3C1:0xFA8050,
                Lens=>actor.IsCt&&demolition?0x8DE4F0:actor.IsCt?0x77FFE7:0xFFBD54,
                Band=>outlineColor??(actor.IsCt?0x9DE6D7:0xFCA26D),
                _=>facet.Color
            };
            var points=scratch?.Vertices(facet.Points.Length)??new V[facet.Points.Length];
            for(int i=0;i<points.Length;i++)
            {
                var p=facet.Points[i];
                if(facet.IsProp)p=new V(p.X*length,51+(p.Y-51)*height,0);
                points[i]=feet+right*(p.X*c+(p.Y-35)*s)+new V(0,0,p.Y*c+(19-p.X)*s);
            }
            yield return new Patch(points,color,FaceId:-2000-actor.Id);
        }
    }
}
