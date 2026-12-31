using CadDustLab;
using System.Globalization;

// The same public input and snapshot must work with a desktop build and the
// packaged nanoCAD assembly. Sample physical endpoints, not just button labels.
internal static class GrenadeChecks
{
    internal static void Run(string folder,Action<string,Frame> save)
    {
        Directory.CreateDirectory(folder);
        using var log=File.CreateText(Path.Combine(folder,"grenade-check.txt"));
        foreach(var map in new[]{ArenaDefinition.Port,ArenaDefinition.Glacier})
        foreach(var team in new[]{Team.T,Team.CT})
        {
            string tag=(map.Snow?"snow-":"port-")+(team==Team.T?"west":"east");
            var scene=Scene.Load(map);
            var body=new Player(scene);
            var g=new Combat(scene,true);
            if(g.PlayerTeam==team)g.RestartRound(body,true);
            else g.ChangeTeam(team,body);
            void Step(GameInput command=default)=>g.Advance(body,command,.025);
            void Key(int key)=>Step(new GameInput(Actions:new[]{key}));
            CombatSnapshot View()=>g.Snapshot();
            void Verify(bool value,string label)
            {
                if(!value)throw new InvalidOperationException(tag+" / "+label+" / "+View().Notice);
                log.WriteLine(tag+" / "+label);
            }
            for(int i=0;i<600&&!g.CanFight;i++)g.Advance(body,default,.06);
            Verify(g.CanFight&&!g.Dead&&View().BeltGrenades.Count==1,"one standard issue");
            var start=View();
            Key('G');
            for(int i=0;i<12;i++)Step();
            var view=View();
            Verify(view.BeltGrenades is {Active:true,Hand.Armed:false,Path.Length:>1}&&
                view.Thrown.Length==0&&view.Ammo==start.Ammo,"predict before committing");
            Key(27);Step();
            Verify(!View().BeltGrenades.Active&&g.HasOrb,"stow safely");
            Key('G');
            for(int i=0;i<28;i++)Step(new GameInput(Fire:true));
            view=View();
            Verify(view.BeltGrenades.Hand is {Armed:true,Timer:>2.7 and <2.9}&&
                view.BeltGrenades.Count==0&&view.Thrown.Length==0,"live fuse");
            if(!map.Snow)save("cast-"+tag,scene.Render(g.Time,g.RenderCamera(body),view));
            Step();
            var path=View().BeltGrenades.Path!;
            var p=path[^1].Point;
            for(int i=0;i<7;i++)Step();
            var shot=View().Thrown.Single(t=>t.OwnerId==0);
            Verify(shot.Kind==Payload.Fragment&&shot.Remaining>2&&View().Ammo==start.Ammo,"release once");
            log.WriteLine(string.Format(CultureInfo.InvariantCulture,
                "{0} / {1} marks / projected {2:F1} {3:F1} {4:F1} / in flight {5:F1} {6:F1} {7:F1}",
                tag,path.Length,p.X,p.Y,p.Z,shot.Point.X,shot.Point.Y,shot.Point.Z));
            for(int i=0;i<117;i++)Step();
            Verify(!View().BeltGrenades.Active&&View().Thrown.All(t=>t.OwnerId!=0)&&!g.HasOrb,
                "fuse expired, no duplicate cast");
        }
    }
}
