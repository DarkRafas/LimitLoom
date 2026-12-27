using System.Runtime.InteropServices;

namespace LimitLoom;

// Called only on the AppKit thread, after Avalonia has created the status item.
internal static partial class MacDesktop
{
    // launchd and Terminal may use different temporary directories.
    public static FileStream? ClaimInstance()
    {
        Directory.CreateDirectory(LocalFiles.Root);
        var path=Path.Combine(LocalFiles.Root, $"instance-{LocalUpdates.Current}.lock");
        const int WouldBlock = 35; // Darwin EWOULDBLOCK
        try { return new FileStream(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None); }
        catch (IOException e) when (e.HResult == WouldBlock) { return null; }
    }

    const string ObjC = "/usr/lib/libobjc.A.dylib";
    [LibraryImport(ObjC, StringMarshalling=StringMarshalling.Utf8)] private static partial nint objc_getClass(string name);
    [LibraryImport(ObjC, StringMarshalling=StringMarshalling.Utf8)] private static partial nint sel_registerName(string name);
    [DllImport(ObjC, EntryPoint="objc_msgSend")] static extern nint Get(nint target, nint selector);
    [DllImport(ObjC, EntryPoint="objc_msgSend")] static extern byte Set(nint target, nint selector, nint policy);
    static nint Application => Get(objc_getClass("NSApplication"), sel_registerName("sharedApplication"));
    public static bool Accessory => Get(Application, sel_registerName("activationPolicy")) == 1;

    public static void TrayOnly(bool enabled)
    {
        if (Accessory != enabled)
            Set(Application, sel_registerName("setActivationPolicy:"), enabled ? 1 : 0);
    }
}
