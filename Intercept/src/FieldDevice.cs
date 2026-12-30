namespace CadDustLab;

internal static partial class WorldArt
{
    // The operator's handheld controller doubles as a welder. The two
    // outriggers and the short central nozzle match the world-space rig.
    internal static ScreenPolygon[] KitModel(bool east,int slot,bool denied,out V tip)
    {
        const int recess=0x12212E,steel=0x96B3C4,ceramic=0xC2D7DE;
        int trim=east?0x218687:0xEF8939,shell=east?0x254858:0x344D68;
        int light=denied?0xFF684E:east?0x67FFDB:0xFFCD56;
        V f=new V(-.54,1,-.155).Unit,r=f.Cross(Z).Unit,up=r.Cross(f);
        V grip=new(17.2,28,-13.2);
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
            var glove=new GripFrame(grip,up,f,r);
            V wrist=glove.Wrist,elbow=new(26,12,-21);
            m.Round(elbow,wrist,r,5,4.65,shell,.77,true);
            var forearm=wrist-elbow;
            m.Round(elbow+forearm*.69,wrist,r,4.46,4.26,recess,.77,true);
            m.Round(elbow+forearm*.73,elbow+forearm*.83,r,4.53,4.31,trim,.94,true);
            m.Bevel(P(0,-4),P(0,5),r,1.36,1.83,recess);
            Fist(m,glove,true);
        }
        m.Bevel(P(-3,4.98),P(6.6,4.98),r,3.86,2.63,recess,.93);
        m.Bevel(P(-1.32,5.17),P(5.2,5.17),r,4,2.76,trim,.99);
        m.Bevel(P(-2.87,5.38),P(-1.54,5.38),r,3.96,2.59,shell);
        m.Bevel(P(-3.16,5.32),P(-2.92,5.32),r,3.41,2.01,steel);
        m.Bevel(P(-3.28,5.32),P(-3.12,5.32),r,3.11,1.8,recess);
        // No lettering on the housing: the same glyph survives left-handed play.
        void Segment(double x,double z,double endX,double endZ,double w)=>
            m.Part(P(-3.35,z+5.25,x),P(-3.35,endZ+5.25,endX),f,.08,w,light);
        if(slot==1){Segment(-1.1,0,1.1,0,.32);Segment(0,-1.08,0,1.08,.32);}
        else if(slot==0)for(int i=-1;i<=1;i++)Segment(i,-1,i,.98,.28);
        else
        {
            Segment(-1,-1,.42,.42,.26);
            Segment(-.33,1.06,1.1,-.38,.36);
        }
        for(int i=0;i<4;i++)
        {
            double at=-.8+1.35*i;
            m.Part(P(at,7.99),P(at+.86,7.99),r,2.18,.16,recess);
            m.Part(P(at,8.15),P(at+.86,8.15),r,1.76,.08,i==3?steel:light);
        }
        for(int s=-1;s<=1;s+=2)
        {
            m.Bevel(P(-.3,5.1,s*3.86),P(5,5.1,s*3.86),up,1.48,.51,shell,.87);
            m.Round(P(4.3,5.1,s*3.6),P(4.3,5.1,s*4.68),f,1.31,1.31,steel,.93,true);
            m.Round(P(4.3,5.1,s*4.67),P(4.3,5.1,s*4.86),f,.78,.78,recess);
            m.Bevel(P(5,5.1,s*4.04),P(13,5.1,s*2.15),up,.82,.59,steel,.77);
            m.Part(P(8,5.86,s*3.35),P(12,5.72,s*2.45),up,.12,.43,trim);
            m.Bevel(P(12.85,5.1,s*2.17),P(16.42,5.1,s*1.32),up,.73,.6,shell,.62);
            m.Part(P(15.74,5.1,s*1.48),P(16.62,5.1,s*1.31),up,.41,.42,light);
        }
        m.Round(P(6,5.1),P(13,5.1),r,2.57,2.57,recess,.52,true);
        m.Round(P(6.4,5.1),P(9.34,5.1),r,2.61,2.61,shell,.84,true);
        m.Round(P(9.31,5.1),P(11.4,5.1),r,2.01,2.01,light,.8,true);
        m.Round(P(11.43,5.1),P(14.98,5.1),r,1.87,1.87,steel,.35,true);
        V Screen(V p)=>new(p.X*690/p.Y,p.Z*690/p.Y,0);
        tip=Screen(P(16.75,5.1));
        var result=new List<ScreenPolygon>();
        foreach(var face in m.Sorted(true))
            result.Add(new(Array.ConvertAll(face.Points,Screen),face.Color,face.FaceId));
        return result.ToArray();
    }
}

public static partial class ViewModels
{
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<(bool East,int Slot,bool Blocked),Model> Devices=new();

    private static void DrawDevice(List<ScreenPolygon> list,CombatSnapshot game)
    {
        var tools=game.Tools;
        var model=Devices.GetOrAdd((game.Economy.Home.East,tools.Assembling?2:tools.Choice,tools.Placing&&tools.Issue.Length>0),
            key=>new Model(WorldArt.KitModel(key.East,key.Slot,key.Blocked,out var tip),tip));
        int first=list.Count;
        double sweep=tools.Assembling?Math.Sin(game.Time*9):0;
        var delta=tools.Assembling?new V(-44+sweep*21,25+Math.Cos(game.Time*5)*17,0):default;
        foreach(var panel in model.Panels)
        {
            if(delta==default)AddPanel(list,panel);
            else AddPanel(list,panel with{Points=Array.ConvertAll(panel.Points,p=>p+delta)});
        }
        if(tools.Assembling)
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
