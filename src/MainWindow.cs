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
using System.Collections.Generic;
using System.Globalization;
using System.Diagnostics;
using System.Net;
using System.Threading;
using System.Text;
using System.Text.RegularExpressions;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Interop;
using System.Windows.Media.Effects;
using System.Windows.Media.Animation;
using System.Security;
using System.Security.Principal;
using System.Security.AccessControl;
using Microsoft.Win32;
using Microsoft.Win32.SafeHandles;


namespace IDM_Toolkit_Wpf
{
    public partial class MainWindow : Window
    {
        private int _currentTabIndex = 0;

        private void RebuildUI()
        {
            int curTab = _currentTabIndex;
            string existingLog = (txtConsole != null) ? txtConsole.Text : null;
            this.Title = I18n.T("App.Title");
            this.Background = AppleGlassTheme.CreateAmbientCanvasBrush();
            ApplyDwmWindowTheme();
            BuildUI();
            if (existingLog != null && txtConsole != null)
            {
                if (existingLog.Contains("[系统初始化]") || existingLog.Contains("[System Init]"))
                {
                    txtConsole.Text = I18n.T("Log.Greeting");
                }
                else
                {
                    txtConsole.Text = existingLog;
                }
            }
            SwitchTab(curTab);
            RefreshAllStatus();
        }

        #region DWM 沉浸式暗黑标题栏 Win32 API

        private static ImageSource LoadAppIconImageSource()
        {
            try
            {
                using (Stream s = System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream("app_icon.png"))
                {
                    if (s != null)
                    {
                        BitmapImage bi = new BitmapImage();
                        bi.BeginInit();
                        bi.CacheOption = BitmapCacheOption.OnLoad;
                        bi.StreamSource = s;
                        bi.EndInit();
                        bi.Freeze();
                        return bi;
                    }
                }
            }
            catch { }

            try
            {
                string iconPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "app_icon.png");
                if (!File.Exists(iconPath))
                    iconPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "app.ico");
                if (File.Exists(iconPath))
                    return BitmapFrame.Create(new Uri(iconPath, UriKind.Absolute));
            }
            catch { }
            return null;
        }

        [DllImport("dwmapi.dll", PreserveSig = true)]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        private const int DWMWA_USE_IMMERSIVE_DARK_MODE_BEFORE_20H1 = 19;
        private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
        private const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
        private const int DWMWA_BORDER_COLOR = 34;
        private const int DWMWA_CAPTION_COLOR = 35;

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);
            ApplyDwmWindowTheme();
        }

        private void ApplyDwmWindowTheme()
        {
            try
            {
                IntPtr hwnd = new WindowInteropHelper(this).Handle;
                if (hwnd == IntPtr.Zero) return;
                int darkVal = AppleGlassTheme.IsDark ? 1 : 0;
                int res = DwmSetWindowAttribute(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE, ref darkVal, sizeof(int));
                if (res != 0)
                {
                    DwmSetWindowAttribute(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE_BEFORE_20H1, ref darkVal, sizeof(int));
                }
                int cornerPreference = 2; // DWMWCP_ROUND
                DwmSetWindowAttribute(hwnd, DWMWA_WINDOW_CORNER_PREFERENCE, ref cornerPreference, sizeof(int));
                int captionColor = AppleGlassTheme.DwmCaptionColor;
                DwmSetWindowAttribute(hwnd, DWMWA_CAPTION_COLOR, ref captionColor, sizeof(int));
                int borderColor = AppleGlassTheme.DwmBorderColor;
                DwmSetWindowAttribute(hwnd, DWMWA_BORDER_COLOR, ref borderColor, sizeof(int));
            }
            catch { }
        }

        #endregion

        // 侧边栏监控标签
        private TextBlock lblStatInstall;
        private TextBlock lblStatVer;
        private TextBlock lblStatAuth;
        private TextBlock lblStatProc;
        private TextBlock lblStatPath;
        private Button btnRestoreOrig;

        // 选项卡内容区
        private ScrollViewer viewCore;
        private ScrollViewer viewAdv;
        private Border viewLog;

        // 选项卡按钮
        private Button tabBtn1;
        private Button tabBtn2;
        private Button tabBtn3;

        // 控制台与全局状态
        private TextBox txtConsole;
        private TextBlock lblGlobalStatus;
        private ProgressBar progressBar;

        // 自定义授权输入控件
        private TextBox txtAuthName;
        private TextBox txtAuthEmail;
        private TextBox txtAuthSerial;

        // 高级策略控件
        private TextBlock lblUpdateStatus;
        private TextBlock lblHostsStatus;
        private TextBlock lblToolVer;
        private TextBlock lblToolUpdStatus;
        private Button btnToolCheckUpdate;
        private Button btnToolApplyUpdate;
        private Button btnToolVerifyHash;

        // Apple Liquid Glass × Bloom 草色 (Mint) 动态日间/夜间配色属性
        private static Color ColObsidian     { get { return AppleGlassTheme.IsDark ? Color.FromRgb(17, 21, 19) : Color.FromRgb(244, 248, 246); } }
        private static Color ColBorder       { get { return AppleGlassTheme.SubtleBorder; } }
        private static Color ColBorderMuted  { get { return AppleGlassTheme.SubtleBorder; } }
        private static Color ColBtnDark      { get { return AppleGlassTheme.NeutralBtnBg; } }
        private static Color ColBtnDarkHover { get { return AppleGlassTheme.NeutralBtnHover; } }

        private static Color ColAmber        { get { return AppleGlassTheme.SystemOrange; } }
        private static Color ColAmberHover   { get { return AppleGlassTheme.SystemOrangeHover; } }
        private static Color ColBlue         { get { return AppleGlassTheme.SystemBlue; } }
        private static Color ColBlueHover    { get { return AppleGlassTheme.SystemBlueHover; } }
        private static Color ColBlueBadgeFg  { get { return AppleGlassTheme.AccentPrimary; } }
        private static Color ColGreen        { get { return AppleGlassTheme.SystemGreen; } }
        private static Color ColGreenHover   { get { return AppleGlassTheme.SystemGreenHover; } }
        private static Color ColGreenBadgeFg { get { return AppleGlassTheme.AccentPrimary; } }
        private static Color ColRose         { get { return AppleGlassTheme.SystemRed; } }
        private static Color ColRoseHover    { get { return AppleGlassTheme.SystemRedHover; } }

        public MainWindow() : this(0) { }

        public MainWindow(int initialTab)
        {
            this.Title = I18n.T("App.Title");
            this.Width = 1160;
            this.Height = 810;
            this.MinWidth = 1080;
            this.MinHeight = 730;
            // A 150% display is 1280x800 DIPs; the fixed 810-DIP height would
            // center a window taller than the work area, so the close button of
            // the custom title bar lands off screen. Clamp to the work area.
            Rect workArea = SystemParameters.WorkArea;
            this.Width = Math.Min(this.Width, workArea.Width);
            this.Height = Math.Min(this.Height, workArea.Height);
            this.MinWidth = Math.Min(this.MinWidth, this.Width);
            this.MinHeight = Math.Min(this.MinHeight, this.Height);
            this.WindowStartupLocation = WindowStartupLocation.CenterScreen;
            this.Background = AppleGlassTheme.CreateAmbientCanvasBrush();
            this.FontFamily = AppleGlassTheme.UiFont;
            TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);
            TextOptions.SetTextRenderingMode(this, TextRenderingMode.ClearType);

            try
            {
                ImageSource appIconSrc = LoadAppIconImageSource();
                if (appIconSrc != null)
                {
                    this.Icon = appIconSrc;
                }
            }
            catch { }

            BuildUI();
            if (initialTab > 0 && initialTab < 3) SwitchTab(initialTab);
            RefreshAllStatus();
        }

        private void BuildUI()
        {
            // 最外层叠加画布：环境光晕层 + 悬浮玻璃内容层
            Grid shell = new Grid
            {
                Background = AppleGlassTheme.CreateAmbientCanvasBrush(),
                ClipToBounds = true
            };

            // 柔和莫兰迪草色环境漫射光斑（复刻 dsh-bloom-theme 顶角/底角呼吸光感）
            shell.Children.Add(new Border { Background = AppleGlassTheme.CreateTopAmbientOrb(), IsHitTestVisible = false });
            shell.Children.Add(new Border { Background = AppleGlassTheme.CreateBottomAmbientOrb(), IsHitTestVisible = false });

            Grid root = new Grid();
            root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(316) });
            root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            // 1. 悬浮毛玻璃侧边栏 (macOS Floating Sidebar)
            Border sidebarBorder = new Border
            {
                CornerRadius = new CornerRadius(18),
                Background = AppleGlassTheme.CreateSidebarGlassBrush(),
                BorderBrush = AppleGlassTheme.CreateSpecularBorderBrush(66, 18),
                BorderThickness = new Thickness(1),
                Margin = new Thickness(16, 14, 8, 16),
                Effect = AppleGlassTheme.CreateGlassShadow(26, 8, 0.38)
            };
            Grid.SetColumn(sidebarBorder, 0);
            sidebarBorder.Child = BuildSidebar();
            root.Children.Add(sidebarBorder);

            // 2. 右侧主工作区 (Main Panel)
            Grid mainPanel = BuildMainPanel();
            Grid.SetColumn(mainPanel, 1);
            root.Children.Add(mainPanel);

            shell.Children.Add(root);
            this.Content = shell;
        }

        #region 左侧边栏构建

        private UIElement BuildSidebar()
        {
            Grid sidebarGrid = new Grid();
            sidebarGrid.Margin = new Thickness(20, 24, 20, 20);
            sidebarGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Brand
            sidebarGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Status Dashboard
            sidebarGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Controls Header
            sidebarGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Controls Buttons
            sidebarGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); // Spacer
            sidebarGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Admin Badge

            // --- 顶部 Brand 区域 (含语言切换胶囊按钮) ---
            StackPanel brandBox = new StackPanel { Margin = new Thickness(0, 0, 0, 18) };

            Grid brandGrid = new Grid();
            brandGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            brandGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            StackPanel titleRow = new StackPanel { Orientation = Orientation.Horizontal };

            // 优先从内嵌托管资源加载图标（真单文件），找不到时回退到同目录文件
            try
            {
                ImageSource brandSrc = LoadAppIconImageSource();
                if (brandSrc != null)
                {
                    Image brandImg = new Image
                    {
                        Source = brandSrc,
                        Width = 26,
                        Height = 26,
                        Margin = new Thickness(0, 0, 10, 0),
                        VerticalAlignment = VerticalAlignment.Center
                    };
                    RenderOptions.SetBitmapScalingMode(brandImg, BitmapScalingMode.HighQuality);
                    titleRow.Children.Add(brandImg);
                }
                else
                {
                    titleRow.Children.Add(new TextBlock
                    {
                        Text = "⚡",
                        FontSize = 20,
                        Foreground = new SolidColorBrush(ColBlue),
                        Margin = new Thickness(0, 0, 8, 0),
                        VerticalAlignment = VerticalAlignment.Center
                    });
                }
            }
            catch
            {
                titleRow.Children.Add(new TextBlock
                {
                    Text = "⚡",
                    FontSize = 20,
                    Foreground = new SolidColorBrush(ColBlue),
                    Margin = new Thickness(0, 0, 8, 0),
                    VerticalAlignment = VerticalAlignment.Center
                });
            }

            titleRow.Children.Add(new TextBlock
            {
                Text = I18n.T("App.Title"),
                FontFamily = AppleGlassTheme.DisplayFont,
                FontSize = 18.5,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(AppleGlassTheme.TextPrimary),
                VerticalAlignment = VerticalAlignment.Center
            });
            Grid.SetColumn(titleRow, 0);
            brandGrid.Children.Add(titleRow);

            // 右侧双胶囊按钮：日/夜草色主题切换 + 中英语言切换
            StackPanel headerPills = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };

            string themeLabel = AppleGlassTheme.IsDark ? "☀" : "☾";
            Button btnThemeToggle = CreateCustomButton(
                themeLabel,
                ColBtnDark,
                ColBtnDarkHover,
                30, 26, 13,
                AppleGlassTheme.AccentPrimary, 13, true,
                ColBorderMuted, 1
            );
            btnThemeToggle.Padding = new Thickness(0);
            btnThemeToggle.Margin = new Thickness(0, 0, 5, 0);
            btnThemeToggle.ToolTip = I18n.Current == AppLanguage.En ? "Switch Grass Light / Dark Mode" : "切换草色日间 / 夜间模式";
            btnThemeToggle.Click += (s, e) =>
            {
                AppleGlassTheme.SetTheme(AppleGlassTheme.IsDark ? AppThemeMode.Light : AppThemeMode.Dark, true);
                RebuildUI();
            };
            headerPills.Children.Add(btnThemeToggle);

            Button btnLangToggle = CreateCustomButton(
                I18n.T("Brand.LangToggle"),
                ColBtnDark,
                ColBtnDarkHover,
                double.NaN, 26, 13,
                AppleGlassTheme.AccentPrimary, 11, true,
                ColBorderMuted, 1
            );
            btnLangToggle.Padding = new Thickness(9, 2, 9, 2);
            btnLangToggle.ToolTip = I18n.T("Brand.LangTooltip");
            btnLangToggle.Click += (s, e) =>
            {
                I18n.SetLanguage(I18n.Current == AppLanguage.Zh ? AppLanguage.En : AppLanguage.Zh);
                RebuildUI();
            };
            headerPills.Children.Add(btnLangToggle);

            Grid.SetColumn(headerPills, 1);
            brandGrid.Children.Add(headerPills);

            brandBox.Children.Add(brandGrid);

            Border badgeBox = AppleGlassTheme.CreateGlassBadge(I18n.T("Brand.Edition"), AppleGlassTheme.AccentPrimary);
            badgeBox.HorizontalAlignment = HorizontalAlignment.Left;
            badgeBox.Margin = new Thickness(0, 8, 0, 0);
            brandBox.Children.Add(badgeBox);
            Grid.SetRow(brandBox, 0);
            sidebarGrid.Children.Add(brandBox);

            // --- 系统状态仪表盘玻璃卡片 ---
            Border statusCard = new Border
            {
                CornerRadius = new CornerRadius(14),
                Background = AppleGlassTheme.CreateSubGlassBrush(),
                BorderBrush = AppleGlassTheme.CreateSpecularBorderBrush(44, 14),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(14, 12, 14, 12),
                Margin = new Thickness(0, 0, 0, 16)
            };
            StackPanel statStack = new StackPanel();
            statStack.Children.Add(new TextBlock
            {
                Text = I18n.T("Stat.DashboardTitle"),
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(AppleGlassTheme.TextSecondary),
                Margin = new Thickness(0, 0, 0, 10)
            });

            Grid statRows = new Grid();
            statRows.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            statRows.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            for (int i = 0; i < 5; i++) statRows.RowDefinitions.Add(new RowDefinition { Height = new GridLength(24) });

            lblStatInstall = AddStatusRow(statRows, I18n.T("Stat.RowInstall"), I18n.T("Stat.InstallMissing"), 0, AppleGlassTheme.TextPrimary);
            lblStatVer = AddStatusRow(statRows, I18n.T("Stat.RowVersion"), I18n.T("Stat.VersionUnknown"), 1, AppleGlassTheme.TextPrimary);
            lblStatAuth = AddStatusRow(statRows, I18n.T("Stat.RowAuth"), I18n.T("Stat.AuthUndetected"), 2, AppleGlassTheme.AccentPrimary);
            lblStatProc = AddStatusRow(statRows, I18n.T("Stat.RowProcess"), I18n.T("Stat.ProcessStopped"), 3, AppleGlassTheme.SystemOrangeText);
            lblStatPath = AddStatusRow(statRows, I18n.T("Stat.RowPath"), I18n.T("Stat.PathUndetected"), 4, AppleGlassTheme.TextSecondary);

            statStack.Children.Add(statRows);
            statusCard.Child = statStack;
            Grid.SetRow(statusCard, 1);
            sidebarGrid.Children.Add(statusCard);

            // --- 快捷进程控制标题 ---
            TextBlock ctrlTitle = new TextBlock
            {
                Text = I18n.T("Ctrl.Title"),
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(AppleGlassTheme.TextSecondary),
                Margin = new Thickness(0, 0, 0, 10)
            };
            Grid.SetRow(ctrlTitle, 2);
            sidebarGrid.Children.Add(ctrlTitle);

            // --- 5 个快捷控制按钮 ---
            StackPanel btnStack = new StackPanel();
            string[] opNames = {
                I18n.T("Ctrl.BtnRefresh"),
                I18n.T("Ctrl.BtnLocate"),
                I18n.T("Ctrl.BtnKill"),
                I18n.T("Ctrl.BtnStart"),
                I18n.T("Ctrl.BtnRestore")
            };
            for (int i = 0; i < opNames.Length; i++)
            {
                Button btn = CreateCustomButton(opNames[i], ColBtnDark, ColBtnDarkHover, double.NaN, 34, 10, AppleGlassTheme.NeutralBtnText, 12, false, ColBorderMuted, 1);
                btn.Margin = new Thickness(0, 0, 0, 6);
                int idx = i;
                btn.Click += (s, e) => HandleSidebarAction(idx);
                if (idx == 4) btnRestoreOrig = btn;
                btnStack.Children.Add(btn);
            }
            Grid.SetRow(btnStack, 3);
            sidebarGrid.Children.Add(btnStack);

            // --- 底部管理员特权玻璃徽章 ---
            Border adminCard = new Border
            {
                CornerRadius = new CornerRadius(11),
                Background = new SolidColorBrush(Color.FromArgb((byte)(AppleGlassTheme.IsDark ? 34 : 26), AppleGlassTheme.AccentPrimary.R, AppleGlassTheme.AccentPrimary.G, AppleGlassTheme.AccentPrimary.B)),
                BorderBrush = new SolidColorBrush(Color.FromArgb((byte)(AppleGlassTheme.IsDark ? 90 : 75), AppleGlassTheme.AccentPrimary.R, AppleGlassTheme.AccentPrimary.G, AppleGlassTheme.AccentPrimary.B)),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(10, 8, 10, 8)
            };
            adminCard.Child = new TextBlock
            {
                Text = I18n.T("Admin.Badge"),
                FontSize = 11,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(AppleGlassTheme.AccentPrimary),
                HorizontalAlignment = HorizontalAlignment.Center
            };
            Grid.SetRow(adminCard, 5);
            sidebarGrid.Children.Add(adminCard);

            return sidebarGrid;
        }

        private TextBlock AddStatusRow(Grid grid, string label, string defVal, int row, Color valColor)
        {
            TextBlock lbl = new TextBlock
            {
                Text = label,
                FontSize = 11,
                Foreground = new SolidColorBrush(AppleGlassTheme.TextSecondary),
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetRow(lbl, row);
            Grid.SetColumn(lbl, 0);
            grid.Children.Add(lbl);

            TextBlock val = new TextBlock
            {
                Text = defVal,
                FontSize = 11,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(valColor),
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Right
            };
            Grid.SetRow(val, row);
            Grid.SetColumn(val, 1);
            grid.Children.Add(val);
            return val;
        }

        #endregion

        #region 右侧主工作区构建

        private Grid BuildMainPanel()
        {
            Grid main = new Grid();
            main.Margin = new Thickness(10, 14, 16, 16);
            main.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Top Segmented Control
            main.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); // Content
            main.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Bottom Glass Status Pill

            // 1. 顶部 Apple 分段式玻璃选项卡栏 (macOS Segmented Control)
            Border tabviewContainer = new Border
            {
                CornerRadius = new CornerRadius(14),
                Background = AppleGlassTheme.CreateSubGlassBrush(),
                BorderBrush = AppleGlassTheme.CreateSpecularBorderBrush(52, 16),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(5),
                Margin = new Thickness(0, 0, 0, 14),
                Effect = AppleGlassTheme.CreateGlassShadow(14, 4, 0.25)
            };
            Grid tabGrid = new Grid();
            tabGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            tabGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            tabGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            tabBtn1 = CreateTabButton(I18n.T("Tab.Core"), true);
            tabBtn2 = CreateTabButton(I18n.T("Tab.Adv"), false);
            tabBtn3 = CreateTabButton(I18n.T("Tab.Log"), false);

            tabBtn1.Click += (s, e) => SwitchTab(0);
            tabBtn2.Click += (s, e) => SwitchTab(1);
            tabBtn3.Click += (s, e) => SwitchTab(2);

            Grid.SetColumn(tabBtn1, 0);
            Grid.SetColumn(tabBtn2, 1);
            Grid.SetColumn(tabBtn3, 2);

            tabGrid.Children.Add(tabBtn1);
            tabGrid.Children.Add(tabBtn2);
            tabGrid.Children.Add(tabBtn3);

            tabviewContainer.Child = tabGrid;
            Grid.SetRow(tabviewContainer, 0);
            main.Children.Add(tabviewContainer);

            // 2. 选项卡主体内容区
            Grid contentContainer = new Grid();
            Grid.SetRow(contentContainer, 1);

            viewCore = BuildViewCore();
            viewAdv = BuildViewAdv();
            viewLog = BuildViewLog();

            contentContainer.Children.Add(viewCore);
            contentContainer.Children.Add(viewAdv);
            contentContainer.Children.Add(viewLog);

            main.Children.Add(contentContainer);

            // 3. 底部悬浮玻璃状态条
            Border bottomBarCard = new Border
            {
                CornerRadius = new CornerRadius(12),
                Background = AppleGlassTheme.CreateSubGlassBrush(),
                BorderBrush = AppleGlassTheme.CreateSpecularBorderBrush(38, 12),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(14, 8, 14, 8),
                Margin = new Thickness(0, 12, 0, 0)
            };
            Grid bottomBar = new Grid();
            bottomBar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            bottomBar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            lblGlobalStatus = new TextBlock
            {
                Text = I18n.T("Bottom.Ready"),
                FontSize = 11.5,
                Foreground = new SolidColorBrush(AppleGlassTheme.TextSecondary),
                VerticalAlignment = VerticalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            Grid.SetColumn(lblGlobalStatus, 0);
            bottomBar.Children.Add(lblGlobalStatus);

            Border progressTrack = new Border
            {
                CornerRadius = new CornerRadius(4),
                ClipToBounds = true,
                Background = new SolidColorBrush(AppleGlassTheme.IsDark ? Color.FromArgb(40, 255, 255, 255) : Color.FromArgb(36, 35, 119, 82)),
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(12, 0, 0, 0)
            };
            progressBar = new ProgressBar
            {
                Width = 150,
                Height = 6,
                Value = 100,
                Foreground = new SolidColorBrush(AppleGlassTheme.AccentPrimary),
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                VerticalAlignment = VerticalAlignment.Center
            };
            progressTrack.Child = progressBar;
            Grid.SetColumn(progressTrack, 1);
            bottomBar.Children.Add(progressTrack);

            bottomBarCard.Child = bottomBar;
            Grid.SetRow(bottomBarCard, 2);
            main.Children.Add(bottomBarCard);

            SwitchTab(0);
            return main;
        }

        private void SwitchTab(int index)
        {
            _currentTabIndex = index;
            UpdateTabStyle(tabBtn1, index == 0);
            UpdateTabStyle(tabBtn2, index == 1);
            UpdateTabStyle(tabBtn3, index == 2);

            viewCore.Visibility = (index == 0) ? Visibility.Visible : Visibility.Collapsed;
            viewAdv.Visibility = (index == 1) ? Visibility.Visible : Visibility.Collapsed;
            viewLog.Visibility = (index == 2) ? Visibility.Visible : Visibility.Collapsed;

            if (index == 1)
            {
                RefreshSecurityPolicyStatus();
            }
        }

        private Button CreateTabButton(string text, bool isSelected)
        {
            Button btn = new Button
            {
                Content = text,
                Height = 36,
                Cursor = System.Windows.Input.Cursors.Hand,
                FontFamily = new FontFamily("Microsoft YaHei UI"),
                FontSize = 11,
                FontWeight = isSelected ? FontWeights.Bold : FontWeights.Normal,
                Margin = new Thickness(2, 0, 2, 0)
            };
            UpdateTabStyle(btn, isSelected);
            return btn;
        }

        private void UpdateTabStyle(Button btn, bool isSelected)
        {
            Brush bg = isSelected
                ? (Brush)new SolidColorBrush(AppleGlassTheme.IsDark
                    ? Color.FromArgb(52, 128, 196, 166)
                    : Color.FromArgb(245, 255, 255, 255))
                : Brushes.Transparent;
            Color fg = isSelected
                ? (AppleGlassTheme.IsDark ? AppleGlassTheme.TextPrimary : AppleGlassTheme.AccentPrimary)
                : AppleGlassTheme.TextSecondary;
            Brush hover = isSelected
                ? (Brush)new SolidColorBrush(AppleGlassTheme.IsDark
                    ? Color.FromArgb(68, 128, 196, 166)
                    : Color.FromArgb(255, 255, 255, 255))
                : (Brush)new SolidColorBrush(AppleGlassTheme.IsDark
                    ? Color.FromArgb(26, 128, 196, 166)
                    : Color.FromArgb(32, 35, 119, 82));

            btn.Foreground = new SolidColorBrush(fg);
            btn.FontWeight = isSelected ? FontWeights.SemiBold : FontWeights.Normal;
            btn.FontFamily = AppleGlassTheme.UiFont;
            btn.FontSize = 12;

            ControlTemplate template = new ControlTemplate(typeof(Button));
            FrameworkElementFactory border = new FrameworkElementFactory(typeof(Border));
            border.Name = "bd";
            border.SetValue(Border.CornerRadiusProperty, new CornerRadius(10));
            border.SetValue(Border.BackgroundProperty, bg);
            if (isSelected)
            {
                border.SetValue(Border.BorderBrushProperty, AppleGlassTheme.CreateTintedSpecularBorder(AppleGlassTheme.AccentPrimary, 125));
                border.SetValue(Border.BorderThicknessProperty, new Thickness(1));
                border.SetValue(Border.EffectProperty, AppleGlassTheme.CreateGlassShadow(10, 2, 0.24));
            }
            else
            {
                border.SetValue(Border.BorderBrushProperty, Brushes.Transparent);
                border.SetValue(Border.BorderThicknessProperty, new Thickness(1));
            }

            FrameworkElementFactory content = new FrameworkElementFactory(typeof(ContentPresenter));
            content.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            content.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            border.AppendChild(content);

            template.VisualTree = border;

            Trigger trigger = new Trigger { Property = Button.IsMouseOverProperty, Value = true };
            trigger.Setters.Add(new Setter(Border.BackgroundProperty, hover, "bd"));
            template.Triggers.Add(trigger);

            btn.Template = template;
        }

        // --- 选项卡 1：核心授权模式 (Apple Bento 液态玻璃布局) ---
        private ScrollViewer BuildViewCore()
        {
            ScrollViewer scroll = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Padding = new Thickness(0, 0, 4, 0)
            };

            StackPanel panel = new StackPanel();

            // 1. Hero 主推玻璃卡 — 模式一：极速深度解锁（左右分栏，层次鲜明）
            panel.Children.Add(CreateHeroModeCard(
                I18n.T("Mode1.Title"),
                I18n.T("Mode1.Badge"),
                I18n.T("Mode1.Desc"),
                I18n.T("Mode1.Btn"),
                ColAmber,
                ColAmberHover,
                () => ExecutePatch()
            ));

            // 2. Bento 双列玻璃卡 — 模式二（冻结试用）与 模式四（出厂重置）并排
            Grid bentoRow = new Grid { Margin = new Thickness(0, 0, 0, 11) };
            bentoRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            bentoRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(14) });
            bentoRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            Border cardMode2 = CreateBentoModeCard(
                I18n.T("Mode2.Title"),
                I18n.T("Mode2.Badge"),
                I18n.T("Mode2.Desc"),
                I18n.T("Mode2.Btn"),
                ColBlue,
                ColBlueHover,
                () => ExecuteTrialFreeze()
            );
            Grid.SetColumn(cardMode2, 0);
            bentoRow.Children.Add(cardMode2);

            Border cardMode4 = CreateBentoModeCard(
                I18n.T("Mode4.Title"),
                I18n.T("Mode4.Badge"),
                I18n.T("Mode4.Desc"),
                I18n.T("Mode4.Btn"),
                ColRose,
                ColRoseHover,
                () => ExecuteReset()
            );
            Grid.SetColumn(cardMode4, 2);
            bentoRow.Children.Add(cardMode4);
            panel.Children.Add(bentoRow);

            // 3. 模式三：个性化授权登记玻璃卡
            panel.Children.Add(CreateRegisterCard());

            scroll.Content = panel;
            return scroll;
        }

        private Border CreateHeroModeCard(string title, string badge, string desc, string btnText,
            Color accentColor, Color btnHoverColor, Action onClick)
        {
            Border card = AppleGlassTheme.CreateGlassCard(
                new Thickness(20, 14, 20, 14),
                new Thickness(0, 0, 0, 11),
                16,
                accentColor);

            Grid layout = new Grid();
            layout.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            layout.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(18) });
            layout.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            StackPanel left = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            StackPanel header = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 8) };
            header.Children.Add(new TextBlock
            {
                Text = title,
                FontFamily = AppleGlassTheme.DisplayFont,
                FontSize = 16,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(AppleGlassTheme.TextPrimary),
                VerticalAlignment = VerticalAlignment.Center
            });
            Border badgeBd = AppleGlassTheme.CreateGlassBadge(badge, accentColor);
            badgeBd.Margin = new Thickness(10, 0, 0, 0);
            header.Children.Add(badgeBd);
            left.Children.Add(header);

            left.Children.Add(new TextBlock
            {
                Text = desc,
                FontSize = 11.5,
                Foreground = new SolidColorBrush(AppleGlassTheme.TextSecondary),
                TextWrapping = TextWrapping.Wrap,
                LineHeight = 18.5
            });
            Grid.SetColumn(left, 0);
            layout.Children.Add(left);

            Button btn = CreateCustomButton(btnText, accentColor, btnHoverColor, 215, 42, 11, Colors.White, 12.5, true, Colors.Transparent, 0);
            btn.VerticalAlignment = VerticalAlignment.Center;
            btn.Click += (s, e) => onClick();
            Grid.SetColumn(btn, 2);
            layout.Children.Add(btn);

            card.Child = layout;
            return card;
        }

        private Border CreateBentoModeCard(string title, string badge, string desc, string btnText,
            Color accentColor, Color btnHoverColor, Action onClick)
        {
            Border card = AppleGlassTheme.CreateGlassCard(
                new Thickness(16, 14, 16, 14),
                new Thickness(0),
                16,
                accentColor);

            Grid g = new Grid();
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            g.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            StackPanel top = new StackPanel { Margin = new Thickness(0, 0, 0, 8) };
            top.Children.Add(new TextBlock
            {
                Text = title,
                FontFamily = AppleGlassTheme.DisplayFont,
                FontSize = 14.5,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(AppleGlassTheme.TextPrimary),
                Margin = new Thickness(0, 0, 0, 6)
            });
            Border badgeBd = AppleGlassTheme.CreateGlassBadge(badge, accentColor);
            badgeBd.HorizontalAlignment = HorizontalAlignment.Left;
            top.Children.Add(badgeBd);
            Grid.SetRow(top, 0);
            g.Children.Add(top);

            TextBlock descBlock = new TextBlock
            {
                Text = desc,
                FontSize = 11,
                Foreground = new SolidColorBrush(AppleGlassTheme.TextSecondary),
                TextWrapping = TextWrapping.Wrap,
                LineHeight = 17.5,
                Margin = new Thickness(0, 0, 0, 14)
            };
            Grid.SetRow(descBlock, 1);
            g.Children.Add(descBlock);

            Button btn = CreateCustomButton(btnText, accentColor, btnHoverColor, double.NaN, 38, 10, Colors.White, 12, true, Colors.Transparent, 0);
            btn.HorizontalAlignment = HorizontalAlignment.Stretch;
            btn.Click += (s, e) => onClick();
            Grid.SetRow(btn, 2);
            g.Children.Add(btn);

            card.Child = g;
            return card;
        }

        private Border CreateRegisterCard()
        {
            Border card = AppleGlassTheme.CreateGlassCard(
                new Thickness(20, 14, 20, 14),
                new Thickness(0, 0, 0, 6),
                16,
                ColGreen);

            StackPanel sp = new StackPanel { HorizontalAlignment = HorizontalAlignment.Stretch };

            // 1. Header（左对齐，Apple Settings 风格）
            StackPanel header = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Left,
                Margin = new Thickness(0, 0, 0, 6)
            };

            header.Children.Add(new TextBlock
            {
                Text = I18n.T("Mode3.Title"),
                FontFamily = AppleGlassTheme.DisplayFont,
                FontSize = 15,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(AppleGlassTheme.TextPrimary),
                VerticalAlignment = VerticalAlignment.Center
            });

            Border badgeBorder = AppleGlassTheme.CreateGlassBadge(I18n.T("Mode3.Badge"), ColGreen);
            badgeBorder.Margin = new Thickness(10, 0, 0, 0);
            header.Children.Add(badgeBorder);
            sp.Children.Add(header);

            // 2. 描述
            TextBlock descBlock = new TextBlock
            {
                Text = I18n.T("Mode3.Desc"),
                FontSize = 11,
                Foreground = new SolidColorBrush(AppleGlassTheme.TextSecondary),
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 12),
                LineHeight = 17.5
            };
            sp.Children.Add(descBlock);

            // 3. 内嵌毛玻璃输入表单容器
            Border inputCard = new Border
            {
                CornerRadius = new CornerRadius(12),
                Background = AppleGlassTheme.CreateSubGlassBrush(),
                BorderBrush = AppleGlassTheme.CreateSpecularBorderBrush(38, 12),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(14, 12, 14, 12),
                Margin = new Thickness(0, 0, 0, 14)
            };

            Grid formGrid = new Grid();
            formGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            formGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            formGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            formGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.25, GridUnitType.Star) });

            formGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(40) });
            formGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(40) });

            // Row 0: 姓名 + 邮箱
            TextBlock lblName = new TextBlock
            {
                Text = I18n.T("Mode3.LblName"),
                FontWeight = FontWeights.SemiBold,
                FontSize = 11.5,
                Foreground = new SolidColorBrush(AppleGlassTheme.TextSecondary),
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 8, 0)
            };
            Grid.SetRow(lblName, 0);
            Grid.SetColumn(lblName, 0);
            formGrid.Children.Add(lblName);

            string defaultName = GetDefaultUserName();
            string defaultEmail = GetDefaultUserEmail(defaultName);

            txtAuthName = CreateInputBox(defaultName, double.NaN);
            Grid.SetRow(txtAuthName, 0);
            Grid.SetColumn(txtAuthName, 1);
            formGrid.Children.Add(txtAuthName);

            TextBlock lblEmail = new TextBlock
            {
                Text = I18n.T("Mode3.LblEmail"),
                FontWeight = FontWeights.SemiBold,
                FontSize = 11.5,
                Foreground = new SolidColorBrush(AppleGlassTheme.TextSecondary),
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(16, 0, 8, 0)
            };
            Grid.SetRow(lblEmail, 0);
            Grid.SetColumn(lblEmail, 2);
            formGrid.Children.Add(lblEmail);

            txtAuthEmail = CreateInputBox(defaultEmail, double.NaN);
            Grid.SetRow(txtAuthEmail, 0);
            Grid.SetColumn(txtAuthEmail, 3);
            formGrid.Children.Add(txtAuthEmail);

            // 智能联动：当用户修改登记姓名时，邮箱若为默认规则则自动同步跟随
            txtAuthName.TextChanged += (s, e) =>
            {
                if (txtAuthName != null && txtAuthEmail != null)
                {
                    string curName = txtAuthName.Text.Trim();
                    if (!string.IsNullOrEmpty(curName))
                    {
                        if (string.IsNullOrEmpty(txtAuthEmail.Text) || txtAuthEmail.Text.EndsWith("@vipuser.com") || txtAuthEmail.Text.EndsWith("@tonec.com"))
                        {
                            txtAuthEmail.Text = GetDefaultUserEmail(curName);
                        }
                    }
                }
            };

            // Row 1: 证书号 + 随机生成按钮
            TextBlock lblSerial = new TextBlock
            {
                Text = I18n.T("Mode3.LblSerial"),
                FontWeight = FontWeights.SemiBold,
                FontSize = 11.5,
                Foreground = new SolidColorBrush(AppleGlassTheme.TextSecondary),
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 8, 0)
            };
            Grid.SetRow(lblSerial, 1);
            Grid.SetColumn(lblSerial, 0);
            formGrid.Children.Add(lblSerial);

            txtAuthSerial = CreateInputBox(GenerateSerial(), double.NaN);
            txtAuthSerial.FontFamily = AppleGlassTheme.MonoFont;
            Grid.SetRow(txtAuthSerial, 1);
            Grid.SetColumn(txtAuthSerial, 1);
            Grid.SetColumnSpan(txtAuthSerial, 2);
            formGrid.Children.Add(txtAuthSerial);

            Button btnRandom = CreateCustomButton(I18n.T("Mode3.BtnRandom"), ColBtnDark, ColBtnDarkHover, 108, 32, 8, AppleGlassTheme.TextPrimary, 11.5, false, ColBorder, 1);
            btnRandom.Margin = new Thickness(12, 0, 0, 0);
            btnRandom.HorizontalAlignment = HorizontalAlignment.Left;
            btnRandom.Click += (s, e) => txtAuthSerial.Text = GenerateSerial();
            Grid.SetRow(btnRandom, 1);
            Grid.SetColumn(btnRandom, 3);
            formGrid.Children.Add(btnRandom);

            inputCard.Child = formGrid;
            sp.Children.Add(inputCard);

            // 4. 提交按钮
            Button btnSubmit = CreateCustomButton(I18n.T("Mode3.BtnSubmit"), ColGreen, ColGreenHover, 280, 40, 11, Colors.White, 12.5, true, Colors.Transparent, 0);
            btnSubmit.HorizontalAlignment = HorizontalAlignment.Right;
            btnSubmit.Click += (s, e) => ExecuteRegister();
            sp.Children.Add(btnSubmit);

            card.Child = sp;
            return card;
        }

        private TextBox CreateInputBox(string defaultText, double width)
        {
            return AppleGlassTheme.CreateGlassInputBox(defaultText, width);
        }

        private static string GenerateSerial()
        {
            const string chars = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
            Random rnd = new Random();
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < 4; i++)
            {
                if (i > 0) sb.Append("-");
                for (int j = 0; j < 5; j++)
                {
                    sb.Append(chars[rnd.Next(chars.Length)]);
                }
            }
            return sb.ToString();
        }

                // --- 选项卡 2：高级安全与策略 (Modern Fluent 驾驶舱风格) ---
        private Border cardUpdateStatusBd;
        private Border cardHostsStatusBd;

        private ScrollViewer BuildViewAdv()
        {
            ScrollViewer scroll = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Padding = new Thickness(0, 0, 6, 0)
            };

            StackPanel sp = new StackPanel();

            // 1. 弹窗防御与联网更新策略玻璃卡片
            Border secCard = AppleGlassTheme.CreateGlassCard(
                new Thickness(22, 18, 22, 20),
                new Thickness(0, 0, 0, 14),
                16,
                ColBlue);

            StackPanel secInner = new StackPanel();

            // 卡片标题栏（左对齐，Apple Settings 风格）
            StackPanel secHeader = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Left,
                Margin = new Thickness(0, 0, 0, 6)
            };
            secHeader.Children.Add(new TextBlock
            {
                Text = I18n.T("Sec.Header"),
                FontFamily = AppleGlassTheme.DisplayFont,
                FontSize = 15,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(AppleGlassTheme.TextPrimary),
                VerticalAlignment = VerticalAlignment.Center
            });

            Border secBadge = AppleGlassTheme.CreateGlassBadge(I18n.T("Sec.Badge"), ColBlue);
            secBadge.Margin = new Thickness(10, 0, 0, 0);
            secHeader.Children.Add(secBadge);
            secInner.Children.Add(secHeader);

            // 描述
            secInner.Children.Add(new TextBlock
            {
                Text = I18n.T("Sec.Desc"),
                FontSize = 11.5,
                Foreground = new SolidColorBrush(AppleGlassTheme.TextSecondary),
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 16),
                LineHeight = 18
            });

            // 策略控制区：左右双玻璃面板
            Grid policyGrid = new Grid { Margin = new Thickness(0, 0, 0, 2) };
            policyGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            policyGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(14) }); // 间距
            policyGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            // [左面板：自动更新策略]
            cardUpdateStatusBd = new Border
            {
                CornerRadius = new CornerRadius(12),
                Background = AppleGlassTheme.CreateSubGlassBrush(),
                BorderBrush = AppleGlassTheme.CreateSpecularBorderBrush(40, 14),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(16, 14, 16, 14)
            };
            StackPanel p1Inner = new StackPanel();

            // 顶部状态条
            StackPanel p1Header = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 6) };
            p1Header.Children.Add(new TextBlock
            {
                Text = I18n.T("Sec.UpdateTitle"),
                FontSize = 13,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(AppleGlassTheme.TextPrimary)
            });
            p1Inner.Children.Add(p1Header);

            lblUpdateStatus = new TextBlock
            {
                Text = I18n.T("Sec.UpdateChecking"),
                FontSize = 11,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(AppleGlassTheme.TextSecondary),
                Margin = new Thickness(0, 0, 0, 8)
            };
            p1Inner.Children.Add(lblUpdateStatus);

            p1Inner.Children.Add(new TextBlock
            {
                Text = I18n.T("Sec.UpdateDesc"),
                FontSize = 10.5,
                Foreground = new SolidColorBrush(AppleGlassTheme.TextSecondary),
                TextWrapping = TextWrapping.Wrap,
                LineHeight = 15,
                Height = 32,
                Margin = new Thickness(0, 0, 0, 12)
            });

            // 按钮行
            Grid p1BtnGrid = new Grid();
            p1BtnGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            p1BtnGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            p1BtnGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            Button btnBlockUpdate = CreateCustomButton(I18n.T("Sec.BtnBlockUpdate"), ColAmber, ColAmberHover, double.NaN, 34, 9, Colors.White, 11, true, Colors.Transparent, 0);
            btnBlockUpdate.Click += (s, e) => ToggleUpdateCheck(true);
            Grid.SetColumn(btnBlockUpdate, 0);
            p1BtnGrid.Children.Add(btnBlockUpdate);

            Button btnAllowUpdate = CreateCustomButton(I18n.T("Sec.BtnAllowUpdate"), ColBtnDark, ColBtnDarkHover, double.NaN, 34, 9, AppleGlassTheme.NeutralBtnText, 11, false, ColBorderMuted, 1);
            btnAllowUpdate.Click += (s, e) => ToggleUpdateCheck(false);
            Grid.SetColumn(btnAllowUpdate, 2);
            p1BtnGrid.Children.Add(btnAllowUpdate);

            p1Inner.Children.Add(p1BtnGrid);
            cardUpdateStatusBd.Child = p1Inner;
            Grid.SetColumn(cardUpdateStatusBd, 0);
            policyGrid.Children.Add(cardUpdateStatusBd);

            // [右面板：Hosts 域名反封锁]
            cardHostsStatusBd = new Border
            {
                CornerRadius = new CornerRadius(12),
                Background = AppleGlassTheme.CreateSubGlassBrush(),
                BorderBrush = AppleGlassTheme.CreateSpecularBorderBrush(40, 14),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(16, 14, 16, 14)
            };
            StackPanel p2Inner = new StackPanel();

            StackPanel p2Header = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 6) };
            p2Header.Children.Add(new TextBlock
            {
                Text = I18n.T("Sec.HostsTitle"),
                FontSize = 13,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(AppleGlassTheme.TextPrimary)
            });
            p2Inner.Children.Add(p2Header);

            lblHostsStatus = new TextBlock
            {
                Text = I18n.T("Sec.UpdateChecking"),
                FontSize = 11,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(AppleGlassTheme.TextSecondary),
                Margin = new Thickness(0, 0, 0, 8)
            };
            p2Inner.Children.Add(lblHostsStatus);

            p2Inner.Children.Add(new TextBlock
            {
                Text = I18n.T("Sec.HostsDesc"),
                FontSize = 10.5,
                Foreground = new SolidColorBrush(AppleGlassTheme.TextSecondary),
                TextWrapping = TextWrapping.Wrap,
                LineHeight = 15,
                Height = 32,
                Margin = new Thickness(0, 0, 0, 12)
            });

            // 按钮行
            Grid p2BtnGrid = new Grid();
            p2BtnGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            p2BtnGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            p2BtnGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            Button btnBlockHosts = CreateCustomButton(I18n.T("Sec.BtnBlockHosts"), ColBlue, ColBlueHover, double.NaN, 34, 9, Colors.White, 11, true, Colors.Transparent, 0);
            btnBlockHosts.Click += (s, e) => ToggleHostsBlock(true);
            Grid.SetColumn(btnBlockHosts, 0);
            p2BtnGrid.Children.Add(btnBlockHosts);

            Button btnRestoreHosts = CreateCustomButton(I18n.T("Sec.BtnRestoreHosts"), ColBtnDark, ColBtnDarkHover, double.NaN, 34, 9, AppleGlassTheme.NeutralBtnText, 11, false, ColBorderMuted, 1);
            btnRestoreHosts.Click += (s, e) => ToggleHostsBlock(false);
            Grid.SetColumn(btnRestoreHosts, 2);
            p2BtnGrid.Children.Add(btnRestoreHosts);

            p2Inner.Children.Add(p2BtnGrid);
            cardHostsStatusBd.Child = p2Inner;
            Grid.SetColumn(cardHostsStatusBd, 2);
            policyGrid.Children.Add(cardHostsStatusBd);

            secInner.Children.Add(policyGrid);
            secCard.Child = secInner;
            sp.Children.Add(secCard);

            // 1.5 工具自更新与完整性校验玻璃卡
            Border updCard = AppleGlassTheme.CreateGlassCard(
                new Thickness(22, 16, 22, 18),
                new Thickness(0, 0, 0, 14),
                16);
            StackPanel updInner = new StackPanel();

            StackPanel updHeader = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 8) };
            updHeader.Children.Add(new TextBlock
            {
                Text = I18n.T("Upd.Title"),
                FontFamily = AppleGlassTheme.DisplayFont,
                FontSize = 14.5,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(AppleGlassTheme.TextPrimary),
                VerticalAlignment = VerticalAlignment.Center
            });
            Border updBadge = AppleGlassTheme.CreateGlassBadge(I18n.T("Upd.Badge"), ColBlue);
            updBadge.Margin = new Thickness(10, 0, 0, 0);
            updHeader.Children.Add(updBadge);
            updInner.Children.Add(updHeader);

            lblToolVer = new TextBlock
            {
                Text = string.Format(I18n.T("Upd.CurVer"), NativeBinaryPatcher.AppVersion),
                FontSize = 11,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(AppleGlassTheme.TextPrimary),
                Margin = new Thickness(0, 0, 0, 6)
            };
            updInner.Children.Add(lblToolVer);

            lblToolUpdStatus = new TextBlock
            {
                Text = I18n.T("Upd.Idle"),
                FontSize = 11,
                Foreground = new SolidColorBrush(AppleGlassTheme.TextSecondary),
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 10)
            };
            updInner.Children.Add(lblToolUpdStatus);

            Grid updBtnGrid = new Grid();
            updBtnGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            updBtnGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            updBtnGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            updBtnGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            updBtnGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            btnToolCheckUpdate = CreateCustomButton(I18n.T("Upd.BtnCheck"), ColBlue, ColBlueHover, double.NaN, 34, 9, Colors.White, 11, true, Colors.Transparent, 0);
            btnToolCheckUpdate.Click += (s, e) => CheckToolUpdateOnline();
            Grid.SetColumn(btnToolCheckUpdate, 0);
            updBtnGrid.Children.Add(btnToolCheckUpdate);

            btnToolApplyUpdate = CreateCustomButton(I18n.T("Upd.BtnApply"), ColGreen, ColGreenHover, double.NaN, 34, 9, Colors.White, 11, true, Colors.Transparent, 0);
            btnToolApplyUpdate.IsEnabled = false;
            btnToolApplyUpdate.Opacity = 0.45;
            btnToolApplyUpdate.Click += (s, e) => ApplyToolUpdateOnline();
            Grid.SetColumn(btnToolApplyUpdate, 2);
            updBtnGrid.Children.Add(btnToolApplyUpdate);

            btnToolVerifyHash = CreateCustomButton(I18n.T("Upd.BtnHash"), ColBtnDark, ColBtnDarkHover, double.NaN, 34, 9, AppleGlassTheme.NeutralBtnText, 11, false, ColBorderMuted, 1);
            btnToolVerifyHash.Click += (s, e) => VerifyTargetSha256();
            Grid.SetColumn(btnToolVerifyHash, 4);
            updBtnGrid.Children.Add(btnToolVerifyHash);

            updInner.Children.Add(updBtnGrid);
            updCard.Child = updInner;
            sp.Children.Add(updCard);

            // 2. 系统路径与注册表实用工具箱 (玻璃磁贴卡片)
            Border toolCard = AppleGlassTheme.CreateGlassCard(
                new Thickness(22, 16, 22, 18),
                new Thickness(0, 0, 0, 14),
                16);

            StackPanel inner = new StackPanel();

            StackPanel toolHeader = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Left,
                Margin = new Thickness(0, 0, 0, 14)
            };
            toolHeader.Children.Add(new TextBlock
            {
                Text = I18n.T("Tool.Header"),
                FontFamily = AppleGlassTheme.DisplayFont,
                FontSize = 14.5,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(AppleGlassTheme.TextPrimary),
                VerticalAlignment = VerticalAlignment.Center
            });
            Border toolBadge = AppleGlassTheme.CreateGlassBadge(I18n.T("Tool.Badge"), AppleGlassTheme.SystemIndigo);
            toolBadge.Margin = new Thickness(10, 0, 0, 0);
            toolHeader.Children.Add(toolBadge);
            inner.Children.Add(toolHeader);

            Grid toolsGrid = new Grid();
            toolsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            toolsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(12) });
            toolsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            toolsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(12) });
            toolsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            toolsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(12) });
            toolsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            string[] titles = {
                I18n.T("Tool.BackupTitle"),
                I18n.T("Tool.RegeditTitle"),
                I18n.T("Tool.DirTitle"),
                I18n.T("Tool.LocateTitle")
            };
            string[] subs = {
                I18n.T("Tool.BackupSub"),
                I18n.T("Tool.RegeditSub"),
                I18n.T("Tool.DirSub"),
                I18n.T("Tool.LocateSub")
            };

            for (int i = 0; i < 4; i++)
            {
                int idx = i;
                Button b = CreateTileButton(titles[i], subs[i]);
                b.Click += (s, e) => HandleAdvToolAction(idx);
                Grid.SetColumn(b, i * 2);
                toolsGrid.Children.Add(b);
            }

            inner.Children.Add(toolsGrid);
            toolCard.Child = inner;
            sp.Children.Add(toolCard);

            scroll.Content = sp;
            return scroll;
        }

        private static Button CreateTileButton(string title, string sub)
        {
            Button btn = new Button
            {
                Height = 64,
                Cursor = System.Windows.Input.Cursors.Hand,
                Background = Brushes.Transparent
            };

            ControlTemplate template = new ControlTemplate(typeof(Button));
            FrameworkElementFactory borderFactory = new FrameworkElementFactory(typeof(Border), "bd");
            borderFactory.SetValue(Border.CornerRadiusProperty, new CornerRadius(12));
            borderFactory.SetValue(Border.BackgroundProperty, AppleGlassTheme.CreateSubGlassBrush());
            borderFactory.SetValue(Border.BorderBrushProperty, AppleGlassTheme.CreateSpecularBorderBrush(42, 14));
            borderFactory.SetValue(Border.BorderThicknessProperty, new Thickness(1));
            borderFactory.SetValue(Border.PaddingProperty, new Thickness(10, 8, 10, 8));

            FrameworkElementFactory sp = new FrameworkElementFactory(typeof(StackPanel));
            sp.SetValue(StackPanel.VerticalAlignmentProperty, VerticalAlignment.Center);

            FrameworkElementFactory t1 = new FrameworkElementFactory(typeof(TextBlock));
            t1.SetValue(TextBlock.TextProperty, title);
            t1.SetValue(TextBlock.FontFamilyProperty, AppleGlassTheme.UiFont);
            t1.SetValue(TextBlock.FontSizeProperty, 12.0);
            t1.SetValue(TextBlock.FontWeightProperty, FontWeights.SemiBold);
            t1.SetValue(TextBlock.ForegroundProperty, new SolidColorBrush(AppleGlassTheme.TextPrimary));
            t1.SetValue(TextBlock.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            sp.AppendChild(t1);

            FrameworkElementFactory t2 = new FrameworkElementFactory(typeof(TextBlock));
            t2.SetValue(TextBlock.TextProperty, sub);
            t2.SetValue(TextBlock.FontFamilyProperty, AppleGlassTheme.UiFont);
            t2.SetValue(TextBlock.FontSizeProperty, 10.0);
            t2.SetValue(TextBlock.ForegroundProperty, new SolidColorBrush(AppleGlassTheme.TextSecondary));
            t2.SetValue(TextBlock.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            t2.SetValue(TextBlock.MarginProperty, new Thickness(0, 3, 0, 0));
            sp.AppendChild(t2);

            borderFactory.AppendChild(sp);
            template.VisualTree = borderFactory;

            Trigger trigger = new Trigger { Property = Button.IsMouseOverProperty, Value = true };
            trigger.Setters.Add(new Setter(Border.BackgroundProperty, new SolidColorBrush(AppleGlassTheme.NeutralBtnHover), "bd"));
            trigger.Setters.Add(new Setter(Border.BorderBrushProperty, AppleGlassTheme.CreateTintedSpecularBorder(AppleGlassTheme.AccentPrimary, 150), "bd"));
            template.Triggers.Add(trigger);

            btn.Template = template;
            return btn;
        }

        // --- 选项卡 3：macOS 终端风毛玻璃实时控制台 ---
        private Border BuildViewLog()
        {
            Border logCard = new Border
            {
                CornerRadius = new CornerRadius(16),
                Background = AppleGlassTheme.CreateConsoleGlassBrush(),
                BorderBrush = AppleGlassTheme.CreateSpecularBorderBrush(56, 18),
                BorderThickness = new Thickness(1),
                Effect = AppleGlassTheme.CreateGlassShadow(22, 6, 0.32)
            };

            Grid g = new Grid();
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            g.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            // 顶部 macOS 终端毛玻璃标题栏
            Border termHeader = new Border
            {
                CornerRadius = new CornerRadius(16, 16, 0, 0),
                Background = new SolidColorBrush(AppleGlassTheme.IsDark ? Color.FromArgb(20, 255, 255, 255) : Color.FromArgb(24, 35, 119, 82)),
                BorderBrush = new SolidColorBrush(AppleGlassTheme.SubtleBorder),
                BorderThickness = new Thickness(0, 0, 0, 1),
                Padding = new Thickness(14, 9, 14, 9)
            };
            Grid thGrid = new Grid();
            thGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            thGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            thGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            StackPanel dots = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            dots.Children.Add(new Border { Width = 10, Height = 10, CornerRadius = new CornerRadius(5), Background = new SolidColorBrush(Color.FromRgb(255, 95, 86)), Margin = new Thickness(0, 0, 6, 0) });
            dots.Children.Add(new Border { Width = 10, Height = 10, CornerRadius = new CornerRadius(5), Background = new SolidColorBrush(Color.FromRgb(255, 189, 46)), Margin = new Thickness(0, 0, 6, 0) });
            dots.Children.Add(new Border { Width = 10, Height = 10, CornerRadius = new CornerRadius(5), Background = new SolidColorBrush(Color.FromRgb(39, 201, 63)) });
            Grid.SetColumn(dots, 0);
            thGrid.Children.Add(dots);

            TextBlock termTitle = new TextBlock
            {
                Text = I18n.T("Tab.Log"),
                FontFamily = AppleGlassTheme.MonoFont,
                FontSize = 11,
                Foreground = new SolidColorBrush(AppleGlassTheme.TextSecondary),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(termTitle, 1);
            thGrid.Children.Add(termTitle);

            Button btnClearLog = CreateCustomButton(
                I18n.Current == AppLanguage.En ? "Clear" : "清空日志",
                ColBtnDark,
                ColBtnDarkHover,
                double.NaN, 22, 11, AppleGlassTheme.NeutralBtnText, 10, false,
                ColBorderMuted, 1);
            btnClearLog.Padding = new Thickness(10, 0, 10, 0);
            btnClearLog.Click += (s, e) => { if (txtConsole != null) txtConsole.Text = I18n.T("Log.Greeting"); };
            Grid.SetColumn(btnClearLog, 2);
            thGrid.Children.Add(btnClearLog);

            termHeader.Child = thGrid;
            Grid.SetRow(termHeader, 0);
            g.Children.Add(termHeader);

            txtConsole = new TextBox
            {
                Background = Brushes.Transparent,
                Foreground = new SolidColorBrush(AppleGlassTheme.ConsoleTextColor),
                BorderThickness = new Thickness(0),
                FontFamily = AppleGlassTheme.MonoFont,
                FontSize = 12,
                Padding = new Thickness(14, 12, 14, 12),
                IsReadOnly = true,
                TextWrapping = TextWrapping.Wrap,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Text = I18n.T("Log.Greeting")
            };
            Grid.SetRow(txtConsole, 1);
            g.Children.Add(txtConsole);

            logCard.Child = g;
            return logCard;
        }

        #endregion

        #region 自定义现代发光圆角按钮构建器

        public static Button CreateCustomButton(string text, Color normalColor, Color hoverColor, double width, double height, double cornerRadius, Color textColor, double fontSize, bool isBold, Color borderColor, double borderThickness)
        {
            Color? borderOpt = (borderThickness > 0 && borderColor.A > 0) ? (Color?)borderColor : null;
            return AppleGlassTheme.CreateGlassButton(
                text, normalColor, hoverColor, width, height, cornerRadius,
                textColor, fontSize, isBold, borderOpt, borderThickness > 0 ? borderThickness : 1);
        }

        #endregion

        #region 核心业务逻辑与安全策略实现

        private void Log(string msg)
        {
            if (!Dispatcher.CheckAccess())
            {
                Dispatcher.Invoke(new Action<string>(Log), msg);
                return;
            }
            if (I18n.Current == AppLanguage.En)
            {
                msg = I18n.TranslateLog(msg);
            }
            txtConsole.AppendText("\r\n[" + DateTime.Now.ToString("HH:mm:ss") + "] " + msg);
            txtConsole.ScrollToEnd();
            lblGlobalStatus.Text = "ℹ️ " + msg;
        }

        private static string _customIDMDir = null;

        public static string GetIDMDir()
        {
            // 0. 优先使用内存中的自定义指定目录
            if (!string.IsNullOrEmpty(_customIDMDir) && Directory.Exists(_customIDMDir))
            {
                if (File.Exists(Path.Combine(_customIDMDir, "IDMan.exe")))
                    return _customIDMDir;
            }

            // 1. 读取配置文件或保存的持久化设置
            try
            {
                string cfgPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "idm_path.cfg");
                if (File.Exists(cfgPath))
                {
                    string saved = File.ReadAllText(cfgPath, Encoding.UTF8).Trim();
                    if (!string.IsNullOrEmpty(saved))
                    {
                        if (File.Exists(saved) && Path.GetFileName(saved).Equals("IDMan.exe", StringComparison.OrdinalIgnoreCase))
                            saved = Path.GetDirectoryName(saved);
                        if (Directory.Exists(saved) && File.Exists(Path.Combine(saved, "IDMan.exe")))
                        {
                            _customIDMDir = saved;
                            return _customIDMDir;
                        }
                    }
                }
            }
            catch { }

            // 2. 从注册表 HKCU\Software\DownloadManager\ExePath 读取
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Software\DownloadManager"))
                {
                    if (k != null)
                    {
                        object p = k.GetValue("ExePath");
                        if (p != null)
                        {
                            string exePath = p.ToString().Trim();
                            if (File.Exists(exePath))
                            {
                                string dir = Path.GetDirectoryName(exePath);
                                if (Directory.Exists(dir)) return dir;
                            }
                        }
                    }
                }
            }
            catch { }

            // 3. 从卸载项注册表读取 (支持非系统盘安装的 IDM)
            string[] uninstallKeys = new string[]
            {
                @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\Internet Download Manager",
                @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall\Internet Download Manager"
            };
            foreach (string uKey in uninstallKeys)
            {
                try
                {
                    using (RegistryKey k = Registry.LocalMachine.OpenSubKey(uKey))
                    {
                        if (k != null)
                        {
                            object icon = k.GetValue("DisplayIcon");
                            if (icon != null)
                            {
                                string iconPath = icon.ToString().Trim().Trim('"');
                                if (File.Exists(iconPath))
                                {
                                    string dir = Path.GetDirectoryName(iconPath);
                                    if (Directory.Exists(dir)) return dir;
                                }
                            }
                            object uninst = k.GetValue("UninstallString");
                            if (uninst != null)
                            {
                                string uninstPath = uninst.ToString().Trim().Trim('"');
                                if (File.Exists(uninstPath))
                                {
                                    string dir = Path.GetDirectoryName(uninstPath);
                                    if (Directory.Exists(dir) && File.Exists(Path.Combine(dir, "IDMan.exe"))) return dir;
                                }
                            }
                        }
                    }
                }
                catch { }
            }

            // 4. 从后台正在运行的 IDMan 进程主模块读取 (若正在运行，直接精准抓取实际路径)
            try
            {
                Process[] procs = Process.GetProcessesByName("IDMan");
                if (procs.Length > 0 && procs[0].MainModule != null)
                {
                    string procExe = procs[0].MainModule.FileName;
                    if (File.Exists(procExe))
                    {
                        string dir = Path.GetDirectoryName(procExe);
                        if (Directory.Exists(dir)) return dir;
                    }
                }
            }
            catch { }

            // 5. 传统默认安装路径
            string p1 = @"C:\Program Files (x86)\Internet Download Manager";
            if (Directory.Exists(p1) && File.Exists(Path.Combine(p1, "IDMan.exe"))) return p1;
            string p2 = @"C:\Program Files\Internet Download Manager";
            if (Directory.Exists(p2) && File.Exists(Path.Combine(p2, "IDMan.exe"))) return p2;

            // 6. 遍历所有固定驱动器 (D:, E:, F:, G: 等) 常见路径探测
            try
            {
                foreach (DriveInfo drive in DriveInfo.GetDrives())
                {
                    if (drive.IsReady && drive.DriveType == DriveType.Fixed)
                    {
                        string[] candidates = new string[]
                        {
                            Path.Combine(drive.RootDirectory.FullName, "Program Files (x86)", "Internet Download Manager"),
                            Path.Combine(drive.RootDirectory.FullName, "Program Files", "Internet Download Manager"),
                            Path.Combine(drive.RootDirectory.FullName, "Internet Download Manager"),
                            Path.Combine(drive.RootDirectory.FullName, "IDM"),
                            Path.Combine(drive.RootDirectory.FullName, "Software", "Internet Download Manager"),
                            Path.Combine(drive.RootDirectory.FullName, "Software", "IDM"),
                            Path.Combine(drive.RootDirectory.FullName, "Apps", "Internet Download Manager"),
                            Path.Combine(drive.RootDirectory.FullName, "Apps", "IDM")
                        };
                        foreach (string cand in candidates)
                        {
                            if (Directory.Exists(cand) && File.Exists(Path.Combine(cand, "IDMan.exe")))
                                return cand;
                        }
                    }
                }
            }
            catch { }

            if (Directory.Exists(p1)) return p1;
            if (Directory.Exists(p2)) return p2;
            return p1;
        }

        public static bool SetCustomIDMPath(string selectedPath, out string errorMsg)
        {
            errorMsg = null;
            try
            {
                if (string.IsNullOrEmpty(selectedPath))
                {
                    errorMsg = I18n.T("Err.PathEmpty");
                    return false;
                }
                string targetDir = selectedPath.Trim().Trim('"');
                if (File.Exists(targetDir))
                {
                    if (Path.GetFileName(targetDir).Equals("IDMan.exe", StringComparison.OrdinalIgnoreCase))
                    {
                        targetDir = Path.GetDirectoryName(targetDir);
                    }
                    else
                    {
                        errorMsg = I18n.T("Err.NotIDMExe");
                        return false;
                    }
                }

                if (!Directory.Exists(targetDir))
                {
                    errorMsg = I18n.T("Err.DirNotExist", targetDir);
                    return false;
                }

                string idmExe = Path.Combine(targetDir, "IDMan.exe");
                if (!File.Exists(idmExe))
                {
                    errorMsg = I18n.T("Err.ExeNotFoundInDir", targetDir);
                    return false;
                }

                _customIDMDir = targetDir;

                // 持久化保存至本地配置文件
                try
                {
                    string cfgPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "idm_path.cfg");
                    File.WriteAllText(cfgPath, targetDir, Encoding.UTF8);
                }
                catch { }

                // 同步更新注册表 ExePath 键值
                try
                {
                    using (RegistryKey k = Registry.CurrentUser.CreateSubKey(@"Software\DownloadManager"))
                    {
                        if (k != null)
                        {
                            k.SetValue("ExePath", idmExe, RegistryValueKind.String);
                        }
                    }
                }
                catch { }

                return true;
            }
            catch (Exception ex)
            {
                errorMsg = ex.Message;
                return false;
            }
        }

        public void PromptSelectIDMPath()
        {
            OpenFileDialog dlg = new OpenFileDialog();
            dlg.Title = I18n.T("Dlg.Locate.DialogTitle");
            dlg.Filter = I18n.T("Dlg.Locate.Filter");
            dlg.FileName = "IDMan.exe";
            dlg.CheckFileExists = true;

            string curr = GetIDMDir();
            if (Directory.Exists(curr))
                dlg.InitialDirectory = curr;

            bool? result = dlg.ShowDialog(this);
            if (result == true && !string.IsNullOrEmpty(dlg.FileName))
            {
                string err;
                if (SetCustomIDMPath(dlg.FileName, out err))
                {
                    Log("✓ 已成功手动定位 IDM 路径: " + _customIDMDir);
                    RefreshAllStatus();
                    ModernDialog.ShowSuccess(this, I18n.T("Dlg.Locate.Success.Title"), I18n.T("Dlg.Locate.Success.Msg", _customIDMDir));
                }
                else
                {
                    Log("定位 IDM 路径失败: " + err);
                    ModernDialog.ShowError(this, I18n.T("Dlg.Locate.Failed.Title"), I18n.T("Dlg.Locate.Failed.Msg", err));
                }
            }
        }

        public static string GetDefaultUserName()
        {
            try
            {
                string u = Environment.UserName;
                if (!string.IsNullOrEmpty(u) &&
                    !string.Equals(u, "SYSTEM", StringComparison.OrdinalIgnoreCase) &&
                    !string.Equals(u, "LOCAL SERVICE", StringComparison.OrdinalIgnoreCase) &&
                    !string.Equals(u, "NETWORK SERVICE", StringComparison.OrdinalIgnoreCase))
                {
                    return u.Trim();
                }
            }
            catch { }
            return "user";
        }

        public static string GetDefaultUserEmail(string userName = null)
        {
            if (string.IsNullOrEmpty(userName)) userName = GetDefaultUserName();
            string clean = Regex.Replace(userName.ToLowerInvariant(), @"[^a-z0-9]", ".");
            clean = clean.Trim('.');
            if (string.IsNullOrEmpty(clean)) clean = "user";
            return clean + "@vipuser.com";
        }

        private void RefreshAllStatus()
        {
            string idmDir = GetIDMDir();
            string idmExe = Path.Combine(idmDir, "IDMan.exe");
            string idmBak = idmExe + ".BAK";

            // 1. 安装检测
            if (File.Exists(idmExe))
            {
                lblStatInstall.Text = I18n.T("Stat.InstallInstalled");
                lblStatInstall.Foreground = new SolidColorBrush(Color.FromRgb(63, 185, 80));
            }
            else
            {
                lblStatInstall.Text = I18n.T("Stat.InstallMissing");
                lblStatInstall.Foreground = new SolidColorBrush(Color.FromRgb(248, 81, 73));
            }

            // 2. 版本检测
            if (File.Exists(idmExe))
            {
                try
                {
                    FileVersionInfo fvi = FileVersionInfo.GetVersionInfo(idmExe);
                    lblStatVer.Text = "v" + fvi.FileVersion;
                }
                catch
                {
                    lblStatVer.Text = "v6.4x";
                }
            }
            else
            {
                lblStatVer.Text = I18n.T("Stat.VersionUnknown");
            }

            // 3. 授权检测
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Software\DownloadManager"))
                {
                    bool isFrozen = TrialFreezeEngine.IsTrialFrozen();
                    if (k != null)
                    {
                        object fname = k.GetValue("FName");
                        if (fname != null && !string.IsNullOrEmpty(fname.ToString().Trim()))
                        {
                            lblStatAuth.Text = I18n.T("Stat.AuthRegistered", fname.ToString().Trim());
                            lblStatAuth.Foreground = new SolidColorBrush(ColBlue);
                        }
                        else if (isFrozen)
                        {
                            lblStatAuth.Text = I18n.T("Stat.AuthFrozen");
                            lblStatAuth.Foreground = new SolidColorBrush(Color.FromRgb(56, 189, 248));
                        }
                        else
                        {
                            lblStatAuth.Text = I18n.T("Stat.AuthUnregistered");
                            lblStatAuth.Foreground = new SolidColorBrush(ColAmber);
                        }
                    }
                    else if (isFrozen)
                    {
                        lblStatAuth.Text = I18n.T("Stat.AuthFrozen");
                        lblStatAuth.Foreground = new SolidColorBrush(Color.FromRgb(56, 189, 248));
                    }
                    else
                    {
                        lblStatAuth.Text = I18n.T("Stat.AuthUnregistered");
                        lblStatAuth.Foreground = new SolidColorBrush(ColAmber);
                    }
                }
            }
            catch
            {
                lblStatAuth.Text = I18n.T("Stat.AuthUndetected");
            }

            // 4. 进程检测
            Process[] procs = Process.GetProcessesByName("IDMan");
            if (procs.Length > 0)
            {
                lblStatProc.Text = I18n.T("Stat.ProcessRunning", procs.Length);
                lblStatProc.Foreground = new SolidColorBrush(Color.FromRgb(63, 185, 80));
            }
            else
            {
                lblStatProc.Text = I18n.T("Stat.ProcessStopped");
                lblStatProc.Foreground = new SolidColorBrush(Color.FromRgb(139, 148, 158));
            }

            // 5. 路径来源简报展示
            if (lblStatPath != null)
            {
                if (!string.IsNullOrEmpty(_customIDMDir))
                {
                    lblStatPath.Text = I18n.T("Stat.PathCustom");
                    lblStatPath.Foreground = new SolidColorBrush(ColBlue);
                }
                else if (File.Exists(idmExe))
                {
                    lblStatPath.Text = I18n.T("Stat.PathAuto");
                    lblStatPath.Foreground = new SolidColorBrush(Color.FromRgb(63, 185, 80));
                }
                else
                {
                    lblStatPath.Text = I18n.T("Stat.PathNotFound");
                    lblStatPath.Foreground = new SolidColorBrush(ColAmber);
                }
            }

            // 6. 原版备份按钮状态
            if (btnRestoreOrig != null)
            {
                bool hasBak = File.Exists(idmBak);
                btnRestoreOrig.IsEnabled = hasBak;
                btnRestoreOrig.Opacity = hasBak ? 1.0 : 0.5;
            }

            RefreshSecurityPolicyStatus();
        }

        private void RefreshSecurityPolicyStatus()
        {
            if (lblUpdateStatus == null || lblHostsStatus == null) return;

            // 检查更新策略
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Software\DownloadManager"))
                {
                    object val = (k != null) ? k.GetValue("CheckUpdtVM") : null;
                    if (val != null && val.ToString() == "0")
                    {
                        lblUpdateStatus.Text = I18n.T("Sec.UpdateBlocked");
                        lblUpdateStatus.Foreground = new SolidColorBrush(Color.FromRgb(34, 197, 94)); // Emerald
                        if (cardUpdateStatusBd != null) cardUpdateStatusBd.BorderBrush = new SolidColorBrush(Color.FromArgb(90, 34, 197, 94));
                    }
                    else
                    {
                        lblUpdateStatus.Text = I18n.T("Sec.UpdateAllowed");
                        lblUpdateStatus.Foreground = new SolidColorBrush(ColAmber);
                        if (cardUpdateStatusBd != null) cardUpdateStatusBd.BorderBrush = new SolidColorBrush(ColBorderMuted);
                    }
                }
            }
            catch
            {
                lblUpdateStatus.Text = I18n.T("Sec.UpdateUnknown");
            }

            // 检查 Hosts 防护
            try
            {
                string hostsPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), @"drivers\etc\hosts");
                if (File.Exists(hostsPath))
                {
                    string content = File.ReadAllText(hostsPath);
                    if (content.Contains("tonec.com") && content.Contains("registeridm.com"))
                    {
                        lblHostsStatus.Text = I18n.T("Sec.HostsActive");
                        lblHostsStatus.Foreground = new SolidColorBrush(Color.FromRgb(34, 197, 94)); // Emerald
                        if (cardHostsStatusBd != null) cardHostsStatusBd.BorderBrush = new SolidColorBrush(Color.FromArgb(90, 56, 189, 248));
                    }
                    else
                    {
                        lblHostsStatus.Text = I18n.T("Sec.HostsInactive");
                        lblHostsStatus.Foreground = new SolidColorBrush(Color.FromRgb(139, 148, 158));
                        if (cardHostsStatusBd != null) cardHostsStatusBd.BorderBrush = new SolidColorBrush(ColBorderMuted);
                    }
                }
            }
            catch
            {
                lblHostsStatus.Text = I18n.T("Sec.HostsUnknown");
            }
        }

        private void ToggleUpdateCheck(bool block)
        {
            SwitchTab(2);
            try
            {
                using (RegistryKey k = Registry.CurrentUser.CreateSubKey(@"Software\DownloadManager"))
                {
                    if (k != null)
                    {
                        if (block)
                        {
                            k.SetValue("CheckUpdtVM", 0, RegistryValueKind.DWord);
                            k.SetValue("LstCheck", "0", RegistryValueKind.String);
                            Log("✓ 已启用自动更新屏蔽策略：CheckUpdtVM = 0 (已阻断启动自动检测与升级弹窗)");
                            UpdateBlocker.SetFirewallBlock(GetIDMDir(), true, Log);
                            ModernDialog.ShowSuccess(this, I18n.T("Dlg.Update.Blocked.Title"), I18n.T("Dlg.Update.Blocked.Msg"));
                        }
                        else
                        {
                            k.SetValue("CheckUpdtVM", 1, RegistryValueKind.DWord);
                            Log("✓ 已恢复 IDM 官方自动更新检查：CheckUpdtVM = 1");
                            UpdateBlocker.SetFirewallBlock(GetIDMDir(), false, Log);
                            ModernDialog.ShowInfo(this, I18n.T("Dlg.Update.Restored.Title"), I18n.T("Dlg.Update.Restored.Msg"));
                        }
                    }
                }
                RefreshSecurityPolicyStatus();
            }
            catch (Exception ex)
            {
                Log("更新策略设置失败: " + ex.Message);
            }
        }

        // ================= 工具自更新（软件内直接升级） =================
        private SelfUpdater.ReleaseInfo _updRelease = null;
        private bool _updBusy = false;

        private void SetUpdStatus(string text, Color color)
        {
            lblToolUpdStatus.Text = text;
            lblToolUpdStatus.Foreground = new SolidColorBrush(color);
        }

        private void CheckToolUpdateOnline()
        {
            if (_updBusy) return;
            _updBusy = true;
            btnToolCheckUpdate.IsEnabled = false;
            btnToolApplyUpdate.IsEnabled = false;
            btnToolApplyUpdate.Opacity = 0.45;
            SetUpdStatus(I18n.T("Upd.Checking"), Color.FromRgb(201, 209, 217));

            Thread th = new Thread(delegate ()
            {
                string err;
                SelfUpdater.ReleaseInfo info = SelfUpdater.Check(out err);
                if (err == null && (info == null || string.IsNullOrEmpty(info.ExeUrl)))
                    err = string.Format(I18n.T("Upd.NoAsset"), NativeBinaryPatcher.UpdateAssetName);

                Dispatcher.BeginInvoke(new Action(delegate ()
                {
                    _updBusy = false;
                    btnToolCheckUpdate.IsEnabled = true;
                    if (err != null)
                    {
                        SetUpdStatus(string.Format(I18n.T("Upd.Failed"), err), Color.FromRgb(244, 63, 94));
                        return;
                    }
                    _updRelease = info;
                    if (!info.Newer)
                    {
                        SetUpdStatus(string.Format(I18n.T("Upd.UpToDate"), info.Tag.TrimStart('v', 'V')),
                                     Color.FromRgb(16, 185, 129));
                        btnToolApplyUpdate.IsEnabled = false;
                        btnToolApplyUpdate.Opacity = 0.45;
                    }
                    else
                    {
                        SetUpdStatus(string.Format(I18n.T("Upd.Available"), info.Tag, NativeBinaryPatcher.AppVersion),
                                     Color.FromRgb(56, 189, 248));
                        btnToolApplyUpdate.IsEnabled = true;
                        btnToolApplyUpdate.Opacity = 1.0;
                    }
                }));
            });
            th.IsBackground = true;
            th.Start();
        }

        private void ApplyToolUpdateOnline()
        {
            if (_updBusy || _updRelease == null || string.IsNullOrEmpty(_updRelease.ExeUrl)) return;
            _updBusy = true;
            btnToolCheckUpdate.IsEnabled = false;
            btnToolApplyUpdate.IsEnabled = false;
            btnToolApplyUpdate.Opacity = 0.45;

            SelfUpdater.ReleaseInfo info = _updRelease;

            Thread th = new Thread(delegate ()
            {
                string err;
                bool ok = SelfUpdater.Apply(
                    info,
                    delegate (string msg) { Dispatcher.BeginInvoke(new Action(delegate () { Log(msg); })); },
                    delegate (string stg)
                    {
                        Dispatcher.BeginInvoke(new Action(delegate ()
                        {
                            if (stg == "downloading")
                                SetUpdStatus(string.Format(I18n.T("Upd.Downloading"), info.Tag), Color.FromRgb(201, 209, 217));
                            else if (stg == "verifying")
                                SetUpdStatus(I18n.T("Upd.Verifying"), Color.FromRgb(201, 209, 217));
                            else if (stg == "restart")
                            {
                                SetUpdStatus(I18n.T("Upd.HashOk"), Color.FromRgb(16, 185, 129));
                                Application.Current.Shutdown();
                            }
                        }));
                    },
                    out err);

                if (!ok)
                {
                    Dispatcher.BeginInvoke(new Action(delegate ()
                    {
                        _updBusy = false;
                        btnToolCheckUpdate.IsEnabled = true;
                        btnToolApplyUpdate.IsEnabled = true;
                        btnToolApplyUpdate.Opacity = 1.0;
                        SetUpdStatus(string.Format(I18n.T("Upd.DownloadFailed"), err), Color.FromRgb(244, 63, 94));
                    }));
                }
            });
            th.IsBackground = true;
            th.Start();
        }

        private void VerifyTargetSha256()
        {
            try
            {
                string target = Path.Combine(GetIDMDir(), "IDMan.exe");
                if (!File.Exists(target))
                {
                    SetUpdStatus(string.Format(I18n.T("Upd.Failed"), "IDMan.exe not found"), Color.FromRgb(244, 63, 94));
                    return;
                }
                string sha = NativeBinaryPatcher.Sha256Hex(File.ReadAllBytes(target));
                string ver = NativeBinaryPatcher.IdentifyStockVersion(sha);
                if (ver != null)
                    SetUpdStatus(string.Format(I18n.T("Upd.HashTargetOk"), sha, ver + " / stock"),
                                 Color.FromRgb(16, 185, 129));
                else
                {
                    ver = NativeBinaryPatcher.IdentifyPatchedVersion(sha);
                    if (ver != null)
                        SetUpdStatus(string.Format(I18n.T("Upd.HashTargetOk"), sha, ver + " / patched"),
                                     Color.FromRgb(16, 185, 129));
                    else
                        SetUpdStatus(string.Format(I18n.T("Upd.HashTargetUnknown"), sha),
                                     Color.FromRgb(245, 158, 11));
                }
                SwitchTab(2);
            }
            catch (Exception ex)
            {
                SetUpdStatus(string.Format(I18n.T("Upd.Failed"), ex.Message), Color.FromRgb(244, 63, 94));
            }
        }

        private void ToggleHostsBlock(bool block)
        {
            SwitchTab(2);
            string hostsPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), @"drivers\etc\hosts");
            try
            {
                if (!File.Exists(hostsPath))
                {
                    Log("错误: 未找到系统 hosts 文件: " + hostsPath);
                    return;
                }

                string content = File.ReadAllText(hostsPath, Encoding.UTF8);
                string blockTagStart = "# >>> IDM Toolkit Block >>>";
                string blockTagEnd = "# <<< IDM Toolkit Block <<<";

                // 统一先清除旧的 block 块
                int startIdx = content.IndexOf(blockTagStart);
                int endIdx = content.IndexOf(blockTagEnd);
                if (startIdx != -1 && endIdx != -1 && endIdx > startIdx)
                {
                    string before = content.Substring(0, startIdx).TrimEnd();
                    string after = content.Substring(endIdx + blockTagEnd.Length).TrimStart();
                    content = before + (string.IsNullOrEmpty(after) ? "" : "\r\n" + after);
                }

                if (block)
                {
                    StringBuilder sb = new StringBuilder();
                    sb.AppendLine(blockTagStart);
                    sb.AppendLine("127.0.0.1 tonec.com");
                    sb.AppendLine("127.0.0.1 www.tonec.com");
                    sb.AppendLine("127.0.0.1 registeridm.com");
                    sb.AppendLine("127.0.0.1 www.registeridm.com");
                    sb.AppendLine("127.0.0.1 secure.internetdownloadmanager.com");
                    sb.AppendLine("127.0.0.1 mirror.internetdownloadmanager.com");
                    sb.AppendLine("127.0.0.1 mirror2.internetdownloadmanager.com");
                    sb.AppendLine("127.0.0.1 mirror3.internetdownloadmanager.com");
                    sb.Append(blockTagEnd);

                    if (!content.EndsWith("\r\n") && !string.IsNullOrEmpty(content))
                    {
                        content += "\r\n";
                    }
                    content += sb.ToString() + "\r\n";

                    File.WriteAllText(hostsPath, content, Encoding.UTF8);
                    Log("✓ 已成功将 IDM 官方黑名单与验证服务器重定向至 127.0.0.1 (系统 hosts 防护已生效)");
                    ModernDialog.ShowSuccess(this, I18n.T("Dlg.Hosts.Blocked.Title"), I18n.T("Dlg.Hosts.Blocked.Msg"));
                }
                else
                {
                    File.WriteAllText(hostsPath, content.TrimEnd() + "\r\n", Encoding.UTF8);
                    Log("✓ 已成功从系统 hosts 中移除 IDM 验证服务器拦截规则");
                    ModernDialog.ShowInfo(this, I18n.T("Dlg.Hosts.Restored.Title"), I18n.T("Dlg.Hosts.Restored.Msg"));
                }

                RefreshSecurityPolicyStatus();
            }
            catch (Exception ex)
            {
                Log("配置 Hosts 失败: " + ex.Message + " (请确认以管理员特权运行)");
                ModernDialog.ShowError(this, I18n.T("Dlg.Hosts.Failed.Title"), I18n.T("Dlg.Hosts.Failed.Msg", ex.Message));
            }
        }

        private void HandleSidebarAction(int idx)
        {
            if (idx == 0) // 刷新
            {
                RefreshAllStatus();
                Log("运行状态仪表盘与系统信息已刷新完成。当前路径: " + GetIDMDir());
            }
            else if (idx == 1) // 手动定位 IDM 路径
            {
                PromptSelectIDMPath();
            }
            else if (idx == 2) // 终止进程
            {
                KillIDM();
            }
            else if (idx == 3) // 启动进程
            {
                string idmExe = Path.Combine(GetIDMDir(), "IDMan.exe");
                if (!File.Exists(idmExe))
                {
                    Log("未找到 IDMan.exe 主程序，请尝试点击【手动定位 IDM 路径】。");
                    ModernDialog.ShowWarning(this, I18n.T("Dlg.Locate.NotFound.Title"), I18n.T("Dlg.Locate.NotFound.Msg"));
                    return;
                }

                // 启动前体检：提前拦截「不是有效的 Win32 应用程序」这类致命故障，
                // 而不是让 WPF 抛出未捕获异常（旧版会弹出原始崩溃堆栈窗口）。
                string diag = NativeBinaryPatcher.DiagnoseExecutable(idmExe);
                if (diag != null)
                {
                    Log("✗ 启动前体检未通过：" + diag);
                    Log("  目标路径: " + idmExe);
                    bool doFix = ModernDialog.Confirm(this, I18n.T("Dlg.Corrupt.Title"), I18n.T("Dlg.Corrupt.Msg", diag));
                    if (doFix) RestoreOriginal();
                    return;
                }

                try
                {
                    Process.Start(idmExe);
                    Log("已启动 IDM 应用程序。");
                    Thread.Sleep(500);
                    RefreshAllStatus();
                }
                catch (Exception ex)
                {
                    Log("✗ 启动 IDM 失败: " + ex.Message);
                    ModernDialog.ShowError(this, I18n.T("Dlg.Start.Failed.Title"), I18n.T("Dlg.Start.Failed.Msg", ex.Message));
                }
            }
            else if (idx == 4) // 一键还原官方原版
            {
                RestoreOriginal();
            }
        }

        private void HandleAdvToolAction(int idx)
        {
            try
            {
                if (idx == 0) // 备份 .reg
                {
                    string exportFile = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), "IDM_Reg_Backup.reg");
                    Process p = Process.Start("reg.exe", "export \"HKCU\\Software\\DownloadManager\" \"" + exportFile + "\" /y");
                    if (p != null) p.WaitForExit();
                    Log("已成功导出 IDM 注册表配置至桌面: " + exportFile);
                    ModernDialog.ShowSuccess(this, I18n.T("Dlg.RegBackup.Title"), I18n.T("Dlg.RegBackup.Msg", exportFile));
                }
                else if (idx == 1) // 打开注册表
                {
                    Process.Start("regedit.exe");
                    Log("已启动 Windows 注册表编辑器。");
                }
                else if (idx == 2) // 打开安装目录
                {
                    string dir = GetIDMDir();
                    if (Directory.Exists(dir))
                    {
                        Process.Start("explorer.exe", dir);
                        Log("已在资源管理器中打开 IDM 安装目录: " + dir);
                    }
                    else
                    {
                        ModernDialog.ShowWarning(this, I18n.T("Dlg.Locate.DirNotFound.Title"), I18n.T("Dlg.Locate.DirNotFound.Msg"));
                    }
                }
                else if (idx == 3) // 手动定位路径
                {
                    PromptSelectIDMPath();
                }
            }
            catch (Exception ex)
            {
                Log("操作异常: " + ex.Message);
                ModernDialog.ShowError(this, I18n.T("Dlg.OpError.Title"), I18n.T("Dlg.OpError.Msg", ex.Message));
            }
        }

        public static void KillIDMDirect(Action<string> logFn)
        {
            if (logFn != null) logFn("正在检测并强行终止后台运行的 IDMan 进程...");
            int count = 0;
            foreach (Process p in Process.GetProcessesByName("IDMan"))
            {
                try { p.Kill(); count++; } catch { }
            }
            if (logFn != null) logFn("已成功终止 " + count + " 个正在运行的 IDM 进程。");
        }

        private void KillIDM()
        {
            KillIDMDirect(Log);
            RefreshAllStatus();
        }

        public static bool RestoreOriginalDirect(Action<string> logFn)
        {
            if (logFn != null) logFn("================= 开始执行：一键还原官方原版与初始配置 =================");
            bool ok = RestoreBinaryOnly(GetIDMDir(), logFn, true);
            RestoreRegistryState(logFn);
            return ok;
        }

        /// <summary>
        /// 仅还原主程序文件（可指定目录 + 是否终止 IDM 进程）。
        /// 与注册表操作**解耦**，便于测试隔离，避免回归测试误触真实系统状态。
        /// </summary>
        public static bool RestoreBinaryOnly(string idmDir, Action<string> logFn, bool killProcess)
        {
            string target = Path.Combine(idmDir, "IDMan.exe");
            string bak = target + ".BAK";

            if (killProcess)
            {
                KillIDMDirect(logFn);
                Thread.Sleep(300);
            }

            // 1. 还原二进制主程序（版本一致性守卫）
            if (File.Exists(bak))
            {
                string curVer = NativeBinaryPatcher.GetFileVersionSafe(target);
                string bakVer = NativeBinaryPatcher.GetFileVersionSafe(bak);

                if (!string.IsNullOrEmpty(curVer) && !string.IsNullOrEmpty(bakVer) && curVer != bakVer)
                {
                    if (logFn != null)
                    {
                        logFn("✗ 拒绝还原：备份版本与当前安装版本不一致！");
                        logFn("    当前 IDMan.exe   = v" + curVer);
                        logFn("    现有 IDMan.exe.BAK = v" + bakVer);
                        logFn("  ★ 直接还原会把旧版主程序覆盖到新版安装上，导致程序异常。");
                        logFn("  ★ 请重新安装当前版本的 IDM，或手动指定正确的官方原版备份。");
                    }
                    return false;
                }

                try
                {
                    File.Copy(bak, target, true);
                    if (logFn != null) logFn("✓ 官方原版主程序已成功无损还原！(IDMan.exe.BAK -> IDMan.exe, v" + bakVer + ")");
                }
                catch (Exception ex)
                {
                    if (logFn != null) logFn("还原主程序文件失败 (请确认以管理员身份运行): " + ex.Message);
                }
            }
            else
            {
                if (logFn != null) logFn("提示：未检测到官方原版备份文件 (IDMan.exe.BAK)，跳过文件覆盖。");
            }

            return true;
        }

        /// <summary>
        /// 清理注册表中的授权登记信息（FName/LName/Email/Serial）及所有策略/黑名单残留。
        /// 注意：此操作作用于 HKCU/HKLM，与安装目录无关，因此单独抽出。
        /// </summary>
        public static void RestoreRegistryState(Action<string> logFn)
        {
            // 2. 彻底清理注册表中的授权登记信息（FName/LName/Email/Serial）及所有策略/黑名单残留
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Software\DownloadManager", true))
                {
                    if (k != null)
                    {
                        string[] wipeList = new string[] {
                            "FName", "LName", "Email", "Serial",
                            "scansk", "tvfrdt", "radxcnt", "ptrk_scdt", "LastCheckQU",
                            "scTime", "NextCheck", "BList", "md5pks", "itb_r", "ncl_r",
                            "LstCheck", "CheckUpdtVM"
                        };
                        int wiped = 0;
                        foreach (string prop in wipeList)
                        {
                            try
                            {
                                if (k.GetValue(prop) != null)
                                {
                                    k.DeleteValue(prop, false);
                                    wiped++;
                                }
                            }
                            catch { }
                        }
                        if (logFn != null) logFn("✓ 已彻底抹除注册表授权登记项 (FName/Email/Serial等共 " + wiped + " 项)");
                    }
                }

                // 检查清理 HKLM 残留（若存在）
                string[] hklmPaths = new string[] {
                    @"SOFTWARE\Internet Download Manager",
                    @"SOFTWARE\WOW6432Node\Internet Download Manager"
                };
                foreach (string p in hklmPaths)
                {
                    try
                    {
                        using (RegistryKey hk = Registry.LocalMachine.OpenSubKey(p, true))
                        {
                            if (hk != null)
                            {
                                foreach (string prop in new string[] { "FName", "LName", "Email", "Serial" })
                                {
                                    try { hk.DeleteValue(prop, false); } catch { }
                                }
                            }
                        }
                    }
                    catch { }
                }

                // 3. 同步解除 ACL 锁定并清理试用记录
                try
                {
                    int unfreezeCount = TrialFreezeEngine.CleanAllTrialKeys(logFn);
                    if (unfreezeCount > 0 && logFn != null)
                        logFn("✓ 已同步解除 ACL 权限锁定并清理试用特征项 " + unfreezeCount + " 处");
                }
                catch { }

                if (logFn != null)
                {
                    logFn("✓ 注册表授权配置已彻底重置为【官方未注册原版】状态！");
                    logFn("✓ 一键还原官方操作完成。");
                }
            }
            catch (Exception ex)
            {
                if (logFn != null) logFn("清理注册表授权配置失败: " + ex.Message);
            }
        }

        private void RestoreOriginal()
        {
            SwitchTab(2);
            bool ok = RestoreOriginalDirect(Log);
            RefreshAllStatus();
            if (txtAuthName != null) txtAuthName.Text = GetDefaultUserName();
            if (txtAuthEmail != null) txtAuthEmail.Text = GetDefaultUserEmail();
            if (txtAuthSerial != null) txtAuthSerial.Text = GenerateSerial();

            if (ok)
            {
                ModernDialog.ShowSuccess(this, I18n.T("Dlg.Restore.Success.Title"), I18n.T("Dlg.Restore.Success.Msg"));
            }
            else
            {
                ModernDialog.ShowWarning(this, I18n.T("Dlg.Restore.Warning.Title"), I18n.T("Dlg.Restore.Warning.Msg"));
            }
        }


        public static bool ExecutePatchDirect(Action<string> logFn, out int appliedCount)
        {
            return ExecutePatchDirect(logFn, out appliedCount, null);
        }

        public static bool ExecutePatchDirect(Action<string> logFn, out int appliedCount, string customName)
        {
            appliedCount = 0;
            if (logFn != null) logFn("================= 开始执行模式一：极速深度解锁 =================");
            string target = Path.Combine(GetIDMDir(), "IDMan.exe");
            if (!File.Exists(target))
            {
                if (logFn != null) logFn("错误：未找到 IDMan.exe，请先确认 IDM 是否已安装。");
                return false;
            }

            KillIDMDirect(logFn);
            Thread.Sleep(300);

            bool success = NativeBinaryPatcher.ApplyPatch(target, true, logFn, out appliedCount);
            if (success)
            {
                // 同步配置合规终身授权登记身份并彻底清理假序列号/黑名单（关于界面点亮终身许可，100% 零弹窗）
                string regName = GetDefaultUserName();
                try
                {
                    using (RegistryKey k = Registry.CurrentUser.CreateSubKey(@"Software\DownloadManager"))
                    {
                        if (k != null)
                        {
                            // 确定授权姓名：优先使用传入名称，其次保留注册表已有名称，最后回退至当前系统登录用户名（如无则为 User）
                            regName = customName;
                            if (string.IsNullOrEmpty(regName))
                            {
                                object existingName = k.GetValue("FName");
                                if (existingName != null && !string.IsNullOrEmpty(existingName.ToString().Trim()))
                                    regName = existingName.ToString().Trim();
                                else
                                    regName = GetDefaultUserName();
                            }

                            k.SetValue("FName", regName, RegistryValueKind.String);
                            k.SetValue("LName", " ", RegistryValueKind.String);

                            object existingEmail = k.GetValue("Email");
                            string regEmail = (existingEmail != null && !string.IsNullOrEmpty(existingEmail.ToString().Trim()))
                                ? existingEmail.ToString().Trim()
                                : GetDefaultUserEmail(regName);
                            k.SetValue("Email", regEmail, RegistryValueKind.String);

                            // 坚决移除 Serial 键！IDM 只要无 Serial 且 FName 存在，即直接判定为终身合法授权。
                            // 一旦写入非法/明文 Serial，就会触发其内部非对称公钥算法校验而弹出假序列号弹窗！
                            try { k.DeleteValue("Serial", false); } catch { }

                            k.SetValue("CheckUpdtVM", 0, RegistryValueKind.DWord);
                            k.SetValue("LstCheck", "0", RegistryValueKind.String);

                            string[] cleanList = new string[] {
                                "scansk", "tvfrdt", "radxcnt", "ptrk_scdt",
                                "scTime", "NextCheck", "BList", "md5pks", "itb_r", "ncl_r"
                            };
                            foreach (string field in cleanList)
                            {
                                try { k.DeleteValue(field, false); } catch { }
                            }
                            // 写入有效的检查时间戳，防止遗留逻辑因字段缺失触发紧急检查
                            k.SetValue("LastCheckQU", (int)(DateTime.UtcNow.Subtract(new DateTime(1970, 1, 1))).TotalSeconds, RegistryValueKind.DWord);
                            if (logFn != null)
                            {
                                logFn("✓ 已同步点亮终身授权登记：授权姓名 [" + regName + "]，绑定邮箱 [" + regEmail + "]");
                                logFn("✓ 已同步清理注册表残留假序列号与黑名单字段，关闭自动更新");
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    if (logFn != null) logFn("写入注册表授权配置提示: " + ex.Message);
                }

                if (appliedCount > 0)
                {
                    if (logFn != null)
                    {
                        logFn("✓ 模式一执行完成：已彻底消除假冒序列号弹窗与防逆向看门狗拦截！");
                        logFn("  共完成 " + appliedCount + " 处核心校验逻辑升级（共 " + NativeBinaryPatcher.RulesCount + " 个补丁位点）");
                    }
                }
                else
                {
                    if (logFn != null)
                        logFn("✓ 模式一检测：IDMan.exe 已包含全部优化特征，补丁已生效，已确保终身授权身份就绪。");
                }
            }
            return success;
        }

        private void ExecutePatch()
        {
            SwitchTab(2);
            int appliedCount = 0;
            string preferredName = (txtAuthName != null && !string.IsNullOrEmpty(txtAuthName.Text.Trim())) ? txtAuthName.Text.Trim() : null;
            bool success = ExecutePatchDirect(Log, out appliedCount, preferredName);

            if (success)
            {
                RefreshAllStatus();
                string currentName = GetDefaultUserName();
                try
                {
                    using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Software\DownloadManager"))
                    {
                        if (k != null)
                        {
                            object fn = k.GetValue("FName");
                            if (fn != null && !string.IsNullOrEmpty(fn.ToString().Trim()))
                                currentName = fn.ToString().Trim();
                        }
                    }
                }
                catch { }

                if (appliedCount > 0)
                {
                    ModernDialog.ShowSuccess(this, I18n.T("Dlg.Patch.Success.Title"), I18n.T("Dlg.Patch.Success.Msg", appliedCount, NativeBinaryPatcher.RulesCount, currentName));
                }
                else
                {
                    ModernDialog.ShowInfo(this, I18n.T("Dlg.Patch.Active.Title"), I18n.T("Dlg.Patch.Active.Msg", NativeBinaryPatcher.RulesCount, currentName));
                }
            }
            else
            {
                Log("模式一执行遇到异常，详情请查看上方日志。");
                ModernDialog.ShowWarning(this, I18n.T("Dlg.Patch.Error.Title"), I18n.T("Dlg.Patch.Error.Msg", NativeBinaryPatcher.SupportedVersions));
            }
        }

        private void ExecuteTrialFreeze()
        {
            SwitchTab(2);
            int lockedCount = 0;
            bool ok = ExecuteTrialFreezeDirect(Log, out lockedCount);
            RefreshAllStatus();

            if (ok)
            {
                ModernDialog.ShowSuccess(this, I18n.T("Dlg.Trial.Success.Title"), I18n.T("Dlg.Trial.Success.Msg", lockedCount));
            }
            else
            {
                ModernDialog.ShowWarning(this, I18n.T("Dlg.Trial.Warning.Title"), I18n.T("Dlg.Trial.Warning.Msg"));
            }
        }

        public static bool ExecuteTrialFreezeDirect(Action<string> logFn, out int lockedCount)
        {
            lockedCount = 0;
            if (logFn != null) logFn("================= 开始执行模式二：一键永久冻结试用期 =================");

            string idmDir = GetIDMDir();
            string targetExe = Path.Combine(idmDir, "IDMan.exe");
            if (!File.Exists(targetExe))
            {
                if (logFn != null) logFn("错误：未找到 IDMan.exe，请先确认 IDM 是否已安装。");
                return false;
            }

            // 步骤 1: 终止后台进程
            if (logFn != null) logFn("步骤 1/4: 正在安全终止后台运行的 IDM 监控与下载进程...");
            KillIDMDirect(logFn);
            Thread.Sleep(300);

            // 步骤 2: 清理 DownloadManager 注册表中的追踪/黑名单/假序列号字段，并配置底层策略
            if (logFn != null) logFn("步骤 2/4: 正在清理历史授权追踪与黑名单遥测项，同步底层驱动策略...");
            try
            {
                using (RegistryKey k = Registry.CurrentUser.CreateSubKey(@"Software\DownloadManager"))
                {
                    if (k != null)
                    {
                        string[] cleanList = new string[] {
                            "FName", "LName", "Email", "Serial", "scansk", "tvfrdt",
                            "radxcnt", "LstCheck", "ptrk_scdt",
                            "scTime", "NextCheck", "BList", "md5pks", "itb_r", "ncl_r"
                        };
                        foreach (string field in cleanList)
                        {
                            try { k.DeleteValue(field, false); } catch { }
                        }
                        k.SetValue("LastCheckQU", (int)(DateTime.UtcNow.Subtract(new DateTime(1970, 1, 1))).TotalSeconds, RegistryValueKind.DWord);
                        k.SetValue("CheckUpdtVM", 0, RegistryValueKind.DWord);
                        k.SetValue("LstCheck", "0", RegistryValueKind.String);
                    }
                }

                // HKLM 驱动策略
                string hklmPath = Environment.Is64BitOperatingSystem
                    ? @"SOFTWARE\Wow6432Node\Internet Download Manager"
                    : @"SOFTWARE\Internet Download Manager";
                try
                {
                    using (RegistryKey hk = Registry.LocalMachine.CreateSubKey(hklmPath))
                    {
                        if (hk != null)
                        {
                            hk.SetValue("AdvIntDriverEnabled2", 1, RegistryValueKind.DWord);
                        }
                    }
                }
                catch { }
            }
            catch (Exception ex)
            {
                if (logFn != null) logFn("清理追踪项提示: " + ex.Message);
            }

            // 解除并清理现存旧的/过期的 CLSID 试用键
            int cleaned = TrialFreezeEngine.CleanAllTrialKeys(logFn);
            if (logFn != null) logFn("✓ 已清理旧试用与过期特征项共 " + cleaned + " 处");

            // 步骤 3: 触发 IDM 生成全新 30 天试用基线
            if (logFn != null) logFn("步骤 3/4: 触发 IDM 引擎初始化全新 30 天官方评估基线...");
            TrialFreezeEngine.TriggerTrialInitialization(idmDir, logFn);

            // 步骤 4: 扫描并锁定全新生成的 CLSID 试用时间策略键
            if (logFn != null) logFn("步骤 4/4: 正在通过 Windows ACL 权限机制锁定试用策略键...");
            lockedCount = TrialFreezeEngine.LockAllTrialKeys(logFn);

            if (lockedCount > 0)
            {
                if (logFn != null)
                {
                    logFn("★ 永久冻结试用期成功！共锁定 " + lockedCount + " 处核心 CLSID 试用时间策略键。");
                    logFn("✓ 运行状态：试用倒计时永久停留在剩余 30 天，无任何弹窗骚扰。");
                    logFn("✓ 升级兼容：未修改任何二进制文件，完全兼容 IDM 官方无缝在线静默更新！");
                }
                return true;
            }
            else
            {
                if (logFn != null)
                {
                    logFn("⚠ 提示：未检测到新生成的 CLSID 试用键，正在重试深度扫描...");
                }
                // 再次短暂启动 IDM 并扫描
                TrialFreezeEngine.TriggerTrialInitialization(idmDir, null);
                lockedCount = TrialFreezeEngine.LockAllTrialKeys(logFn);
                if (lockedCount > 0)
                {
                    if (logFn != null) logFn("★ 重试锁定成功！共锁定 " + lockedCount + " 处试用策略键。");
                    return true;
                }
                if (logFn != null) logFn("警告：未能锁定 CLSID 试用键，建议先手动打开一次 IDM 再执行冻结。");
                return false;
            }
        }

        public static bool ExecuteRegisterDirect(string name, string email, string serial, Action<string> logFn)
        {
            if (string.IsNullOrEmpty(name)) name = GetDefaultUserName();
            if (string.IsNullOrEmpty(email)) email = GetDefaultUserEmail(name);
            if (string.IsNullOrEmpty(serial)) serial = GenerateSerial();

            if (logFn != null)
            {
                logFn("================= 开始执行模式三：个性化授权登记 =================");
                logFn("登记姓名: " + name);
                logFn("绑定邮箱: " + email);
                logFn("授权证书: " + serial);
            }

            KillIDMDirect(logFn);
            Thread.Sleep(300);

            // 1. 自动联动执行模式一底层补丁，彻底杜绝假冒序列号弹窗
            string target = Path.Combine(GetIDMDir(), "IDMan.exe");
            if (File.Exists(target))
            {
                if (logFn != null) logFn("正在自动联动执行【模式一：底层深度解锁】以杜绝假冒序列号弹窗...");
                int patchCount = 0;
                bool patched = NativeBinaryPatcher.ApplyPatch(target, true, logFn, out patchCount);
                if (!patched && logFn != null)
                {
                    logFn("⚠ 底层补丁未生效（版本指纹不匹配或文件异常），已跳过二进制修改，未写入任何字节。");
                    logFn("  注册表授权登记仍将继续写入，但启动后仍可能弹出注册提示。");
                    logFn("  如需彻底免弹窗，请改用【模式二：永久冻结试用期】。");
                }
            }

            // 2. 写入自定义登记信息并锁死联网检查，同时清理试用/黑名单干扰字段
            try
            {
                using (RegistryKey k = Registry.CurrentUser.CreateSubKey(@"Software\DownloadManager"))
                {
                    if (k != null)
                    {
                        // 写入注册登记信息（关于界面将直接展示“此产品授权给：<姓名>”）
                        k.SetValue("FName", name, RegistryValueKind.String);
                        k.SetValue("LName", " ", RegistryValueKind.String);
                        k.SetValue("Email", email, RegistryValueKind.String);

                        // 注意：切勿写入明文假序列号！IDM 对 Serial 会调用内部算法校验，
                        // 写入非法 Serial 会立即触发“注册 Internet Download Manager”弹窗。
                        // 删除 Serial 键后，底层补丁直接生效，关于界面保持授权人显示且 100% 零弹窗！
                        try { k.DeleteValue("Serial", false); } catch { }

                        k.SetValue("CheckUpdtVM", 0, RegistryValueKind.DWord);
                        k.SetValue("LstCheck", "0", RegistryValueKind.String);

                        // 清理试用计数器、假序列号及联网验证残留字段
                        string[] cleanList = new string[] {
                            "scansk", "tvfrdt", "radxcnt", "ptrk_scdt", "LastCheckQU",
                            "scTime", "NextCheck", "BList", "md5pks", "itb_r", "ncl_r"
                        };
                        foreach (string field in cleanList)
                        {
                            try { k.DeleteValue(field, false); } catch { }
                        }
                        if (logFn != null) logFn("✓ 已清理 " + cleanList.Length + " 个试用/假序列号/黑名单残留字段");
                    }
                }
                if (logFn != null)
                {
                    logFn("✓ 成功将登记信息写入注册表 (HKCU\\Software\\DownloadManager)");
                    logFn("  授权姓名: " + name + "  绑定邮箱: " + email);
                    logFn("✓ 模式三执行完毕：底层免弹窗补丁与关于窗口已同步点亮！");
                }
                return true;
            }
            catch (Exception ex)
            {
                if (logFn != null) logFn("写入授权失败: " + ex.Message);
                return false;
            }
        }

        private void ExecuteRegister()
        {
            string name = (txtAuthName != null && !string.IsNullOrEmpty(txtAuthName.Text.Trim())) ? txtAuthName.Text.Trim() : GetDefaultUserName();
            string email = (txtAuthEmail != null && !string.IsNullOrEmpty(txtAuthEmail.Text.Trim())) ? txtAuthEmail.Text.Trim() : GetDefaultUserEmail(name);
            string serial = (txtAuthSerial != null && !string.IsNullOrEmpty(txtAuthSerial.Text.Trim())) ? txtAuthSerial.Text.Trim() : GenerateSerial();

            SwitchTab(2);
            bool ok = ExecuteRegisterDirect(name, email, serial, Log);
            if (ok)
            {
                RefreshAllStatus();
                ModernDialog.ShowSuccess(this, I18n.T("Dlg.Register.Success.Title"), I18n.T("Dlg.Register.Success.Msg", name, email, serial));
            }
            else
            {
                ModernDialog.ShowError(this, I18n.T("Dlg.Register.Error.Title"), I18n.T("Dlg.Register.Error.Msg"));
            }
        }

        private void ExecuteReset()
        {
            if (!ModernDialog.Confirm(this, I18n.T("Dlg.Reset.Confirm.Title"), I18n.T("Dlg.Reset.Confirm.Msg")))
                return;

            SwitchTab(2);
            Log("================= 开始执行模式四：全量清理出厂重置 =================");
            KillIDM();
            Thread.Sleep(300);

            // 0. 尝试同步恢复官方原版主程序
            try
            {
                string target = Path.Combine(GetIDMDir(), "IDMan.exe");
                string bak = target + ".BAK";
                if (File.Exists(bak))
                {
                    File.Copy(bak, target, true);
                    Log("✓ 官方原版主程序已同步无损恢复 (IDMan.exe.BAK -> IDMan.exe)");
                }
            }
            catch { }

            if (txtAuthName != null) txtAuthName.Text = GetDefaultUserName();
            if (txtAuthEmail != null) txtAuthEmail.Text = GetDefaultUserEmail();
            if (txtAuthSerial != null) txtAuthSerial.Text = GenerateSerial();

            try
            {
                int deletedProps = 0;
                // 1. 清理 HKCU\Software\DownloadManager 核心键值
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Software\DownloadManager", true))
                {
                    if (k != null)
                    {
                        string[] wipeList = {
                            "FName", "LName", "Email", "Serial", "scansk", "tvfrdt",
                            "radxcnt", "LstCheck", "ptrk_scdt", "LastCheckQU", "CheckUpdtVM",
                            "scTime", "NextCheck", "BList", "md5pks", "itb_r", "ncl_r"
                        };

                        foreach (string prop in wipeList)
                        {
                            try
                            {
                                if (k.GetValue(prop) != null)
                                {
                                    k.DeleteValue(prop, false);
                                    deletedProps++;
                                    Log("已抹除 DownloadManager 残留项: " + prop);
                                }
                            }
                            catch { }
                        }
                    }
                }

                // 2. 清理 CLSID 下包含时间戳/锁定的隐藏 GUID 项
                int deletedGuids = TrialFreezeEngine.CleanAllTrialKeys(Log);

                Log("✓ 第一阶段：已抹除 DownloadManager 配置关联项 " + deletedProps + " 处");
                Log("✓ 第二阶段：已解除锁定并清理 CLSID 试用策略项 " + deletedGuids + " 处");
                Log("✓ 模式四执行完毕：IDM 授权与黑名单数据已彻底消除，成功恢复出厂纯净状态！");

                RefreshAllStatus();
                ModernDialog.ShowSuccess(this, I18n.T("Dlg.Reset.Success.Title"), I18n.T("Dlg.Reset.Success.Msg", deletedProps, deletedGuids));
            }
            catch (Exception ex)
            {
                Log("重置失败: " + ex.Message);
                ModernDialog.ShowError(this, I18n.T("Dlg.Reset.Error.Title"), I18n.T("Dlg.Reset.Error.Msg", ex.Message));
            }
        }

        #endregion
    }
}
