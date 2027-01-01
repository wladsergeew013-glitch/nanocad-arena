namespace CadDustLab;

public sealed partial class Combat
{
    // At low strength each direction gets a lead. Send pairs of reinforcements
    // to alternating wings before topping up an existing column. Deaths,
    // score pages and list order do not change a paid slot's assignment.
    private static readonly int[] ReliefOrder={0,4,5,3,6,1,7,2};
    private static int Column(int slot)=>slot<8?Math.Max(0,slot):ReliefOrder[((slot-8)/2)%8];
    private static int FileInColumn(int slot)=>slot<8?0:1+(slot-8)%2+2*((slot-8)/16);
    private static int Wing(int column)=>column switch
    {
        0=>1,1=>-3,2=>0,3=>-1,4=>3,5=>-2,6=>2,_=>-1
    };
    private bool SplitFront=>Progression&&link==null&&Bots.Count>=7;
    private int FrontObjective(Bot b)
    {
        if(Assaulting(b))return attackSector;
        int side=b.IsCt?-1:1,gate=Strongholds.Gate(b.IsCt),enemy=Strongholds.Gate(!b.IsCt);
        int column=Column(b.SquadSlot),near=b.IsCt?6:5,far=b.IsCt?5:6;
        int upper=b.IsCt?1:2,lower=b.IsCt?2:1;
        bool Held(int site)=>sectors[site].Owner==side&&sectors[site].Secure;
        // The relay is a tactical staging point, never a capture lock. Keep a rear
        // guard, flank screens and a small relay guard during a breach.
        bool alarm=sectors[gate].Attacked(side)||Strongholds.Open(sectors,b.IsCt)||BaseFor(b.IsCt).AlertUntil>Time;
        int guard=GuardSector(b,near,far,upper,lower,gate);
        if(guard==gate||column==2&&!Held(gate)||alarm&&(column==2||column==7||b.Role==1))return gate;
        if(guard>=0&&sectors[guard].Owner==side)return guard;
        if(column==1&&!Held(near))return near;
        if(column is 1 or 5&&!Held(lower))return lower;
        if(column==4&&!Held(upper))return upper;
        if(column is 4 or 6&&!Held(far))return far;
        if(column==6&&!Held(upper))return upper;
        if(column==7&&!Held(near))return near;
        if(Strongholds.Open(sectors,!b.IsCt))return enemy;
        if(!Held(Sector.Control))
        {
            if(column==1&&!Held(upper))return upper;
            if(column==4&&!Held(lower))return lower;
            return Sector.Control;
        }
        // A flank that is already safe cannot be a fallback destination.
        // Send its reserves to the other side of the district.
        if(!Held(near)&&column is 2 or 5)return near;
        if(!Held(far)&&column is 0 or 3)return far;
        if(!Held(lower)&&column is 6 or 7)return lower;
        if(!Held(upper)&&column is 1 or 2)return upper;
        return enemy;
    }

    private static V AssaultLane(bool east,int slot)
    {
        int side=east?1:-1;
        return Strongholds.Approach(east)+new V(side*24*(slot%3-1),(slot%7-3)*45,0);
    }

    private V FrontGoal(Bot b)
    {
        int id=FrontObjective(b),side=b.IsCt?-1:1;
        var site=sectors[id];
        bool attack=id==Strongholds.Gate(!b.IsCt)&&Strongholds.Open(sectors,!b.IsCt);
        V destination=attack?Strongholds.Approach(!b.IsCt):site.Center;
        if(!Assaulting(b)&&RaidIndustry(b) is {} raid)return raid;
        if(b.Claim>=0&&sectors[b.Claim].Hull>0&&Across(b.Eye,sectors[b.Claim].Center)<565)
            return sectors[b.Claim].Center;
        if(id==Strongholds.Gate(b.IsCt)&&b.Role==1&&GuardHouse(b) is {} watch)
            return watch;

        double dx=(b.Eye.X-864)*side,target=(destination.X-864)*side;
        int wing=Wing(Column(b.SquadSlot));
        // Use the two service roads around the new industrial blocks. Choose
        // goals in the same connected navigation graph as combat pathfinding.
        // On the far side of the district, attack from several converging streets.
        if(wing!=0&&target>dx+760&&target>-2010)
        {
            double spread=(b.SquadSlot%4-1.5)*79;
            int lane=Math.Sign(wing);
            double distance=Math.Abs(wing) switch{1=>816,2=>1472,_=>2120};
            V Cross(double x,double y)=>new(864+side*x,672+side*(lane*y+spread),64.03);
            // The seaward approach wraps around the two customs houses.
            // Other squads retain their inland and deep flanking routes.
            bool quay=scene.Arena==ArenaDefinition.Port&&id==Sector.Control&&
                Column(b.SquadSlot)==0&&!Assaulting(b);
            V? pass=dx switch
            {
                <-3190 when quay=>Cross(-2900,side*684),
                <-2180 when quay=>Cross(-1810,side*516),
                <-880 when quay=>Cross(-510,side*292),
                <-3190=>Cross(-2900,distance),
                <-2180 when target> -1600=>Cross(-1810,distance+(lane>0?360:136)),
                < -880 when target> -600=>Cross(-510,distance*(Math.Abs(wing)==1?.64:1)),
                < 1850 when target>2900=>Cross(2180,distance),
                < 2940 when target>3220=>Cross(3220,distance),
                _=>null
            };
            if(pass is {} p)
            {
                var cell=scene.Navigation.Nearest(p);
                if((cell.Center.X-864)*side>dx+115)return cell.Center;
            }
        }
        if(attack)
            // The nearer core is only 185 units past the gate. Keep all
            // firing lanes outside its 148-unit half-width, even if a defender
            // contests the captured gate. Otherwise FlagApproach pins the
            // operator to their feet and AttackBase never receives the order.
            return AssaultLane(!b.IsCt,b.SquadSlot);
        if(site.Owner==side&&!site.Contested)
        {
            // Occupied sites only need observation positions, not another
            // capture pile. Leave the pad and vehicle exit unobstructed.
            double phase=b.SquadSlot*2.399963+(b.IsCt?Math.PI:0);
            for(int i=0;i<5;i++)
            {
                var post=destination+Heading(phase+i*1.257)*(231+56*(b.SquadSlot%4));
                if(scene.TryGroundAt(post,out var ground)&&scene.Trace(ground,destination)>.99)
                    return ground;
            }
        }
        // Inside capture range FlagApproach elects a single operator and
        // moves the remaining shooters to different covering positions.
        return destination+Heading(b.SquadSlot*2.399963)*(50+19*(b.SquadSlot%3));
    }

    private void StageColumn(List<V> points,bool east,V lab,V plant,V rear)
    {
        int side=east?-1:1;
        var hq=Strongholds.Position(east);
        int reserve=east==(Side<0)?1:0;
        for(int i=points.Count;i<BattleSize.TeamLimit;i++)
        {
            int slot=i-reserve,wing=Wing(Column(slot));
            // Multiple staging areas behind the gate, with a clear lane for the
            // factory. Never place inside a building, on a ramp or off the mesh.
            var origin=hq+new V(-side*(wing==0?580:290),side*wing*370,64.03);
            int before=points.Count;
            for(int radius=0;radius<=10&&points.Count==before;radius++)
            for(int a=-radius;a<=radius&&points.Count==before;a++)
            for(int b=-radius;b<=radius;b++)
            {
                if(Math.Abs(a)!=radius&&Math.Abs(b)!=radius)continue;
                var guess=origin+new V(a*104,b*104,0)*side;
                if(Across(guess,lab)<166||Across(guess,plant)<178||Across(guess,Strongholds.Bay(east))<211||
                   Across(guess,Strongholds.FlightPad(east))<159||Across(guess,hq)<202||Across(guess,rear)<91||
                   points.Any(p=>Across(guess,p)<83)||!scene.TryGroundAt(guess,out var foot)||foot.Z>82)continue;
                if(!CanStage(foot))continue;
                points.Add(foot);break;
            }
            if(points.Count==before)break;
        }
    }
}
