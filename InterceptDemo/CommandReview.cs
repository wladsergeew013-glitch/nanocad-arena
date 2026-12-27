using System.Drawing.Imaging;
namespace CadDustLab;

internal sealed partial class GameWindow
{
    internal void CommandReview(string folder)
    {
        Directory.CreateDirectory(folder);
        using var report=new StreamWriter(Path.Combine(folder,"command-check.txt"),false){AutoFlush=true};
        foreach(var map in new[]{ArenaDefinition.Port,ArenaDefinition.Glacier})
        foreach(var side in new[]{Team.T,Team.CT})
        foreach(var language in new[]{UiLanguage.Russian,UiLanguage.English})
        {
            int width=map.Snow?1920:1280;
            using var bitmap=new Bitmap(width,width*9/16);
            using var graphics=Graphics.FromImage(bitmap);
            var scene=Scene.Load(map);
            var battle=new Combat(scene,true,new CombatPreferences(9,1,4,10,side,language,false));
            battle.CheckCommand(new Player(scene),report,(name,frame)=>{
                canvas.Paint(graphics,frame,false,null);
                bitmap.Save(Path.Combine(folder,name+".png"),ImageFormat.Png);
            });
        }
    }
}

public sealed partial class Combat
{
    // Navigate with the actual mouse edge detector, not direct calls to widget methods.
    internal void CheckCommand(Player pilot,TextWriter report,Action<string,Frame> save)
    {
        RestartRound(pilot,true);
        string tag=(scene.Arena.Snow?"snow":"port")+(Side>0?"-west-":"-east-")+(Language==UiLanguage.Russian?"ru":"en");
        autoEconomy=false;Time=freezeEnds+1;incomeAt=aiAt=planAt=9999;
        void Require(bool ok,string part)
        {
            if(!ok)throw new InvalidOperationException(tag+" / "+part+" / "+pointer+" / "+Snapshot().Notice);
            report.WriteLine("OK "+tag+" / "+part);
        }
        void Step(GameInput command=default)=>Advance(pilot,command,.016);
        void Point(double x,double y,bool fire=false)
        {
            var d=new V(x,y,0)-pointer;
            Step(new GameInput(Dx:d.X,Dy:-d.Y,Fire:fire){PointerScale=1});
        }
        void Click(double x,double y){Point(x,y,true);Step();}
        void Select(Desk desk)=>Click(desk switch
        {Desk.Map=>-700,Desk.Orders=>-510,Desk.Garage=>-310,Desk.Research=>-74,Desk.Build=>205,Desk.HQ=>420,_=>641},400);
        Frame Snap(string key)
        {
            var frame=scene.Render(Time,RenderCamera(pilot),Snapshot());
            if(!frame.Labels.Any(t=>t.Text==Language.Pick("Исследования","Research")&&t.Position.Y>=374))
                throw new InvalidOperationException(tag+" / missing header on "+key);
            if(scene.Arena.Snow==(Side<0)&&Language==UiLanguage.Russian||key=="tree"&&Side<0)
                save("desk-"+tag+"-"+key,frame);
            return frame;
        }
        Step(new GameInput(Actions:new[]{(int)'M'}));Step();
        Require(MapOpen&&!Dead,"open");
        int cash=TeamCredits;
        Point(-410,340);
        Require(Snap("map").Labels.Any(t=>t.Position.Y< -411&&t.Text.Contains(Resources.Name(Resources.Cash,Language))),"resource hover without a purchase");
        Click(-609,332);Require(mapView.Level==1,"zoom from map header");
        var view=mapView;
        Select(Desk.Orders);Require(direct,"orders");Snap("squad");
        Select(Desk.Build);Require(!direct&&buildMode>0&&buildMode!=OfficePage,"build");
        Point(185,114);
        Require(Snap("build").Labels.Any(t=>t.Text==Resources.CostDetail(Snapshot(),Resources.Metal,WorkSpecs.Metal(Purchase.Bunker))),"cost icon shows scrap after build");
        Point(173,-5);
        Require(Snap("post").Labels.Any(t=>t.Text==Resources.CostDetail(Snapshot(),Resources.Cash,WorkSpecs.Price(Purchase.Flag,1).Cash)),"flag cost on hover");
        Select(Desk.Garage);Require(garageOpen&&buildMode==0&&bench==0,"vehicles");Snap("garage");
        Click(-553,85);Require(bench==1,"open first chassis");Snap("workshop");
        Click(-714,333);Require(garageOpen&&bench==0,"back to garage");
        Select(Desk.Research);Require(!garageOpen&&treeOpen,"research");
        double points=home.Science;
        Click(-311,253);Click(450,-294);
        Require(topic==1&&home.Science==points&&home.Mask==0,"locked science cannot be spent");
        Click(592,-194);
        Require(buildMode==OfficePage&&!treeOpen,"lab shortcut goes to HQ");Snap("hq");
        Click(550,340);Require(fundOpen,"budget");Snap("budget");
        Select(Desk.Research);Require(!fundOpen&&treeOpen&&TeamCredits==cash,"leave budget via tabs, zero charge");
        home.HQ.Lab=3;home.Science=108;
        Click(-612,165);
        Require(topic==3&&home.Mask==0&&home.Science>=108,"preview never spends");
        Snap("tree");
        Click(461,-293);
        double paid=home.Science;
        Require(Tech.Has(home.Mask,3)&&Math.Abs(paid-108+Tech.Price(3))<1,"confirm logistics");
        Click(461,-293);Require(home.Science>=paid,"duplicate confirm is free");
        Click(-683,-343);Require(topic==Tech.Autopilot,"autopilot node");Snap("autopilot");
        Click(53,-329);Click(461,-293);
        Require(topic==Tech.InfluenceII&&!Tech.Has(home.Mask,Tech.InfluenceII),"influence prerequisite");
        int rate=Income(Side),slots=Manpower(home);
        Click(-273,-329);Require(topic==Tech.InfluenceI&&Income(Side)==rate,"income preview is free");Snap("income");
        Click(461,-293);
        Require(Income(Side)==rate+240&&Manpower(home)==slots,"influence I without new slots");
        Click(53,-329);Click(461,-293);
        Require(Income(Side)==rate+480&&Manpower(home)==slots,"influence II without new slots");Snap("income-ready");
        Select(Desk.Map);
        Require(mapView.Equals(view)&&!direct&&!garageOpen&&!treeOpen&&buildMode==0,"same camera on return");
        Click(-656,335);
        Require(mapView.Level==0,"zoom back");
        var site=sectors[2];
        var flag=mapView.Plot(site.Center);
        Click(flag.X,flag.Y);Require(focusSector==site.Id,"flag selection");
        Click(-151,-273);Require(attackSector==site.Id,"attack priority by mouse");Snap("priority");
        Click(-151,-273);Require(attackSector==-1,"cancel priority");
        Select(Desk.Deploy);Require(!MapOpen,"return to battle");

        HurtPlayer(500,pilot);
        for(int i=0;i<100&&!MapOpen;i++)Step();
        Require(Dead&&MapOpen&&Snapshot().Support.Self.Open,"wounded deployment");
        Select(Desk.Research);Click(594,344);
        Require(Snapshot().Rescue.Called,"call from research");
        Select(Desk.Map);Click(339,-87);
        Require(classId==1,"kit selection");Snap("wounded");
        Click(132,104);Require(deployIndex==0,"select base");
        Select(Desk.Orders);
        int row=Squad().Take(9).TakeWhile(b=>!b.Alive||b.Helping>=0||b.Project!=null).Count();
        Require(row<9,"active unit in roster");
        Click(345,CommandScreen.RowTop(row+1)-13);
        var chosen=Squad().ElementAt(row);
        Require(Picked(chosen),"pick a unit while down");
        var bMarker=mapView.Plot(sectors[1].Center);
        Point(bMarker.X,bMarker.Y);Step(new GameInput(Aim:true));Step();
        Require(chosen.Tasks.Count==1&&chosen.Tasks[0].Flag==1,"right click order to B while down");
        var queue=chosen.Tasks.ToList();
        Select(Desk.Research);Click(-602,144);
        Require(topic==3&&Tech.Has(home.Mask,3),"inspect studied node while down");
        Select(Desk.Garage);Click(-182,81);Require(bench>0,"inspect chassis while down");
        Select(Desk.Orders);
        Require(Picked(chosen)&&queue.SequenceEqual(chosen.Tasks)&&deployIndex==0&&TeamCredits==cash,
            "tabs preserve squad, orders and deployment without spending");
        Select(Desk.Garage);
        deadAt=Time-20;
        Select(Desk.Deploy);
        for(int i=0;i<40&&Dead;i++)Step();
        Require(!MapOpen&&!Dead,"deploy at HQ from another tab");
        Step(new GameInput(Actions:new[]{(int)'M'}));Step();
        focusSector=attackSector=2;topic=7;
        ChangeTeam(Side>0?Team.CT:Team.T,pilot);
        Require(attackSector<0&&focusSector<0&&topic==0&&!Snapshot().Rescue.Called,"no old team orders");
    }
}
