namespace CadDustLab;
public sealed partial record CombatSnapshot { public bool LeftEdge {get;init;} public int EdgeKit {get;init;} public double EdgeMotion {get;init;} }
public sealed partial class Combat
{
    private int edgeKit;
    private bool leftEdge;
    internal static (int Reach,int Power,double Delay) EdgeStats(int edge)=>Edges[edge];
    internal static double SweepPose(double sinceContact,int edge)
    {
        double age=sinceContact/Math.Min(.37,Edges[edge].Delay*.89);
        if(age>=1||sinceContact<=-Windup)return 0;
        if(age>=0)return .5+.5*Math.Cos(Math.PI*age);
        double t=1+sinceContact/Windup;
        return t<.58?-Math.Sin(t/.58*Math.PI*.5):-Math.Cos((t-.58)/.42*Math.PI);
    }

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
            bladeAt=null;edgeKit=key-'1';CloseMenu();Cue(Sound.Shift);
            nextShot=Math.Max(nextShot,Time+.22);return true;
        }
        if(key=='0')CloseMenu();
        return true;
    }
    private void Swipe(CameraPose camera)
    {
        var kit=Edges[edgeKit];var front=new V(Math.Sin(camera.Yaw),Math.Cos(camera.Yaw),0);
        bool contact=false;
        bool Visible(V p,Base? victim=null)
        {
            var d=p-camera.Eye;
            return d.Length<=kit.Reach&&d.Unit.Dot(front)>(edgeKit==1?.83:.44)&&FireTrace(camera.Eye,p,target:victim)>.999;
        }
        foreach(var b in Bots.Where(b=>b.Alive&&b.Enemy).OrderBy(b=>(b.Eye-camera.Eye).Length))
        {
            if(!Visible(b.Eye))continue;
            bool ambush=(camera.Eye-b.Eye).Unit.Dot(new V(Math.Sin(b.Heading),Math.Cos(b.Heading),0))<-.6;
            Damage(b,ambush?kit.Power*2.15:kit.Power,true,b.Eye,item:EdgeName(edgeKit,Language),impact:ambush?DamageType.Ambush:DamageType.Blade);
            contact=true;Hits++;if(edgeKit!=2)break;
        }
        foreach(var v in rival.Vehicles)if(v.Unit!=0&&v.AirUntil<=Time&&Visible(UnitCenter(v),v)){contact=true;HitUnit(v,kit.Power*.48,true);}
        foreach(var s in sectors)if(s.Owner==-Side&&s.Hull>0&&Visible(s.Center)){contact=true;BreakTower(s.Id,kit.Power*.6);}
        if(Visible(BaseContact(camera.Eye))){contact=true;StrikeBase(false,kit.Power*.5,true);}
        if(contact)CloseSound(Sound.EdgeHit,camera.Eye,true);
    }
    // Contact the actual plinth on the accessible side. The distant routing
    // waypoint is not a damageable part of the building.
    private static V BaseContact(V eye)
    {
        V origin=Strongholds.Core(false);
        var offset=eye-origin;
        return origin+new V(Math.Clamp(offset.X,-63,63),Math.Clamp(offset.Y,-63,63),Math.Clamp(offset.Z,6,71));
    }
    private bool StrikeSite(Bot b,double dt)
    {
        if(b.Covering>=0||b.Priority!=null&&b.Defend||!b.Enemy&&b.Priority==null&&holdRally&&RallyFor(b)!=null)return false;
        int site=-1;
        V contact=BaseContact(b.Eye);
        if(!Strongholds.Open(sectors,false)||Across(b.Goal,Strongholds.Core(false))>330)
        {
            foreach(var s in sectors)
                if(s.Hull>0&&s.Owner==1&&s.Contains(b.Goal))
                {
                    site=s.Id;
                    contact=s.Center+(b.Eye-s.Center).Unit*54;
                    break;
                }
            if(site<0)return false;
        }
        V delta=contact-b.Eye;
        if(delta.Length>Edges[0].Reach||FireTrace(b.Eye,contact)<.999)return false;
        double turn=BotSkills[Difficulty].Turn*dt;
        double error=Math.IEEERemainder(Math.Atan2(delta.X,delta.Y)-b.Heading,Math.Tau);
        b.Heading+=Math.Clamp(error,-turn,turn);
        int target=-10-site;
        if(b.SlashTarget==0)
        {
            if(Math.Abs(error)>.48||b.NextShot>Time)return true;
            if(b.VeilEnd>Time)CloseSound(Sound.Reveal,b.Eye);
            CloseSound(Sound.Shard,b.Eye);
            b.VeilEnd=0;b.SlashTarget=target;b.LeftEdge=!b.LeftEdge;b.SlashAt=Time+Windup;b.NextShot=b.SlashAt+.36;
        }
        else if(b.SlashTarget!=target||Time-b.SlashAt>.19)b.SlashTarget=0;
        else if(Time>=b.SlashAt)
        {
            b.SlashTarget=0;
            if(Math.Abs(error)>.48)return true;
            if(site<0)StrikeBase(false,Edges[0].Power*.5,false);
            else BreakTower(site,Edges[0].Power*.6);
            CloseSound(Sound.EdgeHit,contact);
        }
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
    // Frontal cuts must clear the armour. A successful ambush bypasses the plate.
    internal static double BladeHit(double power,Plating armor,bool rear)=>
        power*Balance.Factor(rear?DamageType.Ambush:DamageType.Blade,armor);
    internal const double Windup=.22;
    private void CloseFighter(Bot b,Player p,V target,Bot? victim)
    {
        int id=victim?.Id??-1;
        V delta=target-b.Eye;
        bool reachable=delta.Length<=86&&delta.Unit.Dot(new V(Math.Sin(b.Heading),Math.Cos(b.Heading),0))>.57&&
            FireTrace(b.Eye,target)>.999;
        if(b.SlashTarget==0)
        {
            if(!reachable||Time<b.NextShot||Time<b.ReactAt)return;
            if(b.VeilEnd>Time)CloseSound(Sound.Reveal,b.Eye);
            CloseSound(Sound.Shard,b.Eye);
            b.VeilEnd=0;b.SlashTarget=id;b.LeftEdge=!b.LeftEdge;b.SlashAt=Time+Windup;
            b.NextShot=b.SlashAt+.36;
            return;
        }
        // The intended victim must still be in the arc at contact. Neither
        // a turn nor a new target can redirect an already committed swing.
        if(b.SlashTarget!=id||Time-b.SlashAt>.19){b.SlashTarget=0;return;}
        if(Time<b.SlashAt)return;
        b.SlashTarget=0;
        if(!reachable)return;
        double heading=victim?.Heading??p.Yaw;
        bool rear=(b.Eye-target).Unit.Dot(new V(Math.Sin(heading),Math.Cos(heading),0))<-.6;
        if(victim!=null)
        {
            Damage(victim,rear?113:46,false,target,b,"PRISM",impact:rear?DamageType.Ambush:DamageType.Blade);
            if(!victim.Alive){b.Kills++;PayBot(b,280);}
        }
        else
        {
            HurtPlayer(rear?113:46,p,b.Eye,rear?DamageType.Ambush:DamageType.Blade);
            if(Dead){Earn(b);b.Kills++;PayBot(b,280);Record(b.Id,0,b.IsCt,"PRISM");}
        }
        CloseSound(Sound.EdgeHit,target);
    }
}
