using System.Drawing.Imaging;

namespace CadDustLab;
internal sealed partial class GameWindow
{
    internal void GeneratorReview(string folder)
    {
        Directory.CreateDirectory(folder);
        using var bitmap=new Bitmap(1280,720);
        using var painter=Graphics.FromImage(bitmap);
        using var log=new StreamWriter(Path.Combine(folder,"generator-check.txt"),false){AutoFlush=true};
        foreach(var map in new[]{ArenaDefinition.Glacier,ArenaDefinition.Port})
        foreach(var team in new[]{Team.T,Team.CT})
        {
            var world=Scene.Load(map);
            var game=new Combat(world,true,new CombatPreferences(15,1,4,10,team,UiLanguage.Russian,false));
            game.ReviewGenerator(new Player(world),log,(name,frame)=>{
                canvas.Paint(painter,frame,false,null);
                bitmap.Save(Path.Combine(folder,name+".png"),ImageFormat.Png);
            });
        }
        log.WriteLine("GENERATOR CHECKS PASSED");
    }
}
public sealed partial class Combat
{
    internal void ReviewGenerator(Player player,TextWriter log,Action<string,Frame> save)
    {
        string tag="generator-"+(scene.Arena.Snow?"snow":"port")+(Side<0?"-east-":"-west-");
        void Require(bool good,string description)
        {
            if(!good)throw new InvalidOperationException(tag+description+" / "+Snapshot().Notice);
            log.WriteLine(tag+description);
        }
        RestartRound(player,true);
        Time=freezeEnds+1;autoEconomy=false;home.HQ.FieldWork=false;
        TeamCredits=5000;home.Power=200;home.HQ.Metal=500;home.Mask=(1<<Tech.Count)-1;
        int n=Side>0?0:5;int slot=Sector.GridStart+n;
        V anchor=grid[n].Point;cursor=anchor;
        lastEye=anchor+new V(-Side*142,-Side*38,0);
        foreach(var b in Bots)if(Across(b.Eye,anchor)<90)b.Eye=b.Home;
        void FrameAt(string suffix,int level,int stage=0,double turn=.19)
        {
            var look=anchor+new V(0,0,GeneratorHousing.Height(level)*.5-64);
            double far=175+(level-1)*25;
            var eye=look+new V(-Side*Math.Cos(turn)*far,-Side*Math.Sin(turn)*far,20);
            var delta=look-eye;
            var pose=new CameraPose(eye,Math.Atan2(delta.X,delta.Y),Math.Asin(delta.Unit.Z));
            var state=Snapshot() with{PlayerEye=eye,PlayerYaw=pose.Yaw,Hidden=true,Notice="",Freeze=0};
            if(stage>0)state=state with{Projects=new[]{new JobView(1,Side<0,anchor+new V(0,-Side*95,0),anchor,Purchase.Grid,n,level,stage,false,false,600,0)}};
            save(tag+suffix,scene.Render(Time,pose,state));
        }
        FrameAt("hoist",1,63);FrameAt("unveil",1,93);
        for(int level=1;level<=3;level++)
        {
            var start=TeamCredits;
            BuildGrid(true,true);
            Require(grid[n].Tier==level&&grid[n].Owner==Side&&TeamCredits==start-600,"build "+level);
            var parts=scene.Shelters.Where(w=>w.Slot==slot).ToArray();
            int h=GeneratorHousing.Height(level);
            Require(parts.Length==7&&parts.Max(w=>w.High.Z)==h&&endurance[slot]==160+80*level,"real frame and health "+level);
            var high=anchor+new V(0,0,h-64.03-6);
            Require(parts.Any(w=>w.Fraction(high-new V(85,0,0),high+new V(85,0,0),out _)<1),"shot across cap "+level);
            var clear=high+new V(0,0,9);
            Require(parts.All(w=>w.Fraction(clear-new V(85,0,0),clear+new V(85,0,0),out _)>=1),"clear above cap "+level);
            FrameAt("tier"+level,level);Time+=.82;
        }
        FrameAt("back",3,turn:3.26);
        DamageFacility(slot,-Side,1000);
        Require(!scene.Shelters.Any(w=>w.Slot==slot)&&grid[n].Tier==0,"removed on destruction");
    }
}
