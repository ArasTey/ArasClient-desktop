global using System.Diagnostics;
global using System.Text;
using ServiceLib.Manager;
using ServiceLib.Services;

var cases = 0;
void Check(bool pass, string message)
{
    if (!pass) throw new InvalidOperationException(message);
    cases++;
}
foreach (var explicitOnly in new[] {false, true})
foreach (var running in new[] {false, true})
foreach (var stopping in new[] {false, true})
    Check(DesktopConnectionPolicy.CanRefresh(explicitOnly, running, stopping) == (!stopping && (running || !explicitOnly)),
        $"reload: {explicitOnly}/{running}/{stopping}");

if (OperatingSystem.IsLinux())
{
    // Real, private, owned children only. No network mode, privilege or shell commands.
    var watch = Stopwatch.StartNew();
    for (var i=0; i<20; i++)
    {
        using var child = new ProcessService("/bin/sleep", "20", Path.GetTempPath(),
            displayLog: i%2==0, redirectInput: false, environmentVars: null, updateFunc: null);
        await child.StartAsync();
        Check(!child.HasExited, "owned child was not started");
        await child.StopAsync();
        Check(child.HasExited, "StopAsync returned before exit");
        await child.StopAsync();
        Check(child.HasExited, "repeat stop must be idempotent");
    }
    Console.WriteLine($"20 real owned child start-stop-repeat cycles; total={watch.Elapsed.TotalMilliseconds:F1}ms");
}
Console.WriteLine($"PASS {cases} assertions");
namespace ServiceLib.Services
{
    // Only the OS predicate is needed by the isolated linked-process harness.
    internal static class LinkedStringHelpers { internal static bool IsNotEmpty(this string? value) => !string.IsNullOrEmpty(value); }
    internal static class Utils { internal static bool IsNonWindows() => !OperatingSystem.IsWindows(); }
}
