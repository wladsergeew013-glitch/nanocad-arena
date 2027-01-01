namespace CadDustLab;
internal sealed partial class GameWindow
{
    private static void ChassisReview(Action<string,Frame> save,TextWriter report)
    {
        string[] names={"А   СВЯЗНОЙ","B   ШТУРМОВИК","C   ПЕРЕХВАТЧИК","D   ПРИЗМА"};
        foreach(var (label,angle,top) in new[]{("front",.0,.07),("quarter",.54,.12),("side",1.33,.16),("rear",3.62,.16),("optics",.49,.08),("flight",.54,.08)})
        {
            bool head=label=="optics",air=label=="flight";
            var frame=new Frame(new(),default,0,0){Flames=new()};
            void R(int x,int y,int w,int h,int c)=>PortHud.Box(frame.Polygons,x-800,450-y-h,w,h,c);
            void T(int x,int y,string text,int scale,int c)=>frame.Labels.Add(new(new V(x-800,450-y,90),text,scale,c));
            V cam=new V(Math.Sin(angle),Math.Cos(angle),top).Unit;
            R(0,0,1600,900,0x0C1928);
            T(38,59,"КОЛЛЕКТИВ",28,0x75FCE0);
            T(303,59,head?"ОПТИЧЕСКИЕ БЛОКИ":air?"РЕАКТИВНЫЙ РАНЕЦ":"КОРПУСА ПЕХОТЫ",24,0xD5E2E9);
            T(1369,59,"ПЕРЕХВАТ",24,0x83ADB3);
            int count=air?3:4,w=1560/count;
            for(int j=0;j<count;j++)
            {
                int i=air?2:j;
                int[] widths=air?new[]{520,520,520}:head?new[]{390,390,390,390}:new[]{302,400,496,362};
                w=widths[j];
                int x=20+widths.Take(j).Sum()+w/2;
                R(x-w/2+6,91,w-12,685,0xC2CECD);
                for(int k=1;k<11;k++)R(x-w/2+6,91+62*k,w-12,1,0xBAC6C5);
                T(x-w/2+37,834,air?new[]{"ОТРЫВ","ТЯГА","СНИЖЕНИЕ"}[j]:names[i],23,0xDCEDEE);
                if(air)cam=new V(Math.Sin(angle+j*1.76),Math.Cos(angle+j*1.76),j==1?-.22:.1).Unit;
                var actor=new ActorView(11,new V(0,0,64),true,0,0,false)
                {
                    Life=100,Carry=air&&j==0?0:1,Suit=i,Class=i==2?Specialty.Heavy:i==1?Specialty.Assault:Specialty.None,
                    Kit=i==2?"cyclone":i==3?"knife":i==0?"glock":"ak47",PodMask=i==2?3:0,Thrust=air,EdgeTime=j*.17
                };
                var mesh=WorldArt.Soldier(actor,cam*215+new V(0,0,38),null).ToArray();
                var across=cam.Cross(new V(0,0,1)).Unit;
                var vertical=across.Cross(cam);
                double scale=air?5.08:head?15.6:label=="side"?5.31:6.51;
                V Project(V q)=>new V(-across.Dot(q),vertical.Dot(q),0)*scale;
                var art=mesh.Select(p=>new ScreenPolygon(Array.ConvertAll(p.Points,Project),p.Color){Finish=p.Finish,Opacity=p.Opacity,FireLayer=p.FireLayer}).ToArray();
                var body=art.Where(p=>p.Opacity!=0&&p.FireLayer>=0).ToArray();
                double left=body.Min(p=>p.Points.Min(q=>q.X)),right=body.Max(p=>p.Points.Max(q=>q.X));
                double bottom=body.Min(p=>p.Points.Min(q=>q.Y));
                if(art.Length<160||art.SelectMany(p=>p.Points).Any(p=>!double.IsFinite(p.X+p.Y)))
                    throw new InvalidOperationException(label+" invalid mesh for "+names[i]);
                report.WriteLine($"Collective {label} {names[i]} / {art.Length} patches");
                var shift=head?Project(new V(0,0,65)):new V((left+right)*.5,bottom,0);
                for(int k=0;k<art.Length;k++)
                {
                    var q=art[k];
                    V Screen(V v)=>v-shift+new V(0,head?62:air?-160:-266,0);
                    V Point(V v)=>Screen(Project(v))+new V(x-800,0,0);
                    int layer=mesh[k].Exhaust is {} jet?jet.Add(frame.Flames,Point(jet.Mouth),Point(jet.Tail),Point(jet.Width)):q.FireLayer;
                    var row=Array.ConvertAll(q.Points,Screen);
                    row=WorldArt.Clip(row,v=>v.X+w*.5-6);row=WorldArt.Clip(row,v=>w*.5-6-v.X);
                    row=WorldArt.Clip(row,v=>v.Y+326);row=WorldArt.Clip(row,v=>359-v.Y);
                    if(row.Length>=3)frame.Polygons.Add(new(Array.ConvertAll(row,v=>v+new V(x-800,0,0)),q.Color){Finish=q.Finish,Opacity=q.Opacity,FireLayer=layer});
                }
            }
            save("chassis-"+label,frame);
        }
    }
}
