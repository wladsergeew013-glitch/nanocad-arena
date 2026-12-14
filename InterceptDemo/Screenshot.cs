using System.Drawing.Imaging;

namespace CadDustLab;
internal sealed partial class GameWindow
{
    private Task<string>? pendingShot;
    private readonly System.Windows.Forms.Timer shotNotice=new(){Interval=2000};
    private string? shotMessage;
    private string? testShotFolder;

    private async void TakeShot()
    {
        if(pendingShot is {IsCompleted:false}||ClientSize.Width<=0||ClientSize.Height<=0||
            WindowState==FormWindowState.Minimized||IsDisposed||verifying&&testShotFolder==null)return;
        try
        {
            var bitmap=new Bitmap(ClientSize.Width,ClientSize.Height,PixelFormat.Format32bppPArgb);
            try
            {
                using var gfx=Graphics.FromImage(bitmap);
                DrawScene(new PaintEventArgs(gfx,ClientRectangle));
                PaintUpdate(gfx);
            }
            catch{bitmap.Dispose();throw;}
            string? folder=testShotFolder;
            pendingShot=Task.Run(()=>{using(bitmap)return GameShot.TrySave(()=>GameShot.Write(bitmap,"Windows",folder));});
            if(verifying)return;
            shotMessage=await pendingShot;
        }
        catch(Exception e){shotMessage="Не удалось сохранить снимок. "+e.Message;}
        if(!IsDisposed&&!Disposing&&!verifying)
        {
            shotNotice.Stop();shotNotice.Start();Invalidate();
        }
    }
    private void PaintShotMessage(Graphics g)
    {
        if(shotMessage==null)return;
        g.ResetTransform();g.ResetClip();
        using var back=new SolidBrush(Color.FromArgb(239,11,30,44));
        using var font=new Font("Segoe UI",15,FontStyle.Bold,GraphicsUnit.Pixel);
        using var text=new SolidBrush(Color.FromArgb(104,246,211));
        using var fmt=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center,Trimming=StringTrimming.EllipsisPath,FormatFlags=StringFormatFlags.NoWrap};
        var box=new Rectangle(16,ClientSize.Height-59,ClientSize.Width-32,42);
        g.FillRectangle(back,box);g.DrawString(shotMessage,font,text,box,fmt);
    }
}
