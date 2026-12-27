using System.Security;
using Microsoft.Win32;
using UsageTracking;

namespace LimitLoom;

internal sealed class AlertHistory
{
    public long Reset { get; set; }
    public int Highest { get; set; }

    public bool Observe(Sample? sample, long now)
    {
        if (sample is null || sample.resets_at <= now || sample.resets_at < Reset) return false;
        if (Reset != sample.resets_at) { Reset = sample.resets_at; Highest = 0; }
        int level = sample.used_percent switch { >=95 => 95, >=90 => 90, >=75 => 75, _ => 0 };
        if (level <= Highest) return false;
        Highest = level;
        return true;
    }
}

internal static class Login
{
    const string Run = @"Software\Microsoft\Windows\CurrentVersion\Run";
    const string Name = "LimitLoom";
    static string Exe => Environment.ProcessPath ?? throw new IOException("No executable path");
    static string Home => Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
    static string Config => Environment.GetEnvironmentVariable("XDG_CONFIG_HOME") is string s && Path.IsPathFullyQualified(s)
        ? s : Path.Combine(Home, ".config");
    static string FilePath => OperatingSystem.IsMacOS()
        ? Path.Combine(Home, "Library", "LaunchAgents", "local.limitloom.desktop.plist")
        : Path.Combine(Config, "autostart", "limitloom.desktop");

    internal static string Entry(string exe, bool mac)
    {
        if (exe.IndexOfAny(['\r','\n']) >= 0) throw new IOException("Invalid startup path");
        if (mac) return $"""
            <?xml version="1.0" encoding="UTF-8"?>
            <plist version="1.0"><dict>
            <key>Label</key><string>local.limitloom.desktop</string>
            <key>ProgramArguments</key><array><string>{SecurityElement.Escape(exe)}</string></array>
            <key>RunAtLoad</key><true/>
            </dict></plist>
            """;
        string escaped = exe.Replace("\\","\\\\").Replace("\"","\\\"").Replace("$","\\$").Replace("`","\\`")
            .Replace("%","%%").Replace("\\","\\\\");
        return $"[Desktop Entry]\nType=Application\nName=LimitLoom\nExec=\"{escaped}\"\nTerminal=false\n";
    }

    public static bool Enabled()
    {
        if (OperatingSystem.IsWindows())
        {
            using var key = Registry.CurrentUser.OpenSubKey(Run);
            return key?.GetValue(Name) is string;
        }
        return File.Exists(FilePath);
    }

    public static void Set(bool enable)
    {
        if (Path.GetFileNameWithoutExtension(Exe) != Name) throw new IOException("Use a published build");
        if (OperatingSystem.IsWindows())
        {
            using var key = Registry.CurrentUser.CreateSubKey(Run);
            if (enable) key.SetValue(Name, $"\"{Exe}\"");
            else key.DeleteValue(Name,false);
        }
        else if (enable) LocalFiles.Write(FilePath, Entry(Exe, OperatingSystem.IsMacOS()));
        else File.Delete(FilePath);
    }
}

internal static class LocalFiles
{
#if TEST_MILESTONE
    public static bool TestMode => true;
    public static readonly string Root = Environment.GetEnvironmentVariable("LIMITLOOM_TEST_HOME") ?? throw new IOException();
#else
    public static bool TestMode => false;
    public static readonly string Root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".limitloom");
#endif
    public static void Write(string path, string text)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        string temp = path + "." + Guid.NewGuid().ToString("N");
        try { File.WriteAllText(temp, text); File.Move(temp,path,true); }
        finally { if (File.Exists(temp)) File.Delete(temp); }
    }
}
