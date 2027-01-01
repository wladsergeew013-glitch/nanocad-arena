namespace CadDustLab;
internal sealed partial class GameWindow
{
    private static void ReviewColumn(Action<string,Frame> save,TextWriter report)
    {
        void Require(bool good,string note)
        {
            if(!good)throw new InvalidOperationException("Column / "+note);
            report.WriteLine("OK   "+note);
        }
        foreach(var lang in new[]{UiLanguage.Russian,UiLanguage.English})
        {
            var gallery=new ModelGallery(lang);
            gallery.Press('2');
            Require(gallery.Hit(115,662)=='L',"visible fleet comparison / "+lang);
            string prefix=lang==UiLanguage.Russian?"port-":"port-en-";
            save(prefix+"gallery",gallery.Draw(.25));
            gallery.Press(gallery.Hit(115,662));
            V eye=default;
            for(int i=0;i<4;i++)
            {
                int key=gallery.Hit(78+302*i,45);
                Require(key=='1'+i,"group "+i+" / "+lang);
                gallery.Press(key);
                var a=gallery.Draw(.25);
                Require(a.Polygons.Count>450&&a.Labels.Count>=12&&a.Camera.Z<74,"infantry height "+i);
                save(prefix+i+"-ground",a);eye=a.Camera;
                gallery.Press(gallery.Hit(90,840));
                var b=gallery.Draw(.25);
                Require(b.Camera.Z-eye.Z>200,"overhead "+i);
                save(prefix+i+"-bay",b);
                gallery.Press(gallery.Hit(439,838));
            }
            gallery.Drag(170,117);
            gallery.Press(KeyActions.PreviousWeapon);
            var moved=gallery.Draw(.25);
            Require((moved.Camera-eye).Length>70,"pan, zoom");
            gallery.Press('R');
            Require((gallery.Draw(.25).Camera-eye).Length<.01,"reset");
            Require(gallery.Press(27)&&gallery.Hit(115,662)=='L',"return to selection");
            gallery.Press(gallery.Hit(140,365));gallery.Press(gallery.Hit(140,640));
            gallery.Press(8);
            foreach(bool east in new[]{false,true})
            {
                if(east)gallery.Press('T');
                string title=Titan.Name(east,lang);
                var shot=gallery.Draw(.4);
                Require(shot.Labels.Any(l=>l.Text.Contains(title))&&shot.Polygons.Count>520,"showcase "+title);
                save(prefix+(east?"ct":"t")+"-showroom",shot);
                gallery.Press('X');
                Require(gallery.Hit(90,840)=='F',"quick street view");
                gallery.Press(27);
                gallery.Drag(208,-79);
                Require(gallery.Draw(.6).Polygons.Count>520,"rotate");
                gallery.Press('R');
                gallery.Press('C');gallery.Press('V');gallery.Press('Q');gallery.Press('Q');
                var paint=gallery.Draw(.4);
                Require(paint.Labels.Any(l=>l.Text.Contains(title,StringComparison.OrdinalIgnoreCase))&&paint.Polygons.Count>380,"paint "+title);
                save(prefix+(east?"ct":"t")+"-lacquer",paint);
                gallery.Press(27);
            }
        }
        foreach(int type in new[]{Titan.Rampart,Titan.Colossus,2})
        {
            foreach(bool east in new[]{false,true})
            {
                if(Titan.Is(type)&&type!=Titan.Model(east))continue;
                var shell=WorldArt.Vehicle(new V(680,0,64),east,type,default,.2,0,19,
                    Strongholds.Scale(type),equipment:Titan.Is(type)?Titan.Outfitting:default);
                var pts=shell.SelectMany(p=>p.Points).ToArray();
                var height=(pts.Max(p=>p.Z)-pts.Min(p=>p.Z))/36;
                report.WriteLine($"Height {type} / {height:F2} m");
                if(Titan.Is(type))Require(Math.Abs(height-(east?14.1:6))<.055,"physical height");
            }
        }
    }
}