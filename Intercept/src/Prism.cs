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
        if(Time<veilEnd){veilEnd=0;CloseSound(Sound.Reveal,lastEye,true);return;}
        if(Time<veilReady)return;
        veilEnd=Time+6;veilReady=Time+24;CloseSound(Sound.Cloak,lastEye,true);
    }
    private void TryVeil(Bot b)
    {
        if(!Scout(b)||b.VeilReady>Time||b.SlashTarget!=0||
            b.Health<RatedHealth(b,15)||b.Pilot)return;
        if(b.HitUntil<=Time&&Time-b.LastSeen>1.3)return;
        b.VeilEnd=Time+6;b.VeilReady=Time+24;CloseSound(Sound.Cloak,b.Eye);
    }
}
internal static class Refraction
{
    // Sweep from the feet to the sensor. Once the suit has phased in, even
    // the emitters, blades and shoulder lights transmit the background.
    internal static IEnumerable<Patch> Draw(IEnumerable<Patch> body,ActorView actor,double t,V eye)
    {
        if(actor.Veil<=0)return body;
        return Sweep(body,actor,t,eye);
    }
    private static IEnumerable<Patch> Sweep(IEnumerable<Patch> body,ActorView actor,double t,V eye)
    {
        double range=(eye-actor.Eye).Length;
        var sight=(eye-actor.Eye).Unit;
        double near=1-Math.Clamp((range-98)/330,0,1);
        double fade=Math.Max(.105/(1+range/1740),1-Math.Clamp((range-192)/570,0,1));
        double close=Math.Clamp((221-range)/130,0,1);
        double front=actor.Veil*111-14;
        int phase=(int)(t*72+actor.Id*29)&255;
        double transition=Math.Sin(Math.PI*actor.Veil);
        foreach(var p in body)
        {
            var v=p.Points;
            if(v.Length<3)continue;
            double height=Math.Clamp(p.Center.Z-actor.Eye.Z+64,-4,82);
            double diff=height-front;
            if(diff>=10){yield return p;continue;}
            if(diff>1)
            {
                double show=(diff-1)/9;
                yield return new(v,p.Color,FaceId:p.FaceId){Opacity=(byte)(255*show*show)};
                continue;
            }
            double facing=Math.Abs((v[1]-v[0]).Cross(v[2]-v[0]).Unit.Dot(sight));
            bool edge=facing<.28;
            double band=transition*Math.Max(0,1-Math.Abs(diff+3)/6);
            double glint=Math.Max(0,1-Math.Abs(height-((t*19+actor.Id*5)%126-23))/2.3);
            // The serial and parallel rasterisers refract the colour at
            // this pixel. The vector fallback gets a soft neutral facet.
            byte alpha=(byte)Math.Clamp(near*(edge?39:13)+close*(edge?55:23)+near*glint*19+band*(59+67*near),0,219);
            int strength=(int)Math.Min(246,fade*(82+near*56)+(edge?40:12)*fade+band*115);
            if(strength==0&&alpha==0)continue;
            int color=band>.24?0xA1F4F4:edge?0x93ADB8:0x688190;
            yield return new(v,color,FaceId:p.FaceId)
                {Opacity=alpha,Mirage=(ushort)((Math.Max(1,strength)<<8)|phase)};
        }
    }
    internal static void Hand(List<ScreenPolygon> list,int start,CombatSnapshot game)
    {
        if(game.Veil<=0)return;
        double line=game.Veil*910-480;
        int phase=(int)(game.Time*72)&255;
        for(int i=start;i<list.Count;i++)
        {
            var p=list[i];
            if(p.Points.Length==0)continue;
            double y=0;
            foreach(var v in p.Points)y+=v.Y;
            double d=y/p.Points.Length-line;
            if(d>22)continue;
            double band=Math.Max(0,1-Math.Abs(d)/25);
            // The operator retains the thin electrode edges and travelling
            // discharge. Other players see only the world-space refraction.
            if(p.Color is 0xA6FFFF or 0x55E9FF or 0xDCFFFF or 0xF5FFFF)
            {
                list[i]=p with{Color=0x9DEFFF,Opacity=(byte)(p.Color==0xDCFFFF?152:57)};
                continue;
            }
            bool luminous=p.Color is 0x7BFFF4 or 0x70FFF2 or 0xA7FFF8 or 0xFFFFFF or 0x65FFFF;
            int color=band>.4?0xCDFDF8:luminous?0x86F8F3:0x60889C;
            list[i]=p with{
                Color=color,Opacity=(byte)Math.Clamp((luminous?116:33)+125*band,0,240),
                Mirage=(ushort)(((int)(122+112*band)<<8)|phase)};
        }
    }
}
