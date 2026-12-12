#if NANOCAD26
using Acad=HostMgd.ApplicationServices.Application;
namespace CadDustLab;

internal static class CadSettings
{
    internal static object? ReadCadSetting(string name)
    {
#if NANOCAD26
        // 26.0.7476 opens a modal API Logger for TryGetSystemVariable before
        // managed code can catch anything. Use the same getter as TILEMODE.
        try { return Acad.GetSystemVariable(name); }
        catch (Teigha.Runtime.Exception) { return null; }
        catch (ArgumentException) { return null; }
#else
        return Acad.GetSystemVariable(name);
#endif
    }
    internal static void SetCadSetting(string name,object? original,object? value)
    {
#if NANOCAD26
        // Only change settings whose initial values this host can supply and restore.
        if(original is null || value is null)return;
        try
        {
            var typed = Convert.ChangeType(value,original.GetType(),System.Globalization.CultureInfo.InvariantCulture);
            Acad.SetSystemVariable(name,typed);
        }
        catch (Teigha.Runtime.Exception) when (!Equals(original,value)) { }
        catch (ArgumentException) when (!Equals(original,value)) { }
#else
        Acad.SetSystemVariable(name,value);
#endif
    }
    internal static string CadLabel(string text)=>text.Replace('—','-').Replace('–','-').Replace('ё','е').Replace('Ё','Е').Replace('•','/').Replace('×','x').Replace('→','>').Replace("…","...");
}
#endif
