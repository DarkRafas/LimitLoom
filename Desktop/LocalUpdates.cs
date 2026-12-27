using System.Diagnostics;
using System.IO.Compression;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace LimitLoom;

internal sealed record Package(string Version, string Platform, string Sha256);
internal static class LocalUpdates
{
    // Unsigned handoff is strictly for private preview packages.
#if PRIVATE_PREVIEW
    internal static bool Enabled => true;
#else
    internal static bool Enabled => false;
#endif
    public static readonly Version Current = Version.Parse(typeof(App).Assembly.GetName().Version!.ToString(3));
    public static readonly string Rid = RuntimeInformation.RuntimeIdentifier;
    public static readonly string Inbox = Path.Combine(LocalFiles.Root,"updates");
    static string Versions => Path.Combine(LocalFiles.Root,"versions",Rid);
    static string Active => Path.Combine(Versions,"active.json");
    static string Host => OperatingSystem.IsWindows() ? "LimitLoom.exe" : "LimitLoom";
    static string Folder(Package p) => Path.Combine(Versions,p.Version+"-"+p.Sha256);
    static bool Valid(Package p) => p.Platform == Rid && Version.TryParse(p.Version,out var v) &&
        v.ToString()==p.Version && v.Build>=0 && v.Revision<0 &&
        Regex.IsMatch(p.Sha256 ?? "",@"\A[A-Fa-f0-9]{64}\z");
    static Package? Read(string file)
    {
        if (!File.Exists(file)) return null;
        if (new FileInfo(file).Length>4096) throw new InvalidDataException();
        var p = JsonSerializer.Deserialize<Package>(File.ReadAllText(file));
        return p != null && Valid(p) ? p : throw new InvalidDataException();
    }
    public static Package? Check(string inbox)
    {
        if(!Enabled) return null;
        var p = Read(Path.Combine(inbox,Rid+".json"));
        return p!=null && Version.Parse(p.Version)>Current ? p : null;
    }

    public static string Stage(Package p, string inbox, string root)
    {
        if (!Enabled || !Valid(p) || Version.Parse(p.Version)<=Current) throw new InvalidDataException();
        using var file = File.OpenRead(Path.Combine(inbox,$"LimitLoom-{p.Version}-{Rid}.zip"));
        if (file.Length>256L*1024*1024 || !Convert.ToHexString(SHA256.HashData(file)).Equals(p.Sha256,StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Package checksum mismatch");
        file.Position=0;
        using var zip = new ZipArchive(file,ZipArchiveMode.Read);
        if (zip.Entries.Count is 0 or > 1000 || zip.Entries.Sum(e=>e.Length)>512L*1024*1024)
            throw new InvalidDataException("Invalid size");
        var names=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach(var e in zip.Entries)
            if (!Regex.IsMatch(e.FullName,@"\A[A-Za-z0-9_+-][A-Za-z0-9_.+-]*\z") ||
                e.FullName.EndsWith('.') || !names.Add(e.FullName)) throw new InvalidDataException("Invalid archive entry");
        foreach (var name in new[]{Host,"LimitLoom.dll","LimitLoom.runtimeconfig.json","Usage.dll","claude_status.py"})
            if(zip.GetEntry(name)==null)throw new InvalidDataException("Incomplete package");
        string stage=Path.Combine(root,"stage-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(stage);
        try
        {
            foreach(var e in zip.Entries) e.ExtractToFile(Path.Combine(stage,e.FullName));
            using(var metadata=JsonDocument.Parse(File.ReadAllText(Path.Combine(stage,"LimitLoom.deps.json"))))
            {
                var target=metadata.RootElement.GetProperty("runtimeTarget").GetProperty("name").GetString();
                if(target==null || !target.EndsWith("/"+Rid,StringComparison.Ordinal))
                    throw new InvalidDataException("Wrong runtime");
            }
            string dll=Path.Combine(stage,"LimitLoom.dll");
            var assembly=AssemblyName.GetAssemblyName(dll);
            if(assembly.Name!="LimitLoom" || assembly.Version?.ToString(3)!=p.Version)
                throw new InvalidDataException("Unexpected application version");
            if(!OperatingSystem.IsWindows())
                File.SetUnixFileMode(Path.Combine(stage,Host),UnixFileMode.UserRead|UnixFileMode.UserWrite|UnixFileMode.UserExecute);
            return stage;
        }
        catch { Directory.Delete(stage,true); throw; }
    }

    static void Launch(string folder, string? marker=null)
    {
        var info=new ProcessStartInfo(Path.Combine(folder,Host)){UseShellExecute=false,WorkingDirectory=folder};
        if(marker!=null) info.Environment["LIMITLOOM_READY"]=marker;
        using var process=Process.Start(info) ?? throw new IOException();
    }

    // Only a successfully opened new dashboard can acknowledge the handoff.
    public static void Ready()
    {
        if(!Enabled)return;
        var value=Environment.GetEnvironmentVariable("LIMITLOOM_READY");
        if(!Guid.TryParseExact(value,"N",out _))return;
        Environment.SetEnvironmentVariable("LIMITLOOM_READY",null);
        try { File.WriteAllText(Path.Combine(Versions,value+".ready"),"ready"); } catch { }
    }
    public static bool Redirect(string[] args)
    {
        if(!Enabled || args.Length!=0 || Environment.GetEnvironmentVariable("LIMITLOOM_READY")!=null) return false;
        try
        {
            var p=Read(Active);
            if(p==null || Version.Parse(p.Version)<=Current)return false;
            Launch(Folder(p)); return true;
        }
        catch { return false; }
    }
    public static async Task Install(Package p)
    {
        var stage=await Task.Run(()=>Stage(p,Inbox,Versions));
        string folder=Folder(p);
        if(Directory.Exists(folder))
        {
            // Never overwrite a running or previously installed build.
            Directory.Delete(stage,true);
            throw new IOException("Version already installed");
        }
        Directory.Move(stage,folder);
        var token=Guid.NewGuid().ToString("N");
        var marker=Path.Combine(Versions,token+".ready");
        await Task.Run(()=>Launch(folder,token));
        for(int i=0;i<450;i++)
        {
            await Task.Delay(200);
            if(!File.Exists(marker)) continue;
            File.Delete(marker);
            LocalFiles.Write(Active,JsonSerializer.Serialize(p));
            return;
        }
        throw new IOException("New version failed to start");
    }
}
