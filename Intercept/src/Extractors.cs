namespace CadDustLab;

public sealed partial class Scene
{
    private ShelterWall[] housings=Array.Empty<ShelterWall>();
    private int[][]? extractorCells;
    internal ReadOnlySpan<int> ExtractorCells(int id)=>extractorCells==null?default:extractorCells[id];
    internal void UpdateExtractors(MetalYard[] yards)
    {
        if(housings.Length==0&&!yards.Any(y=>y.Hull>0))return;
        extractorCells??=yards.Select(y=>
        {
            var wall=y.Housing;
            return Navigation.Areas.Values.Where(a=>wall.Overlaps(a.Center,false)).Select(a=>a.Id).ToArray();
        }).ToArray();
        var solids=new List<ShelterWall>(yards.Length);
        for(int i=0;i<yards.Length;i++)
            if(yards[i].Hull>0)solids.Add(yards[i].Housing with{Slot=~(BreachView.Limit+i)});
        housings=solids.ToArray();
        RefreshPassages();
    }
}

public sealed partial class Combat
{
    internal const int ExtractorHull=260, ExtractorRadius=29, ExtractorHeight=77;
    internal const double ExtractorDelay=3;

    // Reserve fixed installations and cargo space even on a neutral pad.
    // Infantry and vehicles can still cross it until the machine is built.
    private bool ExtractorReserved(V stand,double half)
    {
        if(!Progression)return false;
        foreach(var yard in yards)
        {
            var d=stand-yard.Extractor;
            if(d.Z> -8&&d.Z<ExtractorHeight+64&&Math.Abs(d.X)<ExtractorRadius+half&&
                Math.Abs(d.Y)<ExtractorRadius+half)return true;
        }
        return false;
    }

    // Check the final footprints only when a team has finished holding the
    // pad. A soldier, peer or arriving vehicle can keep it clear by moving off.
    private bool ExtractorOccupied(MetalYard yard,Player player)
    {
        var box=yard.Housing;
        if(!Dead&&!Driving&&!landingPlayer&&box.Overlaps(player.Eye,player.Crouched)||
            HelpWindow(null)>0&&box.Overlaps(CarePoint(null),false))return true;
        foreach(var b in Bots)
            if((b.Alive||HelpWindow(b)>0)&&box.Overlaps(b.Eye,b==seat&&peerBody?.Crouched==true))return true;
        for(int i=0;i<2;i++)foreach(var v in (i==0?home:rival).Vehicles)
            if(v.Unit!=0&&new Bounds3(v.Unit,v.Position,v.Course).Overlaps(box))return true;
        foreach(var pod in pods)if(CapsuleHull.Intersects(pod.Position,box))return true;
        foreach(var post in posts)
            if((post.Hull>0||post.Expire>Time)&&CapsuleHull.Intersects(post.Position,box))return true;
        return false;
    }

    private void RefreshExtractor(int id)
    {
        scene.UpdateExtractors(yards);
        foreach(var b in Bots)
        {
            if(!b.Alive||b==seat||Across(yards[id].Extractor,b.Eye)>850)continue;
            foreach(int cell in scene.ExtractorCells(id))b.Avoid.Remove(cell);
            b.RepathAt=0;
            b.StuckTime=b.MarchTime=0;
        }
    }

    private StructureChange HitExtractor(int id,int side,double damage)
    {
        if(!CanFight||!Progression||(uint)id>=(uint)yards.Length||damage<=0)return default;
        var yard=yards[id];
        if(yard.Hull<=0||yard.Owner==side)return default;
        int remaining=Math.Max(0,yard.Hull-(int)Math.Ceiling(damage));
        var next=yard with{Hull=remaining,Changed=Time};
        if(remaining>0)yards[id]=next;
        else
        {
            // The pad survives as a neutral objective. There is no wreck
            // bounty or instant payout to either side for recycling it.
            yards[id]=next with{Owner=0,Lift=0,Cooldown=ExtractorDelay,Disputed=yard.Locked,Waiting=false};
            RefreshExtractor(id);
            var wall=yard.Housing;
            effects.RemoveAll(e=>!e.Blood&&(NearestFace(wall,e.Position)-e.Position).Length<.06);
            WorldSound(Sound.Collapse,(wall.Low+wall.High)*.5,true);
            JournalEvent($"Экстрактор М{id+1} разрушен");
        }
        return new(yard.Hull,remaining,0,0);
    }
}
