namespace CadDustLab;

// Low-poly viewport built from the same primitives as the map and the vehicle HUD.
// The transparent centre looks at the real landing site, also on the CAD renderer.
internal static class DropDisplay
{
    internal static void Draw(List<ScreenPolygon> shapes,List<ScreenLabel> labels,CombatSnapshot game,DropPod pod)
    {
        const int black=0x07121F,steel=0x24374A,glint=0x48677B,white=0xF5FAFF,
            dim=0xACC6D5,mint=0x60F6D4,amber=0xFFC768,orange=0xFF8452;
        double remain=pod.Remaining(game.Time),progress=1-remain;
        int accent=pod.Guarded?amber:orange;
        string L(string a,string b)=>game.Language.Pick(a,b);
        void Box(double x,double y,double w,double h,int c)=>PortHud.Box(shapes,x,y,w,h,c);
        void Poly(int color,params V[] points)=>shapes.Add(new(points,color));
        void Text(double x,double y,string s,double k,int c=white)=>labels.Add(new(new(x,y,90),s,k,c));
        for(int i=0;i<2;i++)
        {
            double sign=i==0?-1:1;
            V P(double x,double y)=>new(x*sign,y,0);
            // Sloped sill, overhead strut and the inner edge of the seal.
            Poly(black,P(800,-450),P(800,450),P(333,450),P(529,359),P(701,178),P(701,-157),P(522,-325),P(283,-450));
            Poly(steel,P(800,-380),P(800,330),P(756,239),P(720,184),P(720,-173),P(767,-276));
            Poly(glint,P(704,176),P(716,184),P(716,-165),P(704,-157));
            Poly(steel,P(799,443),P(408,443),P(552,370),P(700,221));
            Poly(glint,P(693,201),P(526,368),P(417,421),P(530,375));
            Poly(accent,P(673,220),P(566,331),P(549,341),P(662,220));
            Poly(steel,P(794,-430),P(706,-185),P(546,-338),P(339,-442));
            Poly(glint,P(691,-181),P(573,-303),P(479,-363),P(561,-303));
            for(int j=0;j<7;j++)
            {
                double x=655-14*j;
                Poly(j<1+progress*6?accent:glint,P(x,-282-j*12),P(x+10,-272-j*12),P(x+1,-264-j*12),P(x-9,-274-j*12));
            }
            for(int j=0;j<15;j++)
                Box(755*sign-10,149-j*21,20,11,j/15d>=remain?mint:glint);
        }
        Poly(black,new(-470,450,0),new(470,450,0),new(247,345,0),new(-247,345,0));
        Box(-244,345,488,5,accent);
        Text(-211,391,pod.Guarded?L("КАПСУЛА   /   ПОДДЕРЖКА","POD   /   SUPPORT"):L("КАПСУЛА   /   ДЕСАНТ","POD   /   TRANSIT"),25);
        Text(-210,363,progress<.52?L("СНИЖЕНИЕ","DESCENT"):progress<.89?L("ТОРМОЖЕНИЕ","BRAKING"):L("КАСАНИЕ","TOUCHDOWN"),16,accent);
        Text(104,363,L("ДОМИНИОН","DOMINION"),16,dim);
        // Four retracting brackets around the optical axis. Keep the world legible.
        double r=88+remain*61;
        for(int i=0;i<4;i++)
        {
            int dx=i%2==0?1:-1,dy=i<2?1:-1;
            double x=dx*r,y=dy*r;
            Box(x-(dx>0?31:2),y-2,34,5,black);
            Box(x-2,y-(dy>0?31:2),5,34,black);
            Box(x-(dx>0?30:1),y-1,31,3,amber);
            Box(x-1,y-(dy>0?30:1),3,31,amber);
        }
        Poly(black,new(-371,-450,0),new(-265,-315,0),new(265,-315,0),new(371,-450,0));
        Box(-262,-320,524,5,steel);
        Box(-262,-320,524*progress,5,mint);
        Text(-240,-362,L("ДО ВЫХОДА","TO DEPLOY"),17,dim);
        Text(-244,-420,(Math.Ceiling(remain*DropPod.Duration*10)/10).ToString("0.0")+L(" С"," S"),45,mint);
        Text(18,-362,L("СНАРЯЖЕНИЕ","EQUIPMENT"),17,dim);
        Text(18,-409,Combat.ClassName(game.Language,game.Front.ClassId,false).ToUpperInvariant(),23);
    }
}
