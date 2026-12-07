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
    public enum ModernDialogType
    {
        Success,
        Information,
        Warning,
        Error,
        Question
    }

    public class ModernDialog : Window
    {
        public bool Confirmed { get; private set; }

        public static bool ShowSuccess(Window owner, string title, string message)
        {
            return Show(owner, title, message, ModernDialogType.Success);
        }

        public static bool ShowInfo(Window owner, string title, string message)
        {
            return Show(owner, title, message, ModernDialogType.Information);
        }

        public static bool ShowWarning(Window owner, string title, string message)
        {
            return Show(owner, title, message, ModernDialogType.Warning);
        }

        public static bool ShowError(Window owner, string title, string message)
        {
            return Show(owner, title, message, ModernDialogType.Error);
        }

        public static bool Confirm(Window owner, string title, string message)
        {
            return Show(owner, title, message, ModernDialogType.Question);
        }

        public static bool Show(Window owner, string title, string message, ModernDialogType type)
        {
            Window parent = owner;
            if (parent == null)
            {
                if (Application.Current != null && Application.Current.MainWindow != null && Application.Current.MainWindow.IsVisible)
                    parent = Application.Current.MainWindow;
            }

            ModernDialog dlg = new ModernDialog(title, message, type);
            if (parent != null && parent.IsVisible)
            {
                dlg.Owner = parent;
                dlg.WindowStartupLocation = WindowStartupLocation.CenterOwner;
            }
            else
            {
                dlg.WindowStartupLocation = WindowStartupLocation.CenterScreen;
            }
            dlg.ShowDialog();
            return dlg.Confirmed;
        }

        public ModernDialog(string titleText, string messageText, ModernDialogType type)
        {
            this.Title = titleText;
            this.WindowStyle = WindowStyle.None;
            this.AllowsTransparency = true;
            this.Background = Brushes.Transparent;
            this.Width = 470;
            this.SizeToContent = SizeToContent.Height;
            this.ShowInTaskbar = false;
            this.ResizeMode = ResizeMode.NoResize;

            Color accentColor;
            Color accentGlow;
            string iconGlyph;
            string badgeText;

            switch (type)
            {
                case ModernDialogType.Success:
                    accentColor = AppleGlassTheme.SystemGreenText;
                    accentGlow  = Color.FromArgb(44, accentColor.R, accentColor.G, accentColor.B);
                    iconGlyph   = "✓";
                    badgeText   = "SUCCESS";
                    break;
                case ModernDialogType.Warning:
                    accentColor = AppleGlassTheme.SystemOrangeText;
                    accentGlow  = Color.FromArgb(44, accentColor.R, accentColor.G, accentColor.B);
                    iconGlyph   = "⚠";
                    badgeText   = "ATTENTION";
                    break;
                case ModernDialogType.Error:
                    accentColor = AppleGlassTheme.SystemRedText;
                    accentGlow  = Color.FromArgb(44, accentColor.R, accentColor.G, accentColor.B);
                    iconGlyph   = "✕";
                    badgeText   = "ERROR";
                    break;
                case ModernDialogType.Question:
                    accentColor = AppleGlassTheme.SystemIndigo;
                    accentGlow  = Color.FromArgb(44, accentColor.R, accentColor.G, accentColor.B);
                    iconGlyph   = "?";
                    badgeText   = "CONFIRMATION";
                    break;
                case ModernDialogType.Information:
                default:
                    accentColor = AppleGlassTheme.SystemBlueText;
                    accentGlow  = Color.FromArgb(44, accentColor.R, accentColor.G, accentColor.B);
                    iconGlyph   = "ℹ";
                    badgeText   = "NOTICE";
                    break;
            }

            // 最外层容器：留出四周投射阴影的空间 (Margin 18)
            Grid root = new Grid { Margin = new Thickness(18) };

            LinearGradientBrush dlgBg = new LinearGradientBrush();
            dlgBg.StartPoint = new Point(0, 0);
            dlgBg.EndPoint = new Point(0.2, 1);
            if (AppleGlassTheme.IsDark)
            {
                dlgBg.GradientStops.Add(new GradientStop(Color.FromArgb(245, 29, 36, 33), 0.0));
                dlgBg.GradientStops.Add(new GradientStop(Color.FromArgb(245, 19, 25, 22), 1.0));
            }
            else
            {
                dlgBg.GradientStops.Add(new GradientStop(Color.FromArgb(248, 251, 254, 252), 0.0));
                dlgBg.GradientStops.Add(new GradientStop(Color.FromArgb(248, 240, 246, 243), 1.0));
            }
            dlgBg.Freeze();

            Border card = new Border
            {
                CornerRadius = new CornerRadius(18),
                Background = dlgBg,
                BorderBrush = AppleGlassTheme.CreateTintedSpecularBorder(accentColor, 110),
                BorderThickness = new Thickness(1),
                Effect = AppleGlassTheme.CreateGlassShadow(28, 10, 0.52)
            };

            // 内部网格布局
            Grid contentGrid = new Grid();
            contentGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // 标题栏
            contentGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); // 消息正文
            contentGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // 底部操作按钮

            // 1. 顶部毛玻璃 Header 栏（支持窗口拖拽）
            Border headerBar = new Border
            {
                Background = new SolidColorBrush(AppleGlassTheme.IsDark ? Color.FromArgb(20, 255, 255, 255) : Color.FromArgb(28, 35, 119, 82)),
                CornerRadius = new CornerRadius(18, 18, 0, 0),
                Padding = new Thickness(18, 14, 18, 14),
                BorderBrush = new SolidColorBrush(AppleGlassTheme.SubtleBorder),
                BorderThickness = new Thickness(0, 0, 0, 1)
            };
            headerBar.MouseLeftButtonDown += (s, e) => { try { this.DragMove(); } catch { } };

            Grid headerGrid = new Grid();
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            // 状态徽标图标圆圈
            Border iconCircle = new Border
            {
                Width = 28,
                Height = 28,
                CornerRadius = new CornerRadius(14),
                Background = new SolidColorBrush(accentGlow),
                BorderBrush = new SolidColorBrush(accentColor),
                BorderThickness = new Thickness(1),
                Margin = new Thickness(0, 0, 12, 0)
            };
            TextBlock iconText = new TextBlock
            {
                Text = iconGlyph,
                FontSize = 14,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(accentColor),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            iconCircle.Child = iconText;
            Grid.SetColumn(iconCircle, 0);
            headerGrid.Children.Add(iconCircle);

            // 标题
            TextBlock titleBlock = new TextBlock
            {
                Text = titleText,
                FontFamily = AppleGlassTheme.DisplayFont,
                FontSize = 14,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(AppleGlassTheme.TextPrimary),
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(titleBlock, 1);
            headerGrid.Children.Add(titleBlock);

            // 右上角类型胶囊徽章
            Border typeBadge = AppleGlassTheme.CreateGlassBadge(badgeText, accentColor);
            Grid.SetColumn(typeBadge, 2);
            headerGrid.Children.Add(typeBadge);

            headerBar.Child = headerGrid;
            Grid.SetRow(headerBar, 0);
            contentGrid.Children.Add(headerBar);

            // 2. 中部内容区域
            StackPanel bodyPanel = new StackPanel { Margin = new Thickness(22, 18, 22, 18) };

            // 智能分析文本：如果是包含列表项（如 •），自动分块排版
            string[] lines = messageText.Split(new string[] { "\r\n", "\n" }, StringSplitOptions.None);
            bool inBulletList = false;
            StackPanel bulletBox = null;

            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (string.IsNullOrEmpty(line))
                {
                    if (inBulletList) { inBulletList = false; }
                    bodyPanel.Children.Add(new FrameworkElement { Height = 6 });
                    continue;
                }

                if (line.StartsWith("•") || line.StartsWith("-") || line.StartsWith("*"))
                {
                    if (!inBulletList)
                    {
                        inBulletList = true;
                        Border bulletBorder = new Border
                        {
                            CornerRadius = new CornerRadius(11),
                            Background = AppleGlassTheme.CreateSubGlassBrush(),
                            BorderBrush = AppleGlassTheme.CreateSpecularBorderBrush(36, 12),
                            BorderThickness = new Thickness(1),
                            Padding = new Thickness(12, 9, 12, 9),
                            Margin = new Thickness(0, 4, 0, 8)
                        };
                        bulletBox = new StackPanel();
                        bulletBorder.Child = bulletBox;
                        bodyPanel.Children.Add(bulletBorder);
                    }

                    Grid itemGrid = new Grid { Margin = new Thickness(0, 2, 0, 2) };
                    itemGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                    itemGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

                    TextBlock dot = new TextBlock
                    {
                        Text = "•",
                        FontSize = 12,
                        FontWeight = FontWeights.Bold,
                        Foreground = new SolidColorBrush(accentColor),
                        Margin = new Thickness(0, 0, 8, 0)
                    };
                    Grid.SetColumn(dot, 0);
                    itemGrid.Children.Add(dot);

                    TextBlock itemText = new TextBlock
                    {
                        Text = line.Substring(1).Trim(),
                        FontSize = 11.5,
                        Foreground = new SolidColorBrush(AppleGlassTheme.TextSecondary),
                        TextWrapping = TextWrapping.Wrap,
                        LineHeight = 17
                    };
                    Grid.SetColumn(itemText, 1);
                    itemGrid.Children.Add(itemText);

                    bulletBox.Children.Add(itemGrid);
                }
                else
                {
                    inBulletList = false;
                    TextBlock p = new TextBlock
                    {
                        Text = line,
                        FontSize = 12,
                        Foreground = new SolidColorBrush(AppleGlassTheme.TextPrimary),
                        TextWrapping = TextWrapping.Wrap,
                        LineHeight = 18,
                        Margin = new Thickness(0, 0, 0, 4)
                    };
                    bodyPanel.Children.Add(p);
                }
            }

            Grid.SetRow(bodyPanel, 1);
            contentGrid.Children.Add(bodyPanel);

            // 3. 底部操作按钮区域
            Border footerBar = new Border
            {
                Background = Brushes.Transparent,
                CornerRadius = new CornerRadius(0, 0, 18, 18),
                Padding = new Thickness(20, 10, 20, 16)
            };

            StackPanel btnRow = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right
            };

            if (type == ModernDialogType.Question)
            {
                Button btnCancel = CreateModernButton(I18n.T("Dlg.BtnCancel"), AppleGlassTheme.NeutralBtnBg, AppleGlassTheme.NeutralBtnHover, 86, 32, 8, AppleGlassTheme.NeutralBtnText, 11.5, false, AppleGlassTheme.SubtleBorder, 1);
                btnCancel.Margin = new Thickness(0, 0, 10, 0);
                btnCancel.Click += (s, e) => { this.Confirmed = false; this.Close(); };
                btnRow.Children.Add(btnCancel);

                Button btnConfirm = CreateModernButton(I18n.T("Dlg.BtnConfirm"), accentColor, Color.FromArgb(220, accentColor.R, accentColor.G, accentColor.B), 96, 32, 6, Colors.White, 11.5, true, Colors.Transparent, 0);
                btnConfirm.Click += (s, e) => { this.Confirmed = true; this.Close(); };
                btnRow.Children.Add(btnConfirm);
            }
            else
            {
                string btnText = (type == ModernDialogType.Success) ? I18n.T("Dlg.BtnOk") : I18n.T("Dlg.BtnGotIt");
                Button btnOk = CreateModernButton(btnText, accentColor, Color.FromArgb(220, accentColor.R, accentColor.G, accentColor.B), 108, 34, 6, Colors.White, 12, true, Colors.Transparent, 0);
                btnOk.Click += (s, e) => { this.Confirmed = true; this.Close(); };
                btnRow.Children.Add(btnOk);
            }

            footerBar.Child = btnRow;
            Grid.SetRow(footerBar, 2);
            contentGrid.Children.Add(footerBar);

            card.Child = contentGrid;
            root.Children.Add(card);
            this.Content = root;

            // 键盘与淡入交互
            this.KeyDown += (s, e) =>
            {
                if (e.Key == System.Windows.Input.Key.Escape)
                {
                    this.Confirmed = false;
                    this.Close();
                }
                else if (e.Key == System.Windows.Input.Key.Enter)
                {
                    this.Confirmed = true;
                    this.Close();
                }
            };

            this.Loaded += (s, e) =>
            {
                DoubleAnimation fadeIn = new DoubleAnimation(0.0, 1.0, TimeSpan.FromMilliseconds(160));
                this.BeginAnimation(UIElement.OpacityProperty, fadeIn);
            };
        }

        private static Button CreateModernButton(string text, Color bgColor, Color hoverColor, double width, double height, double cornerRadius, Color textColor, double fontSize, bool bold, Color borderColor, double borderThickness)
        {
            Button btn = new Button
            {
                Content = text,
                Width = width,
                Height = height,
                FontSize = fontSize,
                FontWeight = bold ? FontWeights.Bold : FontWeights.Normal,
                Foreground = new SolidColorBrush(textColor),
                Cursor = System.Windows.Input.Cursors.Hand
            };

            ControlTemplate template = new ControlTemplate(typeof(Button));
            FrameworkElementFactory borderFactory = new FrameworkElementFactory(typeof(Border), "bd");
            borderFactory.SetValue(Border.BackgroundProperty, new SolidColorBrush(bgColor));
            borderFactory.SetValue(Border.CornerRadiusProperty, new CornerRadius(cornerRadius));

            if (borderThickness > 0)
            {
                borderFactory.SetValue(Border.BorderBrushProperty, new SolidColorBrush(borderColor));
                borderFactory.SetValue(Border.BorderThicknessProperty, new Thickness(borderThickness));
            }

            FrameworkElementFactory contentFactory = new FrameworkElementFactory(typeof(ContentPresenter));
            contentFactory.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            contentFactory.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            borderFactory.AppendChild(contentFactory);

            template.VisualTree = borderFactory;

            Trigger trigger = new Trigger { Property = Button.IsMouseOverProperty, Value = true };
            trigger.Setters.Add(new Setter(Border.BackgroundProperty, new SolidColorBrush(hoverColor), "bd"));
            template.Triggers.Add(trigger);

            btn.Template = template;
            return btn;
        }
    }

}
