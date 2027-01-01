namespace CadDustLab;
internal sealed partial class GameWindow
{
    // Project the same posed mesh as a live world vehicle. Both sides of the
    // sheet use identical lighting and paint, including the selectable sockets.
    private static void ArmorReview(Action<string,Frame> save,TextWriter report)
    {
        ReviewColumn(save,report);
        SuperheavyReview(save,report);
        void Pair(string key,string title,bool east,int unit,string[] captions,Rig[] fits,double[] angles,double rise,double movement=0,int other=0)
        {
            var frame=new Frame(new(),default,0,0){Flames=new()};
            void R(int x,int y,int w,int h,int c)=>PortHud.Box(frame.Polygons,x-800,450-y-h,w,h,c);
            void T(int x,int y,string text,int scale,int c)=>frame.Labels.Add(new(new V(x-800,450-y,90),text,scale,c));
            R(0,0,1600,900,0x0C1928);
            T(38,59,east?"КОЛЛЕКТИВ":"ДОМИНИОН",28,east?0x75FCE0:0xFF9953);
            T(303,59,title,25,0xD5E2E9);
            T(1369,59,"ПЕРЕХВАТ",24,0x83ADB3);
            for(int j=0;j<2;j++)
            {
                double angle=angles[j];
                var cam=new V(Math.Cos(angle),Math.Sin(angle),rise).Unit;
                var across=cam.Cross(new V(0,0,1)).Unit;
                var vertical=across.Cross(cam);
                V Project(V q)=>new V(-across.Dot(q),vertical.Dot(q),0);
                int left=24+j*783;
                R(left,90,769,686,0xC2CECD);
                T(left+16,832,captions[j],25,0xDCE9EE);
                int chassis=j==1&&other>0?other:unit;
                var mesh=WorldArt.Vehicle(cam*500,east,chassis,default,0,movement,0,equipment:fits[j],tagSockets:true).ToArray();
                var points=mesh.SelectMany(p=>p.Points).Select(Project).ToArray();
                if(points.Length<320||points.Any(p=>!double.IsFinite(p.X+p.Y))||
                    (Rig.Bastion(unit,east)&&!(mesh.Any(p=>p.FaceId==1)&&mesh.Any(p=>p.FaceId==2))))
                    throw new InvalidOperationException(key+" invalid armour geometry");
                double x0=points.Min(p=>p.X),x1=points.Max(p=>p.X),y0=points.Min(p=>p.Y),y1=points.Max(p=>p.Y);
                double scale=Math.Min(711/(x1-x0),630/(y1-y0));
                if(other!=0)scale=Math.Min(scale,5.08*Strongholds.Scale(chassis)/1.96);
                var centre=new V((x0+x1)*.5,(y0+y1)*.5,0);
                V Screen(V q)=>(Project(q)-centre)*scale+new V(left-415.5,17,0);
                foreach(var p in mesh)
                {
                    int layer=p.Exhaust is {} jet?jet.Add(frame.Flames,Screen(jet.Mouth),Screen(jet.Tail),Screen(jet.Width)):p.FireLayer;
                    frame.Polygons.Add(new(Array.ConvertAll(p.Points,Screen),p.Color){Finish=p.Finish,Opacity=p.Opacity,FireLayer=layer});
                }
                report.WriteLine($"{title} / {captions[j]} / {mesh.Length} patches");
            }
            save(key,frame);
        }
        Rig Main(int kind)=>default(Rig) with{Main=new(kind,1)};
        Pair("hive","СОТА   /   ПАРНЫЕ МОДУЛИ",true,2,["K2   ИГЛЫ","K7   РАЗРЯД"],[Main(0),Main(2)],[-.66,.74],.27);
        Pair("hive-alt","СОТА   /   ПАРНЫЕ МОДУЛИ",true,2,["K4   ВИХРЬ","K8   ВЕЕР"],[Main(1),Main(3)],[-1.02,.52],.33,16);
        Pair("gravity","ГРАВИМАШИНЫ",true,1,["ПРИЗМА   /   РАЗВЕДКА","МОНОЛИТ   /   ГРАВИТАНК"],[Main(0),Main(2)],[-.72,-.72],.66,0,4);
        Pair("gravity-back","МОНОЛИТ",true,4,["ПРОТИВ ПЕХОТЫ","ПРОТИВ БРОНИ"],[Main(1),Main(2)],[2.25,-.49],.38);
        Pair("carrier","МОДУЛЬНАЯ ПЛАТФОРМА",false,2,["D12   СПАРЕННАЯ","C9   ПРОТИВ БРОНИ"],[Main(0),Main(2)],[-.67,.79],.41);
        Pair("carrier-rear","МОДУЛЬНАЯ ПЛАТФОРМА",false,2,["ОСКОЛОЧНАЯ","P8   ПРОТИВ АВИАЦИИ"],[Main(1),Main(3)],[.85,-2.36],.45,22);
        Pair("rampart","ИСПОЛИН   /   СВЕРХТЯЖЁЛЫЙ ТАНК",false,Titan.Rampart,["СПАРЕННАЯ «ГРОМ»","БОРТОВЫЕ АВТОПУШКИ"],[default,default],[-.81,2.38],.48,10);
        Pair("rampart-low","ИСПОЛИН",false,Titan.Rampart,["ЛОБОВАЯ БРОНЯ","ХОДОВАЯ"],[default,default],[.26,-1.34],.24);
        Pair("spire","КОЛОСС   /   ПЛАЗМЕННОЕ ЯДРО",true,Titan.Colossus,["ДВА ЛАЗЕРА","ОПОРНЫЙ УЗЕЛ"],[default,default],[-.56,2.38],.23,11);
        Pair("spire-side","КОЛОСС",true,Titan.Colossus,["СПЕРЕДИ","ПРОФИЛЬ"],[default,default],[.03,-1.27],.11);
        var a=Rig.StandardArms;
        var b=a with{Left=new(2,2),Right=new(2,2)};
        Pair("bastion-quarter","БАСТИОН",false,4,["ПУЛЕМЁТ   /   СИЛОВАЯ КЛЕШНЯ","ДВЕ ПУШКИ"],[a,b],[-.65,.45],.24);
        Pair("bastion-rear","БАСТИОН",false,4,["СБОКУ","СЗАДИ"],[a,b],[-1.42,3.8],.39,14);
    }
}
