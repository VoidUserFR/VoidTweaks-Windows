using System;
using System.IO;
using System.Linq;
using System.Windows;

namespace VoidTweaks;

public partial class App : System.Windows.Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        // Headless mode: re-apply saved tweaks after a Windows Update (run by the scheduled task), then exit.
        if (e.Args.Any(a => string.Equals(a, "--reapply", StringComparison.OrdinalIgnoreCase)))
        {
            try
            {
                var result = Engine.ReapplyNow();
                Directory.CreateDirectory(LogDir);
                File.AppendAllText(ReapplyLogPath,
                    $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {result}{Environment.NewLine}{new string('-', 48)}{Environment.NewLine}");
            }
            catch (Exception ex) { Log("ReapplyNow", ex); }
            Shutdown(0);
            return;
        }

        // Catch anything that would otherwise close the app with no message.
        DispatcherUnhandledException += (_, ev) =>
        {
            Log("Dispatcher", ev.Exception);
            ev.Handled = true;          // keep running where we can
            Notify(ev.Exception);
        };
        AppDomain.CurrentDomain.UnhandledException += (_, ev) =>
        {
            if (ev.ExceptionObject is Exception ex) { Log("AppDomain", ex); Notify(ex); }
        };
        System.Threading.Tasks.TaskScheduler.UnobservedTaskException += (_, ev) =>
        {
            Log("Task", ev.Exception); ev.SetObserved();
        };
        // Always leave a breadcrumb so "it won't open" reports come with a log, even on a silent startup failure.
        Info("startup: OnStartup reached");
        base.OnStartup(e);
        try
        {
            new MainWindow().Show();
            Info("startup: main window shown");
        }
        catch (Exception ex) { Log("MainWindow ctor", ex); Notify(ex); }
    }

    // Best-effort info line to crash.log (never throws). Used for startup breadcrumbs.
    public static void Info(string msg)
    {
        try
        {
            Directory.CreateDirectory(LogDir);
            var v = System.Reflection.Assembly.GetExecutingAssembly().GetName().Version?.ToString() ?? "?";
            File.AppendAllText(LogPath, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] v{v}  {Environment.OSVersion}  — {msg}{Environment.NewLine}");
        }
        catch { }
    }

    public static string LogDir => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "VoidTweaks");
    public static string LogPath => Path.Combine(LogDir, "crash.log");
    public static string ReapplyLogPath => Path.Combine(LogDir, "reapply.log");

    // Append an entry to %LocalAppData%\VoidTweaks\crash.log (best-effort, never throws).
    public static void Log(string where, Exception ex)
    {
        try
        {
            Directory.CreateDirectory(LogDir);
            var v = System.Reflection.Assembly.GetExecutingAssembly().GetName().Version?.ToString() ?? "?";
            File.AppendAllText(LogPath,
                $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] v{v}  {Environment.OSVersion}  .NET {Environment.Version}  — {where}" +
                Environment.NewLine + ex + Environment.NewLine + new string('-', 64) + Environment.NewLine);
        }
        catch { }
    }

    private static bool _notified;
    private static void Notify(Exception ex)
    {
        if (_notified) return; _notified = true;   // one dialog, not a storm
        try
        {
            MessageBox.Show(
                "VoidTweaks hit an error and some features may not work.\n\n" +
                ex.Message + "\n\nDetails were saved to:\n" + LogPath +
                "\n\nPlease attach that file to a bug report so we can fix it.",
                "VoidTweaks", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        catch { }
    }
}
