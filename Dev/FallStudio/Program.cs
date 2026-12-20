using System.Drawing.Imaging;
namespace CadDustLab;

internal sealed class Studio : Form
{
    private readonly ModelGallery preview=new(UiLanguage.Russian);
    private readonly Canvas canvas=new();
    private readonly System.Windows.Forms.Timer clock=new(){Interval=33};
    private PointF last;
    private int drag=-1;
    private const string Filter="Анимации Перехвата (*.json)|*.json";
    private bool Continue()=>!preview.Unsaved||MessageBox.Show(this,"Продолжить без сохранения изменений?",
        "Мастерская",MessageBoxButtons.YesNo,MessageBoxIcon.Question)==DialogResult.Yes;
    internal Studio()
    {
        Text="Перехват   /   Анимация падения";DoubleBuffered=true;ResizeRedraw=true;
        StartPosition=FormStartPosition.CenterScreen;
        MinimumSize=new Size(780,480);
        var bounds=Screen.PrimaryScreen!.WorkingArea;
        int unit=Math.Clamp(Math.Min((bounds.Width-68)/16,(bounds.Height-94)/9),48,88);
        ClientSize=new Size(16*unit,9*unit);
        preview.Begin();
        clock.Tick+=(_,_)=>{if(ContainsFocus&&WindowState!=FormWindowState.Minimized)Invalidate();};
        clock.Start();
        FormClosing+=(_,e)=>{if(e.CloseReason==CloseReason.UserClosing&&!Continue())e.Cancel=true;};
    }
    private void Project(bool write)
    {
        if(!write&&!Continue())return;
        using FileDialog dialog=write?new SaveFileDialog{OverwritePrompt=true}:new OpenFileDialog();
        dialog.Filter=Filter;dialog.FileName=preview.Filename??"fall-profiles.json";
        if(dialog.ShowDialog(this)!=DialogResult.OK)return;
        try{if(write)preview.Write(dialog.FileName);else preview.Load(dialog.FileName);}
        catch(Exception ex){MessageBox.Show(this,ex.Message,"Не удалось обработать файл",MessageBoxButtons.OK,MessageBoxIcon.Warning);}
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        if(ClientSize.Width<1||ClientSize.Height<1)return;
        canvas.Resize(ClientSize);
        canvas.Paint(e.Graphics,preview.Design(),false,null);
    }
    protected override void OnMouseDown(MouseEventArgs e)
    {
        if(e.Button!=MouseButtons.Left)return;
        last=canvas.Local(e.Location);drag=preview.ClickAt(last.X,last.Y);
        if(drag==10||drag==11)Project(drag==11);
        else if(drag>=0)Capture=true;
    }
    protected override void OnMouseUp(MouseEventArgs e){drag=-1;Capture=false;}
    protected override void OnMouseMove(MouseEventArgs e)
    {
        if(drag<0||e.Button!=MouseButtons.Left)return;
        var p=canvas.Local(e.Location);
        preview.Motion(drag,p.X,p.X-last.X,p.Y-last.Y);last=p;
    }
    protected override void OnMouseWheel(MouseEventArgs e)=>preview.Press(e.Delta>0?KeyActions.PreviousWeapon:KeyActions.NextWeapon);
    protected override bool ProcessCmdKey(ref Message msg,Keys key)
    {
        switch(key)
        {
            case Keys.Control|Keys.S:Project(true);break;
            case Keys.Control|Keys.O:Project(false);break;
            case Keys.Control|Keys.Z:preview.Undo();break;
            case Keys.Space:preview.Toggle();break;
            case Keys.Oemcomma:preview.FrameStep(-1);break;
            case Keys.OemPeriod:preview.FrameStep(1);break;
            case Keys.Left:preview.ClickAt(90,250);break;
            case Keys.Right:preview.ClickAt(330,250);break;
            case Keys.Up:case Keys.Down:preview.Drag(key==Keys.Up?25:-25,0);break;
            case Keys.T:case Keys.R:preview.Press((int)key);break;
            default:return base.ProcessCmdKey(ref msg,key);
        }
        return true;
    }
    protected override void Dispose(bool disposing)
    {
        if(disposing){clock.Dispose();canvas.Dispose();}
        base.Dispose(disposing);
    }
    private static void Check(string folder)
    {
        var g=new ModelGallery(UiLanguage.Russian);g.Begin();
        Directory.CreateDirectory(folder);
        using var c=new Canvas();
        using var bmp=new Bitmap(1280,720);
        using var graphics=Graphics.FromImage(bmp);c.Resize(bmp.Size);
        V[] Shot(string file)
        {
            var frame=g.Design(.82);
            c.Paint(graphics,frame,false,null);
            bmp.Save(Path.Combine(folder,file+".png"),ImageFormat.Png);
            return frame.Polygons.Where(p=>p.Points.All(v=>v.X> -365&&v.Y> -239&&v.Y<290))
                .SelectMany(p=>p.Points).ToArray();
        }
        string path=Path.Combine(folder,"fall-profiles.json");
        var before=Shot("before");g.ClickAt(306,386);
        var edited=Shot("edited");g.Write(path);g.Undo();
        var restored=Shot("restored");g.Load(path);var loaded=Shot("loaded");
        if(before.Length<60||before.SequenceEqual(edited)||!before.SequenceEqual(restored)||!edited.SequenceEqual(loaded))
            throw new InvalidDataException("Profile round trip");
        g.Press('T');g.ClickAt(330,250);Shot("collective");
    }
    [STAThread]
    private static int Main(string[] args)
    {
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        if(args.Length==2&&args[0]=="--check")
        {
            try{Check(args[1]);return 0;}
            catch(Exception e){File.WriteAllText(Path.Combine(args[1],"error.txt"),e.ToString());return 1;}
        }
        Application.Run(new Studio());return 0;
    }
}
