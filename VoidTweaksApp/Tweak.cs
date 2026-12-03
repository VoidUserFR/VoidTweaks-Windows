using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace VoidTweaks;

public class Tweak
{
    [JsonPropertyName("id")] public string Id { get; set; } = "";
    [JsonPropertyName("name")] public string Name { get; set; } = "";
    [JsonPropertyName("category")] public string Category { get; set; } = "";
    [JsonPropertyName("description")] public string Description { get; set; } = "";
    [JsonPropertyName("impact")] public string Impact { get; set; } = "";
    [JsonPropertyName("risk")] public string Risk { get; set; } = "";
    [JsonPropertyName("requiresAdmin")] public bool RequiresAdmin { get; set; }
    [JsonPropertyName("needsRestart")] public bool NeedsRestart { get; set; }
    [JsonPropertyName("reversible")] public bool Reversible { get; set; }
    [JsonPropertyName("apply")] public List<string> Apply { get; set; } = new();
    [JsonPropertyName("revert")] public List<string> Revert { get; set; } = new();
}

public class Catalog
{
    [JsonPropertyName("categories")] public List<string> Categories { get; set; } = new();
    [JsonPropertyName("tweaks")] public List<Tweak> Tweaks { get; set; } = new();
}

public class Preset
{
    [JsonPropertyName("id")] public string Id { get; set; } = "";
    [JsonPropertyName("name")] public string Name { get; set; } = "";
    [JsonPropertyName("description")] public string Description { get; set; } = "";
    [JsonPropertyName("mode")] public string? Mode { get; set; }
    [JsonPropertyName("apply")] public List<string> Apply { get; set; } = new();
}
public class PresetFile { [JsonPropertyName("presets")] public List<Preset> Presets { get; set; } = new(); }

public class StartupRec
{
    public string Id { get; set; } = ""; public string Name { get; set; } = ""; public string Cmd { get; set; } = "";
    public string Source { get; set; } = ""; public string Type { get; set; } = "reg"; public string Hive { get; set; } = "";
    public string? FilePath { get; set; } public string? DisabledPath { get; set; } public bool Admin { get; set; } public bool Enabled { get; set; }
}

public static class Engine
{
    public static readonly HashSet<string> Actions = new(StringComparer.OrdinalIgnoreCase)
    { "clean-temp","clean-windows-temp","net-flush-dns","fix-wu-reset","fix-sfc-dism","fix-network-reset","fix-usb-detect","maint-free-ram",
      "maint-purge-standby","maint-trim-ssd","maint-empty-recyclebin","maint-benchmark","maint-network-test",
      "maint-clear-store-cache","maint-clear-thumbnails","maint-restart-explorer","maint-dns-benchmark",
      "fix-icon-cache","fix-firewall-reset","maint-reregister-store" };

    public record AppInfo(string Name, string Id, string Cat);
    public static readonly List<AppInfo> Apps = new()
    {
        // Browsers
        new("Google Chrome", "Google.Chrome", "Browsers"), new("Firefox", "Mozilla.Firefox", "Browsers"),
        new("Brave", "Brave.Brave", "Browsers"), new("Opera GX", "Opera.OperaGX", "Browsers"),
        // Gaming
        new("Steam", "Valve.Steam", "Gaming"), new("Discord", "Discord.Discord", "Gaming"),
        new("Epic Games", "EpicGames.EpicGamesLauncher", "Gaming"), new("Ubisoft Connect", "Ubisoft.Connect", "Gaming"),
        new("GOG Galaxy", "GOG.Galaxy", "Gaming"),
        // Media
        new("VLC", "VideoLAN.VLC", "Media"), new("Spotify", "Spotify.Spotify", "Media"),
        new("OBS Studio", "OBSProject.OBSStudio", "Media"), new("Audacity", "Audacity.Audacity", "Media"),
        // Dev
        new("VS Code", "Microsoft.VisualStudioCode", "Dev"), new("Git", "Git.Git", "Dev"),
        new("Notepad++", "Notepad++.Notepad++", "Dev"), new("Python 3", "Python.Python.3.12", "Dev"),
        new("Windows Terminal", "Microsoft.WindowsTerminal", "Dev"),
        // Utilities
        new("7-Zip", "7zip.7zip", "Utilities"), new("PowerToys", "Microsoft.PowerToys", "Utilities"),
        new("qBittorrent", "qBittorrent.qBittorrent", "Utilities"), new("Everything", "voidtools.Everything", "Utilities"),
        new("ShareX", "ShareX.ShareX", "Utilities"),
    };
    public static string InstallApp(string id) => RunCommands(new[] { $"winget install --id {id} -e --silent --accept-source-agreements --accept-package-agreements" });
    public static string UpdateAllApps() => RunCommands(new[] { "winget upgrade --all --silent --accept-source-agreements --accept-package-agreements" });
    public static string ScheduleMaintenance() => RunCommands(new[] { "schtasks /Create /SC WEEKLY /D SUN /ST 12:00 /F /TN \"VoidTweaks Maintenance\" /TR \"powershell -NoProfile -WindowStyle Hidden -Command \\\"ipconfig /flushdns; Get-ChildItem $env:TEMP -Recurse -Force -ErrorAction SilentlyContinue | Remove-Item -Recurse -Force -ErrorAction SilentlyContinue\\\"\"" });

    public static List<Preset> LoadPresets()
    {
        try { return JsonSerializer.Deserialize<PresetFile>(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "presets.json")))?.Presets ?? new(); }
        catch { return new(); }
    }

    public static bool IsIssue(Tweak t)
    {
        if (t.Id == "fix-wu-service")
            return new[] { "wuauserv", "UsoSvc", "bits" }.Any(n => ReadReg($"HKLM\\SYSTEM\\CurrentControlSet\\Services\\{n}", "Start") == "4");
        if (t.Id == "fix-wu-policy")
            return ReadReg("HKLM\\SOFTWARE\\Policies\\Microsoft\\Windows\\WindowsUpdate\\AU", "NoAutoUpdate") == "1";
        return false;
    }

    public static string RestorePoint()
        => RunOne("Enable-ComputerRestore -Drive \"$env:SystemDrive\\\" -ErrorAction SilentlyContinue; Checkpoint-Computer -Description 'VoidTweaks' -RestorePointType MODIFY_SETTINGS -ErrorAction SilentlyContinue; 'Restore point requested.'");

    private static string BackupPath => Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.LocalApplicationData), "VoidTweaks", "startup-backup.json");
    private static List<StartupRec> LoadBackup() { try { return JsonSerializer.Deserialize<List<StartupRec>>(File.ReadAllText(BackupPath)) ?? new(); } catch { return new(); } }
    private static void SaveBackup(List<StartupRec> r) { try { Directory.CreateDirectory(Path.GetDirectoryName(BackupPath)!); File.WriteAllText(BackupPath, JsonSerializer.Serialize(r)); } catch { } }

    public static List<StartupRec> StartupItems()
    {
        var list = new List<StartupRec>();
        void FromRun(string hive, Microsoft.Win32.RegistryKey root, bool admin)
        {
            try
            {
                using var k = root.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run");
                if (k != null) foreach (var n in k.GetValueNames())
                        list.Add(new StartupRec { Id = $"reg|{hive}|{n}", Name = n, Cmd = k.GetValue(n)?.ToString() ?? "", Source = $"{hive} Run", Type = "reg", Hive = hive, Admin = admin, Enabled = true });
            }
            catch { }
        }
        FromRun("HKCU", Microsoft.Win32.Registry.CurrentUser, false);
        FromRun("HKLM", Microsoft.Win32.Registry.LocalMachine, true);
        foreach (var (folder, src, admin) in new[] {
            (System.Environment.GetFolderPath(System.Environment.SpecialFolder.Startup), "Startup folder", false),
            (System.Environment.GetFolderPath(System.Environment.SpecialFolder.CommonStartup), "All-users Startup", true) })
        {
            try
            {
                foreach (var f in Directory.GetFiles(folder).Where(f => !f.EndsWith("desktop.ini", StringComparison.OrdinalIgnoreCase)))
                    list.Add(new StartupRec { Id = $"file|{src}|{Path.GetFileName(f)}", Name = Path.GetFileNameWithoutExtension(f), Cmd = f, Source = src, Type = "file", FilePath = f, Admin = admin, Enabled = true });
            }
            catch { }
        }
        foreach (var b in LoadBackup()) { b.Enabled = false; list.Add(b); }
        return list.OrderBy(x => x.Enabled ? 0 : 1).ThenBy(x => x.Name).ToList();
    }

    public static void DisableStartup(StartupRec it)
    {
        var bk = LoadBackup();
        if (it.Type == "reg")
        {
            try { var root = it.Hive == "HKLM" ? Microsoft.Win32.Registry.LocalMachine : Microsoft.Win32.Registry.CurrentUser; using var k = root.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true); k?.DeleteValue(it.Name, false); } catch { }
        }
        else
        {
            try { var dir = Path.Combine(Path.GetDirectoryName(BackupPath)!, "startup-disabled"); Directory.CreateDirectory(dir); var dest = Path.Combine(dir, Path.GetFileName(it.FilePath!)); if (File.Exists(it.FilePath)) File.Move(it.FilePath!, dest, true); it.DisabledPath = dest; } catch { }
        }
        bk.Add(it); SaveBackup(bk);
    }

    public static void EnableStartup(StartupRec it)
    {
        var bk = LoadBackup(); var rec = bk.FirstOrDefault(x => x.Id == it.Id); if (rec == null) return;
        if (rec.Type == "reg")
        {
            try { var root = rec.Hive == "HKLM" ? Microsoft.Win32.Registry.LocalMachine : Microsoft.Win32.Registry.CurrentUser; using var k = root.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true); k?.SetValue(rec.Name, rec.Cmd); } catch { }
        }
        else if (!string.IsNullOrEmpty(rec.DisabledPath) && File.Exists(rec.DisabledPath))
        {
            try { File.Move(rec.DisabledPath!, rec.FilePath!, true); } catch { }
        }
        bk.RemoveAll(x => x.Id == it.Id); SaveBackup(bk);
    }

    public static Catalog Load()
    {
        try
        {
            var path = Path.Combine(AppContext.BaseDirectory, "tweaks.json");
            var json = File.ReadAllText(path);
            return JsonSerializer.Deserialize<Catalog>(json) ?? new Catalog();
        }
        catch (Exception ex)
        {
            // A missing/corrupt tweaks.json must not stop the app from opening.
            App.Log("Tweak.Load", ex);
            return new Catalog();
        }
    }

    // Reuse the exact command strings by running them through PowerShell.
    public static string RunCommands(IEnumerable<string> cmds)
    {
        var sb = new StringBuilder();
        foreach (var c in cmds)
        {
            sb.AppendLine("> " + c);
            try
            {
                var psi = new ProcessStartInfo("powershell.exe")
                {
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                };
                psi.ArgumentList.Add("-NoProfile");
                psi.ArgumentList.Add("-ExecutionPolicy");
                psi.ArgumentList.Add("Bypass");
                psi.ArgumentList.Add("-Command");
                psi.ArgumentList.Add(c);
                using var p = Process.Start(psi)!;
                string o = p.StandardOutput.ReadToEnd();
                string e = p.StandardError.ReadToEnd();
                p.WaitForExit();
                if (!string.IsNullOrWhiteSpace(o)) sb.AppendLine("  " + o.Trim());
                if (!string.IsNullOrWhiteSpace(e)) sb.AppendLine("  " + e.Trim());
            }
            catch (Exception ex) { sb.AppendLine("  ERROR: " + ex.Message); }
        }
        return sb.ToString();
    }

    // Basic status detection for registry tweaks: reg add "KEY" /v NAME /t TYPE /d VAL /f
    // ---- scan cache for non-registry tweaks (populated by RefreshScan, read by State) ----
    public static bool ScanReady { get; private set; }
    private static HashSet<string> _appx = new(StringComparer.OrdinalIgnoreCase);
    private static string _powerActive = "", _bcdedit = "";
    private static bool? _mm = null;

    // One PowerShell spawn gathers everything State() can't read from the registry: installed Appx
    // packages, the active power scheme, boot-config values, and memory-compression state.
    public static void RefreshScan()
    {
        try
        {
            var cmd = "Write-Output '###APPX'; Get-AppxPackage | ForEach-Object { $_.Name }; "
                    + "Write-Output '###POWER'; powercfg /getactivescheme; "
                    + "Write-Output '###BCD'; bcdedit /enum '{current}'; "
                    + "Write-Output '###MM'; try { [string](Get-MMAgent).MemoryCompression } catch {}; "
                    + "Write-Output '###END'";
            var outp = RunOne(cmd);
            var appx = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var bcd = new System.Text.StringBuilder();
            string power = ""; bool? mm = null; string sec = "";
            foreach (var raw in (outp ?? "").Replace("\r", "").Split('\n'))
            {
                var line = raw;
                if (line.StartsWith("###")) { sec = line; continue; }
                switch (sec)
                {
                    case "###APPX": if (line.Trim().Length > 0) appx.Add(line.Trim()); break;
                    case "###POWER": power += line + " "; break;
                    case "###BCD": bcd.AppendLine(line); break;
                    case "###MM": var m = line.Trim(); if (m.Length > 0 && mm == null) mm = m.Equals("True", StringComparison.OrdinalIgnoreCase); break;
                }
            }
            _appx = appx; _powerActive = power; _bcdedit = bcd.ToString(); _mm = mm;
            ScanReady = true;
        }
        catch { }
    }

    public static string State(Tweak t)
    {
        if (Actions.Contains(t.Id)) return "action";
        foreach (var c in t.Apply)
        {
            var m = Regex.Match(c, "reg add \"([^\"]+)\" /v (\\S+) /t (\\S+) /d (\\S+) /f");
            if (!m.Success) continue;
            var cur = ReadReg(m.Groups[1].Value, m.Groups[2].Value);
            var want = m.Groups[4].Value;
            if (cur == null) return "default";
            if (long.TryParse(cur, out var a) && long.TryParse(want, out var b)) return a == b ? "applied" : "custom";
            return string.Equals(cur, want, StringComparison.OrdinalIgnoreCase) ? "applied" : "custom";
        }
        var joined = string.Join(" ", t.Apply);
        var first = t.Apply.Count > 0 ? t.Apply[0] : "";

        // service tweaks: Set-Service -Name X -StartupType ...  -> registry Start value
        var svc = Regex.Match(joined, @"Set-Service -Name (\w+) -StartupType (\w+)");
        if (svc.Success)
        {
            var start = ReadReg($"HKLM\\SYSTEM\\CurrentControlSet\\Services\\{svc.Groups[1].Value}", "Start");
            if (start != null && int.TryParse(start, out var sv))
            {
                int want = svc.Groups[2].Value switch { "Disabled" => 4, "Automatic" => 2, "Manual" => 3, _ => -1 };
                return sv == want ? "applied" : "default";
            }
        }

        // reg add that only creates a key (no /d value) -> applied when the key exists
        var addKey = Regex.Match(first, @"^reg add ""([^""]+)""", RegexOptions.IgnoreCase);
        if (addKey.Success && !Regex.IsMatch(first, @"\s/d\s", RegexOptions.IgnoreCase))
            return RegKeyExists(addKey.Groups[1].Value) ? "applied" : "default";
        // reg delete a value -> applied when it's gone
        var delVal = Regex.Match(first, @"^reg delete ""([^""]+)"" /v (\S+) /f", RegexOptions.IgnoreCase);
        if (delVal.Success)
            return ReadReg(delVal.Groups[1].Value, delVal.Groups[2].Value) == null ? "applied" : "default";
        // reg delete a key -> applied when it's gone
        var delKey = Regex.Match(first, @"^reg delete ""([^""]+)"" /f", RegexOptions.IgnoreCase);
        if (delKey.Success)
            return RegKeyExists(delKey.Groups[1].Value) ? "default" : "applied";

        // powercfg /hibernate off -> registry HibernateEnabled == 0 (fast, no scan needed)
        if (Regex.IsMatch(joined, @"powercfg\s+/?hibernate\s+off", RegexOptions.IgnoreCase))
        {
            var he = ReadReg("HKLM\\SYSTEM\\CurrentControlSet\\Control\\Power", "HibernateEnabled");
            return he == null ? "na" : (he == "0" ? "applied" : "default");
        }

        // ---- the rest need a scan; show "na" (neutral) until one has run ----
        // Appx debloat: Get-AppxPackage *X* | Remove-AppxPackage  -> applied when the package is gone
        if (joined.Contains("Remove-AppxPackage"))
        {
            var mp = Regex.Match(joined, @"Get-AppxPackage\s+\*?([A-Za-z0-9._]+?)\*?\s*\|");
            if (mp.Success)
            {
                if (!ScanReady) return "na";
                var pat = mp.Groups[1].Value;
                return _appx.Any(n => n.IndexOf(pat, StringComparison.OrdinalIgnoreCase) >= 0) ? "default" : "applied";
            }
        }
        // powercfg /setactive GUID -> active scheme matches
        var pm = Regex.Match(joined, @"powercfg\s+/setactive\s+([0-9a-fA-F-]{36})", RegexOptions.IgnoreCase);
        if (pm.Success)
            return !ScanReady ? "na" : (_powerActive.IndexOf(pm.Groups[1].Value, StringComparison.OrdinalIgnoreCase) >= 0 ? "applied" : "default");
        // bcdedit /set KEY VALUE -> boot config shows it
        var bs = Regex.Match(joined, @"bcdedit\s+/set\s+(\w+)\s+(\w+)", RegexOptions.IgnoreCase);
        if (bs.Success)
            return !ScanReady ? "na" : (Regex.IsMatch(_bcdedit, @"(?im)^\s*" + Regex.Escape(bs.Groups[1].Value) + @"\s+" + Regex.Escape(bs.Groups[2].Value) + @"\b") ? "applied" : "default");
        // bcdedit /deletevalue KEY -> applied when the key is absent
        var bd = Regex.Match(joined, @"bcdedit\s+/deletevalue\s+(\w+)", RegexOptions.IgnoreCase);
        if (bd.Success)
            return !ScanReady ? "na" : (Regex.IsMatch(_bcdedit, @"(?im)^\s*" + Regex.Escape(bd.Groups[1].Value) + @"\b") ? "default" : "applied");
        // Disable-MMAgent -MemoryCompression -> MemoryCompression is False
        if (joined.Contains("Disable-MMAgent", StringComparison.OrdinalIgnoreCase) && joined.Contains("MemoryCompression", StringComparison.OrdinalIgnoreCase))
            return !ScanReady || _mm == null ? "na" : (_mm == false ? "applied" : "default");

        return "na";
    }

    private static bool RegKeyExists(string keyPath)
    {
        try
        {
            int i = keyPath.IndexOf('\\');
            if (i < 0) return false;
            string root = keyPath.Substring(0, i).ToUpperInvariant();
            string sub = keyPath.Substring(i + 1);
            Microsoft.Win32.RegistryKey baseKey = root switch
            {
                "HKLM" or "HKEY_LOCAL_MACHINE" => Microsoft.Win32.Registry.LocalMachine,
                "HKCU" or "HKEY_CURRENT_USER" => Microsoft.Win32.Registry.CurrentUser,
                "HKCR" or "HKEY_CLASSES_ROOT" => Microsoft.Win32.Registry.ClassesRoot,
                _ => Microsoft.Win32.Registry.CurrentUser
            };
            using var k = baseKey.OpenSubKey(sub);
            return k != null;
        }
        catch { return false; }
    }

    public static readonly HashSet<string> Critical = new(StringComparer.OrdinalIgnoreCase)
    { "system","idle","registry","memcompression","smss","csrss","wininit","winlogon","services","lsass","lsaiso",
      "fontdrvhost","dwm","explorer","svchost","taskhostw","ctfmon","runtimebroker","sihost","shellexperiencehost",
      "startmenuexperiencehost","searchhost","searchindexer","textinputhost","wudfhost","dllhost","conhost","audiodg",
      "spoolsv","rundll32","msmpeng","nissrv","securityhealthservice","securityhealthsystray","lockapp","logonui",
      "smartscreen","applicationframehost","systemsettings","wmiprvse","dashost","sgrmbroker","powershell","pwsh",
      "windowsterminal","voidtweaks","dotnet" };

    public static readonly HashSet<string> Useless = new(StringComparer.OrdinalIgnoreCase)
    { "cortana","searchapp","yourphone","phoneexperiencehost","gamebar","gamebarft","gamebarftserver",
      "gamebarpresencewriter","widgets","widgetservice","onedrive","msteams","teams","skypeapp","feedbackhub",
      "gethelp","clipchamp","mixedrealityportal","peopleexperiencehost" };

    public record ProcInfo(string Name, int Count, long Mem, string Type);

    public static List<ProcInfo> Processes()
    {
        int me = Process.GetCurrentProcess().Id;
        return Process.GetProcesses().Where(p => p.Id != me)
            .GroupBy(p => p.ProcessName)
            .Select(g =>
            {
                long mem = 0;
                foreach (var p in g) { try { mem += p.WorkingSet64; } catch { } }
                string n = g.Key.ToLowerInvariant();
                string type = Critical.Contains(n) ? "system" : Useless.Contains(n) ? "useless" : "other";
                return new ProcInfo(g.Key, g.Count(), mem, type);
            })
            .Where(x => x.Mem > 20L * 1024 * 1024 || x.Type == "useless")
            .OrderByDescending(x => x.Mem).ToList();
    }

    public static string RunOne(string cmd)
    {
        try
        {
            var psi = new ProcessStartInfo("powershell.exe") { RedirectStandardOutput = true, UseShellExecute = false, CreateNoWindow = true };
            psi.ArgumentList.Add("-NoProfile"); psi.ArgumentList.Add("-Command"); psi.ArgumentList.Add(cmd);
            using var p = Process.Start(psi)!;
            var o = p.StandardOutput.ReadToEnd(); p.WaitForExit();
            return o.Trim();
        }
        catch { return ""; }
    }

    public static void EndProcess(string name)
    {
        foreach (var p in Process.GetProcessesByName(name)) { try { p.Kill(); } catch { } }
    }

    public static string Boost(bool admin)
    {
        var actions = Path.Combine(AppContext.BaseDirectory, "OpenTweaks.Actions.ps1");
        var cmds = new List<string>();
        if (File.Exists(actions))
        {
            cmds.Add($". '{actions}'; Optimize-RAM");
            if (admin) cmds.Add($". '{actions}'; Clear-StandbyList");
            cmds.Add($". '{actions}'; Clear-TempFiles");
        }
        cmds.Add("ipconfig /flushdns | Out-Null; 'Flushed the DNS resolver cache.'");
        return RunCommands(cmds);
    }

    private static string ActionsPath => Path.Combine(AppContext.BaseDirectory, "OpenTweaks.Actions.ps1");
    public static string NetInfo()
    {
        var s = "$l=@(); $a=Get-NetAdapter | Where-Object Status -eq 'Up' | Select-Object -First 1; "
              + "if($a){$l+=\"Adapter : $($a.Name) - $($a.LinkSpeed)\"}; "
              + "$w=netsh wlan show interfaces 2>$null; "
              + "foreach($k in 'SSID','Signal','Radio type','Channel','Receive rate','Transmit rate'){ $m=$w | Select-String (\"^\\s*\"+$k+\"\\s*:\") | Select-Object -First 1; if($m){$l+=(($m.ToString()).Trim())} }; "
              + "if($l.Count -eq 0){$l+='No active adapter found.'}; $l -join \"`r`n\"";
        return RunOne(s);
    }
    public static string NetTest() => File.Exists(ActionsPath) ? RunOne($". '{ActionsPath}'; Invoke-NetworkTest") : "Actions file missing.";
    public static string DnsBench() => File.Exists(ActionsPath) ? RunOne($". '{ActionsPath}'; Invoke-DnsBenchmark") : "Actions file missing.";
    public static string Benchmark() => File.Exists(ActionsPath) ? RunOne($". '{ActionsPath}'; Invoke-QuickBenchmark") : "Actions file missing.";

    // Live NVIDIA GPU stats via nvidia-smi. Returns "util,temp,coreMHz,memMHz,powerW,fan" or "" if unavailable.
    public static string GpuLive()
    {
        var s = "& nvidia-smi --query-gpu=utilization.gpu,temperature.gpu,clocks.current.graphics,clocks.current.memory,power.draw,fan.speed --format=csv,noheader,nounits 2>$null";
        var o = RunOne(s);
        return (o ?? "").Trim();
    }
    public static double DiskUsedPercent()
    {
        try { var d = new DriveInfo(Path.GetPathRoot(System.Environment.SystemDirectory)!); return 100.0 * (d.TotalSize - d.AvailableFreeSpace) / d.TotalSize; } catch { return -1; }
    }

    // ---- Windows Defender (built-in) deep scanning ----
    public static string DefenderUpdate() => RunOne("try { Update-MpSignature -ErrorAction Stop; 'Virus definitions updated to the latest.' } catch { 'Could not update definitions (need internet / admin): ' + $_.Exception.Message }");
    public static string DefenderScan(string kind)
    {
        // kind = Quick or Full
        var s = "try { "
              + $"Start-MpScan -ScanType {kind}Scan -ErrorAction Stop; "
              + "$t = @(Get-MpThreat | Where-Object { $_.IsActive }); "
              + $"if ($t.Count -gt 0) {{ \"{kind} scan done - {{0}} ACTIVE threat(s) found. Open Windows Security to quarantine/remove.\" -f $t.Count }} "
              + $"else {{ '{kind} scan done - no active threats found. You are clean.' }} "
              + "} catch { 'Scan could not run: ' + $_.Exception.Message }";
        return RunOne(s);
    }
    public static string DefenderOffline() => RunOne("try { Start-MpWDOScan -ErrorAction Stop; 'Offline scan scheduled - your PC will REBOOT shortly and scan before Windows loads.' } catch { 'Could not start offline scan (needs admin): ' + $_.Exception.Message }");

    private static string DataDir => Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.LocalApplicationData), "VoidTweaks");
    private static string UserPresetPath => Path.Combine(DataDir, "user-presets.json");
    public static List<Preset> LoadUserPresets()
    {
        try { return JsonSerializer.Deserialize<PresetFile>(File.ReadAllText(UserPresetPath))?.Presets ?? new(); } catch { return new(); }
    }
    public static void SaveUserPresets(List<Preset> list)
    {
        try { Directory.CreateDirectory(DataDir); File.WriteAllText(UserPresetPath, JsonSerializer.Serialize(new PresetFile { Presets = list }, new JsonSerializerOptions { WriteIndented = true })); } catch { }
    }
    public static string ExportProfile(IEnumerable<string> appliedIds, string path)
    {
        try
        {
            var ids = appliedIds.ToList();
            File.WriteAllText(path, JsonSerializer.Serialize(new PresetFile { Presets = new() { new Preset { Name = "Exported profile", Description = "VoidTweaks export", Apply = ids } } }, new JsonSerializerOptions { WriteIndented = true }));
            return $"Exported {ids.Count} tweak(s) to {path}";
        }
        catch (Exception e) { return "Export failed: " + e.Message; }
    }
    public static List<string> ImportProfile(string path)
    {
        try { return JsonSerializer.Deserialize<PresetFile>(File.ReadAllText(path))?.Presets?.FirstOrDefault()?.Apply ?? new(); } catch { return new(); }
    }
    public static string PurgeStandbyElevated()
    {
        if (!File.Exists(ActionsPath)) return "Actions file missing.";
        var tmp = Path.Combine(Path.GetTempPath(), "voidtweaks_purge.txt");
        try { if (File.Exists(tmp)) File.Delete(tmp); } catch { }
        var cmd = $". '{ActionsPath}'; Clear-StandbyList | Out-File -FilePath '{tmp}' -Encoding utf8";
        try
        {
            var psi = new ProcessStartInfo("powershell.exe") { UseShellExecute = true, Verb = "runas", WindowStyle = ProcessWindowStyle.Hidden };
            psi.ArgumentList.Add("-NoProfile"); psi.ArgumentList.Add("-ExecutionPolicy"); psi.ArgumentList.Add("Bypass");
            psi.ArgumentList.Add("-Command"); psi.ArgumentList.Add(cmd);
            using var p = Process.Start(psi)!; p.WaitForExit();
            if (File.Exists(tmp)) return File.ReadAllText(tmp).Trim();
            return "Standby purge ran (elevated).";
        }
        catch (Exception e) { return "Elevated purge cancelled: " + e.Message; }
    }
    private static string DiscordIdPath => Path.Combine(DataDir, "discord.txt");
    public static string GetDiscordId() { try { return File.Exists(DiscordIdPath) ? File.ReadAllText(DiscordIdPath).Trim() : ""; } catch { return ""; } }
    public static void SetDiscordId(string id) { try { Directory.CreateDirectory(DataDir); File.WriteAllText(DiscordIdPath, id.Trim()); } catch { } }

    private static string AccentPath => Path.Combine(DataDir, "accent.txt");
    public static string GetAccent() { try { return File.Exists(AccentPath) ? File.ReadAllText(AccentPath).Trim() : ""; } catch { return ""; } }
    public static void SetAccent(string hex) { try { Directory.CreateDirectory(DataDir); File.WriteAllText(AccentPath, hex.Trim()); } catch { } }

    private static string ThemePath => Path.Combine(DataDir, "theme.txt");
    public static string GetThemeMode() { try { return File.Exists(ThemePath) ? File.ReadAllText(ThemePath).Trim() : ""; } catch { return ""; } }
    public static void SetThemeMode(string m) { try { Directory.CreateDirectory(DataDir); File.WriteAllText(ThemePath, m.Trim()); } catch { } }

    private static string StylePath => Path.Combine(DataDir, "style.txt");
    public static string GetStyle() { try { return File.Exists(StylePath) ? File.ReadAllText(StylePath).Trim() : ""; } catch { return ""; } }
    public static void SetStyle(string s) { try { Directory.CreateDirectory(DataDir); File.WriteAllText(StylePath, s.Trim()); } catch { } }

    // ---- "what's new": the app version the user last saw the changelog for ----
    private static string SeenVersionPath => Path.Combine(DataDir, "seen-version.txt");
    public static string GetSeenVersion() { try { return File.Exists(SeenVersionPath) ? File.ReadAllText(SeenVersionPath).Trim() : ""; } catch { return ""; } }
    public static void SetSeenVersion(string v) { try { Directory.CreateDirectory(DataDir); File.WriteAllText(SeenVersionPath, (v ?? "").Trim()); } catch { } }

    // ---- auto restore point (opt-in, throttled to once per day before bulk changes) ----
    private static string AutoRestorePath => Path.Combine(DataDir, "autorestore.txt");   // "on" / "off"
    private static string AutoRestoreAskedPath => Path.Combine(DataDir, "autorestore-asked.txt");
    private static string AutoRestoreDatePath => Path.Combine(DataDir, "autorestore-date.txt"); // yyyy-MM-dd of last auto point
    public static bool GetAutoRestore() { try { return File.Exists(AutoRestorePath) && File.ReadAllText(AutoRestorePath).Trim() == "on"; } catch { return false; } }
    public static void SetAutoRestore(bool on) { try { Directory.CreateDirectory(DataDir); File.WriteAllText(AutoRestorePath, on ? "on" : "off"); } catch { } }
    public static bool AutoRestoreAsked() { try { return File.Exists(AutoRestoreAskedPath); } catch { return false; } }
    public static void MarkAutoRestoreAsked() { try { Directory.CreateDirectory(DataDir); File.WriteAllText(AutoRestoreAskedPath, "1"); } catch { } }
    // True once per calendar day; records today's date so later bulk actions the same day skip it.
    public static bool ShouldAutoRestoreToday()
    {
        try
        {
            var today = DateTime.Now.ToString("yyyy-MM-dd");
            var last = File.Exists(AutoRestoreDatePath) ? File.ReadAllText(AutoRestoreDatePath).Trim() : "";
            return last != today;
        }
        catch { return true; }
    }
    public static void MarkAutoRestoreToday() { try { Directory.CreateDirectory(DataDir); File.WriteAllText(AutoRestoreDatePath, DateTime.Now.ToString("yyyy-MM-dd")); } catch { } }

    // ---- change history (audit log of applied / reverted tweaks) ----
    private static string HistoryPath => Path.Combine(DataDir, "history.log");
    public static void RecordHistory(IEnumerable<(string id, string name)> items, string action)
    {
        try
        {
            Directory.CreateDirectory(DataDir);
            var now = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
            var lines = items.Select(it => $"{now}|{action}|{it.id}|{(it.name ?? "").Replace('|', ' ')}");
            if (lines.Any()) File.AppendAllLines(HistoryPath, lines);
        }
        catch { }
    }
    public static List<(string time, string action, string id, string name)> ReadHistory(int max = 40)
    {
        var outp = new List<(string, string, string, string)>();
        try
        {
            if (!File.Exists(HistoryPath)) return outp;
            foreach (var l in File.ReadAllLines(HistoryPath).Reverse())
            {
                if (outp.Count >= max) break;
                var p = l.Split('|');
                if (p.Length < 4) continue;
                outp.Add((p[0], p[1], p[2], p[3]));
            }
        }
        catch { }
        return outp;
    }
    public static void ClearHistory() { try { if (File.Exists(HistoryPath)) File.Delete(HistoryPath); } catch { } }

    // ---- benchmark history (saved runs, newest first) ----
    private static string BenchPath => Path.Combine(DataDir, "benchmarks.log");
    public static void RecordBenchmark(string result)
    {
        try
        {
            Directory.CreateDirectory(DataDir);
            var oneLine = (result ?? "").Replace("\r", " ").Replace("\n", " · ").Trim();
            if (oneLine.Length == 0) return;
            File.AppendAllLines(BenchPath, new[] { DateTime.Now.ToString("yyyy-MM-dd HH:mm") + "  " + oneLine });
        }
        catch { }
    }
    public static List<string> ReadBenchmarks(int max = 8)
    {
        var o = new List<string>();
        try
        {
            if (!File.Exists(BenchPath)) return o;
            foreach (var l in File.ReadAllLines(BenchPath).Reverse())
            {
                if (o.Count >= max) break;
                if (l.Trim().Length > 0) o.Add(l);
            }
        }
        catch { }
        return o;
    }
    public static void ClearBenchmarks() { try { if (File.Exists(BenchPath)) File.Delete(BenchPath); } catch { } }

    private static string LogBarPath => Path.Combine(DataDir, "logbar.txt");
    public static bool GetLogBarVisible() { try { return !(File.Exists(LogBarPath) && File.ReadAllText(LogBarPath).Trim() == "0"); } catch { return true; } }
    public static void SetLogBarVisible(bool v) { try { Directory.CreateDirectory(DataDir); File.WriteAllText(LogBarPath, v ? "1" : "0"); } catch { } }

    private static string WindowPath => Path.Combine(DataDir, "window.txt");
    public static string GetWindowState() { try { return File.Exists(WindowPath) ? File.ReadAllText(WindowPath).Trim() : ""; } catch { return ""; } }
    public static void SetWindowState(string s) { try { Directory.CreateDirectory(DataDir); File.WriteAllText(WindowPath, s); } catch { } }

    // ---- favorites (pinned tweaks) ----
    private static string FavPath => Path.Combine(DataDir, "favorites.txt");
    public static HashSet<string> GetFavorites()
    {
        try { return File.Exists(FavPath) ? new HashSet<string>(File.ReadAllLines(FavPath).Select(x => x.Trim()).Where(x => x.Length > 0), StringComparer.OrdinalIgnoreCase) : new(StringComparer.OrdinalIgnoreCase); }
        catch { return new(StringComparer.OrdinalIgnoreCase); }
    }
    public static bool IsFavorite(string id) => GetFavorites().Contains(id);
    public static bool ToggleFavorite(string id)
    {
        var set = GetFavorites();
        bool now;
        if (set.Contains(id)) { set.Remove(id); now = false; } else { set.Add(id); now = true; }
        try { Directory.CreateDirectory(DataDir); File.WriteAllLines(FavPath, set); } catch { }
        return now;
    }

    // ---- re-apply after Windows Update ----
    // Windows feature/quality updates often reset registry-based tweaks. We save the set of
    // tweak ids the user wants kept, and a Scheduled Task re-asserts them after each update.
    private const string ReapplyTaskName = "VoidTweaks ReApply";
    private static string ReapplySetPath => Path.Combine(DataDir, "reapply-set.txt");

    public static HashSet<string> GetReapplySet()
    {
        try { return File.Exists(ReapplySetPath) ? new HashSet<string>(File.ReadAllLines(ReapplySetPath).Select(x => x.Trim()).Where(x => x.Length > 0), StringComparer.OrdinalIgnoreCase) : new(StringComparer.OrdinalIgnoreCase); }
        catch { return new(StringComparer.OrdinalIgnoreCase); }
    }
    public static void SaveReapplySet(IEnumerable<string> ids)
    {
        try { Directory.CreateDirectory(DataDir); File.WriteAllLines(ReapplySetPath, ids.Select(x => x.Trim()).Where(x => x.Length > 0).Distinct()); } catch { }
    }

    public static bool ReapplyEnabled()
    {
        try { var o = RunOne($"(schtasks /Query /TN \"{ReapplyTaskName}\" 2>$null); $LASTEXITCODE"); return (o ?? "").TrimEnd().EndsWith("0"); }
        catch { return false; }
    }

    // Register a task that fires on Windows Update "installation successful" (System log, EventID 19)
    // and runs this exe with --reapply. Runs as the current user at highest privileges so HKCU tweaks land correctly.
    public static string EnableReapply(IEnumerable<string> ids)
    {
        SaveReapplySet(ids);
        var exe = System.Environment.ProcessPath ?? Path.Combine(AppContext.BaseDirectory, "VoidTweaks.exe");
        var tr = $"\\\"{exe}\\\" --reapply";
        var mo = "*[System[Provider[@Name='Microsoft-Windows-WindowsUpdateClient'] and (EventID=19)]]";
        var cmd = $"schtasks /Create /F /RL HIGHEST /TN \"{ReapplyTaskName}\" /SC ONEVENT /EC System /MO \"{mo}\" /TR \"{tr}\"";
        return RunCommands(new[] { cmd });
    }

    public static string DisableReapply() => RunCommands(new[] { $"schtasks /Delete /F /TN \"{ReapplyTaskName}\"" });

    // Headless path invoked by the scheduled task: re-assert every saved tweak's Apply commands.
    public static string ReapplyNow()
    {
        var set = GetReapplySet();
        if (set.Count == 0) return "Re-apply: nothing saved.";
        var cat = Load();
        var cmds = new List<string>();
        int n = 0;
        foreach (var t in cat.Tweaks)
        {
            if (!set.Contains(t.Id)) continue;
            foreach (var c in t.Apply) cmds.Add(c);
            n++;
        }
        var log = RunCommands(cmds);
        return $"Re-applied {n} tweak(s) after an update.\n{log}";
    }

    // ---- power plans ----
    public static string PowerPlanActive()
    {
        var o = RunOne("$g=(powercfg -getactivescheme); if($g){ ($g -replace '.*\\(','' -replace '\\).*','').Trim() } else {''}");
        return string.IsNullOrWhiteSpace(o) ? "Unknown" : o.Trim();
    }
    // kind: desktop (max performance), laptop (balanced + power saving), balanced (reset)
    public static string ApplyPowerProfile(string kind)
    {
        var cmds = new List<string>();
        if (kind == "desktop")
        {
            // Create (or reuse) our own branded "VoidTweaks Max Performance" scheme from the Ultimate/High-Performance template.
            cmds.Add("$name='VoidTweaks Max Performance'; $ex=(powercfg -list | Select-String ([regex]::Escape($name))); if($ex){ $g=([regex]'[0-9a-fA-F-]{36}').Match($ex.ToString()).Value } else { $d=(powercfg -duplicatescheme e9a42b02-d5df-448d-aa00-03f14749eb61 2>$null); $g=([regex]'[0-9a-fA-F-]{36}').Match([string]$d).Value; if(-not $g){ $d=(powercfg -duplicatescheme 8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c); $g=([regex]'[0-9a-fA-F-]{36}').Match([string]$d).Value }; powercfg -changename $g $name 'VoidTweaks maximum-performance profile' }; powercfg -setactive $g; \"Activated '$name'.\"");
            cmds.Add("powercfg -setacvalueindex SCHEME_CURRENT SUB_PROCESSOR PROCTHROTTLEMIN 100 2>$null; powercfg -setacvalueindex SCHEME_CURRENT 2a737441-1930-4402-8d77-b2bebba308a3 48e6b7a6-50f5-4782-a5d4-53bb8f07e226 0 2>$null; powercfg -change -standby-timeout-ac 0 2>$null; powercfg -change -monitor-timeout-ac 0 2>$null; powercfg -setactive SCHEME_CURRENT; 'Tuned for desktop: 100% min CPU, USB suspend off, no sleep on AC.'");
        }
        else if (kind == "laptop")
        {
            cmds.Add("$name='VoidTweaks Balanced'; $ex=(powercfg -list | Select-String ([regex]::Escape($name))); if($ex){ $g=([regex]'[0-9a-fA-F-]{36}').Match($ex.ToString()).Value } else { $d=(powercfg -duplicatescheme 381b4222-f694-41f0-9685-ff5bb260df2e); $g=([regex]'[0-9a-fA-F-]{36}').Match([string]$d).Value; powercfg -changename $g $name 'VoidTweaks battery-friendly profile' }; powercfg -setactive $g; \"Activated '$name'.\"");
            cmds.Add("powercfg -setdcvalueindex SCHEME_CURRENT SUB_PROCESSOR PROCTHROTTLEMIN 5 2>$null; powercfg -setacvalueindex SCHEME_CURRENT SUB_PROCESSOR PROCTHROTTLEMIN 10 2>$null; powercfg -setdcvalueindex SCHEME_CURRENT 2a737441-1930-4402-8d77-b2bebba308a3 48e6b7a6-50f5-4782-a5d4-53bb8f07e226 1 2>$null; powercfg -change -monitor-timeout-dc 5 2>$null; powercfg -change -standby-timeout-dc 15 2>$null; powercfg -setactive SCHEME_CURRENT; 'Tuned for laptop: low min CPU on battery, USB suspend on, screen sleeps to save power.'");
        }
        else
        {
            cmds.Add("powercfg -setactive 381b4222-f694-41f0-9685-ff5bb260df2e; 'Reset to the default Balanced power plan.'");
        }
        return RunCommands(cmds);
    }

    // ---- network stress / sustained latency test (read-only) ----
    public static string NetStress(string host, int seconds)
    {
        host = string.IsNullOrWhiteSpace(host) ? "1.1.1.1" : host.Trim();
        var times = new List<long>();
        int sent = 0, lost = 0;
        try
        {
            using var ping = new System.Net.NetworkInformation.Ping();
            var end = DateTime.UtcNow.AddSeconds(Math.Clamp(seconds, 5, 120));
            while (DateTime.UtcNow < end)
            {
                sent++;
                try { var r = ping.Send(host, 1000); if (r.Status == System.Net.NetworkInformation.IPStatus.Success) times.Add(r.RoundtripTime); else lost++; }
                catch { lost++; }
                System.Threading.Thread.Sleep(90);
            }
        }
        catch (Exception e) { return "Could not run network test: " + e.Message; }
        if (times.Count == 0) return $"No replies from {host} ({sent} sent, {lost} lost). Host may block ping.";
        double avg = times.Average();
        long min = times.Min(), max = times.Max();
        double jitter = 0; for (int i = 1; i < times.Count; i++) jitter += Math.Abs(times[i] - times[i - 1]);
        jitter = times.Count > 1 ? jitter / (times.Count - 1) : 0;
        double lossPct = sent > 0 ? 100.0 * lost / sent : 0;
        string grade = (jitter < 5 && lossPct < 1) ? "A+  excellent (gaming-grade)" : (jitter < 12 && lossPct < 2) ? "A  very good" : (jitter < 25 && lossPct < 5) ? "B  okay" : "C  unstable — check Wi‑Fi / router";
        return $"Host    {host}   ({sent} pings, {times.Count} ok, {lost} lost)\n"
             + $"Ping    min {min} ms   avg {avg:F0} ms   max {max} ms\n"
             + $"Jitter  {jitter:F1} ms\n"
             + $"Loss    {lossPct:F1} %\n"
             + $"Grade   {grade}";
    }

    // ---- system restore points ----
    public static string ListRestorePoints()
    {
        var s = "try { $p = Get-ComputerRestorePoint -ErrorAction Stop | Sort-Object CreationTime -Descending | Select-Object -First 10; "
              + "if(-not $p){ 'No restore points yet. Create one above for a safety net.' } else { "
              + "($p | ForEach-Object { '{0}   {1}   (#{2})' -f ([Management.ManagementDateTimeConverter]::ToDateTime($_.CreationTime).ToString('yyyy-MM-dd HH:mm')), $_.Description, $_.SequenceNumber }) -join \"`r`n\" } } "
              + "catch { 'Could not read restore points (System Protection may be off, or needs admin): ' + $_.Exception.Message }";
        return RunOne(s);
    }
    public static string CreateRestorePointNamed()
        => RunOne("try { Enable-ComputerRestore -Drive \"$env:SystemDrive\\\" -ErrorAction SilentlyContinue; Checkpoint-Computer -Description ('VoidTweaks ' + (Get-Date -Format 'MMM d HH:mm')) -RestorePointType MODIFY_SETTINGS -ErrorAction Stop; 'Restore point created.' } catch { 'Could not create restore point (needs admin, and max 1 per ~24h by default): ' + $_.Exception.Message }");
    public static void OpenRestoreUi() { try { Process.Start(new ProcessStartInfo("rstrui.exe") { UseShellExecute = true }); } catch { } }
    public static int RestorePointCount()
    {
        var o = RunOne("try { @(Get-ComputerRestorePoint -ErrorAction Stop).Count } catch { 0 }");
        return int.TryParse(o.Trim(), out var n) ? n : 0;
    }
    public static string DeleteAllRestorePoints()
        => RunOne("try { vssadmin delete shadows /all /quiet | Out-Null; 'All restore points deleted.' } catch { 'Could not delete (needs admin): ' + $_.Exception.Message }");
    public static string DeleteOldestRestorePoint()
        => RunOne("try { vssadmin delete shadows /for=$env:SystemDrive /oldest /quiet | Out-Null; 'Oldest restore point deleted.' } catch { 'Could not delete (needs admin, or only one point left): ' + $_.Exception.Message }");

    // Structured restore points: one per line as "seq|yyyy-MM-dd HH:mm|type|description". "NONE" or "ERR: ..." on problems.
    public static string ListRestorePointsData()
    {
        var s = "try { $p = Get-ComputerRestorePoint -ErrorAction Stop | Sort-Object SequenceNumber -Descending | Select-Object -First 20; "
              + "if(-not $p){ 'NONE' } else { "
              + "($p | ForEach-Object { '{0}|{1}|{2}|{3}' -f $_.SequenceNumber, ([Management.ManagementDateTimeConverter]::ToDateTime($_.CreationTime).ToString('yyyy-MM-dd HH:mm')), $_.RestorePointType, (($_.Description) -replace '\\|',' ') }) -join \"`n\" } } "
              + "catch { 'ERR: ' + $_.Exception.Message }";
        return RunOne(s);
    }

    // Starts a system restore to the given sequence number. This REBOOTS the PC. Needs admin + System Protection on.
    public static string RestoreToPoint(int seq)
        => RunOne($"try {{ Restore-Computer -RestorePoint {seq} -Confirm:$false -ErrorAction Stop; 'Restoring to point #{seq}. Windows will restart now.' }} catch {{ 'Could not start restore (needs admin; System Protection must be on for the system drive): ' + $_.Exception.Message }}");

    // ---- health snapshot (one PowerShell spawn, parsed into key=value lines) ----
    public static Dictionary<string, string> HealthFacts()
    {
        var s = "$o=@(); "
            + "try{ $u=(Get-Date)-(Get-CimInstance Win32_OperatingSystem).LastBootUpTime; $o+=('uptime=' + [int]$u.TotalDays + 'd ' + $u.Hours + 'h ' + $u.Minutes + 'm') }catch{ $o+='uptime=?' }; "
            + "try{ $pr = (Test-Path 'HKLM:\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Component Based Servicing\\RebootPending') -or (Test-Path 'HKLM:\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\WindowsUpdate\\Auto Update\\RebootRequired'); $o+=('reboot=' + [bool]$pr) }catch{ $o+='reboot=False' }; "
            + "try{ $d=Get-MpComputerStatus -ErrorAction Stop; $o+=('rtp=' + $d.RealTimeProtectionEnabled); $o+=('defage=' + [int]$d.AntivirusSignatureAge) }catch{ $o+='rtp=unknown'; $o+='defage=-1' }; "
            + "try{ $m=(Get-Partition -DriveLetter ($env:SystemDrive[0]) | Get-Disk | Get-PhysicalDisk).MediaType; $o+=('media=' + $m) }catch{ $o+='media=?' }; "
            + "$o -join \"`n\"";
        var raw = RunOne(s);
        var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var line in raw.Split('\n'))
        {
            var i = line.IndexOf('=');
            if (i > 0) d[line.Substring(0, i).Trim()] = line.Substring(i + 1).Trim();
        }
        return d;
    }

    // ---- BIOS / firmware (read + guide; firmware can't be written from Windows) ----
    public static Dictionary<string, string> BiosFacts()
    {
        var s = "$o=@(); "
            + "try{ $b=Get-CimInstance Win32_BIOS; $o+=('vendor='+$b.Manufacturer); $o+=('version='+([string]$b.SMBIOSBIOSVersion)); try{ $d=[Management.ManagementDateTimeConverter]::ToDateTime($b.ReleaseDate); $o+=('date='+$d.ToString('yyyy-MM-dd')) }catch{} }catch{}; "
            + "try{ $bb=Get-CimInstance Win32_BaseBoard; $o+=('board='+(($bb.Manufacturer+' '+$bb.Product).Trim())) }catch{}; "
            + "try{ $sb=Confirm-SecureBootUEFI -ErrorAction Stop; $o+=('secureboot='+$sb); $o+=('uefi=True') }catch{ $o+=('secureboot=unknown') }; "
            + "try{ $t=Get-Tpm -ErrorAction Stop; $o+=('tpm='+([bool]$t.TpmPresent)); $o+=('tpmready='+([bool]$t.TpmReady)) }catch{ try{ $sv=(Get-CimInstance -Namespace root\\cimv2\\security\\microsofttpm -Class Win32_Tpm -ErrorAction Stop).SpecVersion; $o+=('tpm=True'); $o+=('tpmspec='+$sv) }catch{ $o+=('tpm=unknown') } }; "
            + "try{ $v=(Get-CimInstance Win32_Processor | Select-Object -First 1).VirtualizationFirmwareEnabled; $o+=('virt='+$v) }catch{}; "
            + "try{ $r=Get-CimInstance Win32_PhysicalMemory; $spd=($r|Measure-Object Speed -Maximum).Maximum; $o+=('ramspeed='+$spd) }catch{}; "
            + "$o -join \"`n\"";
        var raw = RunOne(s);
        var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var line in raw.Split('\n'))
        {
            var i = line.IndexOf('=');
            if (i > 0) d[line.Substring(0, i).Trim()] = line.Substring(i + 1).Trim();
        }
        return d;
    }
    // Reboots the PC directly into UEFI/BIOS setup (needs a UEFI system; usually admin).
    public static string RebootToFirmware()
        => RunOne("try{ shutdown /r /fw /t 6 /c 'VoidTweaks: rebooting into UEFI/BIOS setup' ; 'Rebooting into UEFI/BIOS setup in ~6 seconds. Save your work now!' }catch{ 'Could not schedule firmware reboot (needs admin and a UEFI system): ' + $_.Exception.Message }");

    // ---- system report (shareable HTML) ----
    public static string SystemReportHtml(string path, IEnumerable<(string name, string state, string cat)> tweaks, IEnumerable<string> favorites)
    {
        try
        {
            string specs = System.Net.WebUtility.HtmlEncode(SpecInfo());
            string power = System.Net.WebUtility.HtmlEncode(PowerPlanActive());
            var tl = tweaks.ToList();
            int applied = tl.Count(t => t.state == "applied");
            var favSet = new HashSet<string>(favorites, StringComparer.OrdinalIgnoreCase);
            var sb = new StringBuilder();
            sb.Append("<!doctype html><html><head><meta charset=\"utf-8\"><meta name=\"viewport\" content=\"width=device-width,initial-scale=1\"><title>VoidTweaks report</title><style>");
            sb.Append("body{background:#0b0a10;color:#e8e8ef;font-family:Segoe UI,system-ui,sans-serif;margin:0;padding:32px;max-width:900px;margin:auto}");
            sb.Append("h1{font-size:26px;margin:0 0 4px}.sub{opacity:.55;font-size:13px;margin-bottom:24px}");
            sb.Append(".card{background:#16141f;border:1px solid #2a2834;border-radius:14px;padding:20px;margin-bottom:16px}");
            sb.Append("pre{font-family:Cascadia Mono,Consolas,monospace;font-size:13px;white-space:pre-wrap;margin:0;opacity:.85}");
            sb.Append(".chip{display:inline-block;border-radius:8px;padding:3px 10px;font-size:12px;font-weight:600;margin:3px 6px 3px 0}");
            sb.Append(".on{background:#15321f;color:#6fe0a0}.off{background:#2a2834;color:#9a9aa6}");
            sb.Append("table{width:100%;border-collapse:collapse;font-size:13px}td{padding:6px 8px;border-bottom:1px solid #221f2c}");
            sb.Append("h2{font-size:15px;margin:0 0 12px}.acc{color:#8B7CF0}</style></head><body>");
            sb.Append($"<h1>⚡ VoidTweaks <span class=\"acc\">system report</span></h1>");
            sb.Append($"<div class=\"sub\">Generated {System.Net.WebUtility.HtmlEncode(DateTime.Now.ToString("dddd, MMM d yyyy · HH:mm"))} · {applied} of {tl.Count} tweaks applied · Power plan: {power}</div>");
            sb.Append($"<div class=\"card\"><h2>Hardware</h2><pre>{specs}</pre></div>");
            var byCat = tl.Where(t => t.state == "applied").GroupBy(t => t.cat).OrderBy(g => g.Key).ToList();
            sb.Append("<div class=\"card\"><h2>Applied tweaks</h2>");
            if (byCat.Count == 0) sb.Append("<div style=\"opacity:.6\">None yet.</div>");
            foreach (var g in byCat)
            {
                sb.Append($"<div style=\"margin:10px 0 2px;opacity:.5;font-size:12px;font-weight:600\">{System.Net.WebUtility.HtmlEncode(g.Key)}</div>");
                foreach (var t in g) sb.Append($"<span class=\"chip on\">{(favSet.Contains(t.name) ? "★ " : "")}{System.Net.WebUtility.HtmlEncode(t.name)}</span>");
            }
            sb.Append("</div>");
            sb.Append("<div class=\"sub\" style=\"text-align:center;margin-top:24px\">github.com/VoidUserFR/VoidTweaks-Windows — open, transparent, reversible.</div>");
            sb.Append("</body></html>");
            File.WriteAllText(path, sb.ToString());
            return "Report saved: " + path;
        }
        catch (Exception e) { return "Report failed: " + e.Message; }
    }

    // Returns the latest release tag (e.g. "v2.3") from GitHub, or "" on any failure.
    public static async System.Threading.Tasks.Task<string> LatestVersionTag()
    {
        try
        {
            using var http = new System.Net.Http.HttpClient { Timeout = System.TimeSpan.FromSeconds(8) };
            http.DefaultRequestHeaders.UserAgent.ParseAdd("VoidTweaks-UpdateCheck");
            var json = await http.GetStringAsync("https://api.github.com/repos/VoidUserFR/VoidTweaks-Windows/releases/latest");
            using var doc = JsonDocument.Parse(json);
            return doc.RootElement.GetProperty("tag_name").GetString() ?? "";
        }
        catch { return ""; }
    }

    // The latest release's installer: its download URL, file name, and the expected SHA256
    // (read from the release's SHA256SUMS asset). Sha256 is null if the release has no sums file.
    public record UpdateInfo(string Url, string Name, string? Sha256);
    public static async System.Threading.Tasks.Task<UpdateInfo?> LatestInstallerAsync()
    {
        try
        {
            using var http = new System.Net.Http.HttpClient { Timeout = System.TimeSpan.FromSeconds(10) };
            http.DefaultRequestHeaders.UserAgent.ParseAdd("VoidTweaks-UpdateCheck");
            var json = await http.GetStringAsync("https://api.github.com/repos/VoidUserFR/VoidTweaks-Windows/releases/latest");
            using var doc = JsonDocument.Parse(json);
            string exeUrl = "", exeName = "", sumsUrl = "";
            foreach (var a in doc.RootElement.GetProperty("assets").EnumerateArray())
            {
                var name = a.GetProperty("name").GetString() ?? "";
                var dl = a.GetProperty("browser_download_url").GetString() ?? "";
                if (name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) && name.Contains("Setup", StringComparison.OrdinalIgnoreCase)) { exeUrl = dl; exeName = name; }
                else if (name.StartsWith("SHA256SUMS", StringComparison.OrdinalIgnoreCase) && name.EndsWith(".txt", StringComparison.OrdinalIgnoreCase)) sumsUrl = dl;
            }
            if (exeUrl.Length == 0) return null;
            string? hash = null;
            if (sumsUrl.Length > 0)
            {
                try
                {
                    var sums = await http.GetStringAsync(sumsUrl);
                    foreach (var line in sums.Replace("\r", "").Split('\n'))
                    {
                        // format: "<hex hash>  <filename>"
                        var parts = line.Trim().Split(new[] { ' ' }, 2, StringSplitOptions.RemoveEmptyEntries);
                        if (parts.Length == 2 && parts[1].Trim().Equals(exeName, StringComparison.OrdinalIgnoreCase)) { hash = parts[0].Trim(); break; }
                    }
                }
                catch { }
            }
            return new UpdateInfo(exeUrl, exeName, hash);
        }
        catch { return null; }
    }

    // SHA256 of a file as uppercase hex.
    public static string Sha256OfFile(string path)
    {
        using var sha = System.Security.Cryptography.SHA256.Create();
        using var fs = File.OpenRead(path);
        return System.Convert.ToHexString(sha.ComputeHash(fs));
    }

    // Downloads a URL into a fresh, unique temp folder (not a predictable, world-writable path)
    // and returns the local file path. Throws on failure.
    public static async System.Threading.Tasks.Task<string> DownloadToTempAsync(string url, string fileName)
    {
        var dir = Path.Combine(Path.GetTempPath(), "VoidTweaks-" + System.Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        var dest = Path.Combine(dir, fileName);
        using var http = new System.Net.Http.HttpClient { Timeout = System.TimeSpan.FromMinutes(5) };
        http.DefaultRequestHeaders.UserAgent.ParseAdd("VoidTweaks-Updater");
        using var resp = await http.GetAsync(url, System.Net.Http.HttpCompletionOption.ResponseHeadersRead);
        resp.EnsureSuccessStatusCode();
        using (var fs = File.Create(dest))
        using (var s = await resp.Content.ReadAsStreamAsync())
            await s.CopyToAsync(fs);
        return dest;
    }

    public static bool FirstRun()
    {
        var marker = Path.Combine(DataDir, "first-run.done");
        if (File.Exists(marker)) return false;
        try { Directory.CreateDirectory(DataDir); File.WriteAllText(marker, System.DateTime.Now.ToString("o")); } catch { }
        return true;
    }
    public static string SpecInfo()
    {
        var s = "$c=Get-CimInstance Win32_Processor | Select-Object -First 1; "
              + "$r=Get-CimInstance Win32_PhysicalMemory; $tot=[math]::Round((($r|Measure-Object Capacity -Sum).Sum)/1GB,0); $spd=($r|Measure-Object Speed -Maximum).Maximum; "
              + "$g=(Get-CimInstance Win32_VideoController | Where-Object { $_.Name -and \"$($_.Status)\" -eq 'OK' -and $_.Name -notmatch 'Meta|Virtual|Basic|Remote' } | Select-Object -First 1).Name; "
              + "$bb=(Get-CimInstance Win32_BaseBoard).Product; "
              + "$o=@(); $o+=\"CPU  : $($c.Name.Trim())\"; $o+=\"       $($c.NumberOfCores) cores / $($c.NumberOfLogicalProcessors) threads, base $([math]::Round($c.MaxClockSpeed/1000,1)) GHz\"; "
              + "$o+=\"GPU  : $g\"; $o+=\"RAM  : $tot GB @ $spd MT/s\"; if($bb){$o+=\"Board: $bb\"}; $o -join \"`r`n\"";
        return RunOne(s);
    }

    private static string? ReadReg(string keyPath, string name)
    {
        try
        {
            int i = keyPath.IndexOf('\\');
            if (i < 0) return null;
            string root = keyPath.Substring(0, i).ToUpperInvariant();
            string sub = keyPath.Substring(i + 1);
            Microsoft.Win32.RegistryKey baseKey = root switch
            {
                "HKLM" or "HKEY_LOCAL_MACHINE" => Microsoft.Win32.Registry.LocalMachine,
                "HKCU" or "HKEY_CURRENT_USER" => Microsoft.Win32.Registry.CurrentUser,
                _ => Microsoft.Win32.Registry.CurrentUser
            };
            using var k = baseKey.OpenSubKey(sub);
            return k?.GetValue(name)?.ToString();
        }
        catch { return null; }
    }
}
