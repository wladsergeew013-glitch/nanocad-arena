namespace CadDustLab;

public sealed partial class Combat
{
    internal const int MineLimit=6;
    private const double MineTrigger=49;
    private sealed record GroundCharge(V Point,V Normal,int Side,Bot? Engineer,double ArmAt);
    private readonly List<GroundCharge> laidMines=new();

    private string MineIssue(int team,V? foot=null)
    {
        string L(string a,string b)=>Language.Pick(a,b);
        int n=0;
        foreach(var m in laidMines)
        {
            if(m.Side==team)n++;
            if(foot.HasValue&&(m.Point-foot.Value).Length<84)return L("Рядом другая мина","Another mine nearby");
        }
        if(n>=MineLimit)return L("Лимит мин команды","Team mine limit");
        if(team==Side&&home.HQ.Metal-MaterialsHeld().Metal<WorkSpecs.Metal(Purchase.Mine))
            return L("Нужно 8 металла","Need 8 metal");
        return "";
    }

    private bool PlaceMine(V floor,Bot? worker=null)
    {
        int team=worker==null?Side:worker.IsCt?-1:1;
        if(!Progression||MineIssue(team,floor)!=""||worker!=null&&(worker.Role!=3||worker.MineStock<=0))return false;
        var top=floor+new V(0,0,9);
        double t=scene.Trace(top,floor-new V(0,0,12),out var n);
        if(t>=1||n.Z<.76)return false;
        var mark=top-new V(0,0,t*21)+n*.65;
        if(!Pay(BaseFor(team<0),Purchase.Mine,0,automatic:worker!=null,worker:worker?.Id??0))return false;
        laidMines.Add(new(mark,n,team,worker,Time+1.5));
        if(worker!=null)worker.MineStock--;
        else
        {
            supplyAt=Time+((skills&4)==0?10:7);
            Show("Мина установлена   •   Взведение через 1,5 с","Mine placed   •   Arms in 1.5 s");
        }
        WorldSound(Sound.Seal,mark,false);
        return true;
    }

    private bool MineInteraction(Player player,bool tap)
    {
        if(classId is not (2 or 3)||Infiltrator||laidMines.Count==0)return false;
        var aim=SightAxis(player.Yaw,player.Pitch);
        for(int i=0;i<laidMines.Count;i++)
        {
            var c=laidMines[i];
            var point=c.Point+c.Normal*3;
            var diff=point-player.Eye;
            if(diff.Length>132||diff.Unit.Dot(aim)<.94||scene.Trace(player.Eye,point)<.999)continue;
            hint=c.Side==Side?Language.Pick("E   Снять свою мину","E   Remove friendly mine"):
                Language.Pick("E   Обезвредить мину","E   Disarm mine");
            hold=0;
            if(tap){if(c.Side!=Side)CreditService(CareerRole.Engineer,40);laidMines.RemoveAt(i);Cue(Sound.Seal);hint="";}
            return true;
        }
        return false;
    }

    private MineView[] MineSnapshot()
    {
        if(laidMines.Count==0)return Array.Empty<MineView>();
        var views=new MineView[laidMines.Count];
        for(int i=0;i<views.Length;i++)
        {
            var mine=laidMines[i];
            views[i]=new(mine.Point,mine.Normal,mine.Side,Time>=mine.ArmAt,Math.Max(0,mine.ArmAt-Time));
        }
        return views;
    }

    private void TickMines(Player player)
    {
        if(!CanFight||!Progression)return;
        for(int i=laidMines.Count-1;i>=0;i--)
        {
            var m=laidMines[i];
            if(Time<m.ArmAt)continue;
            V start=m.Point+m.Normal*3;
            bool Contact(V feet)
            {
                var d=feet-start;
                return Math.Abs(d.Z)<30&&d.X*d.X+d.Y*d.Y<MineTrigger*MineTrigger&&
                    FireTrace(start,feet+new V(0,0,10))>=.9999;
            }
            bool blast=m.Side!=Side&&!Dead&&!Driving&&!landingPlayer&&Contact(player.Eye-new V(0,0,player.Crouched?30:64));
            if(!blast)foreach(var b in Bots)
            {
                if(!b.Alive||b.Pilot||(b.IsCt?-1:1)==m.Side||!Contact(b.Eye-BoxHeight))continue;
                blast=true;break;
            }
            Base? tripped=null;
            if(!blast)foreach(var v in BaseFor(m.Side>0).Vehicles)
            {
                if(v.Unit is 0 or 3||v.AirUntil>Time)continue;
                var p=UnitCenter(v);
                if(Across(p,start)>Clearance(v.Unit)+16||Math.Abs(p.Z-start.Z)>97||
                    FireTrace(start,p,target:v)<.999)continue;
                tripped=v;blast=true;break;
            }
            if(!blast)continue;
            laidMines.RemoveAt(i);
            // Edge contact under a track is a direct hit. Falloff from the
            // hull centre would spare the heaviest vehicles on contact.
            DetonateCharge(Payload.Mine,m.Engineer,m.Side,start,player,
                tripped==null?default:new SolidContact(0,MossTarget.Hull,0,tripped));
        }
    }

    private void MineApproach(Bot b)
    {
        if(!Progression||b.MineStock<1||b.Role!=3||b.Pilot||b.Project!=null||b.Priority!=null||
            b.Id==builder||b.Helping>=0||Time<b.CheckMine||Time-b.LastSeen<2||b.Health<RatedHealth(b,52))return;
        b.CheckMine=Time+3.1+(b.Id%5)*.23;
        int team=b.IsCt?-1:1;
        if(MineIssue(team)!=""||!WithinLimits(BaseFor(team<0),Purchase.Mine))return;
        foreach(var point in sectors)
        {
            if(point.Owner!=team||point.Contested||Across(point.Center,b.Eye)>275)continue;
            // Put a sensor on a nearby approach, never in the deployment centre.
            var outwards=((point.Center-b.Eye) with{Z=0}).Unit*(-1);
            if(outwards.Length<.6)outwards=ForwardOf(b);
            if(!scene.TryWalk(b.Eye,outwards*72,out var stand,82)||Math.Abs(b.Eye.Z-stand.Z)>28||
                Across(stand,point.Center)<97||KitOccupancy(stand)!=""||FireTrace(b.Eye,stand-BoxHeight+new V(0,0,5))<.999)continue;
            if(PlaceMine(stand-BoxHeight,b))
            {
                b.NextShot=Time+.5;b.ChargedAt=Time;
                return;
            }
        }
    }
}
