using System.Diagnostics;
using ArasClient.Desktop.Motion;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Threading;

class MotionProbe : Application
{
    [STAThread]
    public static int Main(string[] args)
    {
        // Every state change in this probe is confined to a fresh synthetic test profile.
        if (Environment.GetEnvironmentVariable("ARAS_MOTION_FIXTURE") != "1" ||
            Environment.GetEnvironmentVariable("V2RAYN_LOCAL_APPLICATION_DATA_V2") != "1")
        {
            Console.Error.WriteLine("Refusing to start: use an isolated HOME and XDG_DATA_HOME with explicit fixture opt-in.");
            return 2;
        }
        return AppBuilder.Configure<MotionProbe>().UsePlatformDetect().StartWithClassicDesktopLifetime(args);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        base.OnFrameworkInitializationCompleted();
        var life = (IClassicDesktopStyleApplicationLifetime)ApplicationLifetime!;
        life.ShutdownMode = ShutdownMode.OnExplicitShutdown;
        Dispatcher.UIThread.Post(async () =>
        {
            int status = 0;
            try { await Run(); }
            catch (Exception e) { Console.Error.WriteLine(e); status = 1; }
            life.Shutdown(status);
        });
    }

    static async Task Run()
    {
        var checks = 0;
        void Check(bool ok, string name)
        {
            if (!ok) throw new InvalidOperationException(name);
            Console.WriteLine("PASS " + name); checks++;
        }
        static async Task Until(Func<bool> pred, string description)
        {
            var timer = Stopwatch.StartNew();
            while (!pred() && timer.Elapsed < TimeSpan.FromSeconds(5)) await Task.Delay(10);
            if (!pred()) throw new TimeoutException(description);
        }
        var panel = new Border { Width = 48, Height = 48 };
        var a = new Window { Width = 120, Height = 120, Content = panel, Title = "Motion fixture A" };
        var b = new Window { Width = 120, Height = 120, Title = "Motion fixture B" };
        double displayed = 0; int paints = 0;
        using var motion = new ArasMotionTrack(panel, 0, value => { paints++; displayed = value; });
        var slow = new MotionSpec(1800, .93);
        var shortTrack = ArasMotionTokens.Page;
        try
        {
            a.Show(); b.Show(); await Task.Delay(180);
            Check(ArasMotionPreferences.CanAnimate(panel), "real mapped window permits motion");
            motion.To(100, slow);
            await Until(() => paints >= 2, "native frame clock did not deliver");
            Check(displayed > 0 && displayed < 100 && motion.IsRunning, "native frames show intermediate presentation");
            motion.To(30, shortTrack);
            await Until(() => !motion.IsRunning && displayed == 30, "retarget did not land");
            Check(motion.Value == 30 && motion.Target == 30, "retarget lands exactly at new destination");
            var idlePaints = paints; await Task.Delay(350);
            Check(idlePaints == paints, "settled owner receives no additional presentation writes");
            motion.To(88, slow); a.Hide();
            Check(!motion.IsRunning && displayed == 88, "hide snaps synchronously without awaiting frame");
            a.Show(); motion.To(19, slow); a.Content = null;
            Check(!motion.IsRunning && displayed == 19, "detach settles the old visual tree");
            b.Content = panel; motion.To(90, shortTrack);
            await Until(() => !motion.IsRunning && displayed == 90, "rotation to second native root stalled");
            Check(motion.Target == motion.Value, "new root finishes even with original root callback pending");
            motion.To(-20, slow); ArasMotionPreferences.SetUserReduced(true);
            Check(ArasMotionPreferences.IsReduced(panel) && !motion.IsRunning && displayed == -20, "live preference snaps current channel");
            motion.To(40, shortTrack);
            Check(!motion.IsRunning && displayed == 40, "subsequent reduced-motion interactions are immediate");
            ArasMotionPreferences.SetUserReduced(false);
            panel.IsVisible = false; motion.To(70, slow);
            Check(!motion.IsRunning && displayed == 70, "effectively invisible component receives immediate semantic target");
            panel.IsVisible = true;
            var skipMinimize = false;
            if (OperatingSystem.IsLinux() && Environment.GetEnvironmentVariable("DISPLAY") is not null)
            {
                var probe = new ProcessStartInfo("xprop") { RedirectStandardOutput = true, UseShellExecute = false };
                probe.ArgumentList.Add("-root"); probe.ArgumentList.Add("_NET_SUPPORTING_WM_CHECK");
                using var xp = Process.Start(probe)!;
                var response = await xp.StandardOutput.ReadToEndAsync();
                await xp.WaitForExitAsync();
                if (xp.ExitCode != 0) throw new InvalidOperationException("xprop failed: cannot establish window manager state");
                skipMinimize = response.Contains("no such atom", StringComparison.OrdinalIgnoreCase)
                    || response.Contains("not found", StringComparison.OrdinalIgnoreCase);
            }
            if (skipMinimize)
                Console.WriteLine("SKIP minimize/restore: the isolated X11 root has no EWMH window manager; hide and detach remain tested.");
            else
            {
                motion.To(0, slow); b.WindowState = WindowState.Minimized;
                await Until(() => b.WindowState == WindowState.Minimized, "X11 window manager did not acknowledge minimize");
                Check(!motion.IsRunning && displayed == 0, "acknowledged minimize settles without waiting for a new animation frame");
                b.WindowState = WindowState.Normal; await Until(() => b.WindowState == WindowState.Normal, "window manager did not restore");
            }
            motion.To(50, slow); motion.Dispose();
            int afterDisposal = paints; await Task.Delay(250); motion.To(60, shortTrack);
            Check(!motion.IsRunning && afterDisposal == paints, "disposing cancels delivery and prevents further presentation writes");
            Console.WriteLine($"PASS: {checks} native Avalonia lifecycle scenarios ({paints} presentation writes); not a frame rate benchmark.");
        }
        finally { a.Close(); b.Close(); }
    }
}
