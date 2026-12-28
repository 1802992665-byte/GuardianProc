using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;
using RemoteGuard;

internal static class GuardTests
{
    private static int _failed;
    private static int _passed;
    private static string _testsDir;

    [STAThread]
    private static int Main()
    {
        _testsDir = AppDomain.CurrentDomain.BaseDirectory;
        string dataDir = Path.Combine(_testsDir, "core-data");
        if (Directory.Exists(dataDir))
        {
            Directory.Delete(dataDir, true);
        }
        Environment.SetEnvironmentVariable("REMOTEGUARD_DATA_DIR", dataDir);

        string dummyA = Path.Combine(_testsDir, "DummyKeepA.exe");
        string dummyB = Path.Combine(_testsDir, "DummyKeepB.exe");
        KillAll("DummyKeepA");
        KillAll("DummyKeepB");
        try
        {
            TestIdleDecision(dummyA);
            TestNoAppsAndMissingFile(dummyA);
            TestKeepAliveLaunchRules(dummyA, dummyB);
            TestDisabledSkipping(dummyA, dummyB);
            TestScannerHeuristics();
            TestRealDesktopScan();
            TestConfigStore(dummyA, dummyB, dataDir);
            TestAutoStartManager();
            TestThemeLogic();
        }
        catch (Exception ex)
        {
            Console.WriteLine("UNEXPECTED EXCEPTION: " + ex);
            _failed++;
        }
        finally
        {
            KillAll("DummyKeepA");
            KillAll("DummyKeepB");
        }

        Console.WriteLine();
        Console.WriteLine(string.Format("RESULT: {0} passed, {1} failed", _passed, _failed));
        return _failed == 0 ? 0 : 1;
    }

    private static void Check(bool condition, string name, string detail)
    {
        if (condition)
        {
            _passed++;
            Console.WriteLine("PASS  " + name);
        }
        else
        {
            _failed++;
            Console.WriteLine("FAIL  " + name + (string.IsNullOrEmpty(detail) ? "" : "  -- " + detail));
        }
    }

    private static void Check(bool condition, string name)
    {
        Check(condition, name, string.Empty);
    }

    private static AppConfig MakeConfig(int minutes, params string[] paths)
    {
        AppConfig config = new AppConfig();
        config.IdleMinutes = minutes;
        config.GuardEnabled = true;
        config.Apps = new List<WatchedApp>();
        foreach (string path in paths)
        {
            config.Apps.Add(new WatchedApp(RemoteScanner.FriendlyNameFor(path, null), path));
        }
        return config;
    }

    private static void TestIdleDecision(string dummyA)
    {
        Console.WriteLine("== Auto-check condition ==");
        LogStore log = new LogStore();
        AppConfig config = MakeConfig(5, dummyA);
        GuardEngine engine = new GuardEngine(config, log);
        DateTime now = DateTime.UtcNow;

        engine.LastAutoCheckUtc = now.AddMinutes(-5);
        Check(!engine.ShouldAutoCheck(now, 299.0), "idle below threshold does not trigger");
        Check(engine.ShouldAutoCheck(now, 300.0), "idle at threshold triggers");
        engine.LastAutoCheckUtc = now;
        Check(!engine.ShouldAutoCheck(now.AddSeconds(1), 301.0), "does not retrigger within one interval");
        engine.LastAutoCheckUtc = now.AddMinutes(-5);
        Check(engine.ShouldAutoCheck(now, 300.0), "triggers again after one full interval");
        Check(!engine.ShouldAutoCheck(now, 200.0), "recent input resets the trigger");

        config.GuardEnabled = false;
        Check(!engine.ShouldAutoCheck(now, 9999.0), "paused guard never auto-triggers");
        config.GuardEnabled = true;
        config.Apps.Clear();
        Check(!engine.ShouldAutoCheck(now, 9999.0), "empty list never auto-triggers");
        Check(engine.CheckAutomatic(now, 100.0) == null, "CheckAutomatic returns null when condition is false");
    }

    private static void TestNoAppsAndMissingFile(string dummyA)
    {
        Console.WriteLine("== Empty list and missing file ==");
        LogStore log = new LogStore();
        GuardEngine empty = new GuardEngine(MakeConfig(15), log);
        CheckResult r0 = empty.CheckNow("空清单测试", false);
        Check(r0.Outcome == CheckOutcome.NoApps, "empty list reports NoApps");

        AppConfig config = MakeConfig(15, Path.Combine(_testsDir, "does-not-exist.exe"));
        GuardEngine engine = new GuardEngine(config, log);
        CheckResult r1 = engine.CheckNow("缺失文件测试", false);
        Check(r1.Outcome == CheckOutcome.LaunchedAll, "missing entry still enters launch flow");
        Check(r1.FailedCount == 1 && r1.LaunchedCount == 0, "missing file is counted as failure", r1.LaunchedCount + "/" + r1.FailedCount);
        Check(log.BuildPlainText().Contains("启动失败"), "missing file is written to log");
    }

    private static void TestKeepAliveLaunchRules(string dummyA, string dummyB)
    {
        Console.WriteLine("== Launch-all / skip-if-any-running ==");
        LogStore log = new LogStore();
        AppConfig config = MakeConfig(15, dummyA, dummyB);
        GuardEngine engine = new GuardEngine(config, log);

        CheckResult first = engine.CheckNow("单元测试-首次", false);
        Check(first.Outcome == CheckOutcome.LaunchedAll && first.LaunchedCount == 2 && first.FailedCount == 0,
            "no processes running -> launches all configured apps", first.LaunchedCount + "/" + first.FailedCount);
        Check(WaitForProcesses("DummyKeepA", "DummyKeepB", true, 5000), "both dummy processes are now running");
        string before = RunningPids("DummyKeepA") + "|" + RunningPids("DummyKeepB");
        Thread.Sleep(400);

        CheckResult second = engine.CheckNow("单元测试-全部运行", false);
        Check(second.Outcome == CheckOutcome.SomeRunning && second.RunningCount == 2 && second.LaunchedCount == 0,
            "any process running -> no launch at all", second.Outcome + "/" + second.RunningCount);
        string after = RunningPids("DummyKeepA") + "|" + RunningPids("DummyKeepB");
        Check(before == after, "no duplicate processes are created", before + " -> " + after);

        KillAll("DummyKeepA");
        Thread.Sleep(350);
        CheckResult third = engine.CheckNow("单元测试-仅剩B", false);
        Check(third.Outcome == CheckOutcome.SomeRunning && third.RunningCount == 1 && third.LaunchedCount == 0,
            "one app running -> the missing app is NOT launched", third.Outcome + "/" + third.RunningCount);
        Check(Process.GetProcessesByName("DummyKeepA").Length == 0, "DummyKeepA stays stopped while DummyKeepB runs");

        KillAll("DummyKeepB");
        Thread.Sleep(350);
        CheckResult fourth = engine.CheckNow("单元测试-全部退出", false);
        Check(fourth.Outcome == CheckOutcome.LaunchedAll && fourth.LaunchedCount == 2,
            "all processes stopped -> launches all again", fourth.LaunchedCount + "/" + fourth.FailedCount);
        Check(WaitForProcesses("DummyKeepA", "DummyKeepB", true, 5000), "relaunched dummy processes are running");

        KillAll("DummyKeepA");
        KillAll("DummyKeepB");
        Check(WaitForProcesses("DummyKeepA", "DummyKeepB", false, 3000), "dummy cleanup successful");
    }

    private static void TestDisabledSkipping(string dummyA, string dummyB)
    {
        Console.WriteLine("== Disabled apps: skipped by launch-all, still usable manually ==");
        KillAll("DummyKeepA");
        KillAll("DummyKeepB");
        Thread.Sleep(250);

        LogStore log = new LogStore();
        AppConfig config = MakeConfig(15, dummyA, dummyB);
        config.Apps[1].Disabled = true;
        GuardEngine engine = new GuardEngine(config, log);
        Check(config.Apps.Count == 2 && GuardEngine.CountEnabled(config) == 1, "CountEnabled counts only enabled apps");

        config.Apps[0].Disabled = true;
        engine.LastAutoCheckUtc = DateTime.UtcNow.AddMinutes(-10);
        Check(!engine.ShouldAutoCheck(DateTime.UtcNow, 9999.0), "all-disabled list never auto-triggers");
        config.Apps[0].Disabled = false;

        CheckResult first = engine.CheckNow("禁用测试-首次", false);
        Check(first.Outcome == CheckOutcome.LaunchedAll && first.LaunchedCount == 1 && first.FailedCount == 0 &&
              first.EnabledCount == 1 && first.TotalCount == 2,
            "launch-all starts only the enabled app and skips the disabled one",
            string.Format("outcome={0} launched={1} enabled={2} total={3}", first.Outcome, first.LaunchedCount, first.EnabledCount, first.TotalCount));
        Check(WaitForProcess("DummyKeepA", true, 4000), "enabled dummy A is running");
        Thread.Sleep(450);
        Check(!ProcessExists("DummyKeepB"), "disabled dummy B was not launched automatically");
        Check(log.BuildPlainText().Contains("跳过 1 个已禁用"), "launch log mentions skipped disabled apps");

        string startError;
        bool manualStarted = GuardEngine.TryStartApp(config.Apps[1], out startError);
        Check(manualStarted && WaitForProcess("DummyKeepB", true, 3000), "disabled dummy B can still be started manually", startError);

        CheckResult second = engine.CheckNow("禁用测试-已启用运行", false);
        Check(second.Outcome == CheckOutcome.SomeRunning && second.RunningCount == 1 && second.LaunchedCount == 0,
            "only enabled running apps count toward the skip-if-any-running rule",
            string.Format("outcome={0} running={1} launched={2}", second.Outcome, second.RunningCount, second.LaunchedCount));

        KillAll("DummyKeepA");
        Check(WaitForProcess("DummyKeepA", false, 2500), "enabled dummy A stopped for the next case");
        CheckResult third = engine.CheckNow("禁用测试-仅禁用项运行", false);
        Check(third.Outcome == CheckOutcome.LaunchedAll && third.LaunchedCount == 1 && third.RunningCount == 0,
            "a running disabled app does not block launching enabled apps",
            string.Format("outcome={0} launched={1} running={2}", third.Outcome, third.LaunchedCount, third.RunningCount));
        Check(WaitForProcess("DummyKeepA", true, 4000), "enabled dummy A was relaunched while disabled B kept running");
        Check(CountProcesses("DummyKeepB") == 1, "disabled B was not duplicated by the launch-all pass", CountProcesses("DummyKeepB").ToString());

        int processCount;
        int closedCount;
        string closeError;
        bool closed = GuardEngine.TryCloseApp(config.Apps[1], out processCount, out closedCount, out closeError);
        Check(closed && processCount == 1 && closedCount == 1, "TryCloseApp closes the matching disabled process", closeError);
        Check(!ProcessExists("DummyKeepB") && ProcessExists("DummyKeepA"), "closing B leaves enabled A untouched");

        config.Apps[0].Disabled = true;
        engine.LastAutoCheckUtc = DateTime.UtcNow.AddMinutes(-10);
        Check(!engine.ShouldAutoCheck(DateTime.UtcNow, 9999.0), "turning off the last enabled app disables auto-trigger");
        CheckResult fourth = engine.CheckNow("禁用测试-全部禁用", false);
        Check(fourth.Outcome == CheckOutcome.NoEnabledApps && fourth.EnabledCount == 0 && fourth.LaunchedCount == 0,
            "all-disabled list returns NoEnabledApps without launching anything",
            string.Format("outcome={0} launched={1}", fourth.Outcome, fourth.LaunchedCount));
        Check(log.BuildPlainText().Contains("全部禁用"), "all-disabled skip is logged");

        KillAll("DummyKeepA");
        KillAll("DummyKeepB");
        Thread.Sleep(200);
    }

    private static void TestScannerHeuristics()
    {
        Console.WriteLine("== Scanner heuristics ==");
        Check(RemoteScanner.LooksLikeRemote(@"C:\Program Files\ToDesk\ToDesk.exe", "ToDesk"), "recognises ToDesk");
        Check(RemoteScanner.LooksLikeRemote(@"E:\UUyuancheng\GameViewer\GameViewer.exe", "UU远程"), "recognises NetEase UU Remote (GameViewer)");
        Check(RemoteScanner.LooksLikeRemote(@"C:\Program Files\Oray\AweSun\AweSun.exe", "向日葵远程控制"), "recognises Sunlogin (AweSun)");
        Check(RemoteScanner.LooksLikeRemote(@"C:\Tools\AnyDesk.exe", "AnyDesk"), "recognises AnyDesk");
        Check(RemoteScanner.LooksLikeRemote(@"C:\Tools\RustDesk.exe", "RustDesk"), "recognises RustDesk");
        Check(RemoteScanner.LooksLikeRemote(@"C:\Tools\mytool.exe", "我的远程协助"), "recognises generic remote-support names");
        Check(!RemoteScanner.LooksLikeRemote(@"E:\Netease\UU\uu_launcher.exe", "UU加速器"), "does not confuse UU accelerator with UU Remote");
        Check(!RemoteScanner.LooksLikeRemote(@"C:\Windows\System32\mstsc.exe", "远程桌面连接"), "excludes built-in mstsc client");
        Check(!RemoteScanner.LooksLikeRemote(@"C:\Tools\unins000.exe", "卸载ToDesk"), "excludes uninstallers");
        Check(!RemoteScanner.LooksLikeRemote(@"C:\Tools\DummyKeepA.exe", "DummyKeepA"), "excludes unrelated executables");
        Check(RemoteScanner.FriendlyNameFor(@"E:\UUyuancheng\GameViewer\GameViewer.exe", "UU远程") == "网易UU远程", "friendly name for UU Remote");
    }

    private static void TestRealDesktopScan()
    {
        Console.WriteLine("== Real desktop scan ==");
        ScanResult result = RemoteScanner.Scan(new string[0]);
        Console.WriteLine(string.Format("Scanned {0} shortcuts, {1} executables, found {2} candidates", result.ShortcutCount, result.ExeCount, result.Items.Count));
        foreach (ScanCandidate candidate in result.Items)
        {
            Console.WriteLine("  - {0} | {1} | {2}", candidate.Name, candidate.Source, candidate.Path);
        }
        Check(string.IsNullOrEmpty(result.Error), "desktop scan completes without error", result.Error);
        Check(result.ShortcutCount > 0 && result.ExeCount > 0, "scan actually visits desktop shortcuts and executables");
        bool hasTodesk = false, hasSunlogin = false, hasUu = false, hasAccelerator = false;
        string todeskPath = null;
        foreach (ScanCandidate candidate in result.Items)
        {
            string lower = candidate.Path.ToLowerInvariant();
            if (candidate.Name == "ToDesk") { hasTodesk = true; todeskPath = candidate.Path; }
            if (candidate.Name == "向日葵远程控制") { hasSunlogin = true; }
            if (candidate.Name == "网易UU远程" && lower.EndsWith("gameviewer.exe")) { hasUu = true; }
            if (lower.EndsWith("uu_launcher.exe")) { hasAccelerator = true; }
        }
        Check(hasTodesk && hasSunlogin && hasUu, "finds ToDesk, Sunlogin and NetEase UU Remote on this desktop");
        Check(!hasAccelerator, "UU accelerator is absent from scan results");
        if (todeskPath != null)
        {
            ScanResult marked = RemoteScanner.Scan(new string[] { todeskPath });
            bool markedAdded = false;
            foreach (ScanCandidate candidate in marked.Items)
            {
                if (candidate.Name == "ToDesk" && candidate.AlreadyAdded)
                {
                    markedAdded = true;
                }
            }
            Check(markedAdded, "already-added candidates are marked");
        }
    }

    private static void TestConfigStore(string dummyA, string dummyB, string dataDir)
    {
        Console.WriteLine("== Config store ==");
        AppConfig fresh = ConfigStore.Normalize(new AppConfig());
        Check(fresh.IdleMinutes == 15 && fresh.LaunchOnStartup && fresh.GuardEnabled && !fresh.DarkMode,
            "fresh defaults enable auto-start with a 15 minute interval");
        AppConfig config = MakeConfig(20, dummyA, dummyB, dummyA);
        config.DarkMode = true;
        foreach (WatchedApp app in config.Apps)
        {
            if (app.Path.EndsWith("DummyKeepB.exe", StringComparison.OrdinalIgnoreCase))
            {
                app.Disabled = true;
            }
        }
        ConfigStore.Save(config);
        string warning;
        AppConfig loaded = ConfigStore.Load(out warning);
        Check(warning == null, "valid config loads without warning", warning);
        Check(loaded.IdleMinutes == 20 && loaded.Apps.Count == 2, "config round-trips and deduplicates paths", loaded.Apps.Count + " apps");
        Check(loaded.Apps[0].Disabled == false && loaded.Apps[1].Disabled == true, "disabled flag round-trips through config.json");
        Check(loaded.DarkMode == true, "dark mode flag round-trips through config.json");
        Check(File.Exists(AppPaths.ConfigPath), "config.json exists in data directory");

        AppConfig clamped = ConfigStore.Normalize(MakeConfig(0, dummyA));
        Check(clamped.IdleMinutes == 1, "zero minutes clamps to 1");
        clamped = ConfigStore.Normalize(MakeConfig(99999, dummyA));
        Check(clamped.IdleMinutes == 1440, "too-large minutes clamps to 1440");

        File.WriteAllText(AppPaths.ConfigPath, "{ this is not valid json", Encoding.UTF8);
        AppConfig recovered = ConfigStore.Load(out warning);
        Check(warning != null && recovered.Apps.Count == 0 && recovered.IdleMinutes == 15, "corrupt config recovers to defaults");
        Check(recovered.LaunchOnStartup, "recovered defaults keep auto-start enabled");
        string[] backups = Directory.GetFiles(dataDir, "config.corrupt.*.json");
        Check(backups.Length > 0, "corrupt config is backed up");
    }

    private static void TestAutoStartManager()
    {
        Console.WriteLine("== Auto-start registry ==");
        string originalValue = ReadRunValue(AutoStartManager.ValueName);
        string originalLegacy = ReadRunValue(AutoStartManager.LegacyValueName);
        bool originalEnabled = AutoStartManager.IsEnabled();
        try
        {
            AutoStartManager.SetEnabled(true);
            string value = ReadRunValue(AutoStartManager.ValueName);
            Check(!string.IsNullOrEmpty(value) && value.Contains("--autostart"), "enabling writes GuardianProc Run value with --autostart", value);
            Check(string.IsNullOrEmpty(ReadRunValue(AutoStartManager.LegacyValueName)), "enabling removes legacy RemoteGuard Run value");
            Check(AutoStartManager.IsEnabled(), "IsEnabled reads back true");
            Check(value.Contains(Application.ExecutablePath) || value.Contains(Process.GetCurrentProcess().MainModule.FileName), "Run value points at current executable");
            AutoStartManager.SetEnabled(false);
            Check(!AutoStartManager.IsEnabled() && string.IsNullOrEmpty(ReadRunValue(AutoStartManager.ValueName)) &&
                  string.IsNullOrEmpty(ReadRunValue(AutoStartManager.LegacyValueName)), "disabling removes both Run values");
        }
        finally
        {
            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(AutoStartManager.RunKeyPath))
            {
                if (key != null)
                {
                    key.DeleteValue(AutoStartManager.ValueName, false);
                    key.DeleteValue(AutoStartManager.LegacyValueName, false);
                    if (originalValue != null)
                    {
                        key.SetValue(AutoStartManager.ValueName, originalValue, RegistryValueKind.String);
                    }
                    if (originalLegacy != null)
                    {
                        key.SetValue(AutoStartManager.LegacyValueName, originalLegacy, RegistryValueKind.String);
                    }
                }
            }
        }
        Check(AutoStartManager.IsEnabled() == originalEnabled, "original Run state is restored");
        Check(ReadRunValue(AutoStartManager.ValueName) == originalValue &&
              ReadRunValue(AutoStartManager.LegacyValueName) == originalLegacy, "original Run values are restored exactly");
    }

    private static void TestThemeLogic()
    {
        Console.WriteLine("== Theme and cubic-bezier helpers ==");
        Check(Ui.CubicBezierEase(0f, 0.58f, 0f, 0.2f, 1f) == 0f, "bezier ease starts at 0");
        Check(Math.Abs(Ui.CubicBezierEase(1f, 0.58f, 0f, 0.2f, 1f) - 1f) < 0.0001f, "bezier ease ends at 1");
        float linearHalf = Ui.CubicBezierEase(0.5f, 0f, 0f, 1f, 1f);
        Check(Math.Abs(linearHalf - 0.5f) < 0.01f, "identity cubic-bezier returns the midpoint", linearHalf.ToString());
        float prev = -1f;
        bool monotonic = true;
        for (int i = 0; i <= 20; i++)
        {
            float v = Ui.CubicBezierEase(i / 20f, 0.58f, 0f, 0.2f, 1f);
            if (v + 0.0001f < prev) { monotonic = false; }
            prev = v;
        }
        Check(monotonic, "bezier easing is monotonic across 0..1");

        Theme.SetDark(false);
        Color lightBg = Theme.Bg;
        Color lightCard = Theme.Card;
        Color lightText = Theme.Text;
        Dictionary<Color, Color> toDark = Theme.SwitchTheme(true);
        Check(Theme.IsDark && Theme.Bg != lightBg && Theme.Card != lightCard && Theme.Text != lightText, "SwitchTheme(true) changes the palette");
        Color mapped;
        Check(toDark.TryGetValue(lightBg, out mapped) && mapped == Theme.Bg, "theme map translates old background to dark background");
        Check(toDark.TryGetValue(lightCard, out mapped) && mapped == Theme.Card, "theme map translates old card colour to dark card colour");
        Color darkBg = Theme.Bg;
        Dictionary<Color, Color> toLight = Theme.SwitchTheme(false);
        Check(!Theme.IsDark && Theme.Bg == lightBg && Theme.Card == lightCard && Theme.Text == lightText, "SwitchTheme(false) restores the light palette");
        Check(toLight.TryGetValue(darkBg, out mapped) && mapped == Theme.Bg, "theme map translates dark background back to light");
        Check(Theme.TipBg != Theme.Bg && Theme.InputBg != Theme.Bg, "semantic tip and input colours are distinct");
    }

    private static string ReadRunValue(string valueName)
    {
        using (RegistryKey key = Registry.CurrentUser.OpenSubKey(AutoStartManager.RunKeyPath, false))
        {
            if (key == null)
            {
                return null;
            }
            return key.GetValue(valueName) as string;
        }
    }

    private static string RunningPids(string name)
    {
        List<string> pids = new List<string>();
        foreach (Process p in Process.GetProcessesByName(name))
        {
            try { pids.Add(p.Id.ToString()); } catch { }
            finally { p.Dispose(); }
        }
        pids.Sort(StringComparer.Ordinal);
        return string.Join(",", pids.ToArray());
    }

    private static bool ProcessExists(string name)
    {
        return Process.GetProcessesByName(name).Length > 0;
    }

    private static int CountProcesses(string name)
    {
        return Process.GetProcessesByName(name).Length;
    }

    private static bool WaitForProcess(string name, bool running, int timeoutMs)
    {
        Stopwatch sw = Stopwatch.StartNew();
        while (sw.ElapsedMilliseconds < timeoutMs)
        {
            if (ProcessExists(name) == running)
            {
                return true;
            }
            Thread.Sleep(100);
        }
        return false;
    }

    private static bool WaitForProcesses(string a, string b, bool running, int timeoutMs)
    {
        Stopwatch sw = Stopwatch.StartNew();
        while (sw.ElapsedMilliseconds < timeoutMs)
        {
            bool aRunning = Process.GetProcessesByName(a).Length > 0;
            bool bRunning = Process.GetProcessesByName(b).Length > 0;
            if (running ? (aRunning && bRunning) : (!aRunning && !bRunning))
            {
                return true;
            }
            Thread.Sleep(100);
        }
        return false;
    }

    private static void KillAll(string name)
    {
        foreach (Process p in Process.GetProcessesByName(name))
        {
            try
            {
                p.Kill();
                p.WaitForExit(2000);
            }
            catch
            {
            }
            finally
            {
                p.Dispose();
            }
        }
    }
}
