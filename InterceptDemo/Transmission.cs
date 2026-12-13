using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace CadDustLab;
internal sealed partial class GameWindow
{
    private readonly Adviser adviser=new();
    private readonly RadioVoice radio=new();
    private bool mapRadio,showRadio,wasAudible;
    private double radioTime;

    private void Listen(CombatSnapshot state)
    {
        if(radioMode==0)return;
        var line=adviser.Read(state);
        radioTime=state.Time-adviser.Started;
        mapRadio=state.Field.Open&&!state.Field.Garage;
        showRadio=!state.Front.Flight.HasValue&&state.Menu<0&&!state.Score&&!state.Field.Garage&&adviser.Current!=null;
        bool audible=state.SoundOn&&state.Levels.Radio>0&&radioMode==2&&adviser.Current!=null;
        if(!audible&&wasAudible)radio.Silence();
        if(line!=null&&audible&&!verifying)radio.Say(line.Line,adviser.East,state.Language,state.Levels.Gain(4));
        wasAudible=audible;
    }

    private void DrawTransmission(Graphics g,Bulletin message,bool east,double age,float voice,bool map)
    {
        var saved=g.Save();canvas.Logical(g);
        g.SmoothingMode=SmoothingMode.AntiAlias;g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
        g.InterpolationMode=InterpolationMode.HighQualityBilinear;
        g.TranslateTransform(map?29:36-(float)Math.Pow(Math.Max(0,1-age*6),2)*470,map?27:353);
        int height=map?111:135,width=map?489:424;
        using var paint=new SolidBrush(Color.FromArgb(8,21,34));
        Color tone=east?Color.FromArgb(87,255,221):Color.FromArgb(255,154,99);
        Color code=message.Priority>=3?Color.FromArgb(255,104,75):tone;
        g.FillRectangle(paint,0,0,width,height);
        AnimatedPortrait(g,new Rectangle(0,0,height,height),east,age,voice);
        paint.Color=code;g.FillRectangle(paint,height,0,4,height);
        void T(int y,string s,int size,Color color,bool title)
        {
            paint.Color=color;
            using var font=new Font(title?"Consolas":"Segoe UI",size,FontStyle.Bold,GraphicsUnit.Pixel);
            g.DrawString(s,font,paint,height+18,y,StringFormat.GenericTypographic);
        }
        int pad=map?8:15;
        T(pad,scene.Arena.Demolition?"СВЯЗЬ":UiLanguage.Russian.AdviserName(east).ToUpperInvariant(),17,tone,true);
        T(pad+30,message.Head,19,code,true);
        T(pad+54,message.Text,22,Color.White,false);
        for(int i=0;i<13;i++)
        {
            int w=2+(int)((4+17*voice)*Math.Abs(Math.Sin(i*2.7+age*18)));
            paint.Color=tone;g.FillRectangle(paint,width-85+5*i,pad+10-w/2,3,w);
        }
        paint.Color=code;g.FillRectangle(paint,height,height-3,(int)((width-height)*Math.Clamp(1-age/4.35,0,1)),3);
        g.Restore(saved);
    }

    // Render individual moving parts in the artist's 887-unit portrait space.
    // The base plate stays fixed, without stretching the image between poses.
    private void AnimatedPortrait(Graphics g,Rectangle bounds,bool east,double time,float level)
    {
        DrawPortrait(g,bounds,east);
        var saved=g.Save();g.SetClip(bounds,CombineMode.Intersect);
        g.TranslateTransform(bounds.X,bounds.Y);g.ScaleTransform(bounds.Width/887f,bounds.Height/887f);
        float a=Math.Clamp(level,0,1);
        using var paint=new SolidBrush(Color.White);
        void Dot(int x,int y,float r,Color color){paint.Color=color;g.FillEllipse(paint,x-r,y-r,2*r,2*r);}
        void Shape(Color color,params PointF[] pts){paint.Color=color;g.FillPolygon(paint,pts);}
        if(east)
        {
            int cx=444,cy=374;
            Dot(cx,cy,57+54*a,Color.FromArgb((int)(32+93*a),18,255,208));
            float w=24+27*a,h=31+a*33;
            Shape(Color.FromArgb(233,255,254),new(cx-w,cy),new(cx,cy-h),new(cx+w,cy),new(cx,cy+h));
            for(int i=0;i<5;i++)
            {
                float offset=i*24,span=77-i*8;
                var light=Color.FromArgb((int)(35+220*Math.Clamp(a*1.7-i*.2,0,1)),56,255,226);
                foreach(int dir in new[]{-1,1})
                {
                    float x=444+dir*(106-offset*.23f),y=463+offset;
                    Shape(Color.FromArgb(24,60,67),new(x,y),new(x-dir*span,y+25),new(x-dir*span,y+38),new(x,y+13));
                    Shape(light,new(x,y+3),new(x-dir*span,y+28),new(x-dir*span,y+35),new(x,y+10));
                }
            }
        }
        else
        {
            Dot(679,401,21+17*a,Color.FromArgb((int)(25+95*a),255,166,35));
            Dot(563,560,5+5*a,Color.FromArgb(255,227,144));
            float blink=Math.Clamp(1.9f-18*Math.Abs((float)((time+.72)%2.74)-1.96f),0,1);
            if(blink>0)
            {
                foreach(int eye in new[]{359,565})
                {
                    float y=eye<460?350:341;
                    using var lid=new GraphicsPath();
                    lid.AddBezier(eye-60,y+3,eye-25,y-22,eye+26,y-19,eye+56,y+5);
                    float drop=blink*51;
                    lid.AddBezier(eye+56,y+5,eye+18,y-16+drop,eye-37,y-15+drop,eye-60,y+3);
                    paint.Color=Color.FromArgb(170,79,51);g.FillPath(paint,lid);
                    using var lash=new Pen(Color.FromArgb(55,20,19),9);
                    g.DrawBezier(lash,eye-60,y+3,eye-37,y-15+drop,eye+18,y-16+drop,eye+56,y+5);
                }
            }
            if(a>.045)
            {
                float gap=3+43*a,span=66-(float)Math.Sin(time*14)*a*12;
                float left=466-span,right=466+span;
                using var lower=new GraphicsPath();
                lower.AddBezier(left,554,433,592+gap,493,598+gap,right,554);
                lower.AddBezier(right,554,499,559,428,559,left,554);
                paint.Color=Color.FromArgb(176,65,58);g.FillPath(paint,lower);
                using var mouth=new GraphicsPath();
                mouth.AddBezier(left,554,430,550-a*12,490,557-a*12,right,554);
                mouth.AddBezier(right,554,495,561+gap,425,561+gap,left,554);
                paint.Color=Color.FromArgb(59,15,28);g.FillPath(paint,mouth);
                g.SetClip(mouth,CombineMode.Intersect);
                paint.Color=Color.FromArgb(221,120,112);g.FillEllipse(paint,424,559+gap*.56f,85,21);
                paint.Color=Color.FromArgb(255,221,192);g.FillEllipse(paint,413,539-8*a,105,19+7*a);
            }
        }
        g.Restore(saved);
    }
}
