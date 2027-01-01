using System.Diagnostics;
using System.IO;
using System.Text.Json;
#if NANOCAD26
using static CadDustLab.CadSettings;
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
    private static CadMatchForm? window;
    private static Document? owner;
    private static void Closing(object sender,DocumentCollectionEventArgs e)
    {
        if(e.Document==owner)CloseWindow();
    }
    private static void Quit(object? sender,EventArgs e)=>CloseWindow();
    private static void Detach(object? sender,EventArgs e)
    {
        if(sender!=window)return;
        window=null;owner=null;
        Acad.BeginQuit-=Quit;
        Acad.DocumentManager.DocumentToBeDestroyed-=Closing;
    }
    private static void CloseWindow()
    {
        if(window is not {} existing)return;
        Detach(existing,EventArgs.Empty);
        existing.Dispose();
    }
    private static void Write(Document doc,string text)=>
        BestEffort.Run(()=>doc.Editor.WriteMessage("\n"+text+"\n"));
    private static bool ToModel(Document doc,MatchPlan plan)
    {
        try
        {
            if(Acad.DocumentManager.MdiActiveDocument!=doc||!Acad.IsQuiescent||
                Convert.ToInt32(Acad.GetSystemVariable("TILEMODE"))!=1)
            {
                Write(doc,"Перехват / выберите исходный чертёж, завершите команду и откройте «Модель».");
                return false;
            }
            var next=new Walk(doc,Scene.Load(plan.Map),plan.TeamSettings,interactive:true,posted:true,benchmark:false);
            try{next.ApplySetup(plan);next.Start();}
            catch{next.Dispose();throw;}
            walk=next;
            MatchPreset.Save(plan);
            if(!CadDisplay.Set(false))Write(doc,"Не удалось сохранить режим запуска.");
            next.Resume();
            return true;
        }
        catch(System.Exception ex){Write(doc,"Перехват / "+ex.Message);return false;}
    }
    internal static bool ToWindow(Document doc,MatchPlan draft,bool setup=false,bool remember=true)
    {
        CadMatchForm? fresh=null;
        try
        {
            walk?.SaveKit();
            window?.SaveKit();
            fresh=new CadMatchForm(draft,setup,p=>ToModel(doc,p),s=>Write(doc,s));
            walk?.Dispose();walk=null;CloseWindow();
            owner=doc;window=fresh;
            fresh.Disposed+=Detach;
            Acad.BeginQuit+=Quit;
            Acad.DocumentManager.DocumentToBeDestroyed+=Closing;
            fresh.Show();
            if(remember)
            {
                MatchPreset.Save(draft);
                if(!CadDisplay.Set(true))Write(doc,"Не удалось сохранить режим запуска.");
            }
            Write(doc,"Перехват / отдельное окно. F4 — меню, F6 — пауза, ICSTOP — закрыть.");
            return true;
        }
        catch(System.Exception ex)
        {
            fresh?.Dispose();
            Write(doc,"Перехват / "+ex.Message);
            return false;
        }
    }
    private const string CommandGroup="INTERCEPT";
    [CommandMethod(CommandGroup,"ICPLAY",CommandFlags.Modal)]
    public void LaunchGame()
    {
        var doc=GetModelDocument();
        if(doc is not null)Launch(doc,ArenaDefinition.Port);
    }
    [CommandMethod(CommandGroup,"ICBENCH",CommandFlags.Modal)]
    public void Benchmark()
    {
        var doc=GetModelDocument(true);
        if(doc is null)return;
        if(window!=null||walk is {Disposed:false})
        {
            doc.Editor.WriteMessage("\nСначала завершите текущую игру командой ICSTOP.\n");
            return;
        }
        string? map=Environment.GetEnvironmentVariable("INTERCEPT_BENCH_MAP");

        Launch(doc,map=="Snow"?ArenaDefinition.Glacier:map=="Foundry"?ArenaDefinition.Foundry:ArenaDefinition.Port,true);
    }
    [CommandMethod(CommandGroup,"ICSNOW",CommandFlags.Modal)]
    public void Snow()
    {
        if(GetModelDocument() is {} doc)Launch(doc,ArenaDefinition.Glacier);
    }
    [CommandMethod(CommandGroup,"ICMENU",CommandFlags.Modal)]
    public void Menu()
    {
        if(GetModelDocument() is not {} doc)return;
        if(window!=null){window.Edit();return;}
        bool first=walk is not {Disposed:false};
        if(first)Launch(doc,ArenaDefinition.Port,setup:true);
        walk?.OpenSetup(first);
    }
    [CommandMethod(CommandGroup,"ICBOMB",CommandFlags.Modal)]
    public void LaunchBomb()
    {
        var doc=GetModelDocument();
        if(doc is not null)Launch(doc,ArenaDefinition.Foundry);
    }
    [CommandMethod(CommandGroup,"ICLAN",CommandFlags.Modal)] public void Room()
    {
        if(GetModelDocument() is not {} doc)return;
        if(walk is not {Disposed:false}&&window==null)Launch(doc,ArenaDefinition.Port);
        if(window!=null){window.Room();return;}
        walk?.Room();
    }
    [CommandMethod(CommandGroup,"ICSTATS",CommandFlags.Modal)] public void Report(){if(window!=null&&owner!=null)Write(owner,window.Status);else walk?.ReportToEditor();}
    [CommandMethod(CommandGroup,"ICDETAIL",CommandFlags.Modal)] public void Details(){if(window!=null)window.Details();else walk?.ToggleDetails();}
    private static Document? GetModelDocument(bool requireModel=false)
    {
        if(!HostCompatibility.Check())return null;
        var doc=Acad.DocumentManager.MdiActiveDocument;
        if(doc is null)return null;
        if(!requireModel&&(window!=null||walk is not {Disposed:false}&&CadDisplay.Windowed()))return doc;
        if(Convert.ToInt32(Acad.GetSystemVariable("TILEMODE"))!=1)
        {
            doc.Editor.WriteMessage("\nПерехват: перейдите на вкладку Модель и введите ICPLAY.\n");
            return null;
        }
        return doc;
    }
    private static void Launch(Document doc,ArenaDefinition arena,bool benchmark=false,bool setup=false)
    {
        try
        {
            if(!benchmark&&(window!=null||walk is not {Disposed:false}&&CadDisplay.Windowed()))
            {
                var prefs=window?.Preferences??new CombatPreferences(9,1,Combat.MaximumInterfaceSize,Combat.DefaultSensitivity,Team.T,UiLanguage.Russian,true);
                var draft=new MatchPlan(arena,prefs,MixLevels.Read(),window?.Detail??false,true).WithMap(arena);
                ToWindow(doc,draft,setup,false);
                return;
            }
            var scene=Scene.Load(arena);
            scene.DetailedLinework=!benchmark&&(walk?.DetailedLinework??false);
            var preferences=benchmark?null:walk?.Preferences;
            walk?.Dispose();walk=null;
            var next=new Walk(doc,scene,preferences,interactive:true,posted:true,benchmark:benchmark);
            next.Start();walk=next;
        }
        catch(System.Exception ex)
        {
            BestEffort.Run(()=>BestEffort.WriteLater(Path.Combine(HostCompatibility.LogDirectory,"startup.error.txt"),ex.ToString()));
            doc.Editor.WriteMessage("\nПерехват: "+ex.Message+". Журналы: %LOCALAPPDATA%/Intercept/logs.\n");
        }
    }
    [CommandMethod(CommandGroup,"ICSTOP",CommandFlags.Modal)] public void Stop(){CloseWindow();walk?.Dispose();walk=null;}
    [CommandMethod(CommandGroup,"ICGO",CommandFlags.Modal)] public void Start()
    {
        if(window!=null){window.Resume();return;}
        if(walk is {Disposed:false}){walk.Resume();return;}
        Acad.DocumentManager.MdiActiveDocument?.Editor.WriteMessage("\nПерехват. Введите ICMENU, затем нажмите F6 или введите ICGO.\n");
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
    private ScreenLabel[] labels=Array.Empty<ScreenLabel>();
    private ScreenStroke[] strokes=Array.Empty<ScreenStroke>();
    private readonly Dictionary<double,TextStyle> fonts=new();
    private TextStyle Font(double height)
    {
        height=Math.Round(height*2)/2; // Bound the native font cache for scaled dynamic labels.
        if(fonts.TryGetValue(height,out var style))return style;
        string folder=Environment.GetFolderPath(Environment.SpecialFolder.Fonts);
        string file=Path.Combine(folder,"consola.ttf");
        style=new TextStyle{FileName=File.Exists(file)?file:"isocp.shx",TextSize=height*.84,XScale=.65};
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
                wd.Geometry.Text(new(label.Position.X,label.Position.Y,label.Position.Z),Vector3d.ZAxis,Vector3d.XAxis,CadLabel(label.Text),true,Font(label.Height));
            }
        }
        DrawCalls++;return true;
    }
}
internal sealed record RenderRequest(Scene World,int Generation,double Time,CameraPose? Camera,long Stamp,CombatSnapshot? Combat=null);
internal sealed record PreparedFrame(RenderRequest Request,VectorBatch Batch,Frame View,int Polygons,double BuildMs,DisplayProjection Storage);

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
    private Scene scene;
    private readonly FrameDiagnostics diagnostics;
    private readonly bool posted;
    private MessagePulse? pulse;
    private Player? player;
    private ModelMenu? setup;
    private Frame? displayed;
    private DisplayProjection? displayedStorage,spare;
    private long reusedFrames,projectedFrames,projectedBytes;
    // The UI can return only the previous picture. Unconsumed results dropped
    // by LatestWorker stay privately owned and are collected normally.
    private void Display(Frame view,DisplayProjection? storage=null)
    {
        var old=displayedStorage;
        displayed=view;
        displayedStorage=storage;
        if(old!=null)Interlocked.Exchange(ref spare,old);
    }
    private Task<string>? pendingShot;
    private void Shot()
    {
        if(displayed is not {} view||pendingShot!=null||benchmark)return;
        // Leave this picture attached to the screenshot until PNG encoding
        // ends. Its arrays must never go back to the worker in the meantime.
        displayedStorage=null;
        pendingShot=Task.Run(()=>GameShot.TrySave(()=>GameShot.DrawModel(view)));
    }
    private bool showFps=true;
    private bool menuLatch;
    private Combat? combat;
    private readonly GameAudio audio=new();
    private readonly Adviser adviser=new();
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
    private double fpsAt;private int fpsStart,fps;
    private double last,gameTime,lastReport,activeWallSeconds;
    private bool requestCapture,lastCaptured;
    private int frames,activeFrames,peak,generation;
    private bool disposed,finished,registered,added,inTick,refreshRequested;
    internal bool Disposed=>disposed;
    internal bool DetailedLinework=>scene.DetailedLinework;
    internal CombatPreferences? Preferences=>combat?.Preferences;
    private string DirectoryPath=>HostCompatibility.LogDirectory;
    private readonly bool benchmark,prismTrial;
    private readonly string? scratchDwg;
    private void CloseLauncherTest()
    {
        if(scratchDwg is null||Acad.DocumentManager.MdiActiveDocument!=doc||Acad.DocumentManager.Count!=1)return;
        var name=Path.GetFileNameWithoutExtension(scratchDwg);
        if(!System.Text.RegularExpressions.Regex.IsMatch(name,@"^IC-[a-f0-9]{12}$"))return;
        var expected=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Intercept","tests",name,name+".dwg");
        if(!string.Equals(scratchDwg,expected,StringComparison.OrdinalIgnoreCase)||
           !string.Equals(doc.Name,expected,StringComparison.OrdinalIgnoreCase))return;
        if(ReadCadSetting("DBMOD") is not {} state)return;
        int changes=Convert.ToInt32(state);
        // Only tolerate the view/window changes made by the renderer.
        if((changes & ~24)!=0)return;
        doc.SendStringToExecute(changes==0?"_.QUIT\n":"_.QSAVE\n_.QUIT\n",true,false,false);
    }
    private readonly bool driveTrial,fallTrial,mapTrial;
    private readonly WorksTrial? worksTrial;
    private readonly WorkshopTrial? workshopTrial;
    private readonly FlyerTrial? flyerTrial;
    private int trialStep,drivenSteps,mapSteps,zoomSteps;
    private double lastSubmission;
    private readonly List<double> submissionIntervals=new();
    internal Walk(Document document,Scene scene,CombatPreferences? preferences,bool interactive,bool posted,bool benchmark)
    {
        if(benchmark)
        {
            prismTrial=Environment.GetEnvironmentVariable("INTERCEPT_BENCH_MAP")=="Prism";
            Environment.SetEnvironmentVariable("INTERCEPT_BENCH_MAP",null);
            driveTrial=Environment.GetEnvironmentVariable("INTERCEPT_BENCH_DRIVE")=="1";
            if(driveTrial&&scene.Arena.Snow)flyerTrial=new();
            fallTrial=!driveTrial&&Environment.GetEnvironmentVariable("INTERCEPT_BENCH_FALL")=="1";
            Environment.SetEnvironmentVariable("INTERCEPT_BENCH_DRIVE",null);
            Environment.SetEnvironmentVariable("INTERCEPT_BENCH_FALL",null);
            mapTrial=!driveTrial&&!fallTrial&&!prismTrial&&!scene.Arena.Demolition&&
                Environment.GetEnvironmentVariable("INTERCEPT_BENCH_TACTICS")=="1";
            Environment.SetEnvironmentVariable("INTERCEPT_BENCH_TACTICS",null);
            if(!driveTrial&&!fallTrial&&!prismTrial&&!mapTrial&&!scene.Arena.Demolition&&
                Environment.GetEnvironmentVariable("INTERCEPT_BENCH_WORKS")=="1")worksTrial=new();
            Environment.SetEnvironmentVariable("INTERCEPT_BENCH_WORKS",null);
            if(!driveTrial&&!fallTrial&&!prismTrial&&!mapTrial&&worksTrial==null&&!scene.Arena.Demolition&&
                Environment.GetEnvironmentVariable("INTERCEPT_BENCH_WORKSHOP")=="1")workshopTrial=new();
            Environment.SetEnvironmentVariable("INTERCEPT_BENCH_WORKSHOP",null);
            scratchDwg=Environment.GetEnvironmentVariable("INTERCEPT_BENCH_DWG");
            Environment.SetEnvironmentVariable("INTERCEPT_BENCH_DWG",null);
        }
        this.benchmark=benchmark;this.posted=posted;diagnostics=new((posted?"pulse24-":"timer-")+(interactive?"play":"walk"));
        doc=document;savedView=doc.Editor.GetCurrentView();savedGrid=ReadCadSetting("GRIDMODE");
        savedCursor=ReadCadSetting("CURSORSIZE");savedUcs=ReadCadSetting("UCSICON");savedOverruling=Overrule.Overruling;
        savedLineweight=ReadCadSetting("LWDISPLAY");
        savedCursorType=ReadCadSetting("CURSORTYPE");savedPickbox=ReadCadSetting("PICKBOX");
        this.scene=scene;
        if(interactive){player=new Player(scene);combat=new Combat(scene,rounds:true,preferences,!benchmark&&scene.Arena.Demolition?Random.Shared.Next():16044){Diagnostics=diagnostics};if(!benchmark){ArmyPaint.Load();combat.SetLevels(MixLevels.Read());audio.Levels=combat.Levels;combat.MixChanged+=audio.UpdateLevels;combat.Played+=audio.Play;combat.Stepped+=audio.Enqueue;combat.ReadCameraChoice();combat.UseGaragePresets();combat.UseInfantryPresets();combat.RecordMatches("nanoCAD 26");MatchPreset.FollowControls(combat,MatchPlan.From(scene,combat,showFps));}combat.RestartRound(player);if(benchmark)FrameTrial.Prepare(scene,combat,player,driveTrial,worksTrial!=null,workshopTrial!=null);}
        anchor.AddVertexAt(0,new(-800,-450),0,0,0);anchor.AddVertexAt(1,new(800,-450),0,0,0);
        anchor.AddVertexAt(2,new(800,450),0,0,0);anchor.AddVertexAt(3,new(-800,450),0,0,0);anchor.Closed=true;
        painter=new Painter(anchor,diagnostics);
    }
    private PreparedFrame Prepare(RenderRequest request)
    {
        long stamp=Stopwatch.GetTimestamp();Frame frame;
        var buffer=Interlocked.Exchange(ref spare,null);
        long bytes=benchmark?GC.GetAllocatedBytesForCurrentThread():0;
        if(benchmark&&buffer!=null)Interlocked.Increment(ref reusedFrames);
        buffer??=new DisplayProjection();
        using(diagnostics.Measure("scene_projection",false))frame=buffer.Draw(request.World,request.Time,request.Camera,request.Combat);
        if(benchmark)
        {
            Interlocked.Add(ref projectedBytes,GC.GetAllocatedBytesForCurrentThread()-bytes);
            Interlocked.Increment(ref projectedFrames);
        }
        VectorBatch batch;using(diagnostics.Measure("vector_pack",false))batch=buffer.Pack(frame);
        Volatile.Write(ref diagnostics.LatestPrepared,Stopwatch.GetTimestamp());
        return new(request,batch,frame,frame.Polygons.Count,Compat.Elapsed(stamp).TotalMilliseconds,buffer);
    }
    private bool roomDialog;
    internal void Room()
    {
        if(benchmark||roomDialog||disposed||combat==null)return;
        var draft=setup?.Draft??MatchPlan.From(scene,combat,showFps);
        if(draft.Map.Demolition){doc.Editor.WriteMessage("\nICLAN доступна в режиме завоевания (ICPLAY или ICSNOW).\n");return;}
        if(input?.Captured==true){doc.Editor.WriteMessage("\nСначала нажмите Esc или F6 для паузы.\n");return;}
        roomDialog=true;
        try
        {
            using var picker=new RoomPicker(draft.Map.Snow,draft.TeamSettings.BotCount,combat.RoomLink,combat.Time>0);
            if(picker.ShowDialog()!=System.Windows.Forms.DialogResult.OK||disposed)return;
            if(picker.ExitRequested){combat.Disconnect();return;}
            var session=picker.Take();
            if(session==null)return;
            try
            {
                if(setup!=null||scene.Arena.Snow!=session.Snow)
                    ApplySetup(draft with{Map=session.Snow?ArenaDefinition.Glacier:ArenaDefinition.Port});
                combat.Attach(session);
                setup=null;generation++;camera.Reset();
                if(input!=null)input.MenuOpen=combat.MenuOpen||combat.EscapeHandledBySupport;
                doc.Editor.WriteMessage("\nСетевая игра   /   "+(session.Host?"Ведущий":"Второй игрок")+"   /   F6 или ICGO для продолжения. ICLAN — комната.\n");
            }
            catch{session.Dispose();throw;}
        }
        finally{roomDialog=false;last=clock.Elapsed.TotalSeconds;refreshRequested=true;}
    }
    internal void Start()
    {
        try
        {
            ResetGameView();
            SetCadSetting("GRIDMODE",savedGrid,0);SetCadSetting("CURSORSIZE",savedCursor,1);
            SetCadSetting("UCSICON",savedUcs,0);SetCadSetting("LWDISPLAY",savedLineweight,(short)1);
            Overrule.AddOverrule(RXObject.GetClass(typeof(Polyline)),painter,false);registered=true;Overrule.Overruling=true;
            var initial=Prepare(new(scene,0,0,player?.Camera,Stopwatch.GetTimestamp(),combat is null?null:combat.ViewState() with{Paused=true}));
            painter.Replace(initial.Batch);Display(initial.View,initial.Storage);
            added=TransientManager.CurrentTransientManager.AddTransient(anchor,TransientDrawingMode.DirectShortTerm,129,viewports);
            if(!added)throw new InvalidOperationException("nanoCAD не принял временную геометрию.");
            worker=new(Prepare);timer.Tick+=Tick;
            Acad.DocumentManager.DocumentToBeDestroyed+=OnDocumentClosing;Acad.BeginQuit+=OnQuit;
#if NANOCAD26
            Acad.DocumentManager.DocumentToBeDeactivated+=OnDocumentClosing;
#else
            Acad.EnterModal+=OnModal;Acad.LeaveModal+=OnLeaveModal;
#endif
            if(benchmark)doc.Editor.WriteMessage($"\nICBENCH   {scene.Arena.Name(UiLanguage.Russian)} / 15 ботов / 300 кадров. ICSTOP для отмены.\n");
            else if(player is not null)
            {
                input=new InputCapture(doc.Window.Handle){Diagnostics=diagnostics};requestCapture=false;
                doc.Editor.WriteMessage($"\nПерехват — {scene.Arena.Name(UiLanguage.Russian)}. F6 или ICGO — играть, Esc или F6 — пауза. ICMENU — меню матча, H — настройки, B — закупка, M — карта, H → 8 — команда. ICDETAIL — штриховка, ICSTOP — выход.\n");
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
    internal void SaveKit(){if(!disposed&&!benchmark)combat?.FlushInfantry();}
    internal void OpenSetup(bool first)
    {
        if(benchmark||disposed||input==null||combat==null)return;
        ++generation;
        var saved=MatchPreset.Read(combat.Levels);
        var draft=MatchPlan.From(scene,combat,showFps) with{RadioMode=saved?.RadioMode??2};
        setup=new ModelMenu(first?saved??draft:draft,combat.MaxBots,combat.Time>0,saved);
        input.MenuOpen=true;
        doc.Editor.WriteMessage("\nICMENU   F6 — управление, 1–3 — карта, 4–5 — сторона, O — окно или модель, Enter — старт.\n");
    }
    internal void ApplySetup(MatchPlan draft)
    {
        var next=draft.Create();
        if(combat!=null){combat.MixChanged-=audio.UpdateLevels;combat.Played-=audio.Play;combat.Stepped-=audio.Enqueue;combat.EndRecording();combat.Disconnect();}
        scene=next.Scene;player=next.Player;combat=next.Game;showFps=draft.Fps;
        if(combat.Levels!=audio.Levels)audio.UpdateLevels(combat.Levels);
        combat.MixChanged+=audio.UpdateLevels;
        MatchPreset.FollowControls(combat,draft);
        combat.Diagnostics=diagnostics;combat.Played+=audio.Play;combat.Stepped+=audio.Enqueue;combat.ReadCameraChoice();combat.UseGaragePresets();combat.UseInfantryPresets();combat.RecordMatches("nanoCAD 26");
        gameTime=fps=0;fpsAt=activeWallSeconds;fpsStart=activeFrames;lastSubmission=0;
        last=clock.Elapsed.TotalSeconds;
    }
    internal void Resume(){if(!disposed&&input is not null)requestCapture=true;}
    internal void ToggleDetails()
    {
        if(disposed||benchmark)return;
        scene.DetailedLinework=!scene.DetailedLinework;
        generation++;
        refreshRequested=true;
        doc.Editor.WriteMessage(scene.DetailedLinework?"\nПерехват: подробная штриховка.\n":"\nПерехват: быстрая отрисовка.\n");
    }
    private void Tick(object? sender,EventArgs args)
    {
        if(disposed||finished||inTick||roomDialog)return;
        inTick=true;
        bool measuringActive=input is null||input.Captured||requestCapture,saveAfterTick=false;
        diagnostics.BeginTick(measuringActive);
        long tickStamp=Stopwatch.GetTimestamp();
        try
        {
            using(diagnostics.Measure("document_check"))if(Acad.DocumentManager.MdiActiveDocument!=doc){Dispose();return;}
            if(pendingShot is {IsCompletedSuccessfully:true} finishedShot)
            {
                pendingShot=null;
                doc.Editor.WriteMessage("\n"+finishedShot.Result+"\n");
            }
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
            if(benchmark)
            {
                var sample=workshopTrial!=null?combat!.WorkshopControls(trialStep):
                    mapTrial?FrameTrial.MapControls(trialStep,combat!.MapOpen):
                    flyerTrial!=null?FlyerTrial.Controls(trialStep):driveTrial?FrameTrial.Controls(trialStep):default;
                if(combat!.Advance(player!,sample,FrameTrial.Step))camera.Reset();
                trialStep++;
                if(combat.Driving)drivenSteps++;
                if(mapTrial&&combat.MapOpen){mapSteps++;if(combat.MapScaleLevel>0)zoomSteps++;}
                gameTime=combat.Time;
                pose=camera.Follow(combat.ViewPose(player!),FrameTrial.Step);
            }
            if(input is not null&&player is not null)
            {
                GameInput keys;
                using(diagnostics.Measure("input_poll"))keys=input.Read();active=input.Captured;changed=lastCaptured!=active;
                if(active&&keys.Actions!=null&&keys.Actions.Any(key=>key is 0x2C or 0x7B))
                {
                    Shot();keys=keys with{Actions=keys.Actions.Where(key=>key is not (0x2C or 0x7B)).ToArray()};
                }
                if(changed){generation++;camera.Reset();lastCaptured=active;player.StopMotion();if(active)ResetGameView();SetGameCursor(active);}
                if(changed){lastSubmission=0;if(!active){saveAfterTick=true;combat?.CancelFieldKit();}}
                if(setup!=null)
                {
                    if(changed)setup.Refresh();
                    var choice=active?setup.Read(keys):MenuChoice.Edit;
                    if(choice==MenuChoice.Edit)
                    {
                        if(setup.Dirty)
                        {
                            var menuView=setup.Draw(active);painter.Replace(VectorBatch.Build(menuView));Display(menuView);
                            Present();
                        }
                        if(now-lastReport>=2){ReportInput(false);lastReport=now;}
                        return;
                    }
                    if(choice==MenuChoice.Network)
                    {
                        input.Release("network menu");
                        SetGameCursor(false);lastCaptured=false;menuLatch=true;
                        Room();
                        if(!disposed){setup?.Refresh();requestCapture=true;}
                        return;
                    }
                    if(choice==MenuChoice.Start)
                    {
                        if(setup.InWindow)
                        {
                            input.Release("separate window");
                            SetGameCursor(false);
                            if(!Commands.ToWindow(doc,setup.Draft)&&!disposed)
                            {
                                setup.Refresh();requestCapture=true;
                            }
                            return;
                        }
                        ApplySetup(setup.Draft);
                        MatchPreset.Save(setup.Draft);
                        if(CadDisplay.Windowed()&&!CadDisplay.Set(false))
                            doc.Editor.WriteMessage("\nНе удалось сохранить режим запуска.\n");
                    }
                    setup=null;generation++;camera.Reset();menuLatch=keys.Fire;
                    input.MenuOpen=combat!.MenuOpen||combat.EscapeHandledBySupport;
                    keys=keys with{Actions=null,Dx=0,Dy=0,Aim=false};dt=0;
                }
                if(menuLatch){menuLatch=keys.Fire;keys=keys with{Fire=false,Aim=false};}
                if(active)
                {
                    using var movement=diagnostics.Measure("collision_camera");
                    if(combat!.Advance(player,keys,dt)){camera.Reset();generation++;}
                    input.MenuOpen=combat.MenuOpen||combat.EscapeHandledBySupport;gameTime+=dt;
                    pose=camera.Follow(combat.ViewPose(player),dt);
                }
            }
            if(worker?.TakeError() is { } error)throw new InvalidOperationException("Frame preparation failed",error);
            // Paused overlay is built once on state transition, not every tick.
            if(active||changed||refreshRequested)
            {
                var state=combat is null?null:combat.ViewState() with{Paused=!active,Fps=showFps?fps:0};
                if(!benchmark&&state!=null)
                {
                    if(!active||!state.SoundOn||state.Levels.Radio==0)audio.SilenceRadio();
                    if(active)
                    {
                        var message=adviser.Read(state);
                        if(message!=null&&state.SoundOn&&state.Levels.Radio>0&&state.Language==UiLanguage.Russian)
                            audio.Say(message,adviser.East);
                        if(adviser.Current is {} note)state=state with{Transmission=note};
                    }
                }
                if(worksTrial!=null&&state!=null)pose=worksTrial.Observe(state);
                if(prismTrial&&state!=null){state=FrameTrial.Prisms(state,trialStep);pose=FrameTrial.PrismCamera;}
                if(fallTrial&&state!=null){state=FrameTrial.Falls(state,trialStep);pose=FrameTrial.FallCamera;}
                worker?.Submit(new(scene,generation,player is null?Math.Min(now,Scene.Duration):gameTime,
                    pose??combat?.ViewPose(player!),Stopwatch.GetTimestamp(),state));
            }
            refreshRequested=false;
            var ready=worker?.Take();bool presented=false;
            if(ready is not null&&ready.Request.Generation==generation)
            {
                long stamp=Stopwatch.GetTimestamp();painter.Replace(ready.Batch);Display(ready.View,ready.Storage);
                Present();
                if(active)
                {
                    workshopTrial?.Presented(ready.Request.Combat);
                    flyerTrial?.Presented(ready.Request.Combat);
                    activeFrames++;
                    double sent=clock.Elapsed.TotalSeconds;
                    if(lastSubmission>0&&(!benchmark||activeFrames>FrameTrial.Warmup))
                        Sample(submissionIntervals,(sent-lastSubmission)*1000);
                    if(lastSubmission>0&&!benchmark)combat?.Presented(sent-lastSubmission);
                    lastSubmission=sent;
                    if(activeWallSeconds-fpsAt>=.65){
                        fps=(int)Math.Round((activeFrames-fpsStart)/(activeWallSeconds-fpsAt));
                        fpsStart=activeFrames;fpsAt=activeWallSeconds;
                    }
                    Sample(presentCosts,Compat.Elapsed(stamp).TotalMilliseconds);
                    Sample(buildCosts,ready.BuildMs);Sample(ages,Compat.Elapsed(ready.Request.Stamp).TotalMilliseconds);
                }
                frames++;peak=Math.Max(peak,ready.Polygons);presented=true;
                if(player is null&&ready.Request.Time>=Scene.Duration)
                {
                    timer.Stop();if(pulse is not null)pulse.DrivesFrames=false;clock.Stop();worker?.Dispose();finished=true;Save("completed");
                }
            }
            if(benchmark&&submissionIntervals.Count>=FrameTrial.Samples)
            {
                double rate=1000/Mean(submissionIntervals);
                var result=new {pid=Environment.ProcessId,host=Acad.Version.ToString(),scene=scene.Arena.Name(UiLanguage.English),mapSteps,zoomSteps,
                    approach=worksTrial?.Moving,assembly=worksTrial?.Building,built=worksTrial?.Finished,
                    fleetFrames=workshopTrial?.Fleet,workshopFrames=workshopTrial?.Workshop,
                    reservedFrames=workshopTrial?.Reserved,cockpitFrames=workshopTrial?.Cockpit,
                    flyer=flyerTrial,
                    profile=flyerTrial!=null?"flyer":workshopTrial!=null?"workshop":worksTrial!=null?"engineer":mapTrial?"tactics":prismTrial?"prism":driveTrial?"glint":fallTrial?"falls":"foot",trialStep,drivenSteps,bots=combat!.BotCount,samples=submissionIntervals.Count,
                    submissionsPerSecond=rate,p95Ms=P95(submissionIntervals),
                    over33ms=submissionIntervals.Count(v=>v>1000d/30),drawCalls=painter.DrawCalls,
                    projectionFrames=Interlocked.Read(ref projectedFrames),reusedFrames=Interlocked.Read(ref reusedFrames),
                    projectionBytes=Interlocked.Read(ref projectedBytes),
                    coalesced=worker?.Coalesced,buildP95=P95(buildCosts),cadP95=P95(presentCosts)};
                var json=JsonSerializer.Serialize(result,new JsonSerializerOptions{WriteIndented=true});
                Dispose();
                var saved=BestEffort.WriteText(Path.Combine(DirectoryPath,"benchmark.json"),json);
                doc.Editor.WriteMessage($"\nICBENCH   {rate:F1} кадр/с, P95 {result.p95Ms:F1} мс. Выше 33 мс: {result.over33ms}/{result.samples}.\n");
                if(saved)BestEffort.Run(CloseLauncherTest);
                return;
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
                    "Перехват остановлен из-за ошибки. Журнал: %LOCALAPPDATA%/Intercept/logs.",
                    "Intercept stopped after an error. Log: %LOCALAPPDATA%/Intercept/logs.")+"\n"));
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
    internal void Report()=>BestEffort.Run(()=>diagnostics.Save(DirectoryPath));
    internal void ReportToEditor()
    {
        if(disposed)return;
        if(activeWallSeconds<=0||activeFrames==0)
        {
            doc.Editor.WriteMessage("\nПерехват: для замера сначала поиграйте, затем поставьте игру на паузу.\n");
            return;
        }
        doc.Editor.WriteMessage($"\nПерехват: отправлено {activeFrames/activeWallSeconds:F1} кадров/с за {activeWallSeconds:F1} с. "+
            $"P95 между кадрами {P95(submissionIntervals):F2} мс, P95 подготовки {P95(buildCosts):F2} мс, P95 передачи в CAD {P95(presentCosts):F2} мс. "+
            "Это частота отправки кадров. Журналы: %LOCALAPPDATA%/Intercept/logs.\n");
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
        var sends=submissionIntervals.ToArray();
        var state=new{
            activeFrames,activeSeconds=activeWallSeconds,activeFps=activeFrames/Math.Max(.001,activeWallSeconds),
            mode=setup!=null?"Menu":scene.Arena.Name(UiLanguage.English),bots=combat?.BotCount,drawCalls=painter.DrawCalls,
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
                pid=Environment.ProcessId,state.activeFrames,state.activeSeconds,state.activeFps,state.mode,state.bots,state.drawCalls,submissionP95Ms=Percentile(sends),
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
            ()=>combat?.EndRecording(),()=>combat?.Disconnect(),()=>audio.Dispose(),()=>pulse?.Dispose(),()=>input?.Dispose(),()=>timer.Stop(),()=>timer.Dispose(),()=>clock.Stop(),()=>worker?.Dispose(),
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
