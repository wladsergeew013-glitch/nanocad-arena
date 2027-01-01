using System.Drawing.Imaging;
namespace CadDustLab;
internal sealed partial class GameWindow
{
    internal void DominionReview(string folder,bool armorOnly=false,bool casualtyOnly=false)
    {
        Directory.CreateDirectory(folder);
        using var bitmap=new Bitmap(1600,900);
        using var painter=Graphics.FromImage(bitmap);
        canvas.Resize(bitmap.Size);
        using var report=File.CreateText(Path.Combine(folder,"dominion-check.txt"));
        report.AutoFlush=true;
        static ActorView Subject(int i)=>new(7,new V(0,0,64),false,0,0,false)
        {
            Life=100,Carry=1,Suit=i<3?i:0,Class=i switch{1=>Specialty.Assault,2=>Specialty.Heavy,3=>Specialty.Medic,
                4=>Specialty.Engineer,5=>Specialty.Pilot,_=>Specialty.None},Medic=i==3,Engineer=i==4,
            Kit=i==2?"cyclone":i==5?"glock":"ak47"
        };
        void Save(string key,Frame frame)
        {
            canvas.Paint(painter,frame,false,null);
            bitmap.Save(Path.Combine(folder,"dominion-"+key+".png"),ImageFormat.Png);
        }
        if(casualtyOnly){RestingReview(Save,report);return;}
        if(armorOnly){ArmorReview(Save,report);return;}
        string[] titles={"РАЗВЕДЧИК","ШТУРМОВИК","ЭКЗОСКЕЛЕТ","МЕДИК","ИНЖЕНЕР","ПИЛОТ"};
        foreach(bool support in new[]{false,true})
        foreach(var (name,angle) in new[]{("front",.0),("quarter",.54),("flank",1.24),("rear",Math.PI+.36)})
        {
            var frame=new Frame(new(),default,0,0);
            void R(int x,int y,int w,int h,int c)=>PortHud.Box(frame.Polygons,x-800,450-y-h,w,h,c);
            void T(int x,int y,string text,int scale,int c)=>frame.Labels.Add(new(new V(x-800,450-y,90),text,scale,c));
            V sight=new V(Math.Sin(angle),Math.Cos(angle),.084).Unit;
            R(0,0,1600,900,0x0F1D2D);
            R(38,39,7,33,0xFF863F);
            T(65,67,"ДОМИНИОН",31,0xFF954F);
            T(338,65,support?"ЛЁГКАЯ БРОНЯ   /   СПЕЦИАЛИЗАЦИИ":"ПЕХОТА   /   СЕРИЯ 07",24,0xE2EFF8);
            T(1346,65,"ПЕРЕХВАТ",26,0x82A8C6);
            HashSet<int> distinct=new();
            for(int j=0;j<3;j++)
            {
                int i=support?j+3:j,x=283+517*j;
                R(x-249,111,498,660,0xC8D1D1);
                for(int n=1;n<9;n++)R(x-249,111+73*n,498,1,0xB6C5CB);
                R(x-249,743,498,28,0xA8BDC3);
                R(x-249,790,50,45,0xFF8743);
                T(x-235,821,(i+1).ToString("00"),22,0x0A1421);
                T(x-171,822,titles[i],29,0xF1F4F7);
                var actor=Subject(i);
                var mesh=WorldArt.Soldier(actor,sight*188+new V(0,0,38),null).ToArray();
                var across=sight.Cross(new V(0,0,1)).Unit;
                var vertical=across.Cross(sight);
                double magnification=name=="flank"&&i==2?5.85:7.32;
                V Project(V q)=>new V(-across.Dot(q),vertical.Dot(q),0)*magnification;
                var art=mesh.Select(p=>new ScreenPolygon(Array.ConvertAll(p.Points,Project),p.Color){Finish=p.Finish}).ToArray();
                double left=art.Min(p=>p.Points.Min(q=>q.X)),right=art.Max(p=>p.Points.Max(q=>q.X));
                double dx=-(left+right)*.5;
                double bottom=art.Min(p=>p.Points.Min(q=>q.Y));
                if(art.Length<160||art.SelectMany(p=>p.Points).Any(p=>!double.IsFinite(p.X+p.Y)))
                    throw new InvalidOperationException(name+" invalid mesh for "+titles[i]);
                distinct.Add(art.Length);
                report.WriteLine($"{name} {titles[i]} / {art.Length} patches");
                KitArt.Place(frame.Polygons,art,x-800+dx,-296-bottom,1);
            }
            if(distinct.Count<2)throw new InvalidOperationException("Indistinguishable suit meshes");
            Save((support?"duty-":"armor-")+name,frame);
        }
        Save("wrist",WorldArt.GripReview(report));
        Save("wrist-cutaway",WorldArt.GripReview(report,true));
        foreach(var (suffix,kit) in new[]{("rotor","cyclone"),("weld","m249"),("torch","aurora")})
        {
            var f=new Frame(new(),default,0,0);
            PortHud.Box(f.Polygons,-800,-450,1600,900,0x0C1928);
            for(int j=0;j<2;j++)
            {
                double x=(j-.5)*786;
                PortHud.Box(f.Polygons,x-383,-322,766,680,0xC2CECD);
                var actor=Subject(j+1) with{Kit=kit,Carry=0};
                V sight=new V(.88,.54,.24).Unit;
                V right=new V(0,0,1).Cross(sight).Unit;
                V up=sight.Cross(right);
                V centre=new(j==1?21:8,20,j==1?38:40);
                double magnification=12.9;
                V Project(V q)=>new V((q-centre).Dot(right)*magnification,(q-centre).Dot(up)*magnification,0);
                int count=0;
                foreach(var part in WorldArt.Soldier(actor,centre+sight*158,null))
                {
                    var row=Array.ConvertAll(part.Points,Project);
                    row=WorldArt.Clip(row,q=>q.X+383);row=WorldArt.Clip(row,q=>383-q.X);
                    row=WorldArt.Clip(row,q=>q.Y+322);row=WorldArt.Clip(row,q=>358-q.Y);
                    if(row.Length>=3)
                    {
                        count++;
                        f.Polygons.Add(new(Array.ConvertAll(row,q=>q+new V(x,0,0)),part.Color){Finish=part.Finish});
                    }
                }
                if(count<100)throw new InvalidOperationException("Incomplete weapon pose "+kit);
                report.WriteLine($"Hold {kit} / {j} / {count}");
                f.Labels.Add(new(new V(x-366,-386,90),j==0?"ШТУРМОВИК   /   ДВЕ РУКИ":"ЭКЗОСКЕЛЕТ   /   ОДНА РУКА",25,0xFFF8DE));
            }
            f.Labels.Add(new(new V(-761,390,90),"ДОМИНИОН",27,0xFFA060));
            f.Labels.Add(new(new V(-515,390,90),kit=="cyclone"?"CYCLONE 120":kit=="m249"?"WELD M60":"AURORA",26,0xDCE9EE));
            Save("hold-"+suffix,f);
        }
        foreach(bool light in new[]{false,true})
        foreach(var (suffix,turn) in new[]{("front",.0),("quarter",.49),("profile",1.24)})
        {
            var f=new Frame(new(),default,0,0);
            PortHud.Box(f.Polygons,-800,-450,1600,900,0x0C1928);
            for(int i=0;i<3;i++)
            {
                double x=(i-1)*522;
                PortHud.Box(f.Polygons,x-248,-306,496,654,0xBCC9CC);
                int person=light?3+i:i;
                var actor=Subject(person);
                V sight=new V(-Math.Sin(turn),Math.Cos(turn),.09).Unit;
                V right=new V(0,0,1).Cross(sight).Unit;
                V up=sight.Cross(right);
                V centre=actor.Eye+new V(0,person==2?10:4.71,0);
                double magnification=person==2?19.23:person==1?28.2:25.87;
                V Project(V q)=>new V((q-centre).Dot(right)*magnification,(q-centre).Dot(up)*magnification,0);
                foreach(var part in WorldArt.Soldier(actor,centre+sight*158,null))
                {
                    if(part.Points.Max(p=>p.Z)<36)continue;
                    var row=Array.ConvertAll(part.Points,Project);
                    row=WorldArt.Clip(row,q=>q.X+248);row=WorldArt.Clip(row,q=>248-q.X);
                    row=WorldArt.Clip(row,q=>q.Y+306);row=WorldArt.Clip(row,q=>348-q.Y);
                    if(row.Length>=3)f.Polygons.Add(new(Array.ConvertAll(row,q=>q+new V(x,0,0)),part.Color){Finish=part.Finish});
                }
                f.Labels.Add(new(new V(x-212,-376,90),titles[person],27,0xFFF8DE));
            }
            f.Labels.Add(new(new V(-761,389,90),light?"ДОМИНИОН    /    СПЕЦИАЛИСТЫ":"ДОМИНИОН    /    ШЛЕМЫ",26,0xFFA060));
            Save("heads-"+(light?"duty-":"armor-")+suffix,f);
        }
        foreach(var map in new[]{ArenaDefinition.Glacier,ArenaDefinition.Port})
        {
            var field=Scene.Load(map);
            var team=new Combat(field,true,new CombatPreferences(9,1,4,10,Team.T,UiLanguage.Russian,false));
            team.ReviewPatrol(new Player(field),Save,Subject);
        }
        var port=Scene.Load(ArenaDefinition.Port);
        new Combat(port,true,new CombatPreferences(9,1,4,10,Team.T,UiLanguage.Russian,false)).ReviewPower(new Player(port),Save,report);
        ColorReview(folder,Save,report);
        ChassisReview(Save,report);
        ArmorReview(Save,report);
        var range=Scene.Load(ArenaDefinition.Port);
        new Combat(range,true,new CombatPreferences(9,1,4,10,Team.T,UiLanguage.Russian,false)).ReviewSiege(new Player(range),Save,report);
        new Combat(range,true,new CombatPreferences(9,1,4,10,Team.CT,UiLanguage.Russian,false)).ReviewGlide(new Player(range),Save,report);
        new Combat(port,true,new CombatPreferences(9,1,4,10,Team.CT,UiLanguage.Russian,false)).ReviewThrusters(new Player(port),Save,report);
        byte[] Pixels(string key)=>File.ReadAllBytes(Path.Combine(folder,"dominion-wall-"+key+".png"));
        if(!Pixels("on").AsSpan().SequenceEqual(Pixels("off")))
            throw new InvalidOperationException("Hidden jet leaked through the harbour wall");
        report.WriteLine("Flight / solid occluder hides rider and both exhausts");
        canvas.Resize(new Size(1280,720));
        report.WriteLine("DOMINION CHECKS PASSED");
    }
}
public sealed partial class Combat
{
    internal void ReviewPatrol(Player p,Action<string,Frame> save,Func<int,ActorView> subject)
    {
        RestartRound(p,true);Time=90;Bots.Clear();
        var site=new V(850,-256,64.03);
        p.Place(scene,site,0);lastEye=site;lastYaw=0;
        var view=Snapshot() with{Freeze=0,Hidden=true,Notice="",Menu=-1,Field=Orders.Empty};
        scene.HideInterface=true;scene.DetailedLinework=true;
        foreach(bool rear in new[]{false,true})
        {
            var camera=new CameraPose(site+new V(0,-195,-16),0,-.055);
            var actors=Enumerable.Range(0,6).Select(i=>subject(i) with{Id=i+5,Eye=site+new V((i-2.5)*55,0,0),
                Heading=(rear?0:Math.PI)-.33,Speed=112,WalkPhase=.1+.16*i}).ToArray();
            save((scene.Arena.Snow?"snow-":"port-")+(rear?"rear":"line"),scene.Render(Time,camera,view with
                {Actors=actors,PlayerEye=camera.Eye,PlayerYaw=camera.Yaw,TeamColorOutlines=true}));
        }
    }
}
