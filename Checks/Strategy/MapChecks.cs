namespace CadDustLab;

public sealed partial class Combat
{
    private static void CheckMapIcons(Scene scene,bool east)
    {
        var g=new Combat(scene,true,new CombatPreferences(9,1,4,10,east?Team.CT:Team.T,UiLanguage.English,false),16044);
        g.RestartRound(new Player(scene),true);
        g.Time=g.freezeEnds+1;
        V hq=Strongholds.Position(east);
        void Check(bool ok,string rule)
        {
            if(!ok)throw new InvalidOperationException($"Map / {east} / {g.mapView} / {rule}");
        }
        void Press(V point)
        {
            g.pointer=point;g.LocatePointer();g.MapButtons(new GameInput(Fire:true));
        }
        var radar=new PlanDrawing(scene.Arena);
        foreach(int owner in new[]{1,-1})
        foreach(bool shotDown in new[]{false,true})
        {
            var ship=new CruiserView(1,owner,0,Sector.Location(Sector.Control),g.Time-6,shotDown?0:450);
            var view=g.Snapshot() with{Cruiser=ship};
            int tint=Banner.Owner(owner);
            var pins=new List<ScreenPolygon>();
            var labels=new List<ScreenLabel>();
            radar.Radar(pins,view,labels);
            Check(labels.Any(l=>l.Text==ChassisName(5,owner<0,view.Language)&&l.Color==tint),"radar cruiser faction");
            pins.Clear();
            StrikeScreen.Incoming(pins,view,default);
            Check(pins.Count>=7&&pins.TakeLast(4).Take(3).All(p=>p.Color==tint),"map cruiser faction");
            Check(pins.Take(pins.Count-7).All(p=>p.Color==tint),"cruiser patrol faction");
        }
        g.Health=0;g.OpenCommand();
        for(int level=0;level<=TacticalView.MaxLevel;level++)
        foreach(int x in new[]{-350,0,350})
        foreach(int y in new[]{-205,0,205})
        {
            var view=new TacticalView(level,0,0);
            g.mapView=view=view.CenterAt(hq+new V(x,y,0)*(1/view.Scale));
            if(!TacticalView.Contains(view.Plot(hq)))continue;
            var mark=view.BaseTag(east);
            Check(mark!=null,"missing HQ tag");
            var point=mark.GetValueOrDefault();
            var margin=new V(TacticalView.TagHalfWidth,TacticalView.TagHalfHeight,0);
            Check(TacticalView.Contains(point+margin)&&TacticalView.Contains(point-margin),"clipped tag");
            Check(!g.grid.Any(cell=>view.OverBaseTag(view.Plot(cell.Point),east)),"obscured generator");
            Check(!view.OverBaseTag(view.Plot(Strongholds.Bay(east)),east),"obscured bay");
            Check(!view.OverBaseTag(view.Plot(Strongholds.Core(east)),east),"obscured core");
            Check(!view.OverBaseTag(view.Plot(Strongholds.FlightPad(east)),east),"obscured flight pad");
            foreach(var pos in new[]{point,view.Plot(hq)})
            {
                g.deployIndex=5;g.dropPin=hq;
                Press(pos);g.MapButtons(default);
                Check(g.deployIndex==0&&g.dropPin==null&&!g.garageOpen,"base deployment");
            }
        }
        g.Bots.Clear();g.Health=100;
        var start=hq+new V((east?-1:1)*180,0,64.03);
        for(int i=1;i<=9;i++)g.Bots.Add(new Bot{Id=i,IsCt=east,Eye=start,Role=i%4});
        for(int zoom=0;zoom<=2;zoom++)
        {
            g.OpenCommand();
            g.mapView=new TacticalView(zoom,0,0).CenterAt(hq);
            var pins=g.LandingPins();
            if(zoom==2){Check(pins==null,"close zoom must use exact position");continue;}
            foreach(var b in g.Squad())
            {
                g.OpenCommand();
                V p=g.Badge(b,pins);
                Check(g.Field.UnitIcon(b.Id,b.Eye)==p,"map and input must use the same icon");
                Check(g.Squad().All(a=>a==b||(g.Badge(a,pins)-p).Length>=25),"stacked squad");
                Press(p);b.Eye=start+new V(0,540,0);g.MapButtons(default);b.Eye=start;
                Check(g.direct&&g.selectedMask==Bit(b),"retain clicked unit during movement");
                g.OpenCommand();
                Press(p-new V(7,7,0));g.pointer=p+new V(7,7,0);g.MapButtons(default);
                Check(g.direct&&g.selectedMask==Bit(b),"box selection must match the badge");
            }
        }
    }
}
