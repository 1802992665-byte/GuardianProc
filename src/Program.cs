using System;
using System.Threading;
using System.Windows.Forms;

namespace RemoteGuard
{
    internal static class Program
    {
        private const string MutexName = "Local\\GuardianProc.SingleInstance";
        private const string ShowEventName = "Local\\GuardianProc.ShowEvent";

        [STAThread]
        private static void Main(string[] args)
        {
            bool createdNew;
            using (Mutex mutex = new Mutex(true, MutexName, out createdNew))
            {
                if (!createdNew)
                {
                    SignalExistingInstance();
                    return;
                }

                using (EventWaitHandle showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ShowEventName))
                {
                    Application.EnableVisualStyles();
                    Application.SetCompatibleTextRenderingDefault(false);

                    AppPaths.MigrateLegacyDataIfNeeded();
                    string warning;
                    AppConfig config = ConfigStore.Load(out warning);
                    LogStore logs = new LogStore();

                    bool autoStarted = false;
                    if (args != null)
                    {
                        autoStarted = Array.IndexOf(args, "--autostart") >= 0 || Array.IndexOf(args, "--minimized") >= 0;
                    }

                    Application.ThreadException += delegate(object sender, ThreadExceptionEventArgs e)
                    {
                        try
                        {
                            logs.Add(LogLevel.Error, "界面异常：" + e.Exception.Message);
                        }
                        catch
                        {
                        }
                        MessageBox.Show("程序遇到未预期的错误：\n" + e.Exception.Message + "\n\n守护定时器会继续运行。",
                            "GuardianProc", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    };
                    Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);

                    using (MainForm form = new MainForm(config, logs, warning, showEvent, autoStarted))
                    {
                        Application.Run(form);
                    }
                }
            }
        }

        private static void SignalExistingInstance()
        {
            try
            {
                using (EventWaitHandle existing = EventWaitHandle.OpenExisting(ShowEventName))
                {
                    existing.Set();
                }
            }
            catch
            {
            }
        }
    }
}
