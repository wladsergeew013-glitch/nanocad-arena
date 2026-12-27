using System.Drawing.Imaging;

namespace CadDustLab;

internal sealed partial class GameWindow
{
    internal void TacticsReview(string folder)
    {
        Directory.CreateDirectory(folder);
        using var bitmap=new Bitmap(1280,720);
        using var painter=Graphics.FromImage(bitmap);
        using var report=new StreamWriter(Path.Combine(folder,"tactics-check.txt"),false){AutoFlush=true};
        foreach(var map in new[]{ArenaDefinition.Port,ArenaDefinition.Glacier})
        {
            var world=Scene.Load(map);
            foreach(var team in new[]{Team.T,Team.CT})
            {
                var sim=new Combat(world,true,new CombatPreferences(15,1,4,10,team,UiLanguage.Russian,false));
                sim.ReviewMap(new Player(world),report,(name,frame)=>{
                    canvas.Paint(painter,frame,false,null);
                    bitmap.Save(Path.Combine(folder,name+".png"),ImageFormat.Png);
                });
            }
        }
        report.WriteLine("TACTICS CHECKS PASSED");
    }
}
public sealed partial class Combat
{
    private static double DeltaXY(V a,V b)=>((a-b) with{Z=0}).Length;
    internal void ReviewMap(Player player,TextWriter report,Action<string,Frame> save)
    {
        string id="tactics-"+(scene.Arena.Snow?"snow":"port")+(Side<0?"-east":"-west");
        int count=0;
        void Require(bool good,string description)
        {
            if(!good)throw new InvalidOperationException($"{id} / {description} / {pointer.X} {pointer.Y} / {mapView}");
            count++;
        }
        void Step(GameInput input)=>Advance(player,input,.016);
        void Key(int key,bool shifted=false)=>Step(new GameInput(Walk:shifted,Actions:new[]{key}));
        void Point(V to,bool left=false,bool right=false,bool shift=false,double scale=1)
        {
            V d=to-pointer;
            Step(new GameInput(Dx:d.X/scale,Dy:-d.Y/scale,Fire:left,Aim:right,Walk:shift){PointerScale=scale});
        }
        void Tap(V pos){Point(pos,true);Point(pos);}
        void Shot(string suffix)=>save(id+"-"+suffix,scene.Render(Time,player.Camera,Snapshot()));
        RestartRound(player,true);
        var all=Squad().ToArray();
        var a=all[0];var b=all[1];
        Key('M');
        int budget=TeamCredits;
        var markers=new List<ScreenPolygon>();
        foreach(bool small in new[]{true,false})
        {
            var pad=Sector.Location(1);
            var med=MapIcons.StockPosition(markers,pad,true,sectors,mapView.Plot,small);
            var ammo=MapIcons.StockPosition(markers,pad,false,sectors,mapView.Plot,small);
            Require((med-ammo).Length>=(small?38:62)&&med.X<mapView.Plot(pad).X,"separate supplies on flag");
        }
        int up=KeyActions.PreviousWeapon,down=KeyActions.NextWeapon;
        V focus=TacticalView.Mid+new V(36,-14,0);
        Point(focus,scale:1.25);
        var pivot=cursor;
        Require(MapOpen&&!direct&&mapView.Level==0&&DeltaXY(mapView.Plot(pivot),focus)<.01,"open and scale");
        Tap(focus);
        Require(!direct&&rally==null&&all.All(u=>u.Tasks.Count==0)&&TeamCredits==budget,"empty LMB does not move squad");
        for(int i=1;i<=5;i++)
        {
            Key(up);
            Require(mapView.Level==Math.Min(4,i)&&DeltaXY(cursor,pivot)<.001,"wheel pivot +");
        }
        for(int i=1;i<=5;i++)
        {
            Key(down);
            Require(mapView.Level==Math.Max(0,4-i)&&DeltaXY(cursor,pivot)<.001,"wheel pivot -");
        }
        Tap(new(-608,340,0));Require(mapView.Level==1,"zoom button");
        Tap(new(-655,340,0));Require(mapView.Level==0,"zoom out button");
        Point(TacticalView.OverviewCenter,true);
        var mini=TacticalView.OverviewCenter+new V(14,6,0);
        Point(mini,true);Point(mini);
        Require(!miniHeld&&mapView.Level==2&&DeltaXY(mapView.Center,TacticalView.MiniWorld(mini))<.01,"overview pan");
        Point(TacticalView.Mid);var initial=mapView;
        Step(new GameInput(Strafe:1,Forward:1));
        Require(mapView.Center.X>initial.Center.X&&mapView.Center.Y>initial.Center.Y&&pointer==TacticalView.Mid,"WASD pan");
        initial=mapView;
        Step(new GameInput(Fire:true){SpaceHeld=true});
        Step(new GameInput(Dx:32,Dy:18,Fire:true){SpaceHeld=true});Step(default);
        Require(!mapPanning&&DeltaXY(mapView.Plot(initial.Center),TacticalView.Mid+new V(32,-18,0))<.01&&dragOrigin==null&&selectedMask==0&&rally==null,"pan never selects");
        foreach(var edge in new[]{new V(-1,-1,0),new V(1,1,0)})
        {
            var bound=mapView.CenterAt(edge*999999);
            var corner=bound.Center+new V(TacticalView.Width*.5*edge.X,TacticalView.Height*.5*edge.Y,0)*(1/bound.Zoom);
            Require(DeltaXY(corner,TacticalView.WorldMid+new V(TacticalView.Width*.5*edge.X,TacticalView.Height*.5*edge.Y,0))<.01,"bounds");
        }
        Tap(new(-538,340,0));Require(mapView==default,"overview button");
        for(int i=0;i<Sector.Count;i++)
        {
            Tap(new(127+96*i,203,0));
            Require(mapView.Level>=2&&TacticalView.Contains(mapView.Plot(Sector.Location(i)))&&DeltaXY(cursor,Sector.Location(i))<.01,"locate sector "+i);
        }
        for(int i=0;i<4;i++)
        {
            Tap(new(130+169*i,-131,0));
            Require(garageOpen&&bench==Hangar.Model(i,Side<0)&&TeamCredits==budget,"chassis "+i);
            Key('M');
        }
        Key(8);Key('F');
        Require(mapView.Level==2&&DeltaXY(player.Eye,cursor)<1,"find player");
        Key(8);
        var cell=grid[Side<0?5:0];
        Tap(mapView.Plot(cell.Point));
        Require(buildMode==3&&TeamCredits==budget,"inspect generator without spending");
        Key('N');Key(8);
        // Keep two units close enough to overlap at default zoom.
        a.Eye=scene.GroundNear(new V(822,622,64.03));b.Eye=a.Eye+new V(49,0,0);
        Point(mapView.Plot(a.Eye));for(int i=0;i<4;i++)Key(up);
        Tap(mapView.Plot(a.Eye));
        Require(direct&&selectedMask==Bit(a),"select one nearby soldier");
        Key('F');
        Require(DeltaXY(cursor,a.Eye)<1,"locate selected unit");
        Point(mapView.Plot(a.Eye)+new V(-14,-14,0),true);
        Point(mapView.Plot(b.Eye)+new V(14,14,0));
        Require(selectedMask==(Bit(a)|Bit(b)),"zoom selection box");
        Key(8);
        Point(mapView.Plot(Sector.Location(0)),right:true);
        Point(mapView.Plot(Sector.Location(2)),right:true,shift:true);
        Require(a.Tasks.Count==2&&b.Tasks.Count==2&&a.Tasks[0].Flag==0&&a.Tasks[1].Flag==2&&all.Skip(2).All(u=>u.Tasks.Count==0),"queue kept on selected pair");
        Require(Field.Ping!=null&&Field.Signal==RadioCall.Move,"movement ping");
        Key(up);Key(up);
        Point(mapView.Plot(Sector.Location(2)));
        Shot("route");
        var old=Field;
        Point(TacticalView.Mid);
        Key('P');
        Require(Field.Signal==RadioCall.Mark&&Field.Ping==cursor&&a.Tasks.Count==2&&TeamCredits==budget,"mark without orders");
        var target=a.Tasks[1].Point;
        Point(new V(-460,-272,0),true);
        Step(new GameInput(Fire:true,Actions:new[]{up}));
        Require(mapView.Level==2&&dragTask!=null,"task drag locks zoom");
        Point(mapView.Plot(Sector.Location(2)),right:true);
        Require(a.Tasks[1].Point==target&&dragTask==null,"cancel drag at zoom");
        Key(8);
        Require(old.View.Level==2&&old.Signal==RadioCall.Move&&old.View!=Field.View,"immutable render data");
        if(scene.Arena.Snow)
        {
            V room=new(-644,970,64.03);
            Point(mapView.Plot(room));Key(up);Key(up);Key(up);
            Point(mapView.Plot(room));Key('B');
            Require(a.Tasks.Count==1&&a.Tasks[0].Window>=0&&b.Tasks[0].Window>=0&&a.Tasks[0].Window!=b.Tasks[0].Window,"window defense");
            Require(Field.Signal==RadioCall.Guard,"guard ping");
            Shot("windows");
            Point(TacticalView.Small(room),true);Point(TacticalView.Small(room));
            Point(mapView.Plot(room));
            Shot("station");
        }
        Key(8);
        var mark=Side<0?Sector.Location(0):Sector.Location(3);
        Point(mapView.Plot(mark));Key('P');Key('C');
        Require(!MapOpen&&Field.Ping is {} pin&&DeltaXY(pin,mark)<.01,"pin survives close");
        var hud=scene.Render(Time,player.Camera,Snapshot());
        Require(hud.Labels.Any(t=>t.Text.Contains("МЕТКА  ")),"world pin and range");
        save(id+"-ping",hud);
        Time+=8;
        Require(Field.Ping==null,"signal ends");
        var faces=new List<ScreenPolygon>();
        PortHud.Box(faces,-800,-450,1600,900,0);PortHud.Box(faces,-750,-306,810,607,0);
        PortHud.Box(faces,10,225,12,20,0);
        var text=new List<ScreenLabel>{new(new V(-23,207,0),"Outside",20,1),new(TacticalView.Mid,"Inside",20,1)};
        MapCrop.Apply(faces,1,text,0);
        Require(faces.Count==2&&faces[1].Points.All(TacticalView.Contains)&&text.Count==1&&text[0].Text=="Inside","viewport clipping");
        Health=0;OpenCommand();
        Key(up);Key('F');
        Require(Dead&&MapOpen&&!direct&&mapView.Level==2&&DeltaXY(cursor,Strongholds.Position(Side<0))<1,"deploy focus");
        // The eight-second ping expiry crossed the first economy tick.
        int beforePan=TeamCredits;
        Point(TacticalView.Mid);Step(new GameInput(Fire:true){SpaceHeld=true});
        Step(new GameInput(Fire:true,Dx:96){SpaceHeld=true});Step(default);
        Require(Dead&&MapOpen&&TeamCredits==beforePan&&dropPin==null,"pan does not deploy");
        RestartRound(player,true);
        Require(mapView==default&&Field.Ping==null&&selectedMask==0,"match reset");
        // Use the ordinary simulation for the gallery, no synthetic actors.
        for(int frame=0;frame<1450;frame++)Advance(player,default,.025);
        if(!Dead)
        {
            if(!MapOpen)Key('M');
            Point(mapView.Plot(Sector.Location(Side<0?3:0)));
            Shot("front");
            Key(up);Key(up);
            Shot("detail");
            Point(TacticalView.OverviewCenter,true);Point(TacticalView.OverviewCenter);
            Shot("center");
            Key(8);Point(mapView.Plot(Sector.Location(Side<0?1:2)));Key('P');Key('C');
            Shot("field");
        }
        report.WriteLine($"{id}: {count} passed");
    }
}
