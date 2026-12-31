using System.Drawing.Imaging;
namespace CadDustLab;

internal sealed partial class GameWindow
{
    internal void MagazineReview(string folder)=>ReviewAttachments(folder,"magazine-check",
        (game,player,profile,report,snap)=>game.ReviewMagazine(player,profile,report,snap));
    internal void GripReview(string folder)=>ReviewAttachments(folder,"grip-check",
        (game,player,profile,report,snap)=>game.ReviewGrip(player,profile,report,snap));

    private delegate void AttachmentScenario(Combat game,Player player,string profile,TextWriter report,Action<string,Frame> snap);
    private void ReviewAttachments(string folder,string test,AttachmentScenario scenario)
    {
        Directory.CreateDirectory(folder);
        using var sample=new Canvas();
        using var report=new StreamWriter(Path.Combine(folder,test+".txt"),false){AutoFlush=true};
        foreach(var map in new[]{ArenaDefinition.Port,ArenaDefinition.Glacier,ArenaDefinition.Foundry})
        {
            var scene=Scene.Load(map);
            foreach(var side in new[]{Team.T,Team.CT})
            {
                var lang=map.Snow?UiLanguage.English:UiLanguage.Russian;
                int width=map.Snow?1600:1280;
                using var page=new Bitmap(width,width*9/16);
                using var surface=Graphics.FromImage(page);
                sample.Resize(page.Size);
                var game=new Combat(scene,true,new CombatPreferences(9,1,4,10,side,lang,false),3493);
                string profile=Path.Combine(folder,test,Guid.NewGuid().ToString("N"));
                scenario(game,new Player(scene),profile,report,(name,frame)=>{
                    sample.Paint(surface,frame,false,null);
                    page.Save(Path.Combine(folder,name+".png"),ImageFormat.Png);
                });
            }
        }
    }
}

public sealed partial class Combat
{
    internal void ReviewMagazine(Player p,string profile,TextWriter report,Action<string,Frame> save)
    {
        string tag=(Demolition?"foundry":scene.Arena.Snow?"snow":"port")+(Side>0?"-west":"-east");
        void Require(bool ok,string part)
        {
            if(!ok)throw new InvalidOperationException(tag+" / "+part+" / "+Ammo+" / "+Reserve+" / "+Snapshot().Notice);
            report.WriteLine("OK "+tag+" / "+part);
        }
        void Snap(string name)=>save(name+"-"+tag,scene.Render(Time,RenderCamera(p),Snapshot()));
        void Click(double x,double y)
        {
            var d=new V(x,y,0)-shopPointer;
            Advance(p,new GameInput(Dx:d.X,Dy:-d.Y,Fire:true){PointerScale=1},.016);
            Advance(p,default,.016);
        }
        void ParkPointer()
        {
            var d=new V(723,-139,0)-shopPointer;
            Advance(p,new GameInput(Dx:d.X,Dy:-d.Y){PointerScale=1},.016);
        }
        void Open(){Handle('B');Handle('E');Handle('2');}
        void Load()
        {
            Reload();Time=reloadEnds+.001;ReloadTick();
        }
        UseInfantryPresets(profile);UseCareer(profile);RestartRound(p,true);
        autoEconomy=false;Time=freezeEnds+1;incomeAt=aiAt=planAt=9999;
        Equip(Kits["galil"],true);Money=0;xp=0;
        var pool=Weapon.Rule.Ammo;
        reserves[pool.Id]=70;
        int initial=Ammo+Reserve;
        double stock=ReloadTime;
        Open();Click(492,32);
        Require(workbench.Part(Weapon)==Module.Extended&&Installed==Module.None&&Ammo==35,"preview is read only");
        Handle(13);
        Require(Installed==Module.None&&Money==0&&Ammo+Reserve==initial,"reject insufficient XP or cash");
        if(Demolition)Money=3000;
        else CreditService(CareerRole.Assault,25,Weapon.Id);
        Handle(13);
        Require(Installed==Module.Extended&&MagazineCapacity==45&&Ammo==35&&Reserve==70&&
            Math.Abs(ReloadTime-stock*1.15)<1e-8,"larger magazine is not a free reload");
        Require(Demolition?Money==2350:xp==0,"price or per-model mastery");
        ParkPointer();if(!Demolition)Snap("extended");
        Handle('B');Load();
        Require(Ammo==45&&Ammo+Reserve==initial,"load extra rounds from reserve");
        Open();Handle(40);
        Require(workbench.Part(Weapon)==Module.Drum,"cycle from extended to drum");
        if(!Demolition)
        {
            Handle(13);
            Require(Installed==Module.Extended,"drum gate stays shut at 35 mastery");
            CreditService(CareerRole.Assault,25,Weapon.Id);
            CreditService(CareerRole.Assault,25,Weapon.Id);
        }
        Snap("drum");Click(530,-380);
        Require(Installed==Module.Drum&&Ammo==45&&MagazineCapacity==60&&
            Math.Abs(ReloadTime-stock*1.32)<1e-8,"drum replaces extended");
        int paid=Money;
        Require(!Demolition||paid==1100,"charge only once");
        Handle('B');Load();
        Require(Ammo==60&&Reserve==45&&Ammo+Reserve==initial,"drum reload uses shared stock");
        if(!Demolition)
        {
            Snap("mag-field");
            var recipe=IssuedPreset();
            Require(recipe!=null&&StoreInfantry(1,recipe)&&InfantryPreset.Read(profile,Side<0,1)?.Same(recipe)==true&&
                InfantryPreset.Read(profile,Side>0,1)==null,"faction preset round trip");
            var fit=new Fitting("galil",Module.Drum,0);
            Require(fit.RequiredXP(null)==100&&fit.RequiredXP(CareerBook)==0,"preset checks the same mastery");
            IssueSingle(fit with{Parts=Module.None});
            Require(Ammo==35&&Reserve==70,"saved preset returns surplus");
            IssueSingle(fit);
            Require(Ammo==35&&Reserve==70,"restoring a preset never duplicates ammunition");
            Load();
        }
        Open();Handle(40);Handle(13);
        Require(Installed==Module.None&&Ammo==35&&Reserve==70,"return surplus on removal");
        Handle(40);Handle(13);
        Require(Installed==Module.Tempo&&MagazineCapacity==35&&Math.Abs(ReloadTime-stock*.74)<1e-8,"fast magazine keeps stock capacity");
        int cost=Money;
        Handle(40);Handle(40);Handle(13);
        Require(Installed==Module.Drum&&cost==Money&&Ammo+Reserve==initial,"paid module can be refitted");
        Handle('B');reserves[pool.Id]=3;
        Load();
        Require(Ammo==38&&Reserve==0,"last three rounds");
        magazines[Weapon.Id]=9;reserves[pool.Id]=20;
        Reload();
        Require(reloadEnds>Time,"reload started");
        Open();Handle(40);Handle(13);Handle('B');
        Time+=10;ReloadTick();
        Require(Ammo==9&&Reserve==20&&reloadEnds==0,"changing feed cancels old reload");
        var recipient=new Bot();
        TakeDroppedAmmo(recipient,new DropView(1,"galil",default,0,60,35,0));
        Require(recipient.Magazine==35&&recipient.ReserveAmmo==60,"stock pickup");
        reserves[pool.Id]=pool.Limit;Repack(Weapon,60);
        Require(Ammo==35&&Reserve==pool.Limit,"cap surplus on removal");
        if(!Demolition)
        {
            IssueSingle(new Fitting("galil",Module.Drum,0));stockedAt=0;Supply();
            Require(Ammo==60&&Reserve==pool.Limit,"depot refills fitted drum");
        }
        Require(!new Fitting("galil",Module.Tempo|Module.Drum,0).Allowed(false)&&
            !new Fitting("galil",Module.Extended|Module.Drum,0).Allowed(false),"reject conflicting saved feeds");
        Require(!new Fitting("salvo",Module.Drum,0).Allowed(false)&&!new Fitting("vesper",Module.Drum,0).Allowed(false)&&
            !new Fitting("glock",Module.Drum,0).Allowed(true),"respect fixed and narrow mounts");
        foreach(var gun in Catalog)
        foreach(var variant in Mounts.Options(gun,Socket.Feed))
        {
            if(!Demolition&&!scene.Arena.Snow&&variant is Module.Drum or Module.Extended)
                Require(Workbench.AttachmentFramed(gun,Side<0,variant),"full preview "+gun.Id+" "+variant);
            var fit=new Fitting(gun.Id,variant,0);
            if(gun.Category>0)Require(fit.Allowed(gun.Category==1)&&Mounts.Capacity(gun,variant)>=gun.Magazine&&
                Mounts.Reload(variant)>0,"legal feed "+gun.Id+" "+variant);
        }
    }
}

internal static partial class Workbench
{
    internal static bool AttachmentFramed(WeaponSpec gun,bool east,Module part)
    {
        var camera=new Camera(gun,east,new BenchView(Mounts.Slot(part),0,.32,.16,1,false));
        var points=WorldArt.DisplayWeapon(gun,camera.Eye,0,east,0,part).SelectMany(q=>q.Points).Select(camera.Project).ToArray();
        return points.Length>0&&points.All(p=>InModel(p));
    }
}
