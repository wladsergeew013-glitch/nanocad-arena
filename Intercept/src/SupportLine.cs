namespace CadDustLab;
public sealed partial class Combat
{
    // One claim per active line soldier and per specialty. Use a stack buffer
    // keyed by the stable squad slot, not the global ID or current list order.
    private V EscortGoal(Bot support,bool remember=true)
    {
        Span<byte> taken=stackalloc byte[BattleSize.TeamLimit+1];
        taken.Clear();
        int hero=BattleSize.TeamLimit,side=support.IsCt?-1:1;
        foreach(var peer in Bots)
            if(peer!=support&&peer.Alive&&peer.IsCt==support.IsCt&&peer.Role==support.Role&&
                peer.Project==null&&peer.Helping<0&&(uint)peer.Escort<(uint)taken.Length)
                taken[peer.Escort]=1;

        int chosen=-1;V point=default,focus=default;
        double best=double.MaxValue;
        foreach(var lead in Bots)
        {
            if(lead==support||lead.IsCt!=support.IsCt||lead.Role!=0||!lead.Alive||lead==seat||
               lead.FallingBack||lead.CrewKit||Scout(lead)||(uint)lead.SquadSlot>=hero||
               taken[lead.SquadSlot]!=0)continue;
            double gap=Across(lead.Eye,support.Eye);
            // Prefer a nearby, moving fire team. Do not constantly switch
            // partners over a tiny change in distance or during a crossing.
            double score=gap-(support.Escort==lead.SquadSlot?410:0)-
                (lead.Health<MaxLife(lead)?115:0)-(Time-lead.LastSeen<2?95:0);
            if(score>=best||EnRoute(lead))continue;
            chosen=lead.SquadSlot;point=lead.Eye;best=score;
            focus=lead.TargetId!=0&&Time-lead.LastSeen<2?lead.LastKnown:lead.Goal;
        }
        if(!support.Enemy&&!Dead&&!Driving&&!landingPlayer&&!AtGun&&taken[hero]==0)
        {
            double gap=Across(support.Eye,lastEye);
            if(gap<940&&gap-(support.Escort==hero?410:0)-(Health<90?190:0)<best)
            {
                chosen=hero;point=lastEye;focus=point+new V(side*200,0,0);
            }
        }
        if(remember)support.Escort=chosen;
        if(chosen<0)
        {
            // With no screen, regroup on our own side instead of capturing
            // alone. Do not send all surviving specialists to the same pad.
            return support.Home;
        }
        var delta=focus-point;
        var normal=new V(delta.X,delta.Y,0);
        if(normal.Length<56||normal.X*side<0)normal=new V(side,0,0);
        else normal=normal.Unit;
        var cross=new V(-normal.Y,normal.X,0);
        double behind=support.Role==2?172:215;
        double wing=(support.Role==2?1:-1)*((support.SquadSlot/2&1)==0?70:-70);
        for(int i=0;i<6;i++)
        {
            var post=point-normal*(behind-(i/2)*49)+cross*(i%2==0?wing:-wing);
            if(scene.TryGroundAt(post,out var ground)&&Math.Abs(ground.Z-point.Z)<72&&
               scene.Trace(ground,point)>.998)return ground;
        }
        // A corner can hide every offset. Stop short on the approach.
        var anchor=point-new V(side*99,0,0);
        if(scene.TryGroundAt(anchor,out var rear)&&Math.Abs(rear.Z-point.Z)<80)return rear;
        return support.Eye;
    }

    private bool AutoSupport(Bot bot)=>Progression&&bot.Role is 2 or 3&&bot.Id!=builder&&
        (bot.Enemy||!bot.Priority.HasValue&&RallyFor(bot)==null)&&
        (bot.Role==2||bot.Project==null&&!Siege(bot));

    // Reserve fixed guard posts only for designated guards. At most one
    // permanent sentry per safe site. A second pair can relieve the main
    // gate and the relay at full strength. All spare columns keep moving.
    private static int GuardSector(Bot b,int near,int far,int upper,int lower,int gate)
    {
        if(b.Role!=1)return -1;
        return b.SquadSlot switch
        {
            3 or 33=>gate,7 or 37=>Sector.Control,13=>near,17=>lower,23=>upper,27=>far,_=>-1
        };
    }
}
