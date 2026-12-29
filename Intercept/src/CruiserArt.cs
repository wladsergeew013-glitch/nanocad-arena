namespace CadDustLab;

internal static partial class WorldArt
{
    // Hull sections use the same local coordinates as CruiserView.Intersect.
    // Keep detail underneath the craft where it is visible to infantry.
    private static void DrawCruiser(Mesh m,AirFrame frame,bool east,double time,bool wreck,bool hit,V? mark,bool detail)
    {
        V P(double x,double y=0,double z=0)=>frame.Point(x,y,z);
        var f=frame.Forward;var r=frame.Across;var u=frame.Up;
        int dark=wreck?0x252A32:east?0x172736:0x303743;
        int hull=wreck?0x594941:hit?0xFFD19C:east?0x445C72:0xB6AF99;
        int trim=wreck?0x854638:hit?0xFFF4C7:east?0x769CA4:0xE2DFCB;
        int stripe=wreck?0xE87938:east?0x28B2A5:0xE45D23;
        int light=wreck?0xFF9235:east?0x79FFEF:0xFFCD68;
        int core=wreck?0xFFD17C:east?0xD6FFF7:0xFFFBD4;
        double flicker=.5+.5*Math.Sin(time*24);
        void Burner(V tail,double size,double length)
        {
            m.Round(tail+f*10,tail,r,size*1.14,size*1.14,dark,.94);
            m.Round(tail,tail-f*4,r,size,size,stripe,.92);
            double fire=length*(1+.19*flicker);
            m.Round(tail-f*4,tail-f*fire,r,size*.87,size*.87,light,.12);
            m.Round(tail-f*4,tail-f*fire*.75,r,size*.72,size*.72,core,.01);
        }
        if(!east)
        {
            // Rampart. A wide armoured bridge, stepped keel and wing engines.
            m.Part(P(-143),P(113),r,37,23,hull);
            m.Part(P(113),P(172,0,1),r,37,23,trim,.47);
            m.Part(P(-97,0,-13),P(132,0,-10),r,27,15,dark,.68);
            m.Part(P(-116,0,15),P(109,0,16),r,31,11,trim,.78);
            m.Part(P(-80,0,18),P(-73,0,39),r,27,24,hull,.72);
            m.Part(P(-75,0,36),P(13,0,34),r,24,10,dark,.67);
            m.Part(P(-55,0,44),P(15,0,41),r,23,3,trim,.8);
            m.Part(P(-60,0,38),P(14,0,35),r,24.5,2,0x77DFF4,.75);
            m.Part(P(77,0,0),P(92,0,0),r,38,25,stripe);
            m.Part(P(98,0,0),P(102,0,0),r,38,25,dark);
            m.Part(P(143,0,-2),P(171,0,1),r,28,5,dark,.74);
            for(int i=-1;i<=1;i+=2)
            {
                m.Part(P(-76,26*i),P(-98,57*i),f,41,10,dark,.84);
                m.Part(P(27,25*i,1),P(9,53*i,0),f,23,9,hull,.86);
                m.Part(P(-143,57*i),P(39,57*i),r,17,17,dark,.9);
                m.Part(P(39,57*i),P(74,54*i,-2),r,16,15,stripe,.46);
                m.Part(P(-114,57*i,2),P(31,57*i,2),r,18,16,trim,.9);
                m.Part(P(-22,57*i,2),P(-2,57*i,2),r,18,16,stripe);
                m.Part(P(-118,63*i,6),P(-144,68*i,36),r,5,16,hull,.52);
                m.Part(P(-140,67*i,30),P(-147,68*i,38),r,4,10,stripe,.67);
                m.Part(P(-116,57*i,-16),P(48,57*i,-15),r,9,3,dark);
                m.Part(P(-68,57*i,-19),P(29,57*i,-18),r,3,1.3,light);
                Burner(P(-154,57*i),13,42);
                Burner(P(-149,17*i),11,32);
                if(!detail)continue;
                m.Part(P(-139,32*i,-9),P(61,32*i,-8),r,7,8,dark,.8);
                for(int j=0;j<5;j++)
                {
                    double x=-126+j*37;
                    m.Part(P(x,35*i,-8),P(x+29,35*i,-8),r,5,7,hull,.83);
                    m.Part(P(x+7,40.5*i,-9),P(x+21,40.5*i,-9),r,1,1.8,light);
                    m.Part(P(x,18*i,-25),P(x+28,18*i,-25),r,6,2,hull,.92);
                }
                for(int j=0;j<3;j++)
                {
                    double x=-93+15*j;
                    m.Part(P(x,73*i),P(x+8,73*i),r,3,9,dark);
                }
                m.Part(P(148,15*i,-4),P(168,15*i,-1),r,4,2,light);
            }
        }
        else
        {
            // Corona. A faceted central shell, two curved cutting vanes
            // and exposed longitudinal conduits around a suspended reactor.
            m.Round(P(-52),P(-143),r,44,28,hull,.43,detail);
            m.Round(P(-52),P(63,0,1),r,44,28,hull,.76,detail);
            m.Round(P(-82),P(-61),r,40,26,stripe,1.12,detail);
            m.Round(P(-66),P(32,0,-3),r,34,26,dark,.83,detail);
            m.Round(P(-81,0,13),P(-54,0,37),r,25,24,trim,.52,detail);
            m.Round(P(-55,0,38),P(13,0,19),r,11,5,stripe,.04);
            m.Round(P(53),P(78),r,28,21,dark,.62);
            m.Round(P(71),P(80),r,16,13,light,.76);
            m.Round(P(-56,0,-17),P(-56,0,-33),f,23,23,stripe,.75,detail);
            m.Round(P(-56,0,-32),P(-56,0,-38),f,15,15,light,.24,detail);
            Burner(P(-145),17,51);
            for(int i=-1;i<=1;i+=2)
            {
                m.Round(P(-95,8*i),P(-31,68*i),u,12,34,hull,.94);
                m.Round(P(38,19*i),P(4,67*i),u,13,29,trim,.86);
                m.Round(P(-10,64*i),P(-120,56*i),r,18,17,hull,.56,detail);
                m.Round(P(-10,64*i),P(78,56*i),r,18,17,trim,.54,detail);
                m.Round(P(-19,64*i),P(1,64*i),r,19,18,stripe,.93);
                m.Round(P(-94,56*i,-7),P(-9,69*i,-12),u,5,7,dark,1.25);
                m.Round(P(-9,69*i,-12),P(73,54*i,-9),u,6,9,dark,.4);
                m.Round(P(-66,62*i,-14),P(-10,66*i,-17),r,3,2,light);
                m.Round(P(-10,66*i,-17),P(52,60*i,-13),r,3,2,light,.22);
                m.Round(P(22,28*i,1),P(88,33*i,4),r,20,19,hull,.8,detail);
                m.Round(P(88,33*i,4),P(169,19*i,-2),r,16,15,trim,.18,detail);
                m.Round(P(82,33*i,4),P(91,33*i,4),r,17,16,stripe);
                m.Round(P(43,14*i,-6),P(97,20*i,0),u,6,4,dark);
                m.Round(P(97,20*i,0),P(161,16*i,-1),u,5,4,light,.24);
                Burner(P(-124,56*i),9,38);
                if(!detail)continue;
                for(int j=0;j<4;j++)
                {
                    double x=-89+23*j;
                    m.Round(P(x,35*i,-5),P(x+9,50*i,-19),f,4.6,4.2,stripe,.58);
                    m.Round(P(x+9,50*i,-19),P(x+13,54*i,-21),f,2.4,2.4,light,.06);
                }
                m.Round(P(38,27*i,14),P(110,29*i,13),r,6,3,dark,.55);
                m.Round(P(50,27*i,17),P(95,29*i,16),r,3,1.5,light,.48);
            }
        }
        V turret=P(30,0,-32);
        var axis=mark is {} pin?(pin-turret).Unit:(f-u*.72).Unit;
        var normal=axis.Cross(u);
        var across=normal.Length<.01?r:normal.Unit;
        m.Round(P(30,0,-15),turret-u*6,f,21,21,dark,.82,detail);
        m.Round(turret-u*4,turret-u*9,f,16,16,stripe,.82);
        for(int i=-1;i<=1;i+=2)
        {
            V barrel=turret+across*(i*7);
            m.Round(barrel,barrel+axis*24,across,6,6,dark,.72);
            m.Round(barrel+axis*20,barrel+axis*26,across,5,5,mark.HasValue?core:trim);
        }
        if(!wreck)return;
        for(int j=0;j<5;j++)
        {
            V at=P(55-j*42,j%2==1?-18:18,16);
            m.Round(at,at+Z*(47+27*Math.Sin(j+time*11))-f*69,r,12,14,0xFF7828,.08);
            m.Round(at+Z*6,at+Z*(28+21*Math.Sin(j+time*8))-f*53,r,9,10,0xFFDD72,.08);
        }
    }

    private static IEnumerable<Patch> CruiserWarning(Scene scene,CruiserView ship,double time,V eye,V pin)
    {
        var m=new Mesh(eye,-5844);
        double z=scene.TryGroundAt(pin,out V floor)?floor.Z-61:pin.Z-35;
        var ground=pin with{Z=z};
        double phase=Math.Clamp((ship.Fires-time)/CruiserView.Lead,0,1);
        V At(int i,double radius)=>ground+new V(Math.Sin(i*Math.PI/12),Math.Cos(i*Math.PI/12),0)*radius;
        for(int i=0;i<24;i+=2)
        {
            m.Part(At(i,CruiserView.Blast),At(i+1,CruiserView.Blast),Z,1.7,2.8,0xFF6540);
            if(phase>.03)m.Part(At(i,phase*100),At(i+1,phase*100),Z,1.4,2,0xFFDB76);
        }
        m.Round(ground,ground+Z*52,new V(1,0,0),2,2,0xFF6D42,.24);
        return m.Sorted();
    }
}
