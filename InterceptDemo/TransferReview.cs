using System.Text.Json;

namespace CadDustLab;

public sealed partial class Combat
{
    internal static void CheckTransfer(Scene scene,Team team,UiLanguage language,string root,TextWriter report,Action<string,Frame> save)
    {
        bool east=team==Team.CT;
        string tag=(scene.Arena.Snow?"snow-":"port-")+(east?"east":"west");
        void Check(bool ok,string part)
        {
            if(!ok)throw new InvalidOperationException(tag+" / profile "+part);
            report.WriteLine(tag+" / "+part);
        }
        Combat game=null!;
        Player p=null!;
        string folder="",armory="",garage="",inbox="";
        void Paths(string pc)
        {
            folder=Path.Combine(root,pc);
            armory=Path.Combine(folder,"Armory");
            garage=Path.Combine(folder,"Garage");
            inbox=Path.Combine(folder,"Profiles");
            Directory.CreateDirectory(inbox);
        }
        void Step(GameInput input)=>game.Advance(p,input,.025);
        void Keys(params int[] keys)
        {
            var pending=new KeyActions();
            foreach(int k in keys)
                if(k is KeyActions.PreviousWeapon or KeyActions.NextWeapon)
                    pending.Wheel(k==KeyActions.PreviousWeapon?120:-120);
                else pending.Press(k,false);
            var events=pending.Drain();
            if(!keys.SequenceEqual(events))throw new InvalidOperationException("Lost transfer action");
            Step(new(Actions:events));
        }
        void Point(double x,double y,bool fire=false)=>Step(new(Dx:x-game.shopPointer.X,Dy:game.shopPointer.Y-y,Fire:fire){PointerScale=1});
        void Click(double x,double y){Point(x,y,true);Keys();}
        void Shot(string name)
        {
            Point(0,-430);
            var view=scene.Render(game.Time,game.RenderCamera(p),game.Snapshot());
            Check(view.Labels.All(l=>l.Position.X>=-800&&l.Position.X+l.Height*l.Text.Length*.61<800),"bounded "+name);
            save("profile-"+tag+"-"+name,view);
        }
        TransferView View()=>game.Snapshot().Transfer??throw new InvalidOperationException(tag+" profile panel closed, menu "+game.Menu);
        void Start()
        {
            p=new Player(scene);
            game=new Combat(scene,true,new CombatPreferences(9,1,4,10,team,language,false),3493);
            game.UseInfantryPresets(armory);game.UseGaragePresets(garage);game.UseCareer(armory);
            game.transferFolder=inbox;
            game.RestartRound(p);
            game.Time=game.freezeEnds+1;game.autoEconomy=false;game.incomeAt=game.aiAt=game.planAt=game.Time+1000;
            game.home.HQ.ReplaceLosses=false;game.Bots.Clear();game.TeamCredits=2400;
        }
        string[] Data()=>new[]{armory,garage}.Where(Directory.Exists).SelectMany(d=>Directory.GetFiles(d,"*.json"))
            .OrderBy(f=>f).Select(f=>f+File.GetLastWriteTimeUtc(f).Ticks+File.ReadAllText(f)).ToArray();
        void Store<T>(string file,T record)
        {
            if(!LocalSettings.WriteJson(file,record))throw new IOException("Cannot create profile fixture");
        }
        var none=new Fitting("",0,0);
        InfantryPreset Infantry(bool side,bool older=false)=>new(1,side,2,0,2,0,new Fitting[]{
            older?new("aug",0,3):new("galil",Module.Focus|Module.Drum,1),none,none,new("usp",Module.Tempo,0)});
        VehiclePreset Vehicle(bool side,int unit,bool older=false)=>new(1,unit,side,
            Array.ConvertAll(Rig.Sockets(unit,side),s=>!older&&Rig.Count(s)>1?1:0));
        Paths("source");
        var first=new ServiceFile(1,CareerRole.Medic,new(435,120,280,540),new(){{"galil",400},{"ak47",250}}){Alternative=true};
        Store(Path.Combine(armory,"career-v1.json"),first);
        foreach(bool side in new[]{false,true})
        {
            for(int page=0;page<=2;page++)
            {
                var kit=side&&page==2?new InfantryPreset(1,true,3,1,0,4,new[]{none,none,none,none}):Infantry(side);
                Store(InfantryPreset.FileName(armory,side,page),kit);
            }
            for(int unit=1;unit<=4;unit++)Store(VehiclePreset.FileName(garage,unit,side),Vehicle(side,unit));
        }
        const string privateValue="LocalOnly-xx";
        File.WriteAllText(Path.Combine(armory,"notes.json"),privateValue);
        File.WriteAllText(Path.Combine(folder,"license.txt"),privateValue);
        File.WriteAllText(Path.Combine(garage,"unknown.json"),privateValue);
        Start();Keys('B','8','9');Shot("entry");
        var before=Data();
        Click(-75,370);
        Check(View().CanSave&&!View().CanImport&&View().Names.Length==0,"empty folder");
        Shot("export");
        Click(-270,-378);
        Check(View() is {Note:TransferNote.Saved,CanImport:false}&&before.SequenceEqual(Data()),"export only");
        var source=Path.Combine(inbox,View().Selected!);
        string raw=File.ReadAllText(source);
        var file=JsonSerializer.Deserialize<PortableProfile>(raw)!;
        Check(file.Valid()&&file.Loadouts.Length==6&&file.Vehicles.Length==8&&file.Career.Alternative&&
              !raw.Contains(privateValue)&&!raw.Contains(root)&&!raw.Contains("license"),"whitelist all 15 records");
        Keys('X');Check(View().Names.Length==2&&File.ReadAllText(source)==raw,"unique second export");
        Paths("target");
        var previous=new ServiceFile(1,CareerRole.Engineer,new(90,205,520,50),new(){{"galil",260},{"aug",50}});
        string localCareer=Path.Combine(armory,"career-v1.json");
        string localKit=InfantryPreset.FileName(armory,east,1);
        string localVehicle=VehiclePreset.FileName(garage,1,east);
        Store(localCareer,previous);
        Store(localKit,Infantry(east,true));
        Store(localVehicle,Vehicle(east,1,true));
        var preserved=new[]{localKit,localVehicle}.Select(File.ReadAllText).ToArray();
        const string title="Intercept-20270101-120000-abc123.json";
        string destination=Path.Combine(inbox,title);
        Start();Keys('B','8','9','P');
        File.Copy(source,destination);
        before=Data();
        Click(643,376);
        var quote=View().Preview!;
        Check(quote.Conflicts==2&&quote.Outfits.Length==5&&quote.Vehicles.Length==7&&quote.CareerChanged,"merge preview");
        Check(quote.Career.Score==new ServiceXP(435,205,520,540)&&quote.Career.Active==CareerRole.Engineer&&
            !quote.Career.Alternative&&quote.Career.Weapons["galil"]==400&&quote.Career.Weapons["ak47"]==250&&
            quote.Career.Weapons["aug"]==50,"higher value per weapon and role, keep chosen skill");
        Shot("preview");
        Click(-2,267);
        Check(View().Page==1&&View().Pages==2&&View().Details.Count(row=>row.Conflict)==2,"details identify local conflicts");
        Shot("loadouts");
        Click(689,-152);
        Check(View().Page==2&&View().Details.Any(row=>row.Title.Contains("EMBER 30")&&row.Added),"per-weapon details");
        Shot("weapons");
        Keys(39);Check(View().Page==0,"arrow returns to totals");
        Keys(13,'I','Y');
        Check(View().Page==1&&!View().Confirm&&before.SequenceEqual(Data()),"inspection cancels confirmation");
        Keys(37);
        var belt=game.BeltView();
        int cash=game.TeamCredits,xp=game.xp;
        Keys('Y');Check(before.SequenceEqual(Data()),"unconfirmed Y ignored");
        Keys(13,13,'X');Check(View().Confirm&&View().Names.Length==1,"repeated enter does not commit");
        Shot("confirm");Keys(27);
        Check(!View().Confirm&&before.SequenceEqual(Data()),"cancel preserves timestamps");
        Keys(13);
        Store(destination,file with{Career=first with{Active=CareerRole.Pilot}});
        Keys('Y');Check(View().Note==TransferNote.Stale&&before.SequenceEqual(Data()),"replaced input requires new preview");
        File.WriteAllText(destination,raw);
        Keys('R',13);
        Store(localCareer,previous with{Score=new(90,210,520,50)});
        Keys('Y');Check(View().Note==TransferNote.Stale&&View().Preview!.Career.Score.Medic==210&&Data().Length==3,"concurrent gain survives");
        Keys(13);
        using(var lease=new FileStream(localCareer+".lock",FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None))
        {
            Keys('Y');
            Check(View().Note==TransferNote.ImportError&&Data().Length==3,"second session owns profile");
        }
        Keys('R');Click(480,-376);Click(480,-376);
        Check(View() is {CanImport:false,Note:TransferNote.Imported}&&Data().Length==15,"confirmed import");
        Shot("done");
        Check(game.CareerBook!.Score==new ServiceXP(435,210,520,540)&&game.CareerBook.Active==CareerRole.Engineer&&
              game.CareerBook.Mastery("galil")==400&&game.CareerBook.Mastery("aug")==50,"merged data live");
        Check(game.TeamCredits==cash&&game.xp==xp&&game.BeltView()==belt&&game.home.Mask==0,"no grant of purchases, match XP or research");
        Check(new[]{localKit,localVehicle}.Select(File.ReadAllText).SequenceEqual(preserved),"existing selections byte identical");
        before=Data();Keys(13,'Y','R',13,'Y');
        Check(before.SequenceEqual(Data()),"idempotent import");
        Keys(27);
        Check(game.Snapshot() is {Transfer:null,Career.Open:true},"escape returns to career");
        Keys('P','B');Check(!game.MenuOpen&&game.transfer==null,"close to game");
        Start();
        Check(game.CareerBook!.Score.Pilot==540&&game.infantryPages[game.FactionPage,2]!=null&&
              game.home.HQ.Equipment[4].Customized,"restart recalls profile kits and garage");
        Paths("fresh");
        destination=Path.Combine(inbox,title);
        File.Copy(source,destination);
        Start();Keys('B','8','9','P');
        Check(View().CanImport&&View().Preview!.Conflicts==0,"fresh computer preview");
        before=Data();
        void Invalid(string json,string note)
        {
            File.WriteAllText(destination,json);Keys('R',13,'Y');
            Check(View().Note==TransferNote.Invalid&&!View().CanImport&&before.SequenceEqual(Data()),note);
        }
        Invalid("{","broken json");
        Invalid(new string(' ',132000),"oversized input");
        Invalid(JsonSerializer.Serialize(file with{Version=2}),"future version");
        Invalid(JsonSerializer.Serialize(file with{Game="Other"}),"wrong type");
        Invalid(JsonSerializer.Serialize(file with{Vehicles=new[]{new VehiclePreset(1,21,true,Array.Empty<int>())}}),"invalid chassis");
        Invalid(JsonSerializer.Serialize(file with{Loadouts=new[]{file.Loadouts[0],file.Loadouts[0]}}),"duplicate slot");
        Invalid(JsonSerializer.Serialize(file with{Loadouts=new[]{new PortableLoadout(4,Infantry(east))}}),"invalid slot");
        Invalid(JsonSerializer.Serialize(file with{Career=first with{Score=new(0,0,-1,0)}}),"invalid score");
        Invalid(JsonSerializer.Serialize(file with{Career=first with{Weapons=new(){{"other",50}}}}),"unknown mastery");
        Shot("broken");
        File.WriteAllText(destination,raw);
        var blocked=VehiclePreset.FileName(garage,4,true);
        Directory.CreateDirectory(blocked);
        Keys('R',13,'Y');
        Check(View().Note==TransferNote.ImportError&&before.SequenceEqual(Data())&&
              !Directory.EnumerateFiles(folder,"*.tmp",SearchOption.AllDirectories).Any(),"failed batch leaves no new files");
        Directory.Delete(blocked);
        Keys('R',13,'Y');
        Check(View().Note==TransferNote.Imported&&game.CareerBook!.Active==CareerRole.Medic&&game.CareerBook.Alternative&&
              game.CareerBook.Score==first.Score,"new installation adopts the selected skill");
        for(int i=1;i<=5;i++)
        {
            string target=Path.Combine(inbox,"Intercept-2027010"+i+"-110000-a1b2c3.json");
            File.Copy(source,target);File.SetLastWriteTimeUtc(target,new DateTime(2026,12,i,6,0,0,DateTimeKind.Utc));
        }
        File.SetLastWriteTimeUtc(destination,new DateTime(2027,1,1,6,0,0,DateTimeKind.Utc));
        Keys('R',KeyActions.PreviousWeapon);
        Check(View().Names.Length==6&&View().Index==5&&View().First==2,"scroll to last file");
        Click(-517,182);Check(View().Index==2,"select file in shifted list");
        Keys('4',KeyActions.NextWeapon);Check(View().Index==5,"last row and wheel");
        Keys(40);Check(View().Index==0,"wrap to first");
        var room=Directory.CreateDirectory(Path.Combine(root,"room"));
        game.Attach(FolderMatch.Create(room.FullName,scene.Arena.Snow,4));
        try
        {
            Check(game.CareerBook==null&&!game.CanTransfer&&game.transfer==null&&!game.MenuOpen&&
                  game.Snapshot().Transfer==null,"host cannot carry an open profile into multiplayer");
        }
        finally{game.Disconnect();}
        Keys('B','8','9','P');
        File.WriteAllText(Path.Combine(armory,"career-v1.json"),"{\"Version\":99}");
        before=Data();Keys('R',13,'Y','X');
        Check(View().Note==TransferNote.LocalError&&before.SequenceEqual(Data()),"never overwrite a future local profile");
    }
}
