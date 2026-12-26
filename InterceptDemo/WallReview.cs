namespace CadDustLab;

// Replay the same camera and snapshot twice. A wall may change the polygon
// count but never the final raster. No interactive window or player input.
internal static class WallReview
{
    internal static void Run(string folder)
    {
        Directory.CreateDirectory(folder);
        using var rows=new StreamWriter(Path.Combine(folder,"walls.tsv"));
        rows.WriteLine("map\tframe\twidth\tdetail\thidden\tbefore\tafter");
        const int pitch=1920;
        var a=new int[pitch*1080];var b=new int[a.Length];
        var raster=new BandRaster();
        foreach(var map in new[]{ArenaDefinition.Port,ArenaDefinition.Glacier})
        {
            var scene=Scene.Load(map);
            var game=new Combat(scene,true,null,16044);
            var player=new Player(scene);
            game.RestartRound(player,true);
            game.SetBotCount(127,player);
            int total=0;
            var display=new DisplayProjection();
            for(int i=0;i<96;i++)
            {
                for(int tick=0;tick<(i==0?360:19);tick++)game.Advance(player,default,.025);
                double yaw=1.54+.7*Math.Sin(.39*i);
                var view=(i%4) switch
                {
                    0=>new CameraPose(Strongholds.Rear(false)+new V(-420,22,121),yaw,-.143),
                    1=>new CameraPose(Strongholds.Rear(true)+new V(340,120,-2),-yaw,-.027),
                    2=>new CameraPose(new V(469,373,188),yaw,-.27),
                    _=>new CameraPose(new V(1564,450,98),-yaw,-.13)
                };
                var state=game.ViewState() with {Field=Orders.Empty,Menu=-1,Dead=false,Score=false,PlayerEye=view.Eye,PlayerYaw=view.Yaw};
                int width=i%3==0?1280:1920,height=width*9/16;
                bool fine=scene.DetailedLinework=i%7<2;
                int Render(bool skip,int[] buffer)
                {
                    scene.HideBehindWalls=skip;
                    var frame=display.Draw(scene,game.Time,view,state);
                    raster.Draw(frame,buffer,width,height,0,0,width/1600f,fine,true);
                    return frame.Polygons.Count;
                }
                int before=Render(false,a),after=Render(true,b);
                int hidden=scene.HiddenLastFrame;
                total+=hidden;
                bool same=a.AsSpan(0,width*height).SequenceEqual(b.AsSpan(0,width*height));
                rows.WriteLine($"{(map.Snow?"snow":"port")}\t{i}\t{width}\t{fine}\t{hidden}\t{before}\t{after}");
                if(!same)throw new InvalidOperationException($"Wall cull changed pixels: {map.Snow}, {i}, {hidden} hidden");
            }
            if(total<16)throw new InvalidOperationException("Insufficient occlusion samples.");
        }
    }
}
