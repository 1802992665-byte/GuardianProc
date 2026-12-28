using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace RemoteGuard
{
    public class CardPanel : Panel
    {
        private int _cornerRadius = 14;
        private Color _borderColor = Theme.Border;
        private float _borderWidth = 1f;

        public CardPanel()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Card;
        }

        public int CornerRadius
        {
            get { return _cornerRadius; }
            set { _cornerRadius = value; UpdateShape(); Invalidate(); }
        }

        public Color BorderColor
        {
            get { return _borderColor; }
            set { _borderColor = value; Invalidate(); }
        }

        public float BorderWidth
        {
            get { return _borderWidth; }
            set { _borderWidth = value; Invalidate(); }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            UpdateShape();
        }

        protected override void OnResize(EventArgs eventargs)
        {
            base.OnResize(eventargs);
            UpdateShape();
        }

        private void UpdateShape()
        {
            if (Width <= 0 || Height <= 0)
            {
                return;
            }
            Region old = Region;
            using (GraphicsPath path = Ui.RoundedPath(new RectangleF(0f, 0f, Width, Height), _cornerRadius * Ui.Scale))
            {
                Region = new Region(path);
            }
            if (old != null)
            {
                old.Dispose();
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (_borderColor.A > 0 && _borderWidth > 0f)
            {
                Graphics g = e.Graphics;
                float w, h;
                Ui.BeginPaint(g, this, out w, out h);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                RectangleF rect = new RectangleF(_borderWidth / 2f, _borderWidth / 2f, w - _borderWidth, h - _borderWidth);
                using (GraphicsPath path = Ui.RoundedPath(rect, Math.Max(0f, _cornerRadius - _borderWidth / 2f)))
                using (Pen pen = new Pen(_borderColor, _borderWidth))
                {
                    g.DrawPath(pen, path);
                }
            }
        }
    }

    public class RoundedButton : Button
    {
        private ButtonKind _kind = ButtonKind.Primary;
        private Glyph _glyph = Glyph.None;
        private bool _hover;
        private bool _pressed;

        public RoundedButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor | ControlStyles.Selectable, true);
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            UseVisualStyleBackColor = false;
            BackColor = Color.Transparent;
            Font = Theme.FButton;
            Size = new Size(108, 36);
            Cursor = Cursors.Hand;
            TabStop = true;
            UseMnemonic = false;
        }

        public ButtonKind Kind
        {
            get { return _kind; }
            set { _kind = value; Invalidate(); }
        }

        public Glyph Glyph
        {
            get { return _glyph; }
            set { _glyph = value; Invalidate(); }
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
            _pressed = false;
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs mevent)
        {
            base.OnMouseDown(mevent);
            if (mevent.Button == MouseButtons.Left)
            {
                _pressed = true;
                Invalidate();
            }
        }

        protected override void OnMouseUp(MouseEventArgs mevent)
        {
            base.OnMouseUp(mevent);
            _pressed = false;
            Invalidate();
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            Cursor = Enabled ? Cursors.Hand : Cursors.Default;
            Invalidate();
        }

        protected override void OnTextChanged(EventArgs e)
        {
            base.OnTextChanged(e);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs pevent)
        {
            Graphics g = pevent.Graphics;
            // 透明背景需先填充父容器底色。
            Color parentColor = Parent != null ? Parent.BackColor : Theme.Bg;
            if (parentColor.A > 0)
            {
                using (SolidBrush clear = new SolidBrush(parentColor))
                {
                    g.FillRectangle(clear, ClientRectangle);
                }
            }
            float w, h;
            Ui.BeginPaint(g, this, out w, out h);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Color back, hover, press, fore, border;
            GetPalette(out back, out hover, out press, out fore, out border);

            Color fillColor;
            Color borderColor;
            Color foreColor;
            if (!Enabled)
            {
                if (_kind == ButtonKind.Ghost || _kind == ButtonKind.Hero)
                {
                    fillColor = Color.Transparent;
                    borderColor = Color.Transparent;
                }
                else if (_kind == ButtonKind.Outline || _kind == ButtonKind.DangerOutline)
                {
                    fillColor = Theme.CardAlt;
                    borderColor = Theme.Border;
                }
                else
                {
                    fillColor = Theme.DisabledSurface;
                    borderColor = Color.Transparent;
                }
                foreColor = Theme.Muted;
            }
            else
            {
                fillColor = _pressed ? press : (_hover ? hover : back);
                borderColor = border;
                foreColor = fore;
            }

            RectangleF rect = new RectangleF(0.5f, 0.5f, w - 1f, h - 1f);
            float radius = h >= 34 ? 9f : 8f;
            Ui.DrawRound(g, rect, radius, fillColor, borderColor, 1f);

            float glyphSize = 16f;
            bool hasGlyph = _glyph != Glyph.None;
            float gap = hasGlyph && !string.IsNullOrEmpty(Text) ? 6f : 0f;
            float textWidth = Ui.MeasureWidth(g, Text, Font);
            float glyphBox = hasGlyph ? glyphSize : 0f;
            float total = glyphBox + gap + textWidth;
            float maxText = Math.Max(0f, w - 18f - glyphBox - gap);
            string drawText = Text ?? string.Empty;
            if (textWidth > maxText && maxText > 0f)
            {
                drawText = Ui.FitText(g, drawText, Font, maxText);
                textWidth = Ui.MeasureWidth(g, drawText, Font);
                total = glyphBox + gap + textWidth;
            }
            float startX = (w - total) / 2f;
            if (hasGlyph)
            {
                Ui.DrawGlyph(g, _glyph, new RectangleF(startX, (h - glyphSize) / 2f, glyphSize, glyphSize), foreColor, 1.7f);
            }
            if (!string.IsNullOrEmpty(drawText))
            {
                Ui.DrawText(g, drawText, Font, foreColor,
                    new RectangleF(startX + glyphBox + gap, 0f, textWidth + 4f, h),
                    StringAlignment.Near, StringAlignment.Center, false, false);
            }
        }

        private void GetPalette(out Color back, out Color hover, out Color press, out Color fore, out Color border)
        {
            switch (_kind)
            {
                case ButtonKind.Outline:
                    back = Theme.Card;
                    hover = Theme.OutlineHover;
                    press = Theme.OutlinePress;
                    fore = Theme.AccentDark;
                    border = Theme.AccentBorder;
                    break;
                case ButtonKind.Soft:
                    back = Theme.AccentSoft;
                    hover = Theme.SoftHover;
                    press = Theme.SoftPress;
                    fore = Theme.AccentDark;
                    border = Color.Transparent;
                    break;
                case ButtonKind.Ghost:
                    back = Color.Transparent;
                    hover = Theme.SurfaceHover;
                    press = Theme.SurfacePress;
                    fore = Theme.Secondary;
                    border = Color.Transparent;
                    break;
                case ButtonKind.DangerOutline:
                    back = Theme.Card;
                    hover = Theme.DangerHover;
                    press = Theme.DangerPress;
                    fore = Theme.Red;
                    border = Theme.DangerBorder;
                    break;
                case ButtonKind.DangerSoft:
                    back = Theme.RedSoft;
                    hover = Theme.RedSoftHover;
                    press = Theme.RedSoftPress;
                    fore = Theme.Red;
                    border = Color.Transparent;
                    break;
                case ButtonKind.Hero:
                    back = Color.FromArgb(36, 255, 255, 255);
                    hover = Color.FromArgb(56, 255, 255, 255);
                    press = Color.FromArgb(24, 255, 255, 255);
                    fore = Color.White;
                    border = Color.FromArgb(78, 255, 255, 255);
                    break;
                case ButtonKind.Chip:
                    back = Theme.ChipBg;
                    hover = Theme.ChipHover;
                    press = Theme.ChipPress;
                    fore = Theme.Secondary;
                    border = Theme.Border;
                    break;
                case ButtonKind.ChipActive:
                    back = Theme.AccentSoft;
                    hover = Theme.ChipActiveHover;
                    press = Theme.ChipActivePress;
                    fore = Theme.AccentDark;
                    border = Theme.ChipBorder;
                    break;
                default:
                    back = Theme.Accent;
                    hover = Theme.AccentHover;
                    press = Theme.AccentPress;
                    fore = Color.White;
                    border = Color.Transparent;
                    break;
            }
        }
    }

    public class IconButton : Control
    {
        private Glyph _glyph = Glyph.Close;
        private bool _hover;
        private bool _pressed;
        private bool _closeLook;

        public IconButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor | ControlStyles.Selectable, true);
            BackColor = Color.Transparent;
            Size = new Size(32, 32);
            Cursor = Cursors.Hand;
            TabStop = true;
        }

        public Glyph Glyph
        {
            get { return _glyph; }
            set { _glyph = value; Invalidate(); }
        }

        public bool CloseLook
        {
            get { return _closeLook; }
            set { _closeLook = value; Invalidate(); }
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
            _pressed = false;
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left)
            {
                _pressed = true;
                Invalidate();
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            _pressed = false;
            Invalidate();
            if (e.Button == MouseButtons.Left && ClientRectangle.Contains(e.Location) && Enabled)
            {
                OnClick(EventArgs.Empty);
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space)
            {
                OnClick(EventArgs.Empty);
                e.Handled = true;
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            float w, h;
            Ui.BeginPaint(g, this, out w, out h);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (_hover)
            {
                Color bg = _closeLook ? Theme.RedSoft : Theme.SurfaceHover;
                if (_pressed)
                {
                    bg = _closeLook ? Theme.RedSoftHover : Theme.SurfacePress;
                }
                Ui.FillRound(g, new RectangleF(0f, 0f, w, h), 8f, bg);
            }
            Color fore = _closeLook && _hover ? Theme.Red : (_hover ? Theme.AccentDark : Theme.Secondary);
            float size = 15f;
            Ui.DrawGlyph(g, _glyph, new RectangleF((w - size) / 2f, (h - size) / 2f, size, size), fore, 1.6f);
        }
    }

    public class ToggleSwitch : Control
    {
        private bool _checked;
        private bool _hover;

        public event EventHandler CheckedChanged;

        public ToggleSwitch()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor | ControlStyles.Selectable, true);
            BackColor = Color.Transparent;
            Size = new Size(46, 26);
            Cursor = Cursors.Hand;
            TabStop = true;
        }

        public bool Checked
        {
            get { return _checked; }
            set
            {
                bool next = value;
                if (_checked == next)
                {
                    return;
                }
                _checked = next;
                Invalidate();
                EventHandler handler = CheckedChanged;
                if (handler != null)
                {
                    handler(this, EventArgs.Empty);
                }
            }
        }

        public void SetCheckedSilent(bool value)
        {
            _checked = value;
            Invalidate();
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

        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            if (Enabled)
            {
                Checked = !Checked;
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space)
            {
                if (Enabled)
                {
                    Checked = !Checked;
                }
                e.Handled = true;
            }
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            Cursor = Enabled ? Cursors.Hand : Cursors.Default;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            float w, h;
            Ui.BeginPaint(g, this, out w, out h);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Color track;
            if (!Enabled)
            {
                track = Theme.ControlTrackDisabled;
            }
            else if (_checked)
            {
                track = _hover ? Theme.AccentHover : Theme.Accent;
            }
            else
            {
                track = _hover ? Theme.ControlTrackHover : Theme.ControlTrack;
            }
            Ui.FillRound(g, new RectangleF(0f, 0f, w, h), h / 2f, track);
            float knob = h - 6f;
            float x = _checked ? w - knob - 3f : 3f;
            Ui.FillRound(g, new RectangleF(x, 4f, knob, knob), knob / 2f, Color.FromArgb(36, 0, 0, 0));
            Ui.FillRound(g, new RectangleF(x, 3f, knob, knob), knob / 2f, Color.White);
        }
    }

    public class SettingRow : Control
    {
        private readonly string _title;
        private readonly string _description;
        private readonly string _fixedText;
        private readonly ToggleSwitch _toggle;
        private bool _hover;

        public event EventHandler ToggleChanged;

        public SettingRow(string title, string description, bool hasToggle, string fixedText, bool initialChecked)
        {
            _title = title ?? string.Empty;
            _description = description ?? string.Empty;
            _fixedText = fixedText ?? string.Empty;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Theme.Card;
            Height = 48;
            if (hasToggle)
            {
                _toggle = new ToggleSwitch();
                _toggle.SetCheckedSilent(initialChecked);
                _toggle.CheckedChanged += delegate
                {
                    EventHandler handler = ToggleChanged;
                    if (handler != null)
                    {
                        handler(this, EventArgs.Empty);
                    }
                };
                Controls.Add(_toggle);
                Cursor = Cursors.Hand;
            }
        }

        public bool Checked
        {
            get { return _toggle != null && _toggle.Checked; }
            set
            {
                if (_toggle != null)
                {
                    _toggle.Checked = value;
                }
            }
        }

        public void SetCheckedSilent(bool value)
        {
            if (_toggle != null)
            {
                _toggle.SetCheckedSilent(value);
            }
        }

        public void SetToggleEnabled(bool enabled)
        {
            if (_toggle != null)
            {
                _toggle.Enabled = enabled;
                Cursor = enabled ? Cursors.Hand : Cursors.Default;
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (_toggle != null)
            {
                _toggle.Location = new Point(Width - _toggle.Width, (Height - _toggle.Height) / 2);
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

        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            if (_toggle != null && _toggle.Enabled)
            {
                _toggle.Checked = !_toggle.Checked;
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            float w, h;
            Ui.BeginPaint(g, this, out w, out h);
            if (_hover && _toggle != null)
            {
                using (SolidBrush brush = new SolidBrush(Theme.CardHover))
                {
                    g.FillRectangle(brush, 0f, 0f, w, h);
                }
            }
            float rightSpace = _toggle != null ? 62f : 118f;
            Ui.DrawTextLeft(g, _title, Theme.FBodyBold, Theme.Text, 0f, 3f, w - rightSpace, 22f);
            Ui.DrawTextLeft(g, _description, Theme.FSmall, Theme.Secondary, 0f, 23f, w - rightSpace, 19f);
            if (_fixedText.Length > 0)
            {
                float tw = Ui.MeasureWidth(g, _fixedText, Theme.FSmallBold);
                float pw = tw + 22f;
                RectangleF pill = new RectangleF(w - pw, (h - 24f) / 2f, pw, 24f);
                Ui.FillRound(g, pill, 12f, Theme.GreenSoft);
                Ui.DrawText(g, _fixedText, Theme.FSmallBold, Theme.Green, pill, StringAlignment.Center, StringAlignment.Center);
            }
            using (Pen pen = new Pen(Theme.Divider, 1f))
            {
                g.DrawLine(pen, 0f, h - 1f, w, h - 1f);
            }
        }
    }

    public class MinuteStepper : Control
    {
        private readonly TextBox _box;
        private int _value = 15;
        private int _minimum = 1;
        private int _maximum = 1440;
        private int _hoverZone;
        private bool _settingText;

        public event EventHandler ValueChanged;

        public MinuteStepper()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Card;
            Size = new Size(128, 38);
            TabStop = false;
            _box = new TextBox();
            _box.BorderStyle = BorderStyle.None;
            _box.TextAlign = HorizontalAlignment.Center;
            _box.Font = new Font("Segoe UI", 11.25f, FontStyle.Bold, GraphicsUnit.Point);
            _box.ForeColor = Theme.Text;
            _box.BackColor = Theme.InputBg;
            _box.MaxLength = 4;
            _box.TabStop = true;
            _box.Text = "15";
            _box.KeyPress += OnBoxKeyPress;
            _box.KeyDown += OnBoxKeyDown;
            _box.Enter += delegate { Invalidate(); };
            _box.Leave += delegate { CommitValue(true); Invalidate(); };
            _box.MouseWheel += OnBoxMouseWheel;
            Controls.Add(_box);
            MouseWheel += OnStepperMouseWheel;
        }

        public int Value
        {
            get { return _value; }
            set { SetValue(value, true); }
        }

        public int Minimum
        {
            get { return _minimum; }
            set { _minimum = value; }
        }

        public int Maximum
        {
            get { return _maximum; }
            set { _maximum = value; }
        }

        public void SetValueSilent(int value)
        {
            SetValue(value, false);
        }

        private void SetValue(int value, bool raise)
        {
            int clamped = Math.Max(_minimum, Math.Min(_maximum, value));
            bool changed = clamped != _value;
            _value = clamped;
            SyncText();
            Invalidate();
            if (changed && raise)
            {
                EventHandler handler = ValueChanged;
                if (handler != null)
                {
                    handler(this, EventArgs.Empty);
                }
            }
        }

        private void SyncText()
        {
            _settingText = true;
            _box.Text = _value.ToString();
            _box.SelectionStart = _box.Text.Length;
            _settingText = false;
        }

        private void CommitValue(bool raise)
        {
            if (_settingText)
            {
                return;
            }
            int parsed;
            int next = _value;
            if (int.TryParse(_box.Text.Trim(), out parsed))
            {
                next = Math.Max(_minimum, Math.Min(_maximum, parsed));
            }
            bool changed = next != _value;
            _value = next;
            SyncText();
            Invalidate();
            if (changed && raise)
            {
                EventHandler handler = ValueChanged;
                if (handler != null)
                {
                    handler(this, EventArgs.Empty);
                }
            }
        }

        private void Nudge(int delta)
        {
            CommitValue(false);
            Value = _value + delta;
            if (_box.Focused)
            {
                _box.SelectAll();
            }
        }

        private void OnBoxKeyPress(object sender, KeyPressEventArgs e)
        {
            if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar))
            {
                e.Handled = true;
            }
        }

        private void OnBoxKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                CommitValue(true);
                _box.SelectAll();
                e.SuppressKeyPress = true;
            }
            else if (e.KeyCode == Keys.Escape)
            {
                SyncText();
                _box.SelectAll();
                e.SuppressKeyPress = true;
            }
            else if (e.KeyCode == Keys.Up)
            {
                Nudge(1);
                e.SuppressKeyPress = true;
            }
            else if (e.KeyCode == Keys.Down)
            {
                Nudge(-1);
                e.SuppressKeyPress = true;
            }
        }

        private void OnBoxMouseWheel(object sender, MouseEventArgs e)
        {
            if (!_box.Focused)
            {
                return;
            }
            Nudge(e.Delta > 0 ? 1 : -1);
        }

        private void OnStepperMouseWheel(object sender, MouseEventArgs e)
        {
            Nudge(e.Delta > 0 ? 1 : -1);
            if (_box.Focused)
            {
                _box.SelectAll();
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            PositionEditBox();
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            PositionEditBox();
        }

        private void PositionEditBox()
        {
            if (_box != null)
            {
                int boxHeight = _box.PreferredHeight;
                _box.SetBounds(Ui.SI(38), (Height - boxHeight) / 2, Math.Max(Ui.SI(20), Width - Ui.SI(76)), boxHeight);
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int zonePixels = Ui.SI(36);
            int zone = e.X < zonePixels ? -1 : (e.X > Width - zonePixels ? 1 : 0);
            if (zone != _hoverZone)
            {
                _hoverZone = zone;
                Invalidate();
            }
            Cursor = zone != 0 ? Cursors.Hand : Cursors.Default;
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_hoverZone != 0)
            {
                _hoverZone = 0;
                Invalidate();
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left)
            {
                return;
            }
            int zonePixels = Ui.SI(36);
            if (e.X < zonePixels)
            {
                Nudge(-1);
            }
            else if (e.X > Width - zonePixels)
            {
                Nudge(1);
            }
            else
            {
                _box.Focus();
                _box.SelectAll();
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            float w, h;
            Ui.BeginPaint(g, this, out w, out h);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Color border = _box.Focused ? Theme.Accent : (_hoverZone != 0 ? Theme.AccentBorder : Theme.BorderStrong);
            Ui.DrawRound(g, new RectangleF(0.5f, 0.5f, w - 1f, h - 1f), 9f, Theme.InputBg, border, _box.Focused ? 1.5f : 1f);
            using (Pen sep = new Pen(Theme.Border, 1f))
            {
                g.DrawLine(sep, 36f, 8f, 36f, h - 8f);
                g.DrawLine(sep, w - 36f, 8f, w - 36f, h - 8f);
            }
            Color minusColor = _hoverZone < 0 ? Theme.AccentDark : Theme.Secondary;
            Color plusColor = _hoverZone > 0 ? Theme.AccentDark : Theme.Secondary;
            float cy = h / 2f;
            using (Pen p = new Pen(minusColor, 1.8f))
            {
                p.StartCap = LineCap.Round;
                p.EndCap = LineCap.Round;
                g.DrawLine(p, 12f, cy, 24f, cy);
            }
            using (Pen p = new Pen(plusColor, 1.8f))
            {
                p.StartCap = LineCap.Round;
                p.EndCap = LineCap.Round;
                g.DrawLine(p, w - 24f, cy, w - 12f, cy);
                g.DrawLine(p, w - 18f, cy - 6f, w - 18f, cy + 6f);
            }
        }
    }

    public class Toast : Control
    {
        private readonly Timer _timer;
        private string _message = string.Empty;
        private bool _error;

        public Toast()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Visible = false;
            Height = 40;
            Width = 260;
            _timer = new Timer();
            _timer.Interval = 2800;
            _timer.Tick += delegate
            {
                _timer.Stop();
                Visible = false;
            };
        }

        public void ShowMessage(string message, bool error)
        {
            _message = message ?? string.Empty;
            _error = error;
            Control parent = Parent;
            if (parent == null)
            {
                return;
            }
            float textWidthLogical;
            using (Graphics g = CreateGraphics())
            {
                g.ScaleTransform(Ui.Scale, Ui.Scale);
                textWidthLogical = Ui.MeasureWidth(g, _message, Theme.FButtonSmall);
            }
            float maxLogical = Math.Max(190f, parent.ClientSize.Width / Ui.Scale - 60f);
            int widthLogical = (int)Math.Ceiling(Math.Max(190f, Math.Min(maxLogical, textWidthLogical + 68f)));
            Width = Ui.SI(widthLogical);
            Height = Ui.SI(40);
            Reposition();
            Visible = true;
            BringToFront();
            Invalidate();
            _timer.Stop();
            _timer.Start();
        }

        public void Reposition()
        {
            Control parent = Parent;
            if (parent == null)
            {
                return;
            }
            Location = new Point(Math.Max(Ui.SI(12), parent.ClientSize.Width - Width - Ui.SI(26)),
                Math.Max(Ui.SI(12), parent.ClientSize.Height - Height - Ui.SI(24)));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            float w, h;
            Ui.BeginPaint(g, this, out w, out h);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Ui.DrawRound(g, new RectangleF(0f, 0f, w, h), 12f, Color.FromArgb(20, 36, 58), Color.FromArgb(46, 69, 98), 1f);
            Color dotColor = _error ? Color.FromArgb(255, 126, 126) : Color.FromArgb(94, 226, 162);
            Ui.FillRound(g, new RectangleF(12f, (h - 22f) / 2f, 22f, 22f), 11f, Ui.WithAlpha(dotColor, 40));
            Ui.DrawGlyph(g, _error ? Glyph.Info : Glyph.Check, new RectangleF(16f, (h - 14f) / 2f, 14f, 14f), dotColor, 1.8f);
            Ui.DrawTextLeft(g, _message, Theme.FButtonSmall, Color.White, 42f, 0f, w - 54f, h);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _timer.Stop();
                _timer.Dispose();
            }
            base.Dispose(disposing);
        }
    }

    public class HeaderBar : Control
    {
        private string _title = "守护中心";
        private string _subtitle = string.Empty;
        private readonly RoundedButton _checkButton;
        private readonly ThemeToggleButton _themeButton;
        private readonly IconButton _minButton;
        private readonly IconButton _closeButton;

        public event EventHandler CheckRequested;

        public HeaderBar()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Bg;
            Height = 68;

            _checkButton = new RoundedButton();
            _checkButton.Kind = ButtonKind.Primary;
            _checkButton.Glyph = Glyph.Refresh;
            _checkButton.Text = "立即检查";
            _checkButton.Size = new Size(116, 36);
            _checkButton.Click += delegate
            {
                EventHandler handler = CheckRequested;
                if (handler != null)
                {
                    handler(this, EventArgs.Empty);
                }
            };
            Controls.Add(_checkButton);

            _themeButton = new ThemeToggleButton();
            _themeButton.Size = new Size(34, 34);
            Controls.Add(_themeButton);

            _minButton = new IconButton();
            _minButton.Glyph = Glyph.Minimize;
            _minButton.Size = new Size(32, 32);
            _minButton.Click += delegate { MinimizeRequested(); };
            Controls.Add(_minButton);

            _closeButton = new IconButton();
            _closeButton.Glyph = Glyph.Close;
            _closeButton.CloseLook = true;
            _closeButton.Size = new Size(32, 32);
            _closeButton.Click += delegate
            {
                Form form = FindForm();
                if (form != null)
                {
                    form.Close();
                }
            };
            Controls.Add(_closeButton);
        }

        public event EventHandler MinimizeClicked;

        public ThemeToggleButton ThemeButton
        {
            get { return _themeButton; }
        }

        private void MinimizeRequested()
        {
            EventHandler handler = MinimizeClicked;
            if (handler != null)
            {
                handler(this, EventArgs.Empty);
            }
        }

        public void SetPage(string title, string subtitle)
        {
            _title = title ?? string.Empty;
            _subtitle = subtitle ?? string.Empty;
            Invalidate();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (_closeButton == null || _minButton == null || _checkButton == null || _themeButton == null)
            {
                return;
            }
            int closeX = Width - Ui.SI(22) - _closeButton.Width;
            int minX = closeX - Ui.SI(4) - _minButton.Width;
            int themeX = minX - Ui.SI(8) - _themeButton.Width;
            int checkX = themeX - Ui.SI(14) - _checkButton.Width;
            _closeButton.Location = new Point(closeX, Ui.SI(18));
            _minButton.Location = new Point(minX, Ui.SI(18));
            _themeButton.Location = new Point(themeX, Ui.SI(17));
            _checkButton.Location = new Point(checkX, Ui.SI(16));
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left)
            {
                Ui.BeginWindowDrag(this);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            float w, h;
            Ui.BeginPaint(g, this, out w, out h);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Ui.DrawTextLeft(g, _title, Theme.FPageTitle, Theme.Text, 24f, 9f, Math.Max(100, w - 360f), 31f);
            Ui.DrawTextLeft(g, _subtitle, Theme.FPageSub, Theme.Secondary, 25f, 37f, Math.Max(100, w - 360f), 20f);
            using (Pen pen = new Pen(Theme.Border, 1f))
            {
                g.DrawLine(pen, 0f, h - 1f, w, h - 1f);
            }
        }
    }

    public class Sidebar : Control
    {
        private int _activePage;
        private int _hoverIndex = -1;
        private bool _guardEnabled = true;
        private int _appCount;
        private int _enabledCount;
        private int _idleMinutes = 15;
        private float _indicatorY = 116f;
        private float _indicatorFromY = 116f;
        private float _indicatorToY = 116f;
        private float _indicatorPhase;
        private bool _indicatorAnimating;
        private bool _indicatorReady;
        private readonly Timer _navTimer;
        private readonly Stopwatch _navWatch = new Stopwatch();

        public event Action<int> NavRequested;

        private static readonly string[] Labels = { "守护中心", "远控软件", "运行日志", "偏好设置", "详情" };
        private static readonly Glyph[] NavGlyphs = { Glyph.Shield, Glyph.Apps, Glyph.Logs, Glyph.Settings, Glyph.Info };

        public Sidebar()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.SideTop;
            Width = 214;
            _navTimer = new Timer();
            _navTimer.Interval = 15;
            _navTimer.Tick += delegate { AdvanceIndicator(); };
        }

        public void UpdateState(int activePage, bool guardEnabled, int appCount, int enabledCount, int idleMinutes)
        {
            if (!_indicatorReady)
            {
                _indicatorReady = true;
                _activePage = activePage;
                _indicatorY = 116f + activePage * 52f;
                _indicatorFromY = _indicatorY;
                _indicatorToY = _indicatorY;
            }
            else if (activePage != _activePage)
            {
                _indicatorFromY = _indicatorY;
                _activePage = activePage;
                _indicatorToY = 116f + activePage * 52f;
                _indicatorPhase = 0f;
                _indicatorAnimating = true;
                _navWatch.Restart();
                _navTimer.Start();
            }
            _guardEnabled = guardEnabled;
            _appCount = appCount;
            _enabledCount = enabledCount;
            _idleMinutes = idleMinutes;
            Invalidate();
        }

        private void AdvanceIndicator()
        {
            float t = (float)_navWatch.ElapsedMilliseconds / 300f;
            if (t >= 1f)
            {
                _navTimer.Stop();
                _navWatch.Stop();
                _indicatorAnimating = false;
                _indicatorPhase = 0f;
                _indicatorY = _indicatorToY;
            }
            else
            {
                _indicatorPhase = t;
                float eased = Ui.CubicBezierEase(t, 0.22f, 0.61f, 0.36f, 1f);
                _indicatorY = _indicatorFromY + (_indicatorToY - _indicatorFromY) * eased;
            }
            Invalidate();
        }

        private RectangleF GetNavRect(float logicalWidth, int index)
        {
            return new RectangleF(12f, 116f + index * 52f, logicalWidth - 24f, 44f);
        }

        private int HitNav(Point p)
        {
            float logicalX = p.X / Ui.Scale;
            float logicalY = p.Y / Ui.Scale;
            float logicalWidth = Width / Ui.Scale;
            for (int i = 0; i < Labels.Length; i++)
            {
                if (GetNavRect(logicalWidth, i).Contains(logicalX, logicalY))
                {
                    return i;
                }
            }
            return -1;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int hit = HitNav(e.Location);
            if (hit != _hoverIndex)
            {
                _hoverIndex = hit;
                Cursor = hit >= 0 ? Cursors.Hand : Cursors.Default;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_hoverIndex != -1)
            {
                _hoverIndex = -1;
                Cursor = Cursors.Default;
                Invalidate();
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left)
            {
                return;
            }
            int hit = HitNav(e.Location);
            if (hit >= 0)
            {
                Action<int> handler = NavRequested;
                if (handler != null)
                {
                    handler(hit);
                }
            }
            else
            {
                Ui.BeginWindowDrag(this);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            float w, h;
            Ui.BeginPaint(g, this, out w, out h);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (LinearGradientBrush bg = new LinearGradientBrush(new RectangleF(0f, 0f, w, Math.Max(1f, h)), Theme.SideTop, Theme.SideBottom, 90f))
            {
                g.FillRectangle(bg, 0f, 0f, w, h);
            }

            Ui.DrawBrandMark(g, new RectangleF(22f, 22f, 38f, 38f), 11f);
            Ui.DrawTextLeft(g, "GuardianProc", Theme.FCardTitle, Color.White, 70f, 21f, w - 80f, 24f);
            Ui.DrawTextLeft(g, "PROCESS GUARDIAN", Theme.FTinyBold, Color.FromArgb(120, 151, 188), 71f, 45f, w - 80f, 16f);

            Ui.DrawTextLeft(g, "工 作 台", Theme.FTiny, Color.FromArgb(104, 132, 167), 26f, 92f, 120f, 18f);

            float indicatorY = _indicatorY;
            float stretch = _indicatorAnimating ? (float)Math.Sin(Math.PI * _indicatorPhase) * 1.6f : 0f;
            RectangleF indicator = new RectangleF(12f, indicatorY - stretch, w - 24f, 44f + stretch * 2f);
            Ui.FillRound(g, indicator, 11f, Color.FromArgb(31, 255, 255, 255));
            Ui.DrawRound(g, new RectangleF(indicator.X + 0.5f, indicator.Y + 0.5f, indicator.Width - 1f, indicator.Height - 1f),
                11f, Color.FromArgb(0, 255, 255, 255), Color.FromArgb(33, 255, 255, 255), 1f);
            Ui.FillRound(g, new RectangleF(19f, indicatorY + 13f, 3f, 18f), 1.5f, Color.FromArgb(106, 183, 255));

            for (int i = 0; i < Labels.Length; i++)
            {
                RectangleF rect = GetNavRect(w, i);
                bool hover = i == _hoverIndex;
                float distance = Math.Abs(rect.Y + rect.Height / 2f - (indicatorY + 22f));
                // 指示条滑动时按邻近度混合各菜单项颜色。
                float proximity = Ui.Clamp01(1f - distance / 52f);
                bool emphasized = proximity > 0.5f;
                if (hover && proximity < 0.55f)
                {
                    Ui.FillRound(g, new RectangleF(rect.X, rect.Y, rect.Width, rect.Height), 11f, Color.FromArgb(14, 255, 255, 255));
                }

                Color iconColor = Ui.Mix(Color.FromArgb(126, 156, 190), Color.FromArgb(116, 188, 255), proximity);
                Color idleText = hover ? Color.FromArgb(232, 241, 251) : Theme.SideText;
                Color textColor = Ui.Mix(idleText, Color.White, proximity);
                Ui.DrawGlyph(g, NavGlyphs[i], new RectangleF(rect.X + 22f, rect.Y + 13f, 18f, 18f), iconColor, 1.7f);
                Ui.DrawTextLeft(g, Labels[i], emphasized ? Theme.FNavBold : Theme.FNav, textColor, rect.X + 50f, rect.Y + 3f, rect.Width - 86f, 38f);

                if (i == 1 && _appCount > 0)
                {
                    string badge = _appCount > 99 ? "99+" : _appCount.ToString();
                    float bw = Math.Max(23f, Ui.MeasureWidth(g, badge, Theme.FTinyBold) + 14f);
                    RectangleF pill = new RectangleF(rect.Right - bw - 12f, rect.Y + 12f, bw, 20f);
                    Ui.FillRound(g, pill, 10f, emphasized ? Color.FromArgb(64, 112, 180, 255) : Color.FromArgb(35, 72, 110));
                    Ui.DrawText(g, badge, Theme.FTinyBold, emphasized ? Color.FromArgb(225, 239, 255) : Color.FromArgb(189, 210, 235), pill, StringAlignment.Center, StringAlignment.Center);
                }
            }

            RectangleF card = new RectangleF(14f, h - 16f - 108f, w - 28f, 108f);
            Ui.DrawRound(g, card, 14f, Color.FromArgb(19, 47, 77), Color.FromArgb(35, 69, 101), 1f);
            Color dot = _guardEnabled ? Theme.GreenBright : Color.FromArgb(251, 191, 36);
            float dotX = card.X + 19f;
            float dotY = card.Y + 23f;
            using (SolidBrush glow = new SolidBrush(Ui.WithAlpha(dot, 36)))
            {
                g.FillEllipse(glow, dotX - 8f, dotY - 8f, 16f, 16f);
            }
            using (SolidBrush b = new SolidBrush(dot))
            {
                g.FillEllipse(b, dotX - 4.5f, dotY - 4.5f, 9f, 9f);
            }
            Ui.DrawTextLeft(g, _guardEnabled ? "自动守护运行中" : "自动守护已暂停", Theme.FButtonSmall, Color.White, card.X + 33f, card.Y + 12f, card.Width - 44f, 22f);
            string enabledLine;
            if (_appCount == 0)
            {
                enabledLine = "尚未添加远控软件";
            }
            else if (_enabledCount == _appCount)
            {
                enabledLine = string.Format("已守护 {0} 个软件", _appCount);
            }
            else
            {
                enabledLine = string.Format("已启用 {0} / {1} 个软件", _enabledCount, _appCount);
            }
            Ui.DrawTextLeft(g, enabledLine, Theme.FSmall, Color.FromArgb(172, 195, 220), card.X + 15f, card.Y + 42f, card.Width - 26f, 20f);
            string line;
            if (_appCount == 0)
            {
                line = string.Format("无操作 {0} 分钟触发", _idleMinutes);
            }
            else if (_enabledCount == 0)
            {
                line = "全部已禁用，自动跳过";
            }
            else
            {
                line = string.Format("无操作 {0} 分钟触发", _idleMinutes);
            }
            Ui.DrawTextLeft(g, line, Theme.FSmall, Color.FromArgb(134, 161, 194), card.X + 15f, card.Y + 64f, card.Width - 26f, 20f);
            Ui.DrawText(g, "v1.0", Theme.FTiny, Color.FromArgb(95, 122, 154),
                new RectangleF(card.X + 15f, card.Bottom - 19f, card.Width - 30f, 16f), StringAlignment.Far, StringAlignment.Center, false, false);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _navTimer.Stop();
                _navTimer.Dispose();
                _navWatch.Stop();
            }
            base.Dispose(disposing);
        }
    }
}
