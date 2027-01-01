namespace CadDustLab;
public readonly record struct LandingWave(V Origin,double Age,int Affected)
{
    internal const double Radius=180,Duration=.65,MinBoost=.24,MinDrop=105,Delay=5,Slow=2.25;
}
public sealed partial record CombatSnapshot
{
    public LandingWave? Landing {get;init;}
    public double Disrupted {get;init;}
}
public sealed partial class Combat
{
    private double highWater,paidBurn,waveReady,waveTime=-100;
    private V lastWave;
    private int affected;
    private LandingWave? CurrentWave=>Time-waveTime is >=0 and <LandingWave.Duration?
        new(lastWave,Time-waveTime,affected):null;

    private void CheckTouchdown(Player player,double dt)
    {
        jetFloor=player.Grounded;
        if(!Interceptor||Dead||Driving||AtGun||landingPlayer)
        {
            paidBurn=0;highWater=0;
            return;
        }
        // Measure the height of the boot, independent of crouching.
        var foot=player.Eye-new V(0,0,player.Crouched?30:64);
        if(thrusting)paidBurn+=dt;
        if(!player.Grounded)
        {
            if(paidBurn>0)highWater=Math.Max(highWater,foot.Z);
            return;
        }
        bool pulse=paidBurn>=LandingWave.MinBoost&&highWater-foot.Z>=LandingWave.MinDrop&&Time>=waveReady;
        paidBurn=0;highWater=foot.Z;
        if(!pulse)return;
        waveTime=Time;waveReady=Time+LandingWave.Delay;lastWave=foot;affected=0;
        var origin=foot+new V(0,0,24);
        foreach(var b in Bots)
        {
            if(!b.Alive||b.IsCt||b.Pilot||Math.Abs(b.Eye.Z-64-foot.Z)>52||Across(b.Eye,origin)>LandingWave.Radius)continue;
            if(FireTrace(origin,b.Eye-new V(0,0,35))<.999)continue;
            b.DisruptedUntil=Time+LandingWave.Slow;
            affected++;
        }
        WorldSound(Sound.Pulse,origin);
        if(affected>0)Show($"Ударная волна   /   Замедлено   {affected}",$"Landing pulse   /   Slowed   {affected}");
    }
}
internal static partial class WorldArt
{
    private static IEnumerable<Patch> LandingRing(Scene scene,LandingWave wave)
    {
        const int steps=40;
        double t=wave.Age/LandingWave.Duration;
        double radius=4+(LandingWave.Radius-4)*(1-(1-t)*(1-t)),width=5+12*t;
        var fade=(byte)(223*Math.Min(1,(1-t)*1.69));
        V center=wave.Origin+Z*(3+t*4);
        V At(int i)=>new(Math.Cos(i*Math.Tau/steps),Math.Sin(i*Math.Tau/steps),0);
        var previous=At(0);
        for(int i=1;i<=steps;i++)
        {
            var next=At(i);
            var mid=(previous+next)*(.5*radius);
            if(scene.Trace(center+Z*19,center+mid+Z*21)>.999)
            {
                V a=center+previous*radius,b=center+next*radius;
                yield return new Patch(new[]{a,b,b-next*width,a-previous*width},0x59FDF2,FaceId:-5960){Opacity=(byte)(fade*.55)};
                yield return new Patch(new[]{a,b,b+Z*2.35,a+Z*2.35},0xE2FFFF,FaceId:-5960){Opacity=fade};
                if(i%3==0)
                {
                    var q=a+Z*((3+i%11)*t*2.4);
                    yield return new Patch(new[]{q,q+(b-a)*.16,q-next*7+Z*3},0x6EFFF9,FaceId:-5960){Opacity=fade};
                }
            }
            previous=next;
        }
    }
}
