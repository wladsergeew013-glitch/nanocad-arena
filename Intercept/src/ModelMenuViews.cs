using System.IO;

namespace CadDustLab;

// Small, self-contained illustrations for a transient drawable. No raster
// reference, font installation, hatch, layer or block is added to the DWG.
internal sealed partial class ModelMenu
{
    private static void Port(Plate g)
    {
        g.Box(0,0,474,142,0x904557);
        g.Box(0,28,474,32,0xC75950);
        g.Box(0,60,474,55,0xE9804F);
        g.Disc(314,63,45,0xFFC768);
        g.Disc(314,63,37,0xFFE599);
        g.Poly(0x653D55,76,15,155,8,207,16,240,22,92,22);
        g.Poly(0xF99258,202,36,279,39,302,43,196,43);
        g.Poly(0xFFB163,339,56,413,49,468,49,465,52,346,59);
        g.Poly(0x7F4450,0,107,137,69,199,80,254,64,344,89,387,61,474,85,474,113,0,113);
        for(int i=0;i<10;i++)
        {
            int x=85+36*i,h=(i*19+5)%27+4;
            g.Box(x,103-h,34,h,0x423349);
            g.Box(x+3,103-h,27,2,0xBB6556);
        }
        g.Box(0,103,474,39,0xD8874C);
        g.Poly(0xF9B560,0,124,170,104,235,119,380,112,474,128,474,142,0,142);
        g.Poly(0x9E4940,140,130,287,122,333,138,223,135,118,142);
        // A beached hull, bridge and broken mast in front of the salt pan.
        g.Poly(0x392937,78,94,152,99,212,97,195,120,110,114);
        g.Poly(0x873936,96,107,204,110,196,118,110,114);
        g.Box(123,82,24,17,0x372B3C);g.Box(118,81,35,6,0x362333);
        g.Box(121,82,29,2,0xFFB05A);g.Line(129,84,135,65,2,0x35283B);
        g.Poly(0xE39952,53,124,124,111,205,121,247,119,251,124);
        for(int i=0;i<9;i++)g.Box(88+27*i,123+(i*7)%17,17+i*2,1,0xEAB664);
        // Two different cranes across the basin.
        g.Line(160,105,182,50,5,0x322738);g.Line(193,104,181,50,5,0x322738);
        g.Line(148,68,257,66,5,0x332D42);g.Line(181,50,239,65,2,0x322738);
        g.Line(239,67,239,88,1.5,0x322738);g.Box(236,85,6,6,Dark);
        const int teal=0x102032;
        g.Poly(teal,326,130,352,29,389,29,416,130,397,130,379,60,363,60,344,130);
        g.Line(346,80,390,80,8,teal);g.Line(367,14,356,61,6,teal);
        g.Line(367,14,386,58,6,teal);g.Line(367,16,247,53,2,teal);
        g.Line(367,16,426,35,3,teal);g.Line(229,53,445,36,9,teal);
        g.Line(229,49,428,33,1.8,0xFFB568);
        g.Box(340,42,49,18,0x1D2839);g.Box(342,43,3,16,Heat);
        for(int i=0;i<3;i++)g.Box(349+i*10,44,7,5,0xFFCF78);
        g.Line(278,48,278,86,2,teal);g.Line(301,47,301,86,2,teal);
        g.Box(265,84,48,4,teal);g.Box(259,88,62,20,0x6B3338);g.Box(259,88,62,3,0xFC9A56);
        for(int i=0;i<7;i++)g.Box(262+i*8,92,5,14,0xA74537);
        for(int j=0;j<3;j++)
        {
            int a=345+j*43,b=113-j*13;
            g.Box(a,b,43,142-b,0x0B1929);
            g.Box(a,b,43,3,j==1?Heat:0x5698A0);
            for(int i=0;i<4;i++)g.Box(a+4+10*i,b+5,6,137-b,j==1?0x913C33:0x244A56);
        }
    }

    private static void Snow(Plate g)
    {
        g.Box(0,0,474,142,0x5E8FB4);g.Box(0,25,474,39,0x8EC6DD);
        g.Box(0,64,474,78,0xF6DBB6);g.Disc(242,48,31,0xFFF4CB);
        g.Poly(0x397199,0,85,155,13,192,50,214,29,295,91,431,21,474,61,474,124,0,124);
        g.Poly(0xDAF6FF,125,30,155,13,185,43,157,31,148,39,153,25);
        g.Poly(0xC4ECFF,192,50,214,29,251,57,218,43,213,50,208,42);
        g.Poly(0x25516D,68,107,114,80,183,68,247,95,333,53,456,89,474,120,68,120);
        for(int i=0;i<8;i++)
        {
            int a=167+i*31,b=51+((i*71)%39);
            g.Box(a,b,22,106-b,0x41698A);g.Box(a,b,22,4,Sky);g.Box(a+17,b+4,5,102-b,0x204464);
        }
        g.Box(0,104,474,38,0x5D96B3);
        g.Poly(0xBCE7F5,197,142,277,113,351,113,389,142);
        for(int i=0;i<5;i++)g.Box(249+i*15,118+4*i,i*7+17,2,0xE7FBFF);
        for(int i=0;i<3;i++)
        {
            int a=i==0?107:i==1?355:399,b=i==0?49:i==1?29:3;
            g.Box(a,b,58,118-b,0x174266);g.Box(a+48,b,10,118-b,0x0F263F);
            g.Box(a-6,b,35,4,Ink);g.Box(a+33,b,24,4,Ink);
            for(int j=0;j<4;j++)
            {
                int y=b+10+15*j;
                g.Box(a-2,y+7,51,3,0x78B7CF);
                for(int k=0;k<3;k++)g.Box(a+k*14+4,y,10,7,(j*3+k+i*2)%7==0?0xFFD19C:0x071F36);
            }
            g.Box(a+23,b-3,13,3,0x203D53);
        }
        g.Box(167,93,191,8,0x0A3553);g.Box(167,92,193,2,Ink);
        g.Box(217,101,8,17,0x0F2F42);g.Box(318,101,9,9,0x0F2F42);
        g.Poly(0xD6F4FF,60,142,84,103,152,91,202,116,272,124,220,142);
        g.Poly(0x7CB4CF,70,142,137,118,178,114,195,124,237,131,207,142);
        g.Poly(0x9CCCE1,332,107,444,94,474,83,474,142,427,142);
        g.Poly(0xE3F8FF,335,106,407,97,474,82,474,97,411,102,368,118);
        g.Poly(0x174565,343,133,424,113,462,116,474,109,474,142,386,142);
        for(int i=0;i<32;i++)g.Box(112+i*97%347,8+i*41%110,i%3+1,i%3+1,0xDEF7FF);
    }

    private static void Foundry(Plate g)
    {
        const int soot=0x251D2C;
        g.Box(0,0,474,142,0x512734);
        g.Box(0,48,474,94,0x913C2A);
        g.Poly(0xCB4D23,71,132,147,72,187,94,269,64,340,41,437,85,474,142,70,142);
        g.Box(0,121,474,21,soot);
        for(int i=0;i<5;i++)
        {
            int a=77+i*54,b=8+(i*43)%37;
            g.Box(a,b,21,112-b,0x452332);g.Box(a,b,5,108-b,0x6F3233);
            g.Box(a-2,b+6,25,4,0x221E2E);g.Box(a-2,b+18,25,3,0x221E2E);
            g.Box(a+19,b,3,102-b,Heat);g.Box(a-4,b-4,29,4,0x1E1C2A);
        }
        g.Box(0,55,281,5,0x281C26);g.Box(60,108,236,16,0x341E2A);
        g.Line(89,115,279,78,10,soot);g.Line(97,108,277,74,2,Heat);
        for(int i=0;i<10;i++)g.Box(97+i*16,110,9,6,0xFF7E30);
        g.Line(258,0,315,62,6,soot);g.Line(425,0,380,43,8,soot);
        g.Poly(0x21202D,274,40,362,7,404,58,322,98);
        g.Poly(0x485061,279,41,363,11,370,19,284,50);
        g.Poly(0x792F26,284,55,375,25,390,48,308,83);
        g.Line(305,85,395,46,6,soot);
        g.Poly(0xFF6D24,307,80,365,45,399,48,411,61,383,79,336,100,308,93);
        g.Poly(0xFFBE49,317,83,365,53,396,54,390,66,332,94,313,89);
        g.Poly(0xFFF190,309,86,347,74,322,89,309,136,283,136);
        g.Poly(0xFF9A32,305,92,301,114,294,135,272,138,284,114);
        g.Poly(0xFF6621,212,142,267,122,366,125,446,142);
        g.Poly(0xFFC249,238,141,278,130,324,129,367,141);
        g.Box(433,0,41,142,0x161C29);g.Box(423,37,10,105,0x412432);
        g.Box(423,49,3,70,0xFF632B);
        for(int i=0;i<35;i++)g.Box(202+i*31%222,66+i*29%69,i%3+1,4,0xFFE08B);
    }

    // Bake the original two Windows portraits into short strips once, so the
    // CAD shell and SDL can use the same art without a PNG decoder or file paths.
    private static readonly Lazy<ScreenPolygon[][]> Portraits=new(ReadPortraits);
    private static ScreenPolygon[][] ReadPortraits()
    {
        using var stream=typeof(ModelMenu).Assembly.GetManifestResourceStream("Intercept.advisors.mesh")
            ?? throw new InvalidDataException("Missing advisor portraits");
        using var data=new BinaryReader(stream);
        stream.Position=32; // SHA-256 of advisors.png, checked by --verify.
        int size=data.ReadByte();
        if(size==0)throw new InvalidDataException("Empty advisor portraits");
        var pair=new ScreenPolygon[2][];
        for(int i=0;i<2;i++)
        {
            var card=Cards[3+i];
            var g=new Plate {Left=card.X+5,Top=card.Y+4};
            double step=(card.Height-7.0)/size;
            for(int y=0;y<size;y++)
            for(int x=0;x<size;)
            {
                int run=data.ReadByte();
                if(run==0||x+run>size)throw new InvalidDataException("Invalid portrait run");
                int ink=data.ReadByte()<<16|data.ReadByte()<<8|data.ReadByte();
                g.Box(step*x,step*y,step*run,step,ink);
                x+=run;
            }
            pair[i]=g.Frame.Polygons.ToArray();
        }
        if(stream.Position!=stream.Length)throw new InvalidDataException("Unexpected portrait data");
        return pair;
    }

    private static void Badge(Plate g,bool east)
    {
        int c=east?Sea:Heat;
        g.Poly(east?0x1D5759:0x71403C,0,0,125,0,97,112,0,112);
        g.Poly(0x0C1A28,0,112,0,93,40,76,85,78,117,105,117,112);
        if(east)
        {
            g.Poly(c,60,15,95,28,91,65,80,81,60,96,40,81,29,65,25,28);
            g.Poly(0x0C1A28,60,23,87,33,84,62,74,77,60,87,46,77,36,62,33,33);
            g.Poly(c,43,42,57,37,57,75,45,63);
            g.Poly(0xF5FAFC,63,37,77,42,75,63,63,75);
        }
        else
        {
            g.Poly(0xF5FAFC,60,16,98,73,60,53);g.Poly(0xF5FAFC,60,16,60,53,22,73);
            g.Poly(c,60,61,89,77,80,89,60,77);g.Poly(c,60,61,60,77,40,89,31,77);
        }
    }
}
