using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace RemoteGuard
{
    public class MainForm : Form
    {
        private readonly AppConfig _config;
        private readonly LogStore _logs;
        private readonly GuardEngine _engine;
        private readonly EventWaitHandle _showEvent;
        private readonly string _startupWarning;
        private readonly Icon _appIcon;
        private readonly ToolTip _toolTip;

        private readonly string[] _pageTitles =
        {
            "守护中心", "远控软件", "运行日志", "偏好设置", "详情"
        };

        private readonly string[] _pageSubtitles =
        {
            "无操作时自动检查，确保远控软件始终在线",
            "拖入程序或扫描桌面，建立你的守护清单",
            "查看每一次自动检查与拉起记录",
            "自定义触发间隔、开机启动与后台行为",
            "它是做什么的"
        };

        private HeaderBar _header;
        private Sidebar _sidebar;
        private Panel _contentHost;
        private Panel[] _pages;
        private Panel _dashboardPage;
        private Panel _softwarePage;
        private Panel _logsPage;
        private Panel _settingsPage;
        private Panel _detailsPage;
        private Toast _toast;

        private HeroPanel _hero;
        private StatCard _statApps;
        private StatCard _statIdle;
        private StatCard _statStart;
        private Label _ruleTitle;
        private Label _ruleHint;
        private Label _softwareTitle;
        private Label _softwareTopLabel;
        private Label _softwareTopHint;
        private Label _swListTitle;
        private Label _swListHint;
        private CardPanel _ruleCard;
        private SettingRow _ruleRow;
        private RoundedButton _manageButton;
        private QuickListPanel _quickList;

        private RoundedButton _scanButton;
        private RoundedButton _addButton;
        private DropZone _dropZone;
        private VerticalStackPanel _softwareList;
        private EmptyStatePanel _softwareEmpty;
        private readonly List<WatchedRow> _softwareRows = new List<WatchedRow>();

        private Label _logSummary;
        private RoundedButton _copyLogsButton;
        private RoundedButton _clearLogsButton;
        private CardPanel _logCard;
        private RichTextBox _logBox;

        private CardPanel _triggerCard;
        private CardPanel _startupCard;
        private CardPanel _maintCard;
        private CardPanel _tipCard;
        private Label _trigTitle;
        private Label _trigDesc;
        private Label _idleUnit;
        private Label _trigHint;
        private MinuteStepper _stepper;
        private RoundedButton[] _presetButtons;
        private readonly int[] _presetValues = { 5, 15, 30, 60 };
        private Label _startupTitle;
        private Label _maintTitle;
        private Label _configRowTitle;
        private Label _configPathLabel;
        private Label _resetTitle;
        private Label _resetDesc;
        private Label _tipTitle;
        private Label _tipDesc;
        private SettingRow _rowAutoStart;
        private SettingRow _rowStartMin;
        private SettingRow _rowCloseTray;
        private RoundedButton _openConfigButton;
        private RoundedButton _resetButton;

        private CardPanel _detailsHeroCard;
        private CardPanel _detailsWhatCard;
        private Label _detailsTitle;
        private Label _detailsTagline;
        private Label _detailsDesc;
        private Label _detailsWhatTitle;
        private Label _detailsBullet1;
        private Label _detailsBullet2;
        private Label _detailsBullet3;
        private Label _detailsBullet4;
        private Label _detailsBullet5;
        private Label _detailsVersion;
        private RoundedButton _detailsOpenButton;

        private NotifyIcon _trayIcon;
        private ContextMenuStrip _trayMenu;
        private ToolStripMenuItem _trayOpenItem;
        private ToolStripMenuItem _trayCheckItem;
        private ToolStripMenuItem _trayGuardItem;
        private ToolStripMenuItem _trayAutoStartItem;
        private ToolStripMenuItem _trayExitItem;
        private System.Windows.Forms.Timer _timer;

        private int _activePage;
        private bool _isExiting;
        private bool _checking;
        private bool _rowsRebuildPending;
        private bool _themeAnimating;
        private ThemeRevealOverlay _themeOverlay;
        private bool _shownOnce;
        private bool _logsBound;
        private Thread _showThread;
        private bool _startHidden;

        private HashSet<string> _runningNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private int _enabledCount;
        private int _runningCount;
        private double _idleSeconds;
        private bool _hasLastCheck;
        private DateTime _lastCheckLocal;
        private DateTime _lastStatusRefreshUtc = DateTime.MinValue;
        private string _lastStatusKey = string.Empty;
        private string _lastTrayText = string.Empty;

        public MainForm(AppConfig config, LogStore logs, string startupWarning, EventWaitHandle showEvent, bool autoStarted)
        {
            _config = config ?? new AppConfig();
            _logs = logs ?? new LogStore();
            _showEvent = showEvent;
            _startHidden = autoStarted;
            _startupWarning = startupWarning;
            _config = ConfigStore.Normalize(_config);
            Theme.SetDark(_config.DarkMode);

            ReconcileAutoStartOnStartup();

            _engine = new GuardEngine(_config, _logs);
            _appIcon = LoadAppIcon();
            _toolTip = new ToolTip();
            _toolTip.AutoPopDelay = 9000;
            _toolTip.InitialDelay = 450;
            _toolTip.ReshowDelay = 120;
            _toolTip.ShowAlways = true;

            InitializeForm();
            BuildUi();
            if (Math.Abs(Ui.Scale - 1f) > 0.0001f)
            {
                Scale(new SizeF(Ui.Scale, Ui.Scale));
            }
            MinimumSize = Size;
            MaximumSize = Size;
            InitializeTray();
            InitializeTimer();
            AttachPageLayoutHandlers();
            RebuildSoftwareRows();
            LayoutChildren();

            RefreshRunningUi(true);
            UpdateStateUi();
            AddStartupLogs();
        }

        private void InitializeForm()
        {
            Text = "GuardianProc";
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Theme.Bg;
            Font = Theme.FBody;
            AutoScaleMode = AutoScaleMode.None;
            DoubleBuffered = true;
            ShowInTaskbar = true;
            KeyPreview = true;
            MaximizeBox = false;
            MinimizeBox = false;

            try
            {
                using (Graphics dg = Graphics.FromHwnd(IntPtr.Zero))
                {
                    Ui.Scale = Math.Max(1f, Math.Min(3f, dg.DpiX / 96f));
                }
            }
            catch
            {
                Ui.Scale = 1f;
            }
            if (_appIcon != null)
            {
                Icon = _appIcon;
            }

            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            int maxDesignWidth = (int)Math.Floor((wa.Width - Ui.SI(24f)) / Ui.Scale);
            int maxDesignHeight = (int)Math.Floor((wa.Height - Ui.SI(24f)) / Ui.Scale);
            int width = Math.Min(1160, Math.Max(1000, maxDesignWidth));
            int height = Math.Min(744, Math.Max(680, maxDesignHeight));
            if (maxDesignWidth < 1000)
            {
                width = Math.Max(760, maxDesignWidth);
            }
            if (maxDesignHeight < 680)
            {
                height = Math.Max(560, maxDesignHeight);
            }
            Size = new Size(width, height);
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ClassStyle |= 0x20000;
                return cp;
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            UpdateFormRegion();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            UpdateFormRegion();
        }

        private void UpdateFormRegion()
        {
            if (Width <= 0 || Height <= 0)
            {
                return;
            }
            Region old = Region;
            // 用圆角区域裁切整个窗口。
            using (GraphicsPath path = Ui.RoundedPath(new RectangleF(0f, 0f, Width, Height), 16f * Ui.Scale))
            {
                Region = new Region(path);
            }
            if (old != null)
            {
                old.Dispose();
            }
        }

        private Icon LoadAppIcon()
        {
            try
            {
                Assembly assembly = Assembly.GetExecutingAssembly();
                string[] names = assembly.GetManifestResourceNames();
                string resourceName = null;
                for (int i = 0; i < names.Length; i++)
                {
                    if (names[i].EndsWith("app.ico", StringComparison.OrdinalIgnoreCase))
                    {
                        resourceName = names[i];
                        break;
                    }
                }
                if (resourceName != null)
                {
                    using (Stream stream = assembly.GetManifestResourceStream(resourceName))
                    using (Icon icon = new Icon(stream))
                    {
                        return (Icon)icon.Clone();
                    }
                }
            }
            catch
            {
            }
            try
            {
                Icon extracted = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
                if (extracted != null)
                {
                    return (Icon)extracted.Clone();
                }
            }
            catch
            {
            }
            return (Icon)SystemIcons.Application.Clone();
        }

        private static Panel CreatePage()
        {
            Panel page = new Panel();
            page.BackColor = Theme.Bg;
            page.Padding = new Padding(0);
            page.Margin = new Padding(0);
            page.Dock = DockStyle.Fill;
            return page;
        }

        private static Label MakeLabel(string text, Font font, Color foreColor, ContentAlignment align, Color backColor)
        {
            Label label = new Label();
            label.AutoSize = false;
            label.Text = text;
            label.Font = font;
            label.ForeColor = foreColor;
            label.BackColor = backColor;
            label.TextAlign = align;
            label.AutoEllipsis = true;
            label.UseMnemonic = false;
            return label;
        }

        private static Label MakeParagraph(string text, Font font, Color foreColor, Color backColor)
        {
            Label label = new Label();
            label.AutoSize = false;
            label.Text = text;
            label.Font = font;
            label.ForeColor = foreColor;
            label.BackColor = backColor;
            label.TextAlign = ContentAlignment.TopLeft;
            label.AutoEllipsis = false;
            label.UseMnemonic = false;
            return label;
        }

        private void BuildUi()
        {
            _sidebar = new Sidebar();
            _sidebar.NavRequested += ShowPage;

            _header = new HeaderBar();
            _header.SetPage(_pageTitles[0], _pageSubtitles[0]);
            _header.CheckRequested += delegate { ManualCheck("手动检查", false); };
            _header.MinimizeClicked += delegate { WindowState = FormWindowState.Minimized; };
            _header.ThemeButton.SetDarkImmediate(_config.DarkMode);
            _header.ThemeButton.ToggleRequested += delegate { ToggleTheme(); };
            _toolTip.SetToolTip(_header.ThemeButton, _config.DarkMode ? "切换到浅色模式" : "切换到深色模式");

            _contentHost = new Panel();
            _contentHost.BackColor = Theme.Bg;
            _contentHost.Margin = new Padding(0);
            _contentHost.Padding = new Padding(0);

            _pages = new Panel[5];
            _dashboardPage = CreatePage();
            _softwarePage = CreatePage();
            _logsPage = CreatePage();
            _settingsPage = CreatePage();
            _detailsPage = CreatePage();
            _pages[0] = _dashboardPage;
            _pages[1] = _softwarePage;
            _pages[2] = _logsPage;
            _pages[3] = _settingsPage;
            _pages[4] = _detailsPage;

            BuildDashboardPage(_dashboardPage);
            BuildSoftwarePage(_softwarePage);
            BuildLogsPage(_logsPage);
            BuildSettingsPage(_settingsPage);
            BuildDetailsPage(_detailsPage);

            for (int i = 0; i < _pages.Length; i++)
            {
                _pages[i].Visible = (i == 0);
                _contentHost.Controls.Add(_pages[i]);
            }

            Controls.Add(_sidebar);
            Controls.Add(_header);
            Controls.Add(_contentHost);

            _toast = new Toast();
            Controls.Add(_toast);
        }

        private void AttachPageLayoutHandlers()
        {
            _pages[0].Resize += delegate { LayoutDashboard(); };
            _pages[1].Resize += delegate { LayoutSoftware(); };
            _pages[2].Resize += delegate { LayoutLogs(); };
            _pages[3].Resize += delegate { LayoutSettings(); };
            _pages[4].Resize += delegate { LayoutDetails(); };
        }

        private void BuildDashboardPage(Panel page)
        {
            _hero = new HeroPanel();
            page.Controls.Add(_hero);

            _statApps = new StatCard("已守护软件", Glyph.Apps, Theme.Accent, "0 个", "运行中 0 个", Theme.Text, Theme.Muted);
            _statIdle = new StatCard("无操作触发", Glyph.Clock, Color.FromArgb(14, 165, 164), "15 分钟", "当前已无操作 00:00", Theme.Text, Theme.Secondary);
            _statStart = new StatCard("开机自启动", Glyph.Power, Color.FromArgb(124, 92, 252), "未开启", "登录 Windows 后后台启动", Theme.Text, Theme.Secondary);
            page.Controls.Add(_statApps);
            page.Controls.Add(_statIdle);
            page.Controls.Add(_statStart);

            _ruleTitle = MakeLabel("守护规则", Theme.FSectionTitle, Theme.Text, ContentAlignment.MiddleLeft, Theme.Bg);
            _ruleHint = MakeLabel("仅检查已启用软件；全部未运行时同时拉起", Theme.FSmall, Theme.Muted, ContentAlignment.MiddleRight, Theme.Bg);
            page.Controls.Add(_ruleTitle);
            page.Controls.Add(_ruleHint);

            _ruleCard = new CardPanel();
            _ruleCard.CornerRadius = 14;
            _ruleRow = new SettingRow("启用自动守护", "只检查已启用软件；全部未运行时同时拉起全部已启用软件。", true, null, _config.GuardEnabled);
            _ruleRow.ToggleChanged += delegate { SetGuardEnabled(_ruleRow.Checked); };
            _ruleCard.Controls.Add(_ruleRow);
            page.Controls.Add(_ruleCard);

            _softwareTitle = MakeLabel("我的远控软件", Theme.FSectionTitle, Theme.Text, ContentAlignment.MiddleLeft, Theme.Bg);
            _manageButton = new RoundedButton();
            _manageButton.Kind = ButtonKind.Ghost;
            _manageButton.Font = Theme.FButtonSmall;
            _manageButton.Text = "管理全部";
            _manageButton.Size = new Size(92, 30);
            _manageButton.Click += delegate { ShowPage((int)PageId.Software); };
            page.Controls.Add(_softwareTitle);
            page.Controls.Add(_manageButton);

            _quickList = new QuickListPanel();
            _quickList.ManageRequested += delegate { ShowPage((int)PageId.Software); };
            page.Controls.Add(_quickList);
        }

        private void BuildSoftwarePage(Panel page)
        {
            _softwareTopLabel = MakeLabel("软件库", Theme.FCardTitle, Theme.Text, ContentAlignment.MiddleLeft, Theme.Bg);
            _softwareTopHint = MakeLabel("仅守护已启用的软件；全部未运行时才会被同时拉起", Theme.FSmall, Theme.Secondary, ContentAlignment.MiddleLeft, Theme.Bg);

            _scanButton = new RoundedButton();
            _scanButton.Kind = ButtonKind.Primary;
            _scanButton.Glyph = Glyph.Scan;
            _scanButton.Text = "自动扫描桌面";
            _scanButton.Size = new Size(134, 36);
            _scanButton.Click += delegate { ScanDesktop(); };

            _addButton = new RoundedButton();
            _addButton.Kind = ButtonKind.Outline;
            _addButton.Glyph = Glyph.Plus;
            _addButton.Text = "手动添加";
            _addButton.Size = new Size(110, 36);
            _addButton.Click += delegate { BrowseForApps(); };

            _dropZone = new DropZone();
            _dropZone.BrowseRequested += delegate { BrowseForApps(); };
            _dropZone.FilesDropped += delegate(string[] files) { AddPaths(files, true); };

            _swListTitle = MakeLabel("已守护软件（0）", Theme.FSectionTitle, Theme.Text, ContentAlignment.MiddleLeft, Theme.Bg);
            _swListHint = MakeLabel("进程状态每 2 秒自动刷新 · 支持拖入 .exe / .lnk", Theme.FSmall, Theme.Muted, ContentAlignment.MiddleRight, Theme.Bg);

            _softwareEmpty = new EmptyStatePanel(
                "守护清单还是空的",
                "点击上方「自动扫描桌面」或「手动添加」，也可以直接把 .exe 拖进窗口。",
                "程序不会被复制，守护时会直接从原位置启动。",
                false);
            _softwareEmpty.BackColor = Theme.Bg;
            _softwareEmpty.Visible = false;

            _softwareList = new VerticalStackPanel();
            _softwareList.BackColor = Theme.Bg;
            _softwareList.Padding = new Padding(0, 2, 0, 4);

            page.Controls.Add(_softwareTopLabel);
            page.Controls.Add(_softwareTopHint);
            page.Controls.Add(_scanButton);
            page.Controls.Add(_addButton);
            page.Controls.Add(_dropZone);
            page.Controls.Add(_swListTitle);
            page.Controls.Add(_swListHint);
            page.Controls.Add(_softwareList);
            page.Controls.Add(_softwareEmpty);

            WireDrop(page);
        }

        private void BuildLogsPage(Panel page)
        {
            _logSummary = MakeLabel("本次运行 · 最近 300 条事件", Theme.FSmall, Theme.Secondary, ContentAlignment.MiddleLeft, Theme.Bg);

            _copyLogsButton = new RoundedButton();
            _copyLogsButton.Kind = ButtonKind.Outline;
            _copyLogsButton.Font = Theme.FButtonSmall;
            _copyLogsButton.Glyph = Glyph.Copy;
            _copyLogsButton.Text = "复制日志";
            _copyLogsButton.Size = new Size(104, 34);
            _copyLogsButton.Click += delegate { CopyLogs(); };

            _clearLogsButton = new RoundedButton();
            _clearLogsButton.Kind = ButtonKind.DangerOutline;
            _clearLogsButton.Font = Theme.FButtonSmall;
            _clearLogsButton.Glyph = Glyph.Trash;
            _clearLogsButton.Text = "清空日志";
            _clearLogsButton.Size = new Size(104, 34);
            _clearLogsButton.Click += delegate { ClearLogs(); };

            _logCard = new CardPanel();
            _logCard.Padding = new Padding(12, 10, 6, 10);
            _logCard.CornerRadius = 14;

            _logBox = new RichTextBox();
            _logBox.Dock = DockStyle.Fill;
            _logBox.BorderStyle = BorderStyle.None;
            _logBox.BackColor = Theme.Card;
            _logBox.ForeColor = Theme.Text;
            _logBox.Font = Theme.FLog;
            _logBox.ReadOnly = true;
            _logBox.DetectUrls = false;
            _logBox.WordWrap = true;
            _logBox.ScrollBars = RichTextBoxScrollBars.Vertical;
            _logBox.ShortcutsEnabled = true;
            _logBox.HideSelection = false;
            _logBox.TabStop = true;
            _logCard.Controls.Add(_logBox);

            page.Controls.Add(_logSummary);
            page.Controls.Add(_copyLogsButton);
            page.Controls.Add(_clearLogsButton);
            page.Controls.Add(_logCard);
        }

        private void BuildSettingsPage(Panel page)
        {
            _triggerCard = new CardPanel();
            _startupCard = new CardPanel();
            _maintCard = new CardPanel();
            _tipCard = new CardPanel();
            Color tipFill = Theme.TipBg;
            Color tipBorder = Theme.TipBorder;
            _tipCard.BackColor = tipFill;
            _tipCard.BorderColor = tipBorder;

            _trigTitle = MakeLabel("触发条件", Theme.FCardTitle, Theme.Text, ContentAlignment.MiddleLeft, Theme.Card);
            _trigDesc = MakeLabel("当电脑连续无操作达到该时长后自动检查；若所有已启用软件都未运行，则同时全部拉起。", Theme.FSmall, Theme.Secondary, ContentAlignment.MiddleLeft, Theme.Card);
            _stepper = new MinuteStepper();
            _stepper.SetValueSilent(_config.IdleMinutes);
            _stepper.ValueChanged += IdleMinutesChanged;
            _idleUnit = MakeLabel("分钟", Theme.FBody, Theme.Secondary, ContentAlignment.MiddleLeft, Theme.Card);
            _trigHint = MakeLabel("范围 1–1440 分钟 · 修改后自动保存", Theme.FSmall, Theme.Muted, ContentAlignment.MiddleRight, Theme.Card);
            _presetButtons = new RoundedButton[_presetValues.Length];
            for (int i = 0; i < _presetValues.Length; i++)
            {
                RoundedButton preset = new RoundedButton();
                preset.Kind = ButtonKind.Chip;
                preset.Font = Theme.FButtonSmall;
                preset.Text = _presetValues[i] + " 分钟";
                preset.Size = new Size(64, 30);
                preset.Tag = _presetValues[i];
                preset.Click += delegate(object sender, EventArgs e)
                {
                    RoundedButton button = sender as RoundedButton;
                    if (button != null && button.Tag is int)
                    {
                        _stepper.Value = (int)button.Tag;
                    }
                };
                _presetButtons[i] = preset;
            }
            _triggerCard.Controls.Add(_trigTitle);
            _triggerCard.Controls.Add(_trigDesc);
            _triggerCard.Controls.Add(_stepper);
            _triggerCard.Controls.Add(_idleUnit);
            _triggerCard.Controls.Add(_trigHint);
            for (int i = 0; i < _presetButtons.Length; i++)
            {
                _triggerCard.Controls.Add(_presetButtons[i]);
            }

            _startupTitle = MakeLabel("启动与后台", Theme.FCardTitle, Theme.Text, ContentAlignment.MiddleLeft, Theme.Card);
            _rowAutoStart = new SettingRow("开机自动启动", "登录 Windows 后自动启动，并在系统托盘静默运行。", true, null, _config.LaunchOnStartup);
            _rowAutoStart.ToggleChanged += delegate { TrySetAutoStart(_rowAutoStart.Checked, false); };
            _rowStartMin = new SettingRow("开机自启时静默启动", "随 Windows 启动时只在托盘显示图标，不弹出主窗口。", false, "始终开启", false);
            _rowCloseTray = new SettingRow("关闭窗口时隐藏到托盘", "点击窗口关闭按钮不会退出，自动守护会继续在后台运行。", false, "始终开启", false);
            _startupCard.Controls.Add(_startupTitle);
            _startupCard.Controls.Add(_rowAutoStart);
            _startupCard.Controls.Add(_rowStartMin);
            _startupCard.Controls.Add(_rowCloseTray);

            _maintTitle = MakeLabel("配置与维护", Theme.FCardTitle, Theme.Text, ContentAlignment.MiddleLeft, Theme.Card);
            _configRowTitle = MakeLabel("配置文件与日志目录", Theme.FBodyBold, Theme.Text, ContentAlignment.MiddleLeft, Theme.Card);
            _configPathLabel = MakeLabel(AppPaths.ConfigPath, Theme.FSmall, Theme.Secondary, ContentAlignment.MiddleLeft, Theme.Card);
            _openConfigButton = new RoundedButton();
            _openConfigButton.Kind = ButtonKind.Outline;
            _openConfigButton.Font = Theme.FButtonSmall;
            _openConfigButton.Glyph = Glyph.Folder;
            _openConfigButton.Text = "打开目录";
            _openConfigButton.Size = new Size(104, 34);
            _openConfigButton.Click += delegate { OpenDataDirectory(); };
            _resetTitle = MakeLabel("恢复默认规则", Theme.FBodyBold, Theme.Text, ContentAlignment.MiddleLeft, Theme.Card);
            _resetDesc = MakeLabel("触发间隔恢复为 15 分钟并启用自动守护，不删除已添加的软件。", Theme.FSmall, Theme.Secondary, ContentAlignment.MiddleLeft, Theme.Card);
            _resetButton = new RoundedButton();
            _resetButton.Kind = ButtonKind.Outline;
            _resetButton.Font = Theme.FButtonSmall;
            _resetButton.Text = "恢复默认";
            _resetButton.Size = new Size(96, 34);
            _resetButton.Click += delegate { ResetDefaults(); };
            _maintCard.Controls.Add(_maintTitle);
            _maintCard.Controls.Add(_configRowTitle);
            _maintCard.Controls.Add(_configPathLabel);
            _maintCard.Controls.Add(_openConfigButton);
            _maintCard.Controls.Add(_resetTitle);
            _maintCard.Controls.Add(_resetDesc);
            _maintCard.Controls.Add(_resetButton);

            _tipTitle = MakeLabel("设置自动保存并立即生效", Theme.FBodyBold, Theme.TipTitle, ContentAlignment.MiddleLeft, tipFill);
            _tipDesc = MakeLabel("配置文件位于当前用户目录，不影响其他 Windows 账户；退出程序请使用托盘菜单中的「退出程序」。", Theme.FSmall, Theme.TipText, ContentAlignment.MiddleLeft, tipFill);
            _tipCard.Controls.Add(_tipTitle);
            _tipCard.Controls.Add(_tipDesc);
            _tipCard.Paint += delegate(object sender, PaintEventArgs pe)
            {
                Control c = sender as Control;
                if (c == null)
                {
                    return;
                }
                Graphics g = pe.Graphics;
                GraphicsState state = g.Save();
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.ScaleTransform(Ui.Scale, Ui.Scale);
                Ui.DrawGlyph(g, Glyph.Info, new RectangleF(18f, (c.Height / Ui.Scale - 22f) / 2f, 22f, 22f), Theme.Green, 1.9f);
                g.Restore(state);
            };

            page.Controls.Add(_triggerCard);
            page.Controls.Add(_startupCard);
            page.Controls.Add(_maintCard);
            page.Controls.Add(_tipCard);
        }

        private void BuildDetailsPage(Panel page)
        {
            _detailsHeroCard = new CardPanel();
            _detailsHeroCard.CornerRadius = 16;
            _detailsTitle = MakeLabel("GuardianProc", Theme.FBrandTitle, Theme.Text, ContentAlignment.MiddleLeft, Theme.Card);
            _detailsTagline = MakeLabel("电脑闲置时，把没在运行的远控软件重新打开", Theme.FBodyBold, Theme.AccentDark, ContentAlignment.MiddleLeft, Theme.Card);
            _detailsDesc = MakeParagraph(
                "GuardianProc 是一个放在后台运行的小工具：电脑连续无操作达到设定时间后，它会检查已启用的远控软件。有一个在运行就不动，一个都没运行，才把它们全部启动。",
                Theme.FBody, Theme.Secondary, Theme.Card);
            _detailsHeroCard.Controls.Add(_detailsTitle);
            _detailsHeroCard.Controls.Add(_detailsTagline);
            _detailsHeroCard.Controls.Add(_detailsDesc);
            _detailsHeroCard.Paint += delegate(object sender, PaintEventArgs pe)
            {
                Graphics g = pe.Graphics;
                GraphicsState state = g.Save();
                float w, h;
                Ui.BeginPaint(g, _detailsHeroCard, out w, out h);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                Ui.DrawBrandMark(g, new RectangleF(24f, 24f, 60f, 60f), 18f);
                if (w > 160f)
                {
                    Ui.FillRound(g, new RectangleF(w - 132f, 24f, 106f, 26f), 13f, Theme.AccentSoft);
                    Ui.DrawText(g, "v1.0  ·  Windows", Theme.FTinyBold, Theme.AccentDark,
                        new RectangleF(w - 132f, 24f, 106f, 26f), StringAlignment.Center, StringAlignment.Center, false, false);
                }
                g.Restore(state);
            };

            _detailsWhatCard = new CardPanel();
            _detailsWhatTitle = MakeLabel("它是做什么的", Theme.FCardTitle, Theme.Text, ContentAlignment.MiddleLeft, Theme.Card);
            _detailsBullet1 = MakeLabel("•  电脑连续无操作达到设定时间后，检查已启用的远控软件", Theme.FBody, Theme.Text, ContentAlignment.MiddleLeft, Theme.Card);
            _detailsBullet2 = MakeLabel("•  只要有一个已启用的软件在运行，就不做任何事", Theme.FBody, Theme.Text, ContentAlignment.MiddleLeft, Theme.Card);
            _detailsBullet3 = MakeLabel("•  一个都没运行，才把已启用的软件全部启动", Theme.FBody, Theme.Text, ContentAlignment.MiddleLeft, Theme.Card);
            _detailsBullet4 = MakeLabel("•  被禁用的软件不参与检查，也不会被自动拉起", Theme.FBody, Theme.Text, ContentAlignment.MiddleLeft, Theme.Card);
            _detailsBullet5 = MakeLabel("•  关闭主窗口后程序留在托盘，检查照常进行", Theme.FBody, Theme.Text, ContentAlignment.MiddleLeft, Theme.Card);
            _detailsWhatCard.Controls.Add(_detailsWhatTitle);
            _detailsWhatCard.Controls.Add(_detailsBullet1);
            _detailsWhatCard.Controls.Add(_detailsBullet2);
            _detailsWhatCard.Controls.Add(_detailsBullet3);
            _detailsWhatCard.Controls.Add(_detailsBullet4);
            _detailsWhatCard.Controls.Add(_detailsBullet5);

            _detailsVersion = MakeLabel("GuardianProc  v1.0  ·  作者博客：www.yuhouyu.top", Theme.FSmall, Theme.Secondary, ContentAlignment.MiddleLeft, Theme.Bg);
            _detailsOpenButton = new RoundedButton();
            _detailsOpenButton.Kind = ButtonKind.Outline;
            _detailsOpenButton.Font = Theme.FButtonSmall;
            _detailsOpenButton.Glyph = Glyph.Folder;
            _detailsOpenButton.Text = "打开配置目录";
            _detailsOpenButton.Size = new Size(128, 34);
            _detailsOpenButton.Click += delegate { OpenDataDirectory(); };

            page.Controls.Add(_detailsHeroCard);
            page.Controls.Add(_detailsWhatCard);
            page.Controls.Add(_detailsVersion);
            page.Controls.Add(_detailsOpenButton);
        }

        private void InitializeTimer()
        {
            _timer = new System.Windows.Forms.Timer();
            _timer.Interval = 1000;
            _timer.Tick += OnTimerTick;
            _timer.Start();
        }

        private void InitializeTray()
        {
            _trayMenu = new ContextMenuStrip();
            _trayMenu.Font = Theme.FBody;
            _trayMenu.BackColor = Theme.Card;
            _trayMenu.ForeColor = Theme.Text;
            _trayMenu.ShowImageMargin = true;
            _trayMenu.ImageScalingSize = new Size(Ui.SI(16f), Ui.SI(16f));
            _trayMenu.Padding = new Padding(Ui.SI(4f), Ui.SI(6f), Ui.SI(4f), Ui.SI(6f));
            _trayMenu.Renderer = new ModernMenuRenderer();

            _trayOpenItem = MakeMenuItem("打开主界面", Glyph.Shield, delegate { ShowMain(); });
            _trayOpenItem.Font = Theme.FBodyBold;
            _trayCheckItem = MakeMenuItem("立即检查并拉起", Glyph.Refresh, delegate { ManualCheck("托盘触发", true); });
            _trayGuardItem = MakeMenuItem("暂停自动守护", Glyph.Power, delegate { SetGuardEnabled(!_config.GuardEnabled); });
            _trayAutoStartItem = MakeMenuItem("开机自动启动", Glyph.Check, delegate { TrySetAutoStart(!_config.LaunchOnStartup, true); });
            _trayExitItem = MakeMenuItem("退出程序", Glyph.Exit, delegate { ExitApplication(); });

            _trayMenu.Items.Add(_trayOpenItem);
            _trayMenu.Items.Add(_trayCheckItem);
            _trayMenu.Items.Add(new ToolStripSeparator());
            _trayMenu.Items.Add(_trayGuardItem);
            _trayMenu.Items.Add(_trayAutoStartItem);
            _trayMenu.Items.Add(new ToolStripSeparator());
            _trayMenu.Items.Add(_trayExitItem);
            _trayMenu.Opening += delegate { UpdateTrayState(); };

            _trayIcon = new NotifyIcon();
            _trayIcon.Icon = _appIcon;
            _trayIcon.Text = "GuardianProc";
            _trayIcon.ContextMenuStrip = _trayMenu;
            _trayIcon.Visible = true;
            _trayIcon.DoubleClick += delegate { ShowMain(); };
            _trayIcon.BalloonTipClicked += delegate { ShowMain(); };
            UpdateTrayState();
        }

        private ToolStripMenuItem MakeMenuItem(string text, Glyph glyph, EventHandler handler)
        {
            ToolStripMenuItem item = new ToolStripMenuItem(text);
            item.Tag = glyph;
            item.Font = Theme.FBody;
            item.ForeColor = Theme.Text;
            item.Padding = new Padding(Ui.SI(2f), Ui.SI(5f), Ui.SI(10f), Ui.SI(5f));
            item.ImageScaling = ToolStripItemImageScaling.None;
            item.Image = CreateGlyphBitmap(glyph, Theme.Secondary);
            if (handler != null)
            {
                item.Click += handler;
            }
            return item;
        }

        private Bitmap CreateGlyphBitmap(Glyph glyph, Color color)
        {
            int size = Math.Max(16, Ui.SI(16f));
            Bitmap bitmap = new Bitmap(size, size, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(bitmap))
            {
                g.Clear(Color.Transparent);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.ScaleTransform(Ui.Scale, Ui.Scale);
                Ui.DrawGlyph(g, glyph, new RectangleF(0.5f, 0.5f, 15f, 15f), color, 1.5f);
            }
            return bitmap;
        }

        private void AddStartupLogs()
        {
            if (!string.IsNullOrEmpty(_startupWarning))
            {
                _logs.Add(LogLevel.Error, _startupWarning);
            }
            _logs.Add(LogLevel.Info, "GuardianProc 已启动，自动守护" + (_config.GuardEnabled ? "已启用" : "已暂停") + "。");
            if (_config.Apps.Count > 0)
            {
                int enabledCount = GuardEngine.CountEnabled(_config);
                int disabledCount = _config.Apps.Count - enabledCount;
                string disabledNote = disabledCount > 0 ? string.Format("（已禁用 {0} 个，自动拉起时跳过）", disabledCount) : string.Empty;
                _logs.Add(LogLevel.Info, string.Format("已加载 {0} 个远控软件，其中启用 {1} 个{2}；无操作 {3} 分钟后检查，若已启用软件全部未运行则同时拉起。",
                    _config.Apps.Count, enabledCount, disabledNote, _config.IdleMinutes));
            }
            else
            {
                _logs.Add(LogLevel.Info, "尚未添加远控软件，请在「远控软件」页添加或扫描桌面。");
            }
            if (_config.LaunchOnStartup)
            {
                _logs.Add(LogLevel.Info, "开机自动启动已启用。");
            }
        }

        private void LayoutChildren()
        {
            if (_sidebar == null)
            {
                return;
            }
            int w = ClientSize.Width;
            int h = ClientSize.Height;
            int sideW = Ui.SI(214f);
            int headerH = Ui.SI(68f);
            _sidebar.SetBounds(0, 0, sideW, h);
            _header.SetBounds(sideW, 0, Math.Max(Ui.SI(100f), w - sideW), headerH);
            _contentHost.SetBounds(sideW, headerH, Math.Max(Ui.SI(100f), w - sideW), Math.Max(Ui.SI(100f), h - headerH));
            if (_themeOverlay != null)
            {
                _themeOverlay.SetBounds(0, 0, w, h);
            }
            _contentHost.PerformLayout();
            LayoutDashboard();
            LayoutSoftware();
            LayoutLogs();
            LayoutSettings();
            LayoutDetails();
            if (_toast != null)
            {
                _toast.Reposition();
            }
        }

        private void LayoutDashboard()
        {
            if (_dashboardPage == null || _hero == null)
            {
                return;
            }
            int w = (int)Math.Round(_dashboardPage.ClientSize.Width / Ui.Scale) - 48;
            int h = (int)Math.Round(_dashboardPage.ClientSize.Height / Ui.Scale);
            if (w < 100)
            {
                return;
            }
            Ui.SetBoundsLogical(_hero, 24, 8, w, 150);
            int statW = (w - 28) / 3;
            Ui.SetBoundsLogical(_statApps, 24, 172, statW, 86);
            Ui.SetBoundsLogical(_statIdle, 24 + statW + 14, 172, statW, 86);
            Ui.SetBoundsLogical(_statStart, 24 + 2 * (statW + 14), 172, w - 2 * (statW + 14), 86);

            Ui.SetBoundsLogical(_ruleTitle, 24, 273, 180, 26);
            Ui.SetBoundsLogical(_ruleHint, 24 + w - 380, 273, 380, 26);
            Ui.SetBoundsLogical(_ruleCard, 24, 301, w, 78);
            Ui.SetBoundsLogical(_ruleRow, 18, 11, w - 36, 56);

            Ui.SetBoundsLogical(_softwareTitle, 24, 393, 220, 28);
            Ui.SetBoundsLogical(_manageButton, 24 + w - 92, 392, 92, 30);
            Ui.SetBoundsLogical(_quickList, 24, 426, w, Math.Max(80, h - 426 - 18));
        }

        private void LayoutSoftware()
        {
            if (_softwarePage == null || _softwareTopLabel == null)
            {
                return;
            }
            int w = (int)Math.Round(_softwarePage.ClientSize.Width / Ui.Scale) - 48;
            int h = (int)Math.Round(_softwarePage.ClientSize.Height / Ui.Scale);
            if (w < 100)
            {
                return;
            }
            int addW = (int)Math.Round(_addButton.Width / Ui.Scale);
            int scanW = (int)Math.Round(_scanButton.Width / Ui.Scale);
            Ui.SetBoundsLogical(_softwareTopLabel, 24, 8, 82, 36);
            Ui.SetBoundsLogical(_addButton, 24 + w - addW, 8, addW, 36);
            Ui.SetBoundsLogical(_scanButton, 24 + w - addW - 10 - scanW, 8, scanW, 36);
            Ui.SetBoundsLogical(_softwareTopHint, 108, 8, Math.Max(40, w - addW - scanW - 24 - 108 - 12), 36);
            Ui.SetBoundsLogical(_dropZone, 24, 52, w, 86);
            Ui.SetBoundsLogical(_swListTitle, 24, 152, 220, 28);
            Ui.SetBoundsLogical(_swListHint, 24 + Math.Max(230, w - 330), 152, Math.Min(330, Math.Max(80, w - 240)), 28);
            int listTop = 186;
            int listH = Math.Max(76, h - listTop - 18);
            Ui.SetBoundsLogical(_softwareList, 24, listTop, w, listH);
            Ui.SetBoundsLogical(_softwareEmpty, 24, listTop, w, listH);
        }

        private void LayoutLogs()
        {
            if (_logsPage == null || _logSummary == null)
            {
                return;
            }
            int w = (int)Math.Round(_logsPage.ClientSize.Width / Ui.Scale) - 48;
            int h = (int)Math.Round(_logsPage.ClientSize.Height / Ui.Scale);
            if (w < 100)
            {
                return;
            }
            int clearW = (int)Math.Round(_clearLogsButton.Width / Ui.Scale);
            int copyW = (int)Math.Round(_copyLogsButton.Width / Ui.Scale);
            Ui.SetBoundsLogical(_logSummary, 24, 8, Math.Max(100, w - 236), 36);
            Ui.SetBoundsLogical(_clearLogsButton, 24 + w - clearW, 8, clearW, 34);
            Ui.SetBoundsLogical(_copyLogsButton, 24 + w - clearW - 10 - copyW, 8, copyW, 34);
            Ui.SetBoundsLogical(_logCard, 24, 54, w, Math.Max(80, h - 54 - 18));
        }

        private void LayoutSettings()
        {
            if (_settingsPage == null || _triggerCard == null)
            {
                return;
            }
            int w = (int)Math.Round(_settingsPage.ClientSize.Width / Ui.Scale) - 48;
            int h = (int)Math.Round(_settingsPage.ClientSize.Height / Ui.Scale);
            if (w < 100)
            {
                return;
            }
            Ui.SetBoundsLogical(_triggerCard, 24, 8, w, 138);
            Ui.SetBoundsLogical(_startupCard, 24, 160, w, 198);
            Ui.SetBoundsLogical(_maintCard, 24, 372, w, 142);
            Ui.SetBoundsLogical(_tipCard, 24, 528, w, 64);

            Ui.SetBoundsLogical(_trigTitle, 20, 12, w - 40, 24);
            Ui.SetBoundsLogical(_trigDesc, 20, 38, w - 40, 20);
            Ui.SetBoundsLogical(_stepper, 20, 72, 128, 38);
            _stepper.PerformLayout();
            Ui.SetBoundsLogical(_idleUnit, 154, 78, 42, 26);
            for (int i = 0; i < _presetButtons.Length; i++)
            {
                Ui.SetBoundsLogical(_presetButtons[i], 214 + i * 72, 76, 64, 30);
            }
            int hintX = Math.Max(512, w - 20 - 322);
            Ui.SetBoundsLogical(_trigHint, hintX, 76, Math.Max(60, w - 20 - hintX), 30);

            Ui.SetBoundsLogical(_startupTitle, 20, 12, w - 40, 24);
            Ui.SetBoundsLogical(_rowAutoStart, 18, 40, w - 36, 48);
            Ui.SetBoundsLogical(_rowStartMin, 18, 90, w - 36, 48);
            Ui.SetBoundsLogical(_rowCloseTray, 18, 140, w - 36, 48);

            int openW = (int)Math.Round(_openConfigButton.Width / Ui.Scale);
            int resetW = (int)Math.Round(_resetButton.Width / Ui.Scale);
            Ui.SetBoundsLogical(_maintTitle, 20, 12, w - 40, 24);
            Ui.SetBoundsLogical(_configRowTitle, 20, 41, w - 170, 20);
            Ui.SetBoundsLogical(_configPathLabel, 20, 61, w - 170, 18);
            Ui.SetBoundsLogical(_openConfigButton, w - 20 - openW, 44, openW, 34);
            Ui.SetBoundsLogical(_resetTitle, 20, 89, w - 160, 20);
            Ui.SetBoundsLogical(_resetDesc, 20, 109, w - 160, 18);
            Ui.SetBoundsLogical(_resetButton, w - 20 - resetW, 95, resetW, 34);

            Ui.SetBoundsLogical(_tipTitle, 54, 10, w - 72, 22);
            Ui.SetBoundsLogical(_tipDesc, 54, 31, w - 72, 22);
        }

        private void LayoutDetails()
        {
            if (_detailsPage == null || _detailsHeroCard == null)
            {
                return;
            }
            int w = (int)Math.Round(_detailsPage.ClientSize.Width / Ui.Scale) - 48;
            if (w < 100)
            {
                return;
            }

            Ui.SetBoundsLogical(_detailsHeroCard, 24, 8, w, 146);
            Ui.SetBoundsLogical(_detailsTitle, 100, 20, w - 250, 38);
            Ui.SetBoundsLogical(_detailsTagline, 101, 58, w - 250, 22);
            Ui.SetBoundsLogical(_detailsDesc, 26, 92, w - 52, 44);

            Ui.SetBoundsLogical(_detailsWhatCard, 24, 168, w, 300);
            Ui.SetBoundsLogical(_detailsWhatTitle, 22, 20, w - 44, 28);
            int colGap = 32;
            int colW = (w - 44 - colGap) / 2;
            int rightX = 22 + colW + colGap;
            Ui.SetBoundsLogical(_detailsBullet1, 22, 88, colW, 30);
            Ui.SetBoundsLogical(_detailsBullet2, 22, 160, colW, 30);
            Ui.SetBoundsLogical(_detailsBullet3, 22, 232, colW, 30);
            Ui.SetBoundsLogical(_detailsBullet4, rightX, 88, colW, 30);
            Ui.SetBoundsLogical(_detailsBullet5, rightX, 160, colW, 30);

            int openW = (int)Math.Round(_detailsOpenButton.Width / Ui.Scale);
            Ui.SetBoundsLogical(_detailsVersion, 24, 596, Math.Max(100, w - openW - 24), 34);
            Ui.SetBoundsLogical(_detailsOpenButton, 24 + w - openW, 596, openW, 34);
        }


        private void ToggleTheme()
        {
            if (_themeAnimating || _isExiting)
            {
                return;
            }
            bool toDark = !_config.DarkMode;
            _config.DarkMode = toDark;
            SaveConfigSafe();
            _themeAnimating = true;

            // 先备好旧主题快照，再同步启动图标与调色板动画。
            bool revealStarted = false;
            if (Visible && IsHandleCreated)
            {
                Bitmap snapshot = null;
                try
                {
                    snapshot = CaptureClientSnapshot();
                    EnsureThemeOverlay();
                    _themeOverlay.SetBounds(0, 0, ClientSize.Width, ClientSize.Height);
                    Point buttonClient = PointToClient(_header.ThemeButton.PointToScreen(Point.Empty));
                    float cx = buttonClient.X + _header.ThemeButton.Width / 2f;
                    float cy = buttonClient.Y + _header.ThemeButton.Height / 2f;
                    float dx = Math.Max(cx, ClientSize.Width - cx);
                    float dy = Math.Max(cy, ClientSize.Height - cy);
                    float maxRadius = (float)Math.Sqrt(dx * dx + dy * dy) + Ui.SI(12f);
                    _themeOverlay.Begin(snapshot, cx, cy, maxRadius);
                    // 快照所有权交给遮罩层。
                    snapshot = null;
                    _themeOverlay.Visible = true;
                    _themeOverlay.BringToFront();
                    revealStarted = true;
                }
                catch
                {
                    if (snapshot != null)
                    {
                        snapshot.Dispose();
                    }
                    if (_themeOverlay != null)
                    {
                        _themeOverlay.Cancel();
                    }
                    revealStarted = false;
                }
            }
            _header.ThemeButton.StartMorph(toDark);
            if (!revealStarted)
            {
                _themeAnimating = false;
            }
            ApplyTheme(toDark);
            _logs.Add(LogLevel.Info, toDark ? "已切换到深色模式。" : "已切换到浅色模式。");
        }

        private void EnsureThemeOverlay()
        {
            if (_themeOverlay != null)
            {
                return;
            }
            _themeOverlay = new ThemeRevealOverlay();
            _themeOverlay.SetBounds(0, 0, ClientSize.Width, ClientSize.Height);
            _themeOverlay.Completed += delegate
            {
                _themeAnimating = false;
                if (_themeOverlay != null)
                {
                    _themeOverlay.Visible = false;
                    _themeOverlay.Clear();
                }
                RefreshRunningUi(true);
                UpdateStateUi();
                UpdateRealtimeUi(_idleSeconds);
                RenderLogs();
                _header.Invalidate(true);
                _sidebar.Invalidate();
            };
            Controls.Add(_themeOverlay);
        }

        private Bitmap CaptureClientSnapshot()
        {
            Bitmap snapshot = new Bitmap(ClientSize.Width, ClientSize.Height, PixelFormat.Format32bppPArgb);
            try
            {
                using (Graphics g = Graphics.FromImage(snapshot))
                {
                    Point origin = PointToScreen(Point.Empty);
                    g.CopyFromScreen(origin.X, origin.Y, 0, 0, ClientSize, CopyPixelOperation.SourceCopy);
                }
                return snapshot;
            }
            catch
            {
                snapshot.Dispose();
                throw;
            }
        }

        private void ApplyTheme(bool dark)
        {
            Dictionary<Color, Color> map = Theme.SwitchTheme(dark);
            RecolorControlTree(this, map);
            if (_logBox != null)
            {
                _logBox.BackColor = Theme.Card;
                _logBox.ForeColor = Theme.Text;
            }
            if (_toolTip != null)
            {
                _toolTip.BackColor = Theme.Card;
                _toolTip.ForeColor = Theme.Text;
                _toolTip.SetToolTip(_header.ThemeButton, dark ? "切换到浅色模式" : "切换到深色模式");
            }
            RefreshTrayMenuTheme();
            _header.ThemeButton.Invalidate();
            RenderLogs();
            UpdateStateUi();
            UpdateRealtimeUi(_idleSeconds);
            ApplyNativeThemeHints();
            Invalidate(true);
        }

        private void RecolorControlTree(Control control, Dictionary<Color, Color> map)
        {
            if (control == null || control == _themeOverlay || control is ThemeRevealOverlay || control is ThemeToggleButton)
            {
                return;
            }
            Color next;
            Color currentBack = control.BackColor;
            if (currentBack.A == 255 && map.TryGetValue(currentBack, out next))
            {
                control.BackColor = next;
            }
            Color currentFore = control.ForeColor;
            if (map.TryGetValue(currentFore, out next))
            {
                control.ForeColor = next;
            }
            CardPanel card = control as CardPanel;
            if (card != null && map.TryGetValue(card.BorderColor, out next))
            {
                card.BorderColor = next;
            }
            for (int i = 0; i < control.Controls.Count; i++)
            {
                RecolorControlTree(control.Controls[i], map);
            }
        }

        private void RefreshTrayMenuTheme()
        {
            if (_trayMenu == null)
            {
                return;
            }
            _trayMenu.BackColor = Theme.Card;
            _trayMenu.ForeColor = Theme.Text;
            foreach (ToolStripItem raw in _trayMenu.Items)
            {
                ToolStripMenuItem item = raw as ToolStripMenuItem;
                if (item == null)
                {
                    continue;
                }
                item.ForeColor = Theme.Text;
                if (item.Tag is Glyph)
                {
                    Image previous = item.Image;
                    item.Image = CreateGlyphBitmap((Glyph)item.Tag, Theme.Secondary);
                    if (previous != null)
                    {
                        previous.Dispose();
                    }
                }
            }
        }

        private void ApplyNativeThemeHints()
        {
            bool dark = Theme.IsDark;
            WindowUtil.SetControlTheme(_logBox, dark);
            WindowUtil.SetControlTheme(_softwareList, dark);
            WindowUtil.SetControlTheme(_trayMenu, dark);
        }


        private void OnTimerTick(object sender, EventArgs e)
        {
            if (_isExiting)
            {
                return;
            }
            DateTime utcNow = DateTime.UtcNow;
            _idleSeconds = IdleDetector.GetIdleSeconds();
            if ((utcNow - _lastStatusRefreshUtc).TotalMilliseconds >= 1500.0)
            {
                _lastStatusRefreshUtc = utcNow;
                RefreshRunningUi(false);
            }
            UpdateRealtimeUi(_idleSeconds);

            if (_config.GuardEnabled && _config.Apps.Count > 0 && !_checking)
            {
                CheckResult automatic = _engine.CheckAutomatic(utcNow, _idleSeconds);
                if (automatic != null)
                {
                    _checking = true;
                    try
                    {
                        HandleAutomaticResult(automatic);
                    }
                    finally
                    {
                        _checking = false;
                    }
                }
            }
        }

        private void UpdateRealtimeUi(double idleSeconds)
        {
            _idleSeconds = idleSeconds;
            if (_hero != null)
            {
                _hero.UpdateState(_config.GuardEnabled, _config.Apps.Count, _enabledCount, _runningCount, _config.IdleMinutes,
                    idleSeconds, _hasLastCheck, _lastCheckLocal);
            }
            if (_statIdle != null)
            {
                _statIdle.SetValue(_config.IdleMinutes + " 分钟",
                    "当前已无操作 " + Ui.FormatDuration(TimeSpan.FromSeconds(idleSeconds)), Theme.Text, Theme.Secondary);
            }
        }

        private void RefreshRunningUi(bool force)
        {
            _runningNames = GuardEngine.GetRunningProcessNames();
            StringBuilder key = new StringBuilder();
            int runningCount = 0;
            int enabledCount = 0;
            foreach (WatchedApp app in _config.Apps)
            {
                bool running = GuardEngine.IsAppRunning(app, _runningNames);
                bool missing = !File.Exists(app.Path);
                bool enabled = !app.Disabled;
                if (enabled)
                {
                    enabledCount++;
                    if (running)
                    {
                        runningCount++;
                    }
                }
                key.Append(app.Path).Append('|').Append(running ? '1' : '0').Append('|').Append(missing ? '1' : '0').Append('|').Append(enabled ? '1' : '0').Append(';');
            }
            _enabledCount = enabledCount;
            _runningCount = runningCount;
            string newKey = key.ToString();
            if (!force && newKey == _lastStatusKey)
            {
                return;
            }
            _lastStatusKey = newKey;
            for (int i = 0; i < _softwareRows.Count; i++)
            {
                WatchedRow row = _softwareRows[i];
                row.SetState(GuardEngine.IsAppRunning(row.App, _runningNames), !File.Exists(row.App.Path), row.App.Disabled);
            }
            if (_quickList != null)
            {
                _quickList.SetData(_config.Apps, _runningNames);
            }
            UpdateAppStatUi();
            if (_hero != null)
            {
                _hero.UpdateState(_config.GuardEnabled, _config.Apps.Count, _enabledCount, _runningCount, _config.IdleMinutes,
                    _idleSeconds, _hasLastCheck, _lastCheckLocal);
            }
            UpdateTrayState();
        }

        private void UpdateAppStatUi()
        {
            if (_statApps == null)
            {
                return;
            }
            string sub;
            Color subColor;
            if (_config.Apps.Count == 0)
            {
                sub = "运行中 0 个";
                subColor = Theme.Muted;
            }
            else if (_enabledCount == 0)
            {
                sub = "全部已禁用";
                subColor = Theme.Amber;
            }
            else
            {
                sub = string.Format("启用 {0} 个 · 运行中 {1} 个", _enabledCount, _runningCount);
                subColor = _runningCount > 0 ? Theme.Green : Theme.Muted;
            }
            _statApps.SetValue(_config.Apps.Count + " 个", sub, Theme.Text, subColor);
        }

        private void UpdateStateUi()
        {
            if (_ruleRow == null)
            {
                return;
            }
            _ruleRow.SetCheckedSilent(_config.GuardEnabled);
            if (!_stepper.ContainsFocus)
            {
                _stepper.SetValueSilent(_config.IdleMinutes);
            }
            _rowAutoStart.SetCheckedSilent(_config.LaunchOnStartup);
            _enabledCount = GuardEngine.CountEnabled(_config);

            UpdateAppStatUi();
            _statIdle.SetValue(_config.IdleMinutes + " 分钟",
                "当前已无操作 " + Ui.FormatDuration(TimeSpan.FromSeconds(_idleSeconds)), Theme.Text, Theme.Secondary);
            _statStart.SetValue(_config.LaunchOnStartup ? "已开启" : "未开启", "登录 Windows 后后台启动",
                _config.LaunchOnStartup ? Theme.Green : Theme.Text, Theme.Secondary);

            _swListTitle.Text = string.Format("已守护软件（{0}）", _config.Apps.Count);
            _softwareEmpty.Visible = _config.Apps.Count == 0;
            _softwareList.Visible = _config.Apps.Count > 0;
            _configPathLabel.Text = AppPaths.ConfigPath;
            UpdatePresetStyles();

            _sidebar.UpdateState(_activePage, _config.GuardEnabled, _config.Apps.Count, _enabledCount, _config.IdleMinutes);
            _quickList.SetData(_config.Apps, _runningNames);
            _hero.UpdateState(_config.GuardEnabled, _config.Apps.Count, _enabledCount, _runningCount, _config.IdleMinutes,
                _idleSeconds, _hasLastCheck, _lastCheckLocal);
            UpdateTrayState();
        }

        private void UpdatePresetStyles()
        {
            if (_presetButtons == null)
            {
                return;
            }
            for (int i = 0; i < _presetButtons.Length; i++)
            {
                _presetButtons[i].Kind = _presetValues[i] == _config.IdleMinutes ? ButtonKind.ChipActive : ButtonKind.Chip;
            }
        }

        private void UpdateTrayState()
        {
            if (_trayIcon == null)
            {
                return;
            }
            string text = _config.GuardEnabled ? "GuardianProc - 自动守护运行中" : "GuardianProc - 自动守护已暂停";
            if (text.Length > 62)
            {
                text = text.Substring(0, 62);
            }
            if (text != _lastTrayText)
            {
                _trayIcon.Text = text;
                _lastTrayText = text;
            }
            if (_trayGuardItem != null)
            {
                _trayGuardItem.Text = _config.GuardEnabled ? "暂停自动守护" : "恢复自动守护";
            }
            if (_trayAutoStartItem != null)
            {
                _trayAutoStartItem.Checked = _config.LaunchOnStartup;
            }
        }

        private void ManualCheck(string trigger, bool fromTray)
        {
            if (_checking || _isExiting)
            {
                return;
            }
            _checking = true;
            try
            {
                CheckResult result = _engine.CheckNow(trigger, false);
                HandleManualResult(result, fromTray);
            }
            finally
            {
                _checking = false;
            }
        }

        private static string DescribeResult(CheckResult result, out bool isError)
        {
            isError = false;
            switch (result.Outcome)
            {
                case CheckOutcome.NoApps:
                    isError = true;
                    return "尚未添加远控软件，请先在「远控软件」页添加。";
                case CheckOutcome.NoEnabledApps:
                    isError = true;
                    return "清单中的软件已全部禁用，本次检查已跳过。";
                case CheckOutcome.SomeRunning:
                    return string.Format("检测到 {0} 个已启用软件正在运行，无需操作。", result.RunningCount);
                default:
                    if (result.FailedCount > 0)
                    {
                        isError = true;
                        return string.Format("已启动 {0} 个，{1} 个失败，详见运行日志。", result.LaunchedCount, result.FailedCount);
                    }
                    return string.Format("已拉起全部 {0} 个已启用远控软件。", result.LaunchedCount);
            }
        }

        private void HandleManualResult(CheckResult result, bool fromTray)
        {
            _hasLastCheck = true;
            _lastCheckLocal = DateTime.Now;
            _lastStatusRefreshUtc = DateTime.MinValue;
            RefreshRunningUi(true);
            UpdateRealtimeUi(IdleDetector.GetIdleSeconds());

            bool isError;
            string summary = DescribeResult(result, out isError);
            if (fromTray && !Visible)
            {
                ToolTipIcon icon = isError ? ToolTipIcon.Warning : ToolTipIcon.Info;
                if (result.Outcome == CheckOutcome.LaunchedAll && result.FailedCount > 0)
                {
                    icon = ToolTipIcon.Error;
                }
                ShowTrayBalloon("GuardianProc · 检查完成", summary, icon);
            }
            else
            {
                ShowToast(summary, isError);
            }
        }

        private void HandleAutomaticResult(CheckResult result)
        {
            _hasLastCheck = true;
            _lastCheckLocal = DateTime.Now;
            _lastStatusRefreshUtc = DateTime.MinValue;
            RefreshRunningUi(true);
            UpdateRealtimeUi(IdleDetector.GetIdleSeconds());
            if (result.Outcome == CheckOutcome.LaunchedAll)
            {
                bool isError;
                string summary = DescribeResult(result, out isError);
                ShowToast("无操作触发：" + summary, isError);
            }
        }

        private void SetGuardEnabled(bool enabled)
        {
            if (_config.GuardEnabled == enabled)
            {
                _ruleRow.SetCheckedSilent(enabled);
                return;
            }
            _config.GuardEnabled = enabled;
            if (enabled)
            {
                _engine.LastAutoCheckUtc = DateTime.UtcNow;
            }
            SaveConfigSafe();
            _logs.Add(LogLevel.Info, enabled ? "自动守护已启用，将在下一个无操作周期检查。" : "自动守护已暂停，不再执行自动检查。");
            UpdateStateUi();
            RefreshRunningUi(true);
            if (Visible)
            {
                ShowToast(enabled ? "自动守护已启用" : "自动守护已暂停", false);
            }
            else
            {
                ShowTrayBalloon("GuardianProc", enabled ? "自动守护已恢复。" : "自动守护已暂停。", ToolTipIcon.None);
            }
        }

        private void IdleMinutesChanged(object sender, EventArgs e)
        {
            int value = _stepper.Value;
            if (value == _config.IdleMinutes)
            {
                UpdatePresetStyles();
                return;
            }
            _config.IdleMinutes = value;
            _engine.LastAutoCheckUtc = DateTime.UtcNow;
            SaveConfigSafe();
            UpdatePresetStyles();
            UpdateStateUi();
            UpdateRealtimeUi(_idleSeconds);
            _logs.Add(LogLevel.Info, string.Format("无操作触发间隔已调整为 {0} 分钟，将在新的无操作周期生效。", value));
            ShowToast(string.Format("触发间隔已设置为 {0} 分钟", value), false);
        }

        private void ReconcileAutoStartOnStartup()
        {
            // 以配置为准写入或移除开机启动项。
            bool want = _config.LaunchOnStartup;
            try
            {
                if (want)
                {
                    AutoStartManager.SetEnabled(true);
                    _config.LaunchOnStartup = AutoStartManager.IsEnabled();
                }
                else if (AutoStartManager.IsEnabled())
                {
                    AutoStartManager.SetEnabled(false);
                    _config.LaunchOnStartup = false;
                }
            }
            catch
            {
                _config.LaunchOnStartup = AutoStartManager.IsEnabled();
            }
        }

        private void TrySetAutoStart(bool enabled, bool fromTray)
        {
            try
            {
                AutoStartManager.SetEnabled(enabled);
                _config.LaunchOnStartup = AutoStartManager.IsEnabled();
                _rowAutoStart.SetCheckedSilent(_config.LaunchOnStartup);
                SaveConfigSafe();
                _logs.Add(LogLevel.Info, _config.LaunchOnStartup ? "开机自动启动已开启。" : "开机自动启动已关闭。");
                UpdateStateUi();
                if (Visible)
                {
                    ShowToast(_config.LaunchOnStartup ? "已开启开机自启动" : "已关闭开机自启动", false);
                }
                else if (fromTray)
                {
                    ShowTrayBalloon("GuardianProc", _config.LaunchOnStartup ? "已开启开机自启动。" : "已关闭开机自启动。", ToolTipIcon.None);
                }
            }
            catch (Exception ex)
            {
                _config.LaunchOnStartup = AutoStartManager.IsEnabled();
                _rowAutoStart.SetCheckedSilent(_config.LaunchOnStartup);
                UpdateStateUi();
                _logs.Add(LogLevel.Error, "修改开机自启动失败：" + ex.Message);
                if (Visible)
                {
                    MessageBox.Show(this, "无法修改开机自启动：\n" + ex.Message + "\n\n可能被安全软件或组策略拦截，请检查后重试。",
                        "设置失败", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
                else
                {
                    ShowTrayBalloon("无法修改开机自启动", ex.Message, ToolTipIcon.Warning);
                }
            }
        }

        private void SaveConfigSafe()
        {
            try
            {
                ConfigStore.Save(_config);
            }
            catch (Exception ex)
            {
                _logs.Add(LogLevel.Error, "配置保存失败：" + ex.Message);
                ShowToast("配置保存失败，请查看运行日志", true);
            }
        }

        private void ShowToast(string message, bool error)
        {
            if (_toast != null && Visible && WindowState != FormWindowState.Minimized)
            {
                _toast.ShowMessage(message, error);
            }
        }

        private void ShowTrayBalloon(string title, string message, ToolTipIcon icon)
        {
            try
            {
                if (_trayIcon != null && _trayIcon.Visible)
                {
                    _trayIcon.ShowBalloonTip(2600, title, message, icon);
                }
            }
            catch
            {
            }
        }


        private void RebuildSoftwareRows()
        {
            if (_softwareList == null)
            {
                return;
            }
            _softwareList.SuspendLayout();
            _softwareList.ClearRows();
            _softwareRows.Clear();
            foreach (WatchedApp app in _config.Apps)
            {
                WatchedApp captured = app;
                WatchedRow row = new WatchedRow(captured);
                row.Height = Ui.SI(68f);
                row.LaunchRequested += delegate { LaunchSingleApp(captured); };
                row.CloseRequested += delegate { CloseApp(captured); };
                row.ToggleDisabledRequested += delegate { ToggleAppDisabled(captured); };
                row.RemoveRequested += delegate { RemoveApp(captured); };
                _softwareRows.Add(row);
                UpdateRowToolTip(row);
                _softwareList.AddRow(row);
                WireDrop(row);
            }
            _softwareList.ResumeLayout();
            _lastStatusKey = string.Empty;
            _softwareList.LayoutRows();
        }

        private void UpdateRowToolTip(WatchedRow row)
        {
            if (_toolTip == null || row == null)
            {
                return;
            }
            string note = row.App.Disabled
                ? "已禁用：自动检查和「拉起全部」会跳过此程序，仍可点「启动」单独运行。"
                : "已启用：参与自动检查和「拉起全部」。";
            _toolTip.SetToolTip(row, row.App.Path + "\n" + note);
        }

        private void WireDrop(Control control)
        {
            if (control == null || control == _dropZone)
            {
                return;
            }
            control.AllowDrop = true;
            control.DragEnter += SoftwareDragEnter;
            control.DragOver += SoftwareDragOver;
            control.DragDrop += SoftwareDragDrop;
            foreach (Control child in control.Controls)
            {
                WireDrop(child);
            }
        }

        private void SoftwareDragEnter(object sender, DragEventArgs e)
        {
            e.Effect = (e.Data != null && e.Data.GetDataPresent(DataFormats.FileDrop)) ? DragDropEffects.Copy : DragDropEffects.None;
        }

        private void SoftwareDragOver(object sender, DragEventArgs e)
        {
            e.Effect = (e.Data != null && e.Data.GetDataPresent(DataFormats.FileDrop)) ? DragDropEffects.Copy : DragDropEffects.None;
        }

        private void SoftwareDragDrop(object sender, DragEventArgs e)
        {
            if (e.Data == null || !e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                return;
            }
            string[] files = e.Data.GetData(DataFormats.FileDrop) as string[];
            if (files != null && files.Length > 0)
            {
                AddPaths(files, true);
            }
        }

        private void BrowseForApps()
        {
            using (OpenFileDialog dialog = new OpenFileDialog())
            {
                dialog.Title = "选择远控软件";
                dialog.Filter = "远控软件 (*.exe;*.lnk)|*.exe;*.lnk|可执行程序 (*.exe)|*.exe|快捷方式 (*.lnk)|*.lnk";
                dialog.Multiselect = true;
                dialog.CheckFileExists = true;
                dialog.RestoreDirectory = true;
                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    AddPaths(dialog.FileNames, true);
                }
            }
        }

        private void AddPaths(string[] paths, bool userInitiated)
        {
            if (paths == null || paths.Length == 0)
            {
                return;
            }
            HashSet<string> existing = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (WatchedApp app in _config.Apps)
            {
                existing.Add(app.Path);
            }

            List<string> addedNames = new List<string>();
            int duplicates = 0;
            int invalid = 0;
            int selfSkipped = 0;
            foreach (string raw in paths)
            {
                if (string.IsNullOrWhiteSpace(raw))
                {
                    invalid++;
                    continue;
                }
                string exePath = null;
                string hint = null;
                try
                {
                    string path = raw.Trim().Trim('"');
                    if (Directory.Exists(path))
                    {
                        invalid++;
                        continue;
                    }
                    string ext = Path.GetExtension(path).ToLowerInvariant();
                    if (ext == ".lnk")
                    {
                        hint = Path.GetFileNameWithoutExtension(path);
                        exePath = ShortcutResolver.Resolve(path);
                        if (string.IsNullOrWhiteSpace(exePath))
                        {
                            invalid++;
                            continue;
                        }
                    }
                    else if (ext == ".exe")
                    {
                        exePath = path;
                    }
                    else
                    {
                        invalid++;
                        continue;
                    }
                    exePath = Path.GetFullPath(exePath);
                }
                catch
                {
                    invalid++;
                    continue;
                }
                if (!File.Exists(exePath))
                {
                    invalid++;
                    continue;
                }
                if (string.Equals(exePath, Application.ExecutablePath, StringComparison.OrdinalIgnoreCase))
                {
                    selfSkipped++;
                    continue;
                }
                if (!existing.Add(exePath))
                {
                    duplicates++;
                    continue;
                }
                string name = RemoteScanner.FriendlyNameFor(exePath, hint);
                if (string.IsNullOrWhiteSpace(name))
                {
                    name = Path.GetFileNameWithoutExtension(exePath);
                }
                _config.Apps.Add(new WatchedApp(name, exePath));
                addedNames.Add(name);
            }

            if (duplicates > 0)
            {
                _logs.Add(LogLevel.Info, string.Format("已跳过 {0} 个重复项目，它们已在守护清单中。", duplicates));
            }
            if (selfSkipped > 0)
            {
                _logs.Add(LogLevel.Warn, "不能把守护程序自身添加为被守护软件，已跳过。");
            }
            if (invalid > 0)
            {
                _logs.Add(LogLevel.Warn, string.Format("有 {0} 个项目不是有效的 .exe 或快捷方式，未添加。", invalid));
            }

            if (addedNames.Count > 0)
            {
                SaveConfigSafe();
                ScheduleRowRebuild();
                _logs.Add(LogLevel.Success, string.Format("已添加 {0} 个软件到守护清单：{1}。", addedNames.Count, string.Join("、", addedNames.ToArray())));
                ShowToast(string.Format("已添加 {0} 个远控软件", addedNames.Count), false);
                return;
            }

            if (userInitiated)
            {
                string message;
                bool isError = true;
                if (duplicates > 0 && invalid == 0 && selfSkipped == 0)
                {
                    message = "所选软件已在守护清单中";
                    isError = false;
                }
                else if (selfSkipped > 0 && duplicates == 0 && invalid == 0)
                {
                    message = "不能添加守护程序自身";
                }
                else
                {
                    message = "未添加任何软件，请选择有效的 .exe 文件";
                }
                ShowToast(message, isError);
            }
        }

        private void ScanDesktop()
        {
            List<string> existing = new List<string>();
            foreach (WatchedApp app in _config.Apps)
            {
                existing.Add(app.Path);
            }
            ScanResult result;
            Cursor previous = Cursor;
            Cursor = Cursors.WaitCursor;
            try
            {
                Application.DoEvents();
                result = RemoteScanner.Scan(existing);
            }
            finally
            {
                Cursor = previous;
            }
            if (!string.IsNullOrEmpty(result.Error))
            {
                _logs.Add(LogLevel.Error, "桌面扫描：" + result.Error);
            }
            else
            {
                _logs.Add(LogLevel.Info, string.Format("桌面扫描完成：检查 {0} 个快捷方式、{1} 个可执行文件，发现 {2} 个候选远控软件。",
                    result.ShortcutCount, result.ExeCount, result.Items.Count));
            }
            using (ScanDialog dialog = new ScanDialog(result))
            {
                if (dialog.ShowDialog(this) == DialogResult.OK && dialog.SelectedPaths.Length > 0)
                {
                    AddPaths(dialog.SelectedPaths, true);
                }
            }
            Activate();
        }

        private void LaunchSingleApp(WatchedApp app)
        {
            string error;
            if (GuardEngine.TryStartApp(app, out error))
            {
                _logs.Add(LogLevel.Success, "手动启动：" + app.Name);
                ShowToast("已启动：" + app.Name, false);
                _lastStatusRefreshUtc = DateTime.MinValue;
                RefreshRunningUi(true);
            }
            else
            {
                _logs.Add(LogLevel.Error, "手动启动失败：" + app.Name + " - " + error);
                ShowToast("启动失败：" + error, true);
            }
        }

        private void CloseApp(WatchedApp app)
        {
            if (app == null)
            {
                return;
            }
            int processCount;
            int closedCount;
            string error;
            bool success = GuardEngine.TryCloseApp(app, out processCount, out closedCount, out error);
            if (processCount == 0)
            {
                _lastStatusRefreshUtc = DateTime.MinValue;
                RefreshRunningUi(true);
                ShowToast(app.Name + " 当前未在运行", false);
                return;
            }
            if (success)
            {
                // 手动关闭后重新计满一个检查周期。
                _engine.LastAutoCheckUtc = DateTime.UtcNow;
                _logs.Add(LogLevel.Success, string.Format("已关闭：{0}（已结束 {1} 个进程）。", app.Name, closedCount));
                ShowToast("已关闭：" + app.Name, false);
            }
            else
            {
                string detail = string.IsNullOrEmpty(error) ? string.Empty : " - " + error;
                _logs.Add(LogLevel.Error, string.Format("关闭失败：{0}（成功 {1}/{2} 个进程）{3}", app.Name, closedCount, processCount, detail));
                ShowToast(string.Format("关闭 {0} 失败：成功 {1}/{2} 个进程", app.Name, closedCount, processCount), true);
            }
            _lastStatusRefreshUtc = DateTime.MinValue;
            RefreshRunningUi(true);
        }

        private void ToggleAppDisabled(WatchedApp app)
        {
            if (app == null)
            {
                return;
            }
            app.Disabled = !app.Disabled;
            _engine.LastAutoCheckUtc = DateTime.UtcNow;
            SaveConfigSafe();
            if (app.Disabled)
            {
                _logs.Add(LogLevel.Info, "已禁用：" + app.Name + "（自动和手动「拉起全部」时跳过，仍可手动启动）。");
            }
            else
            {
                _logs.Add(LogLevel.Info, "已启用：" + app.Name + "（将参与自动检查和拉起）。");
            }
            _lastStatusKey = string.Empty;
            RefreshRunningUi(true);
            UpdateStateUi();
            for (int i = 0; i < _softwareRows.Count; i++)
            {
                UpdateRowToolTip(_softwareRows[i]);
            }
            ShowToast(app.Disabled ? "已禁用：" + app.Name + "（拉起时跳过）" : "已启用：" + app.Name, false);
        }

        private void RemoveApp(WatchedApp app)
        {
            if (app == null)
            {
                return;
            }
            _config.Apps.Remove(app);
            SaveConfigSafe();
            ScheduleRowRebuild();
            _logs.Add(LogLevel.Info, "已从守护清单移除：" + app.Name + "（不会关闭正在运行的程序）。");
            ShowToast("已移除：" + app.Name, false);
        }

        private void ScheduleRowRebuild()
        {
            // 等当前鼠标/拖放事件返回后再重建，避免销毁事件源。
            if (_rowsRebuildPending || !IsHandleCreated)
            {
                return;
            }
            _rowsRebuildPending = true;
            BeginInvoke(new Action(delegate
            {
                _rowsRebuildPending = false;
                if (_isExiting)
                {
                    return;
                }
                RebuildSoftwareRows();
                RefreshRunningUi(true);
                UpdateStateUi();
            }));
        }


        private void RenderLogs()
        {
            if (_logBox == null || _logBox.IsDisposed)
            {
                return;
            }
            List<LogEntry> entries = _logs.GetSnapshot();
            _logBox.SuspendLayout();
            _logBox.Clear();
            foreach (LogEntry entry in entries)
            {
                string tag;
                Color tagColor;
                switch (entry.Level)
                {
                    case LogLevel.Success: tag = "成功"; tagColor = Theme.Green; break;
                    case LogLevel.Warn: tag = "提醒"; tagColor = Theme.Amber; break;
                    case LogLevel.Error: tag = "错误"; tagColor = Theme.Red; break;
                    default: tag = "信息"; tagColor = Theme.Secondary; break;
                }
                AppendLog(entry.Time.ToString("HH:mm:ss") + "   ", Theme.Muted, Theme.FLog);
                AppendLog("[" + tag + "]  ", tagColor, Theme.FLogBold);
                AppendLog(entry.Message + "\n", entry.Level == LogLevel.Error ? Theme.ErrorText : Theme.Text, Theme.FLog);
            }
            _logBox.SelectionStart = _logBox.TextLength;
            _logBox.SelectionLength = 0;
            _logBox.ScrollToCaret();
            _logBox.ResumeLayout();
        }

        private void AppendLog(string text, Color color, Font font)
        {
            _logBox.SelectionStart = _logBox.TextLength;
            _logBox.SelectionLength = 0;
            _logBox.SelectionColor = color;
            _logBox.SelectionFont = font;
            _logBox.AppendText(text);
        }

        private void OnLogsChanged(object sender, EventArgs e)
        {
            RenderLogs();
        }

        private void CopyLogs()
        {
            try
            {
                _logs.Add(LogLevel.Info, "运行日志已复制到剪贴板。");
                Clipboard.SetText(_logs.BuildPlainText());
                ShowToast("运行日志已复制", false);
            }
            catch (Exception ex)
            {
                _logs.Add(LogLevel.Error, "复制日志失败：" + ex.Message);
                ShowToast("复制日志失败，请查看运行日志", true);
            }
        }

        private void ClearLogs()
        {
            _logs.Clear();
            _logs.Add(LogLevel.Info, "运行日志已清空。");
            ShowToast("运行日志已清空", false);
        }

        private void OpenDataDirectory()
        {
            try
            {
                Directory.CreateDirectory(AppPaths.DataDir);
                ProcessStartInfo info = new ProcessStartInfo("explorer.exe", "\"" + AppPaths.DataDir + "\"");
                info.UseShellExecute = true;
                System.Diagnostics.Process.Start(info);
            }
            catch (Exception ex)
            {
                _logs.Add(LogLevel.Error, "打开配置目录失败：" + ex.Message);
                ShowToast("无法打开配置目录，请查看运行日志", true);
            }
        }

        private void ResetDefaults()
        {
            DialogResult answer = MessageBox.Show(this,
                "将触发间隔恢复为 15 分钟并启用自动守护，已添加的软件不会被移除。\n\n是否继续？",
                "恢复默认规则", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2);
            if (answer != DialogResult.Yes)
            {
                return;
            }
            _config.IdleMinutes = 15;
            _config.GuardEnabled = true;
            _engine.LastAutoCheckUtc = DateTime.UtcNow;
            _stepper.SetValueSilent(15);
            _ruleRow.SetCheckedSilent(true);
            SaveConfigSafe();
            UpdatePresetStyles();
            UpdateStateUi();
            RefreshRunningUi(true);
            _logs.Add(LogLevel.Info, "已恢复默认规则：触发间隔 15 分钟，自动守护已启用。");
            ShowToast("已恢复默认规则", false);
        }


        private void ShowPage(int index)
        {
            if (_pages == null || index < 0 || index >= _pages.Length || index == _activePage)
            {
                return;
            }
            _activePage = index;
            for (int i = 0; i < _pages.Length; i++)
            {
                _pages[i].Visible = (i == index);
            }
            _header.SetPage(_pageTitles[index], _pageSubtitles[index]);
            _enabledCount = GuardEngine.CountEnabled(_config);
            _sidebar.UpdateState(_activePage, _config.GuardEnabled, _config.Apps.Count, _enabledCount, _config.IdleMinutes);
            if (index == (int)PageId.Logs)
            {
                RenderLogs();
            }
            else if (index == (int)PageId.Software)
            {
                RefreshRunningUi(true);
            }
            else if (index == (int)PageId.Settings)
            {
                UpdateStateUi();
            }
        }

        private void ShowMain()
        {
            if (InvokeRequired)
            {
                BeginInvoke(new Action(ShowMain));
                return;
            }
            if (_isExiting)
            {
                return;
            }
            Show();
            if (WindowState == FormWindowState.Minimized)
            {
                WindowState = FormWindowState.Normal;
            }
            Activate();
            BringToFront();
            RefreshRunningUi(true);
            UpdateRealtimeUi(IdleDetector.GetIdleSeconds());
        }

        private void HideToTray(bool showBalloon)
        {
            if (_isExiting)
            {
                return;
            }
            Hide();
            if (showBalloon)
            {
                ShowTrayBalloon("GuardianProc", "已隐藏到系统托盘，自动守护仍在后台运行。", ToolTipIcon.None);
            }
        }

        private void StartShowListener()
        {
            if (_showEvent == null || _showThread != null)
            {
                return;
            }
            _showThread = new Thread(delegate()
            {
                while (!_isExiting)
                {
                    try
                    {
                        if (_showEvent.WaitOne(400))
                        {
                            if (_isExiting)
                            {
                                break;
                            }
                            try
                            {
                                BeginInvoke(new Action(ShowMain));
                            }
                            catch
                            {
                                break;
                            }
                        }
                    }
                    catch
                    {
                        break;
                    }
                }
            });
            _showThread.IsBackground = true;
            _showThread.Name = "GuardianProc.ShowListener";
            _showThread.Start();
        }

        private void ExitApplication()
        {
            if (_isExiting)
            {
                return;
            }
            DialogResult answer = MessageBox.Show(
                "退出后将停止自动守护，已添加的远控软件不会被关闭。\n\n确定要完全退出 GuardianProc 吗？",
                "退出 GuardianProc", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2);
            if (answer != DialogResult.Yes)
            {
                return;
            }
            _isExiting = true;
            if (_trayIcon != null)
            {
                _trayIcon.Visible = false;
            }
            Close();
            Application.Exit();
        }

        protected override void SetVisibleCore(bool value)
        {
            // 自启动时只创建句柄，不显示窗口。
            if (_startHidden)
            {
                _startHidden = false;
                if (!IsHandleCreated)
                {
                    CreateHandle();
                }
                base.SetVisibleCore(false);
                EnsureRuntimeInitialized();
                return;
            }
            base.SetVisibleCore(value);
        }

        private void EnsureRuntimeInitialized()
        {
            if (!_logsBound)
            {
                _logsBound = true;
                _logs.Changed += OnLogsChanged;
            }
            RenderLogs();
            StartShowListener();
            RefreshRunningUi(true);
            _idleSeconds = IdleDetector.GetIdleSeconds();
            UpdateStateUi();
            ApplyNativeThemeHints();
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            if (_shownOnce)
            {
                return;
            }
            _shownOnce = true;
            EnsureRuntimeInitialized();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!_isExiting && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                HideToTray(true);
                return;
            }
            SaveConfigSafe();
            if (_timer != null)
            {
                _timer.Stop();
            }
            if (_trayIcon != null)
            {
                _trayIcon.Visible = false;
            }
            base.OnFormClosing(e);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            if (_themeOverlay != null)
            {
                _themeOverlay.Cancel();
                _themeOverlay = null;
            }
            _themeAnimating = false;
            if (_timer != null)
            {
                _timer.Stop();
                _timer.Dispose();
                _timer = null;
            }
            if (_trayIcon != null)
            {
                _trayIcon.Visible = false;
                _trayIcon.Dispose();
                _trayIcon = null;
            }
            if (_trayMenu != null)
            {
                _trayMenu.Dispose();
                _trayMenu = null;
            }
            if (_toolTip != null)
            {
                _toolTip.Dispose();
            }
            base.OnFormClosed(e);
        }
    }

    internal class ModernColorTable : ProfessionalColorTable
    {
        public override Color ToolStripDropDownBackground { get { return Theme.Card; } }
        public override Color ImageMarginGradientBegin { get { return Theme.Card; } }
        public override Color ImageMarginGradientMiddle { get { return Theme.Card; } }
        public override Color ImageMarginGradientEnd { get { return Theme.Card; } }
        public override Color MenuBorder { get { return Theme.BorderStrong; } }
        public override Color MenuItemBorder { get { return Color.Transparent; } }
        public override Color MenuItemSelected { get { return Theme.AccentSoft; } }
        public override Color MenuItemSelectedGradientBegin { get { return Theme.AccentSoft; } }
        public override Color MenuItemSelectedGradientEnd { get { return Theme.AccentSoft; } }
        public override Color SeparatorDark { get { return Theme.Border; } }
        public override Color SeparatorLight { get { return Theme.Border; } }
    }

    internal class ModernMenuRenderer : ToolStripProfessionalRenderer
    {
        public ModernMenuRenderer() : base(new ModernColorTable())
        {
            RoundedEdges = false;
        }

        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (e.Item.Selected && e.Item.Enabled)
            {
                Ui.FillRound(g, new RectangleF(4f, 1f, e.Item.Width - 8f, e.Item.Height - 2f), 7f, Theme.AccentSoft);
            }
        }

        protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
        {
            int y = e.Item.Height / 2;
            using (Pen pen = new Pen(Theme.Border, 1f))
            {
                e.Graphics.DrawLine(pen, 12f, y, e.Item.Width - 12f, y);
            }
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            if (e.Item.Enabled)
            {
                e.TextColor = e.Item.Selected ? Theme.AccentDark : Theme.Text;
            }
            else
            {
                e.TextColor = Theme.Muted;
            }
            base.OnRenderItemText(e);
        }
    }
}
