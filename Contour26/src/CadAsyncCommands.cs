using System.Diagnostics;
using System.IO;
using System.Text.Json;
#if NANOCAD26
using HostMgd.ApplicationServices;
using HostMgd.EditorInput;
using Teigha.DatabaseServices;
using Teigha.Geometry;
using Teigha.GraphicsInterface;
using Teigha.Runtime;
using Teigha.Colors;
using Acad=HostMgd.ApplicationServices.Application;
using Polyline=Teigha.DatabaseServices.Polyline;
#else
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using Autodesk.AutoCAD.GraphicsInterface;
using Autodesk.AutoCAD.Runtime;
using Autodesk.AutoCAD.Colors;
using Acad=Autodesk.AutoCAD.ApplicationServices.Core.Application;
using Polyline=Autodesk.AutoCAD.DatabaseServices.Polyline;
#endif

namespace CadDustLab;
public class Commands
{
    private static Walk? walk;
    private static ArenaDefinition selected=ArenaDefinition.RelayYard;
    private const string CommandGroup="CONTOUR26";
    [CommandMethod(CommandGroup,"C26",CommandFlags.Modal)] public void LaunchGame()=>LaunchSelected(selected);
    [CommandMethod(CommandGroup,"C26COURT",CommandFlags.Modal)] public void LaunchCourt()=>LaunchSelected(ArenaDefinition.AmberCourt);
    [CommandMethod(CommandGroup,"C26STATS",CommandFlags.Modal)] public void Report()=>walk?.ReportToEditor();
    [CommandMethod(CommandGroup,"C26DETAIL",CommandFlags.Modal)] public void Details()=>walk?.ToggleDetails();
    [CommandMethod(CommandGroup,"C26MAP",CommandFlags.Modal)] public void ChooseMap()
    {
        var doc=GetModelDocument();
        if(doc is null)return;
        var options=new PromptKeywordOptions("\nКарта «Релейный узел» (Relay) или «Янтарный двор» (Court)");
        options.Keywords.Add(ArenaDefinition.RelayYard.Keyword);
        options.Keywords.Add(ArenaDefinition.AmberCourt.Keyword);
        options.Keywords.Default=selected.Keyword;
        options.AllowNone=true;
        var choice=doc.Editor.GetKeywords(options);
        if(choice.Status!=PromptStatus.OK&&choice.Status!=PromptStatus.None)return;
        var arena=selected;
        if(choice.Status==PromptStatus.OK)
        {
            arena=string.Equals(choice.StringResult,ArenaDefinition.AmberCourt.Keyword,StringComparison.OrdinalIgnoreCase)
                ?ArenaDefinition.AmberCourt:ArenaDefinition.RelayYard;
        }
        if(arena!=selected||walk is not {Disposed:false})Launch(doc,arena);
    }
    private static Document? GetModelDocument()
    {
        if(!HostCompatibility.Check())return null;
        var doc=Acad.DocumentManager.MdiActiveDocument;
        if(doc is null)return null;
        if(Convert.ToInt32(Acad.GetSystemVariable("TILEMODE"))!=1)
        {
            doc.Editor.WriteMessage("\nКонтур 26: перейдите на вкладку Модель и введите C26.\n");
            return null;
        }
        return doc;
    }
    private static void LaunchSelected(ArenaDefinition arena)
    {
        var doc=GetModelDocument();
        if(doc is not null)Launch(doc,arena);
    }
    private static void Launch(Document doc,ArenaDefinition arena)
    {
        try
        {
            var scene=Scene.Load(arena);
            scene.DetailedLinework=walk?.DetailedLinework??false;
            var preferences=walk?.Preferences;
            walk?.Dispose();walk=null;
            var next=new Walk(doc,scene,preferences,interactive:true,posted:true);
            next.Start();walk=next;selected=arena;
        }
        catch(System.Exception ex)
        {
            BestEffort.Run(()=>BestEffort.WriteLater(Path.Combine(HostCompatibility.LogDirectory,"startup.error.txt"),ex.ToString()));
            doc.Editor.WriteMessage("\nКонтур 26: "+ex.Message+". Журналы: %LOCALAPPDATA%/Contour26/logs.\n");
        }
    }
    [CommandMethod(CommandGroup,"C26STOP",CommandFlags.Modal)] public void Stop(){walk?.Dispose();walk=null;}
    [CommandMethod(CommandGroup,"C26GO",CommandFlags.Modal)] public void Start()
    {
        if(walk is {Disposed:false}){walk.Resume();return;}
        Acad.DocumentManager.MdiActiveDocument?.Editor.WriteMessage("\nКонтур 26: введите C26, затем нажмите F6 или введите C26GO.\n");
    }
}

// Every native wrapper is created, used and disposed on the CAD UI thread.
internal sealed class NativeBatch:IDisposable
{
    internal readonly Point3dCollection Points;
    internal readonly IntegerCollection Faces;
    internal readonly FaceData FaceData=new();
    internal readonly EdgeData EdgeData=new();
    internal NativeBatch(VectorChunk batch,FrameDiagnostics diagnostics)
    {
        var points=new Point3d[batch.Vertices.Length];
        using(diagnostics.Measure("convert_point_values"))
            for(int i=0;i<points.Length;i++){var p=batch.Vertices[i];points[i]=new(p.X,p.Y,p.Z);}
        using(diagnostics.Measure("native_collections")){Points=new Point3dCollection(points);Faces=new IntegerCollection(batch.Faces);}
        var colors=new EntityColor[batch.Colors.Length];
        using(diagnostics.Measure("native_colors"))
        {
            for(int i=0;i<colors.Length;i++){int c=batch.Colors[i];colors[i]=new((byte)(c>>16),(byte)(c>>8),(byte)c);}
            FaceData.SetTrueColors(colors);EdgeData.SetVisibility(new byte[batch.Colors.Length*3]);
        }
    }
    public void Dispose()=>Points.Dispose(); // Other batch fields are managed arrays/containers.
}
internal sealed class Painter:DrawableOverrule
{
    private readonly Polyline anchor;
    private readonly FrameDiagnostics diagnostics;
    private NativeBatch[] batches=Array.Empty<NativeBatch>();
    internal long DrawCalls;
    internal string HudText="";
    internal int HudSize=4;
    private ScreenLabel[] labels=Array.Empty<ScreenLabel>();
    private ScreenStroke[] strokes=Array.Empty<ScreenStroke>();
    private readonly Dictionary<double,TextStyle> fonts=new();
    private TextStyle Font(double height)
    {
        height=Math.Round(height*2)/2; // Bound the native font cache for scaled dynamic labels.
        if(fonts.TryGetValue(height,out var style))return style;
        string folder=Environment.GetFolderPath(Environment.SpecialFolder.Fonts);
        string file=Path.Combine(folder,"consola.ttf");
        style=new TextStyle{FileName=File.Exists(file)?file:"isocp.shx",TextSize=height,XScale=1};
        _=style.LoadStyleRec;fonts.Add(height,style);return style;
    }
    internal Painter(Polyline anchor,FrameDiagnostics diagnostics){this.anchor=anchor;this.diagnostics=diagnostics;SetCustomFilter();}
    internal void Replace(VectorBatch values)
    {
        var next=new List<NativeBatch>(values.Chunks.Length);
        try{using(diagnostics.Measure("native_convert_frame"))foreach(var chunk in values.Chunks)next.Add(new NativeBatch(chunk,diagnostics));}
        catch{foreach(var item in next)item.Dispose();throw;}
        var old=batches;batches=next.ToArray();using(diagnostics.Measure("native_dispose_frame"))foreach(var item in old)item.Dispose();
        labels=values.Labels;strokes=values.Strokes;
    }
    internal void Clear(){foreach(var item in batches)item.Dispose();batches=Array.Empty<NativeBatch>();foreach(var font in fonts.Values)font.Dispose();fonts.Clear();}
    public override bool IsApplicable(RXObject subject)=>subject.UnmanagedObject==anchor.UnmanagedObject;
    public override int SetAttributes(Drawable drawable,DrawableTraits traits)=>base.SetAttributes(drawable,traits)|
#if NANOCAD26
        (int)AttributesFlags.DrawableRegenDraw;
#else
        (int)DrawableAttributes.RegenDraw;
#endif
    public override bool WorldDraw(Drawable drawable,WorldDraw wd)
    {
        using var draw=diagnostics.Measure("world_draw");
        if(batches.Length==0)return true;
        wd.SubEntityTraits.FillType=FillType.FillAlways;
        using(diagnostics.Measure("geometry_shell_frame"))foreach(var batch in batches)wd.Geometry.Shell(batch.Points,batch.Faces,batch.EdgeData,batch.FaceData,null!,false);
        using(diagnostics.Measure("cad_text_tables"))
        {
            foreach(var stroke in strokes)
            {
                wd.SubEntityTraits.TrueColor=new EntityColor((byte)(stroke.Color>>16),(byte)(stroke.Color>>8),(byte)stroke.Color);
                wd.SubEntityTraits.LineWeight=(LineWeight)stroke.Weight;
                var source=stroke.Closed?stroke.Points.Concat(new[]{stroke.Points[0]}):stroke.Points;
                using var points=new Point3dCollection(source.Select(p=>new Point3d(p.X,p.Y,p.Z)).ToArray());
                wd.Geometry.Polyline(points,Vector3d.ZAxis,IntPtr.Zero);
            }
            wd.SubEntityTraits.LineWeight=LineWeight.LineWeight000;
            foreach(var label in labels)
            {
                wd.SubEntityTraits.TrueColor=new EntityColor((byte)(label.Color>>16),(byte)(label.Color>>8),(byte)label.Color);
                wd.Geometry.Text(new(label.Position.X,label.Position.Y,label.Position.Z),Vector3d.ZAxis,Vector3d.XAxis,label.Text,true,Font(label.Height));
            }
            if(HudText.Length>0)
            {
                wd.SubEntityTraits.TrueColor=new EntityColor(12,22,29);
                using var points=new Point3dCollection(new[]{new Point3d(-800,400,99),new Point3d(800,400,99),new Point3d(800,450,99),new Point3d(-800,450,99)});
                wd.Geometry.Polygon(points);wd.SubEntityTraits.TrueColor=new EntityColor(230,230,230);
                double size=18*Combat.InterfaceScale(HudSize);
                if(HudSize!=4)size=Math.Min(size,1540/Math.Max(1,HudText.Sum(c=>c>0x2e80?1.0:char.IsWhiteSpace(c)?.3:.55)));
                wd.Geometry.Text(new(-775,416,100),Vector3d.ZAxis,Vector3d.XAxis,HudText,true,Font(size));
            }
        }
        DrawCalls++;return true;
    }
}
internal sealed record RenderRequest(int Generation,double Time,CameraPose? Camera,long Stamp,CombatSnapshot? Combat=null);
internal sealed record PreparedFrame(RenderRequest Request,VectorBatch Batch,int Polygons,double BuildMs);

internal sealed class Walk:IDisposable
{
    // Only used if the host refuses removal. Keep those wrappers alive until
    // process exit; a finalizer must not free a drawable still held by AutoCAD.
    private static readonly List<(Polyline Anchor,Painter Painter)> retainedDrawables=new();
    private readonly Document doc;
    private readonly ViewTableRecord savedView;
    private readonly object? savedGrid,savedCursor,savedUcs,savedLineweight,savedCursorType,savedPickbox;
    private bool cursorSuppressed;
    private readonly Polyline anchor=new(4);
    private readonly Painter painter;
    private readonly Scene scene;
    private readonly FrameDiagnostics diagnostics;
    private readonly bool posted;
    private MessagePulse? pulse;
    private readonly Player? player;
    private Combat? combat;
    private readonly CameraSmoother camera=new();
    private InputCapture? input;
    private LatestWorker<RenderRequest,PreparedFrame>? worker;
    private readonly bool savedOverruling;
    private readonly IntegerCollection viewports=new();
    private readonly System.Windows.Forms.Timer timer=new(){Interval=8};
    private readonly Stopwatch clock=new();
    private readonly List<double> uiCosts=new(),buildCosts=new(),inputIntervals=new(),ages=new(),presentCosts=new();
    private readonly int[] initialGc={GC.CollectionCount(0),GC.CollectionCount(1),GC.CollectionCount(2)};
    private Task? reportTask;
    private double last,gameTime,lastReport,activeWallSeconds;
    private bool requestCapture,lastCaptured;
    private int frames,activeFrames,peak,generation;
    private bool disposed,finished,registered,added,inTick,refreshRequested;
    internal bool Disposed=>disposed;
    internal bool DetailedLinework=>scene.DetailedLinework;
    internal CombatPreferences? Preferences=>combat?.Preferences;
    private string DirectoryPath=>HostCompatibility.LogDirectory;
    internal Walk(Document document,Scene scene,CombatPreferences? preferences,bool interactive,bool posted)
    {
        this.posted=posted;diagnostics=new((posted?"pulse24-":"timer-")+(interactive?"play":"walk"));
        doc=document;savedView=doc.Editor.GetCurrentView();savedGrid=ReadCadSetting("GRIDMODE");
        savedCursor=ReadCadSetting("CURSORSIZE");savedUcs=ReadCadSetting("UCSICON");savedOverruling=Overrule.Overruling;
        savedLineweight=ReadCadSetting("LWDISPLAY");
        savedCursorType=ReadCadSetting("CURSORTYPE");savedPickbox=ReadCadSetting("PICKBOX");
        this.scene=scene;
        if(interactive){player=new Player(scene);combat=new Combat(scene,rounds:true,preferences);combat.RestartRound(player);}
        anchor.AddVertexAt(0,new(-800,-450),0,0,0);anchor.AddVertexAt(1,new(800,-450),0,0,0);
        anchor.AddVertexAt(2,new(800,450),0,0,0);anchor.AddVertexAt(3,new(-800,450),0,0,0);anchor.Closed=true;
        painter=new Painter(anchor,diagnostics);
    }
    private PreparedFrame Prepare(RenderRequest request)
    {
        long stamp=Stopwatch.GetTimestamp();Frame frame;
        using(diagnostics.Measure("scene_projection",false))frame=scene.Render(request.Time,request.Camera,request.Combat);
        VectorBatch batch;using(diagnostics.Measure("vector_pack",false))batch=VectorBatch.Build(frame);
        Volatile.Write(ref diagnostics.LatestPrepared,Stopwatch.GetTimestamp());
        return new(request,batch,frame.Polygons.Count,Compat.Elapsed(stamp).TotalMilliseconds);
    }
    internal void Start()
    {
        try
        {
            ResetGameView();
            SetCadSetting("GRIDMODE",savedGrid,0);SetCadSetting("CURSORSIZE",savedCursor,1);
            SetCadSetting("UCSICON",savedUcs,0);SetCadSetting("LWDISPLAY",savedLineweight,(short)1);
            Overrule.AddOverrule(RXObject.GetClass(typeof(Polyline)),painter,false);registered=true;Overrule.Overruling=true;
            painter.Replace(Prepare(new(0,0,player?.Camera,Stopwatch.GetTimestamp(),combat is null?null:combat.Snapshot() with{Paused=true})).Batch);
            if(combat is not null)
            {
                painter.HudText=scene.Arena.Hud(combat.Language,false);
                painter.HudSize=combat.InterfaceSize;
            }
            added=TransientManager.CurrentTransientManager.AddTransient(anchor,TransientDrawingMode.DirectShortTerm,129,viewports);
            if(!added)throw new InvalidOperationException("nanoCAD не принял временную геометрию.");
            worker=new(Prepare);timer.Tick+=Tick;
            Acad.DocumentManager.DocumentToBeDestroyed+=OnDocumentClosing;Acad.BeginQuit+=OnQuit;
#if NANOCAD26
            Acad.DocumentManager.DocumentToBeDeactivated+=OnDocumentClosing;
#else
            Acad.EnterModal+=OnModal;Acad.LeaveModal+=OnLeaveModal;
#endif
            if(player is not null)
            {
                input=new InputCapture(doc.Window.Handle){Diagnostics=diagnostics};requestCapture=false;
                doc.Editor.WriteMessage($"\nКонтур 26 — {scene.Arena.Name(UiLanguage.Russian)}. F6 или C26GO — играть, Esc или F6 — пауза. H — настройки, B — закупка, M — команда. C26MAP — карта, C26DETAIL — штриховка, C26STOP — выход.\n");
            }
            pulse=new(diagnostics,()=>Tick(null,EventArgs.Empty)){DrivesFrames=posted};
            clock.Start();if(!posted)timer.Start();doc.Editor.UpdateScreen();
        }
        catch{Dispose();throw;}
    }
    private void OnDocumentClosing(object sender,DocumentCollectionEventArgs e){if(e.Document==doc)Dispose();}
#if !NANOCAD26
    private void OnModal(object? sender,EventArgs e){if(input is not null){input.Suspended=true;input.Release("dialog opened");}}
    private void OnLeaveModal(object? sender,EventArgs e){if(input is not null)input.Suspended=false;}
#endif
    private void OnQuit(object? sender,EventArgs e)=>Dispose();
    internal void Resume(){if(!disposed&&input is not null)requestCapture=true;}
    internal void ToggleDetails()
    {
        if(disposed)return;
        scene.DetailedLinework=!scene.DetailedLinework;
        generation++;
        refreshRequested=true;
        doc.Editor.WriteMessage(scene.DetailedLinework?"\nКонтур 26: подробная штриховка.\n":"\nКонтур 26: быстрая отрисовка.\n");
    }
    private void Tick(object? sender,EventArgs args)
    {
        if(disposed||finished||inTick)return;
        inTick=true;
        bool measuringActive=input is null||input.Captured||requestCapture,saveAfterTick=false;
        diagnostics.BeginTick(measuringActive);
        long tickStamp=Stopwatch.GetTimestamp();
        try
        {
            using(diagnostics.Measure("document_check"))if(Acad.DocumentManager.MdiActiveDocument!=doc){Dispose();return;}
            double now=clock.Elapsed.TotalSeconds,elapsed=now-last,dt=Compat.Clamp(elapsed,0,.08);last=now;
#if NANOCAD26
            bool busy=!Acad.IsQuiescent;
            if(input is not null)
            {
                input.Suspended=busy;
                if(busy&&input.Captured)input.Release("nanoCAD is busy",interrupted:true);
            }
            if(busy)return;
#endif
            bool wasActive=input is null||input.Captured;
            if(wasActive){Sample(inputIntervals,elapsed*1000);activeWallSeconds+=elapsed;}
            if(requestCapture){requestCapture=false;input?.Capture();}
            bool changed=false,active=input is null;
            CameraPose? pose=null;
            if(input is not null&&player is not null)
            {
                GameInput keys;
                using(diagnostics.Measure("input_poll"))keys=input.Read();active=input.Captured;changed=lastCaptured!=active;
                if(changed){generation++;camera.Reset();lastCaptured=active;player.StopMotion();if(active)ResetGameView();SetGameCursor(active);}
                if(changed&&!active)saveAfterTick=true;
                if(active)
                {
                    using var movement=diagnostics.Measure("collision_camera");
                    bool choosingLanguage=combat?.LanguageMenuInput(keys)==true;
                    if(!choosingLanguage&&combat?.Menu!=Combat.SensitivityMenu&&keys.Actions?.Contains(0x74)==true){combat?.RestartRound(player,true);camera.Reset();generation++;}
                    if(!choosingLanguage&&combat is {Dead:false,MenuOpen:false})player.Look(keys.Dx*combat.MouseScale,keys.Dy*combat.MouseScale);
                    if(!choosingLanguage&&combat is {CanMove:true})
                    {
                        player.Move(scene,keys.Forward,keys.Strafe,keys.Walk,dt,combat.MaxSpeed,keys.Jump,keys.Duck);
                    }
                    else player.StopMotion();
                    int oldRound=combat?.RoundNumber??0;bool wasDead=combat?.Dead??false,wasDeathCamera=combat?.DeathScene.Active??false;
                    using(diagnostics.Measure("combat_simulation"))combat?.Step(dt,player,keys);
                    if(combat?.RoundNumber!=oldRound||combat?.Dead!=wasDead||combat?.DeathScene.Active!=wasDeathCamera){camera.Reset();generation++;}
                    input.MenuOpen=combat?.MenuOpen??false;gameTime+=dt;
                    pose=camera.Follow(combat?.RenderCamera(player)??player.Camera,dt);
                }
                string hud=scene.Arena.Hud(combat!.Language,active);
                if(painter.HudText!=hud||painter.HudSize!=combat.InterfaceSize){painter.HudText=hud;painter.HudSize=combat.InterfaceSize;changed=true;}
            }
            if(worker?.TakeError() is { } error)throw new InvalidOperationException("Frame preparation failed",error);
            // Paused overlay is built once on state transition, not every tick.
            if(active||changed||refreshRequested)worker?.Submit(new(generation,player is null?Math.Min(now,Scene.Duration):gameTime,pose??combat?.RenderCamera(player!),Stopwatch.GetTimestamp(),combat is null?null:combat.Snapshot() with{Paused=!active}));
            refreshRequested=false;
            var ready=worker?.Take();bool presented=false;
            if(ready is not null&&ready.Request.Generation==generation)
            {
                long stamp=Stopwatch.GetTimestamp();painter.Replace(ready.Batch);
                Present();
                if(active)
                {
                    activeFrames++;
                    Sample(presentCosts,Compat.Elapsed(stamp).TotalMilliseconds);
                    Sample(buildCosts,ready.BuildMs);Sample(ages,Compat.Elapsed(ready.Request.Stamp).TotalMilliseconds);
                }
                frames++;peak=Math.Max(peak,ready.Polygons);presented=true;
                if(player is null&&ready.Request.Time>=Scene.Duration)
                {
                    timer.Stop();if(pulse is not null)pulse.DrivesFrames=false;clock.Stop();worker?.Dispose();finished=true;Save("completed");
                }
            }
            if(changed&&!presented)Present();
            if(now-lastReport>=2){using(diagnostics.Measure("report_serialize"))ReportInput(false);lastReport=now;}
        }
        catch(System.Exception ex)
        {
            // Restore CAD first, even when logging, input release or one native
            // cleanup step fails. No path access is allowed to bypass Dispose.
            finished=true;Dispose();
            string failure=$"UTC {DateTime.UtcNow:O}; phase={diagnostics.CurrentPhase}; eye={player?.Eye}; crouched={player?.Crouched}; health={combat?.Health}; weapon={combat?.Weapon.Id}; round={combat?.RoundNumber}\n{ex}";
            BestEffort.Run(
                ()=>WriteLater(Path.Combine(DirectoryPath,"renderer.error.txt"),failure),
                ()=>WriteLater(Path.Combine(DirectoryPath,$"error-{DateTime.UtcNow:yyyyMMdd-HHmmss-fff}.txt"),failure),
                ()=>Save("error"),
                ()=>doc.Editor.WriteMessage("\n"+(combat?.Language??UiLanguage.English).Pick(
                    "Контур 26 остановлен из-за ошибки. Журнал: %LOCALAPPDATA%/Contour26/logs.",
                    "Contour 26 stopped after an error. Log: %LOCALAPPDATA%/Contour26/logs.")+"\n"));
        }
        finally
        {
            if(measuringActive){double ms=Compat.Elapsed(tickStamp).TotalMilliseconds;Sample(uiCosts,ms);diagnostics.Add("entire_active_callback",ms);}
            diagnostics.EndTick();inTick=false;
            if(saveAfterTick)Report();
        }
    }
    private void Present()
    {
        using(diagnostics.Measure("update_transient"))TransientManager.CurrentTransientManager.UpdateTransient(anchor,viewports);
        using(diagnostics.Measure("update_screen"))doc.Editor.UpdateScreen();
        input?.MaintainCursor();
    }
    private void ResetGameView()
    {
        // Refit the 1600x900 drawing after any pan/zoom/orbit performed while paused.
        // The initial view is restored when the game closes.
        using var view=doc.Editor.GetCurrentView();
        double aspect=view.Width/Math.Max(1,view.Height);
        if(aspect<=0)aspect=16.0/9;
        view.ViewDirection=Vector3d.ZAxis;view.Target=Point3d.Origin;view.CenterPoint=Point2d.Origin;
        view.ViewTwist=0;view.PerspectiveEnabled=false;view.Height=Math.Max(912,1620/aspect);view.Width=view.Height*aspect;
        doc.Editor.SetCurrentView(view);
    }
    private void SetGameCursor(bool active)
    {
        if(cursorSuppressed==active)return;cursorSuppressed=active;
        SetCadSetting("CURSORTYPE",savedCursorType,active?(short)1:savedCursorType);
        SetCadSetting("PICKBOX",savedPickbox,active?(short)0:savedPickbox);
        input?.RefreshNativeCursor();
        doc.Editor.UpdateScreen();
    }
    private static object? ReadCadSetting(string name)
    {
#if NANOCAD26
        return Acad.TryGetSystemVariable(name);
#else
        return Acad.GetSystemVariable(name);
#endif
    }
    private static void SetCadSetting(string name,object? original,object? value)
    {
#if NANOCAD26
        // Only change settings whose initial values this host can supply and restore.
        if(original is not null)Acad.SetSystemVariable(name,value);
#else
        Acad.SetSystemVariable(name,value);
#endif
    }
    internal void Report()=>BestEffort.Run(()=>diagnostics.Save(DirectoryPath));
    internal void ReportToEditor()
    {
        if(disposed)return;
        if(activeWallSeconds<=0||activeFrames==0)
        {
            doc.Editor.WriteMessage("\nКонтур 26: для замера сначала поиграйте, затем поставьте игру на паузу.\n");
            return;
        }
        doc.Editor.WriteMessage($"\nКонтур 26: отправлено {activeFrames/activeWallSeconds:F1} кадров/с за {activeWallSeconds:F1} с. "+
            $"P95 подготовки {P95(buildCosts):F2} мс, P95 передачи в CAD {P95(presentCosts):F2} мс. "+
            "Это частота отправки кадров. Журналы: %LOCALAPPDATA%/Contour26/logs.\n");
        Report();
    }
    private static void Sample(List<double> values,double value){if(values.Count>=8192)values.RemoveRange(0,4096);values.Add(value);}
    private static double P95(List<double> values)=>values.Count==0?0:values.OrderBy(x=>x).ElementAt((int)((values.Count-1)*.95));
    private static double Mean(List<double> values)=>values.Count==0?0:values.Average();
    private static double Max(List<double> values)=>values.Count==0?0:values.Max();
    private static Task WriteLater(string path,string text)=>BestEffort.WriteLater(path,text);
    private void ReportInput(bool final)
        =>BestEffort.Run(()=>CaptureInputReport(final));
    private void CaptureInputReport(bool final)
    {
        if(input is null||player is null)return;
        if(!final&&reportTask is {IsCompleted:false})return;
        string path=Path.Combine(DirectoryPath,"input-state.json");
        // Capture values on the UI thread; sorting metrics and JSON serialization run in the writer.
        var ui=uiCosts.ToArray();var builds=buildCosts.ToArray();var presents=presentCosts.ToArray();var intervals=inputIntervals.ToArray();var frameAges=ages.ToArray();
        var state=new{
            captured=input.Captured,reason=input.ReleaseReason,eye=player.Eye,yaw=player.Yaw,pitch=player.Pitch,
            distanceMoved=player.DistanceMoved,blockedSteps=player.BlockedSteps,input.MovementPresses,input.MouseSamples,
            input.EscapeCount,input.CaptureCount,input.MouseDistance,frames,seconds=clock.Elapsed.TotalSeconds,
            coalesced=worker?.Coalesced,completed=worker?.Completed,
            weapon=combat?.Weapon.Id,ammo=combat?.Ammo,reserve=combat?.Reserve,money=combat?.Money,health=combat?.Health,armor=combat?.Armor,kills=combat?.Kills,shots=combat?.Shots,hits=combat?.Hits,buyMenu=combat?.Menu,
            difficulty=combat?.Difficulty,round=combat?.RoundNumber,fov=combat?.Fov,drops=combat?.Drops.Count,spectator=combat is {Dead:true}?combat.Observer.Mode.ToString():"alive",
            player.Grounded,player.Crouched,player.JumpCount,player.CrouchCount,player.Speed,player.VerticalSpeed,input.ScorePresses
            ,inputStats=input.InputStats()
        };
        var previous=reportTask;
        reportTask=Task.Run(async()=>
        {
            if(previous is not null)try{await previous;}catch(System.Exception){} // A failed older report cannot poison later writes.
            BestEffort.Run(()=>
            {
            double Percentile(double[] values){Array.Sort(values);return values.Length==0?0:values[(int)((values.Length-1)*.95)];}
            string text=JsonSerializer.Serialize(new{
                state.captured,state.reason,state.eye,state.yaw,state.pitch,state.distanceMoved,state.blockedSteps,
                state.MovementPresses,state.MouseSamples,state.EscapeCount,state.CaptureCount,state.MouseDistance,state.frames,state.seconds,
                uiP95Ms=Percentile(ui),prepareP95Ms=Percentile(builds),presentP95Ms=Percentile(presents),inputIntervalP95Ms=Percentile(intervals),
                frameAgeP95Ms=Percentile(frameAges),state.coalesced,state.completed,state.weapon,state.ammo,state.reserve,state.money,state.health,state.armor,state.kills,state.shots,state.hits,state.buyMenu,
                state.difficulty,state.round,state.fov,state.drops,state.spectator,
                state.Grounded,state.Crouched,state.JumpCount,state.CrouchCount,state.Speed,state.VerticalSpeed,state.ScorePresses
                ,state.inputStats
            },new JsonSerializerOptions{WriteIndented=true});
            BestEffort.WriteText(path,text);
            });
        });
    }
    private void Save(string status)
        =>BestEffort.Run(()=>CaptureResults(status));
    private void CaptureResults(string status)
    {
        diagnostics.Save(DirectoryPath);
        string text=JsonSerializer.Serialize(new{
            status,seconds=clock.Elapsed.TotalSeconds,frames,activeFrames,activeSeconds=activeWallSeconds,activeUpdatesPerSecond=activeFrames/Math.Max(.001,activeWallSeconds),
            worldDrawCalls=painter.DrawCalls,sourceFaces=scene.FaceCount,sourceMarks=scene.DrawingMarkCount,peakVisiblePolygons=peak,
            meanUiMs=Mean(uiCosts),p95UiMs=P95(uiCosts),maxUiMs=Max(uiCosts),meanPrepareMs=Mean(buildCosts),p95PrepareMs=P95(buildCosts),maxPrepareMs=Max(buildCosts),
            p95PresentMs=P95(presentCosts),p95InputIntervalMs=P95(inputIntervals),maxInputIntervalMs=Max(inputIntervals),p95FrameAgeMs=P95(ages),
            coalescedRequests=worker?.Coalesced,completedFrames=worker?.Completed,
            gcCollections=new[]{GC.CollectionCount(0)-initialGc[0],GC.CollectionCount(1)-initialGc[1],GC.CollectionCount(2)-initialGc[2]},
            note="UI callback/submission timings, not presented FPS. One background calculation, latest pending camera, one completed frame. Native CAD calls remain on UI thread."
        },new JsonSerializerOptions{WriteIndented=true});
        WriteLater(Path.Combine(DirectoryPath,"renderer-results.json"),text);
    }
    public void Dispose()
    {
        if(disposed)return;disposed=true;
        bool activeDocument=false;
        var failures=BestEffort.Run(
            ()=>pulse?.Dispose(),()=>input?.Dispose(),()=>timer.Stop(),()=>timer.Dispose(),()=>clock.Stop(),()=>worker?.Dispose(),
            ()=>Acad.DocumentManager.DocumentToBeDestroyed-=OnDocumentClosing,()=>Acad.BeginQuit-=OnQuit,
#if NANOCAD26
            ()=>Acad.DocumentManager.DocumentToBeDeactivated-=OnDocumentClosing,
#else
            ()=>Acad.EnterModal-=OnModal,()=>Acad.LeaveModal-=OnLeaveModal,
#endif
            ()=>{if(added){if(!TransientManager.CurrentTransientManager.EraseTransient(anchor,viewports))throw new InvalidOperationException("AutoCAD could not remove the transient drawable");added=false;}},
            ()=>{if(registered){Overrule.RemoveOverrule(RXObject.GetClass(typeof(Polyline)),painter);registered=false;}},
            // Do not free objects still referenced by a failed native removal.
            ()=>{if(!added&&!registered)painter.Clear();},
            ()=>{if(!added&&!registered)painter.Dispose();},
            ()=>{if(!added&&!registered)anchor.Dispose();},
            ()=>{if(!savedOverruling)Overrule.Overruling=false;},
            ()=>activeDocument=Acad.DocumentManager.MdiActiveDocument==doc,
            ()=>{if(activeDocument)doc.Editor.SetCurrentView(savedView);},
            ()=>{if(activeDocument)SetCadSetting("GRIDMODE",savedGrid,savedGrid);},
            ()=>{if(activeDocument)SetCadSetting("UCSICON",savedUcs,savedUcs);},
            ()=>SetCadSetting("CURSORTYPE",savedCursorType,savedCursorType),()=>SetCadSetting("PICKBOX",savedPickbox,savedPickbox),
            ()=>SetCadSetting("CURSORSIZE",savedCursor,savedCursor),()=>SetCadSetting("LWDISPLAY",savedLineweight,savedLineweight),
            ()=>{if(activeDocument)doc.Editor.UpdateScreen();},()=>savedView.Dispose());
        if(added||registered)retainedDrawables.Add((anchor,painter));
        // All optional reports run only after restoration has been attempted.
        BestEffort.Run(()=>ReportInput(true),()=>{if(!finished)Save("stopped");},
            ()=>{if(failures.Length>0)WriteLater(Path.Combine(DirectoryPath,"cleanup.error.txt"),string.Join("\n",failures.Select(e=>e.ToString())));});
    }
}
