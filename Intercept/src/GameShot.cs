using System.Drawing;
using System.Drawing.Imaging;
using System.IO;

namespace CadDustLab;

// Capture the game drawing only. The desktop, clipboard and document never enter the PNG.
internal static class GameShot
{
    internal static string Folder
    {
        get
        {
            string root=Environment.GetFolderPath(Environment.SpecialFolder.MyPictures,Environment.SpecialFolderOption.DoNotVerify);
            if(string.IsNullOrWhiteSpace(root))root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"Pictures");
            return Path.Combine(root,"Перехват");
        }
    }
    internal static string Write(Bitmap image,string host,string? folder=null)
    {
        string path=Path.Combine(Directory.CreateDirectory(folder??Folder).FullName,
            $"Intercept-{host}-{DateTime.Now:yyyyMMdd-HHmmss-fff}-{Guid.NewGuid().ToString("N")[..4]}.png");
        using var output=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None);
        image.Save(output,ImageFormat.Png);
        return path;
    }
    internal static string DrawModel(Frame frame,string? folder=null)
    {
        using var image=new Bitmap(1600,900);
        using var g=Graphics.FromImage(image);
        using var canvas=new Canvas();
        canvas.Resize(image.Size);
        canvas.Paint(g,frame,false,null);
        return Write(image,"nanoCAD",folder);
    }
    internal static string TrySave(Func<string> job)
    {
        try{return "Снимок    "+job();}
        catch(Exception ex){return "Не удалось сохранить снимок. "+ex.Message;}
    }
}
