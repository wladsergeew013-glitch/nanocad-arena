using static CadDustLab.Sdl;

namespace CadDustLab;

internal sealed partial class ModelMenu
{
    // SDL presents at 30 Hz even in a static lobby. Keep the strips and labels
    // of the last frame until a menu change or the next gallery pose.
    private Frame? cached;
    internal Frame CurrentFrame()
    {
        if(cached==null||Dirty)cached=Draw(true);
        return cached;
    }

    internal void Hover(int px,int py)
    {
        x=px/Display.Scale;
        y=py/Display.Scale;
        mouse=Dirty=true;
    }
}

internal sealed class Input
{
    // Physical SDL scancodes keep the controls independent of the keyboard layout.
    internal static int Key(int scan)=>scan switch
    {
        >=4 and <=29=>'A'+scan-4, >=30 and <=38=>'1'+scan-30,39=>'0',
        40 or 88=>13,41=>27,42=>8,43=>9,44=>32,54=>0xbc,55=>0xbe,
        >=58 and <=69=>0x70+scan-58,70=>0x2c,
        79=>39,80=>37,81=>40,82=>38,>=89 and <=97=>'1'+scan-89,98=>'0',
        _=>0
    };

    private readonly HashSet<int> held=new();
    private readonly KeyActions actions=new();
    private int dx,dy;
    private bool fire,tap,aim,jump,right,middle,middleTap;
    internal void Clear()
    {
        held.Clear();
        actions.Clear();
        dx=dy=0;
        fire=tap=aim=jump=right=middle=middleTap=false;
    }

    internal void Read(Event e)
    {
        switch(e.Type)
        {
            case KeyDown:
                held.Add(e.ScanCode);
                int key=Key(e.ScanCode);
                if(key==32)jump=true;
                actions.Press(key,false);
                break;
            case KeyUp: held.Remove(e.ScanCode);break;
            case Motion: dx+=e.Dx;dy+=e.Dy;break;
            case ButtonDown:
                if(e.Button==1)fire=tap=true;
                if(e.Button==2)middle=middleTap=true;
                if(e.Button==3)right=aim=true;
                break;
            case ButtonUp:
                if(e.Button==1)fire=false;
                if(e.Button==2)middle=false;
                if(e.Button==3)right=false;
                break;
            case Wheel: actions.Wheel(e.WheelY*120);break;
        }
    }

    internal GameInput Take()
    {
        int Axis(int a,int b)=>(held.Contains(a)?1:0)-(held.Contains(b)?1:0);
        var keys=new GameInput(Axis(26,22),Axis(7,4),held.Contains(225)||held.Contains(229),
            dx,dy,fire||tap,aim,actions.Drain(),held.Contains(44)||jump,
            held.Contains(224)||held.Contains(228),held.Contains(43))
            {RightHeld=right,Middle=middle||middleTap,UseHeld=held.Contains(8),WeaponHeld=held.Contains(30)||held.Contains(89),ToolHeld=held.Contains(34)||held.Contains(93),SpaceHeld=held.Contains(44),PointerScale=1/Display.Scale};
        dx=dy=0;
        tap=aim=jump=middleTap=false;
        return keys;
    }
}
