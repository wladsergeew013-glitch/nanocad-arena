namespace CadDustLab;

// A separate scene keeps the lobby, the current match and its journal untouched.
// Distances use the same world units as the port. No per-model framing here.
internal sealed class PortColumn
{
    private readonly Scene street=Scene.Load(ArenaDefinition.Port);
    private readonly CombatSnapshot empty;
    private readonly UiLanguage language;
    private static readonly V Up=new(0,0,1),Front=new V(1,1,0).Unit,Side=Up.Cross(Front);
    private static readonly V Lot=new(1284,-1256,64.03);
    private int group;
    private bool high;
    private double height,offset,zoom=1;
    private V Ground(double x,double y=0)
    {
        V p=Lot+Side*x+Front*y;
        return p with{Z=street.RoadLevel(p)};
    }
    internal PortColumn(UiLanguage lang)
    {
        language=lang;
        var models=new Combat(street,true,new CombatPreferences(9,1,4,10,Team.T,language,false));
        empty=models.ColumnBackground(new Player(street));
        street.HideInterface=true;
    }
    internal int Hit(double x,double y)
    {
        if(y>=18&&y<=77)
        {
            if(x>=1424&&x<1577)return 27;
            if(x>=26&&x<1234){int i=(int)((x-26)/302);return (x-26)%302<292?'1'+i:0;}
        }
        if(y>=817&&y<=880)
        {
            if(x>=26&&x<322)return 'F';
            if(x>=335&&x<560)return 'R';
        }
        return 0;
    }
    internal void Drag(double dx,double dy)
    {
        offset=Math.Clamp(offset-dx*.65*zoom,-535,535);
        height=Math.Clamp(height+dy*.6,0,305);
    }
    private void SetView(){height=high?245:0;offset=0;zoom=1;}
    internal void Press(int key)
    {
        if(key is >='1' and <='4'){group=key-'1';SetView();}
        else if(key is 0x25 or 0x27){group=(group+(key==0x25?3:1))%4;SetView();}
        else if(key=='F'){high=!high;SetView();}
        else if(key=='R'){high=false;SetView();}
        else if(key is 0x26 or 0x28 or KeyActions.PreviousWeapon or KeyActions.NextWeapon)
            zoom=Math.Clamp(zoom*(key is 0x26 or KeyActions.PreviousWeapon ? .9:1/.9),.43,1.04);
    }
    private string L(string ru,string en)=>language.Pick(ru,en);
    internal Frame Draw(double t,V? pointer,bool hud=true)
    {
        double distance=group switch{0=>706,1=>590,2=>674,_=>524};
        V eye=Ground(offset,distance*zoom)+Up*height;
        double raise=group switch{0=>133,1=>25,2=>143,_=>16};
        V aim=Ground(offset*.91)+Up*raise;
        V dir=(aim-eye).Unit;
        var camera=new CameraPose(eye,Math.Atan2(dir.X,dir.Y),Math.Asin(dir.Z));
        var units=new List<BaseView>(4);
        var people=new List<ActorView>(4);
        void Vehicle(int type,bool east,int x,double yaw,int y=0)
        {
            double course=Math.PI/4+yaw;
            Rig spec=Titan.Is(type)?Titan.Outfitting:Rig.Bastion(type,east)?Rig.StandardArms:default;
            units.Add(new(east,3,2,2,150,type,Ground(x,y),Combat.HullCapacity(type))
                {VehicleId=units.Count+1,Course=course,Azimuth=course,Travel=type==Titan.Colossus?11:0,Fitted=spec,Hand=1});
        }
        void Person(bool east,int armor,int x,int y=40,bool medic=false)
        {
            people.Add(new(people.Count+1,Ground(x,y),east,0,0,false)
            {
                Heading=Math.PI/4+(east?.28:-.24),Life=100,Carry=1,Suit=armor,
                Medic=medic,Engineer=armor==0&&!medic,
                Kit=armor==2?"cyclone":armor==0?"usp":armor==3?"knife":"ak47",
                Class=armor==3?Specialty.Prism:armor==2?Specialty.Heavy:armor==0?(medic?Specialty.Medic:Specialty.Engineer):Specialty.Assault
            });
        }
        if(group==0)
        {
            Vehicle(2,false,-535,.36);Vehicle(Titan.Rampart,false,-232,.37);
            Vehicle(Titan.Colossus,true,206,-.29);Vehicle(2,true,526,-.37);
            Person(false,1,-57);Person(true,1,16);Person(false,2,-420);Person(true,2,394);
        }
        else if(group==3)
        {
            Vehicle(1,false,-395,.45);Vehicle(1,true,395,-.45);
            for(int s=-1;s<=1;s+=2)
            {
                Person(s>0,s>0?3:0,s*246,15,s<0);Person(s>0,0,s*185,15);
                Person(s>0,1,s*117,15);Person(s>0,2,s*45,15);
            }
        }
        else
        {
            bool east=group==2;int s=east?1:-1;
            Vehicle(Titan.Model(east),east,-s*268,s*.55);Vehicle(2,east,s*106,s*.59);Vehicle(4,east,s*390,s*.39);
            Person(east,1,-s*49,28);Person(east,2,s*255,21);
        }
        var state=empty with{Time=19+t,Drive=default,Hidden=true,PlayerEye=eye,Notice="",Actors=people.ToArray(),
            OtherVehicles=units.ToArray(),PlayerYaw=camera.Yaw,ShoulderView=false};
        var frame=street.Render(state.Time,camera,state);
        if(!hud)return frame;
        int hover=pointer is {} p?Hit(p.X,p.Y):0;
        const int mint=0x70F4D3,white=0xEBF4FB,soft=0xB6CFDE,back=0x0B1A28,card=0x162E40;
        void Rect(int x,int y,int w,int h,int color)=>PortHud.Box(frame.Polygons,x-800,450-y-h,w,h,color);
        void Text(int x,int y,string text,int color=white,int size=20)=>frame.Labels.Add(new(new(x-800,450-y,90),text,size,color));
        string[] names={L("Обе армии","Both armies"),L("Доминион","Dominion"),L("Коллектив","Collective"),L("Лёгкая техника","Light vehicles")};
        for(int i=0;i<4;i++)
        {
            int x=26+i*302,c=i==group?mint:hover=='1'+i?white:soft;
            Rect(x,18,292,59,hover=='1'+i?0x25445B:back);
            if(i==group)Rect(x,73,292,4,c);
            Text(x+16,56,(i+1).ToString(),c);Text(x+62,56,names[i],c,22);
        }
        Rect(1424,18,152,59,back);Text(1440,56,L("Esc  Назад","Esc  Back"),hover==27?white:mint);
        Rect(26,817,296,63,hover=='F'?card:back);
        Text(44,857,high?L("F   С земли","F   Infantry view"):L("F   Вид сверху","F   Elevated view"),mint);
        Rect(335,817,225,63,hover=='R'?card:back);Text(355,857,L("R   Сбросить","R   Reset"),mint);
        Rect(574,817,1002,63,back);
        Text(594,855,L("ЛКМ   Камера     Колесо   Зум","Drag   Camera     Wheel   Zoom"),soft,18);
        Text(1026,855,group switch{
            0=>L("Исполин   6,0 м     Колосс   14,1 м","Behemoth   6.0 m     Colossus   14.1 m"),
            1=>L("Бастион    /    Танк    /    Исполин","Bastion    /    Tank    /    Behemoth"),
            2=>L("Колосс    /    Сота    /    Монолит","Colossus    /    Hive    /    Monolith"),
            _=>L("Багги    /    Пехота    /    Призма","Buggy    /    Infantry    /    Prism")},white,18);
        if(pointer is {} cursor)
        {
            var tip=new V(cursor.X-800,450-cursor.Y,0);
            frame.Polygons.Add(new(new[]{tip,tip+new V(7,-24,0),tip+new V(12,-13,0),tip+new V(23,-11,0)},white));
        }
        return frame;
    }
}
public sealed partial class Combat
{
    internal CombatSnapshot ColumnBackground(Player player)
    {
        RestartRound(player,true);
        Time=freezeEnds+17;Bots.Clear();home.Unit=rival.Unit=0;
        return Snapshot();
    }
}
