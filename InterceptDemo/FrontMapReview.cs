using System.Drawing.Imaging;
namespace CadDustLab;

internal static class FrontMapReview
{
    internal static void Run(string dir)
    {
        Directory.CreateDirectory(dir);
        using var sample=new Canvas();
        using var bitmap=new Bitmap(1280,720);
        using var graphics=Graphics.FromImage(bitmap);
        sample.Resize(bitmap.Size);
        using var report=new StreamWriter(Path.Combine(dir,"overview.tsv")){AutoFlush=true};
        report.WriteLine("map\tseconds\tbots\tvisible\toverFlag\tstacked\tvehicles\tcrews");
        foreach(var map in new[]{ArenaDefinition.Port,ArenaDefinition.Glacier})
        {
            var scene=Scene.Load(map);
            var team=map.Snow?Team.CT:Team.T;
            var game=new Combat(scene,true,new CombatPreferences(15,1,4,10,team,UiLanguage.Russian,false),16044);
            var pilot=new Player(scene);
            game.RestartRound(pilot,true);
            var tag=map.Snow?"snow":"port";
            void Step(GameInput input=default)=>game.Advance(pilot,input,.05);
            void Click(double x,double y)
            {
                var d=new V(x,y,0)-game.ViewState().Front.Pointer;
                Step(new GameInput(Dx:d.X,Dy:-d.Y,Fire:true){PointerScale=1});Step();
            }
            void Save(int at,string panel)
            {
                var state=game.ViewState();
                var f=state.Field;
                var frame=scene.Render(game.Time,pilot.Camera,state);
                sample.Paint(graphics,frame,false,null);
                graphics.Flush();
                bitmap.Save(Path.Combine(dir,$"{tag}-{at}-{panel}.png"),ImageFormat.Png);
                if(panel!="map")return;
                var units=state.Actors.Where(a=>a.Fall==0&&a.IsCt==state.Economy.Home.East).ToArray();
                var points=units.Select(a=>f.UnitIcon(a.Id,a.Eye)).ToArray();
                var stacked=points.Count(p=>points.Count(q=>(q-p).Length<20)>1);
                var blocked=state.Sectors.Count(s=>points.Any(p=>(p-f.View.Plot(s.Center)).Length<22));
                var pool=state.OtherVehicles.Append(state.Economy.Home).Append(state.Economy.Rival);
                report.WriteLine($"{tag}\t{at}\t{game.Bots.Count}\t{units.Length}\t{blocked}\t{stacked}\t{pool.Count(v=>v.Unit>0)}\t{pool.Count(v=>v.Unit>0&&v.PilotId!=0)}");
            }
            foreach(var at in new[]{9,60,130,225,300})
            {
                while(game.Time<at&&!game.MatchComplete)Step();
                if(game.MatchComplete)break;
                if(!game.MapOpen){Step(new GameInput(Actions:new[]{(int)'M'}));Step();}
                Click(CommandScreen.TabCenter(Desk.Map),400);
                Step(new GameInput(Actions:new[]{8}));Step();
                Save(at,"map");
                Click(-633,338);
                if(!game.ViewState().Field.View.Expanded)throw new InvalidOperationException("Map did not expand");
                Save(at,"full");
                Click(CommandScreen.TabCenter(Desk.Orders),400);Save(at,"order-full");
                Click(-633,338);Save(at,"orders");
                Click(CommandScreen.TabCenter(Desk.Map),400);
            }
        }
    }
}
