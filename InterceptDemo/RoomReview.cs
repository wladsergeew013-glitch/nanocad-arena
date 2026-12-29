using System.Diagnostics;
using System.Drawing.Imaging;
namespace CadDustLab;

internal sealed partial class RoomPicker
{
    // Exercise the real page layout, clicks, worker results and file locks offscreen.
    // No OS-level input, desktop clipboard or existing share is involved.
    internal static void CheckFlow(string output)
    {
        var results=new List<string>();
        void Require(bool ok,string reason)
        {
            if(!ok)throw new InvalidOperationException("Lobby: "+reason);
            results.Add("PASS "+reason);
        }
        void Refuses(Func<FolderMatch> attempt,string reason)
        {
            try{using var unexpected=attempt();}
            catch(Exception e) when(e is IOException or InvalidOperationException){results.Add("PASS "+reason);return;}
            throw new InvalidOperationException("Lobby accepted "+reason);
        }
        void Paint(RoomPicker p,string? file=null)
        {
            p.ClientSize=new Size(800,548);
            using var image=new Bitmap(800,548);
            using var graphics=Graphics.FromImage(image);
            using var paint=new PaintEventArgs(graphics,p.ClientRectangle);
            p.OnPaint(paint);
            if(file!=null)image.Save(Path.Combine(output,"room-"+file+".png"),ImageFormat.Png);
        }
        void Click(RoomPicker p,int x,int y)
        {
            Paint(p);
            if(p.Hit(new Point(x,y))<0)throw new Exception($"No button at {x},{y}");
            p.OnMouseDown(new MouseEventArgs(MouseButtons.Left,1,x,y,0));
        }
        void WaitFor(RoomPicker p)
        {
            var watch=Stopwatch.StartNew();
            while(p.collect!=null)
            {
                if(watch.ElapsedMilliseconds>5000)throw new TimeoutException("Timed out in lobby");
                p.Poll(null,EventArgs.Empty);Thread.Sleep(5);
            }
        }
        var root=Directory.CreateDirectory(Path.Combine(output,"room-review-"+Guid.NewGuid().ToString("N"))).FullName;
        string Dir(string name)=>Directory.CreateDirectory(Path.Combine(root,name)).FullName;
        var empty=Dir("empty");var port=Dir("Смена 17");var ice=Dir("Северный отряд");
        var occupied=Dir("report");var original=Path.Combine(occupied,"match.txt");
        File.WriteAllText(original,"keep");
        using var owner=new RoomPicker(false,9);
        Paint(owner,"roles");Click(owner,120,255);
        Require(owner.page==Page.Create,"create intent");
        owner.Choose(port);
        Paint(owner,"create");
        Refuses(()=>FolderMatch.Create(empty,false,2),"minimum roster");
        Refuses(()=>FolderMatch.Create(occupied,false,9),"non-empty folder");
        Require(File.ReadAllText(original)=="keep"&&Directory.GetFiles(occupied).Length==1,"unrelated data left alone");
        Click(owner,590,501);WaitFor(owner);
        Require(owner.pending?.Host==true&&owner.page==Page.Session,"host reservation "+owner.message);
        Paint(owner,"invite");
        Click(owner,610,502);
        using var host=owner.Take()!;
        Refuses(()=>FolderMatch.Create(port,false,9),"create cannot silently join");
        using var second=FolderMatch.Create(ice,true,9);
        using var guest=new RoomPicker(false,9,replace:true);
        Click(guest,530,253);Require(guest.page==Page.Find,"join intent");
        guest.Choose(empty);WaitFor(guest);
        Require(guest.rooms.Length==0&&!Directory.EnumerateFileSystemEntries(empty).Any(),"empty search is read-only");
        guest.Choose(root);WaitFor(guest);
        Require(guest.rooms.Length==2&&guest.rooms.All(r=>r.Status==RoomStatus.Available),"two active matches");
        var snowy=guest.rooms.Single(r=>r.Snow);
        int row=Array.IndexOf(guest.rooms,snowy);
        Click(guest,196,255+46*row);
        Require(guest.message.Contains(snowy.Map),"map-switch preview");
        Paint(guest,"search");
        Click(guest,614,503);WaitFor(guest);
        Require(guest.pending is {Host:false,Snow:true}&&guest.DialogResult==DialogResult.OK,"join selected map");
        using(var connected=guest.Take()!)
        {
            Require(FolderMatch.Find(ice).Single().Status==RoomStatus.Full,"occupied status");
            Refuses(()=>FolderMatch.Join(snowy),"third guest racing for the same seat");
        }
        Require(FolderMatch.Find(ice).Single().Status==RoomStatus.Available,"vacated seat");
        string file=Directory.GetFiles(port,"*.room").Single();
        var byFile=FolderMatch.Find(file).Single();
        Require(byFile==FolderMatch.Find(port).Single(),"invitation and folder resolve to same room");
        var hidden=Directory.CreateDirectory(Path.Combine(empty,"nested")).FullName;
        using var deep=FolderMatch.Create(hidden,false,9);
        Require(FolderMatch.Find(root).Length==2,"no recursive discovery");
        using var preview=new RoomPicker(false,9,host);
        preview.Back();
        Require(FolderMatch.Find(port).Single().Status==RoomStatus.Available,"cancel retains current connection");
        host.Dispose();
        Require(FolderMatch.Find(file).Single().Status==RoomStatus.Ended,"stale marker");
        Refuses(()=>FolderMatch.Join(byFile),"host left before join");
        Require(!File.Exists(Path.Combine(port,"guest.lock")),"no lock created for expired invitation");
        File.WriteAllText(file,"broken");
        Require(FolderMatch.Find(port).Single().Status==RoomStatus.Invalid,"invalid marker");
        var activeMarker=Directory.GetFiles(ice,"*.room").Single();
        File.WriteAllText(activeMarker,Guid.NewGuid().ToString("N"));
        Refuses(()=>FolderMatch.Join(snowy),"identity changed before join");
        var old=Dir("old-port");
        var oldMarker=Path.Combine(old,"Intercept-041.room");
        File.WriteAllText(oldMarker,Guid.NewGuid().ToString("N"));
        var legacy=FolderMatch.Find(oldMarker).Single();
        Require(legacy.Status==RoomStatus.LegacyMap&&legacy==FolderMatch.Find(old).Single(),"recognize legacy port");
        Refuses(()=>FolderMatch.Join(legacy),"old geometry cannot join the dry port");
        Require(Directory.GetFiles(old).Length==1,"legacy room untouched");
        File.WriteAllLines(Path.Combine(output,"room-checks.txt"),results);
    }
}
