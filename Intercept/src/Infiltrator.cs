namespace CadDustLab;
public sealed partial record CombatSnapshot { public int EdgeKit {get;init;} }
public sealed partial class Combat
{
    private int edgeKit;

    private bool Infiltrator=>Progression&&Side<0&&suit==3;
    private static readonly (int Reach,int Power,double Delay)[] Edges={(87,52,.29),(127,68,.59),(94,113,.91)};
    internal static string EdgeName(int index,UiLanguage lang)=>index switch{
        1=>lang.Pick("КОПЬЁ","LANCE"),2=>lang.Pick("РЕЗАК","CLEAVER"),_=>lang.Pick("КЛИНКИ","BLADES")};
    private bool InfiltratorKey(int key)
    {
        if(!Infiltrator||suitOpen||Dead||Driving||Menu>=6||MapOpen)return false;
        if(key=='B'||key==27||key=='H'||key=='Z'||key==KeyActions.LanguageKey)return false;
        if(Menu==0&&key=='8'){suitOpen=true;return true;}
        if(key is >= '1' and <= '3')
        {
            edgeKit=key-'1';CloseMenu();Cue(Sound.Shift);
            nextShot=Math.Max(nextShot,Time+.22);return true;
        }
        if(key=='0')CloseMenu();
        return true;
    }
    private bool Swipe(CameraPose camera)
    {
        var kit=Edges[edgeKit];var front=new V(Math.Sin(camera.Yaw),Math.Cos(camera.Yaw),0);
        nextShot=Time+kit.Delay;lastShot=Time;Shots++;veilEnd=0;
        Cue(Sound.Shift);
        bool Visible(V p)
        {
            var d=p-camera.Eye;
            return d.Length<=kit.Reach&&d.Unit.Dot(front)>(edgeKit==1?.83:.44)&&scene.Trace(camera.Eye,p)>.999;
        }
        foreach(var b in Bots.Where(b=>b.Alive&&b.Enemy).OrderBy(b=>(b.Eye-camera.Eye).Length))
        {
            if(!Visible(b.Eye))continue;
            bool ambush=(camera.Eye-b.Eye).Unit.Dot(new V(Math.Sin(b.Heading),Math.Cos(b.Heading),0))<-.6;
            Damage(b,ambush?kit.Power*2.15:kit.Power,true,b.Eye,item:EdgeName(edgeKit,Language));
            Hits++;if(edgeKit!=2)break;
        }
        foreach(var v in rival.Vehicles)if(v.Unit!=0&&v.AirUntil<=Time&&Visible(UnitCenter(v)))HitUnit(v,kit.Power*.48,true);
        foreach(var s in sectors)if(s.Owner==-Side&&s.Hull>0&&Visible(s.Center))BreakTower(s.Id,kit.Power*.6);
        if(Visible(Strongholds.Approach(false)))StrikeBase(false,kit.Power*.5,true);
        return true;
    }
    private bool Scout(Bot bot)=>Progression&&bot.IsCt&&bot.ScoutFrame&&bot.Role==0&&bot!=seat&&!bot.Pilot;
    private V ScoutApproach(Bot bot,V spot,double yaw,double distance)
    {
        var forward=new V(Math.Sin(yaw),Math.Cos(yaw),0);
        var side=new V(forward.Y,-forward.X,0);
        var delta=spot-bot.Eye;
        var direct=new V(delta.X,delta.Y,0).Unit;
        if(distance<56)return new();
        if(distance<93||Fade(bot.VeilEnd-Time)<.35)return direct;
        // Approach the blind side, but do not cut through walls or circle the target forever.
        var waypoint=spot-forward*62;
        if(delta.Dot(forward)<0)waypoint+=side*(delta.Dot(side)>0?-116:116);
        if(scene.Trace(bot.Eye,waypoint)<.999)return direct;
        var step=waypoint-bot.Eye;
        return new V(step.X,step.Y,0).Unit;
    }
    private void CloseFighter(Bot b,Player p,V target,Bot? victim)
    {
        if(Time<b.NextShot||Time<b.ReactAt||(target-b.Eye).Length>86||scene.Trace(b.Eye,target)<.999)return;
        double heading=victim?.Heading??p.Yaw;
        bool rear=(b.Eye-target).Unit.Dot(new V(Math.Sin(heading),Math.Cos(heading),0))<-.6;
        b.VeilEnd=0;b.NextShot=Time+.47;
        if(victim!=null)
        {
            Damage(victim,rear?113:46,false,target,b,"PRISM");
            if(!victim.Alive){b.Kills++;PayBot(b,280);}
        }
        else
        {
            HurtPlayer(rear?78:35,p,b.Eye);
            if(Dead){Earn(b);b.Kills++;PayBot(b,280);Record(b.Id,0,b.IsCt,"PRISM");}
        }
        RemoteAudio(b.Eye,target,false);
    }
}
internal static class EdgeArt
{
    internal static void Draw(List<ScreenPolygon> list,int model,double hit,double x,double y,double scale,double bob=0)
    {
        for(int s=-1;s<=1;s+=2)
        {
            if(s==-1&&model>0)continue;
            double sway=s*bob;
            void Shape(int color,params (int X,int Y)[] points)
            {
                list.Add(new(points.Select(q=>new V(x+s*scale*(q.X-hit*q.Y*(model==0?.48:model==1?.23:.63)+sway),y+scale*(q.Y+hit*(model==1?95:52)-sway),0)).ToArray(),color));
            }
            Shape(0x152436,(425,-60),(269,57),(283,121),(332,117),(562,-55));
            Shape(0x296B7E,(426,-39),(309,83),(353,99),(525,-44));
            Shape(0xA6DDE8,(393,2),(325,72),(340,77),(421,-3));
            Shape(0x132331,(281,65),(246,104),(271,146),(335,117),(320,76));
            Shape(0x42DBCF,(280,88),(263,106),(273,123),(298,116));
            Shape(0x50627A,(481,-63),(423,13),(406,19),(373,-55));
            Shape(0x102536,(393,-27),(387,14),(408,25),(415,-35));
            Shape(0x112A3F,(360,22),(328,54),(333,70),(369,51));
            Shape(0x559BB3,(314,74),(282,91),(290,99),(334,86));
            Shape(0xACEAF4,(318,94),(303,103),(309,109),(325,104));
            if(model==0)
            {
                Shape(0x9CCFE4,(270,117),(167,234),(251,177),(298,117));
                Shape(0x7BFFF4,(270,118),(167,234),(219,187));
                Shape(0x4FAFBF,(315,110),(255,196),(301,158),(330,116));
            }
            else if(model==1)
            {
                Shape(0x4B657C,(362,18),(156,219),(159,228),(384,23));
                Shape(0x65FEEB,(215,174),(138,198),(69,294),(183,234));
                Shape(0x348BA2,(215,174),(69,294),(183,234));
            }
            else
            {
                Shape(0x294158,(295,63),(141,195),(176,235),(255,229),(339,93));
                Shape(0x7BFFF4,(141,195),(117,196),(169,269),(255,229),(170,228));
                Shape(0x508E9C,(180,205),(206,211),(301,102),(267,116));
            }
        }
    }
}
