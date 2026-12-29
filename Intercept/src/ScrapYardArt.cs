namespace CadDustLab;
internal static partial class WorldArt
{
    private sealed partial class Mesh
    {
        public IEnumerable<Patch> FloorLayers=>surfaces;
    }

    // Keep the entire capture circle flat apart from the physical extractor.
    // The foundation, vane position and warning lights use match time on both
    // clients. The press parks while the yard is contested.
    private static IEnumerable<Patch> ScrapYard(MetalYard yard,int number,V eye,double time,double scale,GeometryScratch? scratch,PlumeView air)
    {
        V p=yard.Point-Z*63,x=new(1,0,0),y=new(0,1,0);
        const int amber=0xFFBC67,iron=0x253343;
        int color=yard.Locked?0xFF7348:yard.Owner==0?amber:Banner.Owner(yard.Owner);
        var m=new Mesh(eye,-18600-(int)yard.Point.X,pivot:p,scratch:scratch);
        bool close=scale>1.04,mid=scale>=.42;
        V badge=p+((p-yard.Extractor) with{Z=0}).Unit*17;
        if(close)m.LandingShadow(yard.Extractor+(yard.Hull>0?new V(6,5,0):default),yard.Hull>0?41:35,0);
        // Flat decals use painter's order from the floor up. Even from
        // inside the circle its far rim must not cover the three bars.
        m.Round(badge-Z,badge+Z*.8,x,40,40,iron,1,close);
        if(mid)m.Round(badge+Z*.81,badge+Z*1.6,x,36,36,0x75889A,1,close);
        m.Round(badge+Z*1.61,badge+Z*2,x,30,30,0x111E2A,1,close);
        for(int i=-1;i<=1;i++)
        {
            V a=badge+x*(-i*3)+y*(i*11)+Z*2.9;
            if(mid)m.Part(a-x*15,a+x*15,y,4.2,.9,0x885032);
            m.Part(a-x*15+Z,a+x*14+Z,y,3.8,.34,0xF5BB72,.89);
        }
        int count=close?24:12;
        double half=Math.PI/count;
        for(int i=0;i<count;i++)
        {
            double angle=2*half*i;
            V outwards=new(Math.Cos(angle),Math.Sin(angle),0),side=Z.Cross(outwards);
            if(close&&i%2==0)
            {
                V q=badge+outwards*33+Z*2;
                m.Part(q-side*3,q+side*3,Z,.51,1.9,color);
            }
            V rim=p+outwards*(Combat.YardRadius*Math.Cos(half));
            V span=side*(Combat.YardRadius*Math.Sin(half)-.85);
            int segment=i<Math.Abs(yard.Lift)*count?Banner.Owner(Math.Sign(yard.Lift)):color;
            if(close)m.Part(rim-span,rim+span,Z,.43,4,iron);
            V a=rim+Z*.69;
            double thickness=close?1.82:mid?2.45:3.75;
            m.Quad(a-span-outwards*thickness,a-span+outwards*thickness,a+span+outwards*thickness,a+span-outwards*thickness,segment);
            if(!close||i%6!=0||outwards.Dot(yard.Extractor-p)>31)continue;
            for(int j=-1;j<=1;j+=2)
            {
                var b=rim-outwards*19+Z*.6;
                m.Part(b,b+side*(j*11)+outwards*9,Z,.7,2.4,color);
                m.Part(b-outwards*10,b+side*(j*11)-outwards,Z,.7,1.98,amber);
            }
        }
        foreach(var part in m.FloorLayers)yield return part;
        var machine=new Mesh(eye,-18600-(int)yard.Point.X,pivot:yard.Extractor+Z*34,scratch:scratch);
        Extractor(machine,yard,number,eye,time,scale);
        ExtractorPlan(machine,yard,time,scale);
        ExtractorVapour(machine,yard,number,eye,time,scale,air);
        foreach(var part in machine.Sorted(true))yield return part;
    }

    // Four hydraulic uprights, an exposed ore press and an annular fan.
    // All raised plates fit within the casing used by movement and gunfire.
    private static void Extractor(Mesh m,MetalYard yard,int number,V eye,double time,double scale)
    {
        const int coal=0x101925,iron=0x263346,steel=0x536377,edge=0x97ADBB;
        const int ceramic=0xDCE4E4,brass=0xE78B36;
        V o=yard.Extractor,x=new(1,0,0),y=new(0,1,0);
        bool wreck=yard.Wrecked,built=yard.Hull>0,hot=built&&!yard.Disputed&&yard.Owner!=0;
        bool damaged=built&&yard.Hull<Combat.ExtractorHull*.46;
        bool fine=scale>2.05,mid=scale>.81;
        int paint=yard.Owner==0?0xB4854A:yard.Owner>0?0xD85C25:0x148E96;
        int strip=yard.Disputed||damaged?0xFF624A:yard.Owner==0?0xFFBC67:yard.Owner>0?0xFF9739:0x54FAEA;
        int heat=hot?0xFF751D:0x4C4644,light=hot?0xFFE581:0x686D6F;
        double age=Math.Max(0,time-yard.Changed);
        double turn=hot?time*(damaged?.92:2.16):0;
        double stroke=hot?(.5-.5*Math.Cos(turn*2)):0;
        if(built&&age<.12&&yard.Hull<Combat.ExtractorHull)paint=strip=0xFFF9BD;
        V At(double h)=>o+Z*h;
        V Radial(double a)=>new(Math.Cos(a),Math.Sin(a),0);
        void Drum(double z,double top,double radius,int c,double tip=1)=>
            m.Round(At(z),At(top),x,radius,radius,c,tip,mid);
        void Ring(double z,double inside,double outside,int c,int count,double offset=0,double slope=0)
        {
            if(eye.Z<o.Z+z)return;
            V a=Radial(offset);
            for(int i=1;i<=count;i++)
            {
                V b=Radial(offset+Math.Tau*i/count);
                m.Quad(At(z)+a*outside,At(z)+b*outside,At(z+slope)+b*inside,At(z+slope)+a*inside,c);
                a=b;
            }
        }
        Drum(.34,3,33,coal,.93);
        if(!built)
        {
            Drum(3,4.5,26,wreck?0x433B38:steel,.85);
            if(mid)
            {
                Ring(4.66,17,21,wreck?0x1B2024:edge,10);
                for(int s=-1;s<=1;s+=2)
                {
                    m.Part(At(4.9)+y*(6*s)-x*14,At(4.9)+y*(6*s)+x*14,y,4.9,.45,iron);
                    if(fine)for(int j=-2;j<=2;j++)
                    {
                        V a=At(5.5)+y*(6*s)+x*(j*5);
                        m.Part(a-y*3,a+y*3,x,1.25,.25,coal);
                    }
                }
            }
            if(wreck)ExtractorDebris(m,o,age,mid,fine);
            return;
        }
        if(!mid)
        {
            m.Part(At(2),At(21),x,28,28,steel,.74);
            Drum(18,55,17,iron);
            Drum(28,44,18.3,heat);
            for(int k=0;k<4;k++)
            {
                var a=Radial((k+.5)*Math.PI/2);
                m.Part(At(8)+a*31,At(58)+a*24,Z.Cross(a),5,5,paint);
            }
            Drum(54,73,28,paint,.86);
            Drum(62,66,29,strip);
            Drum(73,76,19,iron);
            return;
        }

        Drum(3,10,30,steel,.84);
        Drum(10,16,24,iron,.92);
        Drum(15,21,19,coal);
        Drum(20,46,12,steel);
        Drum(22,30+stroke*10,13,heat);
        double head=30+stroke*10;
        Drum(head,head+2,15,light);
        Drum(head+2,head+8,17,iron,.81);
        Drum(head+8,53,11,edge);
        Drum(50,56,20,coal,1.24);
        if(fine)
        {
            for(int i=0;i<12;i++)
            {
                double a=(i+.5)*Math.PI/6;
                var r=Radial(a);
                m.Part(At(14)+r*19,At(20)+r*18,Z.Cross(r),1.85,1.3,edge,.7);
                m.Part(At(21)+r*13.4,At(head)+r*13.4,Z.Cross(r),1.12,.8,iron);
            }
        }
        for(int i=0;i<4;i++)
        {
            double angle=(i+.5)*Math.PI/2;
            V d=Radial(angle),u=Z.Cross(d);
            V P(double r,double w,double h)=>At(h)+d*r+u*w;
            bool broken=damaged&&i%2==1;
            // Box feet and bearing pads, two-tone piston housings.
            m.Part(P(29,0,2),P(28,0,8),u,7.5,6.1,iron,.9);
            m.Part(P(28,0,7),P(24,0,22),u,6.6,6.1,broken?iron:paint,.84);
            m.Part(P(23,0,20),P(21,0,51),u,4.3,2.9,coal);
            m.Round(P(26.5,0,20),P(24.8,0,51),u,2.8,2.8,edge);
            m.Part(P(25,0,20),P(24,0,26+stroke*7),u,4.6,4.3,steel,.96);
            m.Part(P(24,0,25+stroke*7),P(24,0,27+stroke*7),u,4.7,4.5,brass);
            m.Part(P(22,0,46),P(24,0,63),u,5.9,5.7,broken?steel:ceramic,1.18);
            m.Part(P(28,0,49),P(31,0,62),u,3.2,1.3,broken?coal:paint);
            if(!broken&&fine)
            {
                // Inset identification marks and paint on the ram collar.
                m.Part(P(30.8,-1.7,56),P(31.3,-1.1,59),u,.64,.34,ceramic);
                m.Part(P(30.8,1.0,56),P(31.3,1.6,59),u,.64,.34,ceramic);
                m.Part(P(29.3,0,23),P(28.6,0,26+stroke*7),u,1.75,.48,strip);
            }
            if(!fine)continue;
            m.Round(P(29,-7,14),P(29,7,14),Z,3.5,3.5,coal);
            m.Round(P(29,-7.3,14),P(29,7.3,14),Z,2,2,edge);
            if(broken)
            {
                m.Part(P(28,-2,49),P(32,-6,37),u,1,1,iron);
                m.Part(P(30,-3,56),P(34,-1,50),u,3,.94,paint,.74);
                m.Part(P(27,1,50),P(31,5,40),u,1,1,brass);
                continue;
            }
            for(int k=-1;k<=1;k+=2)
            {
                V a=P(17,k*5,19),b=P(19,k*8,26),c=P(18,k*9,44);
                m.Round(a,b,d,1.3,1.3,coal);
                m.Round(b,c,d,1.25,1.25,k<0?iron:brass);
                m.Round(c,P(18,k*5,53),d,1.25,1.25,coal);
            }
        }
        // Air vents on the four sides of the head. Visible activity stops if the
        // supply line is contested or the generator is gone.
        Drum(54,59,23,iron);
        Drum(59,69,24,paint,.94);
        Drum(68,73,26,steel,.89);
        for(int k=0;k<4;k++)
        {
            V d=Radial(k*Math.PI/2),u=Z.Cross(d);
            V P(double r,double w,double h)=>At(h)+d*r+u*w;
            m.Part(P(22,0,54),P(23,0,67),u,12.5,3.8,iron,.99);
            m.Part(P(26.5,0,56),P(27,0,64),u,10,1.35,coal,1.12);
            m.Part(P(26.6,0,65),P(25,0,68),u,13,2.1,ceramic);
            m.Part(P(28,0,56),P(28,0,58),u,10.4,.74,strip);
            if(fine)
            {
                for(int j=-2;j<=2;j++)
                    m.Part(P(28.5,j*3.25-1,59),P(29,j*3.25+1,63),u,1,.6,steel);
                for(int j=0;j<number;j++)
                    m.Part(P(23,5*j-2.5*(number-1),69),P(19,5*j-2.5*(number-1),73),u,1.42,1.07,strip);
            }
            // Base shields leave a central window onto the moving press.
            m.Part(P(19,0,9),P(20,0,23),u,12,4,iron,.8);
            m.Part(P(24,0,10),P(24,0,21),u,10.7,2,paint,.78);
            m.Part(P(26,-6,16),P(26,6,16),Z,1.4,.4,strip);
            if(fine)
            {
                m.Part(P(27,-6.8,12),P(27,6.8,12),Z,1.08,.56,iron);
                for(int j=-2;j<=2;j++)
                    m.Part(P(27.5,2.6*j-.7,11),P(27.55,2.6*j+.7,13),u,.63,.36,brass);
            }
        }
        Drum(72,73,19,coal);
        Ring(73.15,17,22,paint,10);
        Ring(73.32,15.2,16.9,strip,10);
        for(int i=0;i<8;i++)
        {
            double a=turn+i*Math.PI/4;
            V d=Radial(a);
            m.Quad(At(73.6)+d*5,At(74.4)+Radial(a+.21)*14,
                At(74.4)+Radial(a+.66)*14,At(73.6)+Radial(a+.37)*5,i%2==0?edge:steel);
        }
        Drum(73,76,5.6,iron,.85);
        Drum(76,76.8,3.4,light);
    }

    // A non-solid projection marks the reserved footprint before assembly.
    // The open sides keep figures standing on the base in plain sight.
    private static void ExtractorPlan(Mesh m,MetalYard yard,double time,double scale)
    {
        if(yard.Hull!=0||yard.Cooldown>0||Math.Abs(yard.Lift)<.03||scale<.64)return;
        double built=Math.Abs(yard.Lift);
        V o=yard.Extractor;
        int color=yard.Waiting?0xFF714B:yard.Locked?0xFFCE65:Banner.Owner(Math.Sign(yard.Lift));
        double height=6+(Combat.ExtractorHeight-6)*built;
        for(int i=0;i<4;i++)
        {
            double a=i*Math.PI*.5;
            V d=new(Math.Cos(a),Math.Sin(a),0),u=Z.Cross(d);
            V start=o+(d+u)*21+Z*5,tip=start+Z*(height-5);
            m.Part(start,tip,u,.72,.72,color);
            m.Part(tip,tip-d*11,Z,.9,.82,color);
            m.Part(tip,tip-u*11,Z,.9,.82,color);
            if(yard.Waiting&&Math.Cos(time*11)>.1)
            {
                V q=o+d*30+Z*2;
                m.Part(q,q+d*12+u*5,Z,.8,1.3,color);
                m.Part(q,q+d*12-u*5,Z,.8,1.3,color);
            }
        }
        if(built<.19||yard.Locked||yard.Waiting)return;
        double scan=5+(height-5)*(.5-.5*Math.Cos(time*6));
        for(int j=0;j<8;j++)
        {
            double a=Math.PI*j/4+time;
            V Edge(double phase)=>o+new V(Math.Cos(phase)*25,Math.Sin(phase)*25,scan);
            m.Part(Edge(a),Edge(a+.64),Z,.62,.91,color);
        }
    }

    // The casing is a solid obstacle only while intact. On the last hit
    // the crown flies off, leaving short stubs below a crouched sightline.
    private static void ExtractorVapour(Mesh m,MetalYard yard,int number,V eye,double time,double scale,PlumeView air)
    {
        bool wreck=yard.Wrecked;
        double age=Math.Max(0,time-yard.Changed);
        bool worn=yard.Hull>0&&yard.Hull<Combat.ExtractorHull*.46;
        if(!worn&&(!wreck||age>=6.5))
        {
            if(scale>1.15&&yard.Hull>0&&yard.Owner!=0&&!yard.Disputed)
            {
                // A short amber glow at the mouth, below the cold shroud.
                m.VapourView=air;
                V direction=((eye-yard.Extractor) with{Z=0}).Unit;
                double cycle=.5-.5*Math.Cos(time*4.32);
                V light=yard.Extractor+Z*(25+5*cycle)+direction*14;
                m.Haze(light,air.Right,air.Up,8+3*cycle,0xFF8124,46+18*cycle,cycle);
            }
            return;
        }
        V o=yard.Extractor;
        m.VapourView=air;
        if(wreck&&age<1.26)
            Eruption(m,o+Z*31,eye,age*1.35,number+80,.54,true,true);
        if(scale<.69)return;
        m.VapourAge=time;
        double opacity=worn?.62:Math.Clamp((6.5-age)/4,0,1);
        V outlet=wreck?o+Z*13:o+new V(-16,14,66);
        // Keep the outline and foot of the machine readable through smoke.
        for(int i=0;i<5;i++)
        {
            double phase=time*.72+i*.2+number*.47;
            double f=phase-Math.Floor(phase);
            double angle=phase*1.83;
            V p=outlet+new V(14*f*f+4*f*Math.Sin(angle),6*f*Math.Cos(angle),48*f);
            m.Haze(p,air.Right,air.Up,5+f*10,i%2==0?0x384556:0x1C2637,
                114*opacity*(1-f)*Math.Min(1,8*f),angle);
        }
        if(wreck&&age<3)
            m.Haze(outlet,air.Right,air.Up,12+2*Math.Sin(16*time),0xFF8124,140*(1-age/3),age);
        if(!worn)return;
        for(int i=0;i<4;i++)
        {
            double phase=time*2.7+.17*i;
            double f=phase-Math.Floor(phase);
            if(f>.7)continue;
            V branch=new V(-12-2*i,14-6*i,17);
            V Tip(double a)=>outlet+branch*a-Z*(74*a*a);
            m.Streak(Tip(Math.Max(0,f-.09)),Tip(f),.67,i%2==0?0xFF8A28:0xFFDC61);
        }
    }

    private static void ExtractorDebris(Mesh m,V o,double age,bool mid,bool fine)
    {
        V x=new(1,0,0),y=new(0,1,0);
        const int soot=0x252629,black=0x171C22,rust=0x704838;
        int embers=age<.7?0xFFAD44:age<2.6?0xE25127:0x693E32;
        m.Round(o+Z*4,o+Z*8,x,19,19,black,.7);
        if(!mid)return;
        for(int k=0;k<7;k++)
        {
            double a=k*2.4;
            V d=new(Math.Cos(a),Math.Sin(a),0),u=Z.Cross(d);
            double distance=14+4*(k%3);
            V post=o+d*distance+Z*3;
            m.Part(post,post+d*(2+k%4)+Z*(6+k*7%10),u,4,3,k%3==0?rust:soot,.56);
            if(fine)m.Part(post+Z*5,post+u*(8*Math.Sin(a))+d*5+Z*12,d,.93,.6,0x83969A);
        }
        m.Round(o+Z*6,o+Z*11+x*3,y,13,13,soot,.72);
        m.Round(o+Z*10+x*2,o+Z*11.4+x*3,y,7,7,embers);
        m.Part(o-y*17-x*6+Z*11,o+y*9+x*15+Z*13,x,3,3,black);
        if(fine)for(int k=0;k<5;k++)
        {
            V p=o+Z*9+x*(k*3-8);
            m.Part(p,p+y*(11-k*3)+Z*3,x,.75,.66,embers);
        }
    }
}
