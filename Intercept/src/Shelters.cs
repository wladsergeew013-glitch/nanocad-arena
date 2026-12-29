namespace CadDustLab;
public readonly record struct ShelterWall(V Low,V High,int Tint)
{
    public int Slot {get;init;}=default;
    public int Side {get;init;}=default;
    public bool Shutter {get;init;}=default;
    // Exactly one cap per bunker. Its footprint also covers the narrow
    // interior and the rear opening, which must not become a through road.
    internal bool BunkerRoof=>Slot>=0&&Slot<Sector.Count&&Low.Z==82&&High.X-Low.X>120;
    internal bool OverBunker(V p)=>p.Z<High.Z+64&&
        p.X>=Low.X-16&&p.X<=High.X+16&&p.Y>=Low.Y-16&&p.Y<=High.Y+16;
    internal bool Overlaps(V eye,bool duck)=>eye.X+16>Low.X&&eye.X-16<High.X&&eye.Y+16>Low.Y&&eye.Y-16<High.Y&&
        eye.Z+8>Low.Z&&eye.Z-(duck?30:64)<High.Z;
    internal double Fraction(V start,V end,out V normal)
    {
        double enter=0,exit=1;V n=default;
        bool Axis(double a,double b,double low,double high,V dir)
        {
            double d=b-a;
            if(Math.Abs(d)<1e-8)return a>=low&&a<=high;
            double first=(low-a)/d,last=(high-a)/d;
            if(first>last)(first,last)=(last,first);
            if(first>enter){enter=first;n=dir*(-Math.Sign(d));}
            exit=Math.Min(exit,last);
            return enter<=exit;
        }
        bool hit=Axis(start.X,end.X,Low.X,High.X,new(1,0,0))&&Axis(start.Y,end.Y,Low.Y,High.Y,new(0,1,0))&&Axis(start.Z,end.Z,Low.Z,High.Z,new(0,0,1));
        normal=n;return hit?enter:1;
    }
}
public sealed partial record CombatSnapshot
{
    public ShelterWall[] Walls {get;init;}=Array.Empty<ShelterWall>();
    public int Shelters {get;init;}
}
public sealed partial class Combat
{
    private int shelterMask;
    private readonly int[] endurance=new int[Sector.Facilities];
    private readonly double[] damagedUntil=new double[Sector.Facilities];
    public static V Pad(int sector)=>Sector.Location(sector)+new V(0,sector switch{0 or 2 or 4 or 6=>-210,_=>210},-64.03);
    public static V Facility(int number,int type)=>type switch
    {
        0=>Pad(number),
        // The snow map has a facade directly south of D and rubble at F.
        // Use the same clear corners in both maps so the two HUDs agree.
        2 when number==0=>Sector.Location(number)+new V(168,188,-64.03),
        2 when number is 3 or 5=>Sector.Location(number)+new V(160,-144,-64.03),
        2=>Sector.Location(number)+new V(0,number switch{0 or 2 or 4 or 6=>210,_=>-210},-64.03),
        _=>Sector.Location(number)+new V(number<2||number==5?117:-117,0,-64.03)
    };
    private bool HasWall(int slot,int side)
    {
        if(endurance[slot]==0)return false;
        foreach(var wall in scene.Shelters)if(wall.Slot==slot)return wall.Side==side;
        return false;
    }

    private bool DamageFacility(int slot,int side,double value)
    {
        if(endurance[slot]==0)return false;
        bool node=Sector.IsGrid(slot);
        if(node?grid[slot-Sector.GridStart].Owner==side:HasWall(slot,side))return false;
        endurance[slot]=Math.Max(0,endurance[slot]-(int)Math.Ceiling(value));
        damagedUntil[slot]=Time+5;
        if(endurance[slot]==0)RemoveFacility(slot,false);
        return true;
    }
    private void RemoveFacility(int slot,bool salvaged)
    {
        bool node=Sector.IsGrid(slot);
        if(mannedPort>=0&&slot==mannedPort+Sector.Count)LeaveGunport();
        endurance[slot]=0;
        if(salvaged)damagedUntil[slot]=0;
        else
        {
            bool east=node?grid[slot-Sector.GridStart].Owner<0:scene.Shelters.Any(w=>w.Slot==slot&&w.Side<0);
            var kind=StructureSite.Type(slot);
            Rubble(node?grid[slot-Sector.GridStart].Point-new V(0,0,64):
                Sector.IsCampus(slot)?CampusPad(slot):RecoverySpot(slot)-SocketHeight,slot,kind,east);
        }
        scene.Shelters=scene.Shelters.Where(w=>w.Slot!=slot).ToArray();
        shelterMask&=~(1<<slot);
        if(Sector.IsCampus(slot))DisableCampus(slot);
        else if(node)
        {
            var cell=grid[slot-Sector.GridStart];
            BaseFor(cell.Owner<0).Generator--;
            grid[slot-Sector.GridStart]=cell with{Owner=0,Tier=0};
        }
        else if(slot<Sector.GridStart)
        {
            improved&=~(1<<slot);
            postAction[slot]=0;
            if(slot>=Sector.Count)gateHold[slot-Sector.Count]=checkPort[slot-Sector.Count]=0;
            if(slot<sentryTips.Length)SetSentryTip(slot,default);
        }
        // An upgrade cannot outlive the structure it was attached to.
        if(slot<Sector.GridStart||node)
        {
            var k=node?Purchase.Grid:slot<Sector.Count?Purchase.Upgrade:Purchase.Embrasure;
            int id=node?slot-Sector.GridStart:slot%Sector.Count;
            construction.Remove((false,k,id));construction.Remove((true,k,id));
        }
    }
    private void HitCover(V contact,double value)
    {
        foreach(var wall in scene.Shelters)
        {
            if(contact.X<wall.Low.X-.05||contact.X>wall.High.X+.05||
               contact.Y<wall.Low.Y-.05||contact.Y>wall.High.Y+.05||
               contact.Z<wall.Low.Z-.05||contact.Z>wall.High.Z+.05)continue;
            if((Sector.IsGrid(wall.Slot)||wall.Side!=Side)&&DamageFacility(wall.Slot,Side,value))
                Confirm(value,false);
            break;
        }
    }
    private bool AttackFacility(Bot unit,int slot=-1)
    {
        if(shelterMask==0||unit.Id==builder)return false;
        int side=unit.IsCt?-1:1;
        foreach(var w in scene.Shelters)
        {
            if(w.Side==side||slot>=0&&w.Slot!=slot)continue;
            // Idle captured structures are material, not an active threat.
            if(!Sector.IsGrid(w.Slot)&&!Sector.IsCampus(w.Slot)&&sectors[FacilityId(w.Slot)].Owner==side)continue;
            var center=(w.High+w.Low)*.5;
            if((unit.Eye-center).Length>390)continue;
            var hit=w.Fraction(unit.Eye,center,out _);
            if(hit>FireTrace(unit.Eye,center)+.001)continue;
            unit.Heading=Math.Atan2(center.X-unit.Eye.X,center.Y-unit.Eye.Y);
            if(Time>=unit.NextShot)
            {
                unit.NextShot=Time+.5;
                TraceLight(unit.Eye,unit.Eye+(center-unit.Eye)*hit,0xF5C771,true);
                DamageFacility(w.Slot,side,22);
            }
            return true;
        }
        return false;
    }
    // A portal directly behind a new post points into the post from both
    // sides. Choose a clear exit farther along the route, not the changing
    // sideways component of this frame's velocity.
    private static double GateExit(Bot bot,V center)
    {
        int end=Math.Min(bot.Waypoint+5,bot.Path.Count);
        for(int i=bot.Waypoint;i<end;i++)
        {
            double offset=bot.Path[i].X-center.X;
            if(Math.Abs(offset)>32)return Math.Sign(offset);
        }
        double goal=bot.Goal.X-center.X;
        if(Math.Abs(goal)>32)return Math.Sign(goal);
        return bot.Eye.X<center.X?-1:1;
    }

    // The static navigation mesh predates fieldworks. Route around the complete
    // cover including both side posts, so squad members do not trap each other.
    private V ClearBarricade(Bot bot,V motion)
    {
        foreach(var wall in scene.Shelters)
        {
            if(wall.BunkerRoof)
            {
                var middle=(wall.Low+wall.High)*.5;
                var local=bot.Eye-middle;
                if(Math.Abs(local.X)>114||Math.Abs(local.Y)>108||Math.Abs(local.Z)>74||wall.OverBunker(bot.Goal))continue;
                // Front faces +X for Dominion, -X for Collective. Align with
                // the 20-unit usable door first, then walk out of the rear.
                double x=local.X*wall.Side,y=local.Y;
                if(x>=-74&&x<28&&Math.Abs(y)<29)
                {
                    if(YieldBunkerExit(bot,wall,middle,x))return new V(wall.Side,0,0);
                    if(x> -27&&Math.Abs(y)>6)return new(0,-Math.Sign(y),0);
                    return new V(-wall.Side,-y/10,0).Unit;
                }
                // A path along a clear side must not be deflected back into its
                // previous portal. Only divert if the next steps approach a wall.
                if(Math.Abs(local.X)>76&&Math.Abs(local.X+motion.X*40)>76||
                   Math.Abs(y)>76&&Math.Abs(y+motion.Y*40)>76)continue;
                // A stale path can lead into the doorway until its replan.
                // Pick the close corner and stay on that side until clear.
                var goal=bot.Goal-middle;
                if(Math.Abs(y)<79&&(x<=-70&&motion.X*wall.Side>0||x>=69&&motion.X*wall.Side<0))
                {
                    double around=Math.Abs(y)>7?Math.Sign(y):Math.Abs(goal.Y)>20?Math.Sign(goal.Y):bot.Id%2==0?1:-1;
                    return new V(Math.Sign(local.X)*.12,around,0).Unit;
                }
                if(Math.Abs(x)<80&&Math.Abs(y)>=68&&motion.Y*y<0)
                    return new V(Math.Abs(goal.X)>10?Math.Sign(goal.X):Math.Sign(local.X),Math.Sign(y)*.12,0).Unit;
                continue;
            }
            if(wall.Slot<Sector.Count||wall.Slot>=Sector.GridStart||wall.High.Y-wall.Low.Y<120)continue;
            var center=(wall.Low+wall.High)*.5;
            var d=center-bot.Eye;
            if(Math.Abs(d.X)>62||Math.Abs(d.Z)>73)continue;
            if((improved&(1<<wall.Slot))!=0&&-d.Y is >76 and <190)
            {
                // A gunport extends the old wall by a gate at Y+105 and a
                // second pillar at Y+153. Approach the opening squarely. The
                // real shutter, team ownership and all collision tests still apply.
                double dx=Math.Abs(d.X),y=-d.Y;
                int id=wall.Slot-Sector.Count,side=bot.IsCt?-1:1;
                bool friendly=wall.Side==side&&sectors[id].Owner==side;
                bool inside=dx<=30&&y is >80 and <130;
                bool crossing=d.X*motion.X>0&&Math.Abs(motion.X)>.32;
                if(friendly&&y<168&&(inside||crossing))
                {
                    if(Math.Abs(y-105)>11)
                    {
                        // Approach the lane before aligning precisely. A guard
                        // can occupy the rear controls beside the shutter.
                        int turn=Math.Sign(105-y);
                        return dx>40?new V(Math.Sign(d.X),turn*.45,0).Unit:new V(0,turn,0);
                    }
                    return new V(GateExit(bot,center),(105-y)/24,0).Unit;
                }
                if(crossing&&y>=88&&dx<=48&&y<176)
                    return new V(0,1,0);
                // Slide *past* the top of the pillar rather than bouncing
                // between a northward detour and a southward waypoint.
                if(y>=176&&motion.Y<0&&(dx<=31||crossing&&dx<=43))
                    return new V(GateExit(bot,center),Math.Max(0,(183-y)/10),0).Unit;
            }
            if(Math.Abs(d.Y)>88)continue;
            if(d.X*motion.X<=0||Math.Abs(d.X)>36&&Math.Abs(motion.X)<.28)continue;
            double sign=Math.Abs(d.Y)<3?(bot.Id%2==0?1:-1):-Math.Sign(d.Y);
            return new V(Math.Abs(d.Y)>82?Math.Sign(d.X)*.82:0,sign,0).Unit;
        }
        return motion;
    }
    private void BuildShelter(int type=0,bool local=true,int worker=0)
    {
        if(Demolition||Dead&&!planning||!CanFight)return;
        int side=local?Side:-Side;var team=local?home:rival;
        var s=sectors.OrderBy(t=>(t.Center-cursor).Length).First();
        if((s.Center-cursor).Length>235||s.Owner!=side||s.Contested)
        {Show("Выберите безопасный флаг команды","Select a secure friendly sector");return;}
        int slot=Sector.Slot(s.Id,type);
        if(type==2&&worker==0)return;
        if(endurance[slot]>0){Show("Уже построено","Already built");return;}
        if(Time<damagedUntil[slot]){Show("Площадка восстанавливается","Pad cooling down");return;}
        Purchase kind=type switch{0=>Purchase.Bunker,1=>Purchase.Cover,_=>Purchase.Station};
        var (cost,power)=WorkSpecs.Price(kind,1);
        if((local?TeamCredits:enemyCredits)<cost||team.Power<power){Show($"Нужно {cost} ВЛ и {power} Э",$"Need {cost} INF and {power} E");return;}
        var p=Facility(s.Id,type);
        int c=side==1?0xFF895A:0x5DE5CF;
        var walls=new List<ShelterWall>(scene.Shelters);
        void Wall(int x,int y,int z,int w,int d,int height,int color)
        {
            V center=p+new V(x*side,y,z);
            walls.Add(new(center-new V(w,d,0),center+new V(w,d,height),color){Slot=slot,Side=side});
        }
        if(type==0)
        {
            Wall(0,0,82,61,57,12,0x354A59);
            Wall(48,0,0,6,50,45,0x506671);
            Wall(48,0,73,6,50,9,c);
            foreach(int k in new[]{-1,1})
            {
                Wall(0,48*k,0,54,5,82,0x405766);
                Wall(-48,37*k,0,6,11,82,0x586E7C);
                Wall(-55,37*k,10,1,3,62,c);
            }
        }
        else if(type==2)
        {
            Wall(0,0,0,24,24,12,0x263645);
            Wall(0,0,12,13,13,37,0x364D5C);
            Wall(0,0,49,21,17,21,0x425969);
        }
        else
        {
            Wall(0,0,0,9,65,41,0x425969);
            Wall(0,0,41,10,65,4,c);
            foreach(int k in new[]{-1,1})Wall(0,54*k,0,14,7,50,0x74818B);
        }
        foreach(var piece in walls.Where(w=>w.Slot==slot))
        {
            // Reserve casualties' ground positions until their squad slots redeploy.
            // A spectator's camera can move away from the actual revive location.
            if(!FreeBuildSpace(piece))
            {Show("Освободите площадку у флага","Clear the pad near the flag");return;}
        }
        if(!Pay(team,kind,cost,power,item:s.Id,worker:worker))return;
        endurance[slot]=type switch{0=>520,1=>215,_=>StationHull};
        scene.Shelters=walls.ToArray();shelterMask|=1<<slot;
        if(local){Show("Построено    /    "+s.Name,"Built    /    "+s.Name);Cue(Sound.Order);}
    }
}
internal static partial class WorldArt
{
    private static IEnumerable<Patch> Cover(CombatSnapshot g,V eye,Scene scene,Scene.RenderCone lens,double focal)
    {
        // Sort the roof, mount and moving barrel as a single solid. Upgrades
        // can be appended long after the original walls, in any array order.
        int seen=0;
        var x=new V(1,0,0);
        for(int i=0;i<g.Walls.Length;i++)
        {
            var first=g.Walls[i];int slot=first.Slot;
            if((seen&(1<<slot))!=0)continue;
            seen|=1<<slot;
            var center=(first.High+first.Low)*.5;
            // The upgraded gate extends past the original wall. Cull the
            // complete installation and only simplify sub-pixel fittings.
            const double radius=246;
            if(lens.Outside(center,radius)||scene.Occluded(center,radius))continue;
            double distance=(eye-center).Length*(720/focal);
            var mesh=new Mesh(eye,-5800-slot,pivot:center);
            for(int j=i;j<g.Walls.Length;j++)
            {
                var wall=g.Walls[j];
                if(wall.Slot!=slot)continue;
                var span=(wall.High-wall.Low)*.5;
                var c=wall.Low+span;
                mesh.Part(c-Z*span.Z,c+Z*span.Z,x,span.X,span.Y,wall.Tint);
            }
            if(Sector.IsCampus(slot))
            {
                var b=(g.Economy.Home.East==(first.Side<0)?g.Economy.Home:g.Economy.Rival);
                CampusModel(mesh,slot,b,g.Time,distance<810);
            }
            else if(slot>=Sector.StationStart)
            {
                int id=slot-Sector.StationStart;
                var s=g.Sectors[id];
                StationModel(mesh,Combat.Facility(id,2),first.Side,s.Owner==first.Side&&!s.Contested,
                    g.Time+id,distance<810);
            }
            else if(slot>=Sector.Count&&slot<Sector.GridStart&&(g.Improved&(1<<slot))!=0)
            {
                var pivot=Combat.PortPivot(slot-Sector.Count);
                var muzzle=slot<g.SentryTips.Length?g.SentryTips[slot]:default;
                if(muzzle==default)muzzle=pivot+x*(41*first.Side);
                if(g.Calls.Gunport?.Sector!=slot-Sector.Count)
                    GunportModel(mesh,pivot,muzzle,first.Side,distance<780,g.Sectors[slot-Sector.Count].Owner==first.Side);
                bool shut=false;
                for(int j=i;j<g.Walls.Length;j++)if(g.Walls[j].Slot==slot&&g.Walls[j].Shutter){shut=true;break;}
                GateModel(mesh,Combat.Facility(slot-Sector.Count,1),shut,distance<780);
            }
            else if(slot<Sector.Count)
            {
                bool close=distance<750;
                var pad=Combat.Pad(slot);
                int team=first.Side>0?0xFF8852:0x42EBD2;
                if(close)for(int sign=-1;sign<=1;sign+=2)
                {
                    // Chamfered corner brackets lie outside the firing slit.
                    var rail=pad+new V(0,53.8*sign,0);
                    var outwards=new V(0,sign,0);
                    var panel=rail+outwards*1.1;
                    mesh.Part(panel+Z*5,panel+Z*12,x,44,2.1,0x263645);
                    mesh.Part(panel+Z*13,panel+Z*63,x,35,1.8,0x293F51);
                    for(int j=-1;j<=1;j+=2)
                    {
                        var plate=panel+outwards*2.35+x*(j*24);
                        mesh.Part(plate+Z*17,plate+Z*60,x,8,1.4,0x637886,.78);
                        for(int k=0;k<3;k++)
                        {
                            var notch=plate+outwards*1.6+Z*(25+5*k);
                            mesh.Part(notch,notch+Z*2,x,5,.65,0x152634);
                        }
                    }
                    var emblem=panel+outwards*3+Z*40;
                    if(first.Side>0)
                    {
                        // Paired chevrons on the Dominion's ceramic side plates.
                        for(int k=0;k<=1;k++)
                        {
                            var point=emblem+Z*(9-k*10);
                            for(int end=-1;end<=1;end+=2)
                                mesh.Part(point+x*(11*end)-Z*6,point,outwards,1,2.5,k==0?team:0xDEE7E6);
                        }
                    }
                    else
                    {
                        // Split diamond for the Collective's service hull.
                        for(int j=-1;j<=1;j+=2)
                        for(int k=-1;k<=1;k+=2)
                            mesh.Part(emblem+x*(j*10),emblem+Z*(k*14),outwards,1,1.9,team);
                        mesh.Part(emblem-Z*4,emblem+Z*4,x,1.6,1.2,0xC4FFF4);
                    }
                    mesh.Part(rail+Z*71,rail+Z*77,x,51,1.2,team);
                    for(int end=-1;end<=1;end+=2)
                    {
                        var brace=rail+x*(end*44);
                        mesh.Part(brace+Z*3,brace+Z*81,x,6,2.4,0x273C51,.8);
                        mesh.Part(brace+Z*4,brace+Z*18,x,7,3.2,0x607D90,.78);
                        mesh.Part(brace+Z*61,brace+Z*66,x,6,3,0xBCD7E0);
                    }
                }
                if((g.Improved&(1<<slot))!=0)
                {
                    if(slot<g.SentryTips.Length&&g.SentryTips[slot]!=default)
                    {
                        var tip=g.SentryTips[slot];
                        var pivot=Combat.SentryPivot(slot);
                        var axis=(tip-pivot).Unit;
                        var side=axis.Cross(Z).Unit;
                        var flat=Z.Cross(side);
                        mesh.Round(pad+Z*102,pad+Z*105,x,23,23,0x202F41);
                        mesh.Part(pivot-flat*19,pivot+flat*12,side,19,10,0x435C70,.84);
                        mesh.Part(pivot-flat*13+Z*11,pivot+flat*7+Z*11,side,12,4,0x748D9E,.65);
                        mesh.Part(pivot+flat*8+Z*11,pivot+flat*10+Z*11,side,5,1.8,0xFFEAB2);
                        mesh.Part(pivot+axis*12,tip-axis*8,Z,4,5,0x26374A);
                        mesh.Part(tip-axis*14,tip-axis*10,Z,5,6,team);
                        mesh.Part(tip-axis*9,tip,Z,5,6,0x526F82);
                        if(close)
                        {
                            mesh.Part(tip,tip+axis*.3,Z,3,4,0x0C1928);
                            for(int k=-1;k<=1;k+=2)
                            {
                                var cheek=pivot+side*(k*17);
                                mesh.Part(cheek-flat*14,cheek+flat*16,side,5,8,team,.8);
                                mesh.Part(cheek+flat*16,cheek+flat*17,side,3,4,0xFFEAC3);
                                var vent=cheek+side*(k*5);
                                mesh.Part(vent-flat*10,vent+flat*7,side,1.2,4,0x25394B);
                                mesh.Part(vent-flat*9+side*(k*1.3),vent+flat*2+side*(k*1.3),side,.6,1.2,0xA6CAD3);
                            }
                        }
                    }
                    else if(first.Side<0)
                    {
                        mesh.Round(pad+Z*132,pad+Z*138,x,9,6,0xB9FFED,.65);
                        for(int k=-1;k<=1;k+=2)
                        {
                            var foot=pad+x*(k*18)+Z*102;
                            mesh.Part(foot,foot+x*(k*4)+Z*24,x,5,9,0x243945,.65);
                            mesh.Part(foot+x*(k*4)+Z*24,foot+x*(k*1)+Z*31,x,3,6,team,.45);
                        }
                    }
                }
            }
            foreach(var p in mesh.Sorted(resolveOverlap:true))yield return p;
        }
    }
}
