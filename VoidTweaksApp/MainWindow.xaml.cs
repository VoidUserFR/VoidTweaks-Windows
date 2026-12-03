using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace VoidTweaks;

public partial class MainWindow : Wpf.Ui.Controls.FluentWindow
{
    private readonly Catalog _cat;
    private long _pi, _pk, _pu;
    private string _sel = "";
    private bool _inSettings;   // true while the Settings view is shown (so a style change re-shows it, not the last section)
    private string _search = "";
    private bool _navving;
    private Color _accent = (Color)ColorConverter.ConvertFromString("#8B7CF0");
    public const string Version = "3.4";
    private HashSet<string> _favs = Engine.GetFavorites();
    private string _perfTab = "Power plans";
    private System.Threading.CancellationTokenSource? _stressCts;
    private string _style = "obsidian";
    private readonly System.Random _rng = new();
    private bool _biosUnlocked;
    private DispatcherTimer? _biosTimer;
    private record StyleDef(string Key, string Name, string Accent, string Kind);
    private static readonly StyleDef[] Styles =
    {
        new("obsidian", "NullZone", "#C9CDD6", "dark"),
        new("legacy", "Legacy", "#8B7CF0", "dark"),
        new("event-horizon", "Event Horizon", "#8B5CF6", "dark"),
        new("nebula", "Nebula", "#FFD45E", "dark"),
        new("terminal", "Midnight Terminal", "#39FF6E", "dark"),
        new("synthwave", "Synthwave", "#FF2D95", "dark"),
        new("fluent", "Fluent", "#7C5CFC", "dark"),
    };
    private System.Windows.Forms.NotifyIcon? _tray;
    private string? _firstResult;
    private readonly Dictionary<string, (int total, int applied)> _catStats = new();
    private List<string> _undo = new();
    private List<string> _undoRun = new();
    private readonly Dictionary<string, (Border box, TextBlock label)> _nav = new();
    private int _cpuPct, _ramPct;
    private readonly List<double> _cpuHist = new();
    private readonly List<double> _ramHist = new();
    private int _tick;
    private System.Action? _liveHook;
    private DiscordRpc? _rpc;
    private string _appCat = "Browsers";
    private static readonly string[] AppCats = { "Browsers", "Gaming", "Media", "Dev", "Utilities" };
    private static bool _compact;
    private string _netRegion = "Europe";
    private static readonly string[] NetRegions = { "Europe", "America", "Asia" };

    private static readonly Dictionary<string, string> IconGeo = new()
    {
        ["All"] = "M4 4h7v7H4z M13 4h7v7h-7z M4 13h7v7H4z M13 13h7v7h-7z",
        ["Needs attention"] = "M12 3 2 20h20z M12 10v4 M12 16.8v0.6",
        ["Presets"] = "M6 3h12v18l-6-4-6 4z",
        ["Startup"] = "M12 3v9 M8 6a7 7 0 1 0 8 0",
        ["Health"] = "M3 12h4l2 5 4-12 2 7h6",
        ["Processes"] = "M4 18V9 M9 18V5 M14 18v-7 M19 18v-4",
        ["Apps"] = "M12 3v10 M8 11l4 4 4-4 M4 19h16",
        ["Settings"] = "M12 8.8a3.2 3.2 0 1 1 0 6.4 3.2 3.2 0 0 1 0-6.4z M12 2v3 M12 19v3 M2 12h3 M19 12h3 M5 5l2 2 M17 17l2 2 M19 5l-2 2 M7 17l-2 2",
        ["Performance"] = "M13 2 4 14h6l-1 8 9-12h-6z",
        ["Gaming"] = "M7 11h4 M9 9v4 M4 16l2-7a3 3 0 0 1 3-2h6a3 3 0 0 1 3 2l2 7a2.5 2.5 0 0 1-4.6 1.3L17 15H7l-.4 1.3A2.5 2.5 0 0 1 4 16z",
        ["Privacy"] = "M12 3 5 6v6c0 4 3 6.5 7 9 4-2.5 7-5 7-9V6z",
        ["Network"] = "M21 12a9 9 0 1 1-18 0 9 9 0 0 1 18 0z M3 12h18 M12 3c3 3 3 15 0 18 M12 3c-3 3-3 15 0 18",
        ["Visual"] = "M2 12s4-7 10-7 10 7 10 7-4 7-10 7S2 12 2 12z M15 12a3 3 0 1 1-6 0 3 3 0 0 1 6 0z",
        ["Explorer"] = "M3 7h6l2 2h10v10H3z",
        ["Advanced"] = "M4 7h10 M18 7h2 M4 17h2 M10 17h10 M14 4v6 M8 14v6",
        ["Services"] = "M3 4h18v6H3z M3 14h18v6H3z",
        ["AI & Bloat"] = "M7 7h10v10H7z M9 2v3 M15 2v3 M9 19v3 M15 19v3 M2 9h3 M2 15h3 M19 9h3 M19 15h3",
        ["Debloat"] = "M4 7h16 M9 7V5h6v2 M6 7l1 13h10l1-13",
        ["Fixes"] = "M14 7a4 4 0 0 1-5 5l-5 5 2 2 5-5a4 4 0 0 0 5-5z",
        ["Updates"] = "M20 11a8 8 0 1 0-1 5 M20 5v6h-6",
        ["Maintenance"] = "M6 3l3 3-3 3-3-3z M14 6l6 6-3 3-6-6z M14 12 4 22",
        ["Home"] = "M3 11l9-7 9 7 M5 10v9h5v-6h4v6h5v-9",
        ["Networking"] = "M12 19h.01 M8.5 15.5a5 5 0 0 1 7 0 M5 12a10 10 0 0 1 14 0 M2 8.5a15 15 0 0 1 20 0",
        ["Overclock"] = "M12 13a1.6 1.6 0 1 0 0-3.2 1.6 1.6 0 0 0 0 3.2z M12 11.4 16 8 M4 18a9 9 0 1 1 16 0",
        ["Power & Stress"] = "M13 2 4 14h6l-1 8 9-12h-6z",
        ["Favorites"] = "M12 3.5l2.6 5.3 5.9.9-4.3 4.1 1 5.8-5.2-2.7-5.2 2.7 1-5.8L3.5 9.7l5.9-.9z",
        ["Restore"] = "M3 12a9 9 0 1 0 3-6.7 M3 4v4h4 M12 7v5l4 2",
        ["BIOS"] = "M6 6h12v12H6z M10 10h4v4h-4z M9 3v3 M15 3v3 M9 18v3 M15 18v3 M3 9h3 M3 14h3 M18 9h3 M18 14h3",
        ["BIOS tweaks"] = "M6 6h12v12H6z M9 3v3 M15 3v3 M9 18v3 M15 18v3 M3 9h3 M3 14h3 M18 9h3 M18 14h3 M13 8l-3 4h3l-3 4",
        ["Game profiles"] = "M7 11h4 M9 9v4 M4 16l2-7a3 3 0 0 1 3-2h6a3 3 0 0 1 3 2l2 7a2.5 2.5 0 0 1-4.6 1.3L17 15H7l-.4 1.3A2.5 2.5 0 0 1 4 16z",
        ["Cleanup"] = "M12 3l1.6 4 4 1.6-4 1.6L12 14l-1.6-3.8-4-1.6 4-1.6z M6 16l.8 2 2 .8-2 .8L6 22l-.8-2.4-2-.8 2-.8z",
        ["Security"] = "M12 3 5 6v6c0 4 3 6.5 7 9 4-2.5 7-5 7-9V6z M9 12l2 2 4-4",
    };
    private static readonly Dictionary<string, string> CatHex = new()
    {
        ["All"] = "#ECECF1", ["Needs attention"] = "#EF6A60", ["Presets"] = "#8B7CF0", ["Startup"] = "#E5AA3D",
        ["Health"] = "#4CC38A", ["Processes"] = "#9B8CFF", ["Apps"] = "#4CC38A", ["Settings"] = "#9A9AA6", ["Performance"] = "#8B7CF0",
        ["Gaming"] = "#EF6A60", ["Privacy"] = "#4CC38A", ["Network"] = "#5B9BFF", ["Visual"] = "#E5AA3D",
        ["Explorer"] = "#F2C14E", ["Advanced"] = "#B084F5", ["Services"] = "#C98FFF", ["AI & Bloat"] = "#FF8FB1",
        ["Debloat"] = "#9AA0AD", ["Fixes"] = "#5AC8FA", ["Updates"] = "#5B9BFF", ["Maintenance"] = "#5FD0C5",
        ["Home"] = "#35B9AD", ["Networking"] = "#5B9BFF", ["Overclock"] = "#EF6A60", ["Game profiles"] = "#EF6A60",
        ["Cleanup"] = "#5FD0C5", ["Security"] = "#4CC38A",
        ["Power & Stress"] = "#EF6A60", ["Favorites"] = "#F2C14E", ["Restore"] = "#5AC8FA", ["BIOS"] = "#E5AA3D", ["BIOS tweaks"] = "#EF6A60",
    };

    public MainWindow()
    {
        InitializeComponent();
        Loc.Init();
        var savedAccent = Engine.GetAccent();
        if (!string.IsNullOrWhiteSpace(savedAccent)) { try { _accent = (Color)ColorConverter.ConvertFromString(savedAccent); } catch { } }
        _cat = Engine.Load();
        if (!IsAdmin()) AdminBar.Visibility = Visibility.Visible;
        try { LocalizeChrome(); } catch (System.Exception ex) { App.Log("LocalizeChrome", ex); }
        try { BuildNav(); } catch (System.Exception ex) { App.Log("BuildNav", ex); }
        UpdateStatic();
        UpdateLive();
        var timer = new DispatcherTimer { Interval = System.TimeSpan.FromMilliseconds(1500) };
        timer.Tick += (_, _) => UpdateLive();
        timer.Start();
        Log($"VoidTweaks (C# / WPF-UI Fluent) — {_cat.Tweaks.Count} tweaks loaded.");
        SearchBox.KeyDown += (_, e) => { if (e.Key == System.Windows.Input.Key.Enter && !string.IsNullOrWhiteSpace(_search) && _firstResult != null) Select(_firstResult); };
        PreviewKeyDown += (_, e) =>
        {
            if (e.Key == System.Windows.Input.Key.K && (System.Windows.Input.Keyboard.Modifiers & System.Windows.Input.ModifierKeys.Control) != 0)
            { try { SearchBox.Focus(); SearchBox.SelectAll(); } catch { } e.Handled = true; }
            else if (e.Key == System.Windows.Input.Key.Escape && !string.IsNullOrEmpty(_search))
            { try { SearchBox.Text = ""; } catch { } e.Handled = true; }
        };
        try { InitTray(); } catch (System.Exception ex) { App.Log("InitTray", ex); }
        try { RestoreWindowBounds(); } catch (System.Exception ex) { App.Log("RestoreWindowBounds", ex); }
        Closing += (_, _) => SaveWindowBounds();
        Loaded += (_, _) =>
        {
            try
            {
                ApplyStyle(Engine.GetStyle() is { Length: > 0 } st ? st : "obsidian");
                CheckUpdates();
                if (Engine.FirstRun()) FirstRunTour();
                // Remember the restore-point preference instead of relying on the checkbox each time.
                if (Engine.AutoRestoreAsked()) RestoreCheck.IsChecked = Engine.GetAutoRestore();
                else AskAutoRestore();
                MaybeShowWhatsNew();
                InitLogBar();
                InitLogoTilt();
                InitGlowCursor();
                // initial background scan so non-registry tweak statuses (debloat, power, boot…) resolve automatically
                System.Threading.Tasks.Task.Run(() => { try { Engine.RefreshScan(); Dispatcher.Invoke(Render); } catch (System.Exception ex) { App.Log("RefreshScan", ex); } });
            }
            catch (System.Exception ex) { App.Log("Loaded", ex); }
        };
        try { var did = Engine.GetDiscordId(); if (!string.IsNullOrWhiteSpace(did)) System.Threading.Tasks.Task.Run(() => StartRpc(did)); }
        catch (System.Exception ex) { App.Log("Discord", ex); }
    }

    // ---------------- update checker ----------------
    private async void CheckUpdates()
    {
        try
        {
            var tag = await Engine.LatestVersionTag();
            var latest = tag.TrimStart('v', 'V').Trim();
            if (!string.IsNullOrWhiteSpace(latest) && IsNewer(latest, Version))
            {
                UpdateText.Text = Loc.S("Update available") + $" — v{latest} 🎉";
                UpdateBtn.Content = Loc.S("Download & install");
                UpdateBar.Visibility = Visibility.Visible;
            }
        }
        catch { }
    }
    private static bool IsNewer(string a, string b)
    {
        var pa = a.Split('.'); var pb = b.Split('.');
        for (int i = 0; i < System.Math.Max(pa.Length, pb.Length); i++)
        {
            int x = i < pa.Length && int.TryParse(pa[i], out var xx) ? xx : 0;
            int y = i < pb.Length && int.TryParse(pb[i], out var yy) ? yy : 0;
            if (x != y) return x > y;
        }
        return false;
    }
    private async void UpdateBtn_Click(object sender, RoutedEventArgs e)
    {
        const string releasesPage = "https://github.com/VoidUserFR/VoidTweaks-Windows/releases/latest";
        try
        {
            UpdateBtn.IsEnabled = false;
            UpdateText.Text = Loc.S("Finding installer…");
            var info = await Engine.LatestInstallerAsync();
            if (info == null) { OpenUrl(releasesPage); UpdateBtn.IsEnabled = true; return; }
            UpdateText.Text = Loc.S("Downloading update…");
            var path = await Engine.DownloadToTempAsync(info.Url, info.Name);
            // Verify the download's SHA256 against the published SHA256SUMS before running anything.
            if (!string.IsNullOrEmpty(info.Sha256))
            {
                UpdateText.Text = Loc.S("Verifying download…");
                var actual = await System.Threading.Tasks.Task.Run(() => Engine.Sha256OfFile(path));
                if (!string.Equals(actual, info.Sha256, StringComparison.OrdinalIgnoreCase))
                {
                    Log($"Update blocked — checksum mismatch. Expected {info.Sha256}, got {actual}.");
                    UpdateText.Text = Loc.S("Update blocked — the download didn't match its checksum. Opening the releases page.");
                    try { System.IO.File.Delete(path); } catch { }
                    OpenUrl(releasesPage);
                    UpdateBtn.IsEnabled = true;
                    return;
                }
                Log("Update verified (SHA256 OK).");
            }
            else Log("Update: no published checksum found — proceeding over HTTPS only.");
            UpdateText.Text = Loc.S("Starting installer…");
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(path) { UseShellExecute = true });
            System.Windows.Application.Current.Shutdown();
        }
        catch (Exception ex)
        {
            Log("Update error: " + ex.Message);
            UpdateText.Text = Loc.S("Update failed — opening the releases page.");
            OpenUrl(releasesPage);
            UpdateBtn.IsEnabled = true;
        }
    }

    // ---------------- "what's new" (shown once after the app updates to a new version) ----------------
    private void MaybeShowWhatsNew()
    {
        try
        {
            var seen = Engine.GetSeenVersion();
            // Only celebrate an actual upgrade: a previous version was recorded and it differs from this one.
            // Brand-new installs (seen empty) just record the version silently — no changelog for a first run.
            if (!string.IsNullOrEmpty(seen) && seen != Version)
            {
                var body = Loc.S("What's new in VoidTweaks v" + Version + ":") + "\n\n"
                    + Loc.S("•  BIOS tweaks — a new low-level section behind a 15s safety warning.") + "\n"
                    + Loc.S("•  NullZone is now pure black & white, with a bolder starfield.") + "\n"
                    + Loc.S("•  Auto restore point — opt-in safety net before bulk changes (once a day).") + "\n"
                    + Loc.S("•  488 new translated strings across all 8 languages.") + "\n\n"
                    + Loc.S("💜 Check out my profile: guns.lol/hunk_ — tips and more. Much love!");
                System.Windows.MessageBox.Show(this, body, Loc.S("VoidTweaks — What's new"),
                    System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Information);
            }
            Engine.SetSeenVersion(Version);
        }
        catch (System.Exception ex) { App.Log("MaybeShowWhatsNew", ex); }
    }

    // ---------------- auto restore point (asked once, on first launch) ----------------
    private void AskAutoRestore()
    {
        try
        {
            var r = System.Windows.MessageBox.Show(this,
                Loc.S("Turn on auto restore points?\n\nVoidTweaks can make one Windows restore point before your first bulk change each day — a safety net you can roll back to if a tweak misbehaves. It won't spam: at most one point per day, not one per click. You can change this anytime in Settings."),
                Loc.S("VoidTweaks — Auto restore"),
                System.Windows.MessageBoxButton.YesNo, System.Windows.MessageBoxImage.Question);
            bool on = r == System.Windows.MessageBoxResult.Yes;
            Engine.SetAutoRestore(on);
            Engine.MarkAutoRestoreAsked();
            RestoreCheck.IsChecked = on;
        }
        catch (System.Exception ex) { App.Log("AskAutoRestore", ex); }
    }

    // ---------------- system tray ----------------
    private void InitTray()
    {
        try
        {
            _tray = new System.Windows.Forms.NotifyIcon { Text = "VoidTweaks", Visible = false };
            try { var si = System.Windows.Application.GetResourceStream(new System.Uri("pack://application:,,,/VoidTweaks.ico")); if (si != null) _tray.Icon = new System.Drawing.Icon(si.Stream); } catch { }
            var menu = new System.Windows.Forms.ContextMenuStrip();
            menu.Items.Add(Loc.S("Open VoidTweaks"), null, (_, _) => RestoreFromTray());
            menu.Items.Add(Loc.S("Boost now"), null, (_, _) => { RestoreFromTray(); BoostBtn_Click(this, new RoutedEventArgs()); });
            menu.Items.Add("-");
            menu.Items.Add(Loc.S("Quit"), null, (_, _) => { try { _tray!.Visible = false; } catch { } System.Windows.Application.Current.Shutdown(); });
            _tray.ContextMenuStrip = menu;
            _tray.DoubleClick += (_, _) => RestoreFromTray();
        }
        catch { }
        StateChanged += (_, _) => { if (WindowState == WindowState.Minimized) MinimizeToTray(); };
        Closed += (_, _) => { try { if (_tray != null) { _tray.Visible = false; _tray.Dispose(); } } catch { } };
    }
    private void MinimizeToTray()
    {
        try { if (_tray != null) { _tray.Visible = true; ShowInTaskbar = false; Hide(); } } catch { }
    }
    private void RestoreFromTray()
    {
        try { Show(); ShowInTaskbar = true; WindowState = WindowState.Normal; Activate(); if (_tray != null) _tray.Visible = false; } catch { }
    }

    // ---------------- remember window size/position ----------------
    private void RestoreWindowBounds()
    {
        try
        {
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            var ns = System.Globalization.NumberStyles.Any;
            var parts = Engine.GetWindowState().Split('|');
            if (parts.Length < 5) return;
            if (double.TryParse(parts[0], ns, inv, out var w) && double.TryParse(parts[1], ns, inv, out var h)
                && double.TryParse(parts[2], ns, inv, out var l) && double.TryParse(parts[3], ns, inv, out var t))
            {
                double vw = SystemParameters.VirtualScreenWidth, vh = SystemParameters.VirtualScreenHeight;
                if (w >= 820 && h >= 560 && w <= vw && h <= vh) { Width = w; Height = h; }
                if (l > -40 && t > -40 && l < vw - 120 && t < vh - 120) { WindowStartupLocation = WindowStartupLocation.Manual; Left = l; Top = t; }
            }
            if (parts[4] == "Max") WindowState = WindowState.Maximized;
        }
        catch { }
    }
    private void SaveWindowBounds()
    {
        try
        {
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            var r = WindowState == WindowState.Maximized ? RestoreBounds : new Rect(Left, Top, Width, Height);
            var st = WindowState == WindowState.Maximized ? "Max" : "Normal";
            Engine.SetWindowState(string.Join("|", r.Width.ToString(inv), r.Height.ToString(inv), r.Left.ToString(inv), r.Top.ToString(inv), st));
        }
        catch { }
    }

    // ---------------- theme modes (incl. soft dark) ----------------
    private void ApplyThemeMode(string mode)
    {
        try
        {
            Engine.SetThemeMode(mode);
            if (mode == "light")
            {
                Wpf.Ui.Appearance.ApplicationThemeManager.Apply(Wpf.Ui.Appearance.ApplicationTheme.Light);
                WindowBackdropType = Wpf.Ui.Controls.WindowBackdropType.Mica;
                ClearValue(BackgroundProperty);
                try { Root.ClearValue(System.Windows.Controls.Panel.BackgroundProperty); } catch { }
            }
            else if (mode == "soft")
            {
                Wpf.Ui.Appearance.ApplicationThemeManager.Apply(Wpf.Ui.Appearance.ApplicationTheme.Dark);
                WindowBackdropType = Wpf.Ui.Controls.WindowBackdropType.None;
                var b = new SolidColorBrush(Color.FromRgb(0x22, 0x1D, 0x2E)); // warm, noticeably lighter
                Background = b; try { Root.Background = b; } catch { }
            }
            else // pure black dark
            {
                Wpf.Ui.Appearance.ApplicationThemeManager.Apply(Wpf.Ui.Appearance.ApplicationTheme.Dark);
                WindowBackdropType = Wpf.Ui.Controls.WindowBackdropType.None;
                var b = new SolidColorBrush(Colors.Black);
                Background = b; try { Root.Background = b; } catch { }
            }
            ApplyAccent();
        }
        catch { }
    }

    // ---------------- UI styles (selectable looks) ----------------
    private void ApplyStyle(string key)
    {
        var def = System.Array.Find(Styles, s => s.Key == key) ?? Styles[0];
        if (def.Kind == "soon") { ShowToast(Loc.S(def.Name) + " — coming soon"); return; }
        _style = def.Key;
        _styleStatic = def.Key;
        Engine.SetStyle(def.Key);
        try { _accent = (Color)ColorConverter.ConvertFromString(def.Accent); _accentStatic = _accent; } catch { }
        try
        {
            WindowBackdropType = Wpf.Ui.Controls.WindowBackdropType.None;
            BuildBackground(def.Key);
            ApplyAccent();
            try { StatsBar.Visibility = Pane ? Visibility.Collapsed : Visibility.Visible; } catch { }
            BuildNav();
            // re-assert the accent shortly after, in case WPF-UI's theme watcher resets it to the system colour
            var t = new DispatcherTimer { Interval = System.TimeSpan.FromMilliseconds(500) };
            t.Tick += (_, _) => { t.Stop(); try { ApplyAccent(); if (Pane) HighlightRail(); ReRenderCurrent(); } catch { } };
            t.Start();
        }
        catch { }
        try { ReRenderCurrent(); } catch { }
    }

    // Re-render whatever view is on screen (Settings keeps you in Settings; otherwise the selected section).
    private void ReRenderCurrent()
    {
        if (_inSettings) ShowSettings();
        else if (!string.IsNullOrEmpty(_sel)) Select(_sel);
    }

    private static LinearGradientBrush LinB(Point s, Point e, params (string hex, double off)[] stops)
    {
        var b = new LinearGradientBrush { StartPoint = s, EndPoint = e };
        foreach (var st in stops) b.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString(st.hex), st.off));
        return b;
    }
    private static RadialGradientBrush RadGlow(Color c, double cx, double cy, double rx, double ry, byte alpha)
    {
        var b = new RadialGradientBrush { GradientOrigin = new Point(cx, cy), Center = new Point(cx, cy), RadiusX = rx, RadiusY = ry, MappingMode = BrushMappingMode.RelativeToBoundingBox };
        b.GradientStops.Add(new GradientStop(Color.FromArgb(alpha, c.R, c.G, c.B), 0));
        b.GradientStops.Add(new GradientStop(Color.FromArgb(0, c.R, c.G, c.B), 1));
        return b;
    }

    // A soft radial glow whose centre slowly drifts (animating the brush centre leaves no edge gaps).
    private void MovingGlow(byte alpha, byte r, byte g, byte b, double rx, double ry, Point from, Point to, double secs)
    {
        var br = new RadialGradientBrush { RadiusX = rx, RadiusY = ry, MappingMode = BrushMappingMode.RelativeToBoundingBox, Center = from, GradientOrigin = from };
        br.GradientStops.Add(new GradientStop(Color.FromArgb(alpha, r, g, b), 0));
        br.GradientStops.Add(new GradientStop(Color.FromArgb(0, r, g, b), 1));
        BgLayer.Children.Add(new Rectangle { Fill = br });
        var pa = new System.Windows.Media.Animation.PointAnimation(from, to, System.TimeSpan.FromSeconds(secs))
        { AutoReverse = true, RepeatBehavior = System.Windows.Media.Animation.RepeatBehavior.Forever, EasingFunction = new System.Windows.Media.Animation.SineEase { EasingMode = System.Windows.Media.Animation.EasingMode.EaseInOut } };
        System.Windows.Media.Animation.Timeline.SetDesiredFrameRate(pa, 30);
        br.BeginAnimation(RadialGradientBrush.CenterProperty, pa);
        br.BeginAnimation(RadialGradientBrush.GradientOriginProperty, pa);
    }

    // Animated starfield: a fixed 1000x600 canvas of twinkling dots, stretched to fill, slowly drifting.
    private void AddStars(int count)
    {
        var canvas = new System.Windows.Controls.Canvas { Width = 1000, Height = 600 };
        for (int i = 0; i < count; i++)
        {
            double sz = 0.6 + _rng.NextDouble() * 2.0;                   // smaller = more distant
            var dot = new Ellipse { Width = sz, Height = sz, Fill = new SolidColorBrush(Color.FromRgb(0xF4, 0xF7, 0xFF)) };
            System.Windows.Controls.Canvas.SetLeft(dot, _rng.NextDouble() * 1000);
            System.Windows.Controls.Canvas.SetTop(dot, _rng.NextDouble() * 600);
            double lo = 0.12 + _rng.NextDouble() * 0.22, hi = 0.5 + _rng.NextDouble() * 0.5;   // bolder
            if (sz > 1.9) dot.Effect = new System.Windows.Media.Effects.DropShadowEffect { Color = Colors.White, BlurRadius = 6, ShadowDepth = 0, Opacity = 0.9 }; // brighter hero stars glow
            dot.Opacity = lo;
            var tw = new System.Windows.Media.Animation.DoubleAnimation(lo, hi, System.TimeSpan.FromSeconds(2.4 + _rng.NextDouble() * 4.0))
            { AutoReverse = true, RepeatBehavior = System.Windows.Media.Animation.RepeatBehavior.Forever, BeginTime = System.TimeSpan.FromSeconds(_rng.NextDouble() * 5), EasingFunction = new System.Windows.Media.Animation.SineEase() };
            System.Windows.Media.Animation.Timeline.SetDesiredFrameRate(tw, 20);
            dot.BeginAnimation(OpacityProperty, tw);
            canvas.Children.Add(dot);
        }
        var drift = new TranslateTransform();
        canvas.RenderTransform = drift;
        var dx = new System.Windows.Media.Animation.DoubleAnimation(-30, 30, System.TimeSpan.FromSeconds(15)) { AutoReverse = true, RepeatBehavior = System.Windows.Media.Animation.RepeatBehavior.Forever, EasingFunction = new System.Windows.Media.Animation.SineEase { EasingMode = System.Windows.Media.Animation.EasingMode.EaseInOut } };
        var dy = new System.Windows.Media.Animation.DoubleAnimation(-16, 16, System.TimeSpan.FromSeconds(21)) { AutoReverse = true, RepeatBehavior = System.Windows.Media.Animation.RepeatBehavior.Forever, EasingFunction = new System.Windows.Media.Animation.SineEase { EasingMode = System.Windows.Media.Animation.EasingMode.EaseInOut } };
        System.Windows.Media.Animation.Timeline.SetDesiredFrameRate(dx, 30);
        System.Windows.Media.Animation.Timeline.SetDesiredFrameRate(dy, 30);
        drift.BeginAnimation(TranslateTransform.XProperty, dx);
        drift.BeginAnimation(TranslateTransform.YProperty, dy);
        BgLayer.Children.Add(new Viewbox { Stretch = Stretch.Fill, Child = canvas, IsHitTestVisible = false });
    }

    // Centred white "black hole": dark pulling core + two rotating white accretion rings with a soft glow.
    private void AddBlackhole()
    {
        // sits in the empty lower-left area (below the nav), where it's fully visible
        var host = new Grid { Width = 330, Height = 330, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(28, 150, 0, 0), Opacity = 0, IsHitTestVisible = false };

        // core — radial black that fades out (the "hole" eating light)
        var core = new Ellipse { Width = 150, Height = 150, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        var coreBr = new RadialGradientBrush();
        coreBr.GradientStops.Add(new GradientStop(Color.FromArgb(220, 0, 0, 0), 0));
        coreBr.GradientStops.Add(new GradientStop(Color.FromArgb(150, 0, 0, 0), 0.6));
        coreBr.GradientStops.Add(new GradientStop(Color.FromArgb(0, 0, 0, 0), 1));
        core.Fill = coreBr;
        host.Children.Add(core);

        // event horizon — crisp thin white ring with a glow
        host.Children.Add(new Ellipse { Width = 130, Height = 130, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Stroke = new SolidColorBrush(Color.FromArgb(230, 255, 255, 255)), StrokeThickness = 1.6, Effect = new System.Windows.Media.Effects.DropShadowEffect { Color = Colors.White, BlurRadius = 18, ShadowDepth = 0, Opacity = 0.75 } });

        // two rotating dashed accretion rings (opposite directions)
        void Ring(double d, double thick, double[] dash, double seconds, bool cw)
        {
            var g = new Grid { RenderTransformOrigin = new Point(0.5, 0.5) };
            var rt = new RotateTransform(); g.RenderTransform = rt;
            g.Children.Add(new Ellipse { Width = d, Height = d, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Stroke = new SolidColorBrush(Color.FromArgb(150, 255, 255, 255)), StrokeThickness = thick, StrokeDashArray = new DoubleCollection(dash), StrokeDashCap = PenLineCap.Round, Effect = new System.Windows.Media.Effects.DropShadowEffect { Color = Colors.White, BlurRadius = 16, ShadowDepth = 0, Opacity = 0.5 } });
            host.Children.Add(g);
            var a = new System.Windows.Media.Animation.DoubleAnimation(cw ? 0 : 360, cw ? 360 : 0, System.TimeSpan.FromSeconds(seconds)) { RepeatBehavior = System.Windows.Media.Animation.RepeatBehavior.Forever };
            System.Windows.Media.Animation.Timeline.SetDesiredFrameRate(a, 30);
            rt.BeginAnimation(RotateTransform.AngleProperty, a);
        }
        Ring(190, 2.4, new[] { 30.0, 10 }, 24, true);
        Ring(260, 1.7, new[] { 9.0, 13 }, 36, false);
        Ring(320, 1.2, new[] { 4.0, 15 }, 52, true);

        BgLayer.Children.Add(host);
        host.BeginAnimation(OpacityProperty, new System.Windows.Media.Animation.DoubleAnimation(0, 0.55, System.TimeSpan.FromSeconds(1.8)) { EasingFunction = new System.Windows.Media.Animation.SineEase() });
    }

    private void BuildBackground(string key)
    {
        try { BgLayer.Children.Clear(); } catch { return; }
        var tl = new Point(0, 0); var br = new Point(0.45, 1);
        if (key == "legacy")
        {
            var black = new SolidColorBrush(Colors.Black);
            Background = black; try { Root.Background = black; } catch { }
            return;
        }
        Background = new SolidColorBrush(Colors.Black);
        try { Root.Background = Brushes.Transparent; } catch { }

        LinearGradientBrush baseB = key switch
        {
            "obsidian" => LinB(new Point(0.2, 0), new Point(0.5, 1), ("#101116", 0), ("#0a0b0e", .5), ("#070709", 1)),
            "event-horizon" => LinB(tl, br, ("#140a2a", 0), ("#070410", .55), ("#04020a", 1)),
            "terminal" => LinB(tl, br, ("#03140c", 0), ("#010a06", 1)),
            "synthwave" => LinB(new Point(0, 0), new Point(0, 1), ("#0b0c30", 0), ("#1a1550", .5), ("#2a1f63", 1)),
            "nebula" => LinB(new Point(0, 0), new Point(1, 1), ("#3b1877", 0), ("#1e40af", .4), ("#0e7490", .72), ("#9d174d", 1)),
            "fluent" => LinB(new Point(0.1, 0), new Point(0.6, 1), ("#17171f", 0), ("#111119", .55), ("#0c0c12", 1)),
            _ => LinB(tl, br, ("#0c0f15", 0), ("#070809", 1)),
        };
        BgLayer.Children.Add(new Rectangle { Fill = baseB });

        switch (key)
        {
            case "obsidian":
                // deep near-black + drifting light + a distant-star field + a centred white black-hole
                MovingGlow(58, 0xC6, 0xD2, 0xE6, 0.92, 0.72, new Point(0.12, -0.08), new Point(0.9, 0.24), 9);
                MovingGlow(32, 0x7A, 0x90, 0xB2, 0.72, 0.6, new Point(0.95, 1.1), new Point(0.08, 0.78), 13);
                AddStars(175); AddBlackhole(); break;
            case "event-horizon": BuildEventHorizon(); break;
            case "terminal": BuildMatrixRain(); break;
            case "synthwave": BuildSynthwave(); break;
            case "nebula": BuildNebula(); break;
            case "fluent": BuildFluentSoft(); break;
        }
    }

    // Event Horizon — violet gravitational core, rotating accretion rings, outer glow.
    private void BuildEventHorizon()
    {
        var col = C(0x8B, 0x5C, 0xF6);
        MovingGlow(66, col.R, col.G, col.B, 0.95, 0.75, new Point(0.5, -0.12), new Point(0.5, 0.16), 12);
        var host = new Grid { Width = 360, Height = 360, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, IsHitTestVisible = false, Opacity = 0 };
        host.Children.Add(new Ellipse { Width = 300, Height = 300, Fill = RadGlow(col, 0.5, 0.5, 0.5, 0.5, 95), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center });
        var core = new Ellipse { Width = 150, Height = 150, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        var cb = new RadialGradientBrush();
        cb.GradientStops.Add(new GradientStop(Color.FromArgb(235, 6, 3, 14), 0));
        cb.GradientStops.Add(new GradientStop(Color.FromArgb(120, 6, 3, 14), 0.62));
        cb.GradientStops.Add(new GradientStop(Color.FromArgb(0, 6, 3, 14), 1));
        core.Fill = cb; host.Children.Add(core);
        host.Children.Add(new Ellipse { Width = 140, Height = 140, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Stroke = new SolidColorBrush(Color.FromArgb(235, col.R, col.G, col.B)), StrokeThickness = 1.8, Effect = new System.Windows.Media.Effects.DropShadowEffect { Color = col, BlurRadius = 24, ShadowDepth = 0, Opacity = 0.9 } });
        void Ring(double d, double thick, double[] dash, double seconds, bool cw)
        {
            var g = new Grid { RenderTransformOrigin = new Point(0.5, 0.5) };
            var rt = new RotateTransform(); g.RenderTransform = rt;
            g.Children.Add(new Ellipse { Width = d, Height = d, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Stroke = new SolidColorBrush(Color.FromArgb(160, col.R, col.G, col.B)), StrokeThickness = thick, StrokeDashArray = new DoubleCollection(dash), StrokeDashCap = PenLineCap.Round, Effect = new System.Windows.Media.Effects.DropShadowEffect { Color = col, BlurRadius = 16, ShadowDepth = 0, Opacity = 0.55 } });
            host.Children.Add(g);
            var a = new System.Windows.Media.Animation.DoubleAnimation(cw ? 0 : 360, cw ? 360 : 0, System.TimeSpan.FromSeconds(seconds)) { RepeatBehavior = System.Windows.Media.Animation.RepeatBehavior.Forever };
            System.Windows.Media.Animation.Timeline.SetDesiredFrameRate(a, 30);
            rt.BeginAnimation(RotateTransform.AngleProperty, a);
        }
        Ring(200, 2.4, new[] { 28.0, 10 }, 26, true);
        Ring(270, 1.7, new[] { 9.0, 13 }, 38, false);
        Ring(330, 1.2, new[] { 4.0, 15 }, 54, true);
        BgLayer.Children.Add(host);
        host.BeginAnimation(OpacityProperty, new System.Windows.Media.Animation.DoubleAnimation(0, 0.6, System.TimeSpan.FromSeconds(1.8)) { EasingFunction = new System.Windows.Media.Animation.SineEase() });
    }

    // Midnight Terminal — hacker matrix rain + scanlines + green floor glow.
    private void BuildMatrixRain()
    {
        var green = C(0x39, 0xFF, 0x6E);
        BgLayer.Children.Add(new Rectangle { Fill = RadGlow(green, 0.5, 1.08, 0.75, 0.5, 30) });
        var canvas = new System.Windows.Controls.Canvas { Width = 1000, Height = 600, ClipToBounds = true };
        const string glyphs = "01<>/\\|=+*#%ｱｲｳｴｵｶｷｸｹｺｻｼｽｾｿﾀﾁﾂﾃﾄﾅﾆ";
        int cols = 30;
        for (int i = 0; i < cols; i++)
        {
            double x = (i + 0.5) / cols * 1000.0;
            int len = 16 + _rng.Next(16);
            var sbld = new System.Text.StringBuilder();
            for (int j = 0; j < len; j++) { sbld.Append(glyphs[_rng.Next(glyphs.Length)]); sbld.Append('\n'); }
            var tb = new TextBlock { Text = sbld.ToString(), FontFamily = new FontFamily("Consolas"), FontSize = 15, LineHeight = 16, Foreground = new SolidColorBrush(green), TextAlignment = TextAlignment.Center };
            var mask = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(0, 1) };
            mask.GradientStops.Add(new GradientStop(Color.FromArgb(0, 0, 0, 0), 0));
            mask.GradientStops.Add(new GradientStop(Color.FromArgb(70, 0, 0, 0), 0.55));
            mask.GradientStops.Add(new GradientStop(Color.FromArgb(255, 0, 0, 0), 0.92));
            mask.GradientStops.Add(new GradientStop(Colors.White, 1));
            tb.OpacityMask = mask;
            tb.Opacity = 0.45 + _rng.NextDouble() * 0.45;
            System.Windows.Controls.Canvas.SetLeft(tb, x);
            System.Windows.Controls.Canvas.SetTop(tb, -300 - _rng.Next(600));
            var tt = new TranslateTransform(); tb.RenderTransform = tt;
            double dur = 6 + _rng.NextDouble() * 9;
            var ay = new System.Windows.Media.Animation.DoubleAnimation(0, 1400, System.TimeSpan.FromSeconds(dur)) { RepeatBehavior = System.Windows.Media.Animation.RepeatBehavior.Forever, BeginTime = System.TimeSpan.FromSeconds(_rng.NextDouble() * dur) };
            System.Windows.Media.Animation.Timeline.SetDesiredFrameRate(ay, 22);
            tt.BeginAnimation(TranslateTransform.YProperty, ay);
            canvas.Children.Add(tb);
        }
        BgLayer.Children.Add(new Viewbox { Stretch = Stretch.Fill, Child = canvas, IsHitTestVisible = false, Opacity = 0.85 });
        AddScanlines(green);
    }

    private void AddScanlines(Color c)
    {
        var geo = new GeometryDrawing(new SolidColorBrush(Color.FromArgb(16, c.R, c.G, c.B)), null, new RectangleGeometry(new Rect(0, 0, 4, 1.4)));
        var db = new DrawingBrush(geo) { TileMode = TileMode.Tile, Viewport = new Rect(0, 0, 4, 4), ViewportUnits = BrushMappingMode.Absolute, Stretch = Stretch.None };
        BgLayer.Children.Add(new Rectangle { Fill = db, IsHitTestVisible = false });
    }

    // Synthwave — retrowave beach: glowing sun with cut bars setting into a mirrored
    // ocean, dark hills, palm silhouettes and a starry indigo sky.
    private void BuildSynthwave()
    {
        var canvas = new System.Windows.Controls.Canvas { Width = 1000, Height = 600, ClipToBounds = true, IsHitTestVisible = false };
        const double horizon = 330;
        var pink = C(0xFF, 0x7A, 0xD9); var mag = C(0xC0, 0x4B, 0xE0); var cyan = C(0x4D, 0xE3, 0xE8); var purple = C(0x8B, 0x5C, 0xF6);

        // stars (upper sky)
        for (int i = 0; i < 70; i++)
        {
            double sz = 0.6 + _rng.NextDouble() * 1.6;
            var stDot = new Ellipse { Width = sz, Height = sz, Fill = new SolidColorBrush(Color.FromRgb(0xEA, 0xEE, 0xFF)) };
            System.Windows.Controls.Canvas.SetLeft(stDot, _rng.NextDouble() * 1000);
            System.Windows.Controls.Canvas.SetTop(stDot, _rng.NextDouble() * (horizon - 30));
            double op = 0.2 + _rng.NextDouble() * 0.7; stDot.Opacity = op;
            var tw = new System.Windows.Media.Animation.DoubleAnimation(op, op * 0.3, System.TimeSpan.FromSeconds(1.8 + _rng.NextDouble() * 3)) { AutoReverse = true, RepeatBehavior = System.Windows.Media.Animation.RepeatBehavior.Forever };
            System.Windows.Media.Animation.Timeline.SetDesiredFrameRate(tw, 18);
            stDot.BeginAnimation(OpacityProperty, tw);
            canvas.Children.Add(stDot);
        }

        // sun glow halo
        var halo = new Ellipse { Width = 440, Height = 440, Fill = RadGlow(mag, 0.5, 0.5, 0.5, 0.5, 120) };
        System.Windows.Controls.Canvas.SetLeft(halo, 280); System.Windows.Controls.Canvas.SetTop(halo, 0);
        canvas.Children.Add(halo);

        // sun disc (clipped) with horizontal cut bars
        double sunD = 250, sunX = 375, sunY = 95;
        var sg = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(0, 1) };
        sg.GradientStops.Add(new GradientStop(C(0xFD, 0xEF, 0xE0), 0));
        sg.GradientStops.Add(new GradientStop(pink, 0.5));
        sg.GradientStops.Add(new GradientStop(purple, 1));
        var sunHost = new System.Windows.Controls.Canvas { Width = sunD, Height = sunD, Clip = new EllipseGeometry(new Point(sunD / 2, sunD / 2), sunD / 2, sunD / 2) };
        sunHost.Children.Add(new Ellipse { Width = sunD, Height = sunD, Fill = sg });
        var barBrush = new SolidColorBrush(C(0x14, 0x12, 0x40));
        double by = sunD * 0.52;
        for (int b = 0; b < 8 && by < sunD; b++)
        {
            double h = 3 + b * 1.7;
            var bar = new Rectangle { Width = sunD, Height = h, Fill = barBrush };
            System.Windows.Controls.Canvas.SetTop(bar, by);
            sunHost.Children.Add(bar);
            by += h + 6 + b * 1.1;
        }
        System.Windows.Controls.Canvas.SetLeft(sunHost, sunX); System.Windows.Controls.Canvas.SetTop(sunHost, sunY);
        canvas.Children.Add(sunHost);

        // dark rolling hills at the horizon
        var hillBrush = new SolidColorBrush(C(0x0b, 0x0c, 0x30));
        void Hill(double cx, double top, double w)
        {
            var e = new Ellipse { Width = w, Height = 170, Fill = hillBrush };
            System.Windows.Controls.Canvas.SetLeft(e, cx - w / 2);
            System.Windows.Controls.Canvas.SetTop(e, top);
            canvas.Children.Add(e);
        }
        Hill(180, horizon - 44, 440); Hill(770, horizon - 58, 540); Hill(500, horizon - 30, 360);

        // ocean
        var ocean = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(0, 1) };
        ocean.GradientStops.Add(new GradientStop(C(0x23, 0x1d, 0x5e), 0));
        ocean.GradientStops.Add(new GradientStop(C(0x0c, 0x0a, 0x28), 1));
        var oceanRect = new Rectangle { Width = 1000, Height = 600 - horizon, Fill = ocean };
        System.Windows.Controls.Canvas.SetTop(oceanRect, horizon);
        canvas.Children.Add(oceanRect);

        // sun reflection column on the water
        var rg = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(0, 1) };
        rg.GradientStops.Add(new GradientStop(Color.FromArgb(150, cyan.R, cyan.G, cyan.B), 0));
        rg.GradientStops.Add(new GradientStop(Color.FromArgb(0, cyan.R, cyan.G, cyan.B), 1));
        var refl = new Rectangle { Width = sunD * 0.8, Height = 600 - horizon, Fill = rg };
        System.Windows.Controls.Canvas.SetLeft(refl, sunX + sunD * 0.5 - sunD * 0.4);
        System.Windows.Controls.Canvas.SetTop(refl, horizon);
        canvas.Children.Add(refl);

        // shimmering water lines (perspective, gently bobbing)
        var waterGroup = new System.Windows.Controls.Canvas();
        var wl = new SolidColorBrush(Color.FromArgb(70, cyan.R, cyan.G, cyan.B));
        double wy = horizon + 8, wstep = 5;
        for (int k = 0; k < 26 && wy < 600; k++) { waterGroup.Children.Add(new Line { X1 = 0, Y1 = wy, X2 = 1000, Y2 = wy, Stroke = wl, StrokeThickness = 1 }); wy += wstep; wstep *= 1.12; }
        canvas.Children.Add(waterGroup);
        var wt = new TranslateTransform(); waterGroup.RenderTransform = wt;
        var wa = new System.Windows.Media.Animation.DoubleAnimation(0, 9, System.TimeSpan.FromSeconds(3)) { AutoReverse = true, RepeatBehavior = System.Windows.Media.Animation.RepeatBehavior.Forever, EasingFunction = new System.Windows.Media.Animation.SineEase { EasingMode = System.Windows.Media.Animation.EasingMode.EaseInOut } };
        System.Windows.Media.Animation.Timeline.SetDesiredFrameRate(wa, 20);
        wt.BeginAnimation(TranslateTransform.YProperty, wa);

        // palm silhouettes left & right
        void Palm(double baseX, double baseY, bool flip)
        {
            var g = new System.Windows.Controls.Canvas();
            var dark = new SolidColorBrush(C(0x04, 0x04, 0x16));
            g.Children.Add(new System.Windows.Shapes.Path { Stroke = dark, StrokeThickness = 10, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, Data = Geometry.Parse("M0,0 C 6,-70 -6,-130 12,-190") });
            foreach (var f in new[]
            {
                "M12,-190 C -28,-220 -70,-214 -98,-192",
                "M12,-190 C -18,-230 -48,-248 -78,-250",
                "M12,-190 C 10,-236 4,-264 -2,-288",
                "M12,-190 C 44,-232 76,-242 108,-234",
                "M12,-190 C 38,-214 76,-214 108,-192",
            }) g.Children.Add(new System.Windows.Shapes.Path { Stroke = dark, StrokeThickness = 7, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, Data = Geometry.Parse(f) });
            if (flip) { g.RenderTransformOrigin = new Point(0, 0); g.RenderTransform = new ScaleTransform(-1, 1); }
            System.Windows.Controls.Canvas.SetLeft(g, baseX); System.Windows.Controls.Canvas.SetTop(g, baseY);
            canvas.Children.Add(g);
        }
        Palm(78, horizon + 46, false);
        Palm(922, horizon + 46, true);

        BgLayer.Children.Add(new Viewbox { Stretch = Stretch.Fill, Child = canvas, IsHitTestVisible = false });
    }

    // Nebula — drifting multi-colour gas clouds + stars.
    private void BuildNebula()
    {
        MovingGlow(72, 0x9d, 0x17, 0x4d, 0.82, 0.7, new Point(0.15, 0.1), new Point(0.8, 0.5), 17);
        MovingGlow(60, 0x0e, 0x74, 0x90, 0.9, 0.78, new Point(0.9, 0.2), new Point(0.2, 0.82), 21);
        MovingGlow(54, 0x4c, 0x1d, 0x95, 0.86, 0.7, new Point(0.5, 1.05), new Point(0.6, 0.1), 25);
        AddStars(150);
    }

    // Fluent — soft translucent acrylic: slow pastel light-blooms over deep charcoal.
    private void BuildFluentSoft()
    {
        MovingGlow(46, 0x7C, 0x5C, 0xFC, 0.95, 0.78, new Point(0.1, 0.0), new Point(0.6, 0.42), 16);
        MovingGlow(40, 0x4F, 0x9D, 0xF7, 0.9, 0.72, new Point(0.95, 0.25), new Point(0.25, 0.8), 20);
        MovingGlow(34, 0xF7, 0x9D, 0xD0, 0.82, 0.66, new Point(0.5, 1.05), new Point(0.7, 0.15), 24);
    }


    private void StartRpc(string id)
    {
        try
        {
            _rpc?.Dispose();
            var r = new DiscordRpc(id);
            if (r.Connect()) { r.SetActivity("Tuning Windows", "Open · reversible · local"); _rpc = r; Dispatcher.Invoke(() => Log("Discord Rich Presence: connected.")); }
            else Dispatcher.Invoke(() => Log("Discord Rich Presence: Discord isn't running or couldn't be reached."));
        }
        catch { }
    }
    private void StopRpc() { try { _rpc?.Dispose(); } catch { } _rpc = null; }
    protected override void OnClosed(System.EventArgs e) { StopRpc(); base.OnClosed(e); }

    private void FirstRunTour()
    {
        var win = new Window { Title = "VoidTweaks", Width = 540, Height = 470, WindowStartupLocation = WindowStartupLocation.CenterOwner, Owner = this, ResizeMode = ResizeMode.NoResize, WindowStyle = WindowStyle.None, AllowsTransparency = true, Background = Brushes.Transparent, ShowInTaskbar = false };
        var card = new Border { CornerRadius = new CornerRadius(16), Background = new SolidColorBrush(Color.FromRgb(0x18, 0x15, 0x21)), BorderBrush = new SolidColorBrush(Color.FromArgb(46, 255, 255, 255)), BorderThickness = new Thickness(1), Padding = new Thickness(28), Margin = new Thickness(14), Effect = new System.Windows.Media.Effects.DropShadowEffect { Color = Colors.Black, BlurRadius = 34, ShadowDepth = 0, Opacity = 0.65 } };
        var sp = new StackPanel();
        var head = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 4) };
        var tile = new Border { Width = 44, Height = 44, CornerRadius = new CornerRadius(12), Background = new SolidColorBrush(Color.FromArgb(40, _accent.R, _accent.G, _accent.B)), Margin = new Thickness(0, 0, 14, 0), VerticalAlignment = VerticalAlignment.Center };
        var ring = new Grid();
        ring.Children.Add(new Ellipse { Width = 26, Height = 26, Stroke = new SolidColorBrush(Color.FromRgb(0xE5, 0x9A, 0x3A)), StrokeThickness = 2.6, Opacity = 0.6, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center });
        ring.Children.Add(new Ellipse { Width = 11, Height = 11, Fill = Brushes.Black, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center });
        tile.Child = ring; head.Children.Add(tile);
        head.Children.Add(new TextBlock { Text = "Welcome to VoidTweaks", FontSize = 22, FontWeight = FontWeights.Bold, VerticalAlignment = VerticalAlignment.Center });
        sp.Children.Add(head);
        sp.Children.Add(new TextBlock { Text = "Open, transparent and fully reversible — nothing leaves your PC.", Opacity = 0.7, Margin = new Thickness(0, 2, 0, 16), FontSize = 13 });
        foreach (var s in new[]
        {
            "✅  Every card glows green when applied, red when not — just flip the toggle.",
            "🔎  Search finds sections and tweaks instantly (typos are fine).",
            "🧹  Cleanup, 🛡️ Security, 📶 Networking and ⚡ Overclock tools are built in.",
            "↩️  Everything is reversible. Keep “Restore point first” ticked (it is by default).",
        }) sp.Children.Add(new TextBlock { Text = s, Opacity = 0.85, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 9), FontSize = 13 });
        sp.Children.Add(new TextBlock { Text = "Want a quick, safe tune-up to start?", FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 10, 0, 14), FontSize = 13.5 });
        var row = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        var skip = new Wpf.Ui.Controls.Button { Content = "I'll explore myself", Appearance = Wpf.Ui.Controls.ControlAppearance.Secondary, Margin = new Thickness(0, 0, 8, 0) };
        var opt = new Wpf.Ui.Controls.Button { Content = "⚡ Quick optimize (safe)", Appearance = Wpf.Ui.Controls.ControlAppearance.Primary };
        skip.Click += (_, _) => win.Close();
        opt.Click += (_, _) =>
        {
            win.Close();
            var p = Engine.LoadPresets().FirstOrDefault(x => x.Name.Contains("Productivity", System.StringComparison.OrdinalIgnoreCase));
            Select("Presets");
            if (p != null) ApplyPreset(p);
        };
        row.Children.Add(skip); row.Children.Add(opt);
        sp.Children.Add(row);
        card.Child = sp; win.Content = card;
        win.MouseLeftButtonDown += (_, _) => { try { win.DragMove(); } catch { } };
        try { win.ShowDialog(); } catch { }
    }

    // ---------------- navigation ----------------
    // ---- Obsidian three-pane rail ----
    private readonly (string Key, string Icon)[] RailDefs =
    {
        ("Home", "Home"), ("Optimize", "Performance"), ("Tools", "Maintenance"), ("Fixes", "Fixes"), ("Settings", "Settings")
    };
    private string _railSection = "Home";
    private readonly Dictionary<string, (Border box, TextBlock label, System.Windows.Shapes.Path icon)> _rail = new();

    private string[] SectionItems(string key) => key switch
    {
        "Home" => new[] { "Home", "Networking", "Health" },
        "Optimize" => new[] { "All", "Favorites", "Needs attention" }.Concat(_cat.Categories.Where(c => c != "Fixes" && c != "Debloat" && c != "Maintenance")).ToArray(),
        "Tools" => new[] { "Cleanup", "Security", "Overclock", "BIOS", "BIOS tweaks", "Power & Stress", "Apps", "Game profiles", "Presets", "Processes", "Startup", "Debloat", "Maintenance" },
        "Fixes" => new[] { "Fixes", "Restore" },
        "Settings" => new[] { "Settings" },
        _ => new[] { "Home" }
    };
    private string SectionOf(string name)
    {
        foreach (var rd in RailDefs) if (System.Array.IndexOf(SectionItems(rd.Key), name) >= 0) return rd.Key;
        return _railSection;
    }

    private void BuildNav()
    {
        _nav.Clear();
        _catStats.Clear();
        foreach (var c in _cat.Categories) { var items = _cat.Tweaks.Where(t => t.Category == c).ToList(); _catStats[c] = (items.Count, items.Count(t => Engine.State(t) == "applied")); }

        if (Pane)
        {
            try { RailCol.Width = new GridLength(150); RailScroll.Visibility = Visibility.Visible; } catch { }
            BuildRail();
            BuildSubNav();
            Select(SectionItems(_railSection)[0]);
            return;
        }

        try { RailCol.Width = new GridLength(0); RailScroll.Visibility = Visibility.Collapsed; } catch { }
        NavPanel.Children.Clear();
        AddGroup("OVERVIEW");
        foreach (var n in new[] { "Home", "Networking", "Health" }) AddItem(n);
        AddGroup("MENU");
        foreach (var n in new[] { "All", "Favorites", "Needs attention", "Cleanup", "Security", "Presets", "Startup", "Processes" }) AddItem(n);
        AddGroup("INSTALL & TUNE");
        foreach (var n in new[] { "Apps", "Game profiles", "Overclock", "BIOS", "BIOS tweaks", "Power & Stress" }) AddItem(n);
        AddGroup("TWEAKS");
        foreach (var c in _cat.Categories) AddItem(c);
        AddGroup("APP");
        AddItem("Restore");
        AddItem("Settings");
        Select("Home");
    }

    private void BuildSubNav()
    {
        NavPanel.Children.Clear();
        _nav.Clear();
        foreach (var n in SectionItems(_railSection)) AddItem(n);
    }

    private void BuildRail()
    {
        RailPanel.Children.Clear();
        _rail.Clear();
        foreach (var rd in RailDefs)
        {
            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            var vb = new Viewbox { Width = 19, Height = 19, VerticalAlignment = VerticalAlignment.Center };
            var path = new System.Windows.Shapes.Path { StrokeThickness = 2, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round, Stroke = new SolidColorBrush(C(0x9a, 0x9a, 0xb0)) };
            try { path.Data = Geometry.Parse(IconGeo[rd.Icon]); } catch { }
            vb.Child = path;
            Grid.SetColumn(vb, 0); g.Children.Add(vb);
            var label = new TextBlock { Text = Loc.S(rd.Key), VerticalAlignment = VerticalAlignment.Center, FontSize = 13.5, Margin = new Thickness(11, 0, 0, 0), Foreground = new SolidColorBrush(C(0xC2, 0xC2, 0xD0)) };
            Grid.SetColumn(label, 1); g.Children.Add(label);
            var box = new Border { CornerRadius = new CornerRadius(10), Padding = new Thickness(11, 10, 11, 10), Margin = new Thickness(0, 2, 6, 2), Background = Brushes.Transparent, Child = g, Cursor = System.Windows.Input.Cursors.Hand };
            var key = rd.Key;
            box.MouseLeftButtonUp += (_, _) => SelectRail(key);
            box.MouseEnter += (_, _) => { if (_railSection != key) box.Background = new SolidColorBrush(Color.FromArgb(20, 255, 255, 255)); };
            box.MouseLeave += (_, _) => { if (_railSection != key) box.Background = Brushes.Transparent; };
            _rail[key] = (box, label, path);
            RailPanel.Children.Add(box);
        }
        HighlightRail();
    }

    private void HighlightRail()
    {
        var ua = UiAccent;
        foreach (var kv in _rail)
        {
            bool on = kv.Key == _railSection;
            kv.Value.box.Background = on ? new SolidColorBrush(Color.FromArgb(on && _styleStatic == "obsidian" ? (byte)26 : (byte)38, ua.R, ua.G, ua.B)) : Brushes.Transparent;
            kv.Value.label.Foreground = new SolidColorBrush(on ? ua : C(0xC2, 0xC2, 0xD0));
            kv.Value.label.FontWeight = on ? FontWeights.SemiBold : FontWeights.Normal;
            kv.Value.icon.Stroke = new SolidColorBrush(on ? ua : C(0x9a, 0x9a, 0xb0));
        }
    }

    private void SelectRail(string key)
    {
        _railSection = key;
        BuildSubNav();
        HighlightRail();
        Select(SectionItems(key)[0]);
    }

    private void AddGroup(string text) =>
        NavPanel.Children.Add(new TextBlock { Text = Loc.T("grp." + text, text), FontSize = 10, FontWeight = FontWeights.Bold, Opacity = 0.4, Margin = new Thickness(8, 12, 0, 3) });

    private void LocalizeChrome()
    {
        try
        {
            BoostBtn.Content = "⚡ " + Loc.T("btn.boost", "Boost now");
            ScanBtn.Content = Loc.T("btn.scan", "Scan");
            ApplyAllBtn.Content = Loc.T("btn.applyAll", "Apply all");
            RevertAllBtn.Content = Loc.T("btn.revertAll", "Revert all");
            UndoBtn.Content = Loc.T("btn.undo", "Undo last");
            RestoreCheck.Content = Loc.T("chk.restore", "Restore point first");
            DryCheck.Content = Loc.T("chk.dry", "Dry run");
            SearchBox.PlaceholderText = Loc.T("ui.search", "Search tweaks…") + "   Ctrl+K";
        }
        catch { }
    }
    private void SetLanguage(string code)
    {
        var cur = _sel;
        Loc.Lang = code;
        LocalizeChrome();
        BuildNav();
        if (!string.IsNullOrEmpty(cur)) Select(cur);
    }

    private void AddItem(string name)
    {
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var icon = NavIcon(name); Grid.SetColumn(icon, 0); grid.Children.Add(icon);
        var label = new TextBlock { Text = Loc.T("nav." + name, name), VerticalAlignment = VerticalAlignment.Center, FontSize = 13.5 };
        Grid.SetColumn(label, 1); grid.Children.Add(label);
        if (_catStats.TryGetValue(name, out var st) && st.total > 0)
        {
            var right = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            if (st.applied > 0) right.Children.Add(new Border { Width = 6, Height = 6, CornerRadius = new CornerRadius(3), Background = new SolidColorBrush(C(0x4C, 0xC3, 0x8A)), Margin = new Thickness(0, 0, 6, 0), VerticalAlignment = VerticalAlignment.Center, ToolTip = $"{st.applied} applied" });
            right.Children.Add(new TextBlock { Text = st.total.ToString(), FontSize = 11, Opacity = 0.4, VerticalAlignment = VerticalAlignment.Center });
            Grid.SetColumn(right, 2); grid.Children.Add(right);
        }
        var box = new Border { CornerRadius = new CornerRadius(8), Padding = new Thickness(11, 9, 11, 9), Margin = new Thickness(0, 1, 0, 1), Background = Brushes.Transparent, Child = grid, Cursor = System.Windows.Input.Cursors.Hand };
        box.MouseLeftButtonUp += (_, _) => Select(name);
        box.MouseEnter += (_, _) => { if (_sel != name) box.Background = new SolidColorBrush(Color.FromArgb(22, 255, 255, 255)); };
        box.MouseLeave += (_, _) => { if (_sel != name) box.Background = Brushes.Transparent; };
        _nav[name] = (box, label);
        NavPanel.Children.Add(box);
    }

    private void Select(string name)
    {
        if (!string.IsNullOrEmpty(_search)) { _navving = true; try { SearchBox.Text = ""; } catch { } _navving = false; _search = ""; }
        if (name != "BIOS tweaks") { _biosUnlocked = false; try { _biosTimer?.Stop(); } catch { } }
        if (Pane && _rail.Count > 0)
        {
            var sec = SectionOf(name);
            if (sec != _railSection) { _railSection = sec; BuildSubNav(); HighlightRail(); }
        }
        _sel = name;
        _inSettings = false;
        var accent = UiAccent;
        foreach (var kv in _nav)
        {
            bool on = kv.Key == name;
            kv.Value.box.Background = on ? new SolidColorBrush(Color.FromArgb(40, accent.R, accent.G, accent.B)) : Brushes.Transparent;
            kv.Value.label.FontWeight = on ? FontWeights.SemiBold : FontWeights.Normal;
            if (on) kv.Value.label.Foreground = new SolidColorBrush(accent);
            else kv.Value.label.ClearValue(TextBlock.ForegroundProperty);
        }
        Render();
        Fade();
    }

    // tab-switch transition: content fades in while sliding up a touch
    private void Fade()
    {
        try
        {
            var a = new System.Windows.Media.Animation.DoubleAnimation(0.0, 1.0, System.TimeSpan.FromMilliseconds(170)) { EasingFunction = new System.Windows.Media.Animation.CubicEase { EasingMode = System.Windows.Media.Animation.EasingMode.EaseOut } };
            TweakList.BeginAnimation(OpacityProperty, a);
        }
        catch { }
    }

    // apply/revert feedback: a quick scale pop on the content (green-ish up, red-ish down)
    private void PulseContent(bool revert)
    {
        try
        {
            if (ContentScroll.RenderTransform is not ScaleTransform st) { st = new ScaleTransform(1, 1); ContentScroll.RenderTransformOrigin = new Point(0.5, 0.5); ContentScroll.RenderTransform = st; }
            double peak = revert ? 0.985 : 1.012;
            var anim = new System.Windows.Media.Animation.DoubleAnimationUsingKeyFrames { Duration = System.TimeSpan.FromMilliseconds(300) };
            anim.KeyFrames.Add(new System.Windows.Media.Animation.EasingDoubleKeyFrame(peak, System.Windows.Media.Animation.KeyTime.FromTimeSpan(System.TimeSpan.FromMilliseconds(120)), new System.Windows.Media.Animation.CubicEase { EasingMode = System.Windows.Media.Animation.EasingMode.EaseOut }));
            anim.KeyFrames.Add(new System.Windows.Media.Animation.EasingDoubleKeyFrame(1.0, System.Windows.Media.Animation.KeyTime.FromTimeSpan(System.TimeSpan.FromMilliseconds(300)), new System.Windows.Media.Animation.BackEase { EasingMode = System.Windows.Media.Animation.EasingMode.EaseOut, Amplitude = 0.5 }));
            st.BeginAnimation(ScaleTransform.ScaleXProperty, anim);
            st.BeginAnimation(ScaleTransform.ScaleYProperty, anim.Clone());
        }
        catch { }
    }

    // ---------- output-log show/hide ----------
    private bool _logVisible = true;
    private void InitLogBar()
    {
        _logVisible = Engine.GetLogBarVisible();
        OutputRow.Height = _logVisible ? new GridLength(146) : new GridLength(0);
        OutputPanel.Visibility = _logVisible ? Visibility.Visible : Visibility.Collapsed;
        LogToggleBtn.Content = _logVisible ? "▭ Hide log" : "▭ Show log";
    }
    private void LogToggleBtn_Click(object sender, RoutedEventArgs e)
    {
        _logVisible = !_logVisible;
        Engine.SetLogBarVisible(_logVisible);
        LogToggleBtn.Content = _logVisible ? "▭ Hide log" : "▭ Show log";
        if (_logVisible)
        {
            OutputRow.Height = new GridLength(146);
            OutputPanel.Visibility = Visibility.Visible;
            OutputPanel.BeginAnimation(OpacityProperty, new System.Windows.Media.Animation.DoubleAnimation(0, 1, System.TimeSpan.FromMilliseconds(200)));
            if (OutputPanel.RenderTransform is not TranslateTransform t2) { t2 = new TranslateTransform(); OutputPanel.RenderTransform = t2; }
            t2.BeginAnimation(TranslateTransform.YProperty, new System.Windows.Media.Animation.DoubleAnimation(24, 0, System.TimeSpan.FromMilliseconds(260)) { EasingFunction = new System.Windows.Media.Animation.CubicEase { EasingMode = System.Windows.Media.Animation.EasingMode.EaseOut } });
        }
        else
        {
            var fade = new System.Windows.Media.Animation.DoubleAnimation(1, 0, System.TimeSpan.FromMilliseconds(160));
            fade.Completed += (_, _) => { OutputPanel.Visibility = Visibility.Collapsed; OutputRow.Height = new GridLength(0); };
            OutputPanel.BeginAnimation(OpacityProperty, fade);
        }
    }

    // ---------- "3D" tilt on the brand logo (follows the cursor, springs back) ----------
    private void InitLogoTilt()
    {
        var skew = new SkewTransform(0, 0);
        var scale = new ScaleTransform(1, 1);
        var translate = new TranslateTransform(0, 0);
        var tg = new TransformGroup();
        tg.Children.Add(skew); tg.Children.Add(scale); tg.Children.Add(translate);
        BrandLogo.RenderTransform = tg;
        var shadow = new System.Windows.Media.Effects.DropShadowEffect { Color = Colors.Black, BlurRadius = 0, ShadowDepth = 0, Opacity = 0 };
        BrandLogo.Effect = shadow;

        void Release(System.Windows.DependencyObject o, System.Windows.DependencyProperty p) { (o as System.Windows.Media.Animation.IAnimatable)?.BeginAnimation(p, null); }

        BrandLogo.MouseEnter += (_, _) =>
        {
            Release(skew, SkewTransform.AngleXProperty); Release(skew, SkewTransform.AngleYProperty);
            Release(scale, ScaleTransform.ScaleXProperty); Release(scale, ScaleTransform.ScaleYProperty);
            Release(translate, TranslateTransform.XProperty); Release(translate, TranslateTransform.YProperty);
            Release(shadow, System.Windows.Media.Effects.DropShadowEffect.BlurRadiusProperty); Release(shadow, System.Windows.Media.Effects.DropShadowEffect.OpacityProperty); Release(shadow, System.Windows.Media.Effects.DropShadowEffect.ShadowDepthProperty);
            scale.ScaleX = scale.ScaleY = 1.14;
            shadow.BlurRadius = 16; shadow.Opacity = 0.5; shadow.ShadowDepth = 6;
        };
        BrandLogo.MouseMove += (_, ev) =>
        {
            var pt = ev.GetPosition(BrandLogo);
            double cx = BrandLogo.ActualWidth / 2, cy = BrandLogo.ActualHeight / 2;
            if (cx <= 0 || cy <= 0) return;
            double dx = (pt.X - cx) / cx, dy = (pt.Y - cy) / cy;   // -1..1
            skew.AngleX = -dy * 11; skew.AngleY = dx * 11;         // twist toward the cursor
            translate.X = dx * 3; translate.Y = dy * 3;
        };
        BrandLogo.MouseLeave += (_, _) =>
        {
            var back = new System.Windows.Media.Animation.CubicEase { EasingMode = System.Windows.Media.Animation.EasingMode.EaseOut };
            var spring = new System.Windows.Media.Animation.BackEase { EasingMode = System.Windows.Media.Animation.EasingMode.EaseOut, Amplitude = 0.6 };
            System.Windows.Media.Animation.DoubleAnimation A(double to, int ms, System.Windows.Media.Animation.IEasingFunction ez) => new(to, System.TimeSpan.FromMilliseconds(ms)) { EasingFunction = ez };
            skew.BeginAnimation(SkewTransform.AngleXProperty, A(0, 420, spring));
            skew.BeginAnimation(SkewTransform.AngleYProperty, A(0, 420, spring));
            translate.BeginAnimation(TranslateTransform.XProperty, A(0, 420, spring));
            translate.BeginAnimation(TranslateTransform.YProperty, A(0, 420, spring));
            scale.BeginAnimation(ScaleTransform.ScaleXProperty, A(1, 300, back));
            scale.BeginAnimation(ScaleTransform.ScaleYProperty, A(1, 300, back));
            shadow.BeginAnimation(System.Windows.Media.Effects.DropShadowEffect.BlurRadiusProperty, A(0, 300, back));
            shadow.BeginAnimation(System.Windows.Media.Effects.DropShadowEffect.OpacityProperty, A(0, 300, back));
            shadow.BeginAnimation(System.Windows.Media.Effects.DropShadowEffect.ShadowDepthProperty, A(0, 300, back));
        };
    }

    // NullZone (obsidian) is near-monochrome: the UI chrome (nav, section bars, rail) uses a neutral
    // off-white; the green/red accent is reserved for key action buttons and the tweak status glow/chips.
    private Color UiAccent => _styleStatic == "obsidian" ? Color.FromRgb(0xDC, 0xDF, 0xE6) : _accent;
    private void ApplyAccent()
    {
        _accentStatic = UiAccent;
        try
        {
            var theme = Wpf.Ui.Appearance.ApplicationThemeManager.GetAppTheme();
            if (theme == Wpf.Ui.Appearance.ApplicationTheme.Unknown) theme = Wpf.Ui.Appearance.ApplicationTheme.Dark;
            // apply theme first, then accent last so our accent wins (WPF-UI can reset it otherwise)
            Wpf.Ui.Appearance.ApplicationThemeManager.Apply(theme, WindowBackdropType, false);
            Wpf.Ui.Appearance.ApplicationAccentColorManager.Apply(_accent, theme);
        }
        catch { }
    }

    private void SetHeaderIcon(string name)
    {
        if (HeaderIcon == null) return;
        var hex = CatHex.TryGetValue(name, out var h) ? h : "#8B7CF0";
        try { HeaderIcon.Child = new System.Windows.Shapes.Path { Data = Geometry.Parse(IconGeo[name]), Stroke = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex)), StrokeThickness = 2, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round }; }
        catch { HeaderIcon.Child = null; }
    }

    private void Render()
    {
        _liveHook = null;
        try { _stressCts?.Cancel(); } catch { }
        if (!string.IsNullOrWhiteSpace(_search)) { SetHeaderIcon("All"); ShowSearchResults(_search); return; }
        SetHeaderIcon(_sel);
        switch (_sel)
        {
            case "Home": ShowHome(); break;
            case "Networking": ShowNetwork(); break;
            case "Overclock": ShowOverclock(); break;
            case "BIOS": ShowBios(); break;
            case "BIOS tweaks": ShowBiosTweaks(); break;
            case "Power & Stress": ShowPerformanceLab(); break;
            case "Favorites": ShowFavorites(); break;
            case "Restore": ShowRestore(); break;
            case "Game profiles": ShowGameProfiles(); break;
            case "Cleanup": ShowCleanup(); break;
            case "Security": ShowSecurity(); break;
            case "Processes": ShowProcesses(); break;
            case "Apps": ShowApps(); break;
            case "Presets": ShowPresets(); break;
            case "Startup": ShowStartup(); break;
            case "Health": ShowHealth(); break;
            case "Settings": ShowSettings(); break;
            case "All": ShowTweakList("All tweaks", Filter(_cat.Tweaks)); break;
            case "Needs attention": ShowTweakList("Needs attention", _cat.Tweaks.Where(Engine.IsIssue).ToList()); break;
            default: ShowTweakList(_sel, Filter(_cat.Tweaks.Where(t => t.Category == _sel))); break;
        }
    }

    private List<Tweak> Filter(IEnumerable<Tweak> src)
    {
        if (string.IsNullOrWhiteSpace(_search)) return src.ToList();
        var s = _search.ToLowerInvariant();
        return src.Where(t => t.Name.ToLowerInvariant().Contains(s) || t.Description.ToLowerInvariant().Contains(s) || t.Id.ToLowerInvariant().Contains(s)).ToList();
    }

    private List<Tweak> CurrentTweaks() => _sel switch
    {
        "All" => Filter(_cat.Tweaks),
        "Needs attention" => _cat.Tweaks.Where(Engine.IsIssue).ToList(),
        _ when _cat.Categories.Contains(_sel) => Filter(_cat.Tweaks.Where(t => t.Category == _sel)),
        _ => new()
    };

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e) { if (_navving) return; _search = SearchBox.Text; Render(); }

    private static FrameworkElement NavIcon(string name)
    {
        var vb = new Viewbox { Width = 18, Height = 18, Margin = new Thickness(0, 0, 11, 0), VerticalAlignment = VerticalAlignment.Center };
        var hex = CatHex.TryGetValue(name, out var h) ? h : "#9A9AA6";
        var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
        try
        {
            vb.Child = new System.Windows.Shapes.Path { Data = Geometry.Parse(IconGeo[name]), Stroke = brush, StrokeThickness = 2, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round };
        }
        catch { vb.Child = new Ellipse { Width = 9, Height = 9, Fill = brush }; }
        return vb;
    }

    // ---------------- global search ----------------
    private static readonly Dictionary<string, string> NavKeywords = new()
    {
        ["Home"] = "dashboard usage cpu ram overview",
        ["Networking"] = "wifi wi-fi dns ping internet latency connection speed router",
        ["Health"] = "health check system status scan",
        ["Cleanup"] = "clean junk temp cache debloat bloat trash sweep recycle",
        ["Security"] = "virus antivirus scan malware defender tron threat offline",
        ["Overclock"] = "overclock oc benchmark fps xmp expo cpu gpu ram speed tuning",
        ["Power & Stress"] = "power plan powerplan desktop laptop stress test cpu burn torture wifi network stability jitter loss performance",
        ["Favorites"] = "favorites favourite starred pinned pins my tweaks star",
        ["Restore"] = "restore point rollback system protection backup checkpoint recover undo",
        ["BIOS"] = "bios uefi firmware secure boot tpm virtualization vt xmp expo resizable bar motherboard reboot setup ftpm csm",
        ["BIOS tweaks"] = "bios tweaks hpet dynamic tick tsc mitigations spectre meltdown bcdedit c-states idle low level advanced risky",
        ["Game profiles"] = "game gaming fps profile valorant warzone competitive",
        ["Apps"] = "install apps winget software download programs browser",
        ["Processes"] = "process task kill end useless memory hog",
        ["Startup"] = "startup boot autostart login",
        ["Presets"] = "preset profile configuration export import",
        ["Needs attention"] = "issues problems attention fix broken",
        ["Settings"] = "settings language theme accent colour color density discord appearance",
        ["All"] = "all tweaks everything list",
    };

    private void ShowSearchResults(string query)
    {
        HeaderTitle.Text = Loc.S("Search");
        TweakList.Items.Clear();
        var q = Norm(query);

        var dests = new List<string>();
        foreach (var name in _nav.Keys)
        {
            var label = Loc.T("nav." + name, name);
            var kw = NavKeywords.TryGetValue(name, out var k) ? k : "";
            if (Fuzzy(q, label) || Fuzzy(q, name) || Fuzzy(q, kw)) dests.Add(name);
        }
        if (dests.Count > 0)
        {
            TweakList.Items.Add(SearchHeader(Loc.S("Sections & groups")));
            foreach (var d in dests) TweakList.Items.Add(DestCard(d));
        }

        var hits = _cat.Tweaks.Where(t =>
            Fuzzy(q, Loc.T("tw." + t.Id, t.Name)) || Fuzzy(q, t.Name) ||
            Fuzzy(q, Loc.S(t.Description)) || Fuzzy(q, t.Description) ||
            Norm(t.Id).Contains(q) || Fuzzy(q, t.Category)).Take(40).ToList();
        if (hits.Count > 0)
        {
            TweakList.Items.Add(SearchHeader(Loc.S("Tweaks") + $" · {hits.Count}"));
            foreach (var t in hits) TweakList.Items.Add(BuildCard(t));
        }

        _firstResult = dests.Count > 0 ? dests[0] : (hits.Count > 0 ? hits[0].Category : null);
        int total = dests.Count + hits.Count;
        HeaderSub.Text = total == 0 ? Loc.S("Nothing matched — try another word.") : $"{total} " + Loc.S("result(s)") + $"  ·  “{query}”  ·  " + Loc.S("Enter to open top result");
        if (total == 0) TweakList.Items.Add(new TextBlock { Text = Loc.S("Nothing here."), Opacity = 0.5, Margin = new Thickness(2, 12, 0, 0) });
    }

    private static TextBlock SearchHeader(string t) => new() { Text = t, FontSize = 11, FontWeight = FontWeights.Bold, Opacity = 0.5, Margin = new Thickness(2, 10, 0, 8) };

    private Border DestCard(string name)
    {
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var hex = CatHex.TryGetValue(name, out var h) ? h : "#8B7CF0";
        var cc = (Color)ColorConverter.ConvertFromString(hex);
        var tile = new Border { Width = 40, Height = 40, CornerRadius = new CornerRadius(10), Background = new SolidColorBrush(Color.FromArgb(34, cc.R, cc.G, cc.B)), Margin = new Thickness(0, 0, 14, 0), VerticalAlignment = VerticalAlignment.Center, Child = IconFor(name, 20) };
        Grid.SetColumn(tile, 0); grid.Children.Add(tile);
        var mid = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        mid.Children.Add(new TextBlock { Text = Loc.T("nav." + name, name), FontSize = 15, FontWeight = FontWeights.SemiBold });
        mid.Children.Add(new TextBlock { Text = Loc.S("Go to section"), Opacity = 0.5, FontSize = 11.5, Margin = new Thickness(0, 2, 0, 0) });
        Grid.SetColumn(mid, 1); grid.Children.Add(mid);
        var go = new Wpf.Ui.Controls.Button { Content = Loc.S("Open →"), Appearance = Wpf.Ui.Controls.ControlAppearance.Secondary, VerticalAlignment = VerticalAlignment.Center };
        var n = name; go.Click += (_, _) => Select(n);
        Grid.SetColumn(go, 2); grid.Children.Add(go);
        var card = Card(grid);
        card.Cursor = System.Windows.Input.Cursors.Hand;
        card.MouseLeftButtonUp += (_, _) => Select(n);
        return card;
    }

    private static string Norm(string s)
    {
        if (string.IsNullOrEmpty(s)) return "";
        var d = s.Normalize(System.Text.NormalizationForm.FormD);
        var sb = new System.Text.StringBuilder();
        foreach (var c in d) if (System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.NonSpacingMark) sb.Append(c);
        return sb.ToString().ToLowerInvariant().Trim();
    }
    private static int Lev(string a, string b)
    {
        int n = a.Length, m = b.Length;
        if (n == 0) return m; if (m == 0) return n;
        var prev = new int[m + 1]; var cur = new int[m + 1];
        for (int j = 0; j <= m; j++) prev[j] = j;
        for (int i = 1; i <= n; i++)
        {
            cur[0] = i;
            for (int j = 1; j <= m; j++)
            {
                int cost = a[i - 1] == b[j - 1] ? 0 : 1;
                cur[j] = System.Math.Min(System.Math.Min(cur[j - 1] + 1, prev[j] + 1), prev[j - 1] + cost);
            }
            (prev, cur) = (cur, prev);
        }
        return prev[m];
    }
    // qNorm must already be normalized (via Norm). Matches by contains, prefix, or typo (Levenshtein).
    private static bool Fuzzy(string qNorm, string text)
    {
        if (string.IsNullOrEmpty(qNorm)) return true;
        var t = Norm(text);
        if (t.Length == 0) return false;
        if (t.Contains(qNorm)) return true;
        if (qNorm.Length >= 3)
        {
            foreach (var tok in t.Split(new[] { ' ', '-', '/', '.', ',', '(', ')', ':', '·', '&', '…', '\'' }, System.StringSplitOptions.RemoveEmptyEntries))
            {
                if (tok.StartsWith(qNorm)) return true;
                if (System.Math.Abs(tok.Length - qNorm.Length) <= 2 && Lev(qNorm, tok) <= (qNorm.Length >= 6 ? 2 : 1)) return true;
            }
        }
        return false;
    }

    // ---------------- tweak list ----------------
    private string _listFilter = "all";
    private string _riskFilter = "all";
    private string _lastListTitle = "";
    private List<Tweak> _lastListItems = new();

    private static bool IsPending(string s) => s == "default" || s == "custom";

    private void ShowTweakList(string title, List<Tweak> items)
    {
        if (title != _lastListTitle) { _listFilter = "all"; _riskFilter = "all"; }   // reset filters when navigating to a different list
        _lastListTitle = title; _lastListItems = items;

        int applied = items.Count(t => Engine.State(t) == "applied");
        int pending = items.Count(t => IsPending(Engine.State(t)));
        HeaderTitle.Text = title;
        HeaderSub.Text = $"{items.Count} tweak(s) · {applied} applied";
        TweakList.Items.Clear();
        if (items.Count == 0) { TweakList.Items.Add(new TextBlock { Text = Loc.S("Nothing here."), Opacity = 0.5, Margin = new Thickness(2, 12, 0, 0) }); return; }

        var shown = items.Where(t =>
        {
            var s = Engine.State(t);
            bool stateOk = _listFilter == "all" || (_listFilter == "applied" && s == "applied") || (_listFilter == "pending" && IsPending(s));
            bool riskOk = _riskFilter == "all" || string.Equals(t.Risk, _riskFilter, StringComparison.OrdinalIgnoreCase);
            return stateOk && riskOk;
        }).ToList();

        TweakList.Items.Add(FilterBar(items, shown));
        if (shown.Count == 0) { TweakList.Items.Add(new TextBlock { Text = Loc.S("Nothing matches this filter."), Opacity = 0.5, Margin = new Thickness(2, 10, 0, 0) }); return; }
        int idx = 0;
        foreach (var tw in shown) { var card = BuildCard(tw); TweakList.Items.Add(card); AnimateIn(card, idx++); }
    }

    // staggered entrance: each card fades + slides up, slightly after the one before it
    private void AnimateIn(FrameworkElement el, int index)
    {
        try
        {
            el.Opacity = 0;
            var tt = new TranslateTransform(0, 16);
            el.RenderTransform = tt;
            var delay = System.TimeSpan.FromMilliseconds(System.Math.Min(index, 14) * 32);
            var ease = new System.Windows.Media.Animation.CubicEase { EasingMode = System.Windows.Media.Animation.EasingMode.EaseOut };
            var fade = new System.Windows.Media.Animation.DoubleAnimation(0, 1, System.TimeSpan.FromMilliseconds(240)) { BeginTime = delay, EasingFunction = ease };
            var slide = new System.Windows.Media.Animation.DoubleAnimation(16, 0, System.TimeSpan.FromMilliseconds(320)) { BeginTime = delay, EasingFunction = ease };
            el.BeginAnimation(OpacityProperty, fade);
            tt.BeginAnimation(TranslateTransform.YProperty, slide);
        }
        catch { }
    }

    private FrameworkElement FilterBar(List<Tweak> items, List<Tweak> shown)
    {
        int all = items.Count;
        int pending = items.Count(t => IsPending(Engine.State(t)));
        int applied = items.Count(t => Engine.State(t) == "applied");

        var outer = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };

        // row 1: state chips (left) + bulk actions (right)
        var row1 = new Grid();
        row1.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        row1.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var states = new StackPanel { Orientation = Orientation.Horizontal };
        states.Children.Add(FilterChip("state", "all", Loc.S("All"), all));
        states.Children.Add(FilterChip("state", "pending", Loc.S("Not applied"), pending));
        states.Children.Add(FilterChip("state", "applied", Loc.S("Applied"), applied));
        Grid.SetColumn(states, 0); row1.Children.Add(states);

        var bulk = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        var toApply = shown.Where(t => IsPending(Engine.State(t)) && t.Reversible && t.Apply.Count > 0 && (!t.RequiresAdmin || IsAdmin())).ToList();
        var toRevert = shown.Where(t => Engine.State(t) == "applied" && t.Reversible && t.Revert.Count > 0 && (!t.RequiresAdmin || IsAdmin())).ToList();
        if (toApply.Count > 0)
        {
            var ab = Btn(Loc.S("Apply all shown") + $" ({toApply.Count})", () => ConfirmBulk(toApply, false));
            ab.Appearance = Wpf.Ui.Controls.ControlAppearance.Primary; ab.Margin = new Thickness(0, 0, 8, 0);
            if (_busy) ab.IsEnabled = false;
            bulk.Children.Add(ab);
        }
        if (toRevert.Count > 0)
        {
            var rb = Btn(Loc.S("Revert all shown") + $" ({toRevert.Count})", () => ConfirmBulk(toRevert, true));
            rb.Appearance = Wpf.Ui.Controls.ControlAppearance.Secondary;
            if (_busy) rb.IsEnabled = false;
            bulk.Children.Add(rb);
        }
        Grid.SetColumn(bulk, 1); row1.Children.Add(bulk);
        outer.Children.Add(row1);

        // row 2: risk chips
        var risks = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 8, 0, 0) };
        risks.Children.Add(FilterChip("risk", "all", Loc.S("Any risk"), items.Count));
        risks.Children.Add(FilterChip("risk", "low", Loc.S("Low"), items.Count(t => t.Risk == "low")));
        risks.Children.Add(FilterChip("risk", "medium", Loc.S("Medium"), items.Count(t => t.Risk == "medium")));
        risks.Children.Add(FilterChip("risk", "high", Loc.S("High"), items.Count(t => t.Risk == "high")));
        outer.Children.Add(risks);

        return outer;
    }

    private FrameworkElement FilterChip(string group, string key, string label, int n)
    {
        bool on = (group == "state" ? _listFilter : _riskFilter) == key;
        var ua = UiAccent;
        var b = new Border
        {
            CornerRadius = new CornerRadius(9),
            Padding = new Thickness(13, 5, 13, 5),
            Margin = new Thickness(0, 0, 8, 0),
            Background = new SolidColorBrush(on ? Color.FromArgb(40, ua.R, ua.G, ua.B) : Color.FromArgb(0, 0, 0, 0)),
            BorderBrush = new SolidColorBrush(on ? Color.FromArgb(150, ua.R, ua.G, ua.B) : CardBorder),
            BorderThickness = new Thickness(1),
            Cursor = System.Windows.Input.Cursors.Hand,
            Child = new TextBlock { Text = $"{label} · {n}", FontSize = 12.5, FontWeight = on ? FontWeights.SemiBold : FontWeights.Normal, Opacity = on ? 1 : 0.72 }
        };
        b.MouseLeftButtonUp += (_, e) => { e.Handled = true; if (group == "state") _listFilter = key; else _riskFilter = key; ShowTweakList(_lastListTitle, _lastListItems); };
        return b;
    }

    private void ConfirmBulk(List<Tweak> set, bool revert)
    {
        if (set.Count == 0) return;
        var verb = revert ? Loc.S("revert") : Loc.S("apply");
        var names = string.Join("\n", set.Take(12).Select(t => "• " + Loc.T("tw." + t.Id, t.Name)));
        if (set.Count > 12) names += "\n" + string.Format(Loc.S("…and {0} more"), set.Count - 12);
        bool reboot = set.Any(t => t.NeedsRestart);
        var msg = string.Format(Loc.S("About to {0} {1} tweak(s):\n\n{2}\n\nEach is reversible. Continue?"), verb, set.Count, names)
                + (reboot ? "\n\n" + Loc.S("Some need a restart to fully take effect.") : "");
        if (System.Windows.MessageBox.Show(this, msg, Loc.S("VoidTweaks — Bulk action"), System.Windows.MessageBoxButton.YesNo, System.Windows.MessageBoxImage.Question) != System.Windows.MessageBoxResult.Yes) return;
        RunMany(set.ToArray(), revert, (revert ? "revert all: " : "apply all: ") + set.Count);
    }

    private Border BuildCard(Tweak tw)
    {
        var state = Engine.State(tw);
        bool toggleable = tw.Reversible && tw.Revert.Count > 0;
        Color glow = state switch
        {
            "applied" => C(0x4C, 0xC3, 0x8A),   // green glow = applied
            "custom" => C(0xE5, 0xAA, 0x3D),
            "action" => C(0x5B, 0x9B, 0xFF),
            "default" => C(0xEF, 0x6A, 0x60),   // red glow = not applied
            _ => C(0x6A, 0x6A, 0x77)
        };

        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var catHex = CatHex.TryGetValue(tw.Category, out var ch) ? ch : "#8B7CF0";
        var cc = (Color)ColorConverter.ConvertFromString(catHex);
        var tile = new Border { Width = 46, Height = 46, CornerRadius = new CornerRadius(12), Background = new SolidColorBrush(Color.FromArgb(38, cc.R, cc.G, cc.B)), Margin = new Thickness(0, 1, 16, 0), VerticalAlignment = VerticalAlignment.Top, Child = IconFor(tw.Category, 24), ToolTip = tw.Apply.Count > 0 ? Loc.S("Runs:") + "\n" + string.Join("\n", tw.Apply) : null };
        Grid.SetColumn(tile, 0); grid.Children.Add(tile);

        var left = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        left.Children.Add(new TextBlock { Text = Loc.T("tw." + tw.Id, tw.Name), FontSize = 16.5, FontWeight = FontWeights.SemiBold });
        left.Children.Add(new TextBlock { Text = Loc.S(tw.Description), Opacity = 0.62, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 7, 14, 0), FontSize = 12.5 });
        var tags = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 9, 0, 0) };
        tags.Children.Add(Badge(tw.Risk + " risk", RiskColor(tw.Risk)));
        if (tw.RequiresAdmin) tags.Children.Add(Badge("ADMIN", C(0xE5, 0xAA, 0x3D)));
        if (tw.NeedsRestart) tags.Children.Add(Badge("REBOOT", C(0x5B, 0x9B, 0xFF)));
        left.Children.Add(tags);
        Grid.SetColumn(left, 1); grid.Children.Add(left);

        var right = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(14, 0, 0, 0) };
        right.Children.Add(FavStar(tw.Id));
        var (chipTxt, chipCol) = StateChip(state);
        var chip = StatusChip(chipTxt, chipCol); ((FrameworkElement)chip).Margin = new Thickness(0, 2, 2, 0);
        right.Children.Add(chip);
        if (toggleable)
        {
            var ts = new Wpf.Ui.Controls.ToggleSwitch { IsChecked = state == "applied", Margin = new Thickness(0, 12, 0, 0), HorizontalAlignment = HorizontalAlignment.Right };
            if (tw.RequiresAdmin && !IsAdmin()) { ts.IsEnabled = false; ts.ToolTip = Loc.S("Needs administrator"); }
            bool init = true;
            ts.Checked += (_, _) => { if (init) return; RunMany(new[] { tw }, false, "apply: " + tw.Name); };
            ts.Unchecked += (_, _) => { if (init) return; RunMany(new[] { tw }, true, "revert: " + tw.Name); };
            init = false;
            right.Children.Add(ts);
        }
        else
        {
            var apply = new Wpf.Ui.Controls.Button { Content = Loc.S("Apply"), Appearance = Wpf.Ui.Controls.ControlAppearance.Primary, Width = 92, Margin = new Thickness(0, 12, 0, 0), HorizontalAlignment = HorizontalAlignment.Right };
            if (tw.RequiresAdmin && !IsAdmin()) { apply.IsEnabled = false; apply.ToolTip = Loc.S("Needs administrator"); }
            apply.Click += (_, _) => { apply.Content = Loc.S("Running…"); apply.IsEnabled = false; RunMany(new[] { tw }, false, "run: " + tw.Name); };
            right.Children.Add(apply);
        }
        Grid.SetColumn(right, 2); grid.Children.Add(right);

        return GlowCard(grid, glow);
    }

    private FrameworkElement FavStar(string id)
    {
        bool fav = _favs.Contains(id);
        var star = new TextBlock { Text = fav ? "★" : "☆", FontSize = 17, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 0, 2, 4), Cursor = System.Windows.Input.Cursors.Hand, Foreground = new SolidColorBrush(fav ? C(0xF2, 0xC1, 0x4E) : Color.FromArgb(120, 255, 255, 255)), ToolTip = Loc.S(fav ? "Unpin from Favorites" : "Pin to Favorites") };
        star.MouseLeftButtonUp += (_, e) =>
        {
            e.Handled = true;
            bool now = Engine.ToggleFavorite(id);
            _favs = Engine.GetFavorites();
            star.Text = now ? "★" : "☆";
            star.Foreground = new SolidColorBrush(now ? C(0xF2, 0xC1, 0x4E) : Color.FromArgb(120, 255, 255, 255));
            star.ToolTip = Loc.S(now ? "Unpin from Favorites" : "Pin to Favorites");
            ShowToast(now ? Loc.S("Pinned ★") : Loc.S("Unpinned"));
        };
        return star;
    }

    private static FrameworkElement IconFor(string name, double size)
    {
        var vb = new Viewbox { Width = size, Height = size, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
        var hex = CatHex.TryGetValue(name, out var h) ? h : "#9A9AA6";
        var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
        try { vb.Child = new System.Windows.Shapes.Path { Data = Geometry.Parse(IconGeo[name]), Stroke = brush, StrokeThickness = 2, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round }; }
        catch { vb.Child = new Ellipse { Width = 10, Height = 10, Fill = brush }; }
        return vb;
    }

    // EXM-style card: flat neutral surface, a thin coloured left accent bar carries the status identity,
    // and only a soft shadow (no heavy glow). Replaces the old green/red glow.
    private static Border GlowCard(UIElement child, Color accent)
    {
        var baseBg = CardBg;
        var hoverBg = CardBgHover;
        var inner = new Border
        {
            Background = new SolidColorBrush(baseBg),
            BorderBrush = new SolidColorBrush(CardBorder),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(14),
            Padding = new Thickness(_compact ? 13 : 18),
            Child = child
        };
        // thin colored accent bar on the left edge = the status identity
        var accentBar = new Border { Width = 4, CornerRadius = new CornerRadius(4, 0, 0, 4), Background = new SolidColorBrush(accent), Margin = new Thickness(0, 0, 0, 0), HorizontalAlignment = HorizontalAlignment.Left };
        var grid = new Grid();
        grid.Children.Add(inner);
        grid.Children.Add(accentBar);
        var b = new Border
        {
            CornerRadius = new CornerRadius(14),
            Margin = new Thickness(0, 0, 0, _compact ? 9 : 13),
            Child = grid
        };
        inner.MouseEnter += (_, _) => inner.Background = new SolidColorBrush(hoverBg);
        inner.MouseLeave += (_, _) => inner.Background = new SolidColorBrush(baseBg);
        return b;
    }

    // ---------------- home ----------------
    private void ShowHome()
    {
        HeaderTitle.Text = Loc.S("Home");
        HeaderSub.Text = Loc.S("Live system usage and what's worth doing next");
        TweakList.Items.Clear();

        var row = new Grid { Margin = new Thickness(0, 0, 0, 2) };
        for (int i = 0; i < 3; i++) row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var cpuCard = LiveGauge("CPU", C(0x8B, 0x7C, 0xF0), out var cpuTxt, out var cpuBar, out var cpuSpark); cpuCard.Margin = new Thickness(0, 0, 10, 0);
        var ramCard = LiveGauge("MEMORY", C(0x35, 0xB9, 0xAD), out var ramTxt, out var ramBar, out var ramSpark); ramCard.Margin = new Thickness(0, 0, 10, 0);
        var diskCard = GaugeCard("SYSTEM DISK", out var diskBar, out var diskTxt);
        int diskPct = (int)System.Math.Max(0, Engine.DiskUsedPercent());
        diskBar.Value = diskPct; diskTxt.Text = diskPct + "%"; diskBar.Foreground = UsageGrad(diskPct);
        Grid.SetColumn(cpuCard, 0); Grid.SetColumn(ramCard, 1); Grid.SetColumn(diskCard, 2);
        row.Children.Add(cpuCard); row.Children.Add(ramCard); row.Children.Add(diskCard);
        TweakList.Items.Add(row);

        var gpuCard = InfoCard("GPU", GpuText.Text);
        TweakList.Items.Add(gpuCard);

        // quick actions (tidy, uniform EXM row inside a titled card)
        var qaSec = Section("Quick actions", "");
        var qa = new WrapPanel { Margin = new Thickness(0, 2, 0, 0) };
        void AddQa(string txt, System.Action act, bool primary = false)
        {
            var b = Btn(txt, act); b.Height = 40; b.MinWidth = 150; b.Margin = new Thickness(0, 0, 8, 8);
            if (primary) b.Appearance = Wpf.Ui.Controls.ControlAppearance.Primary;
            qa.Children.Add(b);
        }
        AddQa("⚡  Boost", () => BoostBtn_Click(this, new RoutedEventArgs()), true);
        AddQa("🧹  Clean junk", () => RunCleanupSet(new[] { "clean-temp", "clean-windows-temp", "maint-clear-thumbnails", "maint-clear-store-cache", "maint-empty-recyclebin" }, "Clean junk"));
        AddQa("🛡️  Scan", () => Select("Security"));
        AddQa("💾  Restore point", CreateRestorePointNow);
        AddQa("📊  Benchmark", () => Select("Overclock"));
        AddQa("⚡  Power & Stress", () => Select("Power & Stress"));
        qaSec.Children.Add(qa);
        TweakList.Items.Add(Card(qaSec));

        _liveHook = () =>
        {
            cpuBar.Value = _cpuPct; cpuTxt.Text = _cpuPct + "%"; cpuBar.Foreground = UsageGrad(_cpuPct); UpdateSpark(cpuSpark, _cpuHist);
            ramBar.Value = _ramPct; ramTxt.Text = _ramPct + "%"; ramBar.Foreground = UsageGrad(_ramPct); UpdateSpark(ramSpark, _ramHist);
        };
        _liveHook();

        var recs = BuildRecommendations();
        var panel = new StackPanel { Margin = new Thickness(0, 12, 0, 0) };
        panel.Children.Add(new TextBlock { Text = Loc.S("Recommendations"), FontSize = 16.5, FontWeight = FontWeights.SemiBold, Margin = new Thickness(2, 0, 0, 10) });
        if (recs.Count == 0) panel.Children.Add(new TextBlock { Text = Loc.S("All good — nothing urgent right now. Nice."), Opacity = 0.6, Margin = new Thickness(2, 0, 0, 0) });
        foreach (var r in recs) panel.Children.Add(RecCard(r));
        TweakList.Items.Add(panel);
    }

    private record Rec(string Title, string Detail, string Go, Color Col);
    private List<Rec> BuildRecommendations()
    {
        var l = new List<Rec>();
        int issues = _cat.Tweaks.Count(Engine.IsIssue);
        if (issues > 0) l.Add(new Rec($"{issues} tweak(s) need attention", "Recommended tweaks aren't applied yet.", "Needs attention", C(0xEF, 0x6A, 0x60)));
        if (_cat.Tweaks.Count(t => Engine.State(t) == "applied") == 0) l.Add(new Rec("No tweaks applied yet", "Pick a preset (Gaming / Performance) to start fast.", "Presets", C(0x8B, 0x7C, 0xF0)));
        if (_ramPct >= 85) l.Add(new Rec("Memory is under pressure", $"RAM at {_ramPct}%. Hit ⚡ Boost to free standby + working sets.", "", C(0xE5, 0xAA, 0x3D)));
        bool wuBad = _cat.Tweaks.Any(t => (t.Id == "fix-wu-service" || t.Id == "fix-wu-policy") && Engine.IsIssue(t));
        if (wuBad) l.Add(new Rec("Windows Update blocked", "A service or policy is stopping updates — see Fixes.", "Fixes", C(0xEF, 0x6A, 0x60)));
        try { int su = Engine.StartupItems().Count(i => i.Enabled); if (su > 8) l.Add(new Rec($"{su} startup apps", "Lots of apps launch at boot — trim them.", "Startup", C(0xE5, 0xAA, 0x3D))); } catch { }
        try { int uz = Engine.Processes().Count(p => p.Type == "useless"); if (uz > 0) l.Add(new Rec($"{uz} useless process(es)", "Background hogs you can safely end.", "Processes", C(0x5B, 0x9B, 0xFF))); } catch { }
        return l;
    }
    private Border RecCard(Rec r)
    {
        var grid = TwoCol();
        var left = new StackPanel();
        var head = new StackPanel { Orientation = Orientation.Horizontal };
        head.Children.Add(new Border { Width = 9, Height = 9, CornerRadius = new CornerRadius(5), Background = new SolidColorBrush(r.Col), Margin = new Thickness(0, 0, 9, 0), VerticalAlignment = VerticalAlignment.Center });
        head.Children.Add(new TextBlock { Text = Loc.S(r.Title), FontSize = 14.5, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center });
        left.Children.Add(head);
        left.Children.Add(new TextBlock { Text = Loc.S(r.Detail), Opacity = 0.62, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(18, 6, 14, 0), FontSize = 12.5 });
        Grid.SetColumn(left, 0); grid.Children.Add(left);
        if (!string.IsNullOrEmpty(r.Go))
        {
            var b = new Wpf.Ui.Controls.Button { Content = Loc.S("Open →"), Appearance = Wpf.Ui.Controls.ControlAppearance.Secondary, VerticalAlignment = VerticalAlignment.Center };
            var go = r.Go; b.Click += (_, _) => Select(go);
            Grid.SetColumn(b, 1); grid.Children.Add(b);
        }
        return Card(grid);
    }
    private Border GaugeCard(string label, out ProgressBar bar, out TextBlock val)
    {
        var sp = new StackPanel();
        sp.Children.Add(new TextBlock { Text = label, FontSize = 11, FontWeight = FontWeights.SemiBold, Opacity = 0.55 });
        val = new TextBlock { Text = Loc.S("—"), FontSize = 30, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 3, 0, 9) };
        sp.Children.Add(val);
        bar = new ProgressBar { Minimum = 0, Maximum = 100, Height = 10, Value = 0 };
        sp.Children.Add(bar);
        return Card(sp);
    }
    private Border LiveGauge(string label, Color col, out TextBlock val, out ProgressBar bar, out Polyline spark)
    {
        var sp = new StackPanel();
        sp.Children.Add(new TextBlock { Text = label, FontSize = 11, FontWeight = FontWeights.SemiBold, Opacity = 0.55 });
        val = new TextBlock { Text = "—", FontSize = 30, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 3, 0, 8) };
        sp.Children.Add(val);
        bar = new ProgressBar { Minimum = 0, Maximum = 100, Height = 7, Value = 0 };
        sp.Children.Add(bar);
        sp.Children.Add(Sparkline(out spark, col));
        return Card(sp);
    }
    private static Border InfoCard(string label, string value)
    {
        var sp = new StackPanel();
        sp.Children.Add(new TextBlock { Text = label, FontSize = 11, FontWeight = FontWeights.SemiBold, Opacity = 0.55 });
        sp.Children.Add(new TextBlock { Text = string.IsNullOrWhiteSpace(value) ? "—" : value, FontSize = 14, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 10, 0, 0), TextWrapping = TextWrapping.Wrap });
        return Card(sp);
    }
    private static LinearGradientBrush UsageGrad(int p) => p >= 85 ? Grad("#EF6A60", "#E5AA3D") : p >= 65 ? Grad("#E5AA3D", "#8B7CF0") : Grad("#35B9AD", "#8B7CF0");

    // ---------------- networking ----------------
    private void ShowNetwork()
    {
        HeaderTitle.Text = Loc.S("Networking");
        HeaderSub.Text = Loc.S("Test your connection, benchmark DNS, then apply the right tweaks");
        TweakList.Items.Clear();

        var info = Section("Your connection", "Live adapter and Wi‑Fi link details.");
        var infoTxt = new TextBlock { Text = Loc.S("Reading…"), Opacity = 0.72, FontSize = 12.5, TextWrapping = TextWrapping.Wrap, FontFamily = new FontFamily("Cascadia Mono, Consolas") };
        info.Children.Add(infoTxt);
        TweakList.Items.Add(Card(info));
        RunAsync(Engine.NetInfo, infoTxt);

        var test = Section("Connection test", "Ping + download speed (Cloudflare) and a DNS resolver benchmark. Read‑only — changes nothing.");
        var btns = new StackPanel { Orientation = Orientation.Horizontal };
        var resTxt = new TextBlock { Text = Loc.S(""), Opacity = 0.82, FontSize = 12.5, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 11, 0, 0), FontFamily = new FontFamily("Cascadia Mono, Consolas") };
        var b1 = Btn("Run speed + ping", () => RunAsync(Engine.NetTest, resTxt)); b1.Appearance = Wpf.Ui.Controls.ControlAppearance.Primary; b1.Margin = new Thickness(0, 0, 8, 0);
        var b2 = Btn("DNS benchmark", () => RunAsync(Engine.DnsBench, resTxt));
        btns.Children.Add(b1); btns.Children.Add(b2);
        test.Children.Add(btns); test.Children.Add(resTxt);
        TweakList.Items.Add(Card(test));

        var (title, sub, tips) = RegionAdvice(_netRegion);
        var rec = Section(title, sub);
        var regrow = new WrapPanel { Margin = new Thickness(0, 0, 0, 10) };
        foreach (var r in NetRegions)
        {
            bool on = r == _netRegion;
            var rb = new Wpf.Ui.Controls.Button { Content = r, Appearance = on ? Wpf.Ui.Controls.ControlAppearance.Primary : Wpf.Ui.Controls.ControlAppearance.Secondary, Margin = new Thickness(0, 0, 8, 0) };
            var rr = r; rb.Click += (_, _) => { _netRegion = rr; ShowNetwork(); };
            regrow.Children.Add(rb);
        }
        rec.Children.Add(regrow);
        foreach (var s in tips) rec.Children.Add(new TextBlock { Text = Loc.S(s), Opacity = 0.72, TextWrapping = TextWrapping.Wrap, FontSize = 12.5, Margin = new Thickness(0, 0, 0, 8) });
        var go = Btn("Open Network tweaks →", () => Select("Network")); go.Appearance = Wpf.Ui.Controls.ControlAppearance.Secondary;
        rec.Children.Add(go);
        TweakList.Items.Add(Card(rec));
    }

    private static (string title, string sub, string[] tips) RegionAdvice(string region) => region switch
    {
        "America" => ("Best settings — America", "US · Canada · LATAM (Comcast · Spectrum · AT&T · Claro…).", new[]
        {
            "•  DNS:  Cloudflare 1.1.1.1 and Google 8.8.8.8 are both widely peered across North & South America — benchmark to see which wins on your line. Quad9 9.9.9.9 adds malware filtering.",
            "•  Wi‑Fi band:  prefer 5 GHz (channels 36 / 40 / 44 / 48). In the US/Canada 2.4 GHz is limited to channels 1–11 — stick to 1, 6 or 11.",
            "•  Router:  enable WPA3 (or WPA2‑AES), update firmware, disable 'band steering' if devices drop to 2.4 GHz.",
            "•  Latency:  apply the Network tweaks (Nagle off, TCP auto‑tuning normal, DNS cache) for lower ping to NA / LATAM servers."
        }),
        "Asia" => ("Best settings — Asia", "JP · KR · SG · IN · SEA (NTT · SK · Singtel · Jio…).", new[]
        {
            "•  DNS:  Cloudflare 1.1.1.1 has strong presence in Singapore, Tokyo & Hong Kong; Google 8.8.8.8 is a solid backup. In some countries your ISP's own resolver is fastest — run the benchmark to be sure.",
            "•  Wi‑Fi band:  prefer 5 GHz (channels 36 / 40 / 44 / 48). 2.4 GHz allows channels 1–13 in most of Asia — use 1, 6 or 11 to avoid overlap.",
            "•  Router:  enable WPA3 (or WPA2‑AES), keep firmware updated, disable 'band steering' if needed.",
            "•  Latency:  apply the Network tweaks for lower ping — a nearby city server usually beats a 'global' one."
        }),
        _ => ("Best settings — Europe / Portugal", "PT · EU (MEO · NOS · Vodafone…).", new[]
        {
            "•  DNS:  Cloudflare 1.1.1.1 / 1.0.0.1 — strong peering in Lisbon & Porto, usually the lowest latency here. Quad9 9.9.9.9 if you want malware filtering. Run the benchmark to confirm the fastest on your line.",
            "•  Wi‑Fi band:  prefer 5 GHz for speed (channels 36 / 40 / 44 / 48). Keep 2.4 GHz on channel 1, 6 or 11 only — longer range but slower and crowded.",
            "•  Router:  enable WPA3 (or WPA2‑AES), keep firmware updated, and turn off 'band steering' if devices keep dropping to 2.4 GHz.",
            "•  Latency:  apply the Network tweaks (disable Nagle, TCP auto‑tuning = normal, DNS cache on) for lower in‑game ping."
        }),
    };

    private void RunAsync(System.Func<string> work, TextBlock target)
    {
        target.Text = Loc.S("Running…");
        System.Threading.Tasks.Task.Run(() =>
        {
            string r; try { r = work(); } catch (System.Exception ex) { r = "Error: " + ex.Message; }
            Dispatcher.Invoke(() => { target.Text = string.IsNullOrWhiteSpace(r) ? "(no output)" : r; Log(r); });
        });
    }

    // ---------------- presets ----------------
    private void ShowPresets()
    {
        HeaderTitle.Text = Loc.S("Presets");
        int appliedN = _cat.Tweaks.Count(t => Engine.State(t) == "applied");
        HeaderSub.Text = $"You currently have {appliedN} tweak(s) applied.";
        TweakList.Items.Clear();

        // toolbar: save current / export / import
        var tools = Section("Your profile", "Save the tweaks you have applied now as a reusable preset, or back it up to a file.");
        var trow = new WrapPanel();
        var save = Btn("Save current as preset…", SaveCurrentPreset); save.Appearance = Wpf.Ui.Controls.ControlAppearance.Primary; save.Margin = new Thickness(0, 0, 8, 6);
        var exp = Btn("Export…", ExportProfile); exp.Margin = new Thickness(0, 0, 8, 6);
        var imp = Btn("Import…", ImportProfile);
        trow.Children.Add(save); trow.Children.Add(exp); trow.Children.Add(imp);
        tools.Children.Add(trow);
        TweakList.Items.Add(Card(tools));

        var user = Engine.LoadUserPresets();
        foreach (var p in Engine.LoadPresets()) TweakList.Items.Add(PresetCard(p, false));
        if (user.Count > 0)
        {
            TweakList.Items.Add(new TextBlock { Text = Loc.S("YOUR PRESETS"), FontSize = 10, FontWeight = FontWeights.Bold, Opacity = 0.4, Margin = new Thickness(2, 10, 0, 6) });
            foreach (var p in user) TweakList.Items.Add(PresetCard(p, true));
        }
    }

    private Border PresetCard(Preset p, bool editable)
    {
        var pp = p;
        int ap = p.Apply.Count(id => _cat.Tweaks.FirstOrDefault(t => t.Id == id) is { } t && Engine.State(t) == "applied");
        bool full = p.Mode != "revert-all" && p.Apply.Count > 0 && ap == p.Apply.Count;
        var accent = full ? C(0x4C, 0xC3, 0x8A) : _accent;

        var sp = new StackPanel();
        var head = new Grid();
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        head.Children.Add(new TextBlock { Text = Loc.S(p.Name), FontSize = 15.5, FontWeight = FontWeights.Bold, VerticalAlignment = VerticalAlignment.Center });
        if (p.Mode != "revert-all" && p.Apply.Count > 0)
        {
            var chip = StatusChip(full ? "Active" : (ap > 0 ? $"{ap}/{p.Apply.Count}" : "Inactive"), full ? C(0x4C, 0xC3, 0x8A) : (ap > 0 ? C(0xE5, 0xAA, 0x3D) : C(0x9A, 0x9A, 0xA6)));
            Grid.SetColumn((FrameworkElement)chip, 1); head.Children.Add(chip);
        }
        sp.Children.Add(head);
        if (!string.IsNullOrWhiteSpace(p.Description))
            sp.Children.Add(new TextBlock { Text = Loc.S(p.Description), Opacity = 0.6, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 9, 0, 0), FontSize = 12.5 });

        var brow = new Grid { Margin = new Thickness(0, 15, 0, 0) };
        brow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        brow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var apply = new Wpf.Ui.Controls.Button { Content = Loc.S("Apply →"), Appearance = Wpf.Ui.Controls.ControlAppearance.Primary, HorizontalAlignment = HorizontalAlignment.Stretch, Height = 38, Margin = new Thickness(0, 0, 8, 0) };
        apply.Click += (_, _) => ApplyPreset(pp);
        Grid.SetColumn(apply, 0); brow.Children.Add(apply);
        if (editable)
        {
            var erow = new StackPanel { Orientation = Orientation.Horizontal };
            var ren = new Wpf.Ui.Controls.Button { Content = Loc.S("Rename"), Appearance = Wpf.Ui.Controls.ControlAppearance.Secondary, Height = 38, Margin = new Thickness(0, 0, 8, 0) };
            ren.Click += (_, _) => RenamePreset(pp);
            var del = new Wpf.Ui.Controls.Button { Content = Loc.S("Delete"), Appearance = Wpf.Ui.Controls.ControlAppearance.Danger, Height = 38 };
            del.Click += (_, _) => DeletePreset(pp);
            erow.Children.Add(ren); erow.Children.Add(del);
            Grid.SetColumn(erow, 1); brow.Children.Add(erow);
        }
        sp.Children.Add(brow);
        return GlowCard(sp, accent);
    }

    private void SaveCurrentPreset()
    {
        var ids = _cat.Tweaks.Where(t => Engine.State(t) == "applied").Select(t => t.Id).ToList();
        if (ids.Count == 0) { Log("Nothing applied to save."); return; }
        var name = Prompt("Name this preset", $"My preset ({System.DateTime.Now:MMM d})");
        if (string.IsNullOrWhiteSpace(name)) return;
        var list = Engine.LoadUserPresets();
        list.RemoveAll(x => x.Name == name);
        list.Add(new Preset { Name = name, Description = $"{ids.Count} tweak(s), saved {System.DateTime.Now:MMM d, HH:mm}", Apply = ids });
        Engine.SaveUserPresets(list);
        Log($"Saved preset '{name}' ({ids.Count} tweaks).");
        ShowPresets();
    }
    private void RenamePreset(Preset p)
    {
        var name = Prompt("Rename preset", p.Name);
        if (string.IsNullOrWhiteSpace(name) || name == p.Name) return;
        var list = Engine.LoadUserPresets();
        var m = list.FirstOrDefault(x => x.Name == p.Name); if (m != null) m.Name = name;
        Engine.SaveUserPresets(list); ShowPresets();
    }
    private void DeletePreset(Preset p)
    {
        if (System.Windows.MessageBox.Show(this, $"Delete preset '{p.Name}'?", "VoidTweaks", System.Windows.MessageBoxButton.YesNo, System.Windows.MessageBoxImage.Question) != System.Windows.MessageBoxResult.Yes) return;
        var list = Engine.LoadUserPresets(); list.RemoveAll(x => x.Name == p.Name);
        Engine.SaveUserPresets(list); Log($"Deleted preset '{p.Name}'."); ShowPresets();
    }
    private void ExportProfile()
    {
        var dlg = new Microsoft.Win32.SaveFileDialog { FileName = "voidtweaks-profile.json", Filter = "JSON profile (*.json)|*.json", DefaultExt = ".json" };
        if (dlg.ShowDialog(this) != true) return;
        var ids = _cat.Tweaks.Where(t => Engine.State(t) == "applied").Select(t => t.Id);
        Log(Engine.ExportProfile(ids, dlg.FileName));
    }
    private void ImportProfile()
    {
        var dlg = new Microsoft.Win32.OpenFileDialog { Filter = "JSON profile (*.json)|*.json", DefaultExt = ".json" };
        if (dlg.ShowDialog(this) != true) return;
        var ids = Engine.ImportProfile(dlg.FileName);
        if (ids.Count == 0) { Log("Import: no tweaks found in that file."); return; }
        var set = _cat.Tweaks.Where(t => ids.Contains(t.Id));
        RunMany(set, false, "import profile");
    }

    private string? Prompt(string title, string def = "")
    {
        var win = new Window { Title = "VoidTweaks", Width = 400, Height = 168, WindowStartupLocation = WindowStartupLocation.CenterOwner, ResizeMode = ResizeMode.NoResize, WindowStyle = WindowStyle.ToolWindow, Owner = this };
        var sp = new StackPanel { Margin = new Thickness(18) };
        sp.Children.Add(new TextBlock { Text = title, Margin = new Thickness(0, 0, 0, 9), FontSize = 13.5 });
        var tb = new System.Windows.Controls.TextBox { Text = def, Margin = new Thickness(0, 0, 0, 14), FontSize = 13, Padding = new Thickness(6, 4, 6, 4) };
        tb.SelectAll();
        var row = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        var ok = new System.Windows.Controls.Button { Content = Loc.S("OK"), Width = 76, Margin = new Thickness(0, 0, 8, 0), IsDefault = true };
        var cancel = new System.Windows.Controls.Button { Content = Loc.S("Cancel"), Width = 76, IsCancel = true };
        row.Children.Add(ok); row.Children.Add(cancel);
        sp.Children.Add(tb); sp.Children.Add(row);
        win.Content = sp;
        string? result = null;
        ok.Click += (_, _) => { result = tb.Text; win.DialogResult = true; };
        tb.Focus();
        return win.ShowDialog() == true ? result : null;
    }

    private void ApplyPreset(Preset p)
    {
        if (p.Mode == "revert-all") { RunMany(_cat.Tweaks.Where(t => t.Reversible && t.Revert.Count > 0), true, "preset: " + p.Name); return; }
        RunMany(_cat.Tweaks.Where(t => p.Apply.Contains(t.Id)), false, "preset: " + p.Name);
    }

    // ---------------- startup ----------------
    private void ShowStartup()
    {
        var items = Engine.StartupItems();
        HeaderTitle.Text = Loc.S("Startup apps");
        HeaderSub.Text = $"{items.Count} item(s), {items.Count(i => i.Enabled)} enabled — disabling is reversible";
        TweakList.Items.Clear();
        foreach (var it in items)
        {
            var rec = it;
            var grid = TwoCol();
            var left = new StackPanel();
            var row = new StackPanel { Orientation = Orientation.Horizontal };
            row.Children.Add(new TextBlock { Text = it.Name, FontSize = 15, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 10, 0) });
            row.Children.Add(Badge(it.Source, C(0x5B, 0x9B, 0xFF)));
            if (it.Admin) row.Children.Add(Badge("ADMIN", C(0xE5, 0xAA, 0x3D)));
            left.Children.Add(row);
            left.Children.Add(new TextBlock { Text = it.Cmd, Opacity = 0.55, TextWrapping = TextWrapping.Wrap, MaxHeight = 32, Margin = new Thickness(0, 7, 14, 0), FontSize = 11.5 });
            Grid.SetColumn(left, 0); grid.Children.Add(left);
            var right = new StackPanel { HorizontalAlignment = HorizontalAlignment.Right };
            right.Children.Add(PillBox(it.Enabled ? "Enabled" : "Disabled", it.Enabled ? C(0x4C, 0xC3, 0x8A) : C(0x9A, 0x9A, 0xA6)));
            var btn = new Wpf.Ui.Controls.Button { Content = it.Enabled ? "Disable" : "Enable", Appearance = it.Enabled ? Wpf.Ui.Controls.ControlAppearance.Secondary : Wpf.Ui.Controls.ControlAppearance.Success, Width = 90, Margin = new Thickness(0, 11, 0, 0), HorizontalAlignment = HorizontalAlignment.Right };
            if (it.Admin && !IsAdmin()) { btn.IsEnabled = false; btn.ToolTip = Loc.S("Needs administrator"); }
            btn.Click += (_, _) => { if (rec.Enabled) Engine.DisableStartup(rec); else Engine.EnableStartup(rec); Log($"Startup: {(rec.Enabled ? "disabled" : "enabled")} '{rec.Name}'."); ShowStartup(); };
            right.Children.Add(btn);
            Grid.SetColumn(right, 1); grid.Children.Add(right);
            TweakList.Items.Add(Card(grid));
        }
    }

    // ---------------- health ----------------
    private record HealthCheck(string Title, bool Bad, string Detail, int Penalty);
    private void ShowHealth()
    {
        HeaderTitle.Text = Loc.S("Health check");
        HeaderSub.Text = Loc.S("A live snapshot of your system — scored, with what's worth fixing");
        TweakList.Items.Clear();

        // --- score hero (filled async) ---
        var hero = new Grid();
        hero.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        hero.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var ringWrap = new Grid { Width = 92, Height = 92, Margin = new Thickness(0, 0, 20, 0), VerticalAlignment = VerticalAlignment.Center };
        ringWrap.Children.Add(new System.Windows.Shapes.Ellipse { Width = 92, Height = 92, Stroke = new SolidColorBrush(Color.FromArgb(30, 255, 255, 255)), StrokeThickness = 8 });
        var arc = new System.Windows.Shapes.Ellipse { Width = 92, Height = 92, Stroke = new SolidColorBrush(C(0x4C, 0xC3, 0x8A)), StrokeThickness = 8, StrokeDashCap = PenLineCap.Round };
        ringWrap.Children.Add(arc);
        var scoreTxt = new TextBlock { Text = "…", FontSize = 26, FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        ringWrap.Children.Add(scoreTxt);
        Grid.SetColumn(ringWrap, 0); hero.Children.Add(ringWrap);
        var heroText = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        var heroTitle = new TextBlock { Text = Loc.S("Analyzing your system…"), FontSize = 18, FontWeight = FontWeights.Bold };
        var heroSub = new TextBlock { Text = Loc.S("Reading specs, services, startup and protection — no freeze this time 😌"), Opacity = 0.62, FontSize = 12.5, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 5, 0, 0) };
        heroText.Children.Add(heroTitle); heroText.Children.Add(heroSub);
        Grid.SetColumn(heroText, 1); hero.Children.Add(heroText);
        TweakList.Items.Add(Card(hero));

        // --- live gauges row ---
        var row = new Grid { Margin = new Thickness(0, 2, 0, 2) };
        for (int i = 0; i < 3; i++) row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var cpuCard = LiveGauge("CPU", C(0x8B, 0x7C, 0xF0), out var cpuTxt, out var cpuBar, out var cpuSpark); cpuCard.Margin = new Thickness(0, 0, 10, 0);
        var ramCard = LiveGauge("MEMORY", C(0x35, 0xB9, 0xAD), out var ramTxt, out var ramBar, out var ramSpark); ramCard.Margin = new Thickness(0, 0, 10, 0);
        var diskCard = GaugeCard("SYSTEM DISK", out var diskBar, out var diskTxt);
        int diskPct = (int)System.Math.Max(0, Engine.DiskUsedPercent());
        diskBar.Value = diskPct; diskTxt.Text = diskPct + "%"; diskBar.Foreground = UsageGrad(diskPct);
        Grid.SetColumn(cpuCard, 0); Grid.SetColumn(ramCard, 1); Grid.SetColumn(diskCard, 2);
        row.Children.Add(cpuCard); row.Children.Add(ramCard); row.Children.Add(diskCard);
        TweakList.Items.Add(row);
        _liveHook = () =>
        {
            cpuBar.Value = _cpuPct; cpuTxt.Text = _cpuPct + "%"; cpuBar.Foreground = UsageGrad(_cpuPct); UpdateSpark(cpuSpark, _cpuHist);
            ramBar.Value = _ramPct; ramTxt.Text = _ramPct + "%"; ramBar.Foreground = UsageGrad(_ramPct); UpdateSpark(ramSpark, _ramHist);
        };
        _liveHook();

        // --- specs (async) ---
        var specs = new StackPanel();
        specs.Children.Add(new TextBlock { Text = Loc.S("Your system"), FontSize = 15, FontWeight = FontWeights.SemiBold });
        var specTxt = new TextBlock { Text = Loc.S("Reading…"), Opacity = 0.72, Margin = new Thickness(0, 8, 0, 0), FontSize = 12.5, FontFamily = new FontFamily("Cascadia Mono, Consolas"), LineHeight = 20, TextWrapping = TextWrapping.Wrap };
        specs.Children.Add(specTxt);
        TweakList.Items.Add(Card(specs));

        // --- checks host (async) ---
        var checksHost = new StackPanel { Margin = new Thickness(0, 4, 0, 0) };
        checksHost.Children.Add(new TextBlock { Text = Loc.S("Checks"), FontSize = 15, FontWeight = FontWeights.SemiBold, Margin = new Thickness(2, 2, 0, 8) });
        var checksLoading = new TextBlock { Text = Loc.S("Running checks…"), Opacity = 0.55, Margin = new Thickness(2, 0, 0, 0), FontSize = 12.5 };
        checksHost.Children.Add(checksLoading);
        TweakList.Items.Add(checksHost);

        // --- report export ---
        var rep = Section("Share a system report", "Export a clean HTML page with your specs, active power plan and every applied tweak — great for forums, friends or a before/after record. Nothing personal leaves your PC unless you share the file.");
        var repBtn = Btn("Export system report…", ExportSystemReport); repBtn.Appearance = Wpf.Ui.Controls.ControlAppearance.Primary;
        rep.Children.Add(repBtn);
        TweakList.Items.Add(Card(rep));

        // --- compute everything off the UI thread ---
        System.Threading.Tasks.Task.Run(() =>
        {
            string specInfo = ""; var facts = new Dictionary<string, string>(); int startupN = 0;
            try { specInfo = Engine.SpecInfo(); } catch { }
            try { facts = Engine.HealthFacts(); } catch { }
            try { startupN = Engine.StartupItems().Count(i => i.Enabled); } catch { }

            bool wuBad = _cat.Tweaks.Any(t => (t.Id == "fix-wu-service" || t.Id == "fix-wu-policy") && Engine.IsIssue(t));
            int issues = _cat.Tweaks.Count(Engine.IsIssue);
            int applied = _cat.Tweaks.Count(t => Engine.State(t) == "applied");
            bool hdd = facts.TryGetValue("media", out var md) && md.Equals("HDD", StringComparison.OrdinalIgnoreCase);
            bool reboot = facts.TryGetValue("reboot", out var rb) && rb.Equals("True", StringComparison.OrdinalIgnoreCase);
            bool rtpOff = facts.TryGetValue("rtp", out var rtp) && rtp.Equals("False", StringComparison.OrdinalIgnoreCase);
            int defAge = facts.TryGetValue("defage", out var da) && int.TryParse(da, out var dai) ? dai : -1;
            string uptime = facts.TryGetValue("uptime", out var up) ? up : "?";

            var checks = new List<HealthCheck>
            {
                new("Windows Update", wuBad, wuBad ? "A service or policy is blocking updates — see Fixes." : "Update services look healthy.", wuBad ? 20 : 0),
                new("Antivirus protection", rtpOff, rtpOff ? "Real-time protection is OFF. Turn Defender back on unless another AV runs it." : (defAge > 3 ? $"Real-time on, but definitions are {defAge} days old — update them in Security." : "Real-time protection on and up to date."), rtpOff ? 18 : (defAge > 3 ? 8 : 0)),
                new("Pending reboot", reboot, reboot ? "A restart is pending — some changes won't fully apply until you reboot." : "No restart pending.", reboot ? 8 : 0),
                new("Startup apps", startupN > 8, $"{startupN} app(s) launch at boot{(startupN > 8 ? " — trim them in Startup." : ".")}", startupN > 12 ? 15 : startupN > 8 ? 10 : 0),
                new("Recommended tweaks", issues > 0, issues > 0 ? $"{issues} recommended tweak(s) aren't applied yet." : $"{applied} tweak(s) applied, nothing flagged.", issues > 0 ? 10 : 0),
                new("Memory pressure", _ramPct >= 85, _ramPct >= 85 ? $"RAM at {_ramPct}% — hit ⚡ Boost to free some." : $"RAM at {_ramPct}%, comfortable.", _ramPct >= 85 ? 10 : 0),
                new("System drive", hdd, hdd ? "On an HDD — keep SysMain on. An SSD is the single biggest speed-up." : "SSD / fast storage detected.", hdd ? 10 : 0),
            };
            int score = System.Math.Clamp(100 - checks.Sum(c => c.Penalty), 0, 100);
            Color sc = score >= 80 ? C(0x4C, 0xC3, 0x8A) : score >= 55 ? C(0xE5, 0xAA, 0x3D) : C(0xEF, 0x6A, 0x60);
            string verdict = score >= 90 ? "Excellent shape" : score >= 80 ? "Looking healthy" : score >= 55 ? "A few things to tidy" : "Needs attention";

            Dispatcher.Invoke(() =>
            {
                specTxt.Text = (string.IsNullOrWhiteSpace(specInfo) ? "(could not read specs)" : specInfo) + $"\nUptime: {uptime}";
                scoreTxt.Text = score.ToString();
                scoreTxt.Foreground = new SolidColorBrush(sc);
                arc.Stroke = new SolidColorBrush(sc);
                // dash to represent score as an arc (circumference ~ π*92 ≈ 289)
                double circ = System.Math.PI * 92;
                arc.StrokeDashArray = new DoubleCollection { circ / 8 * (score / 100.0), 999 };
                arc.RenderTransform = new RotateTransform(-90, 46, 46);
                heroTitle.Text = verdict;
                int bad = checks.Count(c => c.Bad);
                heroSub.Text = bad == 0 ? Loc.S("All checks passed — nice and clean. ✨") : $"{bad} " + Loc.S("of") + $" {checks.Count} " + Loc.S("checks want a look. Score") + $": {score}/100";
                checksHost.Children.Remove(checksLoading);
                foreach (var c in checks.OrderByDescending(x => x.Bad).ThenByDescending(x => x.Penalty))
                    checksHost.Children.Add(Row(PillBox(c.Bad ? "Attention" : "OK", c.Bad ? C(0xE5, 0xAA, 0x3D) : C(0x4C, 0xC3, 0x8A)), Loc.S(c.Title), Loc.S(c.Detail)));
            });
        });
    }

    private void ExportSystemReport()
    {
        var dlg = new Microsoft.Win32.SaveFileDialog { FileName = $"voidtweaks-report-{System.DateTime.Now:yyyy-MM-dd}.html", Filter = "HTML report (*.html)|*.html", DefaultExt = ".html" };
        if (dlg.ShowDialog(this) != true) return;
        var path = dlg.FileName;
        var tweaks = _cat.Tweaks.Select(t => (Loc.T("tw." + t.Id, t.Name), Engine.State(t), t.Category)).ToList();
        var favs = Engine.GetFavorites().ToList();
        Log("=== export system report ===");
        System.Threading.Tasks.Task.Run(() =>
        {
            var r = Engine.SystemReportHtml(path, tweaks, favs);
            Dispatcher.Invoke(() => { Log(r); ShowToast(Loc.S("Report saved") + " ✓"); OpenUrl(path); });
        });
    }

    private static Border Row(UIElement pill, string title, string detail)
    {
        var sp = new StackPanel();
        var r = new StackPanel { Orientation = Orientation.Horizontal };
        if (pill is FrameworkElement fe) fe.Margin = new Thickness(0, 0, 10, 0);
        r.Children.Add(pill);
        r.Children.Add(new TextBlock { Text = title, FontSize = 15, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center });
        sp.Children.Add(r);
        sp.Children.Add(new TextBlock { Text = detail, Opacity = 0.65, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 7, 0, 0), FontSize = 12.5 });
        return sp.Children.Count == 0 ? new Border() : WrapCard(sp);
    }
    private static Border WrapCard(UIElement e) => Card(e);

    // ---------------- settings ----------------
    private static Color _accentStatic = Color.FromRgb(0x8B, 0x7C, 0xF0);
    private static StackPanel Section(string title, string desc)
    {
        var sp = new StackPanel();
        var head = new StackPanel { Orientation = Orientation.Horizontal };
        head.Children.Add(new Border { Width = 3, Height = 15, CornerRadius = new CornerRadius(2), Background = new SolidColorBrush(_accentStatic), Margin = new Thickness(0, 0, 9, 0), VerticalAlignment = VerticalAlignment.Center });
        head.Children.Add(new TextBlock { Text = Loc.S(title), FontSize = 15, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center });
        sp.Children.Add(head);
        if (!string.IsNullOrWhiteSpace(desc))
            sp.Children.Add(new TextBlock { Text = Loc.S(desc), Opacity = 0.6, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(12, 6, 0, 10), FontSize = 12.5 });
        return sp;
    }
    private static Wpf.Ui.Controls.Button Btn(string text, System.Action onClick)
    {
        var b = new Wpf.Ui.Controls.Button { Content = Loc.S(text) };
        b.Click += (_, _) => onClick();
        return b;
    }

    private void ShowSettings()
    {
        _inSettings = true;
        HeaderTitle.Text = Loc.S("Settings");
        HeaderSub.Text = Loc.S("Appearance — make it yours");
        TweakList.Items.Clear();

        // Settings search: each section card is collected with its keywords, and the box below filters them live.
        var secList = new List<(FrameworkElement card, string kw)>();
        var box = new StackPanel();
        void AddSec(string kw, FrameworkElement card) { box.Children.Add(card); secList.Add((card, kw.ToLowerInvariant())); }
        var searchBox = new Wpf.Ui.Controls.TextBox { PlaceholderText = Loc.S("Search settings…"), Margin = new Thickness(0, 0, 0, 10) };
        searchBox.TextChanged += (_, _) =>
        {
            var q = (searchBox.Text ?? "").Trim().ToLowerInvariant();
            foreach (var (card, kw) in secList) card.Visibility = (q.Length == 0 || kw.Contains(q)) ? Visibility.Visible : Visibility.Collapsed;
        };
        TweakList.Items.Add(searchBox);
        TweakList.Items.Add(box);

        var lang = Section(Loc.T("set.language", "Language"), Loc.T("set.languageDesc", "Choose the app language."));
        var lrow = new WrapPanel();
        foreach (var code in Loc.Available)
        {
            bool on = Loc.Lang == code;
            var lb = new Wpf.Ui.Controls.Button { Content = Loc.Names[code], Appearance = on ? Wpf.Ui.Controls.ControlAppearance.Primary : Wpf.Ui.Controls.ControlAppearance.Secondary, Margin = new Thickness(0, 0, 8, 8) };
            var c = code; lb.Click += (_, _) => SetLanguage(c);
            lrow.Children.Add(lb);
        }
        lang.Children.Add(lrow);
        AddSec("language app language idioma", Card(lang));

        var t = Section("Theme", "Dark or light base.");
        var trow = new StackPanel { Orientation = Orientation.Horizontal };
        var dark = Btn("Dark", () => ApplyThemeMode("dark")); dark.Width = 100; dark.Margin = new Thickness(0, 0, 8, 0);
        var light = Btn("Light", () => ApplyThemeMode("light")); light.Width = 100; light.Margin = new Thickness(0, 0, 8, 0);
        var soft = Btn("Soft dark", () => ApplyThemeMode("soft")); soft.Width = 100;
        trow.Children.Add(dark); trow.Children.Add(light); trow.Children.Add(soft); t.Children.Add(trow);
        AddSec("theme dark light soft base", Card(t));

        var a = Section("Accent colour", "Pick the highlight colour used across the app.");
        var arow = new StackPanel { Orientation = Orientation.Horizontal };
        foreach (var hex in new[] { "#8B7CF0", "#5B9BFF", "#35B9AD", "#4CC38A", "#E5AA3D", "#EF6A60", "#FF8FB1" })
        {
            var col = (Color)ColorConverter.ConvertFromString(hex);
            bool selected = col.R == _accent.R && col.G == _accent.G && col.B == _accent.B;
            var sw = new Border { Width = 30, Height = 30, CornerRadius = new CornerRadius(15), Background = new SolidColorBrush(col), Margin = new Thickness(0, 0, 8, 0), Cursor = System.Windows.Input.Cursors.Hand, BorderBrush = new SolidColorBrush(selected ? Color.FromArgb(235, 255, 255, 255) : Color.FromArgb(60, 255, 255, 255)), BorderThickness = new Thickness(selected ? 2.5 : 1) };
            var hx = hex;
            sw.MouseLeftButtonUp += (_, _) => { _accent = col; Engine.SetAccent(hx); ApplyAccent(); Select(_sel); };
            arow.Children.Add(sw);
        }
        a.Children.Add(arow);
        AddSec("accent colour color highlight", Card(a));

        var d = Section("Density", "Comfortable has roomier cards; Compact fits more on screen.");
        var drow = new StackPanel { Orientation = Orientation.Horizontal };
        var comfy = Btn("Comfortable", () => { _compact = false; Render(); }); comfy.Width = 110; comfy.Margin = new Thickness(0, 0, 8, 0);
        var compact = Btn("Compact", () => { _compact = true; Render(); }); compact.Width = 110;
        drow.Children.Add(comfy); drow.Children.Add(compact); d.Children.Add(drow);
        AddSec("density comfortable compact spacing", Card(d));

        var b = Section("UI style", "Pick the app's look. NullZone is the default; Legacy keeps the classic UI. Event Horizon, Nebula, Midnight Terminal, Synthwave and Fluent each bring their own animated background.");
        var srow = new WrapPanel();
        foreach (var sd in Styles)
        {
            bool on = sd.Key == _style;
            bool soon = sd.Kind == "soon";
            var sb = new Wpf.Ui.Controls.Button { Content = Loc.S(sd.Name) + (soon ? "  (soon)" : ""), Appearance = on ? Wpf.Ui.Controls.ControlAppearance.Primary : Wpf.Ui.Controls.ControlAppearance.Secondary, Margin = new Thickness(0, 0, 8, 8) };
            if (soon) { sb.Opacity = 0.55; sb.ToolTip = Loc.S("Coming soon"); }
            var k = sd.Key; sb.Click += (_, _) => { ApplyStyle(k); ShowSettings(); };
            srow.Children.Add(sb);
        }
        b.Children.Add(srow);
        AddSec("ui style look nullzone legacy background theme appearance", Card(b));

        var m = Section("Scheduled maintenance", "Create a weekly task (Sundays, noon) that flushes DNS and clears temp files.");
        var mb = Btn("Create weekly task", () => { Log("=== schedule maintenance ==="); Log(Engine.ScheduleMaintenance()); }); mb.Appearance = Wpf.Ui.Controls.ControlAppearance.Primary;
        m.Children.Add(mb);
        AddSec("scheduled maintenance weekly task dns temp cleanup", Card(m));

        var ru = Section("Keep tweaks after Windows Update", "Windows updates often quietly reset tweaks. Turn this on and VoidTweaks re-applies your currently-applied tweaks automatically after each update (via a scheduled task).");
        var ruts = new Wpf.Ui.Controls.ToggleSwitch { IsChecked = Engine.ReapplyEnabled(), Content = Loc.S("Re-apply my tweaks after every Windows Update") };
        ruts.Checked += (_, _) =>
        {
            var ids = _cat.Tweaks.Where(t => Engine.State(t) == "applied").Select(t => t.Id).ToList();
            if (ids.Count == 0) { Log("Re-apply: no tweaks are applied yet — apply some first, then toggle this on."); ruts.IsChecked = false; return; }
            Log("=== enable re-apply after update ===");
            Log(Engine.EnableReapply(ids));
            Log($"Re-apply armed for {ids.Count} tweak(s).");
        };
        ruts.Unchecked += (_, _) => { Log("=== disable re-apply after update ==="); Log(Engine.DisableReapply()); };
        ru.Children.Add(ruts);
        AddSec("re-apply reapply after windows update keep tweaks scheduled persist survive", Card(ru));

        var ar = Section("Auto restore point", "Make a Windows restore point before your first bulk change each day — a safety net to roll back to. At most one per day, never one per click.");
        var arts = new Wpf.Ui.Controls.ToggleSwitch { IsChecked = Engine.GetAutoRestore(), Content = Loc.S("Create a restore point before bulk changes (once a day)") };
        arts.Checked += (_, _) => { Engine.SetAutoRestore(true); Engine.MarkAutoRestoreAsked(); try { RestoreCheck.IsChecked = true; } catch { } };
        arts.Unchecked += (_, _) => { Engine.SetAutoRestore(false); Engine.MarkAutoRestoreAsked(); try { RestoreCheck.IsChecked = false; } catch { } };
        ar.Children.Add(arts);
        AddSec("auto restore point safety net backup bulk", Card(ar));

        var dc = Section("Discord Rich Presence", "Show “Playing VoidTweaks” on your Discord profile. Make a free app at discord.com/developers → New Application, copy its Application ID here, then Enable. (For the logo, upload an art asset named 'voidtweaks' in that app.)");
        var dtb = new Wpf.Ui.Controls.TextBox { PlaceholderText = Loc.S("Discord Application (Client) ID"), Text = Engine.GetDiscordId(), Margin = new Thickness(0, 0, 0, 10) };
        var dcrow = new StackPanel { Orientation = Orientation.Horizontal };
        var den = Btn("Enable", () => { var id = (dtb.Text ?? "").Trim(); if (id.Length < 10 || !id.All(char.IsDigit)) { Log("Enter a valid numeric Discord Application ID first."); return; } Engine.SetDiscordId(id); Log("Discord: connecting…"); System.Threading.Tasks.Task.Run(() => StartRpc(id)); }); den.Appearance = Wpf.Ui.Controls.ControlAppearance.Primary; den.Margin = new Thickness(0, 0, 8, 0);
        var ddis = Btn("Disable", () => { Engine.SetDiscordId(""); StopRpc(); Log("Discord Rich Presence: off."); });
        dcrow.Children.Add(den); dcrow.Children.Add(ddis);
        dc.Children.Add(dtb); dc.Children.Add(dcrow);
        AddSec("discord rich presence status profile", Card(dc));

        var hp = Section("Help & bug reports", "Hit a problem? Grab the crash log and open an issue on GitHub so I can fix it fast.");
        var hrow = new WrapPanel();
        var cpl = Btn("Copy crash log", CopyCrashLog); cpl.Margin = new Thickness(0, 0, 8, 0);
        var rbg = Btn("Report a bug on GitHub", () => OpenUrl(BugReportUrl())); rbg.Appearance = Wpf.Ui.Controls.ControlAppearance.Primary;
        hrow.Children.Add(cpl); hrow.Children.Add(rbg);
        hp.Children.Add(hrow);
        AddSec("help bug report crash log github issue problem support", Card(hp));

        var ab = Section("About", $"VoidTweaks — compiled C# / WPF-UI app. {_cat.Tweaks.Count} tweaks across {_cat.Categories.Count} categories. No telemetry, no paywall.");
        AddSec("about version tweaks categories", Card(ab));
    }

    // Prefilled GitHub new-issue URL (version + OS so reports arrive with context).
    private static string BugReportUrl()
    {
        var body = $"**VoidTweaks version:** v{Version}\n**Windows:** {System.Environment.OSVersion.Version}\n\n**What happened:**\n\n\n**Steps to reproduce:**\n\n\n_Tip: paste your crash log here (Settings → Copy crash log)._";
        return "https://github.com/VoidUserFR/VoidTweaks-Windows/issues/new"
             + "?title=" + System.Uri.EscapeDataString($"[Bug] v{Version}: ")
             + "&body=" + System.Uri.EscapeDataString(body);
    }

    // ---------------- apps (winget) ----------------
    private void ShowApps()
    {
        HeaderTitle.Text = Loc.S("Install apps");
        HeaderSub.Text = Loc.S("Popular apps via winget, grouped by type — one click each. (The window pauses while an install runs.)");
        TweakList.Items.Clear();
        var top = Section("Update everything", "Upgrade all installed apps via winget.");
        var ua = Btn("Update all", () => { Log("=== winget upgrade --all ==="); Log(Engine.UpdateAllApps()); }); ua.Appearance = Wpf.Ui.Controls.ControlAppearance.Primary;
        top.Children.Add(ua);
        TweakList.Items.Add(Card(top));

        var seg = new WrapPanel { Margin = new Thickness(2, 2, 0, 12) };
        foreach (var cat in AppCats)
        {
            bool on = cat == _appCat;
            var b = new Wpf.Ui.Controls.Button { Content = cat, Appearance = on ? Wpf.Ui.Controls.ControlAppearance.Primary : Wpf.Ui.Controls.ControlAppearance.Secondary, Margin = new Thickness(0, 0, 8, 6) };
            var c = cat; b.Click += (_, _) => { _appCat = c; ShowApps(); };
            seg.Children.Add(b);
        }
        TweakList.Items.Add(seg);

        foreach (var app in Engine.Apps.Where(a => a.Cat == _appCat))
        {
            var a = app;
            var grid = TwoCol();
            var left = new StackPanel();
            left.Children.Add(new TextBlock { Text = a.Name, FontSize = 15, FontWeight = FontWeights.SemiBold });
            left.Children.Add(new TextBlock { Text = a.Id, Opacity = 0.4, FontSize = 10.5, Margin = new Thickness(0, 6, 0, 0), FontFamily = new FontFamily("Cascadia Mono, Consolas") });
            Grid.SetColumn(left, 0); grid.Children.Add(left);
            var btn = new Wpf.Ui.Controls.Button { Content = Loc.S("Install"), Appearance = Wpf.Ui.Controls.ControlAppearance.Success, Width = 92, VerticalAlignment = VerticalAlignment.Center };
            btn.Click += (_, _) => { btn.Content = Loc.S("Installing…"); btn.IsEnabled = false; Log($"=== install {a.Name} ==="); Log(Engine.InstallApp(a.Id)); btn.Content = Loc.S("Install"); btn.IsEnabled = true; };
            Grid.SetColumn(btn, 1); grid.Children.Add(btn);
            TweakList.Items.Add(Card(grid));
        }
    }

    // ---------------- overclocking ----------------
    private void ShowOverclock()
    {
        HeaderTitle.Text = Loc.S("Overclock");
        HeaderSub.Text = Loc.S("Benchmark your PC and get safe, spec‑aware tuning advice");
        TweakList.Items.Clear();

        var warn = new Border
        {
            Background = new SolidColorBrush(Color.FromArgb(40, 0xEF, 0x6A, 0x60)),
            BorderBrush = new SolidColorBrush(Color.FromArgb(120, 0xEF, 0x6A, 0x60)),
            BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(12), Padding = new Thickness(16), Margin = new Thickness(0, 0, 0, 12),
            Child = new TextBlock { Text = Loc.S("⚠  VoidTweaks never changes clocks or voltages for you. Overclocking is done in BIOS/UEFI and GPU tools, at your own risk — this tab only benchmarks and recommends safe starting points."), Foreground = new SolidColorBrush(C(0xF2, 0xB0, 0xAA)), TextWrapping = TextWrapping.Wrap, FontSize = 12.5 }
        };
        TweakList.Items.Add(warn);

        var sp = Section("Your hardware", "Detected specs — the advice below adapts to these.");
        var specTxt = new TextBlock { Text = Loc.S("Reading…"), Opacity = 0.78, FontSize = 12.5, TextWrapping = TextWrapping.Wrap, FontFamily = new FontFamily("Cascadia Mono, Consolas") };
        sp.Children.Add(specTxt);
        TweakList.Items.Add(Card(sp));

        // live GPU monitor (NVIDIA)
        var gl = Section("Live GPU  (NVIDIA)", "Real-time temperature, usage, clocks and power — handy while you tune in Afterburner.");
        var glTxt = new TextBlock { Text = Loc.S("Reading…"), Opacity = 0.88, FontSize = 13.5, TextWrapping = TextWrapping.Wrap, FontFamily = new FontFamily("Cascadia Mono, Consolas"), LineHeight = 22 };
        gl.Children.Add(glTxt);
        TweakList.Items.Add(Card(gl));
        System.Threading.Tasks.Task.Run(() =>
        {
            var first = Engine.GpuLive();
            Dispatcher.Invoke(() =>
            {
                if (string.IsNullOrWhiteSpace(first)) { glTxt.Text = Loc.S("No NVIDIA GPU detected (nvidia-smi not available)."); return; }
                glTxt.Text = FormatGpu(first);
                _liveHook = () =>
                {
                    if (_tick % 2 != 0) return;
                    System.Threading.Tasks.Task.Run(() => { var g = Engine.GpuLive(); if (!string.IsNullOrWhiteSpace(g)) Dispatcher.Invoke(() => glTxt.Text = FormatGpu(g)); });
                };
            });
        });

        var bench = Section("Benchmark", "Read‑only: times CPU math, a RAM copy and a disk write/read. Runs are saved so you can compare before and after tuning.");
        var benchTxt = new TextBlock { Text = Loc.S(""), Opacity = 0.82, FontSize = 12.5, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 11, 0, 0), FontFamily = new FontFamily("Cascadia Mono, Consolas") };
        var benchHist = new StackPanel { Margin = new Thickness(0, 10, 0, 0) };
        void RefreshBenchHist()
        {
            benchHist.Children.Clear();
            var rows = Engine.ReadBenchmarks(8);
            if (rows.Count == 0) return;
            benchHist.Children.Add(new TextBlock { Text = Loc.S("Past runs"), FontWeight = FontWeights.SemiBold, FontSize = 12.5, Margin = new Thickness(0, 2, 0, 6) });
            foreach (var r in rows) benchHist.Children.Add(new TextBlock { Text = r, Opacity = 0.6, FontSize = 11, FontFamily = new FontFamily("Cascadia Mono, Consolas"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) });
            var clr = Btn("Clear benchmark history", () => { Engine.ClearBenchmarks(); RefreshBenchHist(); });
            clr.Appearance = Wpf.Ui.Controls.ControlAppearance.Secondary; clr.Margin = new Thickness(0, 8, 0, 0);
            benchHist.Children.Add(clr);
        }
        var rb = Btn("Run benchmark", () =>
        {
            benchTxt.Text = Loc.S("Running…");
            System.Threading.Tasks.Task.Run(() => { var r = Engine.Benchmark(); Engine.RecordBenchmark(r); Dispatcher.Invoke(() => { benchTxt.Text = r; RefreshBenchHist(); }); });
        });
        rb.Appearance = Wpf.Ui.Controls.ControlAppearance.Primary;
        bench.Children.Add(rb); bench.Children.Add(benchTxt); bench.Children.Add(benchHist);
        TweakList.Items.Add(Card(bench));
        RefreshBenchHist();

        // spec-aware advice (filled once specs arrive)
        var adviceHost = new StackPanel();
        TweakList.Items.Add(adviceHost);
        System.Threading.Tasks.Task.Run(() =>
        {
            string specs; try { specs = Engine.SpecInfo(); } catch { specs = ""; }
            Dispatcher.Invoke(() =>
            {
                specTxt.Text = string.IsNullOrWhiteSpace(specs) ? "(could not read specs)" : specs;
                bool amd = specs.Contains("AMD", System.StringComparison.OrdinalIgnoreCase) || specs.Contains("Ryzen", System.StringComparison.OrdinalIgnoreCase);
                bool intel = specs.Contains("Intel", System.StringComparison.OrdinalIgnoreCase);
                var tips = new List<string>
                {
                    "1.  RAM — the biggest free win. Reboot into BIOS and enable " + (amd ? "EXPO / DOCP" : intel ? "XMP" : "XMP (Intel) / EXPO (AMD)") + " so your RAM runs at its rated speed shown above instead of a slow default (e.g. 2133/4800 MT/s).",
                    amd
                        ? "2.  CPU (AMD Ryzen): enable PBO (Precision Boost Overdrive) in BIOS for a small automatic boost. Curve Optimizer around −15 to −30 gives cooler, higher clocks with no manual voltage. No fixed all‑core OC needed on modern Ryzen."
                        : intel
                            ? "2.  CPU (Intel): stay near stock on 12th–14th gen. In BIOS enable 'Intel Default Settings' / a sane power limit (PL1=PL2) for stability; manual all‑core OC adds heat for little gaming gain."
                            : "2.  CPU: enable your board's auto‑boost (PBO on AMD, stock power limits on Intel). Avoid manual all‑core voltage OC unless you know the chip.",
                    "3.  GPU: use MSI Afterburner. Safe starting point — core +100 MHz, memory +500 MHz, raise the power limit, set a fan curve. Stress‑test with a game or Unigine Heaven; back off 25 MHz if you see artifacts or a crash.",
                    "4.  Temps: watch with HWiNFO. Keep CPU under ~90 °C and GPU under ~85 °C under load — if you're hotter, improve airflow before pushing clocks."
                };
                var adv = Section("Recommended tuning", "Do these in BIOS / GPU tools, not here. Ordered by effort vs reward.");
                foreach (var t in tips) adv.Children.Add(new TextBlock { Text = Loc.S(t), Opacity = 0.74, TextWrapping = TextWrapping.Wrap, FontSize = 12.5, Margin = new Thickness(0, 0, 0, 9) });
                var tools = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 2, 0, 0) };
                var ab = Btn("Install MSI Afterburner", () => InstallTool("Guru3D.Afterburner", "MSI Afterburner")); ab.Appearance = Wpf.Ui.Controls.ControlAppearance.Secondary; ab.Margin = new Thickness(0, 0, 8, 0);
                var hw = Btn("Install HWiNFO", () => InstallTool("REALiX.HWiNFO", "HWiNFO")); hw.Appearance = Wpf.Ui.Controls.ControlAppearance.Secondary;
                tools.Children.Add(ab); tools.Children.Add(hw);
                adv.Children.Add(tools);
                adviceHost.Children.Add(Card(adv));
            });
        });
    }

    // ---------------- BIOS / firmware ----------------
    private void ShowBios()
    {
        HeaderTitle.Text = Loc.S("BIOS & Firmware");
        HeaderSub.Text = Loc.S("Read your firmware, check key features, and get safe tuning steps — then jump straight into UEFI setup");
        TweakList.Items.Clear();

        var warn = new Border
        {
            Background = new SolidColorBrush(Color.FromArgb(40, 0xEF, 0x6A, 0x60)),
            BorderBrush = new SolidColorBrush(Color.FromArgb(120, 0xEF, 0x6A, 0x60)),
            BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(12), Padding = new Thickness(16), Margin = new Thickness(0, 0, 0, 12),
            Child = new TextBlock { Text = Loc.S("⚠  BIOS/UEFI settings live in firmware and change at your own risk — a wrong one can stop your PC booting. VoidTweaks only reads and guides; it never flips BIOS switches for you. Note the current values before you change anything."), Foreground = new SolidColorBrush(C(0xF2, 0xB0, 0xAA)), TextWrapping = TextWrapping.Wrap, FontSize = 12.5 }
        };
        TweakList.Items.Add(warn);

        var info = Section("Your firmware", "Detected BIOS / UEFI details.");
        var infoTxt = new TextBlock { Text = Loc.S("Reading…"), Opacity = 0.8, FontSize = 12.5, TextWrapping = TextWrapping.Wrap, FontFamily = new FontFamily("Cascadia Mono, Consolas"), LineHeight = 21 };
        info.Children.Add(infoTxt);
        TweakList.Items.Add(Card(info));

        var checksHost = new StackPanel { Margin = new Thickness(0, 2, 0, 0) };
        checksHost.Children.Add(new TextBlock { Text = Loc.S("Feature checks"), FontSize = 15, FontWeight = FontWeights.SemiBold, Margin = new Thickness(2, 2, 0, 8) });
        var checksLoading = new TextBlock { Text = Loc.S("Checking…"), Opacity = 0.55, Margin = new Thickness(2, 0, 0, 0), FontSize = 12.5 };
        checksHost.Children.Add(checksLoading);
        TweakList.Items.Add(checksHost);

        var reb = Section("Enter UEFI / BIOS setup", "Reboots straight into the firmware settings screen — no mashing Del/F2 at boot. Save your work first.");
        var rb = Btn("Reboot into UEFI setup", () =>
        {
            if (System.Windows.MessageBox.Show(this, Loc.S("This reboots your PC now into the UEFI/BIOS setup screen. Save everything first. Continue?"), Loc.S("VoidTweaks — Enter UEFI"), System.Windows.MessageBoxButton.YesNo, System.Windows.MessageBoxImage.Warning) == System.Windows.MessageBoxResult.Yes)
            { Log("Scheduling reboot into UEFI setup…"); System.Threading.Tasks.Task.Run(() => { var r = Engine.RebootToFirmware(); Dispatcher.Invoke(() => Log(r)); }); }
        });
        rb.Appearance = Wpf.Ui.Controls.ControlAppearance.Danger;
        if (!IsAdmin()) rb.ToolTip = Loc.S("Usually needs administrator");
        reb.Children.Add(rb);
        TweakList.Items.Add(Card(reb));

        var adviceHost = new StackPanel();
        TweakList.Items.Add(adviceHost);

        System.Threading.Tasks.Task.Run(() =>
        {
            var f = Engine.BiosFacts();
            string specs = ""; try { specs = Engine.SpecInfo(); } catch { }
            bool amd = specs.Contains("AMD", StringComparison.OrdinalIgnoreCase) || specs.Contains("Ryzen", StringComparison.OrdinalIgnoreCase);
            bool intel = specs.Contains("Intel", StringComparison.OrdinalIgnoreCase);
            Dispatcher.Invoke(() =>
            {
                string Get(string k, string dflt = "—") => f.TryGetValue(k, out var v) && !string.IsNullOrWhiteSpace(v) ? v : dflt;
                infoTxt.Text = $"BIOS   : {Get("vendor")}  {Get("version")}\n         dated {Get("date")}\nBoard  : {Get("board")}\nMode   : {(f.ContainsKey("uefi") ? "UEFI" : "Legacy / unknown")}\nRAM    : {Get("ramspeed", "?")} MT/s (current)";

                checksHost.Children.Remove(checksLoading);
                void Chk(string title, bool ok, string detail) => checksHost.Children.Add(Row(PillBox(ok ? "OK" : "Attention", ok ? C(0x4C, 0xC3, 0x8A) : C(0xE5, 0xAA, 0x3D)), Loc.S(title), Loc.S(detail)));
                bool sb = string.Equals(Get("secureboot"), "True", StringComparison.OrdinalIgnoreCase);
                Chk("Secure Boot", sb, sb ? "On — good for security and some anti-cheat." : "Off / unknown. Enable in BIOS (UEFI mode) if an anti-cheat needs it.");
                bool tpm = string.Equals(Get("tpm"), "True", StringComparison.OrdinalIgnoreCase);
                Chk("TPM", tpm, tpm ? "Present — Windows 11 requirement met." : "Not detected. Enable fTPM (AMD) / PTT (Intel) in BIOS.");
                bool vok = string.Equals(Get("virt"), "True", StringComparison.OrdinalIgnoreCase);
                Chk("Virtualization (VT)", vok, vok ? "Enabled — good for VMs, WSL, emulators." : "Off / unknown. Enable SVM (AMD) / VT-x (Intel) if you run VMs.");

                var adv = Section("Recommended BIOS tweaks", "Do these in UEFI setup (reboot above), not here. Note your current values first.");
                var tips = new List<string>
                {
                    "1.  RAM profile — the biggest free win. Enable " + (amd ? "EXPO / DOCP" : intel ? "XMP" : "XMP (Intel) / EXPO (AMD)") + " so your RAM runs at its rated speed instead of a slow default. It's currently reporting " + Get("ramspeed", "?") + " MT/s.",
                    "2.  Resizable BAR — turn on 'Re-Size BAR Support' + 'Above 4G Decoding' for a small GPU boost in many games (modern GPUs).",
                    "3.  Pure UEFI — set boot mode to UEFI and disable CSM for faster boot and Secure Boot support (Windows must already be UEFI/GPT).",
                    "4.  Security — enable " + (amd ? "fTPM" : intel ? "PTT" : "fTPM / PTT") + " and Secure Boot (Windows 11 and some anti-cheat need them).",
                    amd ? "5.  CPU (AMD) — enable PBO (Precision Boost Overdrive) for a small auto boost; Curve Optimizer −15 to −30 runs cooler and higher. No fixed all-core OC needed."
                        : intel ? "5.  CPU (Intel) — stay near stock on 12th–14th gen; set a sane power limit (PL1=PL2) or 'Intel Default Settings' for stability."
                        : "5.  CPU — enable your board's auto-boost (PBO on AMD, stock limits on Intel); avoid manual all-core voltage OC.",
                    "6.  Fast Boot — if the PC won't POST reliably after changes, disable Fast Boot so you can get back into setup easily.",
                };
                foreach (var t in tips) adv.Children.Add(new TextBlock { Text = Loc.S(t), Opacity = 0.74, TextWrapping = TextWrapping.Wrap, FontSize = 12.5, Margin = new Thickness(0, 0, 0, 9) });
                var tools = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 2, 0, 0) };
                var hw = Btn("Install HWiNFO (read sensors)", () => InstallTool("REALiX.HWiNFO", "HWiNFO")); hw.Appearance = Wpf.Ui.Controls.ControlAppearance.Secondary;
                tools.Children.Add(hw);
                adv.Children.Add(tools);
                adviceHost.Children.Add(Card(adv));

                // per-vendor cheat sheet (entry key + where XMP/EXPO and ReBAR live)
                string board = (Get("board", "") + " " + Get("vendor", "")).ToUpperInvariant();
                (string name, string key, string path) v =
                    board.Contains("ASUS") || board.Contains("ASUSTEK") ? ("ASUS / ROG", "Del (or F2) at boot", "Press F7 for Advanced Mode → 'Ai Tweaker' → 'Ai Overclock Tuner' = XMP I / EXPO. Re-Size BAR: 'Advanced → PCI Subsystem Settings → Re-Size BAR Support' + 'Above 4G Decoding'.")
                  : board.Contains("MSI") ? ("MSI", "Del at boot", "Open the 'OC' menu (F7 toggles Advanced) → 'Extreme Memory Profile (XMP)' / 'A-XMP' = Enabled. ReBAR: 'Settings → Advanced → PCI Subsystem → Above 4G + Re-Size BAR'.")
                  : board.Contains("GIGABYTE") || board.Contains("AORUS") ? ("Gigabyte / AORUS", "Del at boot", "'Tweaker' tab → 'Extreme Memory Profile (X.M.P.)' = Profile1. ReBAR: 'Settings → IO Ports → Above 4G Decoding' + 'Re-Size BAR Support'.")
                  : board.Contains("ASROCK") ? ("ASRock", "F2 (or Del) at boot", "'OC Tweaker' → 'Load XMP/EXPO Setting'. ReBAR: 'Advanced → PCIe/PCI Configuration → Above 4G Decoding' + 'Re-Size BAR'.")
                  : board.Contains("DELL") || board.Contains("ALIENWARE") ? ("Dell / Alienware", "F2 at boot", "OEM firmware is limited — XMP/ReBAR are often missing. Check 'Advanced' / 'Performance' if present; otherwise there's little to tune.")
                  : board.Contains("HP") || board.Contains("HEWLETT") ? ("HP", "F10 (or Esc) at boot", "OEM firmware hides most tuning. Update the BIOS from HP Support to unlock newer options; XMP is usually unavailable.")
                  : board.Contains("LENOVO") || board.Contains("THINK") ? ("Lenovo", "F1 (or F2) at boot", "OEM firmware — look under 'Advanced' / 'Configuration'. Many consumer models lock memory profiles.")
                  : board.Contains("ACER") || board.Contains("PREDATOR") ? ("Acer / Predator", "F2 at boot", "OEM firmware — options vary by model; look under 'Advanced'. Predator boards expose more (XMP under 'OC').")
                  : ("Your board", "Usually Del or F2 at boot", "Look for an 'OC' / 'Tweaker' / 'Ai Tweaker' / 'Extreme Tweaker' menu for XMP/EXPO, and 'Above 4G Decoding' + 'Re-Size BAR' for ReBAR.");
                var vcard = Section("Your board — " + v.name, "Entry key: " + v.key);
                vcard.Children.Add(new TextBlock { Text = Loc.S(v.path), Opacity = 0.78, TextWrapping = TextWrapping.Wrap, FontSize = 12.5 });
                adviceHost.Children.Add(Card(vcard));
            });
        });
    }

    // ---------------- BIOS tweaks (low-level, gated behind a 15s unskippable warning) ----------------
    private void ShowBiosTweaks()
    {
        HeaderTitle.Text = Loc.S("BIOS tweaks");
        HeaderSub.Text = Loc.S("Low-level, boot-affecting tweaks — advanced users only");
        TweakList.Items.Clear();

        if (!_biosUnlocked)
        {
            var sp = new StackPanel();
            sp.Children.Add(new TextBlock { Text = "⚠", FontSize = 42, HorizontalAlignment = HorizontalAlignment.Center, Foreground = new SolidColorBrush(C(0xEF, 0x6A, 0x60)), Margin = new Thickness(0, 6, 0, 10) });
            sp.Children.Add(new TextBlock { Text = Loc.S("Warning: only change things in this section if you KNOW what you're doing."), FontSize = 18, FontWeight = FontWeights.Bold, TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center, Margin = new Thickness(0, 0, 0, 10) });
            sp.Children.Add(new TextBlock { Text = Loc.S("These are low-level boot, timer and CPU settings. A wrong one can cause stutter, instability, overheating, or stop Windows from booting. Everything here needs a restart and administrator. Note your defaults first."), Opacity = 0.75, TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center, FontSize = 13, Margin = new Thickness(18, 0, 18, 18) });
            var cont = new Wpf.Ui.Controls.Button { Appearance = Wpf.Ui.Controls.ControlAppearance.Danger, HorizontalAlignment = HorizontalAlignment.Center, Height = 42, Width = 300, IsEnabled = false };
            sp.Children.Add(cont);
            var card = new Border { Background = new SolidColorBrush(Color.FromArgb(46, 0xEF, 0x6A, 0x60)), BorderBrush = new SolidColorBrush(Color.FromArgb(130, 0xEF, 0x6A, 0x60)), BorderThickness = new Thickness(1.5), CornerRadius = new CornerRadius(16), Padding = new Thickness(24), Margin = new Thickness(0, 14, 0, 0), Child = sp };
            TweakList.Items.Add(card);

            int left = 15;
            cont.Content = Loc.S("I understand — continue") + $"  ({left}s)";
            try { _biosTimer?.Stop(); } catch { }
            _biosTimer = new DispatcherTimer { Interval = System.TimeSpan.FromSeconds(1) };
            _biosTimer.Tick += (_, _) =>
            {
                left--;
                if (left <= 0) { try { _biosTimer!.Stop(); } catch { } cont.IsEnabled = true; cont.Content = Loc.S("I understand — continue"); }
                else cont.Content = Loc.S("I understand — continue") + $"  ({left}s)";
            };
            _biosTimer.Start();
            cont.Click += (_, _) => { if (!cont.IsEnabled) return; _biosUnlocked = true; try { _biosTimer?.Stop(); } catch { } ShowBiosTweaks(); };
            return;
        }

        var banner = new Border { Background = new SolidColorBrush(Color.FromArgb(40, 0xEF, 0x6A, 0x60)), BorderBrush = new SolidColorBrush(Color.FromArgb(120, 0xEF, 0x6A, 0x60)), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(12), Padding = new Thickness(16), Margin = new Thickness(0, 0, 0, 12), Child = new TextBlock { Text = Loc.S("⚠  Advanced. Each tweak needs a reboot + administrator and can affect stability. Make a restore point (Restore tab) before you start."), Foreground = new SolidColorBrush(C(0xF2, 0xB0, 0xAA)), TextWrapping = TextWrapping.Wrap, FontSize = 12.5 } };
        TweakList.Items.Add(banner);

        void TweakCard(string title, string desc, string[] apply, string[] revert)
        {
            var s = Section(title, desc);
            var row = new WrapPanel();
            var a = new Wpf.Ui.Controls.Button { Content = Loc.S("Apply"), Appearance = Wpf.Ui.Controls.ControlAppearance.Primary, Margin = new Thickness(0, 0, 8, 0), Width = 100 };
            var r = new Wpf.Ui.Controls.Button { Content = Loc.S("Revert"), Appearance = Wpf.Ui.Controls.ControlAppearance.Secondary, Width = 100 };
            if (!IsAdmin()) { a.IsEnabled = r.IsEnabled = false; a.ToolTip = r.ToolTip = Loc.S("Needs administrator"); }
            a.Click += (_, _) => RunRaw(apply, "BIOS tweak: " + title);
            r.Click += (_, _) => RunRaw(revert, "Revert: " + title);
            row.Children.Add(a); row.Children.Add(r);
            s.Children.Add(row);
            TweakList.Items.Add(Card(s));
        }

        TweakCard("Disable HPET", "Stops using the High Precision Event Timer as the platform clock. Can lower latency on some rigs, add stutter on others — test both.",
            new[] { "bcdedit /set useplatformclock false" }, new[] { "bcdedit /deletevalue useplatformclock" });
        TweakCard("Disable dynamic tick", "Runs the timer at a fixed rate instead of coalescing ticks. Can smooth frametimes; uses a little more power.",
            new[] { "bcdedit /set disabledynamictick yes" }, new[] { "bcdedit /set disabledynamictick no" });
        TweakCard("TSC sync policy = Enhanced", "Forces the enhanced TSC synchronization policy across cores. A niche latency tweak.",
            new[] { "bcdedit /set tscsyncpolicy Enhanced" }, new[] { "bcdedit /deletevalue tscsyncpolicy" });
        TweakCard("Disable CPU security mitigations", "Turns OFF Spectre/Meltdown mitigations for a small CPU gain. BIG security tradeoff — only on an isolated / offline box.",
            new[] { "reg add \"HKLM\\SYSTEM\\CurrentControlSet\\Control\\Session Manager\\Memory Management\" /v FeatureSettingsOverride /t REG_DWORD /d 3 /f", "reg add \"HKLM\\SYSTEM\\CurrentControlSet\\Control\\Session Manager\\Memory Management\" /v FeatureSettingsOverrideMask /t REG_DWORD /d 3 /f" },
            new[] { "reg add \"HKLM\\SYSTEM\\CurrentControlSet\\Control\\Session Manager\\Memory Management\" /v FeatureSettingsOverride /t REG_DWORD /d 0 /f", "reg add \"HKLM\\SYSTEM\\CurrentControlSet\\Control\\Session Manager\\Memory Management\" /v FeatureSettingsOverrideMask /t REG_DWORD /d 3 /f" });
        TweakCard("Disable CPU idle (C‑states)", "Stops the CPU entering idle states — lowest latency, but hotter and more power. Desktops with good cooling only.",
            new[] { "powercfg /setacvalueindex scheme_current sub_processor IDLEDISABLE 1; powercfg /setactive scheme_current" }, new[] { "powercfg /setacvalueindex scheme_current sub_processor IDLEDISABLE 0; powercfg /setactive scheme_current" });

        var reb = Section("Apply changes", "Most of these need a restart to take effect.");
        var rbt = Btn("Reboot now", () => { if (System.Windows.MessageBox.Show(this, Loc.S("Reboot now to apply the BIOS tweaks? Save your work first."), Loc.S("VoidTweaks"), System.Windows.MessageBoxButton.YesNo, System.Windows.MessageBoxImage.Warning) == System.Windows.MessageBoxResult.Yes) RunRaw(new[] { "shutdown /r /t 5 /c \"VoidTweaks: applying BIOS tweaks\"" }, "Reboot"); });
        rbt.Appearance = Wpf.Ui.Controls.ControlAppearance.Secondary;
        reb.Children.Add(rbt);
        TweakList.Items.Add(Card(reb));
    }

    private void RunRaw(System.Collections.Generic.IEnumerable<string> cmds, string label)
    {
        if (_busy) { Log("Busy — wait for the current action to finish."); return; }
        var list = cmds.ToList();
        Log($"=== {label} ===");
        SetBusy(true);
        System.Threading.Tasks.Task.Run(() => { var r = Engine.RunCommands(list); Dispatcher.Invoke(() => { Log(r); SetBusy(false); ShowToast(Loc.S("Done") + " ✓"); }); });
    }

    private static string FormatGpu(string csv)
    {
        try
        {
            var p = csv.Split(',').Select(x => x.Trim()).ToArray();
            if (p.Length < 6) return csv;
            return $"🌡  Temp   {p[1]} °C          ⚙  Usage  {p[0]} %\n"
                 + $"🧮  Core   {p[2]} MHz        🎛  Mem    {p[3]} MHz\n"
                 + $"🔌  Power  {p[4]} W           🌀  Fan    {p[5]} %";
        }
        catch { return csv; }
    }

    private void InstallTool(string id, string name)
    {
        Log($"=== install {name} ===");
        System.Threading.Tasks.Task.Run(() => { var r = Engine.InstallApp(id); Dispatcher.Invoke(() => Log(r)); });
    }

    // ---------------- game profiles ----------------
    private record GameProfile(string Name, string Blurb, string[] Ids, (string label, int pips)[] Metrics);
    private static readonly GameProfile[] GameProfiles =
    {
        new("Competitive FPS", "Valorant · CS2 · Apex · Fortnite — lowest input lag & latency.",
            new[] { "game-mode-on", "game-dvr-off", "game-gpu-scheduling", "game-mouse-accel-off", "game-system-responsiveness", "game-games-task", "perf-power-throttling-off", "perf-high-power-plan", "net-nagle-off", "net-throttling-off", "adv-gpu-msi-mode", "visual-animations-off" },
            new (string, int)[] { ("Low input lag", 5), ("FPS", 4), ("Network", 4), ("Stability", 3) }),
        new("AAA / Open‑world", "Cyberpunk · GTA · Elden Ring — max GPU & CPU headroom.",
            new[] { "game-mode-on", "game-dvr-off", "game-gpu-scheduling", "game-system-responsiveness", "perf-ultimate-power", "perf-power-throttling-off", "visual-best-performance" },
            new (string, int)[] { ("Low input lag", 3), ("FPS", 5), ("Network", 2), ("Stability", 4) }),
        new("Online multiplayer", "Warzone · LoL · Dota · Rocket League — network‑tuned.",
            new[] { "game-mode-on", "game-dvr-off", "game-system-responsiveness", "perf-high-power-plan", "net-nagle-off", "net-throttling-off", "net-autotuning-off", "net-rsc-off", "net-ecn-off", "net-heuristics-off", "net-dns-cloudflare" },
            new (string, int)[] { ("Low input lag", 4), ("FPS", 3), ("Network", 5), ("Stability", 4) }),
        new("Streaming + gaming", "OBS while you play — stability over raw latency.",
            new[] { "game-mode-on", "game-gpu-scheduling", "perf-high-power-plan", "perf-power-throttling-off", "visual-transparency-off" },
            new (string, int)[] { ("Low input lag", 3), ("FPS", 3), ("Network", 3), ("Stability", 5) }),
        new("Low‑end / Old PC", "Strip the eye‑candy for more FPS on weak hardware.",
            new[] { "game-mode-on", "perf-power-throttling-off", "visual-best-performance", "visual-transparency-off", "visual-animations-off", "visual-menu-delay" },
            new (string, int)[] { ("Low input lag", 4), ("FPS", 5), ("Network", 2), ("Stability", 3) }),
    };

    private void ApplyProfile(GameProfile p, bool revert)
    {
        var set = _cat.Tweaks.Where(t => p.Ids.Contains(t.Id) && t.Reversible && t.Revert.Count > 0);
        RunMany(set, revert, (revert ? "revert profile: " : "apply profile: ") + p.Name);
    }

    private void ShowGameProfiles()
    {
        HeaderTitle.Text = Loc.S("Game profiles");
        HeaderSub.Text = Loc.S("One click applies a curated, reversible tweak set for a game type. Changes Windows settings only — not in‑game options.");
        TweakList.Items.Clear();
        foreach (var gp in GameProfiles)
        {
            var p = gp;
            int total = p.Ids.Count(id => _cat.Tweaks.Any(t => t.Id == id));
            int have = p.Ids.Count(id => _cat.Tweaks.FirstOrDefault(t => t.Id == id) is { } t && Engine.State(t) == "applied");
            bool full = total > 0 && have == total;
            var accent = full ? C(0x4C, 0xC3, 0x8A) : C(0xEF, 0x6A, 0x60);

            var sp = new StackPanel();
            // header: icon + title, status chip top-right
            var head = new Grid();
            head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var cc = C(0xEF, 0x6A, 0x60);
            var tile = new Border { Width = 42, Height = 42, CornerRadius = new CornerRadius(11), Background = new SolidColorBrush(Color.FromArgb(38, cc.R, cc.G, cc.B)), Margin = new Thickness(0, 0, 13, 0), VerticalAlignment = VerticalAlignment.Center, Child = IconFor("Gaming", 22) };
            Grid.SetColumn(tile, 0); head.Children.Add(tile);
            var titleStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            titleStack.Children.Add(new TextBlock { Text = Loc.S(p.Name), FontSize = 16, FontWeight = FontWeights.Bold });
            Grid.SetColumn(titleStack, 1); head.Children.Add(titleStack);
            var chip = StatusChip(full ? "Active" : (have > 0 ? $"{have}/{total}" : "Inactive"), full ? C(0x4C, 0xC3, 0x8A) : (have > 0 ? C(0xE5, 0xAA, 0x3D) : C(0x9A, 0x9A, 0xA6)));
            ((FrameworkElement)chip).VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(chip, 2); head.Children.Add(chip);
            sp.Children.Add(head);
            sp.Children.Add(new TextBlock { Text = Loc.S(p.Blurb), Opacity = 0.6, TextWrapping = TextWrapping.Wrap, FontSize = 12.5, Margin = new Thickness(0, 10, 0, 14) });
            foreach (var (label, pips) in p.Metrics) sp.Children.Add(PipRow(label, pips, C(0xEF, 0x6A, 0x60)));
            // button row
            var brow = new Grid { Margin = new Thickness(0, 16, 0, 0) };
            brow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            brow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var apply = new Wpf.Ui.Controls.Button { Content = Loc.S(full ? "Re‑apply" : "Apply →"), Appearance = Wpf.Ui.Controls.ControlAppearance.Primary, HorizontalAlignment = HorizontalAlignment.Stretch, Height = 38, Margin = new Thickness(0, 0, 8, 0) };
            if (!IsAdmin()) apply.ToolTip = Loc.S("Some tweaks need administrator");
            apply.Click += (_, _) => ApplyProfile(p, false);
            Grid.SetColumn(apply, 0); brow.Children.Add(apply);
            var rev = new Wpf.Ui.Controls.Button { Content = Loc.S("Revert"), Appearance = Wpf.Ui.Controls.ControlAppearance.Secondary, Width = 100, Height = 38 };
            rev.Click += (_, _) => ApplyProfile(p, true);
            Grid.SetColumn(rev, 1); brow.Children.Add(rev);
            sp.Children.Add(brow);

            TweakList.Items.Add(GlowCard(sp, accent));
        }
    }

    // ---------------- processes ----------------
    private void ShowProcesses()
    {
        var list = Engine.Processes();
        int useless = list.Count(p => p.Type == "useless");
        HeaderTitle.Text = Loc.S("Processes");
        HeaderSub.Text = $"{list.Count} shown · {useless} useless flagged · system ones are locked";
        TweakList.Items.Clear();
        foreach (var p in list) TweakList.Items.Add(BuildProcCard(p));
    }

    private Border BuildProcCard(Engine.ProcInfo p)
    {
        var grid = TwoCol();
        var left = new StackPanel();
        var row = new StackPanel { Orientation = Orientation.Horizontal };
        row.Children.Add(new TextBlock { Text = p.Name, FontSize = 15, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 10, 0) });
        if (p.Count > 1) row.Children.Add(Badge($"x{p.Count}", C(0x9A, 0x9A, 0xA6)));
        if (p.Type == "system") row.Children.Add(Badge("SYSTEM", C(0x9A, 0x9A, 0xA6)));
        if (p.Type == "useless") row.Children.Add(Badge("USELESS", C(0xEF, 0x6A, 0x60)));
        left.Children.Add(row);
        left.Children.Add(new TextBlock { Text = $"{p.Mem / 1048576.0:N0} MB memory", Opacity = 0.65, Margin = new Thickness(0, 7, 14, 0), FontSize = 12.5 });
        Grid.SetColumn(left, 0); grid.Children.Add(left);
        var right = new StackPanel { HorizontalAlignment = HorizontalAlignment.Right };
        (string ptxt, Color pc) = p.Type switch
        {
            "useless" => ("Safe to end", C(0xEF, 0x6A, 0x60)),
            "system" => ("Locked", C(0x9A, 0x9A, 0xA6)),
            _ => ("Running", C(0x5B, 0x9B, 0xFF))
        };
        right.Children.Add(PillBox(ptxt, pc));
        if (p.Type != "system")
        {
            var end = new Wpf.Ui.Controls.Button { Content = Loc.S("End task"), Appearance = p.Type == "useless" ? Wpf.Ui.Controls.ControlAppearance.Danger : Wpf.Ui.Controls.ControlAppearance.Secondary, Width = 92, Margin = new Thickness(0, 11, 0, 0), HorizontalAlignment = HorizontalAlignment.Right };
            var name = p.Name;
            end.Click += (_, _) => { Engine.EndProcess(name); Log($"Ended '{name}'."); ShowProcesses(); };
            right.Children.Add(end);
        }
        Grid.SetColumn(right, 1); grid.Children.Add(right);
        return Card(grid);
    }

    // ---------------- cleanup (lazy mode) ----------------
    private void ShowCleanup()
    {
        HeaderTitle.Text = Loc.S("Cleanup");
        HeaderSub.Text = Loc.S("Lazy mode — clear junk, caches and bloat in one click. No going tweak-by-tweak.");
        TweakList.Items.Clear();

        var full = Section("Full clean  (recommended)", "Clears temp files, Windows cache, thumbnails, Store cache, empties the Recycle Bin, flushes DNS, trims your SSD and frees RAM — all the throwaway stuff, nothing personal.");
        var fb = Btn("✨  Clean everything now", () => RunCleanupSet(new[] { "clean-temp", "clean-windows-temp", "maint-clear-thumbnails", "maint-clear-store-cache", "maint-empty-recyclebin", "net-flush-dns", "maint-trim-ssd", "maint-free-ram" }, "Full clean")); fb.Appearance = Wpf.Ui.Controls.ControlAppearance.Success;
        full.Children.Add(fb);
        TweakList.Items.Add(Card(full));

        var junk = Section("Just the junk files", "Temp + Windows temp + thumbnails + Store cache + Recycle Bin. Frees disk space, touches nothing important.");
        junk.Children.Add(Btn("Clean junk files", () => RunCleanupSet(new[] { "clean-temp", "clean-windows-temp", "maint-clear-thumbnails", "maint-clear-store-cache", "maint-empty-recyclebin" }, "Clean junk")));
        TweakList.Items.Add(Card(junk));

        var bloatIds = _cat.Tweaks.Where(t => t.Category == "Debloat" || t.Category == "AI & Bloat").Select(t => t.Id).ToArray();
        var deb = Section("Remove bloatware apps", $"Uninstalls the common pre-installed junk in one go ({bloatIds.Length} items — Xbox leftovers, Teams chat, 3D Viewer, Maps, Copilot, etc.). Reversible: you can always reinstall from the Store.");
        var db = Btn("Remove all bloatware", () => RunCleanupSet(bloatIds, "Debloat")); db.Appearance = Wpf.Ui.Controls.ControlAppearance.Caution;
        deb.Children.Add(db);
        TweakList.Items.Add(Card(deb));

        var boost = Section("Just free up RAM", "Trims working sets, clears temp, flushes DNS — same as the ⚡ Boost button up top.");
        boost.Children.Add(Btn("Free RAM now", () => BoostBtn_Click(this, new RoutedEventArgs())));
        TweakList.Items.Add(Card(boost));
    }
    private void RunCleanupSet(string[] ids, string label)
    {
        var set = _cat.Tweaks.Where(t => ids.Contains(t.Id)).ToList();
        if (set.Count == 0) { Log("Nothing to run for " + label + "."); return; }
        RunMany(set, false, label);
    }

    // ---------------- security (deep scan) ----------------
    private void ShowSecurity()
    {
        HeaderTitle.Text = Loc.S("Security");
        HeaderSub.Text = Loc.S("Deep virus scanning with Windows' built-in engine, plus the heavier tools for when something nasty won't budge.");
        TweakList.Items.Clear();

        var upd = Section("1. Update protection first", "Grab the newest virus definitions before scanning.");
        var updTxt = new TextBlock { Text = Loc.S(""), Opacity = 0.8, FontSize = 12.5, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 10, 0, 0) };
        var ub = Btn("Update definitions", () => RunAsync(Engine.DefenderUpdate, updTxt)); ub.Appearance = Wpf.Ui.Controls.ControlAppearance.Primary;
        upd.Children.Add(ub); upd.Children.Add(updTxt);
        TweakList.Items.Add(Card(upd));

        var scan = Section("2. Scan this PC", "Quick checks the usual hiding spots. Full deep-scans every file — slow (30–60 min) but thorough. Both run in the background so the app stays usable.");
        var scanTxt = new TextBlock { Text = Loc.S(""), Opacity = 0.82, FontSize = 12.5, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 11, 0, 0), FontFamily = new FontFamily("Cascadia Mono, Consolas") };
        var srow = new WrapPanel();
        var sq = Btn("Quick scan", () => { Log("Defender quick scan started…"); scanTxt.Text = Loc.S("Quick scan running…"); RunAsync(() => Engine.DefenderScan("Quick"), scanTxt); }); sq.Appearance = Wpf.Ui.Controls.ControlAppearance.Primary; sq.Margin = new Thickness(0, 0, 8, 0);
        var sf = Btn("Full deep scan", () => { Log("Defender FULL scan started — this can take a while (background)…"); scanTxt.Text = Loc.S("Full scan running in the background… you'll see the result here when it finishes."); RunAsync(() => Engine.DefenderScan("Full"), scanTxt); });
        srow.Children.Add(sq); srow.Children.Add(sf);
        scan.Children.Add(srow); scan.Children.Add(scanTxt);
        TweakList.Items.Add(Card(scan));

        var off = Section("3. Offline scan  (the nuclear option)", "Reboots your PC and scans BEFORE Windows loads — catches rootkits and deep infections a normal scan can't. Save your work first!");
        var offTxt = new TextBlock { Text = Loc.S(""), Opacity = 0.8, FontSize = 12.5, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 10, 0, 0) };
        var ob = Btn("Run offline scan (reboots!)", () =>
        {
            if (System.Windows.MessageBox.Show(this, Loc.S("This reboots your PC now and scans before Windows starts. Save everything first. Continue?"), Loc.S("VoidTweaks — Offline scan"), System.Windows.MessageBoxButton.YesNo, System.Windows.MessageBoxImage.Warning) == System.Windows.MessageBoxResult.Yes)
            { Log("Scheduling Defender offline scan…"); RunAsync(Engine.DefenderOffline, offTxt); }
        }); ob.Appearance = Wpf.Ui.Controls.ControlAppearance.Danger;
        off.Children.Add(ob); off.Children.Add(offTxt);
        TweakList.Items.Add(Card(off));

        var tron = Section("Heavier tools — like TRON", "When something really won't leave: TRON runs a whole battery of cleaners + malware scanners automatically (the one that saved you). It's a trusted community script — open the guide, read it, then run it yourself. Or grab Malwarebytes for a strong second-opinion scan.");
        var trow = new WrapPanel();
        var mb = Btn("Install Malwarebytes", () => InstallTool("Malwarebytes.Malwarebytes", "Malwarebytes")); mb.Appearance = Wpf.Ui.Controls.ControlAppearance.Secondary; mb.Margin = new Thickness(0, 0, 8, 0);
        var tb = Btn("Open TRON guide", () => OpenUrl("https://old.reddit.com/r/TronScript/")); tb.Appearance = Wpf.Ui.Controls.ControlAppearance.Secondary;
        trow.Children.Add(mb); trow.Children.Add(tb);
        tron.Children.Add(trow);
        TweakList.Items.Add(Card(tron));
    }
    private void OpenUrl(string url)
    {
        try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); Log("Opened: " + url); } catch (System.Exception ex) { Log("Could not open link: " + ex.Message); }
    }

    // ================ Performance lab (EXM-style): power plans + stress tests ================
    private void ShowPerformanceLab()
    {
        HeaderTitle.Text = Loc.S("Power & Stress");
        HeaderSub.Text = Loc.S("Pick a power profile, then stress-test your PC or connection to prove it's stable");
        TweakList.Items.Clear();

        var seg = new WrapPanel { Margin = new Thickness(2, 0, 0, 14) };
        foreach (var tabn in new[] { "Power plans", "PC stress", "Network stress" })
        {
            bool on = tabn == _perfTab;
            var tb = new Wpf.Ui.Controls.Button { Content = Loc.S(tabn), Appearance = on ? Wpf.Ui.Controls.ControlAppearance.Primary : Wpf.Ui.Controls.ControlAppearance.Secondary, Margin = new Thickness(0, 0, 8, 0) };
            var t = tabn; tb.Click += (_, _) => { try { _stressCts?.Cancel(); } catch { } _perfTab = t; ShowPerformanceLab(); };
            seg.Children.Add(tb);
        }
        TweakList.Items.Add(seg);

        switch (_perfTab)
        {
            case "PC stress": BuildPcStress(); break;
            case "Network stress": BuildNetStress(); break;
            default: BuildPowerPlans(); break;
        }
    }

    private void BuildPowerPlans()
    {
        var active = new TextBlock { Text = Loc.S("Reading active plan…"), Opacity = 0.75, FontSize = 12.5, FontFamily = new FontFamily("Cascadia Mono, Consolas") };
        var banner = Section("Active power plan", "");
        banner.Children.Add(active);
        TweakList.Items.Add(Card(banner));
        System.Threading.Tasks.Task.Run(() => { var a = Engine.PowerPlanActive(); Dispatcher.Invoke(() => active.Text = "⚡  " + a); });

        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        var laptop = ExmCard("💻  Laptop / Balanced", "Battery-friendly",
            "Keeps your system cool and efficient, saving battery while still performing well. Best for laptops and handhelds.",
            new (string, int)[] { ("Responsiveness", 3), ("FPS stability", 3), ("Power saving", 4), ("Low temperature", 4) },
            "Apply →", () => RunPowerPlan("laptop", "Laptop / Balanced"), C(0x35, 0xB9, 0xAD));
        laptop.Margin = new Thickness(0, 0, 7, 0);
        var desktop = ExmCard("🖥  Desktop / Max performance", "Unlocked",
            "Unlocks maximum performance and responsiveness — 100% min CPU, no sleep, USB power-saving off. Perfect for gaming or heavy workloads on a plugged-in PC.",
            new (string, int)[] { ("Responsiveness", 5), ("FPS stability", 4), ("Power consumption", 4), ("Temperature", 3) },
            "Apply →", () => RunPowerPlan("desktop", "Desktop / Max performance"), C(0xEF, 0x6A, 0x60));
        desktop.Margin = new Thickness(7, 0, 0, 0);
        Grid.SetColumn(laptop, 0); Grid.SetColumn(desktop, 1);
        grid.Children.Add(laptop); grid.Children.Add(desktop);
        TweakList.Items.Add(grid);

        var reset = Section("Back to default", "Restore the stock Windows Balanced plan at any time.");
        var rb = Btn("Reset to Balanced", () => RunPowerPlan("balanced", "Balanced (default)"));
        if (!IsAdmin()) { rb.IsEnabled = false; rb.ToolTip = Loc.S("Needs administrator"); }
        reset.Children.Add(rb);
        TweakList.Items.Add(Card(reset));
    }

    private void RunPowerPlan(string kind, string label)
    {
        if (!IsAdmin()) { Log("Power plans need administrator — restart as admin."); return; }
        Log($"=== power plan: {label} ===");
        SetBusy(true);
        System.Threading.Tasks.Task.Run(() =>
        {
            var r = Engine.ApplyPowerProfile(kind);
            Dispatcher.Invoke(() => { Log(r); SetBusy(false); ShowToast(Loc.S("Power plan applied") + " ✓"); if (_sel == "Power & Stress" && _perfTab == "Power plans") ShowPerformanceLab(); });
        });
    }

    private void BuildPcStress()
    {
        var card = Section("PC stress test", "Pushes every CPU core to 100% for a set time to check stability and cooling. Read-only — it runs no commands and changes nothing. Watch your temps; stop anytime.");
        var big = new TextBlock { Text = "Idle", FontSize = 34, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 4, 0, 2) };
        var sub = new TextBlock { Text = Loc.S("Press start to begin the test."), Opacity = 0.7, FontSize = 12.5 };
        var bar = new ProgressBar { Minimum = 0, Maximum = 100, Height = 8, Value = 0, Margin = new Thickness(0, 12, 0, 12) };
        card.Children.Add(big); card.Children.Add(sub); card.Children.Add(bar);

        int dur = 60;
        var durRow = new WrapPanel { Margin = new Thickness(0, 0, 0, 10) };
        var durBtns = new List<Wpf.Ui.Controls.Button>();
        foreach (var d in new[] { 30, 60, 120 })
        {
            var b = new Wpf.Ui.Controls.Button { Content = d + "s", Appearance = d == dur ? Wpf.Ui.Controls.ControlAppearance.Primary : Wpf.Ui.Controls.ControlAppearance.Secondary, Margin = new Thickness(0, 0, 8, 0), Width = 70 };
            var dd = d; b.Click += (_, _) => { dur = dd; foreach (var x in durBtns) x.Appearance = Wpf.Ui.Controls.ControlAppearance.Secondary; b.Appearance = Wpf.Ui.Controls.ControlAppearance.Primary; };
            durBtns.Add(b); durRow.Children.Add(b);
        }
        card.Children.Add(durRow);

        var start = new Wpf.Ui.Controls.Button { Content = Loc.S("▶  Start stress test"), Appearance = Wpf.Ui.Controls.ControlAppearance.Danger, Width = 200 };
        var stop = new Wpf.Ui.Controls.Button { Content = Loc.S("■  Stop"), Appearance = Wpf.Ui.Controls.ControlAppearance.Secondary, Width = 110, Margin = new Thickness(8, 0, 0, 0), IsEnabled = false };
        var brow = new StackPanel { Orientation = Orientation.Horizontal };
        brow.Children.Add(start); brow.Children.Add(stop);
        card.Children.Add(brow);
        TweakList.Items.Add(Card(card));

        start.Click += (_, _) =>
        {
            try { _stressCts?.Cancel(); } catch { }
            var cts = new System.Threading.CancellationTokenSource();
            _stressCts = cts;
            start.IsEnabled = false; stop.IsEnabled = true;
            int total = dur; var sw = System.Diagnostics.Stopwatch.StartNew();
            int cores = System.Math.Max(1, System.Environment.ProcessorCount);
            for (int i = 0; i < cores; i++)
                System.Threading.Tasks.Task.Run(() => { double x = 1.0001; while (!cts.IsCancellationRequested) { x = System.Math.Sqrt(x * 1.0000001 + 1.234); } }, cts.Token);

            long peak = 0;
            _liveHook = () =>
            {
                if (cts.IsCancellationRequested) return;
                double el = sw.Elapsed.TotalSeconds;
                bar.Value = System.Math.Min(100, el / total * 100);
                big.Text = _cpuPct + "%  CPU";
                peak = System.Math.Max(peak, _cpuPct);
                sub.Text = $"{Loc.S("Load across")} {cores} {Loc.S("cores")} · {System.Math.Max(0, total - (int)el)}s {Loc.S("left")} · {Loc.S("peak")} {peak}%";
                if (el >= total) { cts.Cancel(); }
            };
            var watchdog = new DispatcherTimer { Interval = System.TimeSpan.FromMilliseconds(300) };
            watchdog.Tick += (_, _) =>
            {
                if (cts.IsCancellationRequested)
                {
                    watchdog.Stop();
                    _liveHook = null;
                    bar.Value = 100; big.Text = Loc.S("Done"); sub.Text = $"{Loc.S("Finished")} · {Loc.S("peak CPU")} {peak}%. {Loc.S("No crash = stable.")}";
                    start.IsEnabled = true; stop.IsEnabled = false;
                    ShowToast(Loc.S("Stress test finished") + " ✓");
                }
            };
            watchdog.Start();
            Log($"=== PC stress test: {total}s on {cores} cores ===");
        };
        stop.Click += (_, _) => { try { _stressCts?.Cancel(); } catch { } };
    }

    private void BuildNetStress()
    {
        var card = Section("Network / Wi‑Fi stress test", "Fires a sustained stream of pings at a host and measures jitter and packet loss over time — the numbers that actually matter for online gaming. Read-only.");
        var host = new Wpf.Ui.Controls.TextBox { Text = "1.1.1.1", PlaceholderText = Loc.S("Host or IP (e.g. 1.1.1.1 or your game server)"), Margin = new Thickness(0, 0, 0, 10) };
        card.Children.Add(host);
        int dur = 15;
        var durRow = new WrapPanel { Margin = new Thickness(0, 0, 0, 10) };
        var durBtns = new List<Wpf.Ui.Controls.Button>();
        foreach (var d in new[] { 10, 15, 30 })
        {
            var b = new Wpf.Ui.Controls.Button { Content = d + "s", Appearance = d == dur ? Wpf.Ui.Controls.ControlAppearance.Primary : Wpf.Ui.Controls.ControlAppearance.Secondary, Margin = new Thickness(0, 0, 8, 0), Width = 70 };
            var dd = d; b.Click += (_, _) => { dur = dd; foreach (var x in durBtns) x.Appearance = Wpf.Ui.Controls.ControlAppearance.Secondary; b.Appearance = Wpf.Ui.Controls.ControlAppearance.Primary; };
            durBtns.Add(b); durRow.Children.Add(b);
        }
        card.Children.Add(durRow);
        var res = new TextBlock { Text = Loc.S(""), Opacity = 0.85, FontSize = 13, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0), FontFamily = new FontFamily("Cascadia Mono, Consolas"), LineHeight = 21 };
        var run = new Wpf.Ui.Controls.Button { Content = Loc.S("Run network test"), Appearance = Wpf.Ui.Controls.ControlAppearance.Primary, Width = 180 };
        run.Click += (_, _) =>
        {
            var h = (host.Text ?? "1.1.1.1").Trim(); int d = dur;
            run.IsEnabled = false; res.Text = Loc.S("Testing… this takes the full duration.");
            System.Threading.Tasks.Task.Run(() =>
            {
                string r; try { r = Engine.NetStress(h, d); } catch (System.Exception ex) { r = "Error: " + ex.Message; }
                Dispatcher.Invoke(() => { res.Text = r; Log(r); run.IsEnabled = true; });
            });
        };
        card.Children.Add(run); card.Children.Add(res);
        TweakList.Items.Add(Card(card));
    }

    // EXM-inspired card: title + status pill, description, metric pip-rows, full-width action button.
    private Border ExmCard(string title, string status, string desc, (string label, int filled)[] metrics, string btnText, System.Action onClick, Color accent)
    {
        var sp = new StackPanel();
        var head = new Grid { Margin = new Thickness(0, 0, 0, 10) };
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var tt = new TextBlock { Text = Loc.S(title), FontSize = 16, FontWeight = FontWeights.Bold, VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap };
        Grid.SetColumn(tt, 0); head.Children.Add(tt);
        var stRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Top };
        stRow.Children.Add(new TextBlock { Text = Loc.S(status), Foreground = new SolidColorBrush(accent), FontSize = 11.5, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 0) });
        stRow.Children.Add(new Border { Width = 8, Height = 8, CornerRadius = new CornerRadius(4), Background = new SolidColorBrush(accent), VerticalAlignment = VerticalAlignment.Center });
        Grid.SetColumn(stRow, 1); head.Children.Add(stRow);
        sp.Children.Add(head);
        sp.Children.Add(new TextBlock { Text = Loc.S(desc), Opacity = 0.6, TextWrapping = TextWrapping.Wrap, FontSize = 12.5, Margin = new Thickness(0, 0, 0, 14) });
        foreach (var (label, filled) in metrics) sp.Children.Add(PipRow(label, filled, accent));
        var btn = new Wpf.Ui.Controls.Button { Content = Loc.S(btnText), Appearance = Wpf.Ui.Controls.ControlAppearance.Primary, HorizontalAlignment = HorizontalAlignment.Stretch, Margin = new Thickness(0, 16, 0, 0), Height = 40 };
        if (!IsAdmin()) { btn.IsEnabled = false; btn.ToolTip = Loc.S("Needs administrator"); }
        btn.Click += (_, _) => onClick();
        sp.Children.Add(btn);
        return GlowCard(sp, accent);
    }

    private static FrameworkElement PipRow(string label, int filled, Color accent)
    {
        var g = new Grid { Margin = new Thickness(0, 0, 0, 9) };
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var lab = new TextBlock { Text = Loc.S(label), FontSize = 12.5, Opacity = 0.85, VerticalAlignment = VerticalAlignment.Center };
        Grid.SetColumn(lab, 0); g.Children.Add(lab);
        var pips = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        for (int i = 0; i < 5; i++)
            pips.Children.Add(new Border { Width = 9, Height = 9, CornerRadius = new CornerRadius(4.5), Margin = new Thickness(3, 0, 0, 0), Background = new SolidColorBrush(i < filled ? accent : Color.FromArgb(40, 255, 255, 255)) });
        Grid.SetColumn(pips, 1); g.Children.Add(pips);
        return g;
    }

    // ================ favorites ================
    private void ShowFavorites()
    {
        _favs = Engine.GetFavorites();
        var items = _cat.Tweaks.Where(t => _favs.Contains(t.Id)).ToList();
        HeaderTitle.Text = Loc.S("Favorites");
        if (items.Count == 0)
        {
            HeaderSub.Text = Loc.S("Star any tweak to pin it here");
            TweakList.Items.Clear();
            TweakList.Items.Add(Card(Section("No favorites yet", "Open any category and tap the ☆ star on a tweak card. Your pinned tweaks collect here for one-tap access.")));
            return;
        }
        ShowTweakList(Loc.S("Favorites"), items);
    }

    // ================ restore points ================
    // Create a restore point immediately (shared by the Restore tab and the Home quick action).
    private void CreateRestorePointNow()
    {
        if (!IsAdmin()) { ShowToast(Loc.S("Needs administrator")); return; }
        Log("=== create restore point ===");
        SetBusy(true);
        System.Threading.Tasks.Task.Run(() => { var r = Engine.CreateRestorePointNamed(); Dispatcher.Invoke(() => { Log(r); SetBusy(false); ShowToast(Loc.S("Restore point") + " ✓"); if (_sel == "Restore") ShowRestore(); }); });
    }

    // Copy the crash log to the clipboard for bug reports (or say there isn't one).
    private void CopyCrashLog()
    {
        try
        {
            if (System.IO.File.Exists(App.LogPath))
            {
                var txt = System.IO.File.ReadAllText(App.LogPath);
                System.Windows.Clipboard.SetText(txt);
                Log("Crash log copied to clipboard (" + App.LogPath + ").");
                ShowToast(Loc.S("Crash log copied") + " ✓");
            }
            else { Log("No crash log found at " + App.LogPath); ShowToast(Loc.S("No crash log — nice, no crashes!")); }
        }
        catch (System.Exception ex) { Log("Could not copy crash log: " + ex.Message); }
    }

    private void ShowRestore()
    {
        HeaderTitle.Text = Loc.S("Restore points");
        HeaderSub.Text = Loc.S("Your safety net — snapshot Windows before big changes, roll back if anything breaks");
        TweakList.Items.Clear();

        var make = Section("Create a restore point", "Snapshots system files, the registry and settings. VoidTweaks already offers this before applying tweaks (the 'Restore point first' checkbox).");
        var mb = Btn("Create restore point now", () => CreateRestorePointNow());
        mb.Appearance = Wpf.Ui.Controls.ControlAppearance.Primary;
        if (!IsAdmin()) { mb.IsEnabled = false; mb.ToolTip = Loc.S("Needs administrator"); }
        make.Children.Add(mb);
        TweakList.Items.Add(Card(make));

        var list = Section("Restore points", "Your recent snapshots. Restoring rolls Windows back to that moment and restarts the PC — your personal files are untouched.");
        var countBadge = new TextBlock { Text = "", Opacity = 0.6, FontSize = 12.5, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 0, 0) };
        ((StackPanel)list.Children[0]).Children.Add(countBadge);   // append to the section head row
        var rpHost = new StackPanel { Margin = new Thickness(0, 8, 0, 0) };
        rpHost.Children.Add(new TextBlock { Text = Loc.S("Reading…"), Opacity = 0.7, FontSize = 12.5 });
        list.Children.Add(rpHost);
        TweakList.Items.Add(Card(list));
        LoadRestorePoints(rpHost, countBadge);

        var roll = Section("Roll back", "Opens Windows System Restore so you can pick a point and revert. VoidTweaks never rolls back silently — you confirm it there.");
        var rb = Btn("Open System Restore", () => Engine.OpenRestoreUi()); rb.Appearance = Wpf.Ui.Controls.ControlAppearance.Secondary;
        roll.Children.Add(rb);
        TweakList.Items.Add(Card(roll));

        var del = Section("Free up space", "Restore points can eat several GB. Delete the oldest to reclaim space while keeping a recent safety net, or clear them all. This cannot be undone.");
        var drow = new WrapPanel();
        var dOld = Btn("Delete oldest point", () => ConfirmDeleteRestore(false)); dOld.Margin = new Thickness(0, 0, 8, 0);
        var dAll = Btn("Delete ALL points", () => ConfirmDeleteRestore(true)); dAll.Appearance = Wpf.Ui.Controls.ControlAppearance.Danger;
        if (!IsAdmin()) { dOld.IsEnabled = dAll.IsEnabled = false; dOld.ToolTip = dAll.ToolTip = Loc.S("Needs administrator"); }
        drow.Children.Add(dOld); drow.Children.Add(dAll);
        del.Children.Add(drow);
        TweakList.Items.Add(Card(del));

        var hist = Section("Change history", "Every tweak you apply or revert in VoidTweaks is logged here — your audit trail.");
        var hrows = Engine.ReadHistory(25);
        if (hrows.Count == 0) hist.Children.Add(new TextBlock { Text = Loc.S("No changes logged yet."), Opacity = 0.6, FontSize = 12.5 });
        else
        {
            foreach (var h in hrows)
            {
                var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 3, 0, 3) };
                var col = h.action == "apply" ? C(0x4C, 0xC3, 0x8A) : C(0xE5, 0xAA, 0x3D);
                row.Children.Add(Badge(h.action == "apply" ? "Applied" : "Reverted", col));
                row.Children.Add(new TextBlock { Text = h.name, FontSize = 12.5, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(2, 0, 10, 0), TextTrimming = TextTrimming.CharacterEllipsis, MaxWidth = 360 });
                row.Children.Add(new TextBlock { Text = h.time, Opacity = 0.5, FontSize = 11.5, VerticalAlignment = VerticalAlignment.Center });
                hist.Children.Add(row);
            }
            var clr = Btn("Clear history", () => { Engine.ClearHistory(); ShowToast(Loc.S("History cleared")); if (_sel == "Restore") ShowRestore(); });
            clr.Appearance = Wpf.Ui.Controls.ControlAppearance.Secondary; clr.Margin = new Thickness(0, 12, 0, 0);
            hist.Children.Add(clr);
        }
        TweakList.Items.Add(Card(hist));
    }

    private void LoadRestorePoints(Panel host, TextBlock? countBadge = null)
    {
        System.Threading.Tasks.Task.Run(() =>
        {
            var raw = Engine.ListRestorePointsData();
            Dispatcher.Invoke(() =>
            {
                host.Children.Clear();
                var t = (raw ?? "").Trim();
                if (t.Length == 0 || t == "NONE") { host.Children.Add(new TextBlock { Text = Loc.S("No restore points yet. Create one above for a safety net."), Opacity = 0.6, FontSize = 12.5, TextWrapping = TextWrapping.Wrap }); if (countBadge != null) countBadge.Text = "· 0"; return; }
                if (t.StartsWith("ERR:")) { host.Children.Add(new TextBlock { Text = Loc.S("Couldn't read restore points — System Protection may be off, or this needs administrator."), Opacity = 0.6, FontSize = 12.5, TextWrapping = TextWrapping.Wrap }); if (countBadge != null) countBadge.Text = ""; return; }
                int n = 0;
                foreach (var line in t.Replace("\r", "").Split('\n'))
                {
                    var p = line.Split('|');
                    if (p.Length < 4 || !int.TryParse(p[0].Trim(), out var seq)) continue;
                    host.Children.Add(RestorePointCard(seq, p[1].Trim(), p[2].Trim(), p[3].Trim()));
                    n++;
                }
                if (n == 0) host.Children.Add(new TextBlock { Text = Loc.S("No restore points yet. Create one above for a safety net."), Opacity = 0.6, FontSize = 12.5 });
                if (countBadge != null) countBadge.Text = n == 1 ? "· 1 saved" : $"· {n} saved";
            });
        });
    }

    private static string RestoreTypeName(string type) => type switch
    {
        "0" => "App install",
        "1" => "App uninstall",
        "10" => "Driver install",
        "12" => "Settings change",
        "13" => "Cancelled",
        _ => "Restore point"
    };

    private Border RestorePointCard(int seq, string time, string type, string desc)
    {
        var grid = TwoCol();
        var left = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        left.Children.Add(new TextBlock { Text = desc.Length > 0 ? desc : ("Restore point #" + seq), FontSize = 14.5, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap });
        var meta = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 5, 0, 7) };
        meta.Children.Add(new TextBlock { Text = time, Opacity = 0.62, FontSize = 12 });
        meta.Children.Add(new TextBlock { Text = "  ·  #" + seq, Opacity = 0.5, FontSize = 12 });
        left.Children.Add(meta);
        var tagRow = new StackPanel { Orientation = Orientation.Horizontal };
        tagRow.Children.Add(Badge(RestoreTypeName(type), C(0x5B, 0x9B, 0xFF)));
        left.Children.Add(tagRow);
        Grid.SetColumn(left, 0); grid.Children.Add(left);

        var rb = Btn("Restore to this", () => ConfirmRestoreTo(seq, time, desc));
        rb.Appearance = Wpf.Ui.Controls.ControlAppearance.Danger;
        rb.VerticalAlignment = VerticalAlignment.Center;
        if (!IsAdmin()) { rb.IsEnabled = false; rb.ToolTip = Loc.S("Needs administrator"); }
        Grid.SetColumn(rb, 1); grid.Children.Add(rb);
        return Card(grid);
    }

    private void ConfirmRestoreTo(int seq, string time, string desc)
    {
        var what = desc.Length > 0 ? desc : ("Restore point #" + seq);
        var msg = string.Format(
            Loc.S("Roll Windows back to this restore point?\n\n{0}\n{1}  (#{2})\n\nApps and drivers installed since then are removed; your personal files are not affected. Your PC will RESTART immediately to finish — save your work first."),
            what, time, seq);
        if (System.Windows.MessageBox.Show(this, msg, Loc.S("VoidTweaks — System Restore"), System.Windows.MessageBoxButton.YesNo, System.Windows.MessageBoxImage.Warning) != System.Windows.MessageBoxResult.Yes) return;
        Log("=== restore to point #" + seq + " ===");
        SetBusy(true);
        System.Threading.Tasks.Task.Run(() => { var r = Engine.RestoreToPoint(seq); Dispatcher.Invoke(() => { Log(r); SetBusy(false); ShowToast(Loc.S("Restoring…")); }); });
    }

    private void ConfirmDeleteRestore(bool all)
    {
        var msg = all
            ? Loc.S("Permanently delete ALL restore points on this PC? You won't be able to roll back to any of them. This cannot be undone.")
            : Loc.S("Permanently delete the OLDEST restore point? This cannot be undone.");
        if (System.Windows.MessageBox.Show(this, msg, Loc.S("VoidTweaks — Delete restore points"), System.Windows.MessageBoxButton.YesNo, System.Windows.MessageBoxImage.Warning) != System.Windows.MessageBoxResult.Yes) return;
        Log(all ? "=== delete all restore points ===" : "=== delete oldest restore point ===");
        SetBusy(true);
        System.Threading.Tasks.Task.Run(() =>
        {
            var r = all ? Engine.DeleteAllRestorePoints() : Engine.DeleteOldestRestorePoint();
            Dispatcher.Invoke(() => { Log(r); SetBusy(false); ShowToast(Loc.S("Done") + " ✓"); if (_sel == "Restore") ShowRestore(); });
        });
    }

    // ---------------- shared ----------------
    private static Grid TwoCol()
    {
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        return grid;
    }
    // EXM-style surface tokens (kept theme-adaptive via white overlays)
    private static string _styleStatic = "obsidian";
    private static bool Ob => _styleStatic == "obsidian";
    private static bool Pane => _styleStatic != "legacy";   // three-pane layout (rail→category→content) for every style except Legacy
    // Obsidian uses flat solid graphite panels (like the reference); other styles keep translucent cards.
    private static Color CardBg => Ob ? Color.FromRgb(0x14, 0x15, 0x1a) : Color.FromArgb(20, 255, 255, 255);
    private static Color CardBgHover => Ob ? Color.FromRgb(0x1a, 0x1b, 0x22) : Color.FromArgb(32, 255, 255, 255);
    private static Color CardBorder => Ob ? Color.FromArgb(0x22, 255, 255, 255) : Color.FromArgb(28, 255, 255, 255);
    private static Border Card(UIElement child)
    {
        var b = new Border
        {
            Background = new SolidColorBrush(CardBg),
            BorderBrush = new SolidColorBrush(CardBorder),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(14),
            Padding = new Thickness(_compact ? 13 : 18),
            Margin = new Thickness(0, 0, 0, _compact ? 8 : 12),
            Child = child
        };
        b.MouseEnter += (_, _) => b.Background = new SolidColorBrush(CardBgHover);
        b.MouseLeave += (_, _) => b.Background = new SolidColorBrush(CardBg);
        return b;
    }

    // small status chip: coloured text + dot, sits top-right of a card header (EXM look)
    private static FrameworkElement StatusChip(string text, Color c)
    {
        var sp = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Right };
        sp.Children.Add(new TextBlock { Text = Loc.S(text), Foreground = new SolidColorBrush(c), FontSize = 11.5, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 0) });
        sp.Children.Add(new Border { Width = 8, Height = 8, CornerRadius = new CornerRadius(4), Background = new SolidColorBrush(c), VerticalAlignment = VerticalAlignment.Center });
        return sp;
    }
    private static (string txt, Color c) StateChip(string state) => state switch
    {
        "applied" => ("Applied", C(0x4C, 0xC3, 0x8A)),
        "custom" => ("Custom", C(0xE5, 0xAA, 0x3D)),
        "default" => ("Not applied", C(0x9A, 0x9A, 0xA6)),
        "action" => ("One-time", C(0x5B, 0x9B, 0xFF)),
        _ => ("Ready", C(0x9A, 0x9A, 0xA6))
    };
    private static Border Badge(string text, Color c) => new()
    {
        Background = new SolidColorBrush(Color.FromArgb(34, c.R, c.G, c.B)),
        CornerRadius = new CornerRadius(5),
        Padding = new Thickness(7, 2, 7, 2),
        Margin = new Thickness(0, 0, 6, 0),
        VerticalAlignment = VerticalAlignment.Center,
        Child = new TextBlock { Text = Loc.S(text), Foreground = new SolidColorBrush(c), FontSize = 10, FontWeight = FontWeights.SemiBold }
    };
    private static Border PillBox(string txt, Color c) => new()
    {
        Background = new SolidColorBrush(Color.FromArgb(46, c.R, c.G, c.B)),
        CornerRadius = new CornerRadius(11),
        Padding = new Thickness(11, 4, 11, 4),
        HorizontalAlignment = HorizontalAlignment.Right,
        Child = new TextBlock { Text = Loc.S(txt), Foreground = new SolidColorBrush(c), FontSize = 11, FontWeight = FontWeights.SemiBold }
    };
    private static Border Pill(string state)
    {
        (string txt, Color c) = state switch
        {
            "applied" => ("Applied", C(0x4C, 0xC3, 0x8A)),
            "custom" => ("Custom value", C(0xE5, 0xAA, 0x3D)),
            "default" => ("Not applied", C(0x9A, 0x9A, 0xA6)),
            "action" => ("One-time", C(0x5B, 0x9B, 0xFF)),
            _ => ("Ready", C(0x9A, 0x9A, 0xA6))
        };
        return PillBox(txt, c);
    }
    private static Color C(byte r, byte g, byte b) => Color.FromRgb(r, g, b);
    private static Color RiskColor(string r) => r switch { "high" => C(0xEF, 0x6A, 0x60), "medium" => C(0xE5, 0xAA, 0x3D), _ => C(0x9A, 0x9A, 0xA6) };

    // ---------------- actions ----------------
    private bool _busy;
    private void SetBusy(bool b)
    {
        _busy = b;
        BoostBtn.IsEnabled = ApplyAllBtn.IsEnabled = RevertAllBtn.IsEnabled = ScanBtn.IsEnabled = !b;
        // no Windows wait-cursor — the glowing cursor stays put (ForceCursor keeps it even while busy)
        HeaderSub.Opacity = b ? 0.35 : 0.65;
        try { BusyRing.Visibility = b ? Visibility.Visible : Visibility.Collapsed; } catch { }
    }

    // smooth white glowing cursor, app-wide; ForceCursor keeps it even while busy (no Windows wait cursor)
    private void InitGlowCursor()
    {
        try
        {
            var info = System.Windows.Application.GetResourceStream(new Uri("pack://application:,,,/cursor-glow.cur"));
            if (info?.Stream != null)
            {
                Cursor = new System.Windows.Input.Cursor(info.Stream);
                ForceCursor = true;
            }
        }
        catch { }
    }

    // ---- tweak queue: clicks never block; batches run one after another ----
    private readonly Queue<(Tweak[] set, bool revert, string label)> _queue = new();
    private bool _pumping;

    private void RunMany(IEnumerable<Tweak> set, bool revert, string label)
    {
        var arr = set as Tweak[] ?? System.Linq.Enumerable.ToArray(set);
        if (arr.Length == 0) return;
        if (!_pumping) _undoRun = new();   // fresh queue run: Undo should cover everything that follows
        _queue.Enqueue((arr, revert, label));
        if (_pumping) { UpdateQueueBadge(); ShowToast(string.Format(Loc.S("Queued ({0}) ⏳"), _queue.Count)); return; }
        PumpQueue();
    }

    private void PumpQueue()
    {
        if (_queue.Count == 0) { _pumping = false; SetBusy(false); UpdateQueueBadge(); return; }
        _pumping = true;
        SetBusy(true);
        UpdateQueueBadge();
        var item = _queue.Dequeue();
        RunBatch(item.set, item.revert, item.label);
    }

    private void UpdateQueueBadge()
    {
        try
        {
            int n = _queue.Count;
            QueueBadge.Visibility = (_pumping && n > 0) ? Visibility.Visible : Visibility.Collapsed;
            QueueBadge.ToolTip = Loc.S("Click to clear pending");
            QueueBadgeText.Text = string.Format(Loc.S("{0} queued"), n);
        }
        catch { }
    }

    private void QueueBadge_Click(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        int n = _queue.Count;
        if (n == 0) return;
        _queue.Clear();
        UpdateQueueBadge();
        Log($"Queue cleared ({n} pending dropped). The running action finishes.");
        ShowToast(Loc.S("Queue cleared") + " ✕");
    }

    private void RunBatch(Tweak[] set, bool revert, string label)
    {
        bool dry = DryCheck.IsChecked == true;
        bool restore = RestoreCheck.IsChecked == true && IsAdmin();
        var cmds = new List<string>(); var ids = new List<string>(); int skipped = 0;
        foreach (var t in set)
        {
            if (!revert && t.RequiresAdmin && !IsAdmin()) { skipped++; continue; }
            var c = revert ? t.Revert : t.Apply;
            if (c.Count == 0) continue;
            cmds.Add($"Write-Output '--- {(revert ? "revert" : "apply")} {t.Id} ---'");
            cmds.AddRange(c);
            if (!revert && t.Reversible && t.Revert.Count > 0) ids.Add(t.Id);
        }
        if (cmds.Count == 0) { Log($"Nothing to {(revert ? "revert" : "apply")}{(skipped > 0 ? $" ({skipped} need admin)" : "")}."); Dispatcher.BeginInvoke(new Action(PumpQueue)); return; }
        Log($"=== {label}{(dry ? " (dry run)" : "")} ===");
        if (dry) { foreach (var c in cmds) if (!c.StartsWith("Write-Output")) Log("WOULD RUN: " + c); Render(); Dispatcher.BeginInvoke(new Action(PumpQueue)); return; }

        System.Threading.Tasks.Task.Run(() =>
        {
            // Create a restore point before bulk changes — but at most once per day, so it never
            // snowballs into a point per click. Windows also throttles to ~1/24h as a backstop.
            if (!revert && restore && Engine.ShouldAutoRestoreToday()) { Engine.RestorePoint(); Engine.MarkAutoRestoreToday(); }
            var outp = Engine.RunCommands(cmds);
            Dispatcher.Invoke(() =>
            {
                Log(outp);
                if (ids.Count > 0) { _undoRun.AddRange(ids); _undo = _undoRun; UndoBtn.IsEnabled = true; }
                try { Engine.RecordHistory(set.Where(t => (revert ? t.Revert.Count : t.Apply.Count) > 0 && (revert || !t.RequiresAdmin || IsAdmin())).Select(t => (t.Id, t.Name)), revert ? "revert" : "apply"); } catch { }
                Render();
                PulseContent(revert);
                ShowToast((revert ? Loc.S("Reverted") : Loc.S("Applied")) + " ✓");
                PumpQueue();
            });
        });
    }

    // transient bottom-right toast
    private void ShowToast(string msg)
    {
        try
        {
            var toast = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(0x24, 0x22, 0x30)),
                BorderBrush = new SolidColorBrush(Color.FromArgb(60, 255, 255, 255)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(15, 10, 15, 10),
                Margin = new Thickness(0, 8, 0, 0),
                Opacity = 0,
                Effect = new System.Windows.Media.Effects.DropShadowEffect { Color = Colors.Black, BlurRadius = 20, ShadowDepth = 0, Opacity = 0.5 },
                Child = new TextBlock { Text = msg, FontSize = 13, FontWeight = FontWeights.SemiBold }
            };
            ToastHost.Children.Add(toast);
            toast.BeginAnimation(OpacityProperty, new System.Windows.Media.Animation.DoubleAnimation(0, 1, System.TimeSpan.FromMilliseconds(160)));
            var timer = new DispatcherTimer { Interval = System.TimeSpan.FromSeconds(2.6) };
            timer.Tick += (_, _) =>
            {
                timer.Stop();
                var fo = new System.Windows.Media.Animation.DoubleAnimation(1, 0, System.TimeSpan.FromMilliseconds(320));
                fo.Completed += (_, _) => { try { ToastHost.Children.Remove(toast); } catch { } };
                toast.BeginAnimation(OpacityProperty, fo);
            };
            timer.Start();
        }
        catch { }
    }

    private void BoostBtn_Click(object sender, RoutedEventArgs e)
    {
        if (_busy) return;
        bool admin = IsAdmin();
        Log("=== Boost: free RAM + clear temp + flush DNS" + (admin ? " + purge standby" : "") + " ===");
        SetBusy(true);
        System.Threading.Tasks.Task.Run(() =>
        {
            var r = Engine.Boost(admin);
            Dispatcher.Invoke(() =>
            {
                Log(r);
                SetBusy(false);
                UpdateLive();
                ShowToast(Loc.S("Boosted") + " ✓");
                if (!admin && System.Windows.MessageBox.Show(this, Loc.S("Also purge the standby memory list? That frees the most RAM (RAMMap-style) but needs a one-time admin prompt."), Loc.S("VoidTweaks — Boost"), System.Windows.MessageBoxButton.YesNo, System.Windows.MessageBoxImage.Question) == System.Windows.MessageBoxResult.Yes)
                {
                    Log("Requesting elevation to purge standby list…");
                    SetBusy(true);
                    System.Threading.Tasks.Task.Run(() => { var p = Engine.PurgeStandbyElevated(); Dispatcher.Invoke(() => { Log(p); SetBusy(false); UpdateLive(); }); });
                }
            });
        });
    }
    private async void ScanBtn_Click(object sender, RoutedEventArgs e)
    {
        var old = ScanBtn.Content;
        ScanBtn.Content = Loc.S("Scanning…"); ScanBtn.IsEnabled = false;
        await System.Threading.Tasks.Task.Run(() => Engine.RefreshScan());
        ScanBtn.Content = old; ScanBtn.IsEnabled = true;
        Render();
        ShowToast(Loc.S("Scan complete ✓"));
    }
    private void ApplyAllBtn_Click(object sender, RoutedEventArgs e) { var s = CurrentTweaks(); if (s.Count > 0) RunMany(s, false, "apply all: " + _sel); }
    private void RevertAllBtn_Click(object sender, RoutedEventArgs e) { var s = CurrentTweaks(); if (s.Count > 0) RunMany(s, true, "revert all: " + _sel); }
    private void UndoBtn_Click(object sender, RoutedEventArgs e)
    {
        if (_undo.Count == 0) return;
        var set = _cat.Tweaks.Where(t => _undo.Contains(t.Id)).ToList();
        _undo = new(); UndoBtn.IsEnabled = false;
        RunMany(set, true, "undo");
    }
    private void ThemeBtn_Click(object sender, RoutedEventArgs e) { }

    private void Elevate_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var exe = Process.GetCurrentProcess().MainModule?.FileName;
            if (exe != null) { Process.Start(new ProcessStartInfo(exe) { UseShellExecute = true, Verb = "runas" }); System.Windows.Application.Current.Shutdown(); }
        }
        catch { }
    }

    private static bool IsAdmin()
    {
        try { using var id = System.Security.Principal.WindowsIdentity.GetCurrent(); return new System.Security.Principal.WindowsPrincipal(id).IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator); }
        catch { return false; }
    }
    private void Log(string s) { if (string.IsNullOrWhiteSpace(s)) return; LogBox.AppendText(s.TrimEnd() + "\r\n"); LogBox.ScrollToEnd(); }

    // ---------------- dashboard ----------------
    [StructLayout(LayoutKind.Sequential)]
    private struct MEMSTAT { public uint dwLength, dwMemoryLoad; public ulong total, avail, a, b, c, d, e; }
    [DllImport("kernel32.dll")] private static extern bool GlobalMemoryStatusEx(ref MEMSTAT m);
    [DllImport("kernel32.dll")] private static extern bool GetSystemTimes(out long idle, out long kernel, out long user);

    private void UpdateStatic()
    {
        try { OsText.Text = $"build {System.Environment.OSVersion.Version.Build}"; } catch { }
        try { var d = new DriveInfo(System.IO.Path.GetPathRoot(System.Environment.SystemDirectory)!); DiskText.Text = $"{d.AvailableFreeSpace / 1073741824.0:N0} GB free of {d.TotalSize / 1073741824.0:N0}"; } catch { }
        try { var g = Engine.RunOne("(Get-CimInstance Win32_VideoController | Where-Object { $_.Name -and \"$($_.Status)\" -eq 'OK' -and $_.Name -notmatch 'Meta|Virtual|Basic|Remote' } | Select-Object -First 1).Name"); GpuText.Text = string.IsNullOrWhiteSpace(g) ? "—" : g; } catch { GpuText.Text = Loc.S("—"); }
    }
    private void UpdateLive()
    {
        try
        {
            var m = new MEMSTAT { dwLength = (uint)Marshal.SizeOf<MEMSTAT>() };
            GlobalMemoryStatusEx(ref m);
            int pct = (int)m.dwMemoryLoad;
            _ramPct = pct;
            RamBar.Value = pct;
            RamBar.Foreground = pct >= 85 ? Grad("#EF6A60", "#E5AA3D") : pct >= 70 ? Grad("#E5AA3D", "#8B7CF0") : Grad("#8B7CF0", "#35B9AD");
            RamText.Text = $"{(m.total - m.avail) / 1073741824.0:F1} / {m.total / 1073741824.0:F1} GB  ({pct}%)";
        }
        catch { }
        try { _cpuPct = Cpu(); CpuText.Text = _cpuPct + "%"; } catch { }
        try
        {
            _tick++;
            _cpuHist.Add(_cpuPct); _ramHist.Add(_ramPct);
            while (_cpuHist.Count > 48) _cpuHist.RemoveAt(0);
            while (_ramHist.Count > 48) _ramHist.RemoveAt(0);
        }
        catch { }
        try { _liveHook?.Invoke(); } catch { }
    }

    private static Viewbox Sparkline(out Polyline line, Color col)
    {
        line = new Polyline { Stroke = new SolidColorBrush(col), StrokeThickness = 2, StrokeLineJoin = PenLineJoin.Round, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round };
        return new Viewbox { Height = 44, Stretch = Stretch.Fill, HorizontalAlignment = HorizontalAlignment.Stretch, Child = line, Margin = new Thickness(0, 10, 0, 0) };
    }
    private static void UpdateSpark(Polyline p, List<double> data)
    {
        var pts = new PointCollection();
        int n = data.Count;
        if (n < 2) { p.Points = pts; return; }
        for (int i = 0; i < n; i++) pts.Add(new Point(i * 100.0 / (n - 1), 30 - System.Math.Clamp(data[i], 0, 100) / 100.0 * 28 - 1));
        p.Points = pts;
    }
    private static LinearGradientBrush Grad(string a, string b)
    {
        var br = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 0) };
        br.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString(a), 0));
        br.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString(b), 1));
        return br;
    }
    private int Cpu()
    {
        GetSystemTimes(out long i, out long k, out long u);
        int busy = 0;
        if (_pk != 0) { long dk = k - _pk, du = u - _pu, di = i - _pi, tot = dk + du; if (tot > 0) busy = (int)(100 * (tot - di) / tot); }
        _pi = i; _pk = k; _pu = u;
        return busy < 0 ? 0 : busy > 100 ? 100 : busy;
    }
}
