namespace CadDustLab;

// Each panel is projected once, then the cached silhouette follows the camera.
// Units in this local art space are unrelated to the map collision grid.
public static class ViewModels
{
    private sealed record Model(ScreenPolygon[] Panels,V Tip);
    private const int Ink=0x101A26, Dark=0x1C2838, Mid=0x344658, Edge=0x657A89;
    private const int ArmourColor=0x455664;
    private static readonly Dictionary<string,Model> Models=Combat.Catalog.ToDictionary(w=>w.Id,Bake);
    public static void WarmUp() => _=Models.Count;

    private static Model Bake(WeaponSpec weapon)
    {
        var panels=new List<ScreenPolygon>(98);
        void Face(int color,params V[] points)
        {
            // Offset at bake time to leave a clear view of the objective above the sight.
            for(int i=0;i<points.Length;i++)points[i]+=new V(22,-39,0);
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
        bool heavy=weapon.Shape is "machinegun" or "shotgun";
        bool shortBody=weapon.Shape=="smg";
        double cx=pistol?406:430;
        double cy=pistol?-292:-309;
        double end=weapon.Shape switch
        {
            "pistol"=>1.98, "smg"=>2.8, "shotgun"=>3.68, "sniper"=>4.75,
            "machinegun"=>3.5, _=>3.87
        };
        double width=pistol?47:heavy?79:shortBody?62:68;
        V P(double x,double y,double z)=>new((cx+x)/z-43,(cy+y)/z+12,0);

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

        // Both gauntlets use separate shadow, cloth and illuminated hard-shell panels.
        Art(0x121F2F,(361,-493),(774,-493),(673,-356),(555,-261),(445,-245),(373,-293));
        Art(0x2F4252,(487,-489),(720,-461),(612,-346),(521,-302),(445,-346));
        Art(0x526674,(532,-433),(592,-389),(648,-409),(588,-355),(549,-341),(497,-366));
        Art(Ink,(443,-362),(572,-309),(538,-261),(452,-235),(372,-291));
        Art(0x435564,(460,-356),(564,-313),(550,-299),(442,-341));
        Art(accent,(468,-353),(490,-344),(477,-330),(455,-339));
        if(weapon.Shape=="knife")
        {
            Art(0x6E8999,(309,-242),(140,-65),(162,-135),(278,-271));
            Art(0xDCE8EB,(140,-65),(188,-140),(299,-251),(309,-242));
            Art(0x91E6D9,(140,-65),(162,-135),(278,-271),(259,-237));
            Art(Ink,(248,-262),(309,-204),(333,-224),(275,-283));
            Art(ArmourColor,(296,-267),(319,-239),(439,-309),(398,-360));
            for(int i=0;i<4;i++)Art(Dark,(304+21*i,-261-12*i),(324+21*i,-244-12*i),
                (345+21*i,-259-12*i),(323+21*i,-283-12*i));
            return new(panels.ToArray(),default);
        }
        if(!pistol)
        {
            Art(Ink,(-38,-492),(209,-495),(276,-307),(249,-252),(197,-236),(144,-273));
            Art(0x334A5B,(-21,-469),(94,-482),(192,-315),(151,-282));
            Art(0x577080,(28,-427),(68,-410),(173,-287),(153,-281));
            Art(Dark,(80,-372),(187,-421),(216,-386),(106,-329));
            Art(0x647986,(102,-346),(201,-396),(214,-380),(117,-327));
            Art(accent,(120,-347),(153,-363),(162,-351),(130,-333));
            Art(Ink,(121,-310),(202,-356),(278,-301),(283,-227),(230,-194),(169,-222));
            Art(0x354956,(136,-302),(186,-329),(246,-292),(226,-243),(174,-241));
            Art(0x516673,(153,-287),(186,-306),(217,-286),(202,-260),(173,-257));
            Art(Dark,(155,-268),(184,-281),(206,-264),(196,-252),(165,-250));
        }
        double front=pistol?1.77:shortBody?2.54:scope?2.89:3.1;
        V tip=P(0,0,end)+new V(22,-39,0);
        Shell(end,end-.23,0,0,pistol?31:38,pistol?27:33,Mid,.58);
        Shell(end-.21,front-.05,0,0,26,24,Dark,.55);
        if(!pistol)
        {
            Shell(end-.08,end-.16,0,0,39,34,accent,.54);
            if(heavy)Shell(end-.28,front-.1,0,-49,36,23,Mid,.55);
        }
        double middle=pistol?1.05:1.55;
        Shell(front,middle,0,0,width,heavy?71:57,Dark);
        Shell(front-.04,front-.16,0,0,width+2,57,Edge);
        double surface=-width-3;
        Stripe(front-.15,middle,surface,43,-35,accent);
        Stripe(front-.17,middle,surface,43,35,Tint(accent,1.52));
        Stripe(front-.17,middle,surface,-18,-33,Tint(accent,.48));
        int slots=pistol?4:shortBody?6:9;
        for(int i=0;i<slots;i++)
        {
            double z=middle+.08+i*(front-middle-.29)/slots;
            double span=(front-middle-.29)*.58/slots;
            Stripe(z+span,z,surface-1,24,-3,Ink);
            Stripe(z+span,z,surface-1,0,-3,0x8795A0);
        }
        if(!pistol)
        {
            Shell(front-.22,front-.41,0,81,12,30,Dark);
            Cap(front-.411,0,97,5,7,0xFFE7A0);
            Shell(front-.5,middle,0,61,34,6,Mid);
            for(double z=front-.53;z>middle+.05;z-=.13)
                Shell(z,z-.046,0,72,37,5,0x475763);
            double off=shortBody?34:0;
            for(int i=0;i<4;i++)
            {
                double x=155+14*i+off,y=-212-8*i;
                Art(Ink,(x-8,y-35),(x-4,y),(x+8,y+5),(x+20,y-3),(x+12,y-43));
                Art(0x465964,(x-4,y-22),(x,y-2),(x+7,y+1),(x+15,y-4),(x+8,y-28));
                Art(0x71838B,(x-2,y-9),(x+2,y-2),(x+7,y),(x+13,y-5),(x+10,y-9));
            }
        }
        if(heavy||shortBody)
        {
            Shell(1.63,1.13,-13,-100,heavy?80:48,61,Mid);
            Stripe(1.54,1.17,heavy?-94:-62,-80,-98,accent);
        }
        double near=pistol?.98:.89;
        Shell(middle+.02,near,0,0,width+7,pistol?54:69,0x3D5063);
        double side=-width-8;
        Stripe(middle,near+.01,side,37,-31,0x203142);
        Stripe(middle,near+.03,side,43,34,Tint(accent,1.34));
        Stripe(middle-.03,near+.13,side,-21,-28,accent);
        for(int i=0;i<3;i++)
        {
            double z=near+.046+i*.055;
            Stripe(z+.029,z,side,24,-8,0x72838D);
        }
        if(pistol)
        {
            // A wrapped glove with a thumb crossing the palm and a fitted wrist cuff.
            Art(Ink,(248,-465),(194,-442),(240,-368),(281,-298),(312,-272),(357,-296),(403,-351),(398,-409));
            Art(0x394E5D,(212,-445),(251,-365),(302,-304),(346,-313),(373,-360),(320,-422));
            Art(0x667F8B,(220,-431),(253,-366),(282,-336),(299,-348),(257,-389));
            Art(Dark,(237,-365),(267,-327),(369,-383),(347,-418));
            Art(accent,(254,-361),(267,-343),(300,-362),(287,-380));
            Art(0x182637,(278,-317),(292,-260),(319,-249),(353,-270),(379,-300),(409,-341),(387,-380),(339,-375));
            for(int i=0;i<3;i++)
            {
                double x=316+i*21,y=-324-i*10;
                Art(0x42596C,(x-7,y),(x+2,y+22),(x+15,y+20),(x+18,y+8),(x+10,y-9),(x,y-11));
                Art(0x72909A,(x-3,y+6),(x+3,y+18),(x+13,y+15),(x+7,y+6));
            }
            Art(0x557180,(280,-312),(285,-266),(306,-246),(335,-254),(348,-267),(343,-275),(315,-269),(307,-310));
            Art(0x8DA5A8,(289,-267),(307,-250),(330,-255),(321,-261),(307,-259));
            Shell(1.64,1.08,0,57,18,4,Mid);
            Shell(1.14,1.026,0,69,32,12,Dark);
            Cap(1.025,-20,71,4,5,0xE2FFED);
            Cap(1.025,20,71,4,5,0xE2FFED);
            Cap(near,0,0,31,34,Ink);
            Cap(near,-1,8,24,18,Mid);
            Cap(near,0,14,14,3,accent);
        }
        else
        {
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
            else if(!heavy)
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
            else Shell(1.42,1.29,0,89,36,10,Edge);
            Shell(near+.015,.72,0,-18,72,76,Dark);
            Cap(.72,0,24,48,13,Ink);
            for(int i=0;i<4;i++)Cap(.72,-33+22*i,24,7,4,i==3?accent:0x80DFD2);
        }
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
            if(rank%2==0)Shell(2.6,1.84,-69,50,12,29,accent,.56);
            if(rank>=3)Shell(2.7,2.33,0,85,27,15,accent,.4);
        }
        return new(panels.ToArray(),tip);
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
        if(game.Dead || game.Hidden || (game.Scoped && game.Weapon.Shape=="sniper"))return;
        if(game.Scoped)
        {
            // Centre the near view and keep the target visible through the window.
            int accent=game.Modules.HasFlag(Module.Focus)?0x6CFFE0:game.Weapon.Color;
            double offset=game.Recoil*15;
            void Panel(int color,params (int x,int y)[] p)=>shapes.Add(new(p.Select(v=>new V(v.x,v.y+offset,0)).ToArray(),color));
            bool compact=game.Weapon.Shape is "pistol" or "smg";
            int span=compact?109:game.Weapon.Shape=="machinegun"?230:166;
            Panel(Ink,(-span-21,-450),(-96,-126),(96,-126),(span+21,-450));
            Panel(Dark,(-span,-466),(-93,-114),(93,-114),(span,-466));
            Panel(Mid,(-138,-466),(-80,-128),(80,-128),(138,-466));
            Panel(Ink,(-77,-430),(-62,-134),(62,-134),(77,-430));
            Panel(accent,(-84,-173),(84,-173),(85,-186),(-85,-186));
            bool window=game.Weapon.Shape!="pistol"||game.Modules.HasFlag(Module.Focus);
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
        var model=Models[game.Weapon.Id];
        double speed=Math.Min(1,game.MoveSpeed/180);
        double phase=game.WalkPhase*2*Math.PI;
        double reload=Math.Sin(Math.PI*game.Reload);
        double tilt=reload*.32+game.Recoil*.027;
        double cos=Math.Cos(tilt),sin=Math.Sin(tilt);
        double dx=Math.Sin(phase)*6*speed+game.Recoil*9-reload*96;
        double dy=Math.Abs(Math.Cos(phase))*6*speed+game.Recoil*16-reload*120-(game.Sprint?58:0);
        V Move(V p) => new((p.X-330)*cos-(p.Y+300)*sin+330+dx,
            (p.X-330)*sin+(p.Y+300)*cos-300+dy,0);
        if(game.Flash && game.Weapon.Shape!="knife")
        {
            V tip=Move(model.Tip);
            shapes.Add(new(new[]{tip+new V(-65,31,0),tip+new V(-13,19,0),tip+new V(-9,41,0),
                tip+new V(22,-6,0),tip+new V(-27,-22,0),tip+new V(-17,0,0)},0xFFC368));
        }
        if(speed==0 && game.Recoil==0 && reload==0 && !game.Sprint)
        {
            foreach(var panel in model.Panels)AddPanel(shapes,panel);
            return;
        }
        foreach(var panel in model.Panels)
        {
            var points=new V[panel.Points.Length];
            for(int i=0;i<points.Length;i++)points[i]=Move(panel.Points[i]);
            AddPanel(shapes,new(points,panel.Color));
        }
    }
}
