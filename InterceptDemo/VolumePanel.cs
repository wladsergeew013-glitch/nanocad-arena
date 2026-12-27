using System.Drawing.Drawing2D;
using System.Drawing.Text;
namespace CadDustLab;
internal sealed partial class GameWindow
{
    private MixLevels? volumeEdit;
    private MixLevels volumeBefore=MixLevels.Default;
    private int audition=-1;
    private double listenStart=-100;
    private int volumeRow,volumeDrag=-1,volumeHover=-1;
    private static readonly string[] MixTitle={"Общая громкость","Шаги","Эффекты","Окружение","Голос адъютанта"};
    private static readonly string[] MixDescription={"Весь звук игры","Шаги и приземления","Своё оружие, техника и интерфейс","Бой вокруг, двигатели и ветер","Только озвучка"};
    private void OpenVolume()
    {
        volumeBefore=audio.Levels;audition=-1;listenStart=-100;
        volumeEdit=briefing?plan.Levels:game.Levels;
        volumeRow=0;volumeDrag=volumeHover=-1;Invalidate();
    }
    private void CloseVolume(bool apply)
    {
        if(apply&&volumeEdit is {} level)
        {
            if(briefing)plan=plan with{Levels=level};
            else game.SetLevels(level);
            if(!verifying&&briefing)level.Save();
        }
        audio.Levels=apply&&volumeEdit!=null?volumeEdit:volumeBefore;
        if(audition==4&&!verifying)radio.Silence();
        volumeEdit=null;volumeDrag=audition=-1;Invalidate();
    }
    private void MonitorLevels()
    {
        if(audition<0||volumeEdit is not {} level)return;
        audio.Levels=level;
        if(!verifying&&audition==4&&level.Gain(4)<=0)radio.Silence();
    }
    private void ListenLevel()
    {
        if(volumeEdit is not {} level)return;
        double now=clock.Elapsed.TotalSeconds;
        if(audition==volumeRow&&now-listenStart<.4)return;
        if(!verifying&&audition==4)radio.Silence();
        audition=volumeRow;listenStart=now;
        MonitorLevels();
        if(verifying||!level.Audible||level.Value(volumeRow)==0)return;
        bool east=(briefing?draft.Side:game.PlayerTeam)==Team.CT;
        switch(volumeRow)
        {
            case 0:
                audio.Enqueue(new(Sound.Order,.55f));
                audio.Enqueue(new(Sound.BootA,.45f,-.42f,Delay:4900));
                break;
            case 1:
                audio.Enqueue(new(east?Sound.ServoA:Sound.BootA,.48f,-.77f));
                audio.Enqueue(new(east?Sound.ServoB:Sound.BootB,.48f,.77f,Delay:5350));
                break;
            case 2:audio.Enqueue(new(east?Sound.Lattice:Sound.Coax,.61f));break;
            case 3:audio.Enqueue(new(Sound.Detonate,.47f,.59f,.42f,true));break;
            case 4:
                bool ru=game.Language==UiLanguage.Russian;
                radio.Say(ru?"Связь установлена.":"Link established.",east,game.Language,level.Gain(4));
                break;
        }
    }
    private void MixKey(Keys key)
    {
        switch(key)
        {
            case Keys.Escape:CloseVolume(false);return;
            case Keys.Enter:CloseVolume(true);return;
            case Keys.P:ListenLevel();break;
            case Keys.M:volumeEdit=volumeEdit!.Toggle();break;
            case Keys.R:volumeEdit=MixLevels.Default;break;
            case Keys.Tab:case Keys.Down:volumeRow=(volumeRow+1)%5;break;
            case Keys.Up:volumeRow=(volumeRow+4)%5;break;
            case Keys.Right:case Keys.Left:ChangeVolume(volumeRow,key==Keys.Right?1:-1);break;
        }
        MonitorLevels();
        Invalidate();
    }
    private static int MixHit(PointF q)
    {
        if(q.X<354||q.X>1246)return -1;
        if(q.Y is >=230 and <630)return (int)(q.Y-230)/80;
        if(q.Y is >=667 and <731)return q.X<584?5:q.X<778?6:q.X>=1017?7:9;
        if(q.Y is >=130 and <=197&&q.X>=1176)return 8;
        return -1;
    }
    private void ChangeVolume(int i,int delta)
    {
        volumeRow=i;volumeEdit=volumeEdit!.Set(i,volumeEdit.Value(i)+delta*5);MonitorLevels();Invalidate();
    }
    private void MoveVolume(Point location)
    {
        var q=canvas.Local(location);
        int hit=MixHit(q);
        if(volumeDrag>=0)
        {
            int value=Math.Clamp((int)Math.Round((q.X-693)/4.2),0,100);
            if(volumeEdit!.Value(volumeDrag)!=value){volumeEdit=volumeEdit.Set(volumeDrag,value);MonitorLevels();Invalidate();}
        }
        if(volumeHover!=hit){volumeHover=hit;Invalidate();}
    }
    private void WheelVolume(Point p,int delta)
    {
        int row=MixHit(canvas.Local(p));
        if(row is >=0 and <5)ChangeVolume(row,delta);
    }
    private void ClickVolume(Point p)
    {
        var q=canvas.Local(p);int hit=MixHit(q);
        if(hit is >=0 and <5)
        {
            volumeRow=hit;
            if(q.X>=670&&q.X<=1130){volumeDrag=hit;MoveVolume(p);}
        }
        if(hit==5)MixKey(Keys.M);
        if(hit==6)MixKey(Keys.R);
        if(hit==7)CloseVolume(true);
        if(hit==8)CloseVolume(false);
        if(hit==9)ListenLevel();
        Invalidate();
    }
    private void DrawVolume(Graphics g)
    {
        var levels=volumeEdit!;
        var saved=g.Save();canvas.Logical(g);
        g.SmoothingMode=SmoothingMode.AntiAlias;g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
        const int mint=0x6AF3D4,fire=0xFF986A,white=0xF5FAFC,dim=0xAAC1CF,ink=0x0B1924;
        Color Tone(int rgb)=>Color.FromArgb(unchecked((int)0xff000000)|rgb);
        using var paint=new SolidBrush(Color.FromArgb(202,3,10,17));g.FillRectangle(paint,0,0,1600,900);
        void R(int x,int y,int w,int h,int c){paint.Color=Tone(c);g.FillRectangle(paint,x,y,w,h);}
        void T(float x,float y,string text,float size,int c,bool bold=false,bool center=false)
        {
            using var font=new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);
            paint.Color=Tone(c);
            using var fmt=new StringFormat(StringFormat.GenericTypographic){Alignment=center?StringAlignment.Center:StringAlignment.Near,LineAlignment=StringAlignment.Center};
            g.DrawString(text,font,paint,x,y,fmt);
        }
        R(318,102,964,696,0x2C4455);R(319,103,962,694,ink);
        R(354,102,89,5,mint);R(450,102,24,5,fire);
        for(int i=0;i<5;i++){int v=new[]{12,28,40,22,10}[i];R(356+i*9,164-v/2,5,v,mint);}
        T(422,162,"Громкость",39,white,true);
        T(802,163,levels.Audible?"Звук включён":"Звук выключен",21,levels.Audible?mint:fire,true);
        T(1216,160,"×",39,volumeHover==8?mint:dim,false,true);
        for(int i=0;i<5;i++)
        {
            int y=270+80*i,v=levels.Value(i);
            bool active=volumeRow==i;
            int color=levels.Enabled&&v>0?mint:dim;
            R(354,y-37,892,74,active?0x203D50:volumeHover==i?0x193448:0x122635);
            if(active)R(354,y-37,4,74,mint);
            T(377,y-12,MixTitle[i],22,white,true);
            T(377,y+15,MixDescription[i],17,dim);
            R(693,y-3,420,6,0x385265);
            int px=(int)Math.Round(v*4.2);
            R(693,y-3,px,6,color);paint.Color=Tone(color);g.FillEllipse(paint,683+px,y-10,20,20);
            T(1184,y,v+"%",23,white,true,true);
        }
        void Button(int id,int x,int w,string s)
        {
            R(x,667,w,64,id==7?(volumeHover==7?0xACFFEC:mint):volumeHover==id?0x28475B:0x1B3447);
            T(x+w/2,697,s,21,id==7?ink:white,true,true);
        }
        Button(5,354,220,levels.Audible?"M   Отключить":"M   Включить");Button(6,588,184,"R   Сброс");
        Button(9,778,233,levels.Audible&&levels.Value(volumeRow)>0?"P   Прослушать":"Без звука");
        Button(7,1017,229,"Готово   Enter");
        T(355,760,"Перетащите ползунок или используйте стрелки.  Esc   Отмена",18,dim);
        g.Restore(saved);
    }
}
