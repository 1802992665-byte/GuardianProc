using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;

namespace RemoteGuard
{
    public class HeroPanel : Control
    {
        private bool _guardEnabled = true;
        private int _appCount;
        private int _enabledCount;
        private int _runningCount;
        private int _idleMinutes = 15;
        private double _idleSeconds;
        private bool _hasLastCheck;
        private DateTime _lastCheck;

        public HeroPanel()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Bg;
            Height = 150;
        }

        public void UpdateState(bool guardEnabled, int appCount, int enabledCount, int runningCount, int idleMinutes,
            double idleSeconds, bool hasLastCheck, DateTime lastCheck)
        {
            _guardEnabled = guardEnabled;
            _appCount = appCount;
            _enabledCount = enabledCount;
            _runningCount = runningCount;
            _idleMinutes = idleMinutes;
            _idleSeconds = idleSeconds;
            _hasLastCheck = hasLastCheck;
            _lastCheck = lastCheck;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            float w, h;
            Ui.BeginPaint(g, this, out w, out h);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            RectangleF rect = new RectangleF(0f, 0f, w, h);
            using (GraphicsPath path = Ui.RoundedPath(rect, 16f))
            {
                GraphicsState state = g.Save();
                g.SetClip(path);
                Color ink = Theme.IsDark ? Color.FromArgb(23, 43, 68) : Color.FromArgb(20, 38, 60);
                Color paper = Color.FromArgb(243, 237, 226);
                Color accent = _guardEnabled ? Color.FromArgb(232, 117, 61) : Color.FromArgb(218, 168, 88);
                using (SolidBrush bg = new SolidBrush(ink))
                {
                    g.FillPath(bg, path);
                }
                Ui.DrawRound(g, new RectangleF(0.5f, 0.5f, w - 1f, h - 1f), 16f,
                    Color.FromArgb(0, 0, 0, 0), Color.FromArgb(34, paper), 1f);

                // 右侧：一条细分隔线 + 品牌方印。
                using (Pen rule = new Pen(Color.FromArgb(34, paper), 1f))
                {
                    g.DrawLine(rule, w - 158f, 30f, w - 158f, h - 30f);
                }
                Ui.DrawBrandMark(g, new RectangleF(w - 130f, h / 2f - 48f, 96f, 96f), 27f);

                using (SolidBrush b = new SolidBrush(accent))
                {
                    g.FillEllipse(b, 26f, 21f, 6f, 6f);
                }
                Ui.DrawTextLeft(g, "GUARDIANPROC   /   实时状态", Theme.FHeroSmall, accent, 39f, 15f, w - 220f, 19f);

                string title;
                string desc;
                if (!_guardEnabled)
                {
                    title = "自动守护已暂停";
                    desc = "自动检查已暂停，已添加的软件不会因长时间无操作被自动拉起。";
                }
                else if (_appCount == 0)
                {
                    title = "自动守护已就绪";
                    desc = "请在「远控软件」中添加需要守护的程序，系统会按设定规则自动检查并拉起。";
                }
                else if (_enabledCount == 0)
                {
                    title = "自动守护已就绪";
                    desc = "清单中的软件已全部禁用，自动检查会跳过它们；启用至少一个后才会自动拉起。";
                }
                else
                {
                    title = "自动守护已启用";
                    desc = string.Format("电脑连续 {0} 分钟无操作后自动检查，未检测到任一已启用软件运行时将其全部拉起。", _idleMinutes);
                }
                Ui.DrawTextLeft(g, title, Theme.FHeroTitle, Color.FromArgb(247, 242, 232), 25f, 35f, w - 190f, 34f);
                Ui.DrawTextLeft(g, desc, Theme.FHeroDesc, Color.FromArgb(200, 207, 215), 26f, 72f, w - 188f, 24f);

                string info = "当前无操作 " + Ui.FormatDuration(TimeSpan.FromSeconds(_idleSeconds));
                info += "   ·   " + (_hasLastCheck ? "上次检查 " + Ui.FormatClock(_lastCheck) : "尚未执行检查");
                if (_appCount > 0)
                {
                    info += string.Format("   ·   运行中 {0}/{1}", _runningCount, _enabledCount);
                    int disabledCount = _appCount - _enabledCount;
                    if (disabledCount > 0)
                    {
                        info += string.Format("   ·   已禁用 {0} 个", disabledCount);
                    }
                }
                float infoWidth = Math.Min(w - 180f, Ui.MeasureWidth(g, info, Theme.FHeroInfo) + 28f);
                RectangleF chip = new RectangleF(24f, h - 42f, Math.Max(120f, infoWidth), 27f);
                Ui.FillRound(g, chip, 13.5f, Color.FromArgb(22, paper));
                Ui.DrawRound(g, new RectangleF(chip.X + 0.5f, chip.Y + 0.5f, chip.Width - 1f, chip.Height - 1f), 13.5f,
                    Color.FromArgb(0, 0, 0, 0), Color.FromArgb(38, paper), 1f);
                Ui.DrawTextLeft(g, info, Theme.FHeroInfo, Color.FromArgb(230, 223, 211), chip.X + 14f, chip.Y, chip.Width - 20f, chip.Height);

                g.Restore(state);
            }
        }
    }

    public class StatCard : Control
    {
        private string _caption;
        private string _value;
        private string _subtext;
        private readonly Glyph _glyph;
        private readonly Color _accent;
        private Color _valueColor;
        private Color _subColor;

        public StatCard(string caption, Glyph glyph, Color accent, string value, string subtext, Color valueColor, Color subColor)
        {
            _caption = caption ?? string.Empty;
            _glyph = glyph;
            _accent = accent;
            _value = value ?? string.Empty;
            _subtext = subtext ?? string.Empty;
            _valueColor = valueColor;
            _subColor = subColor;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Bg;
            Height = 86;
        }

        public void SetValue(string value, string subtext, Color valueColor, Color subColor)
        {
            _value = value ?? string.Empty;
            _subtext = subtext ?? string.Empty;
            _valueColor = valueColor;
            _subColor = subColor;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            float w, h;
            Ui.BeginPaint(g, this, out w, out h);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Ui.DrawRound(g, new RectangleF(0.5f, 0.5f, w - 1f, h - 1f), 14f, Theme.Card, Theme.Border, 1f);
            RectangleF iconRect = new RectangleF(16f, (h - 44f) / 2f, 44f, 44f);
            Ui.FillRound(g, iconRect, 12f, Ui.WithAlpha(_accent, 27));
            Ui.DrawGlyph(g, _glyph, new RectangleF(iconRect.X + 11f, iconRect.Y + 11f, 22f, 22f), _accent, 1.8f);

            float x = 74f;
            float width = w - x - 12f;
            Ui.DrawTextLeft(g, _caption, Theme.FSmall, Theme.Secondary, x, 10f, width, 19f);
            Ui.DrawTextLeft(g, _value, Theme.FStatValue, _valueColor, x, 27f, width, 30f);
            Ui.DrawTextLeft(g, _subtext, Theme.FItemSub, _subColor, x, 56f, width, 18f);
        }
    }

    public class QuickListPanel : Control
    {
        private List<WatchedApp> _apps = new List<WatchedApp>();
        private HashSet<string> _running = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        public event EventHandler ManageRequested;

        public QuickListPanel()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Bg;
            Cursor = Cursors.Hand;
        }

        public void SetData(List<WatchedApp> apps, HashSet<string> running)
        {
            _apps = apps == null ? new List<WatchedApp>() : new List<WatchedApp>(apps);
            _running = running ?? new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            Invalidate();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button == MouseButtons.Left && ClientRectangle.Contains(e.Location))
            {
                EventHandler handler = ManageRequested;
                if (handler != null)
                {
                    handler(this, EventArgs.Empty);
                }
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            float w, h;
            Ui.BeginPaint(g, this, out w, out h);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Ui.DrawRound(g, new RectangleF(0.5f, 0.5f, w - 1f, h - 1f), 14f, Theme.Card, Theme.Border, 1f);
            if (_apps.Count == 0)
            {
                float cy = h / 2f;
                RectangleF circle = new RectangleF(24f, cy - 27f, 54f, 54f);
                Ui.FillRound(g, circle, 27f, Theme.AccentSoft);
                Ui.DrawGlyph(g, Glyph.Plus, new RectangleF(39f, cy - 12f, 24f, 24f), Theme.Accent, 2f);
                Ui.DrawTextLeft(g, "还没有添加远控软件", Theme.FCardTitle, Theme.Text, 94f, cy - 28f, w - 220f, 26f);
                Ui.DrawTextLeft(g, "添加后会显示在这里，并实时显示每一个软件的运行状态。", Theme.FSmall, Theme.Secondary, 94f, cy - 2f, w - 260f, 22f);

                float linkW = 78f;
                RectangleF link = new RectangleF(w - 18f - linkW, cy - 17f, linkW, 34f);
                Ui.FillRound(g, link, 9f, Theme.AccentSoft);
                Ui.DrawTextLeft(g, "去添加", Theme.FSmallBold, Theme.AccentDark, link.X + 12f, link.Y, 40f, 34f);
                Ui.DrawGlyph(g, Glyph.ArrowRight, new RectangleF(link.Right - 25f, link.Y + 10f, 14f, 14f), Theme.AccentDark, 1.7f);
                return;
            }

            int visible = Math.Min(3, _apps.Count);
            bool hasMore = _apps.Count > 3;
            float hintH = hasMore ? 24f : 0f;
            float rowH = Math.Min(68f, (h - 14f - hintH) / visible);
            float total = rowH * visible + hintH;
            float y = (h - total) / 2f;

            for (int i = 0; i < visible; i++)
            {
                WatchedApp app = _apps[i];
                bool running = GuardEngine.IsAppRunning(app, _running);
                RectangleF iconRect = new RectangleF(18f, y + (rowH - 34f) / 2f, 34f, 34f);
                IconCache.DrawAppIcon(g, iconRect, app.Path, app.Name, 9f);

                float pillW = 76f;
                float pillH = 24f;
                RectangleF pill = new RectangleF(w - 18f - pillW, y + (rowH - pillH) / 2f, pillW, pillH);
                Color pillFill = running ? Theme.GreenSoft : Theme.GraySoft;
                Color pillFore = running ? Theme.Green : Theme.Secondary;
                Ui.FillRound(g, pill, 12f, pillFill);
                using (SolidBrush b = new SolidBrush(running ? Theme.Green : Theme.Muted))
                {
                    g.FillEllipse(b, pill.X + 11f, pill.Y + 9f, 6f, 6f);
                }
                Ui.DrawTextLeft(g, running ? "运行中" : "未运行", Theme.FSmallBold, pillFore, pill.X + 22f, pill.Y, pill.Width - 28f, pill.Height);

                float textX = 64f;
                float nameRight = pill.X - 12f;
                if (app.Disabled)
                {
                    float badgeW = Ui.MeasureWidth(g, "已禁用", Theme.FSmallBold) + 18f;
                    RectangleF badge = new RectangleF(nameRight - badgeW, y + rowH / 2f - 21f, badgeW, 21f);
                    Ui.FillRound(g, badge, 10.5f, Theme.AmberSoft);
                    Ui.DrawText(g, "已禁用", Theme.FSmallBold, Theme.Amber, badge, StringAlignment.Center, StringAlignment.Center);
                    nameRight -= badgeW + 8f;
                }
                float textW = nameRight - textX;
                Ui.DrawTextLeft(g, app.Name, Theme.FItemTitle, app.Disabled ? Theme.Secondary : Theme.Text, textX, y + rowH / 2f - 22f, textW, 23f);
                Ui.DrawTextLeft(g, app.Path, Theme.FItemSub, app.Disabled ? Theme.Muted : Theme.Secondary, textX, y + rowH / 2f + 1f, textW, 18f);

                if (i < visible - 1)
                {
                    using (Pen pen = new Pen(Theme.Divider, 1f))
                    {
                        g.DrawLine(pen, 64f, y + rowH - 1f, w - 18f, y + rowH - 1f);
                    }
                }
                y += rowH;
            }

            if (hasMore)
            {
                float hintY = h - hintH - 4f;
                Ui.DrawTextLeft(g, string.Format("还有 {0} 个软件未显示", _apps.Count - 3), Theme.FSmall, Theme.Secondary, 20f, hintY, w - 150f, 22f);
                Ui.DrawText(g, "查看全部", Theme.FSmallBold, Theme.AccentDark, new RectangleF(w - 104f, hintY, 62f, 22f), StringAlignment.Far, StringAlignment.Center);
                Ui.DrawGlyph(g, Glyph.ArrowRight, new RectangleF(w - 36f, hintY + 4f, 13f, 13f), Theme.AccentDark, 1.7f);
            }
        }
    }

    public class WatchedRow : Control
    {
        private readonly WatchedApp _app;
        private bool _running;
        private bool _missing;
        private bool _disabled;
        private int _hoverAction = -1;
        private RectangleF _launchRect;
        private RectangleF _closeRect;
        private RectangleF _toggleRect;
        private RectangleF _removeRect;
        private RectangleF _statusRect;

        public event EventHandler LaunchRequested;
        public event EventHandler CloseRequested;
        public event EventHandler ToggleDisabledRequested;
        public event EventHandler RemoveRequested;

        public WatchedRow(WatchedApp app)
        {
            _app = app;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Bg;
            Height = 68;
        }

        public WatchedApp App
        {
            get { return _app; }
        }

        public void SetState(bool running, bool missing, bool disabled)
        {
            if (_running != running || _missing != missing || _disabled != disabled)
            {
                _running = running;
                _missing = missing;
                _disabled = disabled;
                Invalidate();
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            ComputeRects();
        }

        private void ComputeRects()
        {
            float lw = Width / Ui.Scale;
            float lh = Height / Ui.Scale;
            float cy = lh / 2f;
            _removeRect = new RectangleF(lw - 14f - 46f, cy - 16f, 46f, 32f);
            _toggleRect = new RectangleF(_removeRect.X - 8f - 64f, cy - 16f, 64f, 32f);
            _closeRect = new RectangleF(_toggleRect.X - 8f - 56f, cy - 16f, 56f, 32f);
            _launchRect = new RectangleF(_closeRect.X - 8f - 56f, cy - 16f, 56f, 32f);
            _statusRect = new RectangleF(_launchRect.X - 14f - 76f, cy - 12f, 76f, 24f);
        }

        private int HitAction(Point p)
        {
            ComputeRects();
            PointF logical = new PointF(p.X / Ui.Scale, p.Y / Ui.Scale);
            if (!_missing && _launchRect.Contains(logical))
            {
                return 0;
            }
            // 关闭按钮仅在对应进程运行时可用。
            if (_running && _closeRect.Contains(logical))
            {
                return 1;
            }
            if (_toggleRect.Contains(logical))
            {
                // 禁用后仍可手动操作，只是拉起全部时跳过。
                return 2;
            }
            if (_removeRect.Contains(logical))
            {
                return 3;
            }
            return -1;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int hit = HitAction(e.Location);
            if (hit != _hoverAction)
            {
                _hoverAction = hit;
                Cursor = hit >= 0 ? Cursors.Hand : Cursors.Default;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_hoverAction != -1)
            {
                _hoverAction = -1;
                Cursor = Cursors.Default;
                Invalidate();
            }
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (e.Button != MouseButtons.Left)
            {
                return;
            }
            int hit = HitAction(e.Location);
            if (hit == 0)
            {
                EventHandler handler = LaunchRequested;
                if (handler != null)
                {
                    handler(this, EventArgs.Empty);
                }
            }
            else if (hit == 1)
            {
                EventHandler handler = CloseRequested;
                if (handler != null)
                {
                    handler(this, EventArgs.Empty);
                }
            }
            else if (hit == 2)
            {
                EventHandler handler = ToggleDisabledRequested;
                if (handler != null)
                {
                    handler(this, EventArgs.Empty);
                }
            }
            else if (hit == 3)
            {
                EventHandler handler = RemoveRequested;
                if (handler != null)
                {
                    handler(this, EventArgs.Empty);
                }
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            float w, h;
            Ui.BeginPaint(g, this, out w, out h);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            ComputeRects();
            Color border = _hoverAction >= 0 ? Theme.AccentBorder : (_disabled ? Theme.RowDisabledBorder : Theme.Border);
            Ui.DrawRound(g, new RectangleF(0.5f, 0.5f, w - 1f, h - 1f), 13f, Theme.Card, border, 1f);

            RectangleF iconRect = new RectangleF(14f, (h - 36f) / 2f, 36f, 36f);
            IconCache.DrawAppIcon(g, iconRect, _app.Path, _app.Name, 10f);

            float textX = 62f;
            float textW = Math.Max(60f, _statusRect.X - 12f - textX);
            float nameW = textW;
            if (_disabled)
            {
                float badgeW = Ui.MeasureWidth(g, "已禁用", Theme.FSmallBold) + 18f;
                RectangleF badge = new RectangleF(textX + textW - badgeW, 12f, badgeW, 20f);
                Ui.FillRound(g, badge, 10f, Theme.AmberSoft);
                Ui.DrawText(g, "已禁用", Theme.FSmallBold, Theme.Amber, badge, StringAlignment.Center, StringAlignment.Center);
                nameW = Math.Max(40f, textW - badgeW - 8f);
            }
            Ui.DrawTextLeft(g, _app.Name, Theme.FItemTitle, _disabled ? Theme.Secondary : Theme.Text, textX, 11f, nameW, 23f);
            Ui.DrawTextLeft(g, _app.Path, Theme.FItemSub, _disabled ? Theme.Muted : Theme.Secondary, textX, 34f, textW, 18f);

            Color pillFill;
            Color pillFore;
            Color dotColor;
            string statusText;
            if (_missing)
            {
                pillFill = Theme.RedSoft;
                pillFore = Theme.Red;
                dotColor = Theme.Red;
                statusText = "文件缺失";
            }
            else if (_running)
            {
                pillFill = Theme.GreenSoft;
                pillFore = Theme.Green;
                dotColor = Theme.Green;
                statusText = "运行中";
            }
            else
            {
                pillFill = Theme.GraySoft;
                pillFore = Theme.Secondary;
                dotColor = Theme.Muted;
                statusText = "未运行";
            }
            Ui.FillRound(g, _statusRect, 12f, pillFill);
            using (SolidBrush b = new SolidBrush(dotColor))
            {
                g.FillEllipse(b, _statusRect.X + 11f, _statusRect.Y + 9f, 6f, 6f);
            }
            Ui.DrawTextLeft(g, statusText, Theme.FSmallBold, pillFore, _statusRect.X + 22f, _statusRect.Y, _statusRect.Width - 26f, _statusRect.Height);

            if (_missing)
            {
                Ui.FillRound(g, _launchRect, 8f, Theme.GraySoft);
                Ui.DrawText(g, "启动", Theme.FSmallBold, Theme.Muted, _launchRect, StringAlignment.Center, StringAlignment.Center, false, false);
            }
            else
            {
                Ui.FillRound(g, _launchRect, 8f, _hoverAction == 0 ? Theme.AccentSoft2 : Theme.AccentSoft);
                Ui.DrawText(g, "启动", Theme.FSmallBold, Theme.AccentDark, _launchRect, StringAlignment.Center, StringAlignment.Center, false, false);
            }

            if (_running)
            {
                Ui.FillRound(g, _closeRect, 8f, _hoverAction == 1 ? Theme.RedSoftHover : Theme.RedSoft);
                Ui.DrawText(g, "关闭", Theme.FSmallBold, Theme.Red, _closeRect, StringAlignment.Center, StringAlignment.Center, false, false);
            }
            else
            {
                Ui.FillRound(g, _closeRect, 8f, Theme.GraySoft);
                Ui.DrawText(g, "关闭", Theme.FSmallBold, Theme.Muted, _closeRect, StringAlignment.Center, StringAlignment.Center, false, false);
            }

            if (_disabled)
            {
                Ui.FillRound(g, _toggleRect, 8f, _hoverAction == 2 ? Theme.AmberSoftHover : Theme.AmberSoft);
                Ui.DrawText(g, "启用", Theme.FSmallBold, Theme.Amber, _toggleRect, StringAlignment.Center, StringAlignment.Center, false, false);
            }
            else
            {
                Ui.FillRound(g, _toggleRect, 8f, _hoverAction == 2 ? Theme.GraySoftHover : Theme.GraySoft);
                Ui.DrawText(g, "禁用", Theme.FSmallBold, _hoverAction == 2 ? Theme.Amber : Theme.Secondary, _toggleRect, StringAlignment.Center, StringAlignment.Center, false, false);
            }

            if (_hoverAction == 3)
            {
                Ui.FillRound(g, _removeRect, 8f, Theme.RedSoft);
            }
            Ui.DrawText(g, "移除", Theme.FSmallBold, _hoverAction == 3 ? Theme.Red : Theme.Secondary, _removeRect, StringAlignment.Center, StringAlignment.Center, false, false);
        }
    }

    public class DropZone : Control
    {
        private readonly RoundedButton _browseButton;
        private bool _hover;
        private bool _dragOver;

        public event EventHandler BrowseRequested;
        public event Action<string[]> FilesDropped;

        public DropZone()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Bg;
            Height = 86;
            AllowDrop = true;

            _browseButton = new RoundedButton();
            _browseButton.Kind = ButtonKind.Outline;
            _browseButton.Glyph = Glyph.Folder;
            _browseButton.Text = "选择文件";
            _browseButton.Size = new Size(108, 34);
            _browseButton.Click += delegate
            {
                EventHandler handler = BrowseRequested;
                if (handler != null)
                {
                    handler(this, EventArgs.Empty);
                }
            };
            Controls.Add(_browseButton);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (_browseButton == null)
            {
                return;
            }
            _browseButton.Location = new Point(Width - Ui.SI(18) - _browseButton.Width, (Height - _browseButton.Height) / 2);
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            _hover = true;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hover = false;
            Invalidate();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            Cursor = Cursors.Hand;
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (e.Button == MouseButtons.Left && ClientRectangle.Contains(e.Location))
            {
                EventHandler handler = BrowseRequested;
                if (handler != null)
                {
                    handler(this, EventArgs.Empty);
                }
            }
        }

        protected override void OnDragEnter(DragEventArgs dr)
        {
            base.OnDragEnter(dr);
            if (dr.Data != null && dr.Data.GetDataPresent(DataFormats.FileDrop))
            {
                dr.Effect = DragDropEffects.Copy;
                _dragOver = true;
                Invalidate();
            }
            else
            {
                dr.Effect = DragDropEffects.None;
            }
        }

        protected override void OnDragOver(DragEventArgs dr)
        {
            base.OnDragOver(dr);
            dr.Effect = dr.Data != null && dr.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
        }

        protected override void OnDragLeave(EventArgs e)
        {
            base.OnDragLeave(e);
            _dragOver = false;
            _hover = false;
            Invalidate();
        }

        protected override void OnDragDrop(DragEventArgs dr)
        {
            base.OnDragDrop(dr);
            _dragOver = false;
            Invalidate();
            if (dr.Data == null || !dr.Data.GetDataPresent(DataFormats.FileDrop))
            {
                return;
            }
            string[] files = dr.Data.GetData(DataFormats.FileDrop) as string[];
            if (files == null || files.Length == 0)
            {
                return;
            }
            Action<string[]> handler = FilesDropped;
            if (handler != null)
            {
                handler(files);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            float w, h;
            Ui.BeginPaint(g, this, out w, out h);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Color fill = _dragOver ? Theme.DropActiveBg : (_hover ? Theme.DropHoverBg : Theme.Card);
            Color border = _dragOver ? Theme.Accent : (_hover ? Theme.AccentBorder : Theme.BorderStrong);
            Ui.DrawDashedRound(g, new RectangleF(1.2f, 1.2f, w - 2.4f, h - 2.4f), 14f, border, fill);

            float cy = h / 2f;
            RectangleF badge = new RectangleF(20f, cy - 22f, 44f, 44f);
            Ui.FillRound(g, badge, 13f, _dragOver ? Theme.Accent : Theme.AccentSoft);
            Ui.DrawGlyph(g, Glyph.Plus, new RectangleF(32f, cy - 10f, 20f, 20f), _dragOver ? Color.White : Theme.Accent, 2f);

            float textX = 78f;
            float textW = w - textX - (_browseButton.Width / Ui.Scale) - 34f;
            Ui.DrawTextLeft(g, _dragOver ? "松开鼠标，添加到守护清单" : "将远控软件的 .exe 拖到这里", Theme.FItemTitle, Theme.Text, textX, cy - 24f, textW, 24f);
            Ui.DrawTextLeft(g, "一次可添加多个程序，也支持拖入桌面快捷方式", Theme.FSmall, Theme.Secondary, textX, cy, textW, 20f);
        }
    }

    public class CandidateRow : Control
    {
        private readonly ScanCandidate _candidate;
        private bool _checked;
        private bool _hover;

        public event EventHandler CheckedChanged;

        public CandidateRow(ScanCandidate candidate)
        {
            _candidate = candidate;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.CardAlt;
            Height = 64;
            Cursor = candidate.AlreadyAdded ? Cursors.Default : Cursors.Hand;
        }

        public ScanCandidate Candidate
        {
            get { return _candidate; }
        }

        public bool Checked
        {
            get { return _checked; }
            set
            {
                if (_candidate.AlreadyAdded)
                {
                    _checked = false;
                }
                else
                {
                    _checked = value;
                }
                Invalidate();
            }
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            _hover = true;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hover = false;
            Invalidate();
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (e.Button != MouseButtons.Left || _candidate.AlreadyAdded)
            {
                return;
            }
            _checked = !_checked;
            _candidate.Selected = _checked;
            Invalidate();
            EventHandler handler = CheckedChanged;
            if (handler != null)
            {
                handler(this, EventArgs.Empty);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            float w, h;
            Ui.BeginPaint(g, this, out w, out h);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            bool added = _candidate.AlreadyAdded;
            Color cardFill = added ? Theme.CandidateAddedBg : (_checked ? Theme.CandidateSelectedBg : Theme.Card);
            Color border = _checked ? Theme.Accent : (_hover && !added ? Theme.AccentBorder : Theme.Border);
            Ui.DrawRound(g, new RectangleF(0.5f, 0.5f, w - 1f, h - 1f), 12f, cardFill, border, _checked ? 1.4f : 1f);

            RectangleF box = new RectangleF(14f, (h - 20f) / 2f, 20f, 20f);
            if (added)
            {
                Ui.FillRound(g, box, 6f, Theme.CheckboxDisabled);
                Ui.DrawGlyph(g, Glyph.Check, new RectangleF(box.X + 4f, box.Y + 4f, 12f, 12f), Color.White, 1.7f);
            }
            else if (_checked)
            {
                Ui.FillRound(g, box, 6f, Theme.Accent);
                Ui.DrawGlyph(g, Glyph.Check, new RectangleF(box.X + 4f, box.Y + 4f, 12f, 12f), Color.White, 1.9f);
            }
            else
            {
                Ui.DrawRound(g, box, 6f, Theme.Card, Theme.BorderStrong, 1.2f);
            }

            string tagText = added ? "已在清单" : _candidate.Source;
            float tagW = Ui.MeasureWidth(g, tagText, Theme.FSmallBold) + 22f;
            RectangleF tag = new RectangleF(w - 14f - tagW, (h - 24f) / 2f, tagW, 24f);
            Ui.FillRound(g, tag, 12f, added ? Theme.GraySoft : Theme.AccentSoft);
            Ui.DrawText(g, tagText, Theme.FSmallBold, added ? Theme.Secondary : Theme.AccentDark, tag, StringAlignment.Center, StringAlignment.Center);

            RectangleF iconRect = new RectangleF(46f, (h - 36f) / 2f, 36f, 36f);
            IconCache.DrawAppIcon(g, iconRect, _candidate.Path, _candidate.Name, 10f);

            float textX = 94f;
            float textW = tag.X - 12f - textX;
            Color nameColor = added ? Theme.Secondary : Theme.Text;
            Ui.DrawTextLeft(g, _candidate.Name, Theme.FItemTitle, nameColor, textX, 10f, textW, 23f);
            Ui.DrawTextLeft(g, _candidate.Path, Theme.FItemSub, added ? Theme.Muted : Theme.Secondary, textX, 33f, textW, 18f);
        }
    }

    public class EmptyStatePanel : Control
    {
        private readonly string _title;
        private readonly string _line1;
        private readonly string _line2;
        private readonly bool _isError;

        public EmptyStatePanel(string title, string line1, string line2, bool isError)
        {
            _title = title ?? string.Empty;
            _line1 = line1 ?? string.Empty;
            _line2 = line2 ?? string.Empty;
            _isError = isError;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.CardAlt;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            float w, h;
            Ui.BeginPaint(g, this, out w, out h);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (SolidBrush bg = new SolidBrush(BackColor))
            {
                g.FillRectangle(bg, 0f, 0f, w, h);
            }
            float cy = h / 2f;
            Color accent = _isError ? Theme.Amber : Theme.Accent;
            RectangleF circle = new RectangleF(w / 2f - 36f, cy - 110f, 72f, 72f);
            Ui.FillRound(g, circle, 36f, Ui.WithAlpha(accent, 26));
            Ui.DrawGlyph(g, _isError ? Glyph.Info : Glyph.Search, new RectangleF(circle.X + 22f, circle.Y + 22f, 28f, 28f), accent, 2f);
            Ui.DrawText(g, _title, Theme.FCardTitle, Theme.Text, new RectangleF(30f, cy - 26f, w - 60f, 28f), StringAlignment.Center, StringAlignment.Center);
            Ui.DrawText(g, _line1, Theme.FBody, Theme.Secondary, new RectangleF(40f, cy + 6f, w - 80f, 24f), StringAlignment.Center, StringAlignment.Center);
            Ui.DrawText(g, _line2, Theme.FBody, Theme.Secondary, new RectangleF(40f, cy + 32f, w - 80f, 24f), StringAlignment.Center, StringAlignment.Center);
        }
    }

    public class VerticalStackPanel : Panel
    {
        private bool _laying;

        public VerticalStackPanel()
        {
            AutoScroll = true;
            BackColor = Theme.Bg;
            Padding = new Padding(0, 2, 0, 4);
        }

        public void AddRow(Control row)
        {
            row.Margin = new Padding(0, 0, 0, Ui.SI(8));
            Controls.Add(row);
            LayoutRows();
        }

        public void ClearRows()
        {
            SuspendLayout();
            while (Controls.Count > 0)
            {
                Control c = Controls[0];
                Controls.RemoveAt(0);
                c.Dispose();
            }
            AutoScrollPosition = new Point(0, 0);
            ResumeLayout(false);
            LayoutRows();
        }

        public void LayoutRows()
        {
            if (_laying || Width <= 0 || Height <= 0)
            {
                return;
            }
            _laying = true;
            try
            {
                int total = Padding.Top + Padding.Bottom;
                foreach (Control c in Controls)
                {
                    total += c.Height + c.Margin.Top + c.Margin.Bottom;
                }
                AutoScrollMinSize = new Size(0, total);
                bool needScroll = total > ClientSize.Height;
                int reserve = needScroll ? SystemInformation.VerticalScrollBarWidth : 0;
                int width = ClientSize.Width - Padding.Horizontal - reserve - 2;
                if (width < 80)
                {
                    width = 80;
                }
                int y = AutoScrollPosition.Y + Padding.Top;
                foreach (Control c in Controls)
                {
                    y += c.Margin.Top;
                    c.SetBounds(Padding.Left, y, width, c.Height);
                    y += c.Height + c.Margin.Bottom;
                }
            }
            finally
            {
                _laying = false;
            }
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            LayoutRows();
        }

        protected override void OnResize(EventArgs eventargs)
        {
            base.OnResize(eventargs);
            LayoutRows();
        }
    }
}
