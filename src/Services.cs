using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Web.Script.Serialization;

namespace RemoteGuard
{
    public static class AppPaths
    {
        public static string DataDir
        {
            get
            {
                string overrideDir = Environment.GetEnvironmentVariable("GUARDIANPROC_DATA_DIR");
                if (string.IsNullOrWhiteSpace(overrideDir))
                {
                    overrideDir = Environment.GetEnvironmentVariable("REMOTEGUARD_DATA_DIR");
                }
                if (!string.IsNullOrWhiteSpace(overrideDir))
                {
                    return overrideDir;
                }
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "GuardianProc");
            }
        }

        public static string ConfigPath
        {
            get { return Path.Combine(DataDir, "config.json"); }
        }

        public static string LogPath
        {
            get { return Path.Combine(DataDir, "guard.log"); }
        }

        public static void MigrateLegacyDataIfNeeded()
        {
            // 首次启动时复制旧版 RemoteGuard 数据，不覆盖已有文件。
            if (!string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("GUARDIANPROC_DATA_DIR")) ||
                !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("REMOTEGUARD_DATA_DIR")))
            {
                return;
            }
            try
            {
                string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
                string legacy = Path.Combine(appData, "RemoteGuard");
                string current = Path.Combine(appData, "GuardianProc");
                if (string.Equals(legacy, current, StringComparison.OrdinalIgnoreCase) || !Directory.Exists(legacy))
                {
                    return;
                }
                string[] files = { "config.json", "guard.log" };
                for (int i = 0; i < files.Length; i++)
                {
                    string source = Path.Combine(legacy, files[i]);
                    string destination = Path.Combine(current, files[i]);
                    if (File.Exists(source) && !File.Exists(destination))
                    {
                        Directory.CreateDirectory(current);
                        File.Copy(source, destination, false);
                    }
                }
            }
            catch
            {
            }
        }
    }

    public static class ConfigStore
    {
        public static AppConfig Load(out string warning)
        {
            warning = null;
            AppPaths.MigrateLegacyDataIfNeeded();
            try
            {
                if (!File.Exists(AppPaths.ConfigPath))
                {
                    return new AppConfig();
                }
                string json = File.ReadAllText(AppPaths.ConfigPath, Encoding.UTF8);
                JavaScriptSerializer serializer = new JavaScriptSerializer();
                AppConfig config = serializer.Deserialize<AppConfig>(json);
                return Normalize(config);
            }
            catch (Exception ex)
            {
                warning = "配置文件读取失败，已恢复默认设置：" + ex.Message;
                try
                {
                    if (File.Exists(AppPaths.ConfigPath))
                    {
                        string backup = Path.Combine(AppPaths.DataDir, "config.corrupt." + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".json");
                        File.Copy(AppPaths.ConfigPath, backup, true);
                    }
                }
                catch
                {
                }
                return new AppConfig();
            }
        }

        public static AppConfig Normalize(AppConfig config)
        {
            if (config == null)
            {
                config = new AppConfig();
            }
            AppConfig result = new AppConfig();
            result.IdleMinutes = Math.Max(1, Math.Min(1440, config.IdleMinutes));
            result.GuardEnabled = config.GuardEnabled;
            result.LaunchOnStartup = config.LaunchOnStartup;
            result.StartMinimized = config.StartMinimized;
            result.DarkMode = config.DarkMode;
            List<WatchedApp> clean = new List<WatchedApp>();
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (config.Apps != null)
            {
                foreach (WatchedApp app in config.Apps)
                {
                    if (app == null || string.IsNullOrWhiteSpace(app.Path))
                    {
                        continue;
                    }
                    string fullPath = app.Path.Trim().Trim('"');
                    try
                    {
                        fullPath = Path.GetFullPath(fullPath);
                    }
                    catch
                    {
                        continue;
                    }
                    if (!seen.Add(fullPath))
                    {
                        continue;
                    }
                    string name = string.IsNullOrWhiteSpace(app.Name) ? Path.GetFileNameWithoutExtension(fullPath) : app.Name.Trim();
                    clean.Add(new WatchedApp(name, fullPath, app.Disabled));
                }
            }
            result.Apps = clean;
            return result;
        }

        public static void Save(AppConfig config)
        {
            // 序列化快照；不要替换原 config.Apps，界面行持有原引用。
            AppConfig snapshot = Normalize(config);
            Directory.CreateDirectory(AppPaths.DataDir);
            JavaScriptSerializer serializer = new JavaScriptSerializer();
            string json = serializer.Serialize(snapshot);
            string temp = AppPaths.ConfigPath + ".tmp";
            File.WriteAllText(temp, json, new UTF8Encoding(false));
            try
            {
                if (File.Exists(AppPaths.ConfigPath))
                {
                    try
                    {
                        File.Replace(temp, AppPaths.ConfigPath, null);
                    }
                    catch
                    {
                        File.Copy(temp, AppPaths.ConfigPath, true);
                        File.Delete(temp);
                    }
                }
                else
                {
                    File.Move(temp, AppPaths.ConfigPath);
                }
            }
            finally
            {
                try
                {
                    if (File.Exists(temp))
                    {
                        File.Delete(temp);
                    }
                }
                catch
                {
                }
            }
        }
    }

    public class LogStore
    {
        private readonly List<LogEntry> _entries = new List<LogEntry>();
        private const int MaxEntries = 300;

        public event EventHandler Changed;

        public List<LogEntry> GetSnapshot()
        {
            return new List<LogEntry>(_entries);
        }

        public int Count
        {
            get { return _entries.Count; }
        }

        public void Add(LogLevel level, string message)
        {
            LogEntry entry = new LogEntry(DateTime.Now, level, message ?? string.Empty);
            _entries.Add(entry);
            while (_entries.Count > MaxEntries)
            {
                _entries.RemoveAt(0);
            }
            AppendToFile(entry);
            RaiseChanged();
        }

        public void Clear()
        {
            _entries.Clear();
            try
            {
                if (File.Exists(AppPaths.LogPath))
                {
                    File.Delete(AppPaths.LogPath);
                }
            }
            catch
            {
            }
            RaiseChanged();
        }

        public string BuildPlainText()
        {
            StringBuilder sb = new StringBuilder();
            foreach (LogEntry entry in _entries)
            {
                sb.AppendLine(FormatLine(entry));
            }
            return sb.ToString();
        }

        public static string FormatLine(LogEntry entry)
        {
            string tag;
            switch (entry.Level)
            {
                case LogLevel.Success: tag = "成功"; break;
                case LogLevel.Warn: tag = "提醒"; break;
                case LogLevel.Error: tag = "错误"; break;
                default: tag = "信息"; break;
            }
            return string.Format("{0:yyyy-MM-dd HH:mm:ss} [{1}] {2}", entry.Time, tag, entry.Message);
        }

        private void AppendToFile(LogEntry entry)
        {
            try
            {
                Directory.CreateDirectory(AppPaths.DataDir);
                if (File.Exists(AppPaths.LogPath))
                {
                    FileInfo info = new FileInfo(AppPaths.LogPath);
                    if (info.Length > 1500000)
                    {
                        File.Delete(AppPaths.LogPath);
                    }
                }
                File.AppendAllText(AppPaths.LogPath, FormatLine(entry) + Environment.NewLine, new UTF8Encoding(false));
            }
            catch
            {
            }
        }

        private void RaiseChanged()
        {
            EventHandler handler = Changed;
            if (handler != null)
            {
                handler(this, EventArgs.Empty);
            }
        }
    }

    public class GuardEngine
    {
        public AppConfig Config { get; private set; }
        public LogStore Log { get; private set; }
        public DateTime LastAutoCheckUtc { get; set; }

        public GuardEngine(AppConfig config, LogStore log)
        {
            Config = config;
            Log = log;
            LastAutoCheckUtc = DateTime.UtcNow;
        }

        public static HashSet<string> GetRunningProcessNames()
        {
            HashSet<string> names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            Process[] processes = Process.GetProcesses();
            foreach (Process process in processes)
            {
                try
                {
                    string name = process.ProcessName;
                    if (!string.IsNullOrEmpty(name))
                    {
                        names.Add(name);
                    }
                }
                catch
                {
                }
                finally
                {
                    process.Dispose();
                }
            }
            return names;
        }

        public static string GetProcessName(WatchedApp app)
        {
            if (app == null || string.IsNullOrWhiteSpace(app.Path))
            {
                return string.Empty;
            }
            try
            {
                return Path.GetFileNameWithoutExtension(app.Path);
            }
            catch
            {
                return string.Empty;
            }
        }

        public static bool IsAppRunning(WatchedApp app, HashSet<string> runningProcessNames)
        {
            string processName = GetProcessName(app);
            return processName.Length > 0 && runningProcessNames != null && runningProcessNames.Contains(processName);
        }

        public static int CountEnabled(AppConfig config)
        {
            if (config == null || config.Apps == null)
            {
                return 0;
            }
            int count = 0;
            foreach (WatchedApp app in config.Apps)
            {
                if (app != null && !app.Disabled)
                {
                    count++;
                }
            }
            return count;
        }

        public bool ShouldAutoCheck(DateTime utcNow, double idleSeconds)
        {
            // 仅已启用软件参与；至少一个启用、无操作达标，且距上次检查满一周期。
            if (Config == null || !Config.GuardEnabled || Config.Apps == null || CountEnabled(Config) == 0)
            {
                return false;
            }
            int minutes = Math.Max(1, Config.IdleMinutes);
            double threshold = minutes * 60.0;
            if (idleSeconds + 0.05 < threshold)
            {
                return false;
            }
            double sinceLast = (utcNow.ToUniversalTime() - LastAutoCheckUtc).TotalSeconds;
            return sinceLast + 0.05 >= threshold;
        }

        public CheckResult CheckAutomatic(DateTime utcNow, double idleSeconds)
        {
            if (!ShouldAutoCheck(utcNow, idleSeconds))
            {
                return null;
            }
            return CheckNow("无操作触发", true);
        }

        public CheckResult CheckNow(string trigger, bool fromAuto)
        {
            CheckResult result = new CheckResult();
            result.Trigger = trigger ?? "检查";
            List<WatchedApp> enabledApps = new List<WatchedApp>();
            if (Config.Apps != null)
            {
                foreach (WatchedApp app in Config.Apps)
                {
                    if (app != null && !app.Disabled)
                    {
                        enabledApps.Add(app);
                    }
                }
            }
            result.TotalCount = Config.Apps == null ? 0 : Config.Apps.Count;
            result.EnabledCount = enabledApps.Count;
            LastAutoCheckUtc = DateTime.UtcNow;

            if (result.TotalCount == 0)
            {
                if (!fromAuto)
                {
                    Log.Add(LogLevel.Info, result.Trigger + "：尚未添加远控软件，本次检查跳过。");
                }
                result.Outcome = CheckOutcome.NoApps;
                return result;
            }
            if (enabledApps.Count == 0)
            {
                if (!fromAuto)
                {
                    Log.Add(LogLevel.Info, result.Trigger + "：清单中的软件已全部禁用，本次检查跳过。");
                }
                result.Outcome = CheckOutcome.NoEnabledApps;
                return result;
            }

            HashSet<string> runningNames = GetRunningProcessNames();
            List<WatchedApp> runningApps = new List<WatchedApp>();
            foreach (WatchedApp app in enabledApps)
            {
                if (IsAppRunning(app, runningNames))
                {
                    runningApps.Add(app);
                    result.RunningNames.Add(app.Name);
                }
            }
            result.RunningCount = runningApps.Count;

            // 有任一已启用软件在运行就不动，否则把它们一起拉起。
            if (runningApps.Count > 0)
            {
                result.Outcome = CheckOutcome.SomeRunning;
                Log.Add(LogLevel.Success, string.Format("{0}：检测到 {1} 个已启用软件正在运行（{2}），无需操作。",
                    result.Trigger, runningApps.Count, JoinNames(result.RunningNames, 3)));
                return result;
            }

            int disabledSkipped = result.TotalCount - enabledApps.Count;
            string skippedNote = disabledSkipped > 0 ? string.Format("（跳过 {0} 个已禁用）", disabledSkipped) : string.Empty;
            Log.Add(LogLevel.Info, string.Format("{0}：未检测到已启用的远控软件，开始拉起全部 {1} 个已启用软件{2}。",
                result.Trigger, enabledApps.Count, skippedNote));
            foreach (WatchedApp app in enabledApps)
            {
                string error;
                if (TryStartApp(app, out error))
                {
                    result.LaunchedCount++;
                    Log.Add(LogLevel.Success, "已拉起：" + app.Name);
                }
                else
                {
                    result.FailedCount++;
                    Log.Add(LogLevel.Error, "启动失败：" + app.Name + " - " + error);
                }
            }
            result.Outcome = CheckOutcome.LaunchedAll;
            if (result.FailedCount == 0)
            {
                Log.Add(LogLevel.Success, string.Format("拉起完成：{0} 个软件已全部启动，下个周期继续检查。", result.LaunchedCount));
            }
            else
            {
                Log.Add(LogLevel.Warn, string.Format("拉起完成：成功 {0} 个，失败 {1} 个，将在下个周期重试。", result.LaunchedCount, result.FailedCount));
            }
            return result;
        }

        public static bool TryCloseApp(WatchedApp app, out int processCount, out int closedCount, out string error)
        {
            // 先尝试正常关闭，超时后结束同名进程。
            processCount = 0;
            closedCount = 0;
            error = string.Empty;
            string processName = GetProcessName(app);
            if (processName.Length == 0)
            {
                error = "未设置程序路径";
                return false;
            }
            Process[] processes;
            try
            {
                processes = Process.GetProcessesByName(processName);
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
            processCount = processes.Length;
            if (processCount == 0)
            {
                return true;
            }

            foreach (Process process in processes)
            {
                try
                {
                    if (process.MainWindowHandle != IntPtr.Zero)
                    {
                        process.CloseMainWindow();
                    }
                }
                catch
                {
                }
            }

            Stopwatch wait = Stopwatch.StartNew();
            while (wait.ElapsedMilliseconds < 1200)
            {
                if (CountExited(processes) == processes.Length)
                {
                    break;
                }
                System.Threading.Thread.Sleep(70);
            }

            foreach (Process process in processes)
            {
                try
                {
                    if (!process.HasExited)
                    {
                        process.Kill();
                    }
                    process.WaitForExit(1200);
                }
                catch (Exception ex)
                {
                    error = ex.Message;
                }
                finally
                {
                    try
                    {
                        if (process.HasExited)
                        {
                            closedCount++;
                        }
                    }
                    catch
                    {
                    }
                    process.Dispose();
                }
            }
            if (closedCount == processCount)
            {
                error = string.Empty;
                return true;
            }
            if (error.Length == 0)
            {
                error = "部分进程未能在限定时间内结束";
            }
            return false;
        }

        private static int CountExited(Process[] processes)
        {
            int exited = 0;
            foreach (Process process in processes)
            {
                try
                {
                    if (process.HasExited)
                    {
                        exited++;
                    }
                }
                catch
                {
                }
            }
            return exited;
        }

        public static bool TryStartApp(WatchedApp app, out string error)
        {
            error = string.Empty;
            if (app == null || string.IsNullOrWhiteSpace(app.Path))
            {
                error = "未设置程序路径";
                return false;
            }
            if (!File.Exists(app.Path))
            {
                error = "文件不存在：" + app.Path;
                return false;
            }
            try
            {
                ProcessStartInfo info = new ProcessStartInfo();
                info.FileName = app.Path;
                info.UseShellExecute = true;
                string dir = Path.GetDirectoryName(app.Path);
                if (!string.IsNullOrEmpty(dir) && Directory.Exists(dir))
                {
                    info.WorkingDirectory = dir;
                }
                info.WindowStyle = ProcessWindowStyle.Normal;
                Process.Start(info);
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        private static string JoinNames(List<string> names, int max)
        {
            if (names == null || names.Count == 0)
            {
                return string.Empty;
            }
            List<string> shown = new List<string>();
            for (int i = 0; i < names.Count && i < max; i++)
            {
                shown.Add(names[i]);
            }
            string joined = string.Join("、", shown.ToArray());
            if (names.Count > max)
            {
                joined += " 等";
            }
            return joined;
        }
    }

    public static class RemoteScanner
    {
        private static readonly string[,] Known =
        {
            { "todesk", "ToDesk" },
            { "sunlogin", "向日葵远程控制" },
            { "awesun", "向日葵远程控制" },
            { "向日葵", "向日葵远程控制" },
            { "anydesk", "AnyDesk" },
            { "teamviewer", "TeamViewer" },
            { "rustdesk", "RustDesk" },
            { "uuyc", "网易UU远程" },
            { "gameviewer", "网易UU远程" },
            { "uu远程", "网易UU远程" },
            { "raylink", "RayLink" },
            { "连连控", "连连控" },
            { "悟空远程", "悟空远程" },
            { "爱思远控", "爱思远控" },
            { "海马云", "海马云" },
            { "parsec", "Parsec" },
            { "moonlight", "Moonlight" },
            { "tightvnc", "TightVNC" },
            { "tvnserver", "TightVNC" },
            { "tvnviewer", "TightVNC" },
            { "ultravnc", "UltraVNC" },
            { "uvnc", "UltraVNC" },
            { "winvnc", "UltraVNC" },
            { "realvnc", "RealVNC" },
            { "vncviewer", "VNC" },
            { "vncserver", "VNC" },
            { "vnc", "VNC" },
            { "splashtop", "Splashtop" },
            { "strwinclt", "Splashtop" },
            { "chromoting", "Chrome Remote Desktop" },
            { "remoting_host", "Chrome Remote Desktop" },
            { "chromeremote", "Chrome Remote Desktop" },
            { "radmin", "Radmin" },
            { "gotohttp", "GoTo Resolve" },
            { "zohoassist", "Zoho Assist" },
            { "screenconnect", "ScreenConnect" },
            { "connectwise", "ScreenConnect" },
            { "meshagent", "MeshCentral" },
            { "meshcentral", "MeshCentral" }
        };

        private static readonly string[] GenericKeywords =
        {
            "uu远程", "远程控制", "远程协助", "远控", "remote access", "remote desktop", "remote control", "remote assistant", "远程桌面"
        };

        private static readonly string[] ExcludeKeywords =
        {
            "unins", "uninstall", "setup", "installer", "update", "updater", "upgrade", "crash", "report", "repair", "卸载", "安装", "更新", "修复"
        };

        private static readonly string[] BuiltinClients = { "mstsc", "msrdc", "rdclient" };

        public static string FriendlyNameFor(string targetPath, string hint)
        {
            string baseLower = Path.GetFileNameWithoutExtension(targetPath ?? string.Empty).ToLowerInvariant();
            string hintLower = (hint ?? string.Empty).ToLowerInvariant();
            for (int i = 0; i < Known.GetLength(0); i++)
            {
                string key = Known[i, 0];
                if (baseLower.Contains(key) || hintLower.Contains(key))
                {
                    return Known[i, 1];
                }
            }
            if (!string.IsNullOrWhiteSpace(hint))
            {
                string name = hint.Trim();
                if (name.EndsWith(" - 快捷方式", StringComparison.OrdinalIgnoreCase))
                {
                    name = name.Substring(0, name.Length - " - 快捷方式".Length).Trim();
                }
                if (name.Length > 0)
                {
                    return name;
                }
            }
            try
            {
                string description = FileVersionInfo.GetVersionInfo(targetPath).FileDescription;
                if (!string.IsNullOrWhiteSpace(description))
                {
                    return description.Trim();
                }
            }
            catch
            {
            }
            return Path.GetFileNameWithoutExtension(targetPath ?? string.Empty);
        }

        public static bool LooksLikeRemote(string targetPath, string displayHint)
        {
            if (string.IsNullOrWhiteSpace(targetPath))
            {
                return false;
            }
            string baseLower = Path.GetFileNameWithoutExtension(targetPath).ToLowerInvariant();
            string hintLower = (displayHint ?? string.Empty).ToLowerInvariant();
            for (int i = 0; i < BuiltinClients.Length; i++)
            {
                if (baseLower == BuiltinClients[i])
                {
                    return false;
                }
            }
            for (int i = 0; i < ExcludeKeywords.Length; i++)
            {
                if (baseLower.Contains(ExcludeKeywords[i]) || hintLower.Contains(ExcludeKeywords[i]))
                {
                    return false;
                }
            }
            for (int i = 0; i < Known.GetLength(0); i++)
            {
                if (baseLower.Contains(Known[i, 0]) || hintLower.Contains(Known[i, 0]))
                {
                    return true;
                }
            }
            for (int i = 0; i < GenericKeywords.Length; i++)
            {
                if (baseLower.Contains(GenericKeywords[i]) || hintLower.Contains(GenericKeywords[i]))
                {
                    return true;
                }
            }
            return false;
        }

        public static ScanResult Scan(IEnumerable<string> existingPaths)
        {
            ScanResult result = new ScanResult();
            HashSet<string> existing = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (existingPaths != null)
            {
                foreach (string path in existingPaths)
                {
                    if (string.IsNullOrWhiteSpace(path))
                    {
                        continue;
                    }
                    try
                    {
                        existing.Add(Path.GetFullPath(path));
                    }
                    catch
                    {
                    }
                }
            }
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            object shell = ShortcutResolver.CreateShell();
            int[] counts = new int[] { 0, 0 };
            try
            {
                string userDesktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                string publicDesktop = Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory);
                bool anyRoot = false;
                if (!string.IsNullOrWhiteSpace(userDesktop) && Directory.Exists(userDesktop))
                {
                    anyRoot = true;
                    ScanDirectory(userDesktop, "用户桌面", 0, result, existing, seen, shell, counts);
                }
                if (!string.IsNullOrWhiteSpace(publicDesktop) && Directory.Exists(publicDesktop) &&
                    !string.Equals(userDesktop, publicDesktop, StringComparison.OrdinalIgnoreCase))
                {
                    anyRoot = true;
                    ScanDirectory(publicDesktop, "公共桌面", 0, result, existing, seen, shell, counts);
                }
                if (!anyRoot)
                {
                    result.Error = "未找到桌面目录，请确认当前 Windows 用户已完成桌面初始化。";
                }
            }
            catch (Exception ex)
            {
                result.Error = "扫描桌面时出错：" + ex.Message;
            }
            finally
            {
                if (shell != null && Marshal.IsComObject(shell))
                {
                    try { Marshal.ReleaseComObject(shell); } catch { }
                }
            }
            result.Items.Sort(delegate(ScanCandidate a, ScanCandidate b)
            {
                int byName = string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
                if (byName != 0)
                {
                    return byName;
                }
                return string.Compare(a.Path, b.Path, StringComparison.OrdinalIgnoreCase);
            });
            return result;
        }

        private static void ScanDirectory(string directory, string source, int depth, ScanResult result,
            HashSet<string> existing, HashSet<string> seen, object shell, int[] counts)
        {
            if (depth > 3 || counts[0] > 6000)
            {
                return;
            }
            string[] files;
            try
            {
                files = Directory.GetFiles(directory);
            }
            catch
            {
                return;
            }
            foreach (string file in files)
            {
                if (counts[0] > 6000)
                {
                    return;
                }
                counts[0]++;
                string ext = Path.GetExtension(file).ToLowerInvariant();
                if (ext == ".lnk")
                {
                    result.ShortcutCount++;
                    if (counts[1] >= 1200)
                    {
                        continue;
                    }
                    counts[1]++;
                    string target = ShortcutResolver.Resolve(shell, file);
                    if (string.IsNullOrWhiteSpace(target) || !target.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }
                    if (!File.Exists(target))
                    {
                        continue;
                    }
                    string hint = Path.GetFileNameWithoutExtension(file);
                    if (!LooksLikeRemote(target, hint))
                    {
                        continue;
                    }
                    AddCandidate(target, hint, source, result, existing, seen);
                }
                else if (ext == ".exe")
                {
                    result.ExeCount++;
                    string hint = null;
                    if (!LooksLikeRemote(file, hint))
                    {
                        continue;
                    }
                    AddCandidate(file, null, source, result, existing, seen);
                }
            }

            if (depth >= 3)
            {
                return;
            }
            string[] dirs;
            try
            {
                dirs = Directory.GetDirectories(directory);
            }
            catch
            {
                return;
            }
            foreach (string sub in dirs)
            {
                if (counts[0] > 6000)
                {
                    return;
                }
                try
                {
                    FileAttributes attrs = File.GetAttributes(sub);
                    if ((attrs & FileAttributes.ReparsePoint) != 0 || (attrs & FileAttributes.System) != 0)
                    {
                        continue;
                    }
                    string name = Path.GetFileName(sub);
                    if (name.StartsWith(".") || string.Equals(name, "node_modules", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(name, "__pycache__", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }
                }
                catch
                {
                    continue;
                }
                ScanDirectory(sub, source, depth + 1, result, existing, seen, shell, counts);
            }
        }

        private static void AddCandidate(string target, string hint, string source, ScanResult result,
            HashSet<string> existing, HashSet<string> seen)
        {
            string fullPath;
            try
            {
                fullPath = Path.GetFullPath(target);
            }
            catch
            {
                return;
            }
            if (!seen.Add(fullPath))
            {
                return;
            }
            ScanCandidate candidate = new ScanCandidate();
            candidate.Path = fullPath;
            candidate.Name = FriendlyNameFor(fullPath, hint);
            candidate.Source = source;
            candidate.AlreadyAdded = existing.Contains(fullPath);
            result.Items.Add(candidate);
        }
    }
}
