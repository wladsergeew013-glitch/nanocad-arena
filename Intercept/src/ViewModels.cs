namespace CadDustLab;

// Each panel is projected once, then the cached silhouette follows the camera.
// Units in this local art space are unrelated to the map collision grid.
public static class ViewModels
{
    private sealed record Model(ScreenPolygon[] Panels,V Tip,int Body=0,int Grip=0);
    private const int Ink=0x101A26, Dark=0x1C2838, Mid=0x344658, Edge=0x657A89;
    private const int ArmourColor=0x455664;
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<(string,int,bool,bool,int,bool),Model> Models=new();
    private static Model Select(CombatSnapshot g)
    {
        int phase=g.Weapon.Shape=="rotor"&&g.Recoil>0?(int)(g.Time*32)%5:0;
        var key=(g.Weapon.Id,g.Front.Paint,(g.Modules&Module.Focus)!=0,g.ArcMode,phase,!g.Bomb.Enabled&&g.PlayerTeam==Team.CT);
        return Models.GetOrAdd(key,static k=>{
            var spec=Combat.Kits[k.Item1];
            return Bake(spec with{Color=KitArt.Color(spec,k.Item2)},k.Item3,k.Item4,k.Item5,k.Item6);
        });
    }
    public static void WarmUp()
    {
        foreach(var w in Combat.Catalog)
            Models.GetOrAdd((w.Id,0,false,false,0,false),static k=>Bake(Combat.Kits[k.Item1],false,false,0));
    }

    private static Model Bake(WeaponSpec weapon,bool focus,bool arc,int phase,bool platform=false)
    {
        var panels=new List<ScreenPolygon>(98);
        V offset=new(22,weapon.Shape=="pistol"?7:-15,0);
        void Face(int color,params V[] points)
        {
            // Offset at bake time to leave a clear view of the objective above the sight.
            for(int i=0;i<points.Length;i++)points[i]+=offset;
            panels.Add(new(points,color));
        }
        void Art(int color,params (double x,double y)[] points) =>
            Face(color,points.Select(p=>new V(p.x,p.y,0)).ToArray());
        int Tint(int color,double brightness)
        {
            int Channel(int v)=>Math.Min(255,(int)((v&255)*brightness));
            return Channel(color>>16)<<16|Channel(color>>8)<<8|Channel(color);
        }
        int accent=weapon.Color;
        bool pistol=weapon.Shape=="pistol", scope=weapon.Shape=="sniper";
        bool heavy=weapon.Category==5||weapon.Shape=="shotgun";
        bool shortBody=weapon.Shape=="smg";
        double end=weapon.Shape switch
        {
            "smg"=>2.8, "shotgun"=>3.68, "sniper"=>4.75,
            "machinegun"=>3.5,"rotor"=>4.85,"pulse"=>3.67, _=>3.87
        };
        double width=heavy?79:shortBody?62:68;
        double ox=pistol?-84:shortBody?48:heavy?111:93;
        double oy=pistol?23:heavy?-50:-42;
        V Project(V q)=>new(ox+290*q.X/q.Y,oy+290*q.Z/q.Y,0);
        V P(double x,double y,double z)=>pistol?Project(new V(373+x,z*290,-258+y)):
            Project(new V(430+1.72*x,z*290,-309+1.65*y));
        void Sleeve(bool nearSide)
        {
            if(platform)
            {
                ChassisMount(Art,pistol,nearSide,accent);
                return;
            }
            var mesh=pistol?WorldArt.SoloGauntlet(nearSide):WorldArt.Sleeve(shortBody,width,heavy?71:57,nearSide);
            foreach(var patch in mesh)
                Face(patch.Color,patch.Points.Select(Project).ToArray());
        }

        // A chamfered section in perspective. Only the top, near and left faces can be visible.
        void Shell(double far,double near,double x,double y,double w,double h,int color,double bevel=.22)
        {
            double b=Math.Min(w,h)*bevel;
            V[] Ring(double z) => new[]
            {
                P(x-w+b,y+h,z),P(x+w-b,y+h,z),P(x+w,y+h-b,z),P(x+w,y-h+b,z),
                P(x+w-b,y-h,z),P(x-w+b,y-h,z),P(x-w,y-h+b,z),P(x-w,y+h-b,z)
            };
            var back=Ring(far);
            var front=Ring(near);
            void Side(int a,int b,double light)=>Face(Tint(color,light),back[a],back[b],front[b],front[a]);
            Side(0,1,1.42);
            Side(6,7,.82);
            Side(7,0,1.12);
            Side(5,6,.68);
            Face(Tint(color,.61),front);
        }
        void Stripe(double far,double near,double x,double upper,double lower,int color) =>
            Face(color,P(x,upper,far),P(x,upper,near),P(x,lower,near),P(x,lower,far));
        void Cap(double z,double x,double y,double w,double h,int color) =>
            Face(color,P(x-w,y+h,z),P(x+w,y+h,z),P(x+w,y-h,z),P(x-w,y-h,z));

        if(!pistol&&!platform)
        {
            Art(0x121F2F,(361,-493),(774,-493),(673,-356),(555,-261),(445,-245),(373,-293));
            Art(0x2F4252,(487,-489),(720,-461),(612,-346),(521,-302),(445,-346));
            Art(0x526674,(532,-433),(592,-389),(648,-409),(588,-355),(549,-341),(497,-366));
            Art(Ink,(443,-362),(572,-309),(538,-261),(452,-235),(372,-291));
            Art(0x435564,(460,-356),(564,-313),(550,-299),(442,-341));
            Art(accent,(468,-353),(490,-344),(477,-330),(455,-339));
        }
        if(weapon.Shape=="knife")
        {
            Art(0x6E8999,(309,-242),(140,-65),(162,-135),(278,-271));
            Art(0xDCE8EB,(140,-65),(188,-140),(299,-251),(309,-242));
            Art(0x91E6D9,(140,-65),(162,-135),(278,-271),(259,-237));
            Art(Ink,(248,-262),(309,-204),(333,-224),(275,-283));
            if(platform)
            {
                ChassisMount(Art,true,false,accent);
                ChassisMount(Art,true,true,accent);
                return new(panels.ToArray(),default);
            }
            Art(ArmourColor,(296,-267),(319,-239),(439,-309),(398,-360));
            for(int i=0;i<4;i++)Art(Dark,(304+21*i,-261-12*i),(324+21*i,-244-12*i),
                (345+21*i,-259-12*i),(323+21*i,-283-12*i));
            return new(panels.ToArray(),default);
        }
        Sleeve(false);
        int body=panels.Count;
        if(pistol)
        {
            var endPoint=SidearmArt.Bake(weapon,P,Face)+offset;
            int hand=panels.Count;
            Sleeve(true);
            return new(panels.ToArray(),endPoint,body,hand);
        }
        double front=shortBody?2.54:scope?2.89:3.1;
        V tip=P(0,0,end)+offset;
        Shell(end,end-.23,0,0,38,33,Mid,.58);
        Shell(end-.21,front-.05,0,0,26,24,Dark,.55);
        Shell(end-.08,end-.16,0,0,39,34,accent,.54);
        if(heavy)Shell(end-.28,front-.1,0,-49,36,23,Mid,.55);
        if(weapon.Shape=="rotor")
        {
            for(int i=0;i<6;i++)
            {
                double a=(i+phase/5.0)*Math.PI/3;
                double x=Math.Cos(a)*74,y=Math.Sin(a)*74;
                Shell(4.85,2.52,x,y,23,23,i%2==0?Edge:Mid,.58);
                Shell(4.83,4.62,x,y,26,26,accent,.54);
            }
            Shell(4.15,3.98,0,0,104,104,Dark,.55);
            Shell(3.43,3.32,0,0,105,105,accent,.58);
            Shell(3.31,2.87,0,0,107,107,Mid,.58);
        }
        if(weapon.Shape is "flare" or "acid" or "vapor")
        {
            int rails=weapon.Shape=="vapor"?3:2;
            for(int j=0;j<rails;j++)
            {
                double x=(j-(rails-1)*.5)*104;
                Shell(4,2.41,x,12,43,66,Edge,.5);
                for(int i=0;i<4;i++)Shell(3.91-i*.32,3.81-i*.32,x,12,46,71,accent,.54);
            }
            if(weapon.Shape=="acid")Shell(2.94,1.77,-94,-44,50,75,0x83C445,.65);
            if(weapon.Shape=="flare")Shell(4.05,3.7,0,15,114,88,0xE15631,.53);
        }
        if(weapon.Shape=="pulse")
        {
            Shell(3.8,2.2,0,0,119,100,Mid,.58);
            for(double z=3.67;z>2.32;z-=.42)Shell(z,z-.105,0,0,125,106,accent,.59);
        }
        double middle=1.55;
        Shell(front,middle,0,0,width,heavy?71:57,Dark);
        Shell(front-.04,front-.16,0,0,width+2,57,Edge);
        double surface=-width-3;
        Stripe(front-.15,middle,surface,43,-35,accent);
        Stripe(front-.17,middle,surface,43,35,Tint(accent,1.52));
        Stripe(front-.17,middle,surface,-18,-33,Tint(accent,.48));
        int slots=KitArt.Windows(weapon);
        int crown=KitArt.Crown(weapon);
        bool luminous=weapon.Shape is "flare" or "vapor" or "acid";
        if(luminous)Stripe(front-.15,middle,surface,43,-35,0x597487);
        for(int i=0;i<slots;i++)
        {
            double z=middle+.08+i*(front-middle-.29)/slots;
            double span=(front-middle-.29)*.58/slots;
            Stripe(z+span,z,surface-1,luminous?34:27,luminous?-20:-6,luminous?accent:Ink);
            Stripe(z+span,z,surface-1,0,-3,0x8795A0);
        }
        Shell(front-.22,front-.41,0,81,12,30,Dark);
        Cap(front-.411,0,97,5,7,0xFFE7A0);
        Shell(front-.5,middle,0,61,34,6,Mid);
        for(double z=front-.53;z>middle+.05;z-=.13)
            Shell(z,z-.046,0,72,37,5,0x475763);
        if(heavy||shortBody)
        {
            Shell(1.63,1.13,-13,-100,heavy?80:48,61,Mid);
            Stripe(1.54,1.17,heavy?-94:-62,-80,-98,accent);
        }
        double near=.89;
        Shell(middle+.02,near,0,0,width+7,69,0x3D5063);
        double side=-width-8;
        Stripe(middle,near+.01,side,37,-31,0x203142);
        Stripe(middle,near+.03,side,43,34,Tint(accent,1.34));
        Stripe(middle-.03,near+.13,side,-21,-28,accent);
        for(int i=0;i<3;i++)
        {
            double z=near+.046+i*.055;
            Stripe(z+.029,z,side,24,-8,0x72838D);
        }
        // Enamel panels and inset status bars share the same perspective.
        if(weapon.Shape=="rifle")
        {
            Shell(1.52,1.14,side-4,2,9,47,Tint(accent,.91),.54);
            Stripe(1.48,1.15,side-14,35,31,Tint(accent,1.73));
            Stripe(1.48,1.15,side-14,-28,-35,Tint(accent,.59));
            double mark=side-15;
            for(int i=0;i<2;i++)
            {
                double d=1.44-i*.1;
                Face(0xFFE7AF,P(mark,15,d),P(mark,15,d-.051),P(mark,-13,d-.115),P(mark,-13,d-.061));
            }
            Shell(1.64,1.54,side+1,2,12,52,0x1C2C41,.55);
            Cap(1.536,side-4,28,4,8,0xFFD27B);
            Cap(1.536,side-4,4,4,8,0xE7874A);
        }
        if(weapon.Shape is "rifle" or "smg")
        {
            // Painted upper fairing and the same top strip as the inventory card.
            Shell(1.54,1.008,0,54,width+6,15,Tint(accent,.84),.6);
            Stripe(1.54,1.01,side-1,49,39,crown);
            if(weapon.Id is "vesper" or "kite")
            {
                Shell(2.69,1.12,-29,81,18,8,crown,.44);
                Cap(1.111,-29,81,11,3,Tint(crown,1.34));
            }
        }
        Shell(1.52,1.04,0,74,40,9,Dark);
        if(scope)
        {
            Shell(2.2,1.9,0,139,70,64,Mid,.59);
            Shell(1.95,1.14,0,139,50,50,Dark,.58);
            Shell(1.56,1.42,0,139,59,59,accent,.59);
            Shell(1.35,1.025,0,139,78,78,Mid,.59);
            Shell(1.055,.99,0,139,72,72,Ink,.59);
            for(int i=0;i<3;i++)
            {
                double r=60-i*8;
                Face(new[]{0x344759,0x16283A,0x23505E}[i],Enumerable.Range(0,16).Select(n=>
                    P(Math.Cos(n*Math.PI/8)*r,139+Math.Sin(n*Math.PI/8)*r,.99)).ToArray());
            }
            Face(0x90DAD8,P(-34,161,.99),P(-18,175,.99),P(16,177,.99),P(-21,157,.99));
        }
        else if(focus)
        {
            // Open holographic frame with an unobstructed centre.
            double z=shortBody?1.43:1.19;
            Shell(z+.36,z,0,87,53,12,Mid);
            Shell(z+.15,z,-45,122,9,33,Mid);
            Shell(z+.15,z,45,122,9,33,Mid);
            Shell(z+.15,z,0,157,49,9,Mid);
            Cap(z,-43,137,3,11,accent);
            Cap(z,43,137,3,11,accent);
            Cap(z,0,125,3,3,0xFF604B);
        }
        else
        {
            double rise=shortBody?10:17;
            for(int s=-1;s<=1;s+=2)
            {
                Shell(1.42,1.27,s*29,78+rise,10,rise,0x566C80,.42);
                Cap(1.267,s*29,73+rise*2,4,3,0xF6DB8E);
            }
            Stripe(1.28,1.05,-39,82,79,0x94A9B2);
        }
        Shell(near+.015,.72,0,-18,72,76,Dark);
        Cap(.72,0,24,48,13,Ink);
        for(int i=0;i<4;i++)Cap(.72,-33+22*i,24,7,4,i==3?accent:0x80DFD2);
        // Class silhouettes and individual paint marks, baked once per model.
        if(shortBody)
        {
            Shell(1.7,1.35,-82,-14,23,53,accent,.54);
            Cap(1.35,-82,4,15,12,Ink);
            for(int i=0;i<3;i++)Cap(1.35,-94+i*11,4,3,7,0xC8FFE5);
        }
        if(weapon.Shape=="shotgun")
        {
            Shell(2.94,1.84,-67,22,18,24,accent,.54);
            for(int i=0;i<4;i++)Shell(2.72-i*.19,2.67-i*.19,-67,22,21,26,Dark);
        }
        if(weapon.Shape=="machinegun")
        {
            Shell(1.65,1.24,-97,-39,45,63,Mid,.36);
            for(int i=0;i<4;i++)Cap(1.23,-125+i*16,-24,5,21,0xDF9F51);
        }
        if(weapon.Shape=="rifle")
        {
            int rank=weapon.MenuSlot;
            for(int i=0;i<rank;i++)Cap(.72,-37+i*12,-8,3,10,accent);
            if(weapon.Id=="aug")
            {
                Shell(1.23,.94,-83,9,21,42,0x6E899F,.44);
                Stripe(1.23,.95,-105,19,7,0xC6E5D6);
            }
            if(rank==2)Shell(2.6,1.84,-69,50,12,29,accent,.56);
            if(rank>=3)Shell(2.7,2.33,0,85,27,15,accent,.4);
        }
        if(focus&&pistol)
        {
            Shell(1.27,1.09,-36,101,7,30,Mid);
            Shell(1.27,1.09,36,101,7,30,Mid);
            Shell(1.27,1.09,0,131,41,7,Mid);
            Cap(1.085,0,101,3,3,0xFF6754);
        }
        if(weapon.Shape=="pulse")
        {
            Shell(2.85,1.09,-65,24,55,71,accent,.5);
            for(int i=0;i<slots;i++)
            {
                double d=1.16+i*.32;
                Stripe(d+.13,d,-121,72,-25,Ink);
                Stripe(d+.13,d,-122,49,27,0xC1B5FF);
            }
            Shell(1.13,1.03,-65,24,59,74,0xABC0CE,.46);
        }
        if(weapon.Shape=="rotor")
        {
            Shell(1.71,1.1,-74,7,56,71,Dark,.56);
            Cap(1.1,-78,9,40,47,accent);Cap(1.1,-78,9,33,39,Mid);
            for(int i=0;i<6;i++)
            {
                double a=i*Math.PI/3;
                Cap(1.095,-78+Math.Cos(a)*21,9+Math.Sin(a)*26,6,6,0xFFC868);
            }
        }
        if(arc)
        {
            Shell(2.84,1.32,-91,-35,47,48,Mid,.55);
            for(double z=2.79;z>1.38;z-=.31)Shell(z,z-.065,-91,-35,51,53,0x54E2E0,.56);
            Cap(1.32,-91,-35,30,26,Dark);
            Cap(1.32,-91,-35,17,14,0x8BFFF7);
        }
        if(weapon.Id=="kite")
        {
            Shell(2.5,1.82,-74,26,10,35,accent,.58);
            for(int i=0;i<3;i++)Cap(1.81,-74,10+i*16,6,3,0xFFF2AC);
        }
        int grip=panels.Count;
        Sleeve(true);
        return new(panels.ToArray(),tip,body,grip);
    }

    // Front and rear halves of one forearm shell. Baked once in camera
    // space so the centre module keeps the loadout paint and its animation.
    private delegate void PaintTile(int color,params (double x,double y)[] vertices);
    private static void ChassisMount(PaintTile tile,bool small,bool front,int accent)
    {
        const int basecoat=0x20344E,teal=0x257982,ivory=0xB4D3D7,light=0x76FFF1;
        double x0=small?283:368,y0=small?-253:-243;
        void Panel(int color,params (double x,double y)[] points)
        {
            for(int i=0;i<points.Length;i++)points[i]=(points[i].x+x0,points[i].y+y0);
            tile(color,points);
        }
        if(!front)
        {
            Panel(Ink,(-46,-48),(77,18),(176,-7),(416,-237),(99,-244));
            Panel(Edge,(69,-22),(137,-21),(357,-244),(252,-244));
            Panel(teal,(123,1),(182,-18),(399,-216),(338,-216));
            Panel(light,(163,-20),(176,-24),(370,-211),(349,-201));
            Panel(basecoat,(138,-24),(165,-46),(311,-218),(252,-217));
            return;
        }
        Panel(Ink,(-76,-17),(-17,-28),(66,-93),(138,-222),(6,-221),(-77,-100));
        Panel(teal,(-71,-25),(-35,-34),(15,-82),(31,-153),(-57,-82));
        Panel(light,(-65,-36),(-53,-38),(-8,-86),(-15,-96));
        Panel(0x5D8296,(-69,-75),(6,-150),(121,-239),(10,-240),(-58,-135));
        Panel(basecoat,(-69,-75),(-58,-135),(10,-240),(-10,-240),(-86,-119));
        Panel(basecoat,(-39,-45),(12,-56),(97,-135),(154,-237),(87,-239),(15,-165));
        Panel(0x467280,(-32,-56),(-6,-66),(63,-150),(27,-140));
        Panel(0x1A2C44,(-91,-85),(-41,-55),(67,-114),(125,-231),(11,-219),(-88,-148));
        Panel(ivory,(-84,-85),(-43,-65),(21,-95),(43,-125),(-36,-108));
        Panel(0x537083,(-84,-85),(-36,-108),(-5,-181),(-81,-143));
        Panel(teal,(-30,-112),(45,-132),(106,-217),(4,-196));
        Panel(0x85AFB6,(-87,-128),(-11,-167),(8,-204),(-17,-204),(-78,-160));
        Panel(accent,(-80,-137),(-8,-177),(-6,-185),(-81,-147));
        // Concentric ceramic bearing and a split illuminated status ring.
        void Ring(double radius,int c)
        {
            var poly=new (double,double)[10];
            for(int i=0;i<10;i++)
            {
                double a=(i+.5)*Math.PI/5;
                poly[i]=(-17+radius*Math.Cos(a),-100+radius*Math.Sin(a));
            }
            Panel(c,poly);
        }
        Ring(39,Ink);Ring(35,0x53758E);Ring(29,basecoat);Ring(23,light);
        Ring(20,Ink);Ring(13,teal);
        Panel(0xD6FFFE,(-23,-98),(-17,-90),(-11,-98),(-17,-108));
        for(int i=0;i<3;i++)
        {
            var u=37+i*12;var v=-148-i*5;
            Panel(light,(u,v),(u+6,v-2),(u+16,v-19),(u+9,v-17));
        }
    }

    private static void AddPanel(List<ScreenPolygon> output,ScreenPolygon panel)
    {
        int below=0;
        foreach(var p in panel.Points)if(p.Y < -450)below++;
        if(below==0){output.Add(panel);return;}
        if(below==panel.Points.Length)return;
        var points=new List<V>(panel.Points.Length+2);
        V previous=panel.Points[^1];
        foreach(var p in panel.Points)
        {
            if((previous.Y < -450)!=(p.Y < -450))
                points.Add(previous+(p-previous)*((-450-previous.Y)/(p.Y-previous.Y)));
            if(p.Y >= -450)points.Add(p);
            previous=p;
        }
        if(points.Count>=3)output.Add(new(points.ToArray(),panel.Color));
    }

    public static void Draw(List<ScreenPolygon> shapes,CombatSnapshot game)
    {
        if(!game.Dead&&game.Pilot.Suit==3){WorldArt.EdgeView(shapes,game);return;}
        if(game.Dead || game.Hidden || (game.Scoped && game.Weapon.Shape=="sniper"))return;
        if(game.Scoped)
        {
            // Centre the near view and keep the target visible through the window.
            int accent=(!game.Bomb.Enabled&&game.PlayerTeam==Team.CT)||game.Modules.HasFlag(Module.Focus)?0x6CFFE0:KitArt.Color(game.Weapon,game.Front.Paint);
            double offset=game.Recoil*15;
            void Panel(int color,params (int x,int y)[] p)=>shapes.Add(new(p.Select(v=>new V(v.x,v.y+offset,0)).ToArray(),color));
            bool compact=game.Weapon.Shape is "pistol" or "smg";
            int span=compact?109:game.Weapon.Shape=="machinegun"?230:166;
            Panel(Ink,(-span-21,-450),(-96,-126),(96,-126),(span+21,-450));
            Panel(Dark,(-span,-466),(-93,-114),(93,-114),(span,-466));
            Panel(Mid,(-138,-466),(-80,-128),(80,-128),(138,-466));
            Panel(Ink,(-77,-430),(-62,-134),(62,-134),(77,-430));
            Panel(accent,(-84,-173),(84,-173),(85,-186),(-85,-186));
            bool window=game.Modules.HasFlag(Module.Focus);
            foreach(int side in new[]{-1,1})
            {
                Panel(Edge,(side*65,-126),(side*89,-126),(side*89,window?63:-24),(side*65,window?63:-24));
                Panel(accent,(side*65,-77),(side*76,-77),(side*76,-51),(side*65,-51));
            }
            if(window)Panel(Mid,(-89,63),(89,63),(89,78),(-89,78));
            foreach(int k in new[]{-1,1})
            {
                Panel(Mid,(k*65,-127),(k*54,-108),(k*54,-85),(k*65,-71));
                Panel(Ink,(k*65,-96),(k*54,-84),(k*54,-68),(k*65,-55));
                Panel(Edge,(k*70,-196),(k*88,-196),(k*106,-399),(k*87,-399));
                for(int i=0;i<4;i++)
                {
                    int y=-220-i*31;
                    Panel(0x52667A,(k*50,y),(k*70,y),(k*72,y-11),(k*52,y-11));
                }
            }
            Panel(0x223447,(-43,-240),(43,-240),(52,-353),(-52,-353));
            for(int i=0;i<5;i++)
            {
                int x=-32+i*14;
                Panel(i*game.Weapon.Magazine<game.Ammo*5?0x83E9DA:Dark,(x,-262),(x+9,-262),(x+9,-273),(x,-273));
            }
            Panel(0xFF6453,(-3,0),(0,3),(3,0),(0,-3));
            return;
        }
        var model=Select(game);
        double shift=game.Shift is >0 and <1?Math.Sin(game.Shift*Math.PI):0;
        double speed=Math.Min(1,game.MoveSpeed/180);
        double phase=game.WalkPhase*2*Math.PI;
        double reload=Math.Sin(Math.PI*game.Reload);
        double tilt=reload*.32+game.Recoil*.027;
        double cos=Math.Cos(tilt),sin=Math.Sin(tilt);
        double dx=Math.Sin(phase)*6*speed+game.Recoil*9-reload*96;
        double dy=Math.Abs(Math.Cos(phase))*6*speed+game.Recoil*16-reload*120-(game.Sprint?58:0);
        V Move(V p) => new((p.X-330)*cos-(p.Y+300)*sin+330+dx,
            (p.X-330)*sin+(p.Y+300)*cos-300+dy,0);
        if(game.Weapon.Shape=="flare"&&game.Streams.Length>0&&game.Streams.Any(j=>j.Source==game.Viewer))
        {
            V p=Move(model.Tip);
            double h=11+4*Math.Sin(game.Time*17);
            shapes.Add(new(new[]{p+new V(-46,24,0),p+new V(-8,h,0),p+new V(16,3,0),p+new V(-8,-h,0)},0xFF832A));
            shapes.Add(new(new[]{p+new V(-27,13,0),p+new V(-5,h*.65,0),p+new V(12,1,0),p+new V(-8,-h*.6,0)},0xFFF7AC));
        }
        else if(game.Flash && game.Weapon.Shape!="knife")
        {
            V tip=Move(model.Tip);
            shapes.Add(new(new[]{tip+new V(-65,31,0),tip+new V(-13,19,0),tip+new V(-9,41,0),
                tip+new V(22,-6,0),tip+new V(-27,-22,0),tip+new V(-17,0,0)},0xFFC368));
        }
        if(shift==0 && speed==0 && game.Recoil==0 && reload==0 && !game.Sprint)
        {
            foreach(var panel in model.Panels)AddPanel(shapes,panel);
            return;
        }
        for(int index=0;index<model.Panels.Length;index++)
        {
            var panel=model.Panels[index];
            V split=default;
            if(shift>0&&index>=model.Body&&index<model.Grip)
            {
                var anchor=panel.Points[0];
                split=new V((anchor.X-290)*.33,anchor.Y>-.69*anchor.X?68:-47,0)*shift;
                if(index%6==0)
                {
                    var q=Move(anchor)+split;
                    PortHud.Box(shapes,q.X,q.Y,11,2,0x79F4F2);
                }
            }
            var points=new V[panel.Points.Length];
            for(int i=0;i<points.Length;i++)points[i]=Move(panel.Points[i])+split;
            AddPanel(shapes,new(points,panel.Color));
        }
    }
}
