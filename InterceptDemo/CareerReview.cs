using System.Drawing.Imaging;
namespace CadDustLab;

internal sealed partial class GameWindow
{
    internal void CareerReview(string folder,bool profileOnly=false)
    {
        Directory.CreateDirectory(folder);
        using var sample=new Canvas();
        using var moves=new StreamWriter(Path.Combine(folder,"profile-check.txt"),false){AutoFlush=true};
        using var report=profileOnly?null:new StreamWriter(Path.Combine(folder,"career-check.txt"),false){AutoFlush=true};
        foreach(var map in new[]{ArenaDefinition.Port,ArenaDefinition.Glacier})
        foreach(var side in new[]{Team.T,Team.CT})
        {
            var language=map.Snow?UiLanguage.English:UiLanguage.Russian;
            int width=map.Snow?1920:1280;
            using var bitmap=new Bitmap(width,width*9/16);
            using var graphics=Graphics.FromImage(bitmap);
            sample.Resize(bitmap.Size);
            var scene=Scene.Load(map);
            var game=new Combat(scene,true,new CombatPreferences(9,1,4,10,side,language,false),3493);
            var profile=Path.Combine(folder,"career-check",Guid.NewGuid().ToString("N"));
            void Save(string name,Frame frame)
            {
                sample.Paint(graphics,frame,false,null);
                bitmap.Save(Path.Combine(folder,name+".png"),ImageFormat.Png);
            }
            Combat.CheckTransfer(scene,side,language,Path.Combine(profile,"transfer"),moves,Save);
            if(report==null)continue;
            game.ReviewCareer(new Player(scene),profile,report,Save);
            var practice=new Combat(scene,true,new CombatPreferences(9,1,4,10,side,language,false),3493);
            practice.ReviewSpecialties(new Player(scene),Path.Combine(profile,"field"),report,Save);
        }
    }
}

public sealed partial class Combat
{
    internal void ReviewCareer(Player pilot,string folder,TextWriter report,Action<string,Frame> save)
    {
        string tag=(scene.Arena.Snow?"snow":"port")+(Side>0?"-west-":"-east-")+(Language==UiLanguage.Russian?"ru":"en");
        void Require(bool ok,string part)
        {
            if(!ok)throw new InvalidOperationException(tag+" / "+part+" / "+Snapshot().Notice);
            report.WriteLine("OK "+tag+" / "+part);
        }
        void Click(double x,double y)
        {
            var d=new V(x,y,0)-shopPointer;
            Advance(pilot,new GameInput(Dx:d.X,Dy:-d.Y,Fire:true){PointerScale=1},.016);
            Advance(pilot,default,.016);
        }
        void Snap(string name)=>save(name+"-"+tag,scene.Render(Time,RenderCamera(pilot),Snapshot()));
        UseCareer(folder);RestartRound(pilot,true);
        autoEconomy=false;Time=freezeEnds+1;incomeAt=aiAt=planAt=9999;
        var state=CareerBook!;
        Train(210);
        Require(!state.Failed&&state.Score.Total==0&&RoleRate(CareerRole.Assault)==1,"no passive progression");
        var enemy=Bots.First(x=>x.Enemy);
        Damage(enemy,10000,true,enemy.Eye,fired:Kits["galil"]);
        Damage(enemy,10000,true,enemy.Eye,fired:Kits["galil"]);
        Require(state.Score.Total==25&&state.Mastery("galil")==35,"one credit for confirmed kill");
        var other=Bots.First(x=>x.Enemy&&x.Alive);
        Damage(other,10000,true,other.Eye,item:"PULSE");
        Require(state.Score.Total==50&&state.Mastery("galil")==35,"no gun mastery for grenades");
        Require(new Fitting("galil",Module.Scope2,0).RequiredXP(state)==0&&
            new Fitting("galil",Module.Scope3,0).RequiredXP(state)==70&&
            new Fitting("ak47",Module.Scope2,0).RequiredXP(state)==35,"attachment gate per model");
        CreditService(CareerRole.Medic,50);
        Require(state.Score.WeaponNeed("deagle")==0&&state.Score.WeaponNeed("scout")==60,"100 career XP");
        CreditService(CareerRole.Assault,200);
        Require(state.Score.WeaponNeed("scout")==0&&state.Score.WeaponNeed("awp")==100,"300 career XP with late gate intact");
        CreditService(CareerRole.Medic,50);CreditService(CareerRole.Engineer,35);CreditService(CareerRole.Pilot,175);
        Equip(Kits["galil"],false);
        Handle('B');Handle('9');
        Require(careerOpen&&suitOpen,"direct perks from armory");CloseMenu();
        Handle('I');Handle('7');
        Require(packTool==1&&inventoryOpen&&MapOpen,"medic draft for perk selection");
        Snap("pack-perks");Handle('P');
        Require(careerOpen&&suitOpen&&!MapOpen&&inventoryOpen,"perks suspend the draft");
        Handle(27);Require(MapOpen&&!careerOpen&&inventoryOpen&&packTool==1&&Menu<0,"return to unchanged draft");
        CloseMenu();
        var original=ReloadTime;
        Handle('B');Handle('8');Handle('9');
        Require(careerOpen&&state.Active==CareerRole.None,"inspect roles");
        Click(-256,118);
        Require(focusRole==CareerRole.Medic&&state.Active==CareerRole.None,"preview without equipping");
        Click(535,-381);
        Require(state.Active==CareerRole.Medic&&RoleRate(CareerRole.Medic)==1.05&&original==ReloadTime,"click to select medic");
        Handle('1');Handle(13);
        Require(state.Active==CareerRole.Assault&&RoleRate(CareerRole.Medic)==1&&Math.Abs(original-ReloadTime*1.1)<1e-8,"one active speed bonus");
        Snap("career");
        Click(-620,-74);
        Require(focusRole==CareerRole.Assault&&focusAlternative&&!state.Alternative,"preview alternate by mouse");
        Click(535,-381);
        Require(state.Active==CareerRole.Assault&&state.Alternative&&RoleRate(CareerRole.Assault,true)==1.1&&
            Snapshot().Career.Rate(CareerRole.Assault)==1&&original==ReloadTime,"alternate replaces primary immediately");
        var diskChoice=new ServiceBook(folder);
        Require(diskChoice.Active==CareerRole.Assault&&diskChoice.Alternative,"choice persisted on same role");
        Handle(27);Handle('9');
        Require(focusAlternative&&focusRole==CareerRole.Assault,"open current skill");
        Handle(39);Handle(39);
        Require(focusAlternative&&focusRole==CareerRole.Engineer&&state.Active==CareerRole.Assault,"arrow role preview");
        Snap("choice");
        Handle(13);
        Require(state.Active==CareerRole.Engineer&&state.Alternative&&RoleRate(CareerRole.Engineer,true)==1&&
            RoleRate(CareerRole.Engineer)==1,"no early bonus");
        Handle('1');Handle(40);Handle(38);Handle(13);
        Require(!state.Alternative&&RoleRate(CareerRole.Assault)==1.1,"keyboard up and down");
        Handle(27);Require(!careerOpen&&suitOpen,"escape to armour");
        Handle('B');xp=0;
        Handle('B');Handle('E');Handle(40);Handle(40);
        Require(modulesOpen&&workbench.Part(Weapon)==Module.Scope2&&xp==0,"bench preview with zero match XP");
        Snap("mastery");
        Handle(13);
        Require((Installed&Module.Scope2)!=0&&xp==0,"fit mastered scope with zero match XP");
        Handle('B');
        FinishRound(pilot,scene.Arena.Snow?-Side:Side);
        var career=Snapshot().Career;
        CreditService(CareerRole.Medic,50);
        Require(career.BestModel=="galil"&&career.BestGain==35&&state.Score.Total==560,"results freeze and firearm summary");
        var results=scene.Render(Time,RenderCamera(pilot),Snapshot());
        Require(results.Labels.Any(t=>t.Text==Language.Pick("Итоги боя","After action"))&&
            results.Labels.Any(t=>t.Text.StartsWith(scene.Arena.Snow?"DEFEAT":"ПОБЕДА"))&&
            !results.Labels.Any(t=>t.Text.StartsWith(Language.Pick("ВЫБЫЛ ","OUT "))),"results replace combat markers");
        save("service-"+tag,results);
        var parallel=new ServiceBook(folder);
        parallel.Grant(CareerRole.Pilot,35);
        state.Grant(CareerRole.Engineer,40);
        var persisted=new ServiceBook(folder);
        Require(!persisted.Failed&&persisted.Score.Pilot==210&&persisted.Score.Engineer==75&&
            persisted.Mastery("galil")==35&&persisted.Active==CareerRole.Assault,"merge across two sessions");
        RestartRound(pilot,true);
        Require(state.Score==persisted.Score&&Snapshot().Career.Gained.Total==0&&Snapshot().Career.GunGain==0,"new match resets only delta");
        Time=freezeEnds+1;
        CreditService(CareerRole.Assault,40);
        var side=Side;ChangeTeam(Side<0?Team.T:Team.CT,pilot);
        Require(side!=Side&&Snapshot().Career.Gained.Assault==40&&state.Score.Total==persisted.Score.Total+40,"side switch keeps progress");
        var rival=Bots.First(x=>!x.Enemy&&x.Alive);
        Damage(rival,10000,true,rival.Eye,fired:Kits["galil"]);
        Require(state.Mastery("galil")==35&&Snapshot().Career.Gained.Assault==40,"no friendly fire credit");
        var solo=new Combat(scene,false);solo.UseCareer(folder);
        Require(!solo.Snapshot().Career.Enabled&&solo.RoleRate(CareerRole.Assault)==1,"no training mode advantage");
        var future=Path.Combine(folder,"future");Directory.CreateDirectory(future);
        var profile=Path.Combine(future,"career-v1.json");
        File.WriteAllText(profile,"{\"Version\":2}");
        var invalid=new ServiceBook(future);invalid.Grant(CareerRole.Engineer,35);
        Require(invalid.Failed&&File.ReadAllText(profile)=="{\"Version\":2}","preserve unknown format");
        var prev=Path.Combine(folder,"previous");Directory.CreateDirectory(prev);
        File.WriteAllText(Path.Combine(prev,"career-v1.json"),
            "{\"Version\":1,\"Active\":3,\"Score\":{\"Engineer\":500},\"Weapons\":{\"galil\":105}}");
        var legacy=new ServiceBook(prev);
        Require(!legacy.Failed&&legacy.Active==CareerRole.Engineer&&!legacy.Alternative&&legacy.Score.Engineer==500&&
            legacy.Mastery("galil")==105,"legacy skill and mastery");
        var second=new ServiceBook(prev);
        using(var lease=new FileStream(Path.Combine(prev,"career-v1.json.lock"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None))
        {
            legacy.Select(CareerRole.Engineer,true);
            Require(legacy.Failed&&legacy.Alternative,"pending skill while locked");
        }
        second.Grant(CareerRole.Medic,50);
        legacy.Grant(CareerRole.Assault,25);second.Grant(CareerRole.Engineer,15);
        var merged=new ServiceBook(prev);
        Require(!merged.Failed&&merged.Score.Total==590&&merged.Alternative&&merged.Active==CareerRole.Engineer&&
            merged.Mastery("galil")==105,"concurrent skill and career credit preserved");
    }
}
