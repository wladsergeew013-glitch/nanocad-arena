namespace CadDustLab;
public sealed partial record CombatSnapshot
{
    public double Veil {get;init;}
    public double VeilSeconds {get;init;}
    public double VeilWait {get;init;}
}
public sealed partial class Combat
{
    private double veilEnd,veilReady;
    private static double Fade(double seconds)=>Math.Clamp(Math.Min(seconds/.65,(6-seconds)/.52),0,1);
    private double Veil=>!Dead&&!Driving&&PlayerTeam==Team.CT&&suit==3?Fade(veilEnd-Time):0;
    private bool SpotPlayer(V eye)=>Veil<.6||(lastEye-eye).Length<155;
    private bool SpotBot(Bot bot,V eye)=>!Scout(bot)||Fade(bot.VeilEnd-Time)<.6||(bot.Eye-eye).Length<155;
    private void VeilKey()
    {
        if(!Progression||!CanFight||suit!=3||Driving||PlayerTeam!=Team.CT)return;
        if(Time<veilEnd){veilEnd=Time;return;}
        if(Time<veilReady)return;
        veilEnd=Time+6;veilReady=Time+24;Cue(Sound.Warp);
    }
    private void TryVeil(Bot b)
    {
        if(!Scout(b)||b.VeilReady>Time||b.SlashTarget!=0||
            b.Health<15||b.Pilot)return;
        if(b.HitUntil<=Time&&Time-b.LastSeen>1.3)return;
        b.VeilEnd=Time+6;b.VeilReady=Time+24;
    }
}
internal static class Refraction
{
    // Sparse facets and a moving scan band work in the vector host too.
    internal static IEnumerable<Patch> Draw(IEnumerable<Patch> body,ActorView actor,double t,V eye)
    {
        if(actor.Veil<=0)return body;
        return Sweep(body,actor,t,eye);
    }
    private static IEnumerable<Patch> Sweep(IEnumerable<Patch> body,ActorView actor,double t,V eye)
    {
        double front=actor.Veil*83;
        double pulse=(t*28+actor.Id*3)%94-8;
        var sight=(eye-actor.Eye).Unit;
        bool far=(eye-actor.Eye).Length>630;
        foreach(var p in body)
        {
            double y=p.Center.Z-actor.Eye.Z+64;
            if(y>front+2){yield return p;continue;}
            if(Math.Abs(y-front)<2.6){yield return new(p.Points,0xCFFFFF,FaceId:p.FaceId);continue;}
            // The broad facets transmit the scene. The grazing faces catch the
            // light, so a moving silhouette is continuous and never shuffles at random.
            var v=p.Points;
            if(v.Length<3)continue;
            double facing=Math.Abs((v[1]-v[0]).Cross(v[2]-v[0]).Unit.Dot(sight));
            bool light=p.Color==0x50F9E3||p.Color==0xEAFFFF;
            if(!light&&facing>.52&&Math.Abs(y-pulse)>1.35&&!far)continue;
            int color=light?0x73F4EE:Math.Abs(y-pulse)<1.35?0x90DCD9:
                facing<.14?0x76B0BD:facing<.32?0x4F8294:0x446779;
            if(far&&!light&&((int)(y*.31)&1)==0)continue;
            yield return new(v,color,FaceId:p.FaceId);
        }
    }
    internal static void Hand(List<ScreenPolygon> list,int start,CombatSnapshot game)
    {
        if(game.Veil<=0)return;
        double line=game.Veil*710-450;
        int n=start;
        for(int i=start;i<list.Count;i++)
        {
            var p=list[i];double y=p.Points[0].Y;
            if(y>line+5)list[n++]=p;
            else if(Math.Abs(y-line)<6||p.Color==0x7BFFF4||i%11==0)list[n++]=p with{Color=Math.Abs(y-line)<6?0xB4FFFD:0x5D96AB};
        }
        list.RemoveRange(n,list.Count-n);
    }
}
