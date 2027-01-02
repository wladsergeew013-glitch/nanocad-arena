using CadDustLab;

// Drive the public interface used by both hosts. Avoid references to UI
// internals so this test also works against the packaged nanoCAD assembly.
internal static class DeskChecks
{
    internal static void Run(string folder,Action<string,Frame> save)
    {
        Directory.CreateDirectory(folder);
        using var report=File.CreateText(Path.Combine(folder,"desk-check.txt"));
        foreach(var map in new[]{ArenaDefinition.Port,ArenaDefinition.Glacier})
        foreach(var faction in new[]{Team.T,Team.CT})
        {
            string tag=(map.Snow?"snow-":"port-")+(faction==Team.T?"west":"east");
            var scene=Scene.Load(map);
            var p=new Player(scene);
            var game=new Combat(scene,true);
            if(game.PlayerTeam==faction)game.RestartRound(p);
            else game.ChangeTeam(faction,p);
            CombatSnapshot State()=>game.Snapshot();
            void Step(GameInput input=default)=>game.Advance(p,input,.016);
            void Check(bool ok,string part)
            {
                if(!ok)throw new InvalidOperationException(tag+" / "+part+" / "+State().Notice);
                report.WriteLine(tag+" / "+part);
            }
            void Point(double x,double y,bool fire=false,bool aim=false)
            {
                var old=State().Front.Pointer;
                Step(new GameInput(Dx:x-old.X,Dy:old.Y-y,Fire:fire,Aim:aim){PointerScale=1});
            }
            void Click(double x,double y){Point(x,y,true);Step();}
            void Mark(int site,bool fire=false,bool aim=false)
            {
                var v=State().Field.View;
                V q=v.Plot(Sector.Location(site));
                Point(q.X,q.Y,fire,aim);
            }
            Step(new GameInput(Actions:new[]{(int)'M'}));Step();
            var balance=game.TeamCredits;
            Check(game.MapOpen&&State().Sectors.Length==Sector.Count,"map");
            Click(-620,340);
            Check(State().Field.View.Expanded,"expand tactical map");
            save("desk-full-"+tag,scene.Render(game.Time,game.RenderCamera(p),State()));
            Click(-620,340);Check(!State().Field.View.Expanded,"restore tactical panel");
            Click(360,400);Click(502,63);
            var inventory=scene.Render(game.Time,game.RenderCamera(p),State());
            Check(inventory.Labels.Any(t=>t.Text=="МОЙ НАБОР"||t.Text=="MY LOADOUT")&&State().Front.ClassId==0,"preview a field kit");
            save("desk-inventory-"+tag,inventory);
            Click(563,-364);
            Check(State().Front.ClassId==1&&game.TeamCredits==balance,"apply a field kit without placing a crate");
            Click(-531,400);
            var list=State().Field.Squad;
            int k=Array.FindIndex(list,b=>b.Alive);
            Check(State().Field.Direct&&k is >=0 and <9,"orders");
            int id=list[k].Id;
            OrderStop[] Route()=>State().Field.Squad.First(b=>b.Id==id).Route;
            Click(199,200-34*(k+1));
            Check(State().Field.Chosen(id),"single unit");
            Mark(2);Click(172,-239);
            Check(Route().Length==0,"button does not act on previous flag");
            Mark(1,true);Step();
            Check(Route().Length==1&&Route()[0] is {Flag:1,Hold:false},"one attack");
            Click(680,-308);Click(401,-239);Mark(2);
            Check(Route().Length==1,"queue preview");
            save("desk-order-"+tag,scene.Render(game.Time,game.RenderCamera(p),State()));
            Mark(2,true);Step();
            Check(Route().Length==2&&Route()[0] is {Flag:1,Hold:false}&&Route()[1] is {Flag:2,Hold:true},"append defense");
            var queued=Route();
            Click(171,-242);Mark(4,false,true);Step();
            Check(Route().SequenceEqual(queued),"cancel instead of issuing a second order");
            Click(-193,400);
            Point(554,-391,true);
            Check(State().Score,"hold scoreboard");
            Step();
            Check(!State().Score&&State().Field.Tree,"return without a click");
            Click(-388,400);Step(new GameInput(Actions:new int[]{'V'}));
            var tabs=scene.Render(game.Time,game.RenderCamera(p),State());
            Check(State().Field.Tree&&!State().Field.Garage&&!tabs.Labels.Any(t=>t.Position.Y>=374&&
                t.Text is "Техника" or "Vehicles"),"no vehicle tab or shortcut");
            Click(-501,400);
            Check(game.TeamCredits==balance&&State().Field.Chosen(id)&&Route().SequenceEqual(queued),"no extra orders or spending");
            Click(481,-303);Mark(4,true);Step();
            Check(State().Field.Signal==RadioCall.Mark&&Route().SequenceEqual(queued),"signal");
            Click(638,-243);Check(Route().Length==0,"clear");
            Mark(5,false,true);Step();
            Check(Route().Length==1&&Route()[0] is {Flag:5,Hold:false},"quick order");
            Click(684,403);Check(!game.MapOpen,"resume");
        }
    }
}
