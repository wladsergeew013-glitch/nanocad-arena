namespace CadDustLab;

internal static partial class PackScreen
{
    // Geometry is immutable after projection. Keep one subject per renderer,
    // just like the armory, and never write back into the gameplay mesh.
    private readonly record struct Pose(bool East,int Armor,int Blade,int Tool,Fitting Item);
    [ThreadStatic] private static (Pose Subject,ScreenPolygon[]? Shapes) profile;

    private static void Model(List<ScreenPolygon> list,PackView pack)
    {
        var set=pack.Loadout;bool east=set.East;
        int row=pack.Row;
        if(row==PackView.Utility&&pack.Tool<2)
        {
            WorldArt.CargoCard(list,pack.Tool==1?3:4,east,-66,86,3.55);
            return;
        }
        if(row<4&&set.Items[row].Id=="")
        {
            CommandScreen.Glyph(list,DeskGlyph.Locked,-66,86,Quiet,44);
            return;
        }
        int shown=row<4?row:set.Start;
        var item=shown==4||row==4?new Fitting("knife",0,set.KnifeFinish):set.Items[shown];
        int tool=row==PackView.Utility?pack.Tool:-1;
        var key=new Pose(east,row>=PackView.Suit?set.Suit:-1,set.Prism?set.Blade:-1,tool,item);
        if(profile.Shapes==null||profile.Subject!=key)
        {
            V sight=new V(-1,-.28,.22).Unit;
            ScreenPolygon[] art;
            if(row>=PackView.Suit)
            {
                sight=new V(.52,-1,.16).Unit;
                var actor=new ActorView(31,new V(0,0,64),east,0,0,false)
                {
                    Heading=-2.89,Kit=item.Id,Suit=set.Suit,Life=100,EdgeKit=set.Blade,Attachments=item.Parts,
                    Paint=item.Finish,Engineer=tool==2,Working=tool==2,WorkPhase=.4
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
        if(row==PackView.Utility)ToolHud.Icon(list,tool,111,125,34,Accent,Well,east);
    }
}
