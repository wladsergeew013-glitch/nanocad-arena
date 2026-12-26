namespace CadDustLab;
internal static partial class WorldArt
{
    // A recessed material press. Its rings and chevrons are on the floor,
    // leaving the whole capture zone walkable from every direction.
    private static IEnumerable<Patch> ScrapYard(MetalYard yard,V eye,double time)
    {
        V p=yard.Point-Z*63,x=new(1,0,0),y=new(0,1,0);
        int color=yard.Disputed?0xFF7449:yard.Owner==0?0xF2B761:Banner.Owner(yard.Owner);
        var m=new Mesh(eye,-18600-(int)yard.Point.X,pivot:p);
        m.Round(p-Z,p+Z,x,39,39,0x263542);
        m.Round(p+Z,p+Z*2,x,33,33,0x4C6472);
        m.Round(p+Z*2,p+Z*2.7,x,29,29,0x172935);
        bool close=(eye-p).Length<720;
        for(int i=0;i<3;i++)
        {
            double pulse=yard.Owner==0||yard.Disputed?0:(1+Math.Sin(4*time-i*1.6))*1.2;
            V a=p+x*((i-1)*11)+Z*(3.8+pulse);
            m.Part(a-y*15,a+y*15,x,4.4,1.8,color,.81);
        }
        for(int i=0;i<12;i++)
        {
            double angle=i*Math.PI/6;
            V outwards=new(Math.Cos(angle),Math.Sin(angle),0),side=Z.Cross(outwards);
            V q=p+outwards*34+Z*2;
            m.Part(q-side*6,q+side*6,Z,1.1,2.6,i%2==0?color:0x9AB5B9);
            if(!close)continue;
            V rim=p+outwards*99;
            m.Part(rim-side*10,rim+side*10,Z,.7,1.9,color);
            if(i%3!=0)continue;
            for(int j=-1;j<=1;j+=2)
                m.Part(rim-outwards*18,rim+side*(j*8)-outwards*10,Z,.9,1.8,color);
        }
        return m.Sorted();
    }
}
