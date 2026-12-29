using System.IO;

namespace CadDustLab;

public enum RoomStatus { Available, Full, Ended, Invalid, Denied, Unavailable, LegacyMap }

public sealed record RoomInfo(string Folder,bool Snow,Guid Id,RoomStatus Status)
{
    public string Name=>Path.GetFileName(Path.TrimEndingDirectorySeparator(Folder));
    public string Map=>Snow?"Белый квартал":"Порт 17";
    public string Label=>Status switch
    {
        RoomStatus.Available=>"Свободно",
        RoomStatus.Full=>"Мест нет",
        RoomStatus.Ended=>"Завершён",
        RoomStatus.Invalid=>"Файл повреждён",
        RoomStatus.LegacyMap=>"Старый порт",
        RoomStatus.Denied=>"Нет доступа",
        _=>"Нет связи"
    };
    public string Problem=>Status switch
    {
        RoomStatus.Full=>"В матче уже два игрока. Выберите другой матч или обновите список.",
        RoomStatus.Ended=>"Ведущий вышел. Обновите список или запросите новый путь.",
        RoomStatus.Invalid=>"Файл матча повреждён. Попросите ведущего создать новую комнату.",
        RoomStatus.LegacyMap=>"Старая версия Порта 17. Попросите ведущего обновить игру и создать новый матч.",
        RoomStatus.Denied=>"Нет доступа к комнате. Проверьте права чтения и записи.",
        _=>"Нет связи с общей папкой. Проверьте путь и повторите попытку."
    };
}

public sealed partial class FolderMatch
{
    // Keep the 0.24 wire format. Never infer the user's intended role from a missing file.
    private const string Glacier="Intercept-041-glacier.room";
    private static string Stamp(bool snow)=>snow?Glacier:Marker;
    public string Folder=>root;
    public bool Snow {get;}
    public static FolderMatch Create(string folder,bool snow,int bots)
    {
        if(bots>BattleSize.Network)throw new InvalidOperationException("Большие бои доступны только в одиночной игре. Выберите до 8 на 8 на старте.");
        if(bots<3)throw new InvalidOperationException("Для матча нужны минимум 3 бота. Измените состав в меню.");
        return new FolderMatch(folder,snow,null);
    }

    public static FolderMatch Join(RoomInfo choice)
    {
        if(choice.Status!=RoomStatus.Available)throw new IOException(choice.Problem);
        return new FolderMatch(choice.Folder,choice.Snow,choice.Id);
    }

    // Only exact marker names are understood. Searching never creates a lock,
    // a folder or an invitation, and never opens world/input packets.
    private static bool Exists(string path)
    {
        try
        {
            var a=File.GetAttributes(path);
            if((a&FileAttributes.ReparsePoint)!=0)throw new InvalidDataException("Ссылка вместо файла матча.");
            return true;
        }
        catch(FileNotFoundException){return false;}
        catch(DirectoryNotFoundException){return false;}
    }
    private static void CheckFolder(string path)
    {
        if((File.GetAttributes(path)&(FileAttributes.ReparsePoint|FileAttributes.Directory))!=FileAttributes.Directory)
            throw new IOException("Выберите папку матча без перенаправления.");
    }
    private static bool SharingViolation(IOException error)=>
        (error.HResult&65535) is 32 or 33||OperatingSystem.IsLinux()&&error.HResult==11; // EAGAIN
    private static bool Busy(string file)
    {
        if(!Exists(file))return false;
        try
        {
            using var probe=new FileStream(file,FileMode.Open,FileAccess.Write,FileShare.ReadWrite);
            return false;
        }
        catch(IOException e) when(SharingViolation(e)){return true;}
    }
    private static RoomInfo? Inspect(string path,bool? exact=null)
    {
        bool snow=false;
        RoomInfo Result(RoomStatus status,Guid id=default)=>new(path,snow,id,status);
        try
        {
            bool port=Exists(Path.Combine(path,Marker));
            snow=Exists(Path.Combine(path,Glacier));
            if(Exists(Path.Combine(path,LegacyPort)))
                return Result(port||snow||exact==true?RoomStatus.Invalid:RoomStatus.LegacyMap);
            if(!port&&!snow)return null;
            if(port&&snow||exact.HasValue&&exact!=snow)return Result(RoomStatus.Invalid);
            if(!Guid.TryParseExact(ReadText(Path.Combine(path,Stamp(snow)),64),"N",out var id)||id==Guid.Empty)
                return Result(RoomStatus.Invalid);
            var state=!Busy(Path.Combine(path,"owner.lock"))?RoomStatus.Ended:
                Busy(Path.Combine(path,"guest.lock"))?RoomStatus.Full:RoomStatus.Available;
            return Result(state,id);
        }
        catch(UnauthorizedAccessException){return Result(RoomStatus.Denied);}
        catch(InvalidDataException){return Result(RoomStatus.Invalid);}
        catch(IOException){return Result(RoomStatus.Unavailable);}
    }
    public static RoomInfo[] Find(string selected,CancellationToken cancel=default)
    {
        if(string.IsNullOrWhiteSpace(selected))throw new IOException("Выберите папку или файл .room.");
        string path=Path.GetFullPath(selected);
        var attributes=File.GetAttributes(path);
        if((attributes&FileAttributes.Directory)==0)
        {
            var name=Path.GetFileName(path);
            bool ice=name.Equals(Glacier,StringComparison.OrdinalIgnoreCase);
            if(!ice&&!name.Equals(Marker,StringComparison.OrdinalIgnoreCase)&&!name.Equals(LegacyPort,StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Выберите файл .room, созданный игрой «Перехват».");
            var folder=Path.GetDirectoryName(path)!;
            CheckFolder(folder);
            return new[]{Inspect(folder,ice)??throw new IOException("Файл матча исчез. Обновите список.")};
        }
        CheckFolder(path);
        if(Inspect(path) is {} direct)return new[]{direct};
        var rooms=new List<RoomInfo>();
        var options=new EnumerationOptions{RecurseSubdirectories=false,IgnoreInaccessible=false,AttributesToSkip=FileAttributes.ReparsePoint};
        foreach(var child in Directory.EnumerateDirectories(path,"*",options))
        {
            cancel.ThrowIfCancellationRequested();
            if(Inspect(child) is {} room)rooms.Add(room);
        }
        return rooms.OrderBy(r=>r.Status).ThenBy(r=>r.Name,StringComparer.CurrentCultureIgnoreCase).ToArray();
    }
    private static Guid VerifyHost(string path,bool snow,Guid expected)
    {
        var current=Inspect(path,snow)??throw new IOException("Матч больше не найден. Обновите список.");
        if(current.Status!=RoomStatus.Available)throw new IOException(current.Problem);
        if(current.Id!=expected)throw new IOException("Матч в папке изменился. Обновите список.");
        return current.Id;
    }
    internal static string Explain(Exception e)=>e switch
    {
        UnauthorizedAccessException=>"Нет доступа. Нужна общая папка с правами чтения и записи.",
        FileNotFoundException or DirectoryNotFoundException=>"Путь не найден. Уточните адрес у ведущего.",
        IOException io when SharingViolation(io)=>"Место уже занято. Обновите список.",
        InvalidDataException or IOException or InvalidOperationException=>e.Message,
        _=>"Проверьте путь и доступ к общей папке."
    };
}
