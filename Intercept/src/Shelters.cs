namespace CadDustLab;
public readonly record struct ShelterWall(V Low,V High,int Tint)
{
    public int Slot {get;init;}=default;
    public int Side {get;init;}=default;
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
    public static V Facility(int number,int type)=>type==0?Pad(number):Sector.Location(number)+new V(number<2?117:-117,0,-64.03);

    private bool DamageFacility(int slot,int side,double value)
    {
        if(endurance[slot]==0)return false;
        int idx=slot%Sector.Count;
        if(slot>=Sector.GridStart&&grid[slot-Sector.GridStart].Owner==side)return false;
        endurance[slot]=Math.Max(0,endurance[slot]-(int)Math.Ceiling(value));
        damagedUntil[slot]=Time+5;
        if(endurance[slot]==0)
        {
            Rubble(slot>=Sector.GridStart?grid[slot-Sector.GridStart].Point-new V(0,0,64):Facility(idx,slot/Sector.Count),slot);
            scene.Shelters=scene.Shelters.Where(w=>w.Slot!=slot).ToArray();
            shelterMask&=~(1<<slot);
            if(slot>=Sector.GridStart)
            {
                var cell=grid[slot-Sector.GridStart];
                BaseFor(cell.Owner<0).Generator--;
                grid[slot-Sector.GridStart]=cell with{Owner=0,Tier=0};
            }
            else if(slot<Sector.Count)improved&=~(1<<slot);
            Cue(Sound.Pulse);
        }
        return true;
    }
    private void HitCover(V contact,double value)
    {
        foreach(var wall in scene.Shelters)
        {
            if(contact.X<wall.Low.X-.05||contact.X>wall.High.X+.05||
               contact.Y<wall.Low.Y-.05||contact.Y>wall.High.Y+.05||
               contact.Z<wall.Low.Z-.05||contact.Z>wall.High.Z+.05)continue;
            if((wall.Slot>=Sector.GridStart||wall.Side!=Side)&&DamageFacility(wall.Slot,Side,value))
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
    // The static navigation mesh predates fieldworks. Route around the complete
    // cover including both side posts, so squad members do not trap each other.
    private V ClearBarricade(Bot bot,V motion)
    {
        foreach(var wall in scene.Shelters)
        {
            if(wall.Slot<Sector.Count||wall.Slot>=Sector.GridStart||wall.High.Y-wall.Low.Y<120)continue;
            var center=(wall.Low+wall.High)*.5;
            var d=center-bot.Eye;
            if(Math.Abs(d.X)>62||Math.Abs(d.Y)>88||Math.Abs(d.Z)>73)continue;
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
        int slot=type*Sector.Count+s.Id;
        if(type==0&&buildMode==0&&endurance[slot]>0){UpgradeOutpost(s.Id);return;}
        if(endurance[slot]>0){Show("Уже построено","Already built");return;}
        if(Time<damagedUntil[slot]){Show("Площадка восстанавливается","Pad cooling down");return;}
        int cost=type==0?700:250, power=type==0?10:5;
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
            if(piece.Overlaps(lastEye,false)||HelpWindow(null)>0&&piece.Overlaps(CarePoint(null),false)||
                Bots.Any(b=>!b.Taken&&!b.Pilot&&(b.Alive||!b.LostInCabin)&&piece.Overlaps(b.Eye,false)))
            {Show("Освободите площадку у флага","Clear the pad near the flag");return;}
        }
        if(!Pay(team,type==0?Purchase.Bunker:Purchase.Cover,cost,power,item:s.Id,worker:worker))return;
        endurance[slot]=type==0?520:215;
        scene.Shelters=walls.ToArray();shelterMask|=1<<slot;
        Show("Построено    /    "+s.Name,"Built    /    "+s.Name);
        Cue(Sound.Order);
    }
}
internal static partial class WorldArt
{
    private static IEnumerable<Patch> Cover(CombatSnapshot g,V eye)
    {
        for(int i=0;i<g.Walls.Length;i++)
        {
            var wall=g.Walls[i];var span=wall.High-wall.Low;
            var center=(wall.High+wall.Low)*.5;
            if((eye-center).Length>1850)continue;
            var mesh=new Mesh(eye,-5800-i);
            mesh.Part(center-Z*(span.Z*.5),center+Z*(span.Z*.5),new V(1,0,0),span.X*.5,span.Y*.5,wall.Tint);
            foreach(var p in mesh.Sorted())yield return p;
        }
    }
}
