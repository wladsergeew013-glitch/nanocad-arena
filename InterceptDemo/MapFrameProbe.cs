using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security.Cryptography;

namespace CadDustLab;

internal static class MapFrameProbe
{
    internal static void Run(string folder)
    {
        Directory.CreateDirectory(folder);
        using var timings=File.CreateText(Path.Combine(folder,"map-stages.tsv"));
        using var proof=File.CreateText(Path.Combine(folder,"map-proof.tsv"));
        timings.WriteLine("map\tframe\tpolygons\tlabels\tadvance\tproject\traster\tink\ttotal\talloc\tpack\tpackBytes");
        static long Now()=>Stopwatch.GetTimestamp();
        static double Ms(long v)=>v*1000d/Stopwatch.Frequency;
        using var vectors=File.CreateText(Path.Combine(folder,"map-vectors.tsv"));
        using var canvas=new Canvas();
        using var reference=new Canvas{SerialReference=true};
        int samples=0,width=0;
        void Resize(Size size){width=size.Width;canvas.Resize(size);reference.Resize(size);}
        void Verify(string key,Frame expected,Frame actual,VectorBatch batch,bool fine=false)
        {
            if(RenderProbe.Raw(expected)!=RenderProbe.Raw(actual)
                ||!expected.Labels.SequenceEqual(actual.Labels)
                ||RenderProbe.Signature(VectorBatch.Build(expected))!=RenderProbe.Signature(batch))
                throw new InvalidOperationException($"Map projection or vector mismatch at {key}");
            reference.Compose(expected,fine,null,null);
            if(!reference.ComposedPixels.SequenceEqual(canvas.ComposedPixels))
            {
                int i=0;
                while(reference.ComposedPixels[i]==canvas.ComposedPixels[i])i++;
                throw new InvalidOperationException($"Map pixels disagree at {key} ({i%width},{i/width}) " +
                    $"{reference.ComposedPixels[i]:X8} vs {canvas.ComposedPixels[i]:X8}");
            }
            samples++;
        }
        foreach(var map in new[]{ArenaDefinition.Glacier,ArenaDefinition.Port})
        {
            Resize(new(1280,720));
            string tag=map.Snow?"snow":"port";
            var scene=Scene.Load(map);
            var game=new Combat(scene,true);
            var player=new Player(scene);
            game.RestartRound(player);
            var display=new DisplayProjection();
            for(int i=0;i<FrameTrial.Total;i++)
            {
                long alloc=GC.GetAllocatedBytesForCurrentThread();
                long a=Now();
                game.Advance(player,FrameTrial.MapControls(i,game.MapOpen),FrameTrial.Step);
                var state=game.ViewState();
                long b=Now();
                var frame=display.Draw(scene,game.Time,player.Camera,state);
                long c=Now();
                canvas.Compose(frame,false,null,null);
                long d=canvas.RasterEnd,e=Now();
                long end=GC.GetAllocatedBytesForCurrentThread();
                alloc=end-alloc;
                var batch=display.Pack(frame);
                long f=Now(),packed=GC.GetAllocatedBytesForCurrentThread()-end;
                if(i<FrameTrial.Warmup)continue;
                timings.WriteLine(FormattableString.Invariant($"{tag}\t{i}\t{frame.Polygons.Count}\t{frame.Labels.Count}\t{Ms(b-a):F4}\t{Ms(c-b):F4}\t{Ms(d-c):F4}\t{Ms(e-d):F4}\t{Ms(e-a):F4}\t{alloc}\t{Ms(f-e):F4}\t{packed}"));
                if(i%13!=0)continue;
                vectors.WriteLine($"{tag} {i} {RenderProbe.Signature(batch)}");
                proof.WriteLine($"{tag} {i} {Convert.ToHexString(SHA256.HashData(MemoryMarshal.AsBytes(canvas.ComposedPixels)))}");
                Verify($"{tag} {i}",scene.Render(game.Time,player.Camera,state),frame,batch);
            }

            // Visit the actual tabs, then hold each scene still while changing
            // language, detail, the cursor over text and the viewport size.
            if(!game.MapOpen)game.Advance(player,new GameInput(Actions:new[]{(int)'M'}),FrameTrial.Step);
            var tabs=new[]{Desk.Map,Desk.Orders,Desk.Research,Desk.Build,Desk.HQ,Desk.Inventory};
            var snapshots=new List<CombatSnapshot>();
            foreach(var tab in tabs)
            {
                var d=new V(CommandScreen.TabCenter(tab),400,0)-game.ViewState().Front.Pointer;
                game.Advance(player,new GameInput(Dx:d.X,Dy:-d.Y,Fire:true){PointerScale=1},FrameTrial.Step);
                game.Advance(player,default,FrameTrial.Step);
                var state=game.ViewState();
                if(display.Draw(scene,game.Time,player.Camera,state).CaptionPage?.Tab!=tab)
                    throw new InvalidOperationException($"Missing {tab} tab in {tag}");
                snapshots.Add(state);
                if(tab==Desk.Map)
                {
                    for(int i=0;i<2;i++)
                    {
                        var toggle=new V(-615,337,0)-game.ViewState().Front.Pointer;
                        game.Advance(player,new GameInput(Dx:toggle.X,Dy:-toggle.Y,Fire:true){PointerScale=1},FrameTrial.Step);
                        game.Advance(player,default,FrameTrial.Step);
                        var wide=game.ViewState();
                        if(wide.Field.View.Expanded!=(i==0))throw new InvalidOperationException("Panel toggle "+tag);
                        if(i==0)snapshots.Add(wide);
                    }
                }
            }
            foreach(var size in new Size[]{new(1365,768),new(1366,768),new(1920,1080),new(992,812),
                                          new(2048,1024),new(2560,1440),new(1600,900),new(1280,720)})
            {
                Resize(size);
                foreach(var menu in snapshots)
                for(int i=0;i<8;i++)
                {
                    bool fine=i>=4;
                    var state=menu with{Language=fine?UiLanguage.English:UiLanguage.Russian,
                        Front=menu.Front with{Pointer=i%4==3?new V(-635,389,0):new V(120,12,0)}};
                    var frame=display.Draw(scene,menu.Time,player.Camera,state);
                    canvas.Compose(frame,fine,null,null);
                    Verify($"{tag} {size} {frame.CaptionPage} {i}",scene.Render(menu.Time,player.Camera,state),
                        frame,display.Pack(frame),fine);
                }
            }
        }
        Console.WriteLine($"Map render comparison complete. {samples} matching reference frames.");
    }
}
