namespace CadDustLab;
public sealed partial class Combat
{
    // Deterministic capture of the actual game mesh, the cloak and the camera.
    // Send to a fresh folder. No desktop capture, injected input or simulation saves.
    internal static void PrismFilm(string folder)
    {
        Directory.CreateDirectory(folder);
        var scene=Scene.Load(ArenaDefinition.Port);scene.HideInterface=true;scene.DetailedLinework=true;
        var game=new Combat(scene,true);var player=new Player(scene);game.RestartRound(player);
        using var bitmap=new Bitmap(1280,720);
        using var g=Graphics.FromImage(bitmap);
        using var painter=new Canvas();
        painter.Resize(bitmap.Size);
        var view=game.Snapshot() with{Freeze=0,Hidden=true,Notice="",Menu=-1,Field=Orders.Empty};
        using var heavy=new Font("Segoe UI",47,FontStyle.Bold,GraphicsUnit.Pixel);
        using var mono=new Font("Consolas",17,FontStyle.Bold,GraphicsUnit.Pixel);
        using var small=new Font("Segoe UI",19,GraphicsUnit.Pixel);
        using var navy=new SolidBrush(Color.FromArgb(235,8,21,34));
        using var aqua=new SolidBrush(Color.FromArgb(96,248,225));
        using var gray=new SolidBrush(Color.FromArgb(187,218,237));
        using var rule=new SolidBrush(Color.FromArgb(41,77,91));
        const int count=250;
        for(int i=0;i<count;i++)
        {
            double t=i/25d,phase=(double)i/count*Math.Tau;
            double mask=Fade(8-t);
            double distance=107+17*Math.Cos(phase*2);
            var camera=new CameraPose(new V(850,-256-distance,41+Math.Sin(phase)*5),-.24,-.05);
            var robot=new ActorView(1,new V(850,-256,64.03),true,t*.9,0,false)
            {
                Heading=Math.PI-.57+.49*Math.Sin(phase)+.1*Math.Sin(phase*2),Life=100,
                Speed=85,Kit="knife",Suit=3,Veil=mask,EdgeKit=t>=8.4?2:t>=5?1:0
            };
            var shot=scene.Render(t,camera,view with{Time=t,Actors=new[]{robot},PlayerEye=camera.Eye,PlayerYaw=camera.Yaw});
            painter.Paint(g,shot,true,null);
            g.FillRectangle(navy,58,162,362,396);g.FillRectangle(aqua,58,162,76,5);
            g.DrawString("ПЕРЕХВАТ    /    КОЛЛЕКТИВ",mono,aqua,84,199);
            g.DrawString("Призма",heavy,Brushes.White,80,224);
            g.DrawString("Инфильтратор",small,gray,84,292);
            g.FillRectangle(rule,86,347,306,1);
            g.DrawString(EdgeName(robot.EdgeKit,UiLanguage.Russian),mono,Brushes.White,84,374);
            g.DrawString(t<2?"Маскировка готова":t<8?"Маскировка   "+(8-t).ToString("0.0")+" с":"Восстановление",small,aqua,84,423);
            g.FillRectangle(rule,86,472,306,5);g.FillRectangle(aqua,86,472,(float)(306*(t<2?1:t<8?(8-t)/6:(t-8)/18)),5);
            g.DrawString("ЗАВОЕВАНИЕ     /     КОЛЛЕКТИВ",mono,gray,84,507);
            bitmap.Save(Path.Combine(folder,$"frame-{i:000}.png"),System.Drawing.Imaging.ImageFormat.Png);
        }
    }
}
