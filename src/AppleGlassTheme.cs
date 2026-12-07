// ============================================================================
//  IDM Pro Tool — IDM 授权流白盒审计与二进制补丁工具
//  Copyright (C) 2026  angusdevgo
//
//  This program is free software: you can redistribute it and/or modify
//  it under the terms of the GNU General Public License as published by
//  the Free Software Foundation, either version 3 of the License, or
//  (at your option) any later version.
//
//  This program is distributed in the hope that it will be useful,
//  but WITHOUT ANY WARRANTY; without even the implied warranty of
//  MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
//  GNU General Public License for more details.
//
//  You should have received a copy of the GNU General Public License
//  along with this program.  If not, see <https://www.gnu.org/licenses/>.
// ============================================================================

using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;

namespace IDM_Toolkit_Wpf
{
    public enum AppThemeMode
    {
        Dark,
        Light
    }

    /// <summary>
    /// Apple Liquid Glass × Bloom「草色 (Mint · hue 160)」日间 / 夜间双模式视觉体系。
    /// 参考 webkubor/dsh-bloom-theme 双轨制设计：
    ///   - 可读轨（WCAG 4.5:1+）：日间松针绿 #237752 / 夜间嫩草绿 #78DCA9；
    ///   - 气质轨（莫兰迪氛围）：RGB(128, 196, 166) 低透明度环境漫射光斑；
    ///   - 玻璃材质：半透明层次面板 + 斜向镜面发丝高光边框 + 柔和悬浮投影。
    /// </summary>
    public static class AppleGlassTheme
    {
        public static AppThemeMode Current { get; private set; }
        public static bool IsDark { get { return Current == AppThemeMode.Dark; } }

        static AppleGlassTheme()
        {
            Current = LoadSavedTheme();
        }

        private static string ThemeConfigPath
        {
            get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "theme.cfg"); }
        }

        private static AppThemeMode LoadSavedTheme()
        {
            try
            {
                if (File.Exists(ThemeConfigPath))
                {
                    string v = File.ReadAllText(ThemeConfigPath).Trim().ToLowerInvariant();
                    if (v == "light" || v == "day") return AppThemeMode.Light;
                    if (v == "dark" || v == "night") return AppThemeMode.Dark;
                }
            }
            catch { }
            return AppThemeMode.Dark;
        }

        public static void SetTheme(AppThemeMode mode, bool persist = true)
        {
            Current = mode;
            if (!persist) return;
            try
            {
                File.WriteAllText(ThemeConfigPath, mode == AppThemeMode.Light ? "light" : "dark");
            }
            catch { }
        }

        // ===== 字体栈 =====
        public static readonly FontFamily UiFont = new FontFamily("Segoe UI Variable Text, Segoe UI, Microsoft YaHei UI");
        public static readonly FontFamily DisplayFont = new FontFamily("Segoe UI Variable Display, Segoe UI, Microsoft YaHei UI");
        public static readonly FontFamily MonoFont = new FontFamily("Cascadia Code, Consolas, Courier New");

        // ===== Bloom 草色 (Mint) 核心双轨色板 =====
        // 莫兰迪氛围主色 (128, 196, 166)
        public static readonly Color MorandiGrass = Color.FromRgb(128, 196, 166); // #80C4A6
        public static readonly Color MotionLeafD  = Color.FromRgb(168, 220, 140); // #A8DC8C
        public static readonly Color MotionTealD  = Color.FromRgb(105, 211, 198); // #69D3C6
        public static readonly Color MotionLeafL  = Color.FromRgb(79, 118, 56);   // #4F7638
        public static readonly Color MotionTealL  = Color.FromRgb(0, 118, 109);   // #00766D

        // 主题强调色（草色可读轨）
        public static Color AccentPrimary      { get { return IsDark ? Color.FromRgb(120, 220, 169) : Color.FromRgb(35, 119, 82); } }   // #78DCA9 / #237752
        public static Color AccentBtnBg        { get { return IsDark ? Color.FromRgb(42, 138, 95)   : Color.FromRgb(35, 119, 82); } }   // #2A8A5F / #237752
        public static Color AccentBtnHover     { get { return IsDark ? Color.FromRgb(54, 160, 112)  : Color.FromRgb(27, 98, 66); } }    // #36A070 / #1B6242

        // 语义功能色（与草色底板和谐共存）
        public static Color SystemBlue         { get { return IsDark ? Color.FromRgb(36, 132, 122)  : Color.FromRgb(0, 118, 109); } }   // 青黛/天青 #24847A / #00766D
        public static Color SystemBlueHover    { get { return IsDark ? Color.FromRgb(48, 154, 143)  : Color.FromRgb(0, 97, 89); } }
        public static Color SystemBlueText     { get { return IsDark ? Color.FromRgb(105, 211, 198) : Color.FromRgb(0, 108, 99); } }

        public static Color SystemGreen        { get { return AccentBtnBg; } }
        public static Color SystemGreenHover   { get { return AccentBtnHover; } }
        public static Color SystemGreenText    { get { return AccentPrimary; } }

        public static Color SystemOrange       { get { return IsDark ? Color.FromRgb(198, 124, 24)  : Color.FromRgb(180, 102, 12); } }  // 暖琥珀（与草色冷暖平衡）
        public static Color SystemOrangeHover  { get { return IsDark ? Color.FromRgb(218, 142, 38)  : Color.FromRgb(154, 86, 8); } }
        public static Color SystemOrangeText   { get { return IsDark ? Color.FromRgb(245, 189, 98)  : Color.FromRgb(166, 92, 8); } }

        public static Color SystemRed          { get { return IsDark ? Color.FromRgb(196, 66, 66)   : Color.FromRgb(186, 52, 52); } }   // 柔朱砂红
        public static Color SystemRedHover     { get { return IsDark ? Color.FromRgb(218, 82, 82)   : Color.FromRgb(158, 40, 40); } }
        public static Color SystemRedText      { get { return IsDark ? Color.FromRgb(246, 134, 128) : Color.FromRgb(176, 44, 44); } }

        public static Color SystemIndigo       { get { return IsDark ? Color.FromRgb(128, 196, 166) : Color.FromRgb(56, 128, 96); } }

        // ===== 文字层级（对齐 txD #EDF3F0 / txL #19221D）=====
        public static Color TextPrimary        { get { return IsDark ? Color.FromRgb(237, 243, 240) : Color.FromRgb(25, 34, 29); } }
        public static Color TextSecondary      { get { return IsDark ? Color.FromRgb(165, 184, 174) : Color.FromRgb(78, 98, 88); } }
        public static Color TextTertiary       { get { return IsDark ? Color.FromRgb(118, 138, 128) : Color.FromRgb(116, 136, 126); } }

        // ===== 按钮与边框 =====
        public static Color NeutralBtnBg       { get { return IsDark ? Color.FromArgb(165, 42, 52, 47)  : Color.FromArgb(220, 234, 241, 237); } }
        public static Color NeutralBtnHover    { get { return IsDark ? Color.FromArgb(215, 56, 69, 63)  : Color.FromArgb(245, 222, 233, 227); } }
        public static Color NeutralBtnText     { get { return TextPrimary; } }
        public static Color SubtleBorder       { get { return IsDark ? Color.FromArgb(46, 196, 228, 212) : Color.FromArgb(48, 35, 119, 82); } }

        // ===== Win11 DWM 标题栏与外框色 (COLORREF = 0x00BBGGRR) =====
        public static int DwmCaptionColor      { get { return IsDark ? 0x00131511 : 0x00F6F8F4; } } // #111513 / #F4F8F6
        public static int DwmBorderColor       { get { return IsDark ? 0x002C3630 : 0x00D2DED8; } }

        // ===== 玻璃表面填充画刷 =====

        /// <summary>主窗口底板（暗色 baseD #111513→#1A211E / 亮色 bgL #F4F8F6→#ECF3EF）</summary>
        public static Brush CreateAmbientCanvasBrush()
        {
            LinearGradientBrush bg = new LinearGradientBrush();
            bg.StartPoint = new Point(0, 0);
            bg.EndPoint = new Point(1, 1);
            if (IsDark)
            {
                bg.GradientStops.Add(new GradientStop(Color.FromRgb(17, 21, 19), 0.0));   // #111513
                bg.GradientStops.Add(new GradientStop(Color.FromRgb(23, 30, 27), 0.50));  // #171E1B
                bg.GradientStops.Add(new GradientStop(Color.FromRgb(15, 19, 17), 1.0));   // #0F1311
            }
            else
            {
                bg.GradientStops.Add(new GradientStop(Color.FromRgb(244, 248, 246), 0.0)); // #F4F8F6
                bg.GradientStops.Add(new GradientStop(Color.FromRgb(238, 245, 241), 0.52));// #EEF5F1
                bg.GradientStops.Add(new GradientStop(Color.FromRgb(233, 242, 237), 1.0)); // #E9F2ED
            }
            bg.Freeze();
            return bg;
        }

        /// <summary>莫兰迪草色环境漫射光斑（复刻 dsh-bloom-theme 顶角/底角呼吸光感）</summary>
        public static Brush CreateTopAmbientOrb()
        {
            Color c = IsDark ? Color.FromArgb(42, 128, 196, 166) : Color.FromArgb(62, 128, 196, 166);
            RadialGradientBrush orb = new RadialGradientBrush(c, Color.FromArgb(0, 128, 196, 166));
            orb.Center = new Point(0.86, 0.06);
            orb.GradientOrigin = new Point(0.86, 0.06);
            orb.RadiusX = 0.58;
            orb.RadiusY = 0.58;
            orb.Freeze();
            return orb;
        }

        public static Brush CreateBottomAmbientOrb()
        {
            Color c = IsDark ? Color.FromArgb(30, 105, 211, 198) : Color.FromArgb(44, 152, 212, 184);
            RadialGradientBrush orb = new RadialGradientBrush(c, Color.FromArgb(0, 105, 211, 198));
            orb.Center = new Point(0.16, 0.92);
            orb.GradientOrigin = new Point(0.16, 0.92);
            orb.RadiusX = 0.54;
            orb.RadiusY = 0.54;
            orb.Freeze();
            return orb;
        }

        /// <summary>悬浮毛玻璃侧边栏填充</summary>
        public static Brush CreateSidebarGlassBrush()
        {
            LinearGradientBrush b = new LinearGradientBrush();
            b.StartPoint = new Point(0, 0);
            b.EndPoint = new Point(0.2, 1);
            if (IsDark)
            {
                b.GradientStops.Add(new GradientStop(Color.FromArgb(215, 22, 28, 25), 0.0));
                b.GradientStops.Add(new GradientStop(Color.FromArgb(205, 16, 20, 18), 1.0));
            }
            else
            {
                b.GradientStops.Add(new GradientStop(Color.FromArgb(228, 246, 250, 248), 0.0));
                b.GradientStops.Add(new GradientStop(Color.FromArgb(218, 236, 242, 239), 1.0));
            }
            b.Freeze();
            return b;
        }

        /// <summary>标准毛玻璃卡片填充</summary>
        public static Brush CreateCardGlassBrush()
        {
            LinearGradientBrush b = new LinearGradientBrush();
            b.StartPoint = new Point(0, 0);
            b.EndPoint = new Point(0, 1);
            if (IsDark)
            {
                b.GradientStops.Add(new GradientStop(Color.FromArgb(190, 36, 44, 40), 0.0));
                b.GradientStops.Add(new GradientStop(Color.FromArgb(178, 26, 33, 30), 1.0));
            }
            else
            {
                b.GradientStops.Add(new GradientStop(Color.FromArgb(236, 252, 254, 253), 0.0));
                b.GradientStops.Add(new GradientStop(Color.FromArgb(224, 244, 249, 246), 1.0));
            }
            b.Freeze();
            return b;
        }

        /// <summary>内嵌次级玻璃面板填充</summary>
        public static Brush CreateSubGlassBrush()
        {
            SolidColorBrush b = IsDark
                ? new SolidColorBrush(Color.FromArgb(130, 14, 18, 16))
                : new SolidColorBrush(Color.FromArgb(185, 232, 240, 236));
            b.Freeze();
            return b;
        }

        /// <summary>控制台毛玻璃背景（暗色保持深翠墨黑，亮色采用柔和浅雾青白）</summary>
        public static Brush CreateConsoleGlassBrush()
        {
            SolidColorBrush b = IsDark
                ? new SolidColorBrush(Color.FromArgb(215, 13, 17, 15))
                : new SolidColorBrush(Color.FromArgb(238, 247, 251, 249));
            b.Freeze();
            return b;
        }

        public static Color ConsoleTextColor
        {
            get { return IsDark ? Color.FromRgb(120, 220, 169) : Color.FromRgb(26, 94, 65); }
        }

        /// <summary>高光镜面发丝边框</summary>
        public static Brush CreateSpecularBorderBrush(byte topAlpha, byte bottomAlpha)
        {
            LinearGradientBrush b = new LinearGradientBrush();
            b.StartPoint = new Point(0, 0);
            b.EndPoint = new Point(1, 1);
            if (IsDark)
            {
                b.GradientStops.Add(new GradientStop(Color.FromArgb(topAlpha, 218, 242, 230), 0.0));
                b.GradientStops.Add(new GradientStop(Color.FromArgb((byte)((topAlpha + bottomAlpha) / 2), 140, 196, 170), 0.5));
                b.GradientStops.Add(new GradientStop(Color.FromArgb(bottomAlpha, 255, 255, 255), 1.0));
            }
            else
            {
                b.GradientStops.Add(new GradientStop(Color.FromArgb(235, 255, 255, 255), 0.0));
                b.GradientStops.Add(new GradientStop(Color.FromArgb(52, 35, 119, 82), 0.55));
                b.GradientStops.Add(new GradientStop(Color.FromArgb(36, 35, 119, 82), 1.0));
            }
            b.Freeze();
            return b;
        }

        /// <summary>带主题色微光的高光边框</summary>
        public static Brush CreateTintedSpecularBorder(Color tint, byte tintAlpha)
        {
            LinearGradientBrush b = new LinearGradientBrush();
            b.StartPoint = new Point(0, 0);
            b.EndPoint = new Point(1, 1);
            if (IsDark)
            {
                b.GradientStops.Add(new GradientStop(Color.FromArgb(tintAlpha, tint.R, tint.G, tint.B), 0.0));
                b.GradientStops.Add(new GradientStop(Color.FromArgb(46, 218, 242, 230), 0.55));
                b.GradientStops.Add(new GradientStop(Color.FromArgb(20, 255, 255, 255), 1.0));
            }
            else
            {
                b.GradientStops.Add(new GradientStop(Color.FromArgb(Math.Min((byte)135, tintAlpha), tint.R, tint.G, tint.B), 0.0));
                b.GradientStops.Add(new GradientStop(Color.FromArgb(200, 255, 255, 255), 0.45));
                b.GradientStops.Add(new GradientStop(Color.FromArgb(52, tint.R, tint.G, tint.B), 1.0));
            }
            b.Freeze();
            return b;
        }

        /// <summary>柔和悬浮投影</summary>
        public static DropShadowEffect CreateGlassShadow(double blur, double depth, double opacity)
        {
            DropShadowEffect eff = new DropShadowEffect
            {
                Color = IsDark ? Colors.Black : Color.FromRgb(25, 58, 43),
                Direction = 270,
                BlurRadius = blur,
                ShadowDepth = IsDark ? depth : Math.Max(2, depth * 0.65),
                Opacity = IsDark ? opacity : Math.Min(0.14, opacity * 0.34)
            };
            eff.Freeze();
            return eff;
        }

        /// <summary>创建标准 Apple Liquid Glass 卡片容器</summary>
        public static Border CreateGlassCard(Thickness padding, Thickness margin, double radius = 16, Color? accentTint = null)
        {
            Border card = new Border
            {
                CornerRadius = new CornerRadius(radius),
                Background = CreateCardGlassBrush(),
                BorderBrush = accentTint.HasValue
                    ? CreateTintedSpecularBorder(accentTint.Value, 110)
                    : CreateSpecularBorderBrush(56, 18),
                BorderThickness = new Thickness(1),
                Padding = padding,
                Margin = margin,
                Effect = CreateGlassShadow(22, 6, 0.32)
            };
            return card;
        }

        /// <summary>创建半透明玻璃胶囊徽章</summary>
        public static Border CreateGlassBadge(string text, Color accent)
        {
            Color fg = IsDark
                ? Color.FromRgb(
                    (byte)Math.Min(255, accent.R + 55),
                    (byte)Math.Min(255, accent.G + 55),
                    (byte)Math.Min(255, accent.B + 55))
                : Color.FromRgb(
                    (byte)Math.Max(0, accent.R - 12),
                    (byte)Math.Max(0, accent.G - 12),
                    (byte)Math.Max(0, accent.B - 12));

            Border badge = new Border
            {
                CornerRadius = new CornerRadius(10),
                Background = new SolidColorBrush(Color.FromArgb((byte)(IsDark ? 42 : 28), accent.R, accent.G, accent.B)),
                BorderBrush = new SolidColorBrush(Color.FromArgb((byte)(IsDark ? 95 : 75), accent.R, accent.G, accent.B)),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(9, 2.5, 9, 2.5),
                VerticalAlignment = VerticalAlignment.Center
            };
            badge.Child = new TextBlock
            {
                Text = text,
                FontFamily = UiFont,
                FontSize = 10.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(fg)
            };
            return badge;
        }

        /// <summary>创建 Apple 风格高光玻璃/主题色按钮</summary>
        public static Button CreateGlassButton(
            string text,
            Color normalBg,
            Color hoverBg,
            double width,
            double height,
            double cornerRadius,
            Color textColor,
            double fontSize,
            bool isBold,
            Color? customBorder = null,
            double borderThickness = 1)
        {
            Button btn = new Button
            {
                Content = text,
                Cursor = System.Windows.Input.Cursors.Hand,
                Foreground = new SolidColorBrush(textColor),
                FontSize = fontSize,
                FontWeight = isBold ? FontWeights.SemiBold : FontWeights.Normal,
                FontFamily = UiFont
            };

            if (!double.IsNaN(width)) btn.Width = width;
            if (!double.IsNaN(height)) btn.Height = height;

            LinearGradientBrush normalGrad = new LinearGradientBrush();
            normalGrad.StartPoint = new Point(0, 0);
            normalGrad.EndPoint = new Point(0, 1);
            normalGrad.GradientStops.Add(new GradientStop(
                Color.FromArgb(normalBg.A,
                    (byte)Math.Min(255, normalBg.R + 12),
                    (byte)Math.Min(255, normalBg.G + 12),
                    (byte)Math.Min(255, normalBg.B + 12)), 0.0));
            normalGrad.GradientStops.Add(new GradientStop(normalBg, 1.0));
            normalGrad.Freeze();

            LinearGradientBrush hoverGrad = new LinearGradientBrush();
            hoverGrad.StartPoint = new Point(0, 0);
            hoverGrad.EndPoint = new Point(0, 1);
            hoverGrad.GradientStops.Add(new GradientStop(
                Color.FromArgb(hoverBg.A,
                    (byte)Math.Min(255, hoverBg.R + 16),
                    (byte)Math.Min(255, hoverBg.G + 16),
                    (byte)Math.Min(255, hoverBg.B + 16)), 0.0));
            hoverGrad.GradientStops.Add(new GradientStop(hoverBg, 1.0));
            hoverGrad.Freeze();

            Brush borderBrush = customBorder.HasValue
                ? (Brush)new SolidColorBrush(customBorder.Value)
                : CreateSpecularBorderBrush(72, 22);

            ControlTemplate template = new ControlTemplate(typeof(Button));
            FrameworkElementFactory bd = new FrameworkElementFactory(typeof(Border), "bd");
            bd.SetValue(Border.CornerRadiusProperty, new CornerRadius(cornerRadius));
            bd.SetValue(Border.BackgroundProperty, normalGrad);
            if (borderThickness > 0)
            {
                bd.SetValue(Border.BorderBrushProperty, borderBrush);
                bd.SetValue(Border.BorderThicknessProperty, new Thickness(borderThickness));
            }
            bd.SetValue(Border.PaddingProperty, (!double.IsNaN(width) && width <= 44) ? new Thickness(0) : new Thickness(12, 0, 12, 0));

            FrameworkElementFactory cp = new FrameworkElementFactory(typeof(ContentPresenter));
            cp.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            cp.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            bd.AppendChild(cp);

            template.VisualTree = bd;

            Trigger hoverTrig = new Trigger { Property = Button.IsMouseOverProperty, Value = true };
            hoverTrig.Setters.Add(new Setter(Border.BackgroundProperty, hoverGrad, "bd"));
            hoverTrig.Setters.Add(new Setter(Border.BorderBrushProperty, CreateTintedSpecularBorder(AccentPrimary, 140), "bd"));
            template.Triggers.Add(hoverTrig);

            Trigger pressTrig = new Trigger { Property = Button.IsPressedProperty, Value = true };
            pressTrig.Setters.Add(new Setter(Border.OpacityProperty, 0.85, "bd"));
            template.Triggers.Add(pressTrig);

            btn.Template = template;
            return btn;
        }

        /// <summary>创建日/夜自适应毛玻璃输入框（草色聚焦高亮环）</summary>
        public static TextBox CreateGlassInputBox(string defaultText, double width)
        {
            TextBox tb = new TextBox
            {
                Text = defaultText,
                Height = 32,
                FontFamily = UiFont,
                FontSize = 11.5,
                Foreground = new SolidColorBrush(TextPrimary),
                CaretBrush = new SolidColorBrush(AccentPrimary),
                SelectionBrush = new SolidColorBrush(Color.FromArgb(100, 35, 119, 82)),
                VerticalContentAlignment = VerticalAlignment.Center,
                Padding = new Thickness(9, 2, 9, 2),
                HorizontalAlignment = double.IsNaN(width) ? HorizontalAlignment.Stretch : HorizontalAlignment.Left
            };
            if (!double.IsNaN(width)) tb.Width = width;

            Color bgNormal = IsDark ? Color.FromArgb(150, 14, 18, 16) : Color.FromArgb(235, 255, 255, 255);
            Color bgFocus  = IsDark ? Color.FromArgb(190, 18, 24, 21) : Color.FromRgb(255, 255, 255);
            Color bdNormal = IsDark ? Color.FromArgb(52, 180, 220, 200) : Color.FromArgb(62, 35, 119, 82);

            ControlTemplate tpl = new ControlTemplate(typeof(TextBox));
            FrameworkElementFactory bd = new FrameworkElementFactory(typeof(Border), "bd");
            bd.SetValue(Border.CornerRadiusProperty, new CornerRadius(8));
            bd.SetValue(Border.BackgroundProperty, new SolidColorBrush(bgNormal));
            bd.SetValue(Border.BorderBrushProperty, new SolidColorBrush(bdNormal));
            bd.SetValue(Border.BorderThicknessProperty, new Thickness(1));

            FrameworkElementFactory sv = new FrameworkElementFactory(typeof(ScrollViewer), "PART_ContentHost");
            sv.SetValue(ScrollViewer.VerticalAlignmentProperty, VerticalAlignment.Center);
            sv.SetValue(ScrollViewer.MarginProperty, new Thickness(2, 0, 2, 0));
            bd.AppendChild(sv);

            tpl.VisualTree = bd;

            Trigger focusTrig = new Trigger { Property = TextBox.IsKeyboardFocusedProperty, Value = true };
            focusTrig.Setters.Add(new Setter(Border.BorderBrushProperty, new SolidColorBrush(AccentPrimary), "bd"));
            focusTrig.Setters.Add(new Setter(Border.BackgroundProperty, new SolidColorBrush(bgFocus), "bd"));
            tpl.Triggers.Add(focusTrig);

            tb.Template = tpl;
            return tb;
        }
    }
}
