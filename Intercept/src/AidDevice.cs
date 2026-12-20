namespace CadDustLab;

internal static partial class WorldArt
{
    private static V DeviceAnchor(ActorView actor,V foot,V f)
    {
        double lower=Math.Min(1,actor.CareProgress*6);
        return foot+f*20+Z*((actor.IsCt?29:36)-lower*14+Math.Cos(actor.WorkPhase*2)*.9);
    }

    private static void AidDevice(Mesh m,ActorView actor,V target,V foot,V f,V r,bool fine)
    {
        var anchor=DeviceAnchor(actor,foot,f);
        var point=target-Z*52;
        const int carbon=0x143147,porcelain=0xE2F3FF;
        int neon=actor.IsCt?0x67E7FF:0x50FFBF;
        m.Part(anchor-Z*3,anchor+Z*3,r,6,5,carbon,.87);
        m.Part(anchor+Z*3,anchor+Z*4,r,4.7,4.3,porcelain);
        m.Part(anchor+Z*4,anchor+Z*4.4,r,1.1,3.8,neon);
        m.Part(anchor+Z*4,anchor+Z*4.4,r,3.8,1.1,neon);
        double t=actor.CareProgress*4%1;
        V start=anchor+f*4;
        if(!fine||(start-point).Length<4)return;
        // Two moving tips sweep the body. The effect stays attached in world space.
        for(int s=-1;s<=1;s+=2)
        {
            var port=start+r*(3.7*s);
            var end=point+r*(s*(6-3*t))+f*(Math.Cos(t*Math.Tau)*3);
            m.Part(port-f*3,port+f*3,r,1.8,2.1,porcelain,.72);
            m.Part(port,end,r,.48,.48,neon,.66);
            var pulse=port+(end-port)*t;
            m.Part(pulse-Z*1.1,pulse+Z*1.1,r,1.5,1.5,0xF5FFFF);
        }
        for(int j=0;j<8;j++)
        {
            double phi=j*Math.PI/4+t*.6;
            V d=r*Math.Cos(phi)+f*Math.Sin(phi);
            V tangent=r*Math.Sin(phi)-f*Math.Cos(phi);
            V part=point+d*(10+t*7)-Z*(6-t*5);
            m.Part(part-tangent*3,part+tangent*3,d,.56,.64,neon);
        }
    }
}
