namespace CadDustLab;

internal static partial class PackScreen
{
    // Geometry is immutable after projection. Keep one subject per renderer,
    // just like the armory, and never write back into the gameplay mesh.
    private readonly record struct Pose(bool East,int Armor,int Blade,Fitting Item,int Pods,ArmyPaint.Rack Palette);
    [ThreadStatic] private static (Pose Subject,ScreenPolygon[]? Shapes) profile;

    private static void Model(List<ScreenPolygon> list,PackView pack)
    {
        var set=pack.Loadout;bool east=set.East;
        int row=pack.Row;
        if(row is PackView.Utility or PackView.Grenades)
        {
            FieldPortrait(list,pack);
            return;
        }
        if(row<4&&set.Items[row].Id=="")
        {
            CommandScreen.Glyph(list,DeskGlyph.Locked,-66,86,Quiet,44);
            return;
        }
        int shown=row<4?row:set.Start;
        bool packView=row==PackView.Blade&&set.Jet;
        var item=shown==4||row==4&&!packView?new Fitting("knife",0,set.KnifeFinish):set.Items[shown];
        var key=new Pose(east,row>=PackView.Suit||packView?set.Suit:-1,set.Prism?set.Blade:-1,item,set.Pods,ArmyPaint.Active);
        if(profile.Shapes==null||profile.Subject!=key)
        {
            V sight=new V(-1,-.28,.22).Unit;
            ScreenPolygon[] art;
            if(row>=PackView.Suit||packView)
            {
                sight=packView?new V(.41,1,.26).Unit:new V(.52,-1,.16).Unit;
                var actor=new ActorView(31,new V(0,0,64),east,0,0,false)
                {
                    Heading=-2.89,Carry=1,Kit=item.Id,Suit=set.Suit,Life=100,EdgeKit=set.Blade,Attachments=item.Parts,
                    PodMask=set.Pods,Paint=item.Finish
                };
                art=KitArt.Profile(WorldArt.Soldier(actor,actor.Eye+sight*218,null),sight,464,268);
            }
            else
            {
                if(row==4&&east)sight=new V(-.41,-1,.05).Unit;
                var mesh=set.Prism?WorldArt.DisplayEdge(set.Blade,sight):
                    WorldArt.DisplayWeapon(item.Gun,sight*218,0,east,item.Finish,item.Parts);
                art=KitArt.Profile(mesh,sight,item.Gun.Category==1?378:514,222);
            }
            var anchor=new V(-66,86,0);
            foreach(var shape in art)
                for(int j=0;j<shape.Points.Length;j++)shape.Points[j]+=anchor;
            profile=(key,art);
        }
        list.AddRange(profile.Shapes);
    }
}
