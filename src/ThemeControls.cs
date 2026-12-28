using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace RemoteGuard
{
    // 太阳/月亮按钮：两个方向都顺时针旋转 315°，与圆形揭示共用 700ms 缓动。
    public class ThemeToggleButton : Control
    {
        private const int MorphDurationMs = 700;
        private static readonly Color SunColor = Color.FromArgb(240, 158, 36);
        private static readonly Color MoonColor = Color.FromArgb(126, 180, 255);

        private bool _isDark;
        private bool _hover;
        private bool _pressed;
        private bool _animating;
        private float _progress;
        private float _animPhase;
        private float _cutOffsetDeg = -40f;
        private float _animFrom;
        private float _animTo;
        private readonly Timer _timer;
        private readonly Stopwatch _watch = new Stopwatch();

        public event EventHandler ToggleRequested;

        public ThemeToggleButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor | ControlStyles.Selectable, true);
            BackColor = Color.Transparent;
            Size = new Size(34, 34);
            Cursor = Cursors.Hand;
            TabStop = true;
            _timer = new Timer();
            _timer.Interval = 15;
            _timer.Tick += delegate { AdvanceAnimation(); };
        }

        public bool IsDark
        {
            get { return _isDark; }
        }

        public void SetDarkImmediate(bool dark)
        {
            _animating = false;
            _timer.Stop();
            _isDark = dark;
            _progress = dark ? 1f : 0f;
            _animPhase = 0f;
            _cutOffsetDeg = -40f;
            Invalidate();
        }

        public void StartMorph(bool toDark)
        {
            _isDark = toDark;
            _animPhase = 0f;
            _cutOffsetDeg = toDark ? 5f : -40f;
            _animFrom = _progress;
            _animTo = toDark ? 1f : 0f;
            _watch.Restart();
            _animating = true;
            _timer.Start();
            Invalidate();
        }

        private void AdvanceAnimation()
        {
            float t = (float)_watch.ElapsedMilliseconds / MorphDurationMs;
            bool finished = t >= 1f;
            if (finished)
            {
                t = 1f;
            }
            float easedMorph = Ui.CubicBezierEase(t, 0.22f, 0.61f, 0.36f, 1.0f);
            _progress = _animFrom + (_animTo - _animFrom) * easedMorph;
            _animPhase = t;
            if (finished)
            {
                _timer.Stop();
                _animating = false;
                _progress = _animTo;
                _animPhase = 0f;
                _cutOffsetDeg = -40f;
            }
            Invalidate();
        }

        private void RequestToggle()
        {
            if (_animating || !Enabled)
            {
                return;
            }
            EventHandler handler = ToggleRequested;
            if (handler != null)
            {
                handler(this, EventArgs.Empty);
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
            bool wasPressed = _pressed;
            _pressed = false;
            Invalidate();
            if (wasPressed && e.Button == MouseButtons.Left && ClientRectangle.Contains(e.Location))
            {
                RequestToggle();
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space)
            {
                RequestToggle();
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
            Color parentColor = Parent != null ? Parent.BackColor : Theme.Bg;
            using (SolidBrush clear = new SolidBrush(parentColor))
            {
                g.FillRectangle(clear, ClientRectangle);
            }
            float w, h;
            Ui.BeginPaint(g, this, out w, out h);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            Color hoverFill = _pressed ? Theme.SurfacePress : Theme.SurfaceHover;
            Color background = _hover ? hoverFill : parentColor;
            if (_hover)
            {
                Ui.FillRound(g, new RectangleF(0f, 0f, w, h), 9f, hoverFill);
            }
            if (Focused)
            {
                Ui.DrawRound(g, new RectangleF(1.5f, 1.5f, w - 3f, h - 3f), 8.5f,
                    Color.Empty, Ui.WithAlpha(Theme.Accent, 150), 1.2f);
            }

            float morph = Ui.Clamp01(_progress);
            float phase = Ui.Clamp01(_animPhase);
            float spin = Ui.CubicBezierEase(phase, 0.22f, 0.61f, 0.36f, 1.0f);
            float rotationDeg = 315f * spin;
            float rotationRad = rotationDeg * (float)Math.PI / 180f;

            float buttonScale = Math.Min(w, h) / 34f;
            if (_pressed && !_animating)
            {
                buttonScale *= 0.92f;
            }
            else if (_hover && !_animating)
            {
                buttonScale *= 1.04f;
            }
            g.TranslateTransform(w / 2f, h / 2f);
            g.ScaleTransform(buttonScale, buttonScale);

            Color iconColor = Ui.Mix(SunColor, MoonColor, morph);
            float radius = 5.25f + 1.95f * morph;

            if (_hover || _animating)
            {
                using (SolidBrush glow = new SolidBrush(Ui.WithAlpha(iconColor, _animating ? 22 : 26)))
                {
                    g.FillEllipse(glow, -13.5f, -13.5f, 27f, 27f);
                }
            }

            float rayLen = Ui.Clamp01(1f - morph);
            float rayAlpha = Ui.Clamp01(1f - morph * 1.08f);
            float bend = (float)Math.Sin(Math.PI * phase) * 3.1f;
            float rayRotation = rotationRad;
            if (rayLen > 0.03f && rayAlpha > 0.02f)
            {
                for (int i = 0; i < 8; i++)
                {
                    float angle = i * (float)Math.PI / 4f + rayRotation;
                    float cos = (float)Math.Cos(angle);
                    float sin = (float)Math.Sin(angle);
                    float startRadius = radius + 2.3f * rayLen;
                    float endRadius = radius + 5.1f * rayLen;
                    if (endRadius - startRadius < 0.18f)
                    {
                        continue;
                    }
                    float b = bend * ((i % 2 == 0) ? 0.72f : 1.0f);
                    PointF p0 = new PointF(cos * startRadius, sin * startRadius);
                    PointF p3 = new PointF(cos * endRadius, sin * endRadius);
                    float c1Radius = startRadius + (endRadius - startRadius) * 0.32f;
                    float c2Radius = startRadius + (endRadius - startRadius) * 0.82f;
                    PointF c1 = new PointF(cos * c1Radius - sin * b, sin * c1Radius + cos * b);
                    PointF c2 = new PointF(cos * c2Radius - sin * b * 0.35f, sin * c2Radius + cos * b * 0.35f);
                    int alpha = (int)Math.Round(255.0 * Math.Pow(rayAlpha, 0.7));
                    if (alpha <= 0)
                    {
                        continue;
                    }
                    using (Pen pen = new Pen(Color.FromArgb(alpha, iconColor), 1.8f))
                    {
                        pen.StartCap = LineCap.Round;
                        pen.EndCap = LineCap.Round;
                        g.DrawBezier(pen, p0, c1, c2, p3);
                    }
                }
            }

            using (SolidBrush disk = new SolidBrush(iconColor))
            {
                g.FillEllipse(disk, -radius, -radius, radius * 2f, radius * 2f);
            }

            if (morph > 0.02f)
            {
                float cutDistance = radius * (1.7f - 1.14f * morph);
                float cutRadius = radius * (0.55f + 0.35f * morph);
                float cutAngle = (_cutOffsetDeg + rotationDeg) * (float)Math.PI / 180f;
                float cx = (float)Math.Cos(cutAngle) * cutDistance;
                float cy = (float)Math.Sin(cutAngle) * cutDistance;
                using (SolidBrush cut = new SolidBrush(background))
                {
                    g.FillEllipse(cut, cx - cutRadius, cy - cutRadius, cutRadius * 2f, cutRadius * 2f);
                }
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _timer.Stop();
                _timer.Dispose();
                _watch.Stop();
            }
            base.Dispose(disposing);
        }
    }

    // 旧主题快照盖住新主题，只留一个随动画扩大的圆孔。
    public class ThemeRevealOverlay : Control
    {
        private const int RevealDurationMs = 700;
        private readonly Timer _timer;
        private readonly Stopwatch _watch = new Stopwatch();
        private Bitmap _snapshot;
        private float _centerX;
        private float _centerY;
        private float _maxRadius;
        private float _radius;
        private bool _completedRaised;

        public event EventHandler Completed;

        public ThemeRevealOverlay()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Bg;
            Visible = false;
            TabStop = false;
            _timer = new Timer();
            _timer.Interval = 15;
            _timer.Tick += delegate { Advance(); };
        }

        public void Begin(Bitmap snapshot, float centerX, float centerY, float maxRadius)
        {
            Clear();
            _snapshot = snapshot;
            _centerX = centerX;
            _centerY = centerY;
            _maxRadius = maxRadius;
            _completedRaised = false;
            _radius = 0f;
            Region old = Region;
            Region = null;
            if (old != null)
            {
                old.Dispose();
            }
            _watch.Restart();
            Invalidate();
            _timer.Start();
        }

        public void Cancel()
        {
            _timer.Stop();
            Visible = false;
            Clear();
        }

        private void Advance()
        {
            float t = (float)_watch.ElapsedMilliseconds / RevealDurationMs;
            if (t >= 1f)
            {
                Finish();
                return;
            }
            float eased = Ui.CubicBezierEase(t, 0.22f, 0.61f, 0.36f, 1.0f);
            ApplyRadius(_maxRadius * eased);
        }

        private void ApplyRadius(float radius)
        {
            _radius = radius;
            Region old = Region;
            if (radius <= 0.5f)
            {
                Region = null;
            }
            else
            {
                using (GraphicsPath hole = new GraphicsPath())
                {
                    hole.AddEllipse(_centerX - radius, _centerY - radius, radius * 2f, radius * 2f);
                    Region region = new Region(ClientRectangle);
                    region.Exclude(hole);
                    Region = region;
                }
            }
            if (old != null)
            {
                old.Dispose();
            }
            Invalidate();
        }

        private void Finish()
        {
            _timer.Stop();
            _watch.Stop();
            ApplyRadius(_maxRadius + 2f);
            Visible = false;
            Clear();
            if (!_completedRaised)
            {
                _completedRaised = true;
                EventHandler handler = Completed;
                if (handler != null)
                {
                    handler(this, EventArgs.Empty);
                }
            }
        }

        public void Clear()
        {
            if (_snapshot != null)
            {
                _snapshot.Dispose();
                _snapshot = null;
            }
            Region old = Region;
            Region = null;
            if (old != null)
            {
                old.Dispose();
            }
            Invalidate();
        }

        protected override void OnPaintBackground(PaintEventArgs pevent)
        {
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (_snapshot == null)
            {
                return;
            }
            Graphics g = e.Graphics;
            g.DrawImageUnscaled(_snapshot, 0, 0);
            if (_radius > 1f && _radius < _maxRadius)
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                float edge = Math.Max(2f, 2.4f * Ui.Scale);
                using (Pen ring = new Pen(Ui.WithAlpha(Theme.Accent, 70), edge))
                {
                    float r = _radius + edge * 0.15f;
                    g.DrawEllipse(ring, _centerX - r, _centerY - r, r * 2f, r * 2f);
                }
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _timer.Stop();
                _timer.Dispose();
                _watch.Stop();
                if (_snapshot != null)
                {
                    _snapshot.Dispose();
                    _snapshot = null;
                }
            }
            base.Dispose(disposing);
        }
    }

}
