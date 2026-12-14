using System.Runtime.InteropServices;

namespace CadDustLab;

// SDL2 ABI on Linux x64. Only the fields used by the event loop are mapped.
internal static class Sdl
{
    private const string Lib = "libSDL2-2.0.so.0";
    internal const uint Video = 0x20, Audio = 0x10;
    internal const uint Quit = 0x100, Window = 0x200, KeyDown = 0x300, KeyUp = 0x301,
        Motion = 0x400, ButtonDown = 0x401, ButtonUp = 0x402, Wheel = 0x403;
    internal const byte FocusLost = 13;
    internal const uint Argb8888 = 0x16362004;
    internal const int Center = 0x2fff0000;

    [StructLayout(LayoutKind.Explicit, Size = 56)]
    internal struct Event
    {
        [FieldOffset(0)] internal uint Type;
        [FieldOffset(12)] internal byte WindowEvent;
        [FieldOffset(13)] internal byte Repeat;
        [FieldOffset(16)] internal int ScanCode;
        [FieldOffset(16)] internal byte Button;
        [FieldOffset(20)] internal int X;
        [FieldOffset(20)] internal int WheelY;
        [FieldOffset(24)] internal int Y;
        [FieldOffset(24)] internal ushort Modifiers;
        [FieldOffset(28)] internal int Dx;
        [FieldOffset(32)] internal int Dy;
    }

    [StructLayout(LayoutKind.Sequential, Size = 32)]
    internal struct AudioSpec
    {
        internal int Rate;
        internal ushort Format;
        internal byte Channels, Silence;
        internal ushort Samples;
    }

    [DllImport(Lib)] internal static extern int SDL_Init(uint flags);
    [DllImport(Lib)] internal static extern int SDL_InitSubSystem(uint flags);
    [DllImport(Lib)] internal static extern void SDL_Quit();
    [DllImport(Lib)] private static extern nint SDL_GetError();
    [DllImport(Lib)] internal static extern nint SDL_CreateWindow(string title,int x,int y,int w,int h,uint flags);
    [DllImport(Lib)] internal static extern void SDL_DestroyWindow(nint window);
    [DllImport(Lib)] internal static extern int SDL_SetWindowFullscreen(nint window,uint flags);
    [DllImport(Lib)] internal static extern int SDL_ShowSimpleMessageBox(uint flags,string title,string message,nint window);
    [DllImport(Lib)] internal static extern int SDL_SetRelativeMouseMode(int on);
    [DllImport(Lib)] internal static extern int SDL_PollEvent(out Event e);
    [DllImport(Lib)] internal static extern nint SDL_CreateRenderer(nint window,int index,uint flags);
    [DllImport(Lib)] internal static extern void SDL_DestroyRenderer(nint renderer);
    [DllImport(Lib)] internal static extern int SDL_RenderSetLogicalSize(nint renderer,int width,int height);
    [DllImport(Lib)] internal static extern nint SDL_CreateTexture(nint renderer,uint format,int access,int width,int height);
    [DllImport(Lib)] internal static extern void SDL_DestroyTexture(nint texture);
    [DllImport(Lib)] internal static extern int SDL_UpdateTexture(nint texture,nint rect,nint pixels,int pitch);
    [DllImport(Lib)] internal static extern int SDL_RenderClear(nint renderer);
    [DllImport(Lib)] internal static extern int SDL_RenderCopy(nint renderer,nint texture,nint src,nint dst);
    [DllImport(Lib)] internal static extern void SDL_RenderPresent(nint renderer);
    [DllImport(Lib)] internal static extern uint SDL_OpenAudioDevice(nint name,int capture,ref AudioSpec desired,nint obtained,int changes);
    [DllImport(Lib)] internal static extern void SDL_PauseAudioDevice(uint device,int pause);
    [DllImport(Lib)] internal static extern uint SDL_GetQueuedAudioSize(uint device);
    [DllImport(Lib)] internal static extern int SDL_QueueAudio(uint device,short[] data,uint bytes);
    [DllImport(Lib)] internal static extern void SDL_CloseAudioDevice(uint device);
    internal static string Error => Marshal.PtrToStringUTF8(SDL_GetError()) ?? "SDL error";
    internal static void Check(int status) { if(status < 0) throw new InvalidOperationException(Error); }
    internal static nint Require(nint ptr) => ptr != 0 ? ptr : throw new InvalidOperationException(Error);
}
