using System.Security.Cryptography;

namespace CadDustLab;

// Compare complete frames, including vertex/face order and labels. Do not retain
// projections past a second Draw on the same display buffer.
internal static class ProjectionCheck
{
    internal static int Run()
    {
        int cases=0;
        // A transparent plume must not delete the scene underneath it.
        static ScreenPolygon Quad(int r,int id,byte opacity)=>new(new V[]{new(-r,-r,0),new(r,-r,0),new(r,r,0),new(-r,r,0)},0,id){Opacity=opacity};
        var tiles=new Frame(Enumerable.Range(0,164).Select(i=>Quad(14,i,255)).ToList(),default,0,0);
        tiles.Polygons.Add(Quad(144,164,92));
        if(OpaqueTiles.Cull(tiles).Polygons.Count!=165)throw new Exception("Glass hides background");
        tiles.Polygons.Add(Quad(200,165,255));
        if(OpaqueTiles.Cull(tiles).Polygons.Count>=165)throw new Exception("Opaque culling disabled");
        var floor=DraftGeometry.Build(new[]{new DraftFace(0,Quad(720,0,255).Points,new V(0,0,1),"dock",
            new[]{1d,0,0,0},new[]{0d,1,0,0})});
        if(floor[0].Length!=0)throw new Exception("Grid visible on ground");
        foreach(var arena in new[]{ArenaDefinition.Port,ArenaDefinition.Glacier,ArenaDefinition.Foundry})
        {
            var scene=Scene.Load(arena);
            var game=new Combat(scene,true);
            var player=new Player(scene);
            game.RestartRound(player);
            if(!arena.Demolition)game.SetBotCount(127,player);
            for(int i=0;i<360;i++)game.Advance(player,default,.025);
            var buffers=new[]{new DisplayProjection(),new DisplayProjection()};
            string? held=null;
            Frame? old=null;
            VectorBatch? pending=null;
            VectorBatch? previous=null;
            var aggregate=new List<string>();
            for(int i=0;i<16;i++)
            {
                game.Advance(player,default,.025);
                var view=game.ViewPose(player);
                var state=game.ViewState();
                if(!arena.Demolition)
                {
                    if(state.Actors.Length<120)throw new Exception("Test formation is missing");
                    if(i%4==0)view=new(Strongholds.Rear(false)+new V(-460,35,126),1.595+(i-6)*.03,-.198);
                    else if(i%4!=3)
                    {
                        var actor=state.Actors[(i*13)%state.Actors.Length];
                        double yaw=i*.51;
                        var offset=new V(Math.Sin(yaw),Math.Cos(yaw),0)*(i%4==1?54:14);
                        view=new(actor.Eye-offset,yaw,-.14);
                    }
                    // Exercise different scratch usage on consecutive views.
                    if(i%3==0)
                        state=state with{Actors=state.Actors.Take(32).Select((a,k)=>(k%3) switch
                        {
                            0=>a with{Fall=.57,FallAge=.31},
                            1=>a with{Veil=.38},
                            _=>a
                        }).ToArray()};
                }
                scene.DetailedLinework=i%5==1;
                scene.GroupModels=false;
                var reference=scene.Render(game.Time,view,state);
                string expected=Signature(reference);
                scene.GroupModels=true;
                var frame=buffers[i%2].Draw(scene,game.Time,view,state);
                var packed=buffers[i%2].Pack(frame);
                var owned=VectorBatch.Build(reference);
                Compare(owned,packed);
                if(pending!=null)Compare(previous!,pending);
                pending=packed;previous=owned;
                string actual=Signature(frame);
                if(expected!=actual||Signature(reference)!=expected)throw new Exception($"Projection differs: {i}, {expected} -> {actual}");
                if(old!=null&&held!=Signature(old))throw new Exception("A new projection overwrote a pending frame");
                old=frame;held=actual;aggregate.Add(actual);cases++;
            }
            Console.WriteLine($"{(arena.Demolition?"foundry":arena.Snow?"snow":"port")} {Convert.ToHexString(SHA256.HashData(System.Text.Encoding.ASCII.GetBytes(string.Concat(aggregate))))}");
        }
        Console.WriteLine($"Projection OK: {cases} views");
        return 0;
    }

    private static void Compare(VectorBatch expected,VectorBatch batch)
    {
        if(expected.Chunks.Length!=batch.Chunks.Length)throw new Exception("Different vector chunk count");
        for(int i=0;i<batch.Chunks.Length;i++)
        {
            var a=expected.Chunks[i];var b=batch.Chunks[i];
            if(!a.Vertices.AsSpan().SequenceEqual(b.Vertices)||!a.Faces.AsSpan().SequenceEqual(b.Faces)||
               !a.Colors.AsSpan().SequenceEqual(b.Colors))throw new Exception($"Overwritten vector packet {i}");
        }
    }

    private static string Signature(Frame frame)
    {
        using var buffer=new MemoryStream(4*1024*1024);
        using var writer=new BinaryWriter(buffer);
        void Point(V p){writer.Write(p.X);writer.Write(p.Y);writer.Write(p.Z);}
        void Shape(V[] points){writer.Write(points.Length);foreach(var p in points)Point(p);}
        Point(frame.Camera);writer.Write(frame.VisibleFaces);writer.Write(frame.VisiblePatches);
        writer.Write(frame.Polygons.Count);
        foreach(var p in frame.Polygons){writer.Write(p.Color);writer.Write(p.FaceId);Shape(p.Points);}
        writer.Write(frame.Labels.Count);
        foreach(var label in frame.Labels){Point(label.Position);writer.Write(label.Text);writer.Write(label.Height);writer.Write(label.Color);}
        writer.Write(frame.Strokes.Count);
        foreach(var s in frame.Strokes){writer.Write(s.Closed);writer.Write(s.Color);writer.Write(s.Weight);Shape(s.Points);}
        return Convert.ToHexString(SHA256.HashData(buffer.GetBuffer().AsSpan(0,(int)buffer.Length)));
    }
}
