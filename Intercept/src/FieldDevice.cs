namespace CadDustLab;

internal static partial class WorldArt
{
    // Aim the same working end in the inspection view, in-hand and on engineers.
    internal static ScreenPolygon[] KitModel(bool east,int slot,bool denied,out V tip,bool treating=false)
    {
        const int recess=0x12212E,steel=0x96B3C4,ceramic=0xC2D7DE;
        int trim=east?0x218687:0xEF8939,shell=east?0x254858:0x344D68;
        int light=denied?0xFF684E:east?0x67FFDB:0xFFCD56;
        V f=new V(-.54,1,-.155).Unit,r=f.Cross(Z).Unit,up=r.Cross(f);
        V grip=east?new(19.65,31.5,-14.5):new(16.8,31.5,-14.93);
        V P(double d,double z=0,double x=0)=>grip+f*d+up*z+r*x;
        var m=new Mesh(default,-6115,pivot:grip);
        if(east)
        {
            V elbow=new(24,12,-23),link=P(-.8,-.25);
            var axis=link-elbow;
            m.Bevel(elbow,link,r,5,4,shell,.8);
            m.Bevel(elbow+axis*.38,elbow+axis*.86,r,4.7,4.3,steel,.8);
            m.Bevel(elbow+axis*.77,elbow+axis*.83,r,4.21,3.8,light);
            m.Round(link-r*4,link+r*4,f,3.17,3.15,recess,.95,true);
            m.Part(link,link+up*4,r,2.4,1.6,ceramic);
        }
        else
        {
            // Match the sloped handgrip. The pads curl around its inner
            // face, leaving a gap above the battery for the little finger.
            var glove=new GripFrame(P(.13,.21,-.37),(up+f*.23).Unit,(f-up*.23).Unit,r);
            V wrist=glove.Wrist,elbow=new(26,12,-21);
            m.Round(elbow,wrist,r,5,4.65,shell,.77,true);
            var forearm=wrist-elbow;
            m.Round(elbow+forearm*.69,wrist,r,4.46,4.26,recess,.77,true);
            m.Round(elbow+forearm*.73,elbow+forearm*.83,r,4.53,4.31,trim,.94,true);
            Fist(m,glove,true);
            for(int j=0;j<4;j++)
            {
                double h=2.57-j*1.67;
                var a=glove.At(h,1.01,-2.14);
                var b=glove.At(h-.11,-.26,-2.57);
                m.Bevel(a,b,glove.I,.69-.036*j,.48,0x446482,.92);
                m.Bevel(b,b-glove.K*.46+r*.19,glove.I,.57,.42,0x2F4863,.84);
            }
            m.Round(glove.At(2.94,-3.15,-1.62),glove.At(2.54,-1.38,-2.34),glove.I,1.01,1.12,0x35526F,.88,true);
            m.Bevel(glove.At(2.59,-1.67,-3.19),glove.At(1.63,-1.14,-3.06),glove.K,.59,.22,0x7890A2,.85);
        }
        var tool=new Gear(m,east?P(6.7,2.38):P(1.64,3.42),f*(-1),up,east?.61:.66,2);
        V contact=treating?tool.DressingHead(east):tool.Builder(east);
        if(!treating)tool.Status(east,slot,light);
        V Screen(V p)=>new(p.X*690/p.Y,p.Z*690/p.Y,0);
        tip=Screen(contact);
        var result=new List<ScreenPolygon>();
        foreach(var face in m.Sorted(true))
            result.Add(new(Array.ConvertAll(face.Points,Screen),face.Color,face.FaceId));
        return result.ToArray();
    }
}

public static partial class ViewModels
{
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<(bool East,int Slot,bool Blocked,bool Treating),Model> Devices=new();

    private static void DrawDevice(List<ScreenPolygon> list,CombatSnapshot game)
    {
        var tools=game.Tools;
        var model=Devices.GetOrAdd((game.Economy.Home.East,tools.Assembling?2:tools.Choice,tools.Placing&&tools.Issue.Length>0,(tools.Equipped||tools.Care!=null)&&tools.Choice==1),
            key=>new Model(WorldArt.KitModel(key.East,key.Slot,key.Blocked,out var tip,key.Treating),tip));
        int first=list.Count;
        bool welding=tools.Assembling||tools.Care!=null&&tools.Choice==2;
        double sweep=welding?Math.Sin(game.Time*9):0;
        var delta=welding?new V(-44+sweep*21,25+Math.Cos(game.Time*5)*17,0):
            tools.Care!=null?new V(-68,34+9*Math.Sin(game.Time*6),0):default;
        foreach(var panel in model.Panels)
        {
            if(delta==default)AddPanel(list,panel);
            else AddPanel(list,panel with{Points=Array.ConvertAll(panel.Points,p=>p+delta)});
        }
        if(tools.Care!=null&&!welding)
        {
            var tip=model.Tip+delta;
            for(int i=0;i<4;i++)
            {
                double age=(game.Time*1.35+i*.25)%1;
                V p=tip+new V(-12-74*age,-16+57*age+i*9,0);
                double w=Math.Sin(Math.PI*age)*5.5;
                PortHud.Box(list,p.X-w,p.Y-.31*w,2*w,.62*w,0x68F0D8);
                PortHud.Box(list,p.X-.31*w,p.Y-w,.62*w,2*w,0x68F0D8);
            }
        }
        if(welding)
        {
            var tip=model.Tip+delta;
            int heat=game.Economy.Home.East?0x72FFE7:0xFFBC55;
            for(int i=0;i<11;i++)
            {
                double age=(game.Time*3+i*.631)%1;
                V direction=new(-9-(i*37%86),31+(i*47%86),0);
                V p=tip+direction*age-new V(0,114*age*age,0);
                var edge=p+(direction-new V(0,228*age,0))*.084;
                AddPanel(list,new(new[]{p+new V(0,1.65,0),edge,p-new V(0,1.65,0)},age<.34?0xFDFFFF:heat));
            }
            double w=9+Math.Sin(game.Time*53)*4;
            AddPanel(list,new(new[]{tip+new V(-w*2,0,0),tip+new V(0,w,0),tip+new V(w,0,0),tip-new V(0,w,0)},0xE2FFFF));
        }
        if(game.LeftHanded)MirrorFrom(list,first);
    }
}
