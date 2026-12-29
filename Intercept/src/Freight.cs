namespace CadDustLab;

// Vector texture atlas. Build artwork in a tangent frame once per rectangular
// face. At draw time only project convex fills that are large enough to see.
internal static class Freight
{
    internal readonly record struct Layer(V[] Points,int Color,double Range);
    // Global coordinates keep a continuous paint scheme across BSP splits.
    // These are static material layers, prepared once when the level loads.
    private static Layer[] Landmark(V[] points,V normal,string mat)
    {
        if(points.Length!=4||Math.Abs(normal.Z)>.1)return Array.Empty<Layer>();
        var u=new V(-normal.Y,normal.X,0);
        double lo=points.Min(p=>p.Dot(u)),hi=points.Max(p=>p.Dot(u));
        double bottom=points.Min(p=>p.Z),top=points.Max(p=>p.Z);
        var origin=normal*points[0].Dot(normal);
        var art=new List<Layer>();
        V Point(double x,double y)=>origin+u*x+new V(0,0,y);
        void Paint(double x,double y,double w,double h,int c,int range=1560)
        {
            double l=Math.Max(lo,x),r=Math.Min(hi,x+w),b=Math.Max(bottom,y),t=Math.Min(top,y+h);
            if(r-l<.2||t-b<.2)return;
            art.Add(new(new[]{Point(l,b),Point(r,b),Point(r,t),Point(l,t)},c,range));
        }
        void Band(double z,double h,int color)=>Paint(lo,z,hi-lo,h,color,3200);
        const int navy=0x152636,glass=0x38687B,amber=0xFFC26B,ivory=0xEDE6D1;
        switch(mat)
        {
            case "motorpool":
            case "stronghold":
            {
                // Only the two compounds have this material. Civilian stations,
                // warehouses and ruins keep their neutral cladding on both maps.
                bool east=points[0].X>TacticalView.WorldMid.X;
                bool garage=mat=="motorpool";
                int team=Banner.Color(east),steel=east?0x2F646F:0x46566D;
                int window=east?0xB0FFF5:0xFFE0A6;
                double height=garage?148:72;
                Paint(lo,0,hi-lo,height,steel,3100);
                Band(0,10,navy);Band(10,2,team);
                Band(height-16,16,navy);Band(height-11,6,team);
                if(garage)
                {
                    Band(93,26,navy);
                    for(double x=Math.Floor(lo/36)*36;x<hi;x+=36)
                    {
                        Paint(x+3,96,29,19,glass);
                        Paint(x+4,108,27,6,window,1200);
                        Paint(x,12,3,80,navy,980);
                    }
                }
                // Use a single badge per wall, aligned across BSP splits. The
                // medical cross belongs exclusively to supply and field aid.
                var center=garage?Strongholds.Bay(east)+new V(east?62:-62,0,0):
                    (points[0]-Strongholds.Core(east)).Length<160?Strongholds.Core(east):Strongholds.Position(east);
                double mid=center.Dot(u);
                Paint(mid-26,15,52,38,navy,2200);
                for(int k=-1;k<=1;k+=2)
                {
                    double vent=mid+(garage?66:43)*k;
                    Paint(vent-(garage?25:12),18,garage?50:24,32,navy,1500);
                    for(int i=0;i<4;i++)Paint(vent-(garage?21:9),22+7*i,garage?42:18,3,steel,1250);
                    // Each badge half is a clipped sloping band. A split can
                    // run across its centre, but never changes the slope.
                    void Stripe(double z,double slope,double h,int color)
                    {
                        double a=Math.Max(lo,mid+(k<0?-19:0)),b=Math.Min(hi,mid+(k<0?0:19));
                        if(b-a<.2||bottom>z+Math.Max(0,slope)+h||top<z+Math.Min(0,slope))return;
                        double y1=z+Math.Abs(a-mid)*slope/19,y2=z+Math.Abs(b-mid)*slope/19;
                        if(Math.Min(y1,y2)<bottom||Math.Max(y1,y2)+h>top)return;
                        art.Add(new(new[]{Point(a,y1),Point(b,y2),Point(b,y2+h),Point(a,y1+h)},color,2000));
                    }
                    if(east){Stripe(43,-12,6,team);Stripe(19,12,6,team);}
                    else {Stripe(42,-11,7,team);Stripe(30,-11,6,team);}
                }
                if(east)Paint(mid-3,31,6,6,window,1300);
                break;
            }
            case "tram":
                Band(242,7,navy);Band(263,6,ivory);Band(274,50,0xF8DEC0);
                Band(324,8,0x953728);
                for(double x=Math.Floor(lo/48)*48;x<hi;x+=48)
                {
                    Paint(x,277,43,43,navy,2900);Paint(x+3,280,37,34,glass,2400);
                    Paint(x+3,301,37,13,0x6C99AB);Paint(x+4,312,35,3,amber);
                    Paint(x+28,280,2,34,navy);Paint(x+3,282,37,4,0x244458);
                }
                break;
            case "pier":
                Band(0,20,navy);Band(20,6,0x8095A6);Band(83,27,0xB44A37);
                Band(89,4,ivory);Band(123,6,0x395260);
                Paint(lo,23,6,114,0x3D5A71);Paint(hi-8,23,7,114,0x7490A4);
                break;
            case "viaduct":
                Band(190,6,navy);Band(210,5,0x91ACBD);Band(218,4,0xE5F6F7);
                for(double x=Math.Floor(lo/65)*65;x<hi;x+=65)
                {
                    Paint(x,193,6,27,0x556F81);Paint(x+9,202,18,4,amber,1900);
                }
                break;
            case "keel":
                Band(0,29,0xA23D30);Band(29,4,0xE77445);
                Band(92,7,ivory);Band(108,6,navy);
                for(double x=Math.Floor(lo/62)*62;x<hi;x+=62)
                {
                    Paint(x,35,2,56,0x1B3546);Paint(x+14,63,34,19,navy);
                    Paint(x+16,69,30,11,glass);Paint(x+17,77,29,3,0x89C4C9);
                    Paint(x+36,63,3,19,navy);
                }
                break;
            case "bridge":
                if(top-bottom<10)break;
                double z=bottom>=300?309:bottom>=190?199:139;
                Band(z-5,34,navy);Band(z+31,5,0xE5703B);
                for(double x=Math.Floor(lo/39)*39;x<hi;x+=39)
                {
                    Paint(x,z,34,24,glass,2100);Paint(x+1,z+14,33,10,0x75A6B4);
                    Paint(x,z+22,34,2,ivory);
                }
                break;
            case "gantry":
                Band(267,5,navy);Band(295,7,0xA45125);Band(55,14,navy);Band(75,7,ivory);
                for(double x=Math.Floor(lo/35)*35;x<hi;x+=35)
                {
                    Paint(x,273,5,20,0xBD6521);Paint(x+6,274,18,3,0xFFF1B2);
                    if(top<268)Paint(x,90,4,176,0xB56321);
                }
                break;
        }
        return art.ToArray();
    }

    internal static Layer[] Bake(V[] points,V normal,string material,bool demolition,int id)
    {
        if(material is "pier" or "tram" or "viaduct" or "bridge" or "keel" or "gantry" or "motorpool" or "stronghold")
            return Landmark(points,normal,material);
        if(points.Length!=4||normal.Z<-.1||
            material is not ("crate" or "cargo" or "slate" or "frost" or "hangar" or "signal" or "tower"))
            return Array.Empty<Layer>();
        bool lid=normal.Z>.9;
        V u=lid?new V(1,0,0):new V(0,0,1).Cross(normal).Unit;
        V v=normal.Cross(u).Unit;
        double l=points.Min(p=>p.Dot(u)),b=points.Min(p=>p.Dot(v));
        double w=points.Max(p=>p.Dot(u))-l,h=points.Max(p=>p.Dot(v))-b;
        double scale=Math.Min(w,h);
        if(scale<32||points.Any(p=>Math.Min(Math.Abs(p.Dot(u)-l),Math.Abs(p.Dot(u)-l-w))>.01||
            Math.Min(Math.Abs(p.Dot(v)-b),Math.Abs(p.Dot(v)-b-h))>.01))return Array.Empty<Layer>();
        var origin=u*l+v*b+normal*points[0].Dot(normal);
        bool crate=material=="crate";
        bool container=material is "cargo" or "frost";
        if(!crate&&!container&&lid)return Array.Empty<Layer>();
        int enamel=material switch
        {
            "crate"=>0xEAA343,"cargo"=>0xCE5035,"frost"=>0x258488,
            "slate"=>0x5D7180,"hangar"=>0x43586B,"signal"=>0x384E60,_=>0x41586B
        };
        if(demolition&&!container&&!crate)
        {
            double mid=points.Average(p=>p.Y);
            if(mid<-600)enamel=material=="signal"?0xA84B32:0x724943;
            else if(mid>1550)enamel=0x385779;
        }
        int shade=0x172734, rail=0x354858, rim=0x76909A, stripe=0xE5E9D7;
        int ink=0x15222B, warning=0xFFBD54;
        double exposure=lid?1.13:normal.X>.5?.79:normal.Y<-.5?.91:1;
        int Tint(int c,double amount)
        {
            int Ch(int v)=>Math.Min(255,(int)((v&255)*amount));
            return Ch(c>>16)<<16|Ch(c>>8)<<8|Ch(c);
        }
        var result=new List<Layer>(72);
        double range=scale*23;
        V UV(double x,double y)=>origin+u*(x*w*.01)+v*(y*h*.01);
        void Paint(int color,params (double x,double y)[] pts)=>
            result.Add(new(pts.Select(q=>UV(q.x,q.y)).ToArray(),Tint(color,exposure),range));
        void Box(double x,double y,double dx,double dy,int color)=>
            Paint(color,(x,y),(x+dx,y),(x+dx,y+dy),(x,y+dy));
        void Cut(double x,double y,double dx,double dy,double r,int c)=>
            Paint(c,(x+r,y),(x+dx-r,y),(x+dx,y+r),(x+dx,y+dy-r),
                (x+dx-r,y+dy),(x+r,y+dy),(x,y+dy-r),(x,y+r));
        int low=Tint(enamel,.66),high=Tint(enamel,1.31);
        Box(0,0,100,100,shade);
        if(lid)
        {
            Cut(3,3,94,94,8,low);
            Cut(6,6,88,88,8,enamel);
            range=scale*11;
            for(int i=0;i<6;i++)
            {
                double x=12+13*i;
                Cut(x,12,10,76,2,low);
                Box(x+1,13,1.4,74,high);
            }
            Box(4,23,92,6,rail);Box(4,71,92,6,rail);
            if(crate)
            {
                Cut(31,35,38,30,3,ink);
                for(int s=0;s<2;s++)
                {
                    double y=40+9*s;
                    Paint(stripe,(38,y),(50,y+6),(50,y+11),(38,y+5));
                    Paint(stripe,(50,y+6),(62,y),(62,y+5),(50,y+11));
                }
            }
            return result.ToArray();
        }
        if(crate)
        {
            // Bright expedition cases with a recessed X and diagonal corner locks.
            Cut(2,2,96,96,6,rail);
            Cut(5,5,90,90,5,enamel);
            Cut(13,16,74,66,8,low);
            range=scale*16;
            Cut(16,19,68,60,6,Tint(enamel,.86));
            Box(22,19,56,1.5,high);
            for(int i=0;i<2;i++)
            {
                double X(double a)=>i==0?a:100-a;
                Paint(low,(X(12),25),(X(20),15),(X(88),72),(X(81),82));
                Paint(enamel,(X(12),27),(X(20),18),(X(88),74),(X(81),82));
                Paint(high,(X(12),27),(X(81),82),(X(83),80),(X(13),25));
            }
            Box(3,85,94,3,ink);
            Box(7,89,86,1.5,high);
            Cut(34,36,32,28,5,shade);
            Cut(36,38,28,24,4,rail);
            Paint(stripe,(40,48),(50,56),(50,61),(40,54));
            Paint(stripe,(50,56),(60,48),(60,54),(50,61));
            Box(41,42,18,3,stripe);
            range=scale*8;
            for(int i=0;i<2;i++)
            {
                int x=i==0?7:83;
                Box(x,6,10,88,shade);
                Box(x+1,8,7.5,84,rail);
                Box(x+1,11,1.4,77,rim);
                Cut(x-1,73,12,17,2,ink);
                Box(x+1,76,8,10,rim);
                Box(x+1,82,8,4,stripe);
                Box(x+2,74,6,4,shade);
            }
            range=scale*4.9;
            Box(57,21,21,10,stripe);
            for(int i=0;i<7;i++)Box(59+i*2.35,24,i%3==0?1.6:.8,5,shade);
            for(int j=0;j<5;j++)
            {
                int x=28+j*8;
                Paint(ink,(x,6),(x+4,6),(x+8,12),(x+4,12));
            }
        }
        else if(container)
        {
            // Ribbed weatherproof containers. The two door leaves have
            // different hardware and a high-contrast port stencil.
            Box(3,5,94,90,enamel);
            Box(4,7,92,4,low);Box(4,90,92,2.1,high);
            bool doors=Math.Abs(normal.X)>.5;
            if(doors)Box(49,4,2,91,shade);
            range=scale*15;
            int grooves=Math.Clamp((int)(w/15),5,12);
            for(int i=0;i<grooves;i++)
            {
                double x=7+(i+.24)*86/grooves;
                if(doors&&Math.Abs(x-50)<4)continue;
                double dx=35d/grooves;
                Paint(low,(x,14),(x+dx,17),(x+dx,85),(x,88));
                Box(x+dx,16,.91,70,high);
            }
            Box(0,72,100,4,stripe);
            if(doors)Box(48.9,7,2.2,86,ink);
            range=scale*10;
            Cut(9,43,26,24,2,low);
            Box(12,60,18,1,stripe);
            // 17 / the shard emblem of the foundry.
            if(!demolition)
            {
                Box(15,46,3,12,stripe);
                Paint(stripe,(12,55),(16,58),(16,55),(12,52));
                Box(21,55,10,3,stripe);
                Paint(stripe,(28,55),(31,55),(25,46),(22,46));
            }
            else
            {
                Paint(stripe,(12,46),(19,58),(22,58),(15,46));
                Paint(stripe,(18,46),(25,58),(30,58),(23,46));
            }
            if(!doors)
            {
                Paint(stripe,(33,16),(40,16),(65,66),(58,66));
                Paint(stripe,(45,16),(48,16),(73,66),(70,66));
                Paint(low,(32,16),(33,16),(58,66),(57,66));
                for(int i=0;i<5;i++)Box(72+i*3,84,1.8,3,i==0?warning:rim);
            }
            else for(int j=0;j<2;j++)
            {
                int x=j==0?39:58;
                Box(x-1,6,3,87,shade);
                Box(x,6,.83,87,rim);
                for(int k=0;k<3;k++)Box(x-2,18+30*k,5,2.5,rim);
                Box(x-2,31,5,5,ink);
                Box(x-(j==0?11:0),32,12,2,warning);
            }
            range=scale*5;
            Box(77,20,13,10,stripe);Box(78,26,11,2,rail);
            for(int k=0;k<4;k++)Box(79+k*2.3,21,1,3,shade);
            Paint(warning,(77,57),(83,68),(89,57));
            Box(82.4,60,1.3,4,ink);
        }
        else
        {
            if(demolition&&material=="signal"&&points[0].Y< -630)
            {
                // Heat-treated panels, emissive ceramic seams and furnace vents.
                Box(1,1,98,98,low);Box(3,5,94,91,enamel);
                int sheets=Math.Clamp((int)(w/76),2,9);
                double step=94d/sheets;
                for(int i=0;i<sheets;i++)
                {
                    double x=3+i*step;
                    Box(x,6,step*.08,89,ink);
                    Box(x+step*.09,8,step*.04,84,high);
                    Cut(x+step*.18,16,step*.72,51,1.15,0x3E2930);
                    Box(x+step*.23,18,step*.6,5,0xFB6424);
                    for(int j=0;j<4;j++)Box(x+step*.29,27+6*j,step*.47,1.8,j==0?0xFFBD49:0xE05B31);
                }
                Box(1,74,98,6,shade);Box(1,74,98,1.4,0xFFB63D);
                return result.ToArray();
            }
            // Structural cover keeps a quieter centre for objective lettering.
            Box(1.7,2,96.6,96,enamel);
            Box(2,2,96,11,low);
            Box(2,91,96,5,Tint(enamel,1.12));
            range=scale*10;
            int panels=Math.Clamp((int)(w/76),2,7);
            for(int i=1;i<panels;i++)
            {
                double x=i*100d/panels;
                Box(x-.65,4,.65,93,shade);Box(x,4,.51,93,high);
            }
            Box(2,86,96,1.5,low);
            Box(6,89,13,1.8,material=="signal"?0x77E0CD:warning);
            Box(3,12,94,.85,rim);
            range=scale*5;
            for(int i=0;i<2;i++)
            {
                int x=i==0?6:83;
                Box(x,17,11,13,shade);
                for(int s=0;s<4;s++)Box(x+1,19+s*2.7,9,1,rail);
            }
            return result.ToArray();
        }
        range=scale*8;
        for(int i=0;i<4;i++)
        {
            double x=(i&1)==0?1:89,y=i<2?1:89;
            Cut(x,y,10,10,2,rail);
            Box(x+2,y+7,6,1.35,rim);
            Box(x+3,y+3,4,3,ink);
        }
        // Fixed chips on the exposed edges. Never regenerated during play.
        range=scale*3.8;
        for(int j=0;j<12;j++)
        {
            double x=14+(j*43+id*13)%70, y=j%2==0?94:5;
            double size=(1+j%4)*1.12;
            Paint(j%3==0?stripe:low,(x,y),(x+size,y-.4),(x+size*.7,y-1.6),(x+.3,y-.8));
        }
        return result.ToArray();
    }
}
