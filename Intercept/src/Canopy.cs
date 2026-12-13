using System.Collections.Concurrent;

namespace CadDustLab;

internal static partial class WorldArt
{
    // Fixed seat geometry is lit, clipped and projected just once per chassis.
    private static readonly ConcurrentDictionary<(int Type,bool East),ScreenPolygon[]> Canopies=new();
    internal static ScreenPolygon[] Canopy(int type,bool east)=>Canopies.GetOrAdd((type,east),
        static key=>BuildCanopy(key.Type,key.East));

    private static ScreenPolygon[] BuildCanopy(int type,bool east)
    {
        var mesh=new Mesh(default,-5700);
        V forward=new(0,1,0),right=new(1,0,0);
        bool air=type==3;
        int trim=east?0x33DDCE:0xF79042,steel=east?0x355D69:0x495968,housing=east?0x183640:0x273546;
        int shoulder=type switch{1=>-89,2=>-12,3=>-146,_=>-38};
        for(int s=-1;s<=1;s+=2)
        {
            V P(double x,double y,double z=72)=>new(s*x*z/720,z,y*z/720);
            // The outside rails are inset on the two heavier chassis.
            V l=P(825,shoulder+103),k=P(716,shoulder-41),n=P(620,-209),q=P(424,-222);
            void Rail(V a,V b,double width,int color,double tip=1)=>mesh.Part(a,b,forward,1.15,width,color,tip);
            Rail(l,k,air?1.4:3.3,steel);
            Rail(k,n,air?1.6:2.45,housing,1.56);
            Rail(n,q,2.7,steel,.8);
            Rail(q,P(264,-308),2.1,housing,.75);
            Rail(P(715,shoulder-38,68),P(654,shoulder*.35-147,68),.38,trim);
            Rail(P(614,-208,68),P(487,-216,68),.38,trim);
            Rail(P(838,385),P(air?670:578,458),2.95,housing,.36);
            if(east)
            {
                Rail(P(852,276),P(766,184),1.48,steel,.24);
                Rail(P(807,274),P(745,204),.36,trim,.08);
                Rail(P(703,shoulder-43),P(581,-201),1.16,steel,.08);
                for(int i=0;i<3;i++)
                    Rail(P(486-i*20,-203+i*2),P(461-i*20,-215+i*2),.53,trim,.27);
            }
            else
            {
                var joint=P(717,shoulder-43,68);
                mesh.Round(joint-forward,joint+forward,right,2.38,2.38,housing,1.28);
                mesh.Round(joint-forward*1.35,joint-forward,right,1.15,1.15,steel);
                for(int i=0;i<3;i++)
                    Rail(P(782-i*19,408+i*6,68),P(792-i*19,421+i*6,68),.49,trim);
            }
            if(type is 2 or 4)
            {
                Rail(P(803,372),P(786,110),1.75,housing,.6);
                Rail(P(791,101),P(778,26),.64,steel,.34);
            }
        }
        var result=new List<ScreenPolygon>();
        foreach(var face in mesh.Sorted())
        {
            var poly=Scene.ProjectPoints(face.Points,default,right,Z,forward);
            if(poly.Length>=3)result.Add(new(poly,face.Color));
        }
        return result.ToArray();
    }
}
