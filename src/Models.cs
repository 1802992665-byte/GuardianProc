using System;
using System.Collections.Generic;

namespace RemoteGuard
{
    public enum ButtonKind
    {
        Primary,
        Outline,
        Soft,
        Ghost,
        DangerOutline,
        DangerSoft,
        Hero,
        Chip,
        ChipActive
    }

    public enum Glyph
    {
        None,
        Plus,
        Scan,
        Refresh,
        Folder,
        Copy,
        Trash,
        Play,
        Close,
        Check,
        Minimize,
        Shield,
        Clock,
        Power,
        Apps,
        Info,
        Exit,
        Logs,
        Settings,
        ArrowRight,
        Search
    }

    public enum LogLevel
    {
        Info,
        Success,
        Warn,
        Error
    }

    public enum PageId
    {
        Dashboard = 0,
        Software = 1,
        Logs = 2,
        Settings = 3,
        Details = 4
    }

    public enum CheckOutcome
    {
        NoApps,
        NoEnabledApps,
        SomeRunning,
        LaunchedAll
    }

    public class WatchedApp
    {
        public string Name { get; set; }
        public string Path { get; set; }
        public bool Disabled { get; set; }

        public WatchedApp()
        {
            Name = string.Empty;
            Path = string.Empty;
            Disabled = false;
        }

        public WatchedApp(string name, string path)
            : this(name, path, false)
        {
        }

        public WatchedApp(string name, string path, bool disabled)
        {
            Name = name ?? string.Empty;
            Path = path ?? string.Empty;
            Disabled = disabled;
        }
    }

    public class AppConfig
    {
        public int IdleMinutes { get; set; }
        public bool GuardEnabled { get; set; }
        public bool LaunchOnStartup { get; set; }
        public bool StartMinimized { get; set; }
        public bool DarkMode { get; set; }
        public List<WatchedApp> Apps { get; set; }

        public AppConfig()
        {
            IdleMinutes = 15;
            GuardEnabled = true;
            LaunchOnStartup = true;
            StartMinimized = true;
            DarkMode = false;
            Apps = new List<WatchedApp>();
        }
    }

    public class LogEntry
    {
        public DateTime Time { get; set; }
        public LogLevel Level { get; set; }
        public string Message { get; set; }

        public LogEntry(DateTime time, LogLevel level, string message)
        {
            Time = time;
            Level = level;
            Message = message ?? string.Empty;
        }
    }

    public class CheckResult
    {
        public CheckOutcome Outcome { get; set; }
        public int RunningCount { get; set; }
        public int TotalCount { get; set; }
        public int EnabledCount { get; set; }
        public int LaunchedCount { get; set; }
        public int FailedCount { get; set; }
        public List<string> RunningNames { get; set; }
        public string Trigger { get; set; }

        public CheckResult()
        {
            RunningNames = new List<string>();
            Trigger = string.Empty;
        }
    }

    public class ScanCandidate
    {
        public string Name { get; set; }
        public string Path { get; set; }
        public string Source { get; set; }
        public bool AlreadyAdded { get; set; }
        public bool Selected { get; set; }
    }

    public class ScanResult
    {
        public List<ScanCandidate> Items { get; set; }
        public int ShortcutCount { get; set; }
        public int ExeCount { get; set; }
        public string Error { get; set; }

        public ScanResult()
        {
            Items = new List<ScanCandidate>();
            Error = string.Empty;
        }
    }
}
