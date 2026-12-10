using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace IMenu.Inventory.App
{
    /// <summary>Palette, fonts and small builders so every screen looks the same.</summary>
    public static class Ui
    {
        public static readonly Color Bg = Color.FromRgb(0x0B, 0x0E, 0x13);
        public static readonly Color Bg2 = Color.FromRgb(0x10, 0x15, 0x1C);
        public static readonly Color Panel = Color.FromRgb(0x14, 0x1A, 0x22);
        public static readonly Color Panel2 = Color.FromRgb(0x18, 0x20, 0x28);
        public static readonly Color Line = Color.FromRgb(0x23, 0x2C, 0x37);
        public static readonly Color Txt = Color.FromRgb(0xE8, 0xEE, 0xF6);
        public static readonly Color TxtDim = Color.FromRgb(0x9A, 0xA8, 0xB8);
        public static readonly Color TxtMute = Color.FromRgb(0x6B, 0x78, 0x89);
        public static readonly Color Acc = Color.FromRgb(0x2F, 0xBF, 0x9B);
        public static readonly Color Acc2 = Color.FromRgb(0x1D, 0x8F, 0x74);
        public static readonly Color Warn = Color.FromRgb(0xE2, 0xA3, 0x3C);
        public static readonly Color Bad = Color.FromRgb(0xE2, 0x60, 0x4F);
        public static readonly Color Info = Color.FromRgb(0x5B, 0x9B, 0xD5);

        public static readonly FontFamily Font = new FontFamily("Segoe UI, Tahoma, Arial");
        public static readonly FontFamily NumFont = new FontFamily("Consolas, Segoe UI");

        public static Brush B(Color c) => new SolidColorBrush(c);
        public static readonly Brush BrBg = B(Bg);
        public static readonly Brush BrBg2 = B(Bg2);
        public static readonly Brush BrPanel = B(Panel);
        public static readonly Brush BrPanel2 = B(Panel2);
        public static readonly Brush BrLine = B(Line);
        public static readonly Brush BrTxt = B(Txt);
        public static readonly Brush BrDim = B(TxtDim);
        public static readonly Brush BrMute = B(TxtMute);
        public static readonly Brush BrAcc = B(Acc);
        public static readonly Brush BrAcc2 = B(Acc2);
        public static readonly Brush BrWarn = B(Warn);
        public static readonly Brush BrBad = B(Bad);
        public static readonly Brush BrInfo = B(Info);
        public static readonly Brush BrAccSoft = B(Color.FromArgb(0x26, 0x2F, 0xBF, 0x9B));
        public static readonly Brush BrBadSoft = B(Color.FromArgb(0x26, 0xE2, 0x60, 0x4F));
        public static readonly Brush BrDimLayer = B(Color.FromArgb(0xB4, 0x05, 0x07, 0x0A));

        public static void Init()
        {
            // Arabic-friendly fallbacks; Segoe UI ships with Windows and covers Arabic on 7 and up.
            Application.Current.Resources["UiFont"] = Font;
        }

        public static TextBlock T(string text, double size = 13, Brush brush = null, bool bold = false)
        {
            return new TextBlock
            {
                Text = text ?? "",
                FontFamily = Font,
                FontSize = size,
                Foreground = brush ?? BrTxt,
                FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal,
                TextWrapping = TextWrapping.Wrap,
                VerticalAlignment = VerticalAlignment.Center
            };
        }

        public static TextBlock Num(string text, double size = 13, Brush brush = null, bool bold = false)
        {
            var t = T(text, size, brush, bold);
            t.FontFamily = NumFont;
            t.FlowDirection = FlowDirection.LeftToRight;
            t.TextAlignment = TextAlignment.Right;
            return t;
        }

        public static Border Card(UIElement child, Thickness? pad = null)
        {
            return new Border
            {
                Background = BrPanel,
                BorderBrush = BrLine,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(14),
                Padding = pad ?? new Thickness(16),
                Child = child
            };
        }

        /// <summary>38px rounded icon tile used in dialog headers.</summary>
        public static Border IconTile(string kind, bool danger = false)
        {
            return new Border
            {
                Width = 38,
                Height = 38,
                CornerRadius = new CornerRadius(11),
                Background = danger ? BrBadSoft : BrAccSoft,
                BorderBrush = danger ? B(Color.FromArgb(0x40, 0xE2, 0x60, 0x4F)) : B(Color.FromArgb(0x40, 0x2F, 0xBF, 0x9B)),
                BorderThickness = new Thickness(1),
                Child = Icons.Icon(kind, 18, danger ? BrBad : BrAcc, 1.9)
            };
        }

        public static Button Btn(string text, bool primary = false, RoutedEventHandler onClick = null, bool small = false)
        {
            var b = new Button
            {
                Content = text,
                FontFamily = Font,
                FontSize = small ? 12 : 13,
                Padding = new Thickness(small ? 10 : 14, small ? 5 : 8, small ? 10 : 14, small ? 5 : 8),
                Background = primary ? BrAcc : BrPanel2,
                Foreground = primary ? B(Color.FromRgb(4, 18, 15)) : BrTxt,
                BorderBrush = primary ? BrAcc : BrLine,
                BorderThickness = new Thickness(1),
                Cursor = System.Windows.Input.Cursors.Hand,
                FontWeight = primary ? FontWeights.Bold : FontWeights.Normal,
                Template = RoundButtonTemplate()
            };
            if (onClick != null) b.Click += onClick;
            return b;
        }

        private static ControlTemplate RoundButtonTemplate()
        {
            var border = new FrameworkElementFactory(typeof(Border));
            border.SetValue(Border.CornerRadiusProperty, new CornerRadius(10));
            border.SetBinding(Border.BackgroundProperty, new System.Windows.Data.Binding("Background") { RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.TemplatedParent) });
            border.SetBinding(Border.BorderBrushProperty, new System.Windows.Data.Binding("BorderBrush") { RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.TemplatedParent) });
            border.SetBinding(Border.BorderThicknessProperty, new System.Windows.Data.Binding("BorderThickness") { RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.TemplatedParent) });
            border.SetBinding(Border.PaddingProperty, new System.Windows.Data.Binding("Padding") { RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.TemplatedParent) });
            var content = new FrameworkElementFactory(typeof(ContentPresenter));
            content.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            content.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            border.AppendChild(content);
            var t = new ControlTemplate(typeof(Button)) { VisualTree = border };
            var off = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
            off.Setters.Add(new Setter(UIElement.OpacityProperty, 0.4));
            t.Triggers.Add(off);
            return t;
        }

        /// <summary>Red filled button for destructive actions; text is dark so it reads on the red.</summary>
        public static Button Danger(string kind, string label, RoutedEventHandler onClick, bool small = false)
        {
            var ink = B(Bg);
            var b = Btn(label, false, onClick, small);
            b.Background = BrBad;
            b.BorderBrush = BrBad;
            b.Foreground = ink;
            var row = new StackPanel { Orientation = Orientation.Horizontal };
            if (!string.IsNullOrEmpty(kind)) row.Children.Add(Icons.Icon(kind, small ? 13 : 15, ink));
            if (!string.IsNullOrEmpty(label))
            {
                var t = T(label, small ? 12 : 13, ink, true);
                t.Margin = new Thickness(6, 0, 0, 0);
                row.Children.Add(t);
            }
            b.Content = row;
            return b;
        }

        public static StackPanel VStack(double gap = 8)
        {
            return new StackPanel { Orientation = Orientation.Vertical, Margin = new Thickness(0) };
        }

        public static StackPanel HStack(double gap = 8)
        {
            var p = new StackPanel { Orientation = Orientation.Horizontal };
            p.Margin = new Thickness(0, 0, 0, 0);
            return p;
        }

        public static Grid Kpi(string label, string value, string foot, Brush accent = null)
        {
            var g = new Grid { Margin = new Thickness(0) };
            var stack = new StackPanel();
            stack.Children.Add(T(label, 11, BrMute));
            var v = T(value, 22, accent ?? BrTxt, true);
            v.Margin = new Thickness(0, 6, 0, 0);
            stack.Children.Add(v);
            stack.Children.Add(T(foot, 11, BrDim));
            g.Children.Add(stack);
            return g;
        }

        public static Border Tag(string text, Brush fg, Brush bg)
        {
            return new Border
            {
                Background = bg,
                BorderBrush = fg,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(99),
                Padding = new Thickness(8, 2, 8, 2),
                HorizontalAlignment = HorizontalAlignment.Right,
                Child = T(text, 11, fg)
            };
        }
    }
}
