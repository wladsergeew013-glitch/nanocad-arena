namespace CadDustLab;
internal static partial class WorldArt
{
    // All moving parts are recessed into the walkable collection pad.
    private static IEnumerable<Patch> ScrapYard(MetalYard yard,V eye,double time)
    {
        V p=yard.Point-Z*63,x=new(1,0,0),y=new(0,1,0);
        const int amber=0xFFBC67,iron=0x253343;
        int color=yard.Locked?0xFF7348:yard.Owner==0?amber:Banner.Owner(yard.Owner);
        var m=new Mesh(eye,-18600-(int)yard.Point.X,pivot:p);
        m.Round(p-Z,p+Z*.8,x,47,47,iron);
        m.Round(p+Z*.81,p+Z*1.6,x,42,42,0x75889A);
        m.Round(p+Z*1.61,p+Z*2,x,35,35,0x111E2A);
        bool close=(eye-p).Length<690;
        for(int i=0;i<3;i++)
        {
            double pulse=yard.Owner==0||yard.Disputed?0:(1+Math.Sin(4*time-i*1.6))*.47;
            V a=p+x*((i-1)*-4)+y*((i-1)*14)+Z*(3.74+pulse);
            m.Part(a-x*18,a+x*18,x*.2+y,5.75,1.58,0x805136);
            m.Part(a-x*20+Z*2.35,a+x*16+Z*2.35,y,4.2,1.07,0xFFD49D,.93);
        }
        int count=close?24:12;
        double half=Math.PI/count;
        for(int i=0;i<count;i++)
        {
            double angle=2*half*i;
            V outwards=new(Math.Cos(angle),Math.Sin(angle),0),side=Z.Cross(outwards);
            if(i%2==0)
            {
                V q=p+outwards*39+Z*2.5;
                m.Part(q-side*4,q+side*4,Z,.8,2.4,color);
            }
            V rim=p+outwards*(Combat.YardRadius*Math.Cos(half));
            V span=side*(Combat.YardRadius*Math.Sin(half)-.85);
            int segment=i<Math.Abs(yard.Lift)*count?Banner.Owner(Math.Sign(yard.Lift)):color;
            if(close)m.Part(rim-span,rim+span,Z,.43,4,iron);
            m.Part(rim-span+Z*.69,rim+span+Z*.69,Z,.33,1.82,segment);
            if(!close||i%6!=0)continue;
            for(int j=-1;j<=1;j+=2)
            {
                var a=rim-outwards*19+Z*.6;
                m.Part(a,a+side*(j*11)+outwards*9,Z,.7,2.4,color);
                m.Part(a-outwards*10,a+side*(j*11)-outwards,Z,.7,1.98,amber);
            }
        }
        return m.Sorted();
    }
}
