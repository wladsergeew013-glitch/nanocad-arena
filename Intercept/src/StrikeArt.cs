namespace CadDustLab;

internal static partial class WorldArt
{
    // Dominion strike aircraft have swept, high-visibility wings, a recessed
    // tandem cockpit and twin canted rudders. The Collective's airframe is a
    // split crescent with a sensor keel and outboard plasma nacelles.
    private static void AttackJet(Mesh m,AirPass pass,double now,AirFrame plane)
    {
        bool east=pass.Side<0;
        V P(double x,double y=0,double z=0)=>plane.Point(x,y,z);
        var f=plane.Forward;var r=plane.Across;var u=plane.Up;
        int plate=east?0x167F7B:0x8293A2,bright=east?0xE0F3EB:0xDCE5E3;
        int armor=east?0x204853:0x344256,accent=east?0x3BD7BD:0xF36326;
        int glow=east?0x77FFF9:0xFFBD5C;
        const int carbon=0x101E2B;
        void Skin(double y0,double x0,double chord0,double y1,double x1,double chord1,double z,double h,int c)
        {
            // The leading and trailing edges have independent sweep.
            var a=P(x0,y0,z);var b=P(x1,y1,z);var d=P(x0-chord0,y0,z);var c1=P(x1-chord1,y1,z);
            var n=u*h;
            m.Quad(a+n,b+n,c1+n,d+n,c);
            m.Quad(d-n,c1-n,b-n,a-n,c);
            m.Quad(a-n,b-n,b+n,a+n,bright);
            m.Quad(d+n,c1+n,c1-n,d-n,armor);
            m.Quad(c1-n,c1+n,b+n,b-n,armor);
        }
        m.Bevel(P(-81),P(37),r,east?24:19,14,armor,.94);
        m.Bevel(P(-65,0,3),P(36,0,3),r,east?23:19,16,plate,.88);
        if(!east)
        {
            m.Bevel(P(34),P(96,0,-1),r,17,14,bright,.42);
            m.Bevel(P(94,0,-1),P(123,0,-1),r,7.8,6,carbon,.06);
            m.Bevel(P(18,0,13),P(53,0,13),r,11,11,carbon,.94);
            m.Bevel(P(22,0,17),P(52,0,17),r,10,10,0x236582,.88);
            m.Bevel(P(51,0,17),P(75,0,8),r,9,10,0x4384A2,.48);
            m.Bevel(P(-31,0,18),P(24,0,16),r,4,3,accent,1.56);
            m.Part(P(67,0,-8),P(69,0,-8),r,8,2,glow);
        }
        else
        {
            m.Bevel(P(33),P(94,0,-1),r,22,14,bright,.58);
            m.Bevel(P(91,0,-1),P(105,0,-2),r,13,9,armor,.56);
            m.Round(P(102,0,-2),P(107,0,-2),r,6,4,glow,.81,true);
            m.Round(P(5,0,17),P(68,0,12),r,12,10,carbon,.56);
            m.Round(P(23,0,23),P(54,0,19),r,6,5,accent,.68);
            m.Bevel(P(-82,0,1),P(-116,0,8),r,13,10,bright,.18);
        }
        m.Bevel(P(-54,0,-11),P(57,0,-10),r,16,7,carbon,.60);
        m.Bevel(P(-43,0,-16),P(38,0,-15),r,6,3,accent,.65);
        for(int s=-1;s<=1;s+=2)
        {
            if(east)
            {
                Skin(11*s,23,105,66*s,34,98,1,4,plate);
                Skin(66*s,34,98,109*s,61,72,1,3.8,bright);
                Skin(109*s,61,72,127*s,110,24,1,3.8,armor);
                Skin(78*s,29,25,120*s,75,10,1,4.35,accent);
                Skin(16*s,-49,17,63*s,-36,12,1,4.42,armor);
                m.Bevel(P(41,88*s,1),P(126,127*s,6),u,5,8,plate,.27);
                m.Bevel(P(57,99*s,-2),P(111,123*s,1),u,2,5,glow,.5);
                m.Part(P(-57,s*23,8),P(-110,s*59,36),f,20,3,bright,.22);
                m.Part(P(-66,s*33,16),P(-97,s*56,33),f,6,3.6,accent,.48);
            }
            else
            {
                Skin(11*s,47,114,103*s,-17,51,2,4,plate);
                Skin(103*s,-17,51,125*s,-41,21,2,3.9,accent);
                Skin(15*s,46,16,101*s,-15,9,2,4.5,accent);
                Skin(76*s,-17,51,84*s,-24,44,2,4.65,bright);
                Skin(17*s,-59,37,69*s,-90,12,4,3,armor);
                m.Part(P(-72,26*s,8),P(-103,44*s,54),f,21,4,armor,.37);
                m.Part(P(-93,40*s,43),P(-100,44*s,54),f,11,4.8,accent,.73);
                m.Round(P(40,22*s),P(-20,25*s),r,11,12,armor,1.21);
                m.Bevel(P(39,22*s),P(45,22*s,0),r,10,10,carbon,.81);
            }
            double y=(east?53:26)*s;
            var nozzle=P(-90,y,4);
            m.Bevel(P(east?28:10,y,6),P(-69,y,6),r,east?15:13,14,plate,.96);
            m.Bevel(P(-48,y,5),P(-72,y,5),r,east?16:14,15,bright,.92);
            m.Round(P(-69,y,4),nozzle,r,13.4,13.4,carbon,.79,true);
            m.Round(nozzle+f*3,nozzle,r,11,11,armor,.95,true);
            m.Round(nozzle,nozzle-f*2,r,8.5,8.5,glow,.89,true);
            m.EnginePlume(nozzle-f*2,f*(-1),now>pass.Last?144:99,7.9,now+s*.82,east);
            for(int j=0;j<3;j++)
            {
                var clip=P(-6,s*(45+15*j),-6);
                m.Bevel(clip+f*30,clip-f*39,r,2.1,5,carbon,.76);
                m.Part(clip+f*14,clip+f*15,r,2.4,5.3,glow);
            }
            m.Round(P(-46,12*s,-13),P(14,12*s,-13),r,2.7,2.7,bright,.8);
        }
        for(int i=pass.Done;i<pass.Impacts.Length;i++)
            if(now<=pass.Released(i))Charge(m,AirPass.Rack(plane,i),f,r,east);
    }

    private static void Charge(Mesh m,V center,V direction,V across,bool east)
    {
        int baseColor=east?0xA6CEC5:0x5C6C5A,lamp=east?0x52FFF0:0xFFAE33;
        var d=direction;
        var r=d.Cross(across).Length<.1?d.Cross(Z).Unit:d.Cross(across).Unit;
        m.Round(center-d*11,center+d*9,across,4.6,4.6,baseColor);
        m.Round(center+d*9,center+d*17,across,4.5,4.5,0x293441,.23);
        m.Round(center+d*6,center+d*9,across,4.8,4.8,lamp);
        m.Round(center-d*9,center-d*16,across,4.3,4.3,0x243241,.56);
        m.Part(center-d*10,center-d*17,r,4.2,1,0x223447,1.54);
        m.Part(center-d*10,center-d*17,across,4.2,1,0x223447,1.54);
        m.Round(center-d*16,center-d*17,across,2.6,2.6,lamp);
    }
}
