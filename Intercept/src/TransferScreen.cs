namespace CadDustLab;

internal static partial class Workbench
{
    internal static int TransferAt(V p,TransferView page)
    {
        if(In(p,480,348,270,66))return 'R';
        for(int i=0;i<4;i++)
            if(page.First+i<page.Names.Length&&In(p,-734,159-i*71,552,65))return '1'+i;
        if(page.Names.Length>4)
        {
            if(In(p,-734,-119,268,50))return 38;
            if(In(p,-454,-119,272,50))return 40;
        }
        if(page.Pages>0&&In(p,-133,249,305,51))return 'I';
        if(page.Pages>0&&In(p,-128,-179,72,48))return 37;
        if(page.Pages>0&&In(p,653,-179,72,48))return 39;
        if(In(p,-750,-414,279,70))return 27;
        if(page.CanSave&&!page.Confirm&&In(p,-455,-414,565,70))return 'X';
        if(page.CanImport&&In(p,126,-414,624,70))return page.Confirm?'Y':13;
        return 0;
    }

    internal static void DrawTransfer(List<ScreenPolygon> list,List<ScreenLabel> labels,CombatSnapshot game,TransferView page)
    {
        var s=new Surface(list,labels);
        string L(string a,string b)=>game.Language.Pick(a,b);
        int hit=TransferAt(game.ShopPointer,page);
        s.Box(-800,-450,1600,900,Bg);
        s.Box(-750,357,7,52,Mint);s.Box(-737,357,5,52,Hot);
        s.T(-706,363,L("ПЕРЕНОС ПРОФИЛЯ","MOVE PROFILE"),35);
        s.T(-156,391,L("ПАПКА НА ЭТОМ ПК","LOCAL FOLDER"),15,Muted);
        string folder=OperatingSystem.IsWindows()?@"%USERPROFILE%\Intercept\Profiles":"~/Intercept/Profiles";
        s.T(-156,354,folder,20,Mint);
        s.Box(480,348,270,66,hit=='R'?0x275069:0x183448);
        s.T(503,372,"R",18,Mint);s.T(557,372,L("Обновить","Refresh"),19);
        s.Box(-750,-229,584,548,Panel);
        s.T(-727,268,L("ФАЙЛЫ ПРОФИЛЯ","PROFILE FILES"),19);
        if(page.Names.Length==0)
        {
            s.T(-727,184,L("Файлов пока нет","No profile files here"),21,Muted);
            s.T(-727,118,L("1   Создайте копию клавишей X.","1   Press X to create a copy."),17);
            s.T(-727,63,L("2   Перенесите её в ту же папку","2   Copy it to the same folder"),17);
            s.T(-685,34,L("на другом компьютере.","on your other computer."),17);
            s.T(-727,-19,L("3   Там нажмите R и сверьте данные.","3   Press R there to check the data."),17);
        }
        else
        {
            s.T(-333,269,(page.Index+1)+"  /  "+page.Names.Length,17,Muted);
            for(int i=0;i<4&&page.First+i<page.Names.Length;i++)
            {
                int j=page.First+i,y=159-i*71;
                string file=page.Names[j];
                if(file.Length>46)file=file[..30]+"..."+file[^12..];
                bool chosen=j==page.Index;
                s.Box(-734,y,552,65,chosen?0x20444D:hit=='1'+i?0x193E52:0x0B1926);
                if(chosen)s.Box(-734,y,5,65,Mint);
                s.T(-711,y+24,(i+1).ToString(),16,chosen?Mint:Muted);
                s.T(-672,y+24,file,16,chosen?Mint:Ink);
            }
            if(page.Names.Length>4)
            {
                s.Box(-734,-119,268,50,hit==38?0x23505A:Line);
                s.Box(-454,-119,272,50,hit==40?0x23505A:Line);
                s.T(-710,-103,L("↑   Предыдущий","↑   Previous"),17);
                s.T(-431,-103,L("↓   Следующий","↓   Next"),17);
            }
        }
        s.Box(-732,-140,546,1,Line);
        s.T(-727,-173,L("Скопируйте файл в эту же папку на втором ПК.","Copy the file to the same folder on the other PC."),16,Muted);
        s.T(-727,-209,L("Лицензия и матчи в файл не входят.","Excludes licence and match records."),16,Muted);

        s.Box(-150,-229,900,548,Panel);
        if(page.Pages==0)s.T(-125,268,L("СОСТАВ ПРОФИЛЯ","PROFILE CONTENTS"),19);
        else
        {
            s.Box(-133,249,305,51,hit=='I'?0x275069:0x183448);
            s.T(-112,267,"I",17,Mint);
            s.T(-71,267,page.Page==0?L("Подробнее","Details"):L("К сводке","Summary"),17);
        }
        s.T(215,269,L("ЭТОТ ПК","THIS PC"),16,Muted);
        s.T(399,269,L("ИЗ ФАЙЛА","FROM FILE"),16,Muted);
        s.T(589,269,L("ИТОГ","RESULT"),16,Mint);
        var plan=page.Preview;
        var source=plan?.Incoming;
        var local=page.Local;
        void Value(int y,string title,int? current,int? incoming,int? after,string unit="",int art=-1)
        {
            string Format(int? n)=>n==null?"—":n.Value.ToString()+unit;
            s.Box(-127,y+35,851,1,Line);
            if(art>=0)CommandScreen.StudyBadge(list,art,new(-108,y+12,0),Muted,Ink);
            s.T(-74,y,title,18);
            s.T(215,y,Format(current),17,Muted);
            s.T(399,y,Format(incoming),17,incoming==null?Muted:Ink);
            if(after>current)s.Box(572,y+3,4,12,Mint);
            s.T(589,y,Format(after),18,after>current?Mint:after==null?Muted:Ink);
        }
        if(page.Page>0)
        {
            for(int i=0;i<8;i++)
            {
                int j=(page.Page-1)*8+i;
                if(j>=page.Details.Length)break;
                var row=page.Details[j];
                int y=201-i*43;
                s.Box(-127,y+31,851,1,Line);
                s.T(-124,y,row.Title,16);
                s.T(215,y,row.Current,16,Muted);
                s.T(399,y,row.Incoming,16,row.Conflict?Gold:Ink);
                if(row.Conflict||row.Added)s.Box(572,y+3,4,12,row.Conflict?Gold:Mint);
                s.T(589,y,row.Result,16,row.Conflict?Gold:row.Added?Mint:Ink);
            }
        }
        else
        {
            string[] names={L("Штурмовик","Assault"),L("Медик","Medic"),L("Инженер","Engineer"),L("Пилот","Pilot")};
            int[] art={4,15,16,8};
            for(int i=0;i<4;i++)
            {
                var role=(CareerRole)(i+1);
                Value(201-i*43,names[i],local?.Career.Score.Get(role),source?.Career.Score.Get(role),
                    plan?.Career.Score.Get(role)??local?.Career.Score.Get(role)," XP",art[i]);
            }
            Value(29,L("Мастерство оружия","Weapon mastery"),local?.Career.Weapons.Values.Sum(),
                source?.Career.Weapons.Values.Sum(),(plan?.Career??local?.Career)?.Weapons.Values.Sum()," XP",11);
            Value(-14,L("Комплекты","Loadouts"),local?.Loadouts.Length,source?.Loadouts.Length,
                local?.Loadouts.Length+(plan?.Outfits.Length??0),"",3);
            Value(-57,L("Схемы техники","Vehicle builds"),local?.Vehicles.Length,source?.Vehicles.Length,
                local?.Vehicles.Length+(plan?.Vehicles.Length??0),"",7);
            string Skill(ServiceFile? c)=>c==null?"—":Suits.SkillTitle(c.Active,c.Alternative,game.Language);
            s.Box(-127,-65,851,1,Line);
            CommandScreen.StudyBadge(list,1,new(-108,-88,0),Muted,Ink);
            s.T(-74,-100,L("Навык","Skill"),18);
            s.T(215,-100,Skill(local?.Career),16,Muted);
            s.T(399,-100,Skill(source?.Career),16);
            s.T(589,-100,Skill(plan?.Career??local?.Career),16,plan?.Career.Active!=local?.Career.Active&&plan!=null?Mint:Ink);
        }
        s.Box(-127,-124,851,1,Line);
        if(page.Pages>0)
        {
            s.Box(-128,-179,72,48,hit==37?0x275069:0x183448);
            s.Box(653,-179,72,48,hit==39?0x275069:0x183448);
            s.T(-101,-164,"←",20,Mint);s.T(679,-164,"→",20,Mint);
            s.T(-36,-163,page.Page==0?L("Сводка   •   Для веток и оружия сохраняется больший опыт",
                "Summary   •   Higher role and weapon XP wins"):
                L("Данные из файла   ","File contents   ")+page.Page+" / "+page.Pages+L("     Жёлтый — занят местный слот","     Yellow means local slot kept"),16,Muted);
        }
        else s.T(-125,-161,L("Для каждой ветки и модели оружия сохраняется больший опыт.","Each role and weapon keeps the higher XP value."),16,Muted);
        s.T(-125,-202,plan is {Conflicts:>0}?
            L("Занятых слотов с другой сборкой","Conflicting slots")+"   "+plan.Conflicts+
                L("    •    Сохраним местные варианты","    •    Local builds will stay"):
            L("Занятые слоты и уже выбранный навык сохраняются.","Occupied slots and your selected skill are kept."),16,plan is {Conflicts:>0}?Gold:Muted);

        string note=page.Confirm?L("Добавить прогресс и заполнить свободные слоты?  Y — подтвердить, Esc — отменить.",
            "Add progress and fill free slots?  Y to confirm, Esc to cancel."):page.Note switch
        {
            TransferNote.Saved=>L("Копия создана. Перенесите выделенный файл на другой ПК.","Copy saved. Move the selected file to your other PC."),
            TransferNote.Imported=>L("Профиль обновлён. Схемы техники появятся со следующего матча.","Profile updated. Vehicle builds are available next match."),
            TransferNote.Stale=>L("Данные изменились. Сверьте результат ещё раз.","Data changed. Review the new result before continuing."),
            TransferNote.Invalid=>L("Файл повреждён или создан в другой версии. Выберите другой файл.","Invalid or incompatible file. Select another one."),
            TransferNote.LocalError=>L("Не удалось прочитать профиль или папку. Проверьте файлы и нажмите R.","Cannot read the profile or folder. Check the files and press R."),
            TransferNote.SaveError=>L("Не удалось создать файл. Проверьте папку и повторите.","Could not save. Check the folder and retry."),
            TransferNote.ImportError=>L("Перенос прерван. Нажмите R, проверьте результат и повторите.","Transfer interrupted. Press R to review, then retry."),
            _ when plan is {HasChanges:false}=>L("В этой копии нет новых данных для добавления.","Nothing new to add from this copy."),
            _ when plan!=null=>L("Сверьте итог. Выбор файла ничего не меняет.","Review the result. Selecting a file makes no changes."),
            _ when !page.CanSave=>L("Сначала заработайте опыт, сохраните комплект или перенесите файл с другого ПК.","Earn XP, save a loadout or bring a file from another PC."),
            _=>L("Создайте копию или положите сюда файл с другого ПК и нажмите R.","Create a copy or place a file here from another PC and press R.")
        };
        s.Box(-750,-324,1500,74,0x10232F);
        s.T(-726,-297,note,18,page.Confirm||page.Note>=TransferNote.Stale?Gold:Ink);
        void Button(int x,int w,int code,string key,string title,bool enabled,bool primary=false)
        {
            int active=page.Confirm?Gold:Mint;
            s.Box(x,-414,w,70,!enabled?0x101C29:primary?hit==code?Ink:active:hit==code?0x274E61:0x183448);
            int c=!enabled?0x7591A4:primary?Bg:Ink;
            s.T(x+19,-388,key,17,enabled&&!primary?Mint:c);
            s.T(x+(key.Length>3?121:82),-388,title,19,c);
        }
        Button(-750,279,27,"Esc",page.Confirm?L("Отмена","Cancel"):L("К навыкам","Skills"),true);
        Button(-455,565,'X',"X",L("Создать копию","Create copy"),page.CanSave&&!page.Confirm);
        Button(126,624,page.Confirm?'Y':13,page.Confirm?"Y":"Enter",
            page.Confirm?L("Подтвердить перенос","Confirm transfer"):L("Добавить из файла","Add from file"),page.CanImport,true);
    }
}
