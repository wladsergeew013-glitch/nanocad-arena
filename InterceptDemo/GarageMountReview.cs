namespace CadDustLab;

public sealed partial class Combat
{
    // Use real pointer deltas, button edges and keyboard routing in the same
    // renderer as the desktop game. The fixtures never touch a player's files.
    private static void CheckInteractiveGarage(string folder,Scene scene,CombatPreferences prefs,
        string id,bool east,TextWriter report,Action<string,Frame> save)
    {
        string profile=Path.Combine(folder,"garage-"+id+"-"+Guid.NewGuid().ToString("N"));
        var p=new Player(scene);
        Combat g=null!;
        void Test(bool ok,string part)
        {
            if(!ok)throw new InvalidOperationException(id+" / "+part+" / "+g.Snapshot().Notice);
            report.WriteLine(id+" / mount "+part);
        }
        void Step(GameInput input)=>g.Advance(p,input,.025);
        var buttons=new KeyActions();
        void Keys(params int[] keys)
        {
            foreach(int k in keys)
                if(k is KeyActions.PreviousWeapon or KeyActions.NextWeapon)
                    buttons.Wheel(k==KeyActions.PreviousWeapon?120:-120);
                else buttons.Press(k,false);
            var events=buttons.Drain();
            if(!keys.SequenceEqual(events))throw new InvalidOperationException("Lost garage action");
            Step(new(Actions:events));
        }
        void Point(V pos,bool down=false)=>Step(new(Dx:pos.X-g.pointer.X,Dy:g.pointer.Y-pos.Y,Fire:down){PointerScale=1});
        void Click(V pos){Point(pos,true);Keys();}
        void Drag(V pos,double dx,double dy)
        {
            Point(pos,true);
            Step(new(Dx:dx,Dy:dy,Fire:true){PointerScale=1});
            Keys();
        }
        void Option(int kind)=>Click(new(505,201-kind*80,0));
        void Shot(string name)=>save("mount-"+name+"-"+id,scene.Render(g.Time,g.RenderCamera(p),g.Snapshot()));
        WorkshopView Window()=>g.WorkshopState()??throw new InvalidOperationException(id+" garage closed");
        void Pin(int index)=>Click(WorkshopScreen.Pin(Window(),east,index));
        void Start(bool manual=true,string? folderOverride=null)
        {
            p=new Player(scene);g=new Combat(scene,true,prefs);
            g.UseGaragePresets(folderOverride??profile);
            g.RestartRound(p);
            g.Time=g.freezeEnds+.5;g.planAt=g.aiAt=g.incomeAt=g.Time+1000;
            g.home.HQ.Works=2;g.home.Mask=511;g.home.HQ.ReplaceLosses=false;
            g.home.Power=300;g.home.Generator=2;g.TeamCredits=5000;
            g.enemyCredits=0;g.Bots.Clear();
            p.Place(scene,CampusPad(CampusSlot(east,false))+new V(east?-185:185,0,64.03),east?Math.PI/2:-Math.PI/2);
            Keys();Keys('E');
            Test(g.factoryVisit&&g.garageOpen,"physical workstation");
            if(g.autoEconomy==manual)Keys('K','T','K');
        }
        void Open(int unit)
        {
            int column=unit switch{1=>0,2=>east?1:2,3=>3,_=>east?2:1};
            Click(new(Hangar.Column(column),74,0));
            Test(Window().Unit==unit,"open "+unit);
        }

        Start();
        foreach(int unit in new[]{1,4,3,2})
        {
            Open(unit);
            var slots=Rig.Sockets(unit,east);
            var before=Window().Current;
            Click(WorkshopScreen.Anchor(Window(),east,slots.Length-1));
            Test(Window().Slot==4,"armor anchor "+unit);
            for(int i=0;i<slots.Length;i++)
            {
                Pin(i);
                Test(Window().Slot==slots[i],"badge "+unit+" / "+i);
                Option(slots[i]==4?2:slots[i]==0?1:slots[i]==1?2:slots[i]==2?3:1);
            }
            var preview=Window();
            Test(slots.All(s=>preview.Dirty(s))&&before==g.CurrentRig(unit)&&g.TeamCredits==5000,
                "all sockets staged without debit "+unit);
            Point(new(-510,49,0));
            Keys(KeyActions.PreviousWeapon);
            Test(Window().Zoom>1&&Window().Slot==4,"wheel zoom "+unit);
            Drag(new(-670,17,0),92,-33);
            Test(Window().Angle>.7&&Window().Tilt<-.1,"drag changes both axes "+unit);
            Pin(1);
            Test(Window().Zoom>1&&Window().Angle>.7&&Window().Shown==preview.Shown,"retains pose and draft "+unit);
            Keys(8);
            Test(Window() is {Zoom:1,Angle:0,Tilt:0}&&Window().Shown==preview.Shown,"reset only camera "+unit);
            int previous=Window().Choice;
            Point(new(392,35,0));Keys(KeyActions.NextWeapon);
            Test(Window().Choice==(previous+1)%Rig.Count(Window().Slot)&&Window().Zoom==1,"wheel over list changes only variant "+unit);
            Option(previous);
            // Oblique, overhead and edge-on views. Even if two anchors
            // coincide, each numbered callout remains uniquely clickable.
            int anchors=0,probes=0;
            foreach(double yaw in new[]{-.73,.43,1.58,2.4,3.98})
            {
                var v=preview with{Angle=yaw,Tilt=yaw==.43?.85:-.3,Zoom=yaw>2?1.59:.69};
                for(int i=0;i<slots.Length;i++)
                {
                    var q=WorkshopScreen.Pin(v,east,i);
                    if(!WorkshopScreen.InModel(q)||WorkshopScreen.Action(q,v,false,east)!='1'+i)
                        throw new InvalidOperationException($"unreachable badge {id} {unit} {i} {yaw}");
                    var a=WorkshopScreen.Anchor(v,east,i);
                    if(WorkshopScreen.Action(a,v,false,east)=='1'+i)anchors++;
                    probes++;
                }
            }
            Test(anchors>=probes-4,"anchor projection and "+probes+" rotated callouts "+unit);
            Click(new(-473,-42,0));
            Test(Window().Expanded&&Window().Shown==preview.Shown,"expanded view keeps preview "+unit);
            Drag(new(-670,-126,0),-35,3);
            Test(Window().Angle<-.2&&Window().Expanded&&g.home.HQ.Queue.Count==0,"drag covers old controls "+unit);
            Keys(8);
            Point(new(-310,-66,0));
            Keys(KeyActions.PreviousWeapon,KeyActions.PreviousWeapon,KeyActions.PreviousWeapon);
            Test(Window().Zoom>1.2&&Window().Expanded,"zoom across old panel area "+unit);
            Click(new(-683,211,0));
            Test(Window().Zoom==1&&Window().Expanded,"reset button preserves large view "+unit);
            for(int index=0;index<slots.Length;index++)
            {
                Pin(index);
                Test(Window().Slot==slots[index],"expanded pin "+unit+" / "+index);
            }
            if(unit==4||unit==2)
            {
                Pin(unit==2?0:east?3:1);
                Point(new(-669,-152,0));
                Shot(unit==2?"detail":"close");
            }
            Keys('X');
            Test(!Window().Expanded&&Window().Shown==preview.Shown,"compact with same preview "+unit);
            Pin(1);
            if(unit==4){Pin(east?3:1);Point(new(-52,3,0));Shot("heavy");}
            if(unit==3){Pin(2);Point(new(-692,-8,0));Shot("wings");}
            if(unit==2)
            {
                Point(new(-655,18,0));Shot("tank");
                // Pick the turret by its surface well outside any badge or anchor.
                V? surface=null;
                for(int y=218;y>=20&&surface==null;y-=6)
                for(int x=-530;x< -120;x+=6)
                {
                    V pos=new(x,y,0);
                    if(WorkshopScreen.Action(pos,preview,false,east)!='1')continue;
                    if(Enumerable.Range(0,slots.Length).Any(i=>(WorkshopScreen.Anchor(preview,east,i)-pos).Length<=15))continue;
                    surface=pos;break;
                }
                Test(surface.HasValue,"visible barrel under cursor");
                int selected=g.fixture;
                Drag(surface!.Value,29,12);
                Test(Window().Slot==selected&&Window().Angle>.15,"drag over barrel without selection");
                Keys(8);Click(surface.Value);
                Test(Window().Slot==0&&Window().Shown==preview.Shown,"click visible turret surface");
                Click(new(-125,-90,0));
                Test(Window().Shown==preview.Shown,"research link protects edits");
            }
            Step(new(Aim:true));Keys();
            Test(Window().Locked&&Window().Shown==before&&g.CurrentRig(unit)==before&&!Directory.Exists(profile),
                "RMB cancels every edit "+unit);
            if(unit==2)
            {
                Click(new(-120,-90,0));
                Test(g.garageOpen&&!g.treeOpen&&g.bench==unit&&g.Snapshot().Notice.Contains("M → 5"),"research hint keeps current chassis");
                Keys('V');
            }
            else Keys('V');
        }

        Start();Open(2);
        Pin(0);Option(2);Pin(1);Option(1);Pin(2);Option(2);Pin(3);Option(2);
        var desired=Window().Shown;
        Test(desired.Main is {Kind:2,Grade:3}&&desired.Left.Kind==1&&desired.Right.Kind==2&&desired.Armor.Kind==2,
            "multi-module preview");
        g.TeamCredits=0;Keys('B');
        Test(!Window().Locked&&g.CurrentRig(2)!=desired&&!Directory.Exists(profile),"rejected order leaves draft intact");
        g.TeamCredits=5000;Keys('Q','B');
        Test(g.home.Unit==2&&g.home.GearSet==desired&&g.TeamCredits==5000-Prices[8]&&
            (g.awaitingSeat==g.home||g.Driving),"one-click build and board seals draft and debits once");
        Test(VehiclePreset.Read(profile,2,east)==desired.WithTech(2,east,0)&&
            VehiclePreset.Read(profile,2,!east)==null&&VehiclePreset.Read(profile,4,east)==null,
            "template isolates faction, hull and ranks");

        Start();g.home.Mask=0;Open(2);
        Test(Window().Current==desired.WithTech(2,east,0)&&g.home.Unit==1&&g.TeamCredits==5000,
            "fresh match restores choices at available ranks only");
        g.home.Mask=511;
        Test(Window().Current==desired,"research upgrades restored choices");
        Keys('N');Pin(0);Option(1);Pin(1);Option(2);Pin(2);Option(1);
        var edited=Window().Shown;
        Click(new(255,-387,0));
        Test(g.CurrentRig(2)==edited&&Window().Locked&&g.TeamCredits==5000,"apply set without building");
        Keys('G','B');
        var first=g.home;var original=first.GearSet;
        Keys('N');Pin(0);Option(0);Pin(2);Option(3);Keys('G','B');
        var second=g.home;
        Test(first!=second&&first.GearSet==original&&second.Unit==2&&second.GearSet.Right.Kind==3,
            "different serials and independent fittings");
        second.Servos[1].Next=1000;
        Pin(1);Option(1);Pin(3);Option(1);var refit=Window().Shown;Keys(13);
        Test(first.GearSet==original&&second.GearSet==refit&&second.Servos[1].Next==1000,
            "refit selected serial, preserve untouched fire timer");
        Pin(2);Option(0);Click(new(663,-377,0));
        Test(Window().Locked&&Window().Shown==refit,"button reverts uncommitted removal");

        Start(false);g.TeamCredits=0;Open(2);
        Pin(0);Option(1);Pin(2);Option(2);Keys('G');
        var sealedRig=Window().Shown;Keys('B');
        Test(g.home.HQ.Queue.Count==1&&g.home.HQ.Queue[0].Loadout==sealedRig&&g.TeamCredits==0,
            "queued copy seals preview before payment");
        Pin(0);Option(2);Pin(2);Option(1);Keys(13);
        Test(g.home.HQ.Queue[0].Loadout==sealedRig&&g.CurrentRig(2)!=sealedRig,"editing template leaves previous ticket alone");
        g.home.Mask|=1<<Tech.FactoryReserve;
        Pin(1);Option(3);var lineRig=Window().Shown;Keys('U');
        Pin(1);Option(1);Keys('O');
        Test(g.home.HQ.Factories[0].Spec==lineRig&&g.home.HQ.Factories[1].Spec==Window().Shown&&
            g.home.HQ.Factories[1].Spec!=lineRig&&g.home.HQ.Queue[0].Loadout==sealedRig,
            "independent reserve lines and ticket");
        Point(new(-580,-120,0));Shot("reserve");

        var primary=WorkshopScreen.Profile(desired,2,0,east);
        var rapid=WorkshopScreen.Profile(desired,2,1,east);
        var siege=WorkshopScreen.Profile(desired,2,2,east);
        var aa=WorkshopScreen.Profile(desired with{Right=new(3,3)},2,2,east);
        Test(primary.Range==102&&primary.Armor>primary.Power&&primary.Infantry==277&&
            rapid.Range==420&&rapid.Armor==0&&rapid.Infantry>0&&siege.Infantry==0&&siege.Armor>0&&siege.Air==0&&
            aa.Range==90&&aa.Air>0&&aa.Armor==0&&aa.Infantry==0,"pilot stats follow target and ammunition");
        Point(new(401,-131,0));
        var details=WorkshopScreen.Draw(g.Snapshot(),Window()).Labels!;
        Test(details.Any(label=>label.Text.Contains("40 м")&&label.Text.Contains("160 м")),
            "mounted damage falloff tooltip");
        if(east)Shot("range");
        var bad=VehiclePreset.FileName(profile,2,east);
        File.WriteAllText(bad,"{");
        Test(VehiclePreset.Read(profile,2,east)==null,"damaged JSON ignored");
        LocalSettings.WriteJson(bad,new VehiclePreset(1,2,east,new[]{0,0,0,3}));
        Test(VehiclePreset.Read(profile,2,east)==null,"invalid armor ignored");
        LocalSettings.WriteJson(bad,new VehiclePreset(1,2,!east,new[]{0,0,0,2}));
        Test(VehiclePreset.Read(profile,2,east)==null,"misplaced recipe ignored");
        Start(folderOverride:bad);Open(2);Pin(0);Option(1);Keys(13);
        Test(Window().LocalSaveFailed&&Window().Current.Main.Kind==1,"read-only profile reports failure without breaking match");
    }
}
