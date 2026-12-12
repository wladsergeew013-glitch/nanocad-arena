namespace CadDustLab;

// UI-thread intent, independent of diagnostic reason strings and Win32 timing.
internal sealed class InputFocus
{
    internal bool Captured {get;private set;}
    internal bool Pending {get;private set;}
    internal bool Automatic {get;private set;}
    internal void RequestStart(){Pending=true;Automatic=false;}
    internal void CaptureSucceeded(){Captured=true;Pending=false;Automatic=false;}
    internal void Release(bool interrupted)
    {
        if(!interrupted){Pending=false;Automatic=false;}
        else if(Captured&&!Pending){Pending=true;Automatic=true;}
        Captured=false;
    }
    internal bool CanCapture(bool foreground,bool documentFrame,bool suspended,bool inputReady,bool systemShortcut)
        =>Pending&&foreground&&(!Automatic||documentFrame)&&!suspended&&inputReady&&!systemShortcut;
}
