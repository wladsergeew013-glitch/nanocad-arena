namespace CadDustLab;
public sealed partial class Combat
{
    private const int ServiceOrder=Sector.Count+1;

    // Select a real firing lane, not the capture point itself. A ring of
    // alternatives keeps the guns in range and separates friendly chassis.
    private V SupportPosition(Base b,int side,int goal,bool standoff,bool change)
    {
        bool repair=goal==ServiceOrder,core=goal==Sector.Count;
        var aim=repair?Strongholds.Bay(side<0):core?Strongholds.Beacon(side>0):sectors[goal].Center;
        double radius=repair?202:standoff?(b.Unit==3?346:388):b.Unit==1?284:b.Unit==3?306:324;
        double bias=side>0?Math.PI:0;
        double wing=(b.Unit%2==0?1:-1)*.52;
        V best=b.Position;
        double cost=double.MaxValue;
        for(int i=0;i<(repair?33:16);i++)
        {
            int spoke=i%16;
            double turn=(spoke%2==0?1:-1)*((spoke+1)/2)*Math.PI/8;
            var guess=aim+Heading(bias+turn)*(i<16?radius:i<32?122:0);
            if(!scene.Roads!.TryStation(guess,b.Unit,out var p))continue;
            double score=Across(p,b.Position)*.24+Math.Abs(turn-wing)*68+(i<16?0:i<32?95:300);
            if(change&&Across(p,b.Destination)<134)score+=650;
            if(score>=cost)continue;
            bool blocked=false;
            foreach(var s in sectors)
                if(Math.Max(Math.Abs(p.X-s.Center.X),Math.Abs(p.Y-s.Center.Y))<Sector.Radius+Clearance(b.Unit))
                {blocked=true;break;}
            if(blocked)continue;
            foreach(var v in b.Vehicles)
                if(v!=b&&v.Unit!=0&&(v.Unit==3)==(b.Unit==3)&&
                   (Across(v.Position,p)<211||v.Assignment>=0&&Across(v.Destination,p)<211))score+=390;
            if(score>=cost)continue;
            // Collisions use the cabin height; sight is tested from the gun.
            if(b.Unit==3)
            {
                // A high patrol can be directly above the motor pool yet
                // outside its repair volume. Reserve a low hover over the bay.
                p=p with{Z=repair?FlightRules.Service:CruiseHeight(b)};
                if(repair&&!BayInReach(p,side<0))continue;
            }
            if(!VehicleSpace(b.Unit,p,Math.Atan2(aim.Y-p.Y,aim.X-p.X)))continue;
            V origin=p+new V(0,0,Strongholds.HullOffset(b.Unit));
            if(!repair&&(b.Unit!=3&&(aim-origin).Length>=430||scene.Trace(origin,aim)<.999))score+=580;
            if(score<cost){best=p;cost=score;}
        }
        // Never fall back to the middle of a flag if a fort closes every lane.
        if(cost==double.MaxValue&&repair)return aim;
        if(cost==double.MaxValue&&goal<Sector.Count&&sectors[goal].Contains(best))
            return Strongholds.Bay(side<0);
        return best;
    }

    private void AssignVehicle(Base b,int side,Bot? pilot)
    {
        // Explicit orders, factory exchange and the player's controls take priority.
        if(b.Returning||pilot?.Priority!=null)return;
        if(Allied(b)&&(pilot==null?rally:RallyFor(pilot)) is {} mark)
        {
            if(b.Autonomous&&b.Destination!=mark)b.SetTrip(mark);
            return;
        }
        if(Time<b.Consider)return;
        double next=Time+.85+.08*((pilot?.Id??b.Unit)%4);
        b.Consider=next;
        bool east=side<0;
        var back=sectors[Strongholds.Gate(east)];
        // Escort the central push before committing a vehicle to the final approach.
        var forward=sectors[sectors[Sector.Control].Owner==side?Strongholds.Gate(!east):Sector.Control];
        bool open=Strongholds.Open(sectors,!east);
        bool urgent=back.Owner==-side||back.Capturing==-side;
        // A damaged hull backs off. A real repair bay is required to send it
        // home, with separate thresholds for withdrawal and rejoining combat.
        int max=HullCapacity(b.Unit);
        bool hurt=b.Hull*100<=max*(b.Standoff?70:32);
        int goal;
        if(!hurt&&b.Unit==3&&cruiser is {Hull:>0} ship&&ship.Side!=side&&Time<ship.Started+CruiserView.Exit)
        {
            // Approach above the target orbit. The gun can open fire on
            // the way in. A new patrol order redirects the interceptor too.
            var intercept=ship.Patrol+new V(-side*640,0,0);
            if(b.Assignment==InterceptOrder&&Across(intercept,b.Destination)<128&&!b.Stalled)return;
            b.SetTrip(intercept);
            b.Assignment=InterceptOrder;b.Consider=next;b.LastAdvance=Time;b.LastPlace=b.Position;
            if(pilot!=null)pilot.Goal=intercept;
            return;
        }
        if(hurt&&Tech.Has(b.Mask,16))goal=ServiceOrder;
        else if(open)goal=Sector.Count;
        else if(urgent||back.Attacked(side)&&Across(b.Position,back.Center)<820)goal=back.Id;
        else if(back.Owner==0&&Across(b.Position,back.Center)<1040&&!back.Attacked(side)&&
                HasGroundTeam(back,east))goal=back.Id;
        else
        {
            goal=forward.Id;
            if(b.Unit!=2)
            {
                double best=Math.Min(1550,Across(b.Position,forward.Center)+300);
                foreach(var post in sectors)
                {
                    if(!Sector.IncomePoint(post.Id)||post.Owner==side&&!post.Contested||!HasGroundTeam(post,east))continue;
                    double near=Across(b.Position,post.Center);
                    if(near>=best)continue;
                    best=near;goal=post.Id;
                }
            }
        }
        bool shift=b.Assignment==goal&&b.Standoff==hurt;
        if(shift)
        {
            bool parked=AtStop(b);
            bool useful=parked&&(goal==ServiceOrder?BayInReach(b.Position,east)||b.Unit==3&&b.Air.Climb<-.1:
                scene.Trace(UnitCenter(b),goal==Sector.Count?Strongholds.Beacon(!east):sectors[goal].Center)>.999);
            if(useful||Across(b.Position,b.LastPlace)>40)
            {b.LastAdvance=Time;b.LastPlace=b.Position;return;}
            if(Time-b.LastAdvance<4)return;
        }
        else if(!hurt&&Time<b.CommitUntil&&goal<Sector.Count&&!urgent&&b.Assignment is >=0 and <Sector.Count&&
            (sectors[b.Assignment].Owner!=side||sectors[b.Assignment].Contested))return;
        V target=SupportPosition(b,side,goal,hurt,shift);
        b.SetTrip(target);
        b.Assignment=goal;b.Standoff=hurt;b.Consider=next;b.CommitUntil=Time+5;b.LastAdvance=Time;b.LastPlace=b.Position;
        if(pilot!=null)pilot.Goal=target;
    }

    private bool HasGroundTeam(Sector site,bool east)
    {
        if(!Dead&&!Driving&&east==(Side<0)&&Across(lastEye,site.Center)<355)return true;
        foreach(var unit in Bots)
            if(unit.Alive&&unit.IsCt==east&&Across(unit.Eye,site.Center)<355)return true;
        return false;
    }
}
