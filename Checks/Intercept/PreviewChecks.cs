using CadDustLab;
using System.Reflection;

// Same frames, model selection and combat probes in the Windows host and plugin.
internal static class PreviewChecks
{
    internal static void Run(string folder,Action<string,Frame> save)
    {
        const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
        using var report=File.CreateText(Path.Combine(folder,"preview-check.txt"));
        var scene=Scene.Load(ArenaDefinition.Port);
        var p=new Player(scene);
        var g=new Combat(scene,true);
        g.RestartRound(p,true);
        void Test(bool ok,string name)
        {
            if(!ok)throw new InvalidOperationException("Preview / "+name);
            report.WriteLine(name);
        }
        var type=typeof(Combat).Assembly.GetType("CadDustLab.ModelGallery")!;
        var gallery=Activator.CreateInstance(type,flags,null,new object[]{UiLanguage.Russian,scene},null)!;
        bool Key(int k)=>(bool)type.GetMethod("Press",flags)!.Invoke(gallery,new object[]{k})!;
        Frame Draw(double t)=>(Frame)type.GetMethod("Draw",flags)!.Invoke(gallery,new object?[]{t,null})!;
        void Snap(string file,double t)
        {
            var frame=Draw(t);
            Test(frame.Polygons.Count>65&&frame.Polygons.All(a=>a.Points.All(v=>double.IsFinite(v.X)&&double.IsFinite(v.Y))),file+" "+frame.Polygons.Count);
            save(file,frame);
        }
        void Click(int x,int y)
        {
            int k=(int)type.GetMethod("Hit",flags)!.Invoke(gallery,new object[]{(double)x,(double)y})!;
            if(k==0||!Key(k))throw new InvalidOperationException($"Gallery hit {x} {y}");
        }
        bool Label(string value)=>Draw(.41).Labels.Any(l=>l.Text.Contains(value));
        Click(130,442);Click(115,660);Click(115,251);
        Key(8);Key(8);Click(130,532);
        Test(Label("Удар ножом")&&!Label("Перезарядка"),"Knife action instead of reload");
        Click(130,250);
        Snap("knife-rest",.45);
        Click(130,443);
        Snap("knife-sweep",.45);
        Click(1380,176);
        var tipAtRest=Draw(.1).Polygons.Where(x=>x.FaceId< -1).SelectMany(x=>x.Points).ToArray();
        var tipAtReach=Draw(.46).Polygons.Where(x=>x.FaceId< -1).SelectMany(x=>x.Points).ToArray();
        Test(tipAtRest.Length>120&&!tipAtRest.SequenceEqual(tipAtReach),"Knife model moves in first person");
        Test(tipAtRest.SequenceEqual(Draw(.99).Polygons.Where(x=>x.FaceId< -1).SelectMany(x=>x.Points)),"Knife returns to exact grip");
        Snap("knife-hands",.1);Snap("knife-contact",.46);
        gallery=Activator.CreateInstance(type,flags,null,new object[]{UiLanguage.Russian,scene},null)!;
        Snap("gallery-team",.62);
        Test(Label("Броня")&&!Label("Падения")&&!Label("Образцы модулей"),"Infantry branch");
        Click(130,345);Click(130,440);Test(Label("Тяжёлая"),"Armor");
        Click(115,170);Click(114,445);Snap("gallery-categories",.23);
        Click(165,451);Click(115,258);Snap("gallery-rifle",.42);
        Test(Label("STRUT R35"),"Rifle loadout");
        Click(1380,176);Snap("gallery-hands",.6);
        Test(Label("STRUT R35")&&Label("Тяжёлая"),"Same first person loadout");
        Key('J');Key(8);Key(8);Key('T');Snap("gallery-east",.25);
        Click(110,537);Click(129,537);Snap("gallery-fall",.81);
        for(int side=0;side<2;side++)
        {
            Key('T');
            for(int i=0;i<6;i++){Click(105,251+69*i);Test(Draw(.72).Polygons.Count>50,"Fall "+i);}
        }
        Key('T');Click(754,67);
        Snap("gallery-tank",.23);
        Click(99,448);Click(112,252);Click(140,442);Snap("gallery-heavy",.63);
        Test(Label("Против брони"),"Main armament");
        Key(8);Key(8);Click(122,526);
        for(int i=0;i<7;i++)
        {
            if(i==3)Click(144,741);
            Click(105,248+94*(i<3?i:i-3));
            Snap("gallery-module-"+i,.33);
            int detached=Draw(.33).Polygons.Count;
            Test(Draw(.33).Polygons.Count>250,"Mesh "+i);
            var first=Draw(.23).Polygons.Skip(50).Take(120).SelectMany(p=>p.Points);
            Test(!first.SequenceEqual(Draw(.91).Polygons.Skip(50).Take(120).SelectMany(p=>p.Points)),"Animated "+i);
            string code=new[]{"D12","C9","P8","K2","K4","K7","K8"}[i];
            Click(1395,182);
            Test(Label(i<3?"На танке":"На Соте")&&Label(code)&&Draw(.33).Polygons.Count>175,"Mounted "+code);
            Snap("mount-"+code,.44);
            Test(Draw(.33).Polygons.Count!=detached,"Different geometry "+code);
            var tilt=type.GetMethod("Drag",flags)!;
            for(int k=1;k<=12;k++)
            {
                tilt.Invoke(gallery,new object[]{Math.PI/6/.009,0d});
                var shot=Draw(.44);
                Test(shot.Polygons.Count>138&&shot.Labels.Any(l=>l.Text.Contains(code))&&
                     shot.Polygons.All(a=>a.Points.All(v=>double.IsFinite(v.X)&&double.IsFinite(v.Y))),code+" view "+k);
                if(k==3||k==6||k==9)save("mount-"+code+"-"+k,shot);
            }
            Snap("mount-"+code+"-fire",.65);
            Key('J');
            Test(Draw(.33).Polygons.Count==detached&&Label(code),"Back to "+code);
        }
        Key('X');Test(Label("Спаренный")&&Label("K2"),"Hive cycle wraps");
        Key('T');Test(Label("ПВО")&&Label("P8"),"Dominion remembers sample");
        Key('T');Test(Label("Спаренный"),"Collective remembers sample");
        Key(8);
        Click(104,440);Click(104,362);
        Click(105,259);
        Snap("hive-port-closed",.68);
        Test(Label("Крепление свободно"),"Empty mount readout");
        var idle=Draw(.68).Polygons.Count;
        Click(105,362);
        Snap("hive-port-active",.74);
        Test(Draw(.68).Polygons.Count>idle,"Physical left weapon replaces cover");
        Test(Label("Урон  9"),"Spark readout");
        Key('X');Test(Label("Урон  26")&&Label("Разлом"),"Side cycle");
        Key(8);Key(8);Key('T');
        Test(Label("Против брони"),"Fittings preserved on return");
        Click(1040,62);
        var visited=new HashSet<string>();
        for(int i=0;i<7;i++)
        {
            Click(102,253+69*i);
            int count=Draw(.1).Labels.Count(l=>Combat.Catalog.Any(w=>w.Name==l.Text))-2;
            for(int j=0;j<count;j++)
            {
                Click(100,253+69*j);
                var kit=Draw(.53).Labels.First(l=>l.Position.X==453-800&&l.Position.Y==450-186).Text;
                Test(visited.Add(kit)&&Draw(.53).Polygons.Count>54,kit);
                if(kit=="CYCLONE 120")Snap("gallery-weapon",.18);
                Key('J');Test(Label(kit),"equipped "+kit);
                Key('J');Test(Label(kit)&&Draw(.53).Polygons.Count>49,"FPP "+kit);
                Key('J');
            }
            Key(8);
        }
        Test(visited.Count==Combat.Catalog.Length,"Every catalog entry");
        Key('1');Click(110,537);Click(129,537);
        Click(240,145);Test(Label("Стойка")&&Label("Ходьба"),"Parent link opens animations");
        Click(129,537);Click(80,145);Test(Label("Броня"),"Root link opens loadout");
        Click(114,445);Test(!Label("Распад")&&Label("Винтовки"),"Return from falls to equipment");
        Click(165,451);Click(115,258);Click(1380,176);
        Snap("gallery-path",.42);
        Click(70,144);
        Test(Label("Броня")&&Label("STRUT R35"),"Root link keeps the selected kit");
        Test(Draw(.23).Labels.Any(l=>l.Text=="1-е лицо"&&l.Color==0x70F4D3),"Keep camera on root link");
        Key('1');
        if(!Label("Коллектив"))Key('T');
        Click(110,345);Click(110,538);Key(8);
        Test(Label("Призма")&&Label("Ближний бой"),"Prism loadout opens melee branch");
        Click(115,445);
        foreach(var choice in new[]{"КЛИНКИ","КОПЬЁ","РЕЗАК"})
        {
            int edge=choice=="КЛИНКИ"?0:choice=="КОПЬЁ"?1:2;
            Click(128,260+94*edge);
            Test(Draw(.12).Labels.Any(l=>l.Text==choice&&l.Position.Y==450-850),"Socket "+choice);
            Snap("edge-"+edge+"-side",.48);
            Key('J');
            Snap("edge-"+edge+"-hands",.18);
            Snap("edge-"+edge+"-strike",.48);
            Key('J');
        }
        Key(8);Click(115,542);
        Test(Label("Взмах")&&!Label("Перезарядка"),"Melee instead of reload");
        Click(115,442);Key(8);Click(110,345);Click(130,440);Key(8);
        Test(Label("TRACE 35"),"Restored Collective rifle after switching back");
        Key('T');Test(Label("STRUT R35"),"Dominion keeps the same inventory role");
        Test(!Key('G')&&g.Time==0,"Back without simulation");
        var home=typeof(Combat).GetField("home",flags)!.GetValue(g)!;
        var rival=typeof(Combat).GetField("rival",flags)!.GetValue(g)!;
        void Set(object obj,string name,object value)
        {
            var f=obj.GetType().GetField(name,flags);
            if(f!=null)f.SetValue(obj,value);else obj.GetType().GetProperty(name,flags)!.SetValue(obj,value);
        }
        {
            var spar=new Combat(scene,true);
            var bystander=new Player(scene);
            spar.RestartRound(bystander,true);
            var scout=spar.Bots.First(x=>x.IsCt);
            var soldier=spar.Bots.First(x=>!x.IsCt);
            var start=Strongholds.Bay(false);
            var goal=start+new V(0,66,0);
            Set(typeof(Combat).GetField("home",flags)!.GetValue(spar)!,"Unit",0);
            Set(typeof(Combat).GetField("rival",flags)!.GetValue(spar)!,"Unit",0);
            scout.Eye=start;scout.Heading=Math.PI;
            soldier.Eye=goal;soldier.Heading=Math.PI;soldier.Health=200;
            var hit=typeof(Combat).GetMethod("CloseFighter",flags)!;
            void Contact(double time,V point)
            {
                Set(spar,"Time",time);
                hit.Invoke(spar,new object[]{scout,bystander,point,soldier});
            }
            Set(scout,"NextShot",0d);
            Set(scout,"ReactAt",0d);
            int Pending()=>(int)typeof(Combat.Bot).GetField("SlashTarget",flags)!.GetValue(scout)!;
            Contact(50,goal);
            Test(Pending()==0,"No strike facing away");
            scout.Heading=0;Contact(51,goal);
            Test(Pending()==soldier.Id&&soldier.Health==200,"Telegraph before hit");
            Contact(51.24,goal+new V(0,80,0));
            Test(Pending()==0&&soldier.Health==200,"Leave reach before contact");
            Contact(52,goal);Contact(52.24,goal);double afterHit=soldier.Health;
            Contact(52.27,goal);
            Test(afterHit<200&&afterHit==soldier.Health,"A swing deals damage once");
            soldier.Heading=0;Contact(53,goal);Contact(53.24,goal);
            Test(Math.Abs(afterHit-soldier.Health-113)<.001,"Rear ambush bypasses plating");
            var sectorState=(Sector[])typeof(Combat).GetField("sectors",flags)!.GetValue(spar)!;
            var targetHQ=typeof(Combat).GetField("home",flags)!.GetValue(spar)!;
            Set(targetHQ,"Integrity",3200);Set(targetHQ,"Tower",0);
            int HP()=>(int)targetHQ.GetType().GetProperty("Integrity",flags)!.GetValue(targetHQ)!;
            var strikeSite=typeof(Combat).GetMethod("StrikeSite",flags)!;
            bool ContactSite(double time)
            {
                Set(spar,"Time",time);
                return (bool)strikeSite.Invoke(spar,new object[]{scout,.08})!;
            }
            scout.Heading=-Math.PI*.5;scout.Covering=-1;
            var contact=Strongholds.Core(false)+new V(111,0,64.03);
            Set(scout,"Goal",contact);
            scout.Eye=contact;
            Test(scene.CanOccupy(contact)&&!ContactSite(55)&&HP()==3200,"Closed gate blocks scout");
            sectorState[0]=new(0,-1,-1,false);
            scout.Eye=Strongholds.Approach(false);
            Test(!ContactSite(56)&&HP()==3200,"No strike at a distant routing waypoint");
            scout.Eye=contact;
            Test(ContactSite(57)&&HP()==3200&&ContactSite(57.24)&&HP()==3174,"Scout strikes exposed plinth at contact");
            sectorState[0]=new Sector(0,1,1,false){Hull=320};
            scout.Eye=sectorState[0].Center+new V(107,0,0);
            Set(scout,"Goal",scout.Eye);
            Test(ContactSite(58)&&ContactSite(58.24)&&sectorState[0].Hull==288,"Blade hits hostile tower shell");
            var force=typeof(Combat).GetMethod("BladeHit",flags|BindingFlags.Static)!;
            double HitArmor(Plating plate)=>(double)force.Invoke(null,new object[]{46d,plate,false})!;
            Test(HitArmor(Plating.Light)>HitArmor(Plating.Medium)&&HitArmor(Plating.Medium)>HitArmor(Plating.Heavy),"Plate reduces frontal blade hits");
        }
        var point=Strongholds.Bay(false);
        Set(home,"Unit",2);Set(home,"Position",point);Set(home,"Course",0d);
        Set(rival,"Unit",0);
        V a=point+new V(0,-126,0),b=point+new V(0,126,0);
        double Ray(V x,V y)=>(double)typeof(Combat).GetMethod("FireTrace",flags)!.Invoke(g,new object?[]{x,y,null,null})!;
        Test(scene.Trace(a,b)>.99&&Ray(a,b) is >.22 and <.28,"Friend hull blocks gunfire");
        Set(home,"Course",Math.PI/2);
        Test(Ray(a,b) is >.12 and <.18,"Rotated footprint");
        Set(home,"Unit",3);Set(home,"Position",point+new V(0,0,145));
        Test(Ray(a,b)>.99,"Aircraft leaves ground path open");
        Set(home,"Unit",2);Set(home,"Position",point);Set(home,"Course",0d);
        p.Place(scene,a);
        for(int i=0;i<60;i++)p.Move(scene,1,0,false,.02,220,false,false,g);
        Test(p.Eye.Y<point.Y-76&&p.Eye.Y>point.Y-83,"Player stopped at side armor");
        for(int i=0;i<30;i++)p.Move(scene,-1,0,false,.02,220,false,false,g);
        Test(p.Eye.Y<point.Y-108,"Can retreat");
        var speed=typeof(Combat).GetMethod("CollisionPower",BindingFlags.Static|BindingFlags.NonPublic)!;
        int Hit(int unit,double v)=>(int)speed.Invoke(null,new object[]{unit,v,1d})!;
        Test(Hit(1,100)==0&&Hit(3,305)==0&&Hit(1,305)==94&&Hit(2,159)==113,"Speed gate and class");
        Test(Balance.Factor(DamageType.Collision,Plating.Heavy)<Balance.Factor(DamageType.Collision,Plating.Medium)&&
            Balance.Factor(DamageType.Collision,Plating.Medium)<Balance.Factor(DamageType.Collision,Plating.Light),"Armor reduces impact");
        var bot=g.Bots.First(x=>x.Enemy);
        foreach(var other in g.Bots)other.Health=0;
        bot.Health=100;bot.Eye=point+new V(104,0,0);
        Set(home,"Unit",2);
        bool Ram()=>(bool)typeof(Combat).GetMethod("MeetsInfantry",flags)!.Invoke(g,new object?[]{home,point+new V(5,0,0),0d,p,new V(159,0,0),null,null})!;
        Test(Ram()&&bot.Health<100,"Vehicle hits enemy");
        double after=bot.Health;
        Ram();Test(bot.Health==after,"No repeated ram damage");
        g.RestartRound(p,true);
        p.Place(scene,new V(-1100,672,64.03),Math.PI/2);
        g.Advance(p,new GameInput(Actions:new[]{(int)'J'}),.02);
        Test(g.ViewState().ShoulderView&&(g.ViewPose(p).Eye-p.Eye).Length>70,"Shoulder view");
        Test(scene.Trace(p.Eye,g.ViewPose(p).Eye)>.999,"Camera arm clear");
        save("camera-third",scene.Render(g.Time,g.ViewPose(p),g.ViewState()));
        g.Advance(p,new GameInput(Actions:new[]{(int)'J'}),.02);
        Test(!g.ViewState().ShoulderView&&(g.ViewPose(p).Eye-p.Eye).Length<1,"First person");
    }
}
