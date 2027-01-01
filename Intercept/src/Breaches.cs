using System.IO;
using System.Text.Json;

namespace CadDustLab;

// The same world coordinates feed simulation and the separate command map.
internal readonly record struct Passage(V From,V To)
{
    internal V Center=>(From+To)*.5;
    internal static Passage[] Read(JsonElement data,string key)
        =>data.TryGetProperty(key,out var rows)?rows.EnumerateArray().Select(p=>new Passage(
            new(p[0].GetDouble(),p[1].GetDouble(),p[2].GetDouble()),
            new(p[3].GetDouble(),p[4].GetDouble(),p[5].GetDouble()))).ToArray():Array.Empty<Passage>();
}

// The map owns the bounds of each infill panel. A frame only needs its
// condition and the time and location of the last hit to replay the collapse.
public readonly record struct BreachView(int Hull,double Changed,V Impact)
{
    internal const int Strength=180,Limit=16;
    internal bool Valid=>Hull is >=0 and <=Strength&&double.IsFinite(Changed)&&
        double.IsFinite(Impact.Length)&&Impact.Length<16000;
}

public sealed partial record CombatSnapshot
{
    public BreachView[] Breaches {get;init;}=Array.Empty<BreachView>();
}

public sealed partial class Scene
{
    // Negative slots encode infill and extractor housings. Only player-built
    // facilities belong in Shelters and in the team's endurance mask.
    internal ShelterWall[] BreachSites {get;private set;}=Array.Empty<ShelterWall>();
    internal WorldArt.InfillModel[] InfillModels {get;private set;}=Array.Empty<WorldArt.InfillModel>();
    private int[][] breachCells=Array.Empty<int[]>();
    internal ReadOnlySpan<int> BreachCells(int id)=>breachCells[id];
    private ShelterWall[] shelters=Array.Empty<ShelterWall>(),infill=Array.Empty<ShelterWall>();
    internal ShelterWall[] Shelters
    {
        get=>shelters;
        set{ shelters=value;RefreshWalls(); }
    }
    internal ShelterWall[] CollisionWalls {get;private set;}=Array.Empty<ShelterWall>();
    private void RefreshWalls()
    {
        var walls=infill.Length==0?shelters:shelters.Length==0?infill:shelters.Concat(infill).ToArray();
        CollisionWalls=housings.Length==0?walls:walls.Length==0?housings:walls.Concat(housings).ToArray();
    }
    private void RefreshPassages()
    {
        var blocked=new HashSet<int>();
        foreach(var wall in infill)blocked.UnionWith(breachCells[~wall.Slot]);
        foreach(var wall in housings)blocked.UnionWith(extractorCells![(~wall.Slot)-BreachView.Limit]);
        Navigation.BlockedPassages=blocked.Count==0?null:blocked;
        RefreshWalls();
    }

    private void ReadBreaches(JsonElement data)
    {
        if(!Arena.Snow)return;
        var sites=Passage.Read(data,"breaches");
        if(sites.Length>BreachView.Limit)throw new InvalidDataException("Too many breach sites");
        BreachSites=sites.Select((p,i)=>new ShelterWall(p.From,p.To,0){Slot=~i}).ToArray();
        InfillModels=BreachSites.Select((site,i)=>new WorldArt.InfillModel(site,i)).ToArray();
        // Bake the inverse lookup once. An explosion never scans the whole NAV.
        breachCells=BreachSites.Select(w=>Navigation.Areas.Values.Where(a=>w.Overlaps(a.Center,false))
            .Select(a=>a.Id).ToArray()).ToArray();
    }
    internal void UpdateBreaches(BreachView[] panels)
    {
        if(BreachSites.Length==0)return;
        var solids=new List<ShelterWall>(panels.Length);
        for(int i=0;i<panels.Length;i++)
        {
            if(panels[i].Hull==0)continue;
            solids.Add(BreachSites[i]);
        }
        infill=solids.ToArray();
        RefreshPassages();
    }
}

public sealed partial class Combat
{
    // Copy on write. The render worker and the second player may still own
    // the previous frame when a second round reaches the same opening.
    private BreachView[] breaches=Array.Empty<BreachView>();
    private void ResetBreaches()
    {
        if(scene.BreachSites.Length==0)return;
        breaches=new BreachView[scene.BreachSites.Length];
        Array.Fill(breaches,new BreachView(BreachView.Strength,-10,default));
        scene.UpdateBreaches(breaches);
    }
    private static V NearestFace(ShelterWall wall,V p)=>new(
        Math.Clamp(p.X,wall.Low.X,wall.High.X),Math.Clamp(p.Y,wall.Low.Y,wall.High.Y),Math.Clamp(p.Z,wall.Low.Z,wall.High.Z));
    private StructureChange BreakPanel(int id,V hit,double power)
    {
        if((uint)id>=(uint)breaches.Length||power<=0||!CanFight)return default;
        int before=breaches[id].Hull;
        if(before<=0)return default;
        int after=Math.Max(0,before-(int)Math.Ceiling(power));
        var site=scene.BreachSites[id];
        var contact=NearestFace(site,hit);
        var next=(BreachView[])breaches.Clone();
        next[id]=new(after,Time,contact);
        breaches=next;
        if(after==0)
        {
            scene.UpdateBreaches(next);
            // Old bullet decals must not hang in the air behind a crumbling wall.
            effects.RemoveAll(e=>!e.Blood&&(NearestFace(site,e.Position)-e.Position).Length<.06);
            var center=(site.Low+site.High)*.5;
            // Keep the objective and formation. Only walkers with a local
            // detour should reconsider the newly opened shortcut.
            foreach(var bot in Bots)
            {
                if(!bot.Alive||bot==seat||Across(center,bot.Eye)>850)continue;
                foreach(int cell in scene.BreachCells(id))bot.Avoid.Remove(cell);
                bot.RepathAt=0;
                bot.StuckTime=bot.MarchTime=0;
            }
            WorldSound(Sound.Collapse,contact,true);
            JournalEvent(FormattableString.Invariant($"Пролом {id+1}   {center.X:0} {center.Y:0}"));
        }
        return new(before,after,0,0);
    }

    // Resolve sight lines before damaging anything, then commit the hits last.
    // Even if a shot shatters the first wall, it cannot hit the wall behind it
    // or an infantryman there with fragments from the same blast.
    private readonly record struct CoverImpact(MossTarget Kind,int Id,V Point,double Force,int Side);
    private List<CoverImpact>? ExposedCover(V point,int side,double radius,double power,
        MossTarget direct=MossTarget.Range,int id=-1,Base? ignore=null)
    {
        List<CoverImpact>? impacts=null;
        void Expose(ShelterWall wall,MossTarget kind,int index)
        {
            if(direct==kind&&id==index)return;
            V target=NearestFace(wall,point),delta=target-point;
            double distance2=delta.Dot(delta);
            if(distance2>=radius*radius)return;
            var hit=FirstSolid(point,target,side,ignore:ignore);
            if(hit.Fraction<.99999&&(hit.Kind!=kind||hit.Id!=index))return;
            (impacts??=new()).Add(new(kind,index,target,power*(1-distance2/(radius*radius)),side));
        }
        for(int i=0;i<breaches.Length;i++)
            if(breaches[i].Hull>0)Expose(scene.BreachSites[i],MossTarget.Breach,i);
        for(int i=0;i<yards.Length;i++)
            if(yards[i].Hull>0&&yards[i].Owner!=side)Expose(yards[i].Housing,MossTarget.Extractor,i);
        return impacts;
    }
    private void BlastCover(List<CoverImpact>? impacts)
    {
        if(impacts==null)return;
        foreach(var hit in impacts)
        {
            if(hit.Kind==MossTarget.Extractor)HitExtractor(hit.Id,hit.Side,hit.Force);
            else BreakPanel(hit.Id,hit.Point,hit.Force);
        }
    }
}
