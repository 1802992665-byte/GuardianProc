using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

namespace RemoteGuard
{
    public static class Theme
    {
        public static bool IsDark { get; private set; }
        public static Color Bg { get; private set; }
        public static Color Card { get; private set; }
        public static Color CardAlt { get; private set; }
        public static Color Border { get; private set; }
        public static Color BorderStrong { get; private set; }
        public static Color Text { get; private set; }
        public static Color Secondary { get; private set; }
        public static Color Muted { get; private set; }
        public static Color Accent { get; private set; }
        public static Color AccentHover { get; private set; }
        public static Color AccentPress { get; private set; }
        public static Color AccentDark { get; private set; }
        public static Color AccentSoft { get; private set; }
        public static Color AccentSoft2 { get; private set; }
        public static Color AccentBorder { get; private set; }
        public static Color Green { get; private set; }
        public static Color GreenBright { get; private set; }
        public static Color GreenSoft { get; private set; }
        public static Color Amber { get; private set; }
        public static Color AmberSoft { get; private set; }
        public static Color Red { get; private set; }
        public static Color RedSoft { get; private set; }
        public static Color GraySoft { get; private set; }
        public static Color SideTop { get; private set; }
        public static Color SideBottom { get; private set; }
        public static Color SideText { get; private set; }
        public static Color SideMuted { get; private set; }
        public static Color CardHover { get; private set; }
        public static Color Divider { get; private set; }
        public static Color TipBg { get; private set; }
        public static Color TipBorder { get; private set; }
        public static Color TipTitle { get; private set; }
        public static Color TipText { get; private set; }
        public static Color ErrorText { get; private set; }
        public static Color DisabledSurface { get; private set; }
        public static Color InputBg { get; private set; }
        public static Color ControlTrack { get; private set; }
        public static Color ControlTrackHover { get; private set; }
        public static Color ControlTrackDisabled { get; private set; }
        public static Color OutlineHover { get; private set; }
        public static Color OutlinePress { get; private set; }
        public static Color SoftHover { get; private set; }
        public static Color SoftPress { get; private set; }
        public static Color SurfaceHover { get; private set; }
        public static Color SurfacePress { get; private set; }
        public static Color DangerHover { get; private set; }
        public static Color DangerPress { get; private set; }
        public static Color DangerBorder { get; private set; }
        public static Color RedSoftHover { get; private set; }
        public static Color RedSoftPress { get; private set; }
        public static Color AmberSoftHover { get; private set; }
        public static Color AmberSoftPress { get; private set; }
        public static Color GraySoftHover { get; private set; }
        public static Color ChipBg { get; private set; }
        public static Color ChipHover { get; private set; }
        public static Color ChipPress { get; private set; }
        public static Color ChipActiveHover { get; private set; }
        public static Color ChipActivePress { get; private set; }
        public static Color ChipBorder { get; private set; }
        public static Color DropHoverBg { get; private set; }
        public static Color DropActiveBg { get; private set; }
        public static Color CandidateAddedBg { get; private set; }
        public static Color CandidateSelectedBg { get; private set; }
        public static Color CheckboxDisabled { get; private set; }
        public static Color RowDisabledBorder { get; private set; }

        private static Palette _current;

        static Theme()
        {
            SetDark(false);
        }

        private sealed class Palette
        {
            public bool Dark;
            public Color Bg, Card, CardAlt, Border, BorderStrong, Text, Secondary, Muted;
            public Color Accent, AccentHover, AccentPress, AccentDark, AccentSoft, AccentSoft2, AccentBorder;
            public Color Green, GreenBright, GreenSoft, Amber, AmberSoft, Red, RedSoft, GraySoft;
            public Color SideTop, SideBottom, SideText, SideMuted;
            public Color CardHover, Divider, TipBg, TipBorder, TipTitle, TipText, ErrorText, DisabledSurface, InputBg;
            public Color ControlTrack, ControlTrackHover, ControlTrackDisabled;
            public Color OutlineHover, OutlinePress, SoftHover, SoftPress, SurfaceHover, SurfacePress;
            public Color DangerHover, DangerPress, DangerBorder, RedSoftHover, RedSoftPress;
            public Color AmberSoftHover, AmberSoftPress, GraySoftHover;
            public Color ChipBg, ChipHover, ChipPress, ChipActiveHover, ChipActivePress, ChipBorder;
            public Color DropHoverBg, DropActiveBg, CandidateAddedBg, CandidateSelectedBg;
            public Color CheckboxDisabled, RowDisabledBorder;
        }

        private static Color C(int r, int g, int b)
        {
            return Color.FromArgb(r, g, b);
        }

        private static Palette CreatePalette(bool dark)
        {
            Palette p = new Palette();
            p.Dark = dark;
            if (!dark)
            {
                p.Bg = C(244, 247, 251);
                p.Card = C(255, 255, 255);
                p.CardAlt = C(247, 249, 252);
                p.Border = C(228, 234, 242);
                p.BorderStrong = C(205, 216, 230);
                p.Text = C(18, 32, 51);
                p.Secondary = C(100, 116, 139);
                p.Muted = C(148, 163, 184);
                p.Accent = C(47, 128, 237);
                p.AccentHover = C(64, 143, 246);
                p.AccentPress = C(34, 111, 212);
                p.AccentDark = C(31, 99, 196);
                p.AccentSoft = C(234, 243, 255);
                p.AccentSoft2 = C(218, 234, 255);
                p.AccentBorder = C(180, 210, 248);
                p.Green = C(22, 163, 106);
                p.GreenBright = C(74, 222, 128);
                p.GreenSoft = C(232, 248, 240);
                p.Amber = C(217, 119, 6);
                p.AmberSoft = C(255, 244, 229);
                p.Red = C(220, 61, 67);
                p.RedSoft = C(253, 236, 236);
                p.GraySoft = C(241, 245, 249);
                p.SideTop = C(11, 25, 43);
                p.SideBottom = C(16, 42, 68);
                p.SideText = C(197, 213, 231);
                p.SideMuted = C(126, 153, 184);
                p.CardHover = C(249, 251, 254);
                p.Divider = C(238, 242, 247);
                p.TipBg = C(236, 248, 242);
                p.TipBorder = C(204, 236, 219);
                p.TipTitle = C(21, 113, 76);
                p.TipText = C(49, 122, 93);
                p.ErrorText = C(164, 42, 48);
                p.DisabledSurface = C(237, 241, 246);
                p.InputBg = C(255, 255, 255);
                p.ControlTrack = C(203, 213, 225);
                p.ControlTrackHover = C(180, 195, 213);
                p.ControlTrackDisabled = C(218, 226, 236);
                p.OutlineHover = C(243, 248, 255);
                p.OutlinePress = C(231, 242, 255);
                p.SoftHover = C(222, 237, 255);
                p.SoftPress = C(207, 228, 255);
                p.SurfaceHover = C(237, 243, 250);
                p.SurfacePress = C(226, 235, 245);
                p.DangerHover = C(255, 245, 245);
                p.DangerPress = C(253, 231, 231);
                p.DangerBorder = C(244, 196, 196);
                p.RedSoftHover = C(251, 216, 216);
                p.RedSoftPress = C(251, 207, 207);
                p.AmberSoftHover = C(252, 229, 192);
                p.AmberSoftPress = C(252, 220, 184);
                p.GraySoftHover = C(234, 240, 247);
                p.ChipBg = C(246, 248, 252);
                p.ChipHover = C(237, 244, 252);
                p.ChipPress = C(226, 236, 249);
                p.ChipActiveHover = C(220, 236, 255);
                p.ChipActivePress = C(205, 227, 255);
                p.ChipBorder = C(160, 198, 247);
                p.DropHoverBg = C(248, 251, 255);
                p.DropActiveBg = C(230, 242, 255);
                p.CandidateAddedBg = C(246, 248, 251);
                p.CandidateSelectedBg = C(245, 250, 255);
                p.CheckboxDisabled = C(203, 213, 225);
                p.RowDisabledBorder = C(234, 238, 244);
            }
            else
            {
                p.Bg = C(10, 16, 28);
                p.Card = C(18, 27, 43);
                p.CardAlt = C(13, 21, 35);
                p.Border = C(35, 50, 72);
                p.BorderStrong = C(55, 76, 104);
                p.Text = C(231, 238, 248);
                p.Secondary = C(160, 178, 201);
                p.Muted = C(113, 134, 160);
                p.Accent = C(76, 154, 255);
                p.AccentHover = C(100, 171, 255);
                p.AccentPress = C(54, 133, 234);
                p.AccentDark = C(143, 197, 255);
                p.AccentSoft = C(23, 43, 69);
                p.AccentSoft2 = C(30, 57, 92);
                p.AccentBorder = C(47, 92, 143);
                p.Green = C(63, 220, 153);
                p.GreenBright = C(74, 222, 128);
                p.GreenSoft = C(18, 50, 39);
                p.Amber = C(242, 179, 92);
                p.AmberSoft = C(58, 42, 22);
                p.Red = C(255, 123, 130);
                p.RedSoft = C(58, 29, 34);
                p.GraySoft = C(26, 38, 56);
                p.SideTop = C(7, 13, 24);
                p.SideBottom = C(12, 25, 41);
                p.SideText = C(192, 207, 224);
                p.SideMuted = C(112, 136, 166);
                p.CardHover = C(22, 34, 53);
                p.Divider = C(27, 41, 62);
                p.TipBg = C(15, 39, 32);
                p.TipBorder = C(28, 69, 55);
                p.TipTitle = C(112, 227, 178);
                p.TipText = C(163, 214, 197);
                p.ErrorText = C(255, 156, 161);
                p.DisabledSurface = C(25, 38, 57);
                p.InputBg = C(18, 27, 43);
                p.ControlTrack = C(52, 70, 94);
                p.ControlTrackHover = C(72, 94, 122);
                p.ControlTrackDisabled = C(34, 48, 68);
                p.OutlineHover = C(23, 42, 66);
                p.OutlinePress = C(29, 53, 82);
                p.SoftHover = C(28, 55, 90);
                p.SoftPress = C(36, 68, 108);
                p.SurfaceHover = C(26, 41, 63);
                p.SurfacePress = C(34, 54, 82);
                p.DangerHover = C(48, 26, 31);
                p.DangerPress = C(60, 31, 38);
                p.DangerBorder = C(104, 48, 56);
                p.RedSoftHover = C(76, 36, 43);
                p.RedSoftPress = C(94, 44, 53);
                p.AmberSoftHover = C(76, 54, 27);
                p.AmberSoftPress = C(94, 66, 31);
                p.GraySoftHover = C(34, 50, 73);
                p.ChipBg = C(24, 36, 55);
                p.ChipHover = C(31, 48, 73);
                p.ChipPress = C(39, 60, 90);
                p.ChipActiveHover = C(30, 57, 92);
                p.ChipActivePress = C(38, 70, 112);
                p.ChipBorder = C(47, 92, 143);
                p.DropHoverBg = C(19, 34, 54);
                p.DropActiveBg = C(22, 50, 84);
                p.CandidateAddedBg = C(18, 29, 46);
                p.CandidateSelectedBg = C(21, 44, 70);
                p.CheckboxDisabled = C(62, 82, 108);
                p.RowDisabledBorder = C(28, 41, 60);
            }
            return p;
        }

        private static void Apply(Palette p)
        {
            IsDark = p.Dark;
            Bg = p.Bg; Card = p.Card; CardAlt = p.CardAlt; Border = p.Border; BorderStrong = p.BorderStrong;
            Text = p.Text; Secondary = p.Secondary; Muted = p.Muted;
            Accent = p.Accent; AccentHover = p.AccentHover; AccentPress = p.AccentPress; AccentDark = p.AccentDark;
            AccentSoft = p.AccentSoft; AccentSoft2 = p.AccentSoft2; AccentBorder = p.AccentBorder;
            Green = p.Green; GreenBright = p.GreenBright; GreenSoft = p.GreenSoft;
            Amber = p.Amber; AmberSoft = p.AmberSoft; Red = p.Red; RedSoft = p.RedSoft; GraySoft = p.GraySoft;
            SideTop = p.SideTop; SideBottom = p.SideBottom; SideText = p.SideText; SideMuted = p.SideMuted;
            CardHover = p.CardHover; Divider = p.Divider; TipBg = p.TipBg; TipBorder = p.TipBorder;
            TipTitle = p.TipTitle; TipText = p.TipText; ErrorText = p.ErrorText;
            DisabledSurface = p.DisabledSurface; InputBg = p.InputBg;
            ControlTrack = p.ControlTrack; ControlTrackHover = p.ControlTrackHover; ControlTrackDisabled = p.ControlTrackDisabled;
            OutlineHover = p.OutlineHover; OutlinePress = p.OutlinePress; SoftHover = p.SoftHover; SoftPress = p.SoftPress;
            SurfaceHover = p.SurfaceHover; SurfacePress = p.SurfacePress;
            DangerHover = p.DangerHover; DangerPress = p.DangerPress; DangerBorder = p.DangerBorder;
            RedSoftHover = p.RedSoftHover; RedSoftPress = p.RedSoftPress;
            AmberSoftHover = p.AmberSoftHover; AmberSoftPress = p.AmberSoftPress; GraySoftHover = p.GraySoftHover;
            ChipBg = p.ChipBg; ChipHover = p.ChipHover; ChipPress = p.ChipPress;
            ChipActiveHover = p.ChipActiveHover; ChipActivePress = p.ChipActivePress; ChipBorder = p.ChipBorder;
            DropHoverBg = p.DropHoverBg; DropActiveBg = p.DropActiveBg;
            CandidateAddedBg = p.CandidateAddedBg; CandidateSelectedBg = p.CandidateSelectedBg;
            CheckboxDisabled = p.CheckboxDisabled; RowDisabledBorder = p.RowDisabledBorder;
        }

        public static void SetDark(bool dark)
        {
            _current = CreatePalette(dark);
            Apply(_current);
        }

        public static Dictionary<Color, Color> SwitchTheme(bool dark)
        {
            Palette oldPalette = _current ?? CreatePalette(false);
            Palette next = CreatePalette(dark);
            Dictionary<Color, Color> map = new Dictionary<Color, Color>();
            AddColorMap(map, oldPalette.Bg, next.Bg);
            AddColorMap(map, oldPalette.Card, next.Card);
            AddColorMap(map, oldPalette.CardAlt, next.CardAlt);
            AddColorMap(map, oldPalette.Border, next.Border);
            AddColorMap(map, oldPalette.BorderStrong, next.BorderStrong);
            AddColorMap(map, oldPalette.Text, next.Text);
            AddColorMap(map, oldPalette.Secondary, next.Secondary);
            AddColorMap(map, oldPalette.Muted, next.Muted);
            AddColorMap(map, oldPalette.Accent, next.Accent);
            AddColorMap(map, oldPalette.AccentHover, next.AccentHover);
            AddColorMap(map, oldPalette.AccentPress, next.AccentPress);
            AddColorMap(map, oldPalette.AccentDark, next.AccentDark);
            AddColorMap(map, oldPalette.AccentSoft, next.AccentSoft);
            AddColorMap(map, oldPalette.AccentSoft2, next.AccentSoft2);
            AddColorMap(map, oldPalette.AccentBorder, next.AccentBorder);
            AddColorMap(map, oldPalette.Green, next.Green);
            AddColorMap(map, oldPalette.GreenBright, next.GreenBright);
            AddColorMap(map, oldPalette.GreenSoft, next.GreenSoft);
            AddColorMap(map, oldPalette.Amber, next.Amber);
            AddColorMap(map, oldPalette.AmberSoft, next.AmberSoft);
            AddColorMap(map, oldPalette.Red, next.Red);
            AddColorMap(map, oldPalette.RedSoft, next.RedSoft);
            AddColorMap(map, oldPalette.GraySoft, next.GraySoft);
            AddColorMap(map, oldPalette.SideTop, next.SideTop);
            AddColorMap(map, oldPalette.SideBottom, next.SideBottom);
            AddColorMap(map, oldPalette.SideText, next.SideText);
            AddColorMap(map, oldPalette.SideMuted, next.SideMuted);
            AddColorMap(map, oldPalette.CardHover, next.CardHover);
            AddColorMap(map, oldPalette.TipBg, next.TipBg);
            AddColorMap(map, oldPalette.TipBorder, next.TipBorder);
            AddColorMap(map, oldPalette.TipTitle, next.TipTitle);
            AddColorMap(map, oldPalette.TipText, next.TipText);
            AddColorMap(map, oldPalette.ErrorText, next.ErrorText);
            AddColorMap(map, oldPalette.DisabledSurface, next.DisabledSurface);
            AddColorMap(map, oldPalette.InputBg, next.InputBg);
            _current = next;
            Apply(next);
            return map;
        }

        private static void AddColorMap(Dictionary<Color, Color> map, Color before, Color after)
        {
            if (before != after && !map.ContainsKey(before))
            {
                map[before] = after;
            }
        }

        public static readonly Font FPageTitle = new Font("Microsoft YaHei UI", 15.5f, FontStyle.Bold, GraphicsUnit.Point);
        public static readonly Font FPageSub = new Font("Microsoft YaHei UI", 8.8f, FontStyle.Regular, GraphicsUnit.Point);
        public static readonly Font FHeroTitle = new Font("Microsoft YaHei UI", 17f, FontStyle.Bold, GraphicsUnit.Point);
        public static readonly Font FHeroSmall = new Font("Microsoft YaHei UI", 7.6f, FontStyle.Bold, GraphicsUnit.Point);
        public static readonly Font FHeroDesc = new Font("Microsoft YaHei UI", 9.2f, FontStyle.Regular, GraphicsUnit.Point);
        public static readonly Font FHeroInfo = new Font("Microsoft YaHei UI", 8.5f, FontStyle.Regular, GraphicsUnit.Point);
        public static readonly Font FCardTitle = new Font("Microsoft YaHei UI", 11.2f, FontStyle.Bold, GraphicsUnit.Point);
        public static readonly Font FSectionTitle = new Font("Microsoft YaHei UI", 11.2f, FontStyle.Bold, GraphicsUnit.Point);
        public static readonly Font FBody = new Font("Microsoft YaHei UI", 9.2f, FontStyle.Regular, GraphicsUnit.Point);
        public static readonly Font FBodyBold = new Font("Microsoft YaHei UI", 9.2f, FontStyle.Bold, GraphicsUnit.Point);
        public static readonly Font FSmall = new Font("Microsoft YaHei UI", 8.4f, FontStyle.Regular, GraphicsUnit.Point);
        public static readonly Font FSmallBold = new Font("Microsoft YaHei UI", 8.4f, FontStyle.Bold, GraphicsUnit.Point);
        public static readonly Font FTiny = new Font("Microsoft YaHei UI", 7.6f, FontStyle.Regular, GraphicsUnit.Point);
        public static readonly Font FTinyBold = new Font("Microsoft YaHei UI", 7.4f, FontStyle.Bold, GraphicsUnit.Point);
        public static readonly Font FButton = new Font("Microsoft YaHei UI", 9.2f, FontStyle.Bold, GraphicsUnit.Point);
        public static readonly Font FButtonSmall = new Font("Microsoft YaHei UI", 8.5f, FontStyle.Bold, GraphicsUnit.Point);
        public static readonly Font FNav = new Font("Microsoft YaHei UI", 9.8f, FontStyle.Regular, GraphicsUnit.Point);
        public static readonly Font FNavBold = new Font("Microsoft YaHei UI", 9.8f, FontStyle.Bold, GraphicsUnit.Point);
        public static readonly Font FStatValue = new Font("Microsoft YaHei UI", 15.5f, FontStyle.Bold, GraphicsUnit.Point);
        public static readonly Font FItemTitle = new Font("Microsoft YaHei UI", 10.2f, FontStyle.Bold, GraphicsUnit.Point);
        public static readonly Font FItemSub = new Font("Microsoft YaHei UI", 8.2f, FontStyle.Regular, GraphicsUnit.Point);
        public static readonly Font FLog = new Font("Microsoft YaHei UI", 9.2f, FontStyle.Regular, GraphicsUnit.Point);
        public static readonly Font FLogBold = new Font("Microsoft YaHei UI", 9.2f, FontStyle.Bold, GraphicsUnit.Point);
        public static readonly Font FStep = new Font("Segoe UI", 11.2f, FontStyle.Bold, GraphicsUnit.Point);
        public static readonly Font FDialogTitle = new Font("Microsoft YaHei UI", 14f, FontStyle.Bold, GraphicsUnit.Point);
        public static readonly Font FBrandTitle = new Font("Microsoft YaHei UI", 21f, FontStyle.Bold, GraphicsUnit.Point);
    }

    public static class Ui
    {
        public static float Scale = 1f;
        private static readonly Dictionary<string, Font> PixelFonts = new Dictionary<string, Font>();

        public static readonly string[] IconPalette = new string[]
        {
            "2F80ED", "7C5CFC", "0EA5A4", "F97316", "E64980", "0891B2", "6366F1", "D97706"
        };

        public static float S(float value)
        {
            return value * Scale;
        }

        public static int SI(float value)
        {
            return (int)Math.Round(value * Scale);
        }

        public static float Clamp01(float value)
        {
            return value < 0f ? 0f : (value > 1f ? 1f : value);
        }

        public static float CubicBezierEase(float x, float x1, float y1, float x2, float y2)
        {
            // 三次贝塞尔缓动：先解 Bx(t) = x，再返回 By(t)。
            x = Clamp01(x);
            if (x <= 0f)
            {
                return 0f;
            }
            if (x >= 1f)
            {
                return 1f;
            }
            float t = x;
            for (int i = 0; i < 8; i++)
            {
                float mt = 1f - t;
                float bx = 3f * mt * mt * t * x1 + 3f * mt * t * t * x2 + t * t * t;
                float slope = 3f * mt * mt * x1 + 6f * mt * t * (x2 - x1) + 3f * t * t * (1f - x2);
                if (Math.Abs(slope) < 0.00001f)
                {
                    break;
                }
                float delta = bx - x;
                if (Math.Abs(delta) < 0.00001f)
                {
                    break;
                }
                t = Clamp01(t - delta / slope);
            }
            float lo = 0f;
            float hi = 1f;
            for (int i = 0; i < 10; i++)
            {
                float mt = 1f - t;
                float bx = 3f * mt * mt * t * x1 + 3f * mt * t * t * x2 + t * t * t;
                if (Math.Abs(bx - x) < 0.00001f)
                {
                    break;
                }
                if (bx < x)
                {
                    lo = t;
                }
                else
                {
                    hi = t;
                }
                t = (lo + hi) / 2f;
            }
            float u = 1f - t;
            return 3f * u * u * t * y1 + 3f * u * t * t * y2 + t * t * t;
        }

        public static void SetBoundsLogical(Control control, float x, float y, float w, float h)
        {
            control.SetBounds(SI(x), SI(y), SI(w), SI(h));
        }

        public static void BeginPaint(Graphics g, Control control, out float w, out float h)
        {
            w = control.Width / Scale;
            h = control.Height / Scale;
            if (Math.Abs(Scale - 1f) > 0.0001f)
            {
                g.ScaleTransform(Scale, Scale);
            }
        }

        public static Font PixelFont(Font font)
        {
            if (font == null || font.Unit == GraphicsUnit.Pixel)
            {
                return font;
            }
            string key = font.FontFamily.Name + "|" + font.SizeInPoints.ToString("R", CultureInfo.InvariantCulture) + "|" + (int)font.Style;
            lock (PixelFonts)
            {
                Font cached;
                if (PixelFonts.TryGetValue(key, out cached))
                {
                    return cached;
                }
                Font pixel = new Font(font.FontFamily, font.SizeInPoints * 96f / 72f, font.Style, GraphicsUnit.Pixel);
                PixelFonts[key] = pixel;
                return pixel;
            }
        }

        public static GraphicsPath RoundedPath(RectangleF r, float cornerRadius)
        {
            GraphicsPath path = new GraphicsPath();
            if (r.Width <= 0.01f || r.Height <= 0.01f)
            {
                return path;
            }
            float diameter = Math.Min(cornerRadius * 2f, Math.Min(r.Width, r.Height));
            if (diameter <= 0.01f)
            {
                path.AddRectangle(r);
                return path;
            }
            path.AddArc(r.X, r.Y, diameter, diameter, 180f, 90f);
            path.AddArc(r.Right - diameter, r.Y, diameter, diameter, 270f, 90f);
            path.AddArc(r.Right - diameter, r.Bottom - diameter, diameter, diameter, 0f, 90f);
            path.AddArc(r.X, r.Bottom - diameter, diameter, diameter, 90f, 90f);
            path.CloseFigure();
            return path;
        }

        public static void FillRound(Graphics g, RectangleF r, float radius, Color fill)
        {
            if (r.Width <= 0f || r.Height <= 0f || fill.A == 0)
            {
                return;
            }
            SmoothingMode old = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath path = RoundedPath(r, radius))
            using (SolidBrush brush = new SolidBrush(fill))
            {
                g.FillPath(brush, path);
            }
            g.SmoothingMode = old;
        }

        public static void DrawRound(Graphics g, RectangleF r, float radius, Color fill, Color border, float borderWidth)
        {
            SmoothingMode old = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath path = RoundedPath(r, radius))
            {
                if (fill.A > 0)
                {
                    using (SolidBrush brush = new SolidBrush(fill))
                    {
                        g.FillPath(brush, path);
                    }
                }
                if (border.A > 0 && borderWidth > 0f)
                {
                    using (Pen pen = new Pen(border, borderWidth))
                    {
                        pen.Alignment = PenAlignment.Inset;
                        g.DrawPath(pen, path);
                    }
                }
            }
            g.SmoothingMode = old;
        }

        public static void DrawText(Graphics g, string text, Font font, Color color, RectangleF rect,
            StringAlignment align, StringAlignment line, bool ellipsis, bool wrap)
        {
            if (string.IsNullOrEmpty(text))
            {
                return;
            }
            Font drawFont = PixelFont(font);
            using (StringFormat sf = new StringFormat(StringFormat.GenericTypographic))
            {
                sf.Alignment = align;
                sf.LineAlignment = line;
                sf.FormatFlags |= StringFormatFlags.NoClip;
                if (!wrap)
                {
                    sf.FormatFlags |= StringFormatFlags.NoWrap;
                    sf.Trimming = ellipsis ? StringTrimming.EllipsisCharacter : StringTrimming.None;
                }
                else
                {
                    sf.Trimming = StringTrimming.Word;
                }
                using (SolidBrush brush = new SolidBrush(color))
                {
                    g.DrawString(text, drawFont, brush, rect, sf);
                }
            }
        }

        public static void DrawText(Graphics g, string text, Font font, Color color, RectangleF rect,
            StringAlignment align, StringAlignment line)
        {
            DrawText(g, text, font, color, rect, align, line, true, false);
        }

        public static void DrawTextLeft(Graphics g, string text, Font font, Color color, float x, float y, float width, float height)
        {
            DrawText(g, text, font, color, new RectangleF(x, y, width, height), StringAlignment.Near, StringAlignment.Center, true, false);
        }

        public static float MeasureWidth(Graphics g, string text, Font font)
        {
            if (string.IsNullOrEmpty(text))
            {
                return 0f;
            }
            Font measureFont = PixelFont(font);
            using (StringFormat sf = new StringFormat(StringFormat.GenericTypographic))
            {
                sf.FormatFlags |= StringFormatFlags.NoWrap;
                return g.MeasureString(text, measureFont, 10000, sf).Width;
            }
        }

        public static string FitText(Graphics g, string text, Font font, float maxWidth)
        {
            if (string.IsNullOrEmpty(text))
            {
                return string.Empty;
            }
            if (MeasureWidth(g, text, font) <= maxWidth)
            {
                return text;
            }
            string result = text;
            while (result.Length > 1 && MeasureWidth(g, result + "…", font) > maxWidth)
            {
                result = result.Substring(0, result.Length - 1);
            }
            return result + "…";
        }

        public static Color WithAlpha(Color color, int alpha)
        {
            return Color.FromArgb(Math.Max(0, Math.Min(255, alpha)), color.R, color.G, color.B);
        }

        public static Color Mix(Color a, Color b, float t)
        {
            t = Math.Max(0f, Math.Min(1f, t));
            return Color.FromArgb(
                (int)(a.A + (b.A - a.A) * t),
                (int)(a.R + (b.R - a.R) * t),
                (int)(a.G + (b.G - a.G) * t),
                (int)(a.B + (b.B - a.B) * t));
        }

        public static string FormatDuration(TimeSpan span)
        {
            if (span.TotalSeconds < 0)
            {
                span = TimeSpan.Zero;
            }
            if (span.TotalHours >= 1)
            {
                return string.Format("{0}:{1:00}:{2:00}", (int)span.TotalHours, span.Minutes, span.Seconds);
            }
            return string.Format("{0:00}:{1:00}", span.Minutes, span.Seconds);
        }

        public static string FormatClock(DateTime time)
        {
            return time.ToString("HH:mm:ss");
        }

        public static void DrawGlyph(Graphics g, Glyph glyph, RectangleF rect, Color color, float strokeWidth)
        {
            if (glyph == Glyph.None || rect.Width <= 0f || rect.Height <= 0f)
            {
                return;
            }
            float scale = Math.Min(rect.Width, rect.Height) / 24f;
            GraphicsState state = g.Save();
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.TranslateTransform(rect.X + (rect.Width - 24f * scale) / 2f, rect.Y + (rect.Height - 24f * scale) / 2f);
            g.ScaleTransform(scale, scale);
            float pw = Math.Max(0.5f, strokeWidth / scale);
            using (Pen pen = new Pen(color, pw))
            using (SolidBrush brush = new SolidBrush(color))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                pen.LineJoin = LineJoin.Round;

                switch (glyph)
                {
                    case Glyph.Plus:
                        g.DrawLine(pen, 12f, 5f, 12f, 19f);
                        g.DrawLine(pen, 5f, 12f, 19f, 12f);
                        break;
                    case Glyph.Scan:
                        g.DrawLines(pen, new PointF[] { new PointF(4f, 9f), new PointF(4f, 4f), new PointF(9f, 4f) });
                        g.DrawLines(pen, new PointF[] { new PointF(15f, 4f), new PointF(20f, 4f), new PointF(20f, 9f) });
                        g.DrawLines(pen, new PointF[] { new PointF(20f, 15f), new PointF(20f, 20f), new PointF(15f, 20f) });
                        g.DrawLines(pen, new PointF[] { new PointF(9f, 20f), new PointF(4f, 20f), new PointF(4f, 15f) });
                        g.DrawLine(pen, 7f, 12f, 17f, 12f);
                        break;
                    case Glyph.Refresh:
                        g.DrawArc(pen, 5f, 5f, 14f, 14f, -42f, 286f);
                        g.DrawLines(pen, new PointF[] { new PointF(13.5f, 3.5f), new PointF(18f, 6.4f), new PointF(14.2f, 9.8f) });
                        break;
                    case Glyph.Folder:
                        using (GraphicsPath p = new GraphicsPath())
                        {
                            p.AddLines(new PointF[] { new PointF(3f, 19f), new PointF(3f, 6.5f), new PointF(9f, 6.5f), new PointF(11.3f, 9f), new PointF(21f, 9f), new PointF(21f, 19f) });
                            p.CloseFigure();
                            g.DrawPath(pen, p);
                        }
                        break;
                    case Glyph.Copy:
                        g.DrawLines(pen, new PointF[] { new PointF(9f, 5f), new PointF(5f, 5f), new PointF(5f, 17f) });
                        g.DrawRectangle(pen, 9f, 9f, 10f, 11f);
                        break;
                    case Glyph.Trash:
                        g.DrawLine(pen, 5f, 7f, 19f, 7f);
                        g.DrawLine(pen, 9f, 4f, 15f, 4f);
                        g.DrawLines(pen, new PointF[] { new PointF(7f, 7f), new PointF(8.2f, 20f), new PointF(15.8f, 20f), new PointF(17f, 7f) });
                        g.DrawLine(pen, 10.5f, 10.5f, 10.5f, 16.5f);
                        g.DrawLine(pen, 13.5f, 10.5f, 13.5f, 16.5f);
                        break;
                    case Glyph.Play:
                        g.FillPolygon(brush, new PointF[] { new PointF(8f, 5f), new PointF(19f, 12f), new PointF(8f, 19f) });
                        break;
                    case Glyph.Close:
                        g.DrawLine(pen, 6f, 6f, 18f, 18f);
                        g.DrawLine(pen, 18f, 6f, 6f, 18f);
                        break;
                    case Glyph.Check:
                        g.DrawLines(pen, new PointF[] { new PointF(5f, 12.5f), new PointF(10f, 17.5f), new PointF(19f, 7f) });
                        break;
                    case Glyph.Minimize:
                        g.DrawLine(pen, 6f, 12f, 18f, 12f);
                        break;
                    case Glyph.Shield:
                        using (GraphicsPath sp = new GraphicsPath())
                        {
                            sp.AddLines(new PointF[] { new PointF(12f, 3f), new PointF(19f, 5.8f), new PointF(19f, 11.2f) });
                            sp.AddBezier(new PointF(19f, 11.2f), new PointF(19f, 15.8f), new PointF(16f, 19.3f), new PointF(12f, 21f));
                            sp.AddBezier(new PointF(12f, 21f), new PointF(8f, 19.3f), new PointF(5f, 15.8f), new PointF(5f, 11.2f));
                            sp.AddLine(new PointF(5f, 11.2f), new PointF(5f, 5.8f));
                            sp.CloseFigure();
                            g.DrawPath(pen, sp);
                        }
                        g.DrawLines(pen, new PointF[] { new PointF(9f, 11.8f), new PointF(11.2f, 14.1f), new PointF(15.2f, 9.5f) });
                        break;
                    case Glyph.Clock:
                        g.DrawEllipse(pen, 3.5f, 3.5f, 17f, 17f);
                        g.DrawLines(pen, new PointF[] { new PointF(12f, 7.2f), new PointF(12f, 12f), new PointF(15.6f, 14.1f) });
                        break;
                    case Glyph.Power:
                        g.DrawArc(pen, 4f, 4.5f, 16f, 16f, -55f, 290f);
                        g.DrawLine(pen, 12f, 3f, 12f, 12f);
                        break;
                    case Glyph.Apps:
                        g.DrawRectangle(pen, 4f, 4f, 6f, 6f);
                        g.DrawRectangle(pen, 14f, 4f, 6f, 6f);
                        g.DrawRectangle(pen, 4f, 14f, 6f, 6f);
                        g.DrawRectangle(pen, 14f, 14f, 6f, 6f);
                        break;
                    case Glyph.Info:
                        g.DrawEllipse(pen, 3.5f, 3.5f, 17f, 17f);
                        g.DrawLine(pen, 12f, 11f, 12f, 17f);
                        g.FillEllipse(brush, 11f, 6.6f, 2f, 2f);
                        break;
                    case Glyph.Exit:
                        g.DrawLines(pen, new PointF[] { new PointF(10f, 4f), new PointF(5f, 4f), new PointF(5f, 20f), new PointF(10f, 20f) });
                        g.DrawLine(pen, 10f, 12f, 20f, 12f);
                        g.DrawLines(pen, new PointF[] { new PointF(16f, 8f), new PointF(20f, 12f), new PointF(16f, 16f) });
                        break;
                    case Glyph.Logs:
                        g.DrawLine(pen, 9f, 6f, 20f, 6f);
                        g.DrawLine(pen, 9f, 12f, 20f, 12f);
                        g.DrawLine(pen, 9f, 18f, 20f, 18f);
                        g.FillEllipse(brush, 4.3f, 5.1f, 1.9f, 1.9f);
                        g.FillEllipse(brush, 4.3f, 11.1f, 1.9f, 1.9f);
                        g.FillEllipse(brush, 4.3f, 17.1f, 1.9f, 1.9f);
                        break;
                    case Glyph.Settings:
                        g.DrawEllipse(pen, 8.6f, 8.6f, 6.8f, 6.8f);
                        g.DrawEllipse(pen, 5.3f, 5.3f, 13.4f, 13.4f);
                        for (int i = 0; i < 8; i++)
                        {
                            double angle = Math.PI / 4.0 * i;
                            float x1 = 12f + (float)Math.Cos(angle) * 6.6f;
                            float y1 = 12f + (float)Math.Sin(angle) * 6.6f;
                            float x2 = 12f + (float)Math.Cos(angle) * 9.3f;
                            float y2 = 12f + (float)Math.Sin(angle) * 9.3f;
                            g.DrawLine(pen, x1, y1, x2, y2);
                        }
                        break;
                    case Glyph.ArrowRight:
                        g.DrawLine(pen, 5f, 12f, 19f, 12f);
                        g.DrawLines(pen, new PointF[] { new PointF(14f, 7f), new PointF(19f, 12f), new PointF(14f, 17f) });
                        break;
                    case Glyph.Search:
                        g.DrawEllipse(pen, 4f, 4f, 12.5f, 12.5f);
                        g.DrawLine(pen, 15f, 15f, 20.5f, 20.5f);
                        break;
                }
            }
            g.Restore(state);
        }

        public static void DrawDashedRound(Graphics g, RectangleF rect, float radius, Color border, Color fill)
        {
            SmoothingMode old = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath path = RoundedPath(rect, radius))
            {
                if (fill.A > 0)
                {
                    using (SolidBrush b = new SolidBrush(fill))
                    {
                        g.FillPath(b, path);
                    }
                }
                using (Pen pen = new Pen(border, 1.4f))
                {
                    pen.DashStyle = DashStyle.Custom;
                    pen.DashPattern = new float[] { 4.2f, 3.2f };
                    g.DrawPath(pen, path);
                }
            }
            g.SmoothingMode = old;
        }

        public static void DrawBrandMark(Graphics g, RectangleF tile, float radius)
        {
            // 品牌标记：纸面底 + 墨色 G + 陶土色圆点。
            if (tile.Width <= 0f || tile.Height <= 0f)
            {
                return;
            }
            Color paper = Color.FromArgb(243, 237, 226);
            Color ink = Color.FromArgb(20, 38, 60);
            Color accent = Color.FromArgb(232, 117, 61);
            GraphicsState state = g.Save();
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath tilePath = RoundedPath(tile, radius))
            using (SolidBrush paperBrush = new SolidBrush(paper))
            using (SolidBrush inkBrush = new SolidBrush(ink))
            using (SolidBrush accentBrush = new SolidBrush(accent))
            using (Pen edge = new Pen(Color.FromArgb(46, ink), Math.Max(1f, tile.Width * 0.014f)))
            {
                g.FillPath(paperBrush, tilePath);
                g.DrawPath(edge, tilePath);
                g.SetClip(tilePath, CombineMode.Intersect);
                g.TranslateTransform(tile.X, tile.Y);
                g.ScaleTransform(tile.Width, tile.Height);

                float cx = 0.4727f;
                float cy = 0.5f;
                float outer = 0.3068f;
                float inner = 0.1932f;
                g.FillEllipse(inkBrush, cx - outer, cy - outer, outer * 2f, outer * 2f);
                g.FillEllipse(paperBrush, cx - inner, cy - inner, inner * 2f, inner * 2f);

                PointF[] wedge = new PointF[34];
                wedge[0] = new PointF(cx, cy);
                for (int i = 0; i <= 32; i++)
                {
                    double angle = (-42.0 + 50.0 * i / 32.0) * Math.PI / 180.0;
                    wedge[i + 1] = new PointF(cx + (float)Math.Cos(angle) * 0.45f, cy + (float)Math.Sin(angle) * 0.45f);
                }
                g.FillPolygon(paperBrush, wedge);
                g.FillRectangle(inkBrush, 0.482f, 0.447f, 0.293f, 0.106f);
                g.FillEllipse(accentBrush, 0.7546f, 0.1478f, 0.109f, 0.109f);
            }
            g.Restore(state);
        }

        public static void BeginWindowDrag(Control control)
        {
            Form form = control.FindForm();
            if (form == null)
            {
                return;
            }
            WindowUtil.BeginDrag(form);
        }
    }

    public static class IconCache
    {
        private static readonly Dictionary<string, Bitmap> Cache = new Dictionary<string, Bitmap>(StringComparer.OrdinalIgnoreCase);

        public static Bitmap Get(string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                return null;
            }
            Bitmap existing;
            if (Cache.TryGetValue(path, out existing))
            {
                return existing;
            }
            Bitmap result = null;
            try
            {
                if (File.Exists(path))
                {
                    using (Icon icon = Icon.ExtractAssociatedIcon(path))
                    {
                        if (icon != null)
                        {
                            using (Bitmap raw = icon.ToBitmap())
                            {
                                result = ResizeBitmap(raw, 40);
                            }
                        }
                    }
                }
            }
            catch
            {
                result = null;
            }
            Cache[path] = result;
            return result;
        }

        public static void Invalidate(string path)
        {
            if (!string.IsNullOrEmpty(path))
            {
                Cache.Remove(path);
            }
        }

        private static Bitmap ResizeBitmap(Bitmap source, int size)
        {
            Bitmap result = new Bitmap(size, size, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(result))
            {
                g.Clear(Color.Transparent);
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.SmoothingMode = SmoothingMode.HighQuality;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.DrawImage(source, new Rectangle(0, 0, size, size));
            }
            return result;
        }

        public static void DrawAppIcon(Graphics g, RectangleF rect, string path, string name, float radius)
        {
            Bitmap bmp = Get(path);
            if (bmp != null)
            {
                GraphicsState state = g.Save();
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (GraphicsPath clip = Ui.RoundedPath(rect, radius))
                {
                    g.SetClip(clip);
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.DrawImage(bmp, rect);
                }
                g.Restore(state);
                return;
            }

            int hash = 0;
            string key = string.IsNullOrEmpty(name) ? "软" : name;
            for (int i = 0; i < key.Length; i++)
            {
                hash = (hash * 31 + key[i]) & 0x7fffffff;
            }
            string hex = Ui.IconPalette[hash % Ui.IconPalette.Length];
            Color baseColor = ColorTranslator.FromHtml("#" + hex);
            Color lightColor = Ui.Mix(baseColor, Color.White, 0.25f);
            Ui.FillRound(g, rect, radius, baseColor);
            using (LinearGradientBrush brush = new LinearGradientBrush(rect, lightColor, baseColor, 55f))
            using (GraphicsPath clip = Ui.RoundedPath(rect, radius))
            {
                GraphicsState state = g.Save();
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.SetClip(clip);
                g.FillRectangle(brush, rect);
                g.Restore(state);
            }
            string letter = key.Substring(0, 1).ToUpperInvariant();
            using (Font font = new Font("Microsoft YaHei UI", rect.Height * 0.43f, FontStyle.Bold, GraphicsUnit.Pixel))
            {
                Ui.DrawText(g, letter, font, Color.White, rect, StringAlignment.Center, StringAlignment.Center, false, false);
            }
        }
    }

    internal static class WindowUtil
    {
        private const int WM_NCLBUTTONDOWN = 0xA1;
        private const int HTCAPTION = 0x2;

        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, int wParam, int lParam);

        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
        private static extern int SetWindowTheme(IntPtr hWnd, string subAppName, string subIdList);

        public static void SetControlTheme(Control control, bool dark)
        {
            if (control == null || !control.IsHandleCreated)
            {
                return;
            }
            try
            {
                SetWindowTheme(control.Handle, dark ? "DarkMode_Explorer" : "Explorer", null);
            }
            catch
            {
            }
        }

        public static void BeginDrag(Form form)
        {
            if (form == null || !form.Visible)
            {
                return;
            }
            ReleaseCapture();
            SendMessage(form.Handle, WM_NCLBUTTONDOWN, HTCAPTION, 0);
        }
    }

    public static class IdleDetector
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct LASTINPUTINFO
        {
            public uint cbSize;
            public uint dwTime;
        }

        [DllImport("user32.dll")]
        private static extern bool GetLastInputInfo(ref LASTINPUTINFO plii);

        public static double GetIdleSeconds()
        {
            try
            {
                LASTINPUTINFO info = new LASTINPUTINFO();
                info.cbSize = (uint)Marshal.SizeOf(typeof(LASTINPUTINFO));
                if (!GetLastInputInfo(ref info))
                {
                    return 0;
                }
                uint tick = unchecked((uint)Environment.TickCount);
                uint elapsed = unchecked(tick - info.dwTime);
                double seconds = elapsed / 1000.0;
                if (seconds < 0 || seconds > 60 * 60 * 24 * 30)
                {
                    return 0;
                }
                return seconds;
            }
            catch
            {
                return 0;
            }
        }
    }

    public static class ShortcutResolver
    {
        public static object CreateShell()
        {
            try
            {
                Type type = Type.GetTypeFromProgID("WScript.Shell");
                if (type == null)
                {
                    return null;
                }
                return Activator.CreateInstance(type);
            }
            catch
            {
                return null;
            }
        }

        public static string Resolve(object shell, string shortcutPath)
        {
            if (shell == null || string.IsNullOrEmpty(shortcutPath))
            {
                return null;
            }
            try
            {
                object shortcut = shell.GetType().InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { shortcutPath });
                if (shortcut == null)
                {
                    return null;
                }
                object target = shortcut.GetType().InvokeMember("TargetPath", BindingFlags.GetProperty, null, shortcut, null);
                string result = target as string;
                if (!string.IsNullOrEmpty(result))
                {
                    result = Environment.ExpandEnvironmentVariables(result.Trim().Trim('"'));
                }
                if (Marshal.IsComObject(shortcut))
                {
                    Marshal.ReleaseComObject(shortcut);
                }
                return result;
            }
            catch
            {
                return null;
            }
        }

        public static string Resolve(string shortcutPath)
        {
            object shell = CreateShell();
            try
            {
                return Resolve(shell, shortcutPath);
            }
            finally
            {
                if (shell != null && Marshal.IsComObject(shell))
                {
                    try { Marshal.ReleaseComObject(shell); } catch { }
                }
            }
        }
    }

    public static class AutoStartManager
    {
        public const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        public const string ValueName = "GuardianProc";
        public const string LegacyValueName = "RemoteGuard";

        public static string BuildCommand()
        {
            return "\"" + Application.ExecutablePath + "\" --autostart";
        }

        public static bool IsEnabled()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKeyPath, false))
                {
                    if (key == null)
                    {
                        return false;
                    }
                    string value = key.GetValue(ValueName) as string;
                    string legacy = key.GetValue(LegacyValueName) as string;
                    return !string.IsNullOrEmpty(value) || !string.IsNullOrEmpty(legacy);
                }
            }
            catch
            {
                return false;
            }
        }

        public static void SetEnabled(bool enabled)
        {
            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(RunKeyPath))
            {
                if (key == null)
                {
                    throw new InvalidOperationException("无法打开当前用户的启动项注册表键。");
                }
                if (enabled)
                {
                    key.SetValue(ValueName, BuildCommand(), RegistryValueKind.String);
                    // 迁移旧版 RemoteGuard 启动项。
                    key.DeleteValue(LegacyValueName, false);
                }
                else
                {
                    // 删除新旧两套启动项。
                    key.DeleteValue(ValueName, false);
                    key.DeleteValue(LegacyValueName, false);
                }
            }
        }

        public static void RefreshIfEnabled()
        {
            try
            {
                if (IsEnabled())
                {
                    SetEnabled(true);
                }
            }
            catch
            {
            }
        }
    }
}
