namespace CadDustLab;

// The camera caches projections, not separate artwork. A change to a barrel,
// paint scheme, slide or optic reaches the gallery and both player views.
public static partial class ViewModels
{
    private sealed record Model(ScreenPolygon[] Panels,V Tip)
    {
        // The cached right-hand projection is also used by other windows.
        // Mirroring it in place would flip every subsequent view.
        private ScreenPolygon[]? mirrored;
        internal ScreenPolygon[] Left=>mirrored??=Panels.Select(Mirror).ToArray();
    }
    private static V Flip(V v)=>new(-v.X,v.Y,v.Z);
    private static ScreenPolygon Mirror(ScreenPolygon panel)
    {
        var points=new V[panel.Points.Length];
        for(int i=0;i<points.Length;i++)points[i]=Flip(panel.Points[points.Length-i-1]);
        return panel with{Points=points};
    }
    private static void MirrorFrom(List<ScreenPolygon> shapes,int first)
    {
        for(int i=first;i<shapes.Count;i++)shapes[i]=Mirror(shapes[i]);
    }
    private readonly record struct Pose(string Id,int Paint,bool Machine,bool Ads,Module AddOns,bool Launcher,WeaponMotion Motion,int Lift=0,int Grip=0,bool Powered=false,ArmyPaint? Scheme=null);
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<Pose,Model> Models=new();
    private static readonly System.Collections.Concurrent.ConcurrentQueue<Pose> Order=new();

    private static Model Render(Pose pose)
    {
        if(Models.TryGetValue(pose,out var cached))return cached;
        var panels=WorldArt.FirstPerson(WeaponMesh.Resolve(pose.Id),pose.Paint,pose.Machine,pose.Ads,pose.AddOns,
            pose.Launcher,pose.Motion,out var tip,pose.Lift,pose.Grip,pose.Powered,pose.Scheme);
        var fresh=new Model(panels,tip);
        if(Models.TryAdd(pose,fresh))
        {
            Order.Enqueue(pose);
            while(Models.Count>224&&Order.TryDequeue(out var old))Models.TryRemove(old,out _);
        }
        return fresh;
    }
    private static Model Select(CombatSnapshot g)
    {
        double u=Math.Clamp(g.Shift,0,1);
        u=u*u*(3-2*u);
        int grip=(g.Modules&Module.Arc)==0?0:(int)Math.Round((g.ArcMode?u:1-u)*16);
        return Render(new(g.Weapon.Id,Math.Clamp(g.Front.Paint,0,3),!g.Bomb.Enabled&&g.PlayerTeam==Team.CT,g.Scoped,
            g.Modules&Mounts.Visible,g.ArcMode,WeaponMotion.At(g.Weapon,g.Time,g.Recoil),
            g.Weapon.Id=="icebreaker"?(int)Math.Clamp(Math.Round(g.Calls.Optic.Raise*18/.78),0,18):0,grip,(g.Arm.Active||g.Turbines.Fitted)&&g.Weapon.Category==5,
            g.Bomb.Enabled?null:ArmyPaint.Active.For(g.PlayerTeam==Team.CT)));
    }
    public static void WarmUp()
    {
        foreach(var w in Combat.Catalog)
            Render(new(w.Id,0,false,false,Module.None,false,default));
    }

    internal static void AddPanel(List<ScreenPolygon> output,ScreenPolygon panel)
    {
        int cut=0;
        var points=panel.Points;
        foreach(var p in points)cut|=(p.Y<-450?1:p.Y>450?2:0)|(p.X<-800?4:p.X>800?8:0);
        if(cut==0){output.Add(panel);return;}
        if((cut&1)!=0)points=WorldArt.Clip(points,p=>p.Y+450);
        if((cut&2)!=0&&points.Length>=3)points=WorldArt.Clip(points,p=>450-p.Y);
        if((cut&4)!=0&&points.Length>=3)points=WorldArt.Clip(points,p=>p.X+800);
        if((cut&8)!=0&&points.Length>=3)points=WorldArt.Clip(points,p=>800-p.X);
        if(points.Length>=3)output.Add(panel with{Points=points});
    }

    internal static void DrawLauncher(List<ScreenPolygon> shapes,CombatSnapshot game)
    {
        Draw(shapes,game with{Weapon=WeaponMesh.Icebreaker,Modules=Module.None,ArcMode=false,Scoped=false,
            Hidden=false,Flash=game.Flash&&game.Calls.Discard>0,Recoil=game.Calls.Discard>0?game.Recoil:0,
            MoveSpeed=game.MoveSpeed*(1-game.Calls.Optic.Raise),Reload=game.Calls.Discard*.5,Shift=0,Front=game.Front with{Paint=0}});
    }
    public static void Draw(List<ScreenPolygon> shapes,CombatSnapshot game)
    {
        if(!game.Dead&&game.BeltGrenades.Active){WorldArt.PalmGrenade(shapes,game);return;}
        if(!game.Dead&&game.Tools.InHand){DrawDevice(shapes,game);return;}
        if(game.Dead || game.Hidden || (game.Scoped && Optics.FullScreen(game.Weapon,game.Modules)))return;
        OffHand(shapes,game);
        DrawGun(shapes,game);
    }
    private static void DrawGun(List<ScreenPolygon> shapes,CombatSnapshot game)
    {
        int start=shapes.Count;
        if(game.Pilot.Suit==3||game.Weapon.Id=="knife"&&Armory.Machine(game))
        {
            WorldArt.EdgeView(shapes,game);
            if(game.LeftHanded)MirrorFrom(shapes,start);
            return;
        }
        var model=Select(game);
        var pose=Position(game);
        double shift=(game.Modules&Module.Arc)!=0&&game.Shift is >0 and <1?Math.Sin(game.Shift*Math.PI):0;
        var tip=pose.Move(model.Tip);
        if(game.Weapon.Shape!="knife")Flare(shapes,game,tip);
        if(shift==0&&pose.Static)
        {
            if(game.LeftHanded)MirrorFrom(shapes,start);
            foreach(var panel in game.LeftHanded?model.Left:model.Panels)AddPanel(shapes,panel);
            start=shapes.Count;
            Eject(shapes,game,tip);
            if(game.LeftHanded)MirrorFrom(shapes,start);
            return;
        }
        if(game.LeftHanded)MirrorFrom(shapes,start);
        for(int index=0;index<model.Panels.Length;index++)
        {
            var panel=model.Panels[index];
            // A small dip follows the offhand shifting between the two grips.
            V offset=new V(-8*shift,-13*shift,0);
            var points=new V[panel.Points.Length];
            for(int i=0;i<points.Length;i++)
                points[i]=game.LeftHanded?Flip(pose.Move(panel.Points[points.Length-1-i])+offset):pose.Move(panel.Points[i])+offset;
            AddPanel(shapes,panel with{Points=points});
        }
        start=shapes.Count;
        Eject(shapes,game,tip);
        if(game.LeftHanded)MirrorFrom(shapes,start);
    }
}
