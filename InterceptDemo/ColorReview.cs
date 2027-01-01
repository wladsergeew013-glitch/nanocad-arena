namespace CadDustLab;
internal sealed partial class GameWindow
{
    private static void ColorReview(string folder,Action<string,Frame> save,TextWriter report)
    {
        string dir=Path.Combine(folder,"uniform-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        string file=Path.Combine(dir,"colors.json");
        void Check(bool ok,string part)
        {
            if(!ok)throw new InvalidOperationException("uniform / "+part);
            report.WriteLine("Uniform / "+part);
        }
        try
        {
            ArmyPaint.Load(file);
            var menu=new ModelGallery(UiLanguage.Russian);
            Check(menu.Press(menu.Hit(1214,56))&&menu.Draw(0).Labels.Any(t=>t.Text=="РАСЦВЕТКА АРМИИ"),"visible gallery entry");
            menu.Press('3');menu.Press(39);menu.Press(27);
            Check(ArmyPaint.Active.Book==ArmyScheme.Default,"gallery cancel");
            var editor=new ArmyStudio(UiLanguage.Russian,false,true,file);
            void Click(double x,double y)=>editor.Press(editor.Hit(x,y));
            save("colors-stock",editor.Draw(null));
            Click(1303,687);Click(745,164);
            Check(editor.Draft.Dominion.Mask==15&&editor.Draft.Collective.Mask==0,"preset isolation");
            Click(1000,164);Click(1422,368);Click(1399,448);Click(1271,521);Click(1413,606);
            var paint=editor.Draft.Dominion.Plate;
            Check(paint is { Hue:335,Saturation:88,Value:62,Gloss:91 },"continuous sliders");
            editor.Press(37);
            Check(editor.Draft.Dominion.Plate.Gloss==90,"keyboard fine tuning");
            save("colors-heavy",editor.Draw(null));
            Click(1140,159);Click(970,273);
            editor.Press('Q');editor.Drag(-115,6);
            save("colors-assault",editor.Draw(null));
            Click(425,843);
            save("colors-tank",editor.Draw(null));
            editor.Press('E');
            save("colors-jet",editor.Draw(null));
            editor.Press('V');
            var before=editor.Draft.Dominion;
            Click(955,62);Click(1440,686);
            Check(editor.Draft.Dominion==before&&editor.Draft.Collective.Mask==15&&ArmyPaint.Active.Book==ArmyScheme.Default,"preview isolated");
            save("colors-collective",editor.Draw(null));
            editor.Press('V');editor.Press('E');editor.Press('R');
            save("colors-walker",editor.Draw(null));
            Click(1251,842);
            var book=editor.Draft;
            Check(File.Exists(file)&&ArmyScheme.Read(file)==book&&ArmyPaint.Active.Book==book,"write and apply");
            ArmyPaint.Load(file);
            int[] Tints(bool east,int armor,ArmyPaint.Rack palette,double side=36)
            {
                var actor=new ActorView(17,new V(0,0,64),east,0,0,false)
                {
                    Life=100,Suit=armor,Class=Specialty.Assault,Kit=armor==3?"knife":"galil",
                    PreviewPaint=palette
                };
                return WorldArt.Soldier(actor,new(side,161,63),null).Select(x=>x.Color).ToArray();
            }
            var plain=new ArmyPaint.Rack(ArmyScheme.Default);
            foreach(bool east in new[]{false,true})
            for(int armor=0;armor<(east?4:3);armor++)
            {
                var original=Tints(east,armor,plain);
                var actual=Tints(east,armor,ArmyPaint.Active);
                Check(original.Length==actual.Length&&original.Zip(actual).Count(pair=>pair.First!=pair.Second)>14,
                    "live color "+east+" / "+armor);
            }
            foreach(bool east in new[]{false,true})
            for(int chassis=1;chassis<=4;chassis++)
            {
                int[] HullColors(ArmyPaint.Rack? palette)=>WorldArt.Vehicle(new V(48,175,86),east,chassis,
                    default,Math.PI*.5,0,0,previewPaint:palette).Select(f=>f.Color).ToArray();
                var original=HullColors(plain);
                var actual=HullColors(null);
                Check(original.Length==actual.Length&&original.Zip(actual).Count(pair=>pair.First!=pair.Second)>14,
                    "live fleet "+east+" / "+chassis);
            }
            Check(!WorldArt.LeftFist(0).Select(p=>p.Color).SequenceEqual(
                WorldArt.LeftFist(0,ArmyPaint.Active.For(false)).Select(p=>p.Color)),"painted first-person glove");
            var matte=new ArmyPaint.Rack(book.Set(false,before.Change(0,before.Plate with{Gloss=0})));
            Check(!Tints(false,2,matte).SequenceEqual(Tints(false,2,ArmyPaint.Active)),"lacquer highlight");
            var coded=new ArmyStudio(UiLanguage.English,true,true,file);
            coded.Press('X');
            Check(coded.Draft.Collective.Mask==0&&coded.Draft.Dominion==before&&ArmyPaint.Active.Book==book,"factory one side");
            coded.Press('H');
            Check(coded.Draft==book,"undo");
            save("colors-en",coded.Draw(null));
            var broken=new ArmyStudio(UiLanguage.English,false,true,dir);
            broken.Press('X');broken.Press(13);
            Check(ArmyPaint.Active.Book==book&&!Directory.EnumerateFiles(dir,"*.tmp").Any(),"failed write preserves live colors");
            File.WriteAllText(file,"[]");
            Check(ArmyScheme.Read(file)==ArmyScheme.Default,"invalid save fallback");
            Check(!new ArmyScheme(1,before.Change(0,new(360,14,100,10)),book.Collective).Save(file),"reject invalid hue");
        }
        finally
        {
            ArmyPaint.Load(Path.Combine(dir,"missing"));
            if(File.Exists(file))File.Delete(file);
            Directory.Delete(dir);
        }
    }
}