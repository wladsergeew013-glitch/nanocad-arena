namespace CadDustLab;

// The same upright badges appear on the board, command map and friendly nameplates.
internal static partial class MapIcons
{
    internal static string Title(Specialty role,UiLanguage lang)=>role switch{
        Specialty.Commander=>lang.Pick("Командир","Commander"),
        Specialty.Guard=>lang.Pick("Защитник","Guard"),
        Specialty.Medic=>lang.Pick("Медик","Medic"),
        Specialty.Mechanic=>lang.Pick("Механик","Mechanic"),
        Specialty.Engineer=>lang.Pick("Инженер","Engineer"),
        Specialty.Prism=>lang.Pick("Призма","Prism"),
        Specialty.Sniper=>lang.Pick("Снайпер","Sniper"),
        Specialty.Heavy=>lang.Pick("Тяжёлый","Heavy"),
        Specialty.Pilot=>lang.Pick("Пилот","Pilot"),
        Specialty.Partner=>lang.Pick("Напарник","Partner"),
        _=>lang.Pick("Штурмовик","Assault")};
    internal static int Tint(Specialty role)=>role switch{
        Specialty.Medic=>0x87F2AE,Specialty.Mechanic=>0x66F4DF,
        Specialty.Engineer=>0xFFCE65,Specialty.Guard=>0x83C5FF,
        Specialty.Pilot=>0x91CEFF,Specialty.Sniper=>0x7DEDDB,Specialty.Heavy=>0xFF9372,
        Specialty.Prism=>0xD5A5FF,Specialty.Commander or Specialty.Partner=>White,_=>0xBAD3E8};
    internal static void Badge(List<ScreenPolygon> list,V center,double r,Specialty role,bool selected=false)
    {
        if(role==Specialty.None)return;
        if(selected)Disc(list,center,r+4,Gold);
        int c=Tint(role);
        if(role is Specialty.Medic or Specialty.Mechanic)
        {
            Care(list,center,r,role==Specialty.Mechanic,c);
            return;
        }
        V P(double x,double y)=>center+new V(r*x,r*y,0);
        void Stroke(double x,double y,double u,double v,double width)=>
            DraftGeometry.AddLine(list,P(x,y),P(u,v),c,r*width);
        void Chevron(double y)
        {
            Stroke(-.68,y-.35,0,y+.04,.29);Stroke(0,y+.04,.68,y-.35,.29);
        }
        Disc(list,center,r+1.6,Ink);
        switch(role)
        {
            case Specialty.Commander:
                Chevron(.01);Chevron(.52);Stroke(-.31,-.66,.31,-.66,.24);break;
            case Specialty.Sniper:
                Disc(list,center,.58*r,c);Disc(list,center,.37*r,Ink);
                Stroke(0,-.8,0,.8,.17);Stroke(-.8,0,.8,0,.17);break;
            case Specialty.Heavy:
                for(int j=-1;j<=1;j++)Stroke(j*.42,-.45,j*.42,.45,.26);break;
            case Specialty.Pilot:
                Stroke(0,-.7,0,.68,.26);Stroke(-.78,-.2,0,.32,.28);Stroke(.78,-.2,0,.32,.28);
                Stroke(-.35,-.65,.35,-.65,.19);break;
            case Specialty.Partner:
                Disc(list,P(-.33,.23),r*.29,c);Disc(list,P(.33,.23),r*.29,c);
                Stroke(-.68,-.44,.68,-.44,.4);break;
            case Specialty.Guard:
                list.Add(new(new[]{P(-.65,.62),P(.65,.62),P(.56,-.34),P(0,-.8),P(-.56,-.34)},c));
                list.Add(new(new[]{P(0,.35),P(.39,.35),P(.31,-.19),P(0,-.47)},Ink));break;
            case Specialty.Prism:
                list.Add(new(new[]{P(-.8,0),P(0,.83),P(.8,0),P(0,-.83)},c));
                Disc(list,center,r*.31,Ink);break;
            case Specialty.Engineer:
                Stroke(-.59,-.60,.19,.28,.34);
                Stroke(-.31,.69,.65,-.11,.48);break;
            default:
                Chevron(.52);Stroke(0,.39,0,-.67,.33);break;
        }
    }
}
