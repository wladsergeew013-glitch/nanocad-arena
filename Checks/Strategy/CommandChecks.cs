namespace CadDustLab;

public sealed partial class Combat
{
    private static void CheckCommander(Scene scene,bool east)
    {
        var g=new Combat(scene,true,new CombatPreferences(17,1,4,10,east?Team.CT:Team.T,UiLanguage.English,false),16044);
        var p=new Player(scene);
        g.RestartRound(p,true);g.Time=g.freezeEnds+1;
        string run=(scene.Arena.Snow?"snow":"port")+(east?" east":" west");
        void Check(bool success,string label)
        {
            if(!success)throw new InvalidOperationException("Command / "+run+" / "+label);
        }
        var sounds=new List<Sound>();
        g.EnableSound(true);
        g.Played+=sounds.Add;g.OpenDesk(Desk.Research);
        g.Study(g.home,1,true);
        Check(sounds.SequenceEqual(new[]{Sound.Panel,Sound.Locked}),"navigation and disabled study have distinct cues");
        g.EnableSound(false);g.OpenDesk(Desk.Map);
        Check(sounds.Count==2,"master mute includes command tabs");
        var members=g.Squad().Where(x=>x.Alive&&x.Project==null&&!g.EnRoute(x)).ToArray();
        Check(members.Length>=5,"eligible squad");
        var named=members[0];var sentry=members[1];var injured=members[2];
        foreach(var b in members)b.Role=0;
        sentry.Role=1;
        g.SelectGroup(Bit(named));g.cursor=g.sectors[5].Center;
        g.GiveOrder('E');g.extendOrder=true;g.cursor=g.sectors[1].Center;g.GiveOrder('B');
        g.extendOrder=false;
        Check(named.Tasks.Count==2&&named.Priority.HasValue,"two personal tasks");
        g.ClearGroup();g.focusSector=2;g.TogglePriority();
        var assault=members.Where(g.Assaulting).ToArray();
        Check(g.attackSector==2&&assault.Length>0&&assault.Length<=(members.Length+2)/3,"limited size");
        Check(!g.Assaulting(sentry)&&!g.Assaulting(named)&&!g.Bots.Where(b=>b.Enemy).Any(g.Assaulting),"excludes guard, named orders and opposing army");
        Check(assault.All(b=>g.FrontObjective(b)==2),"focus");
        var path=assault[0];path.RepathAt=g.Time+15;
        g.Time+=3;g.DistributeAssault();
        Check(path.RepathAt>g.Time,"stable assignment does not reset navigation");
        g.sectors[2]=g.sectors[2] with{Owner=g.Side};
        g.DistributeAssault();
        Check(g.attackSector<0&&g.assaultGroup==0&&named.Tasks.Count==2,"clear on capture, personal assignments survive");

        g.cursor=g.sectors[4].Center;g.GiveOrder('B');
        Check(g.RallyFor(named)==null&&g.RallyFor(injured)!=null,"only recipients inherit the group order");
        g.Damage(named,5000,false,named.Eye);
        Check(g.HelpWindow(named)>0&&named.Tasks.Count==2,"wounded member retains queue");
        Check(g.RestoreAt(p,named,injured.Id)&&named.Tasks.Count==2,"revived in field retains orders");
        g.Damage(named,5000,false,named.Eye,critical:true);
        Check(named.Tasks.Count==0&&named.Priority==null&&named.Watch<0&&named.Path.Count==0,"death ends personal queue");
        g.Damage(injured,5000,false,injured.Eye);
        g.Time+=injured.WaveDelay+1;g.TeamCredits=0;
        g.RefillSlot(injured);
        Check(g.RallyFor(injured)==null&&g.RallyFor(sentry)!=null&&injured.Health<=0,"expired order cleared before paid reinforcement");
        g.TeamCredits=2500;g.Time+=25;g.RefillSlot(injured);
        Check(g.TeamCredits<2500&&g.RallyFor(injured)==null&&injured.Priority==null,"replacement starts with no order");
        g.focusSector=6;g.TogglePriority();
        Check(g.rally==null&&g.attackSector==6,"new priority replaces rally");
        g.TogglePriority();
        Check(g.attackSector==-1&&g.assaultGroup==0,"cancel priority");

        // A vehicle explosion leaves no body. A slab on each side and a
        // low roof should shorten the orbit even on a full-speed mouse turn.
        var walls=scene.Shelters;
        try
        {
            g.Health=0;g.DeathScene.Reset();g.StartObservation(p);
            V anchor=g.lostAnchor;
            scene.Shelters=new[]{
                new ShelterWall(anchor+new V(-61,-85,-100),anchor+new V(-56,85,110),0),
                new ShelterWall(anchor+new V(56,-85,-100),anchor+new V(61,85,110),0),
                new ShelterWall(anchor+new V(-71,-90,42),anchor+new V(71,90,54),0)
            };
            for(int i=0;i<32;i++)
            {
                g.fallAzimuth=i*Math.Tau/32;g.fallElevation=i%3==0?1.18:.21;
                g.ObserveFall(default,false);
                var cam=g.casualtyCamera!.Value.Eye;
                Check((Math.Abs(cam.Y-anchor.Y)>85||Math.Abs(cam.X-anchor.X)<56)&&cam.Z-anchor.Z<42&&scene.Trace(anchor,cam)>.999,
                    "orbit cannot cross building side or ceiling at "+i);
                Check(cam==g.HearingEye,"listener follows the orbit");
            }
        }
        finally{scene.Shelters=walls;}
    }
}
