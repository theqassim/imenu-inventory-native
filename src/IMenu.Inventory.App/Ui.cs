using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace IMenu.Inventory.App
{
    /// <summary>Palette, fonts and small builders so every screen looks the same.</summary>
    public static class Ui
    {
        // ---- live palette --------------------------------------------------------------
        // One shared, mutable brush per role. Ui.SetTheme recolours these objects in place, so every
        // element already on screen - an open dialog included - repaints the moment the theme changes.
        // Nothing is rebuilt, so focus, scroll position and open windows all survive the switch.
        public static Color Bg = Theme.DarkPage;
        public static Color Bg2 = Theme.DarkSide;
        public static Color Panel = Theme.DarkPageTop;
        public static Color Panel2 = Theme.DarkHover;
        public static Color Line = Theme.DarkRowLine;
        public static Color Txt = Theme.DarkText;
        public static Color TxtDim = Theme.DarkDim;
        public static Color TxtMute = Theme.DarkMute;
        public static Color Acc = Theme.DarkGreen;
        public static Color Acc2 = Theme.DarkGreen2;
        public static Color Warn = Theme.DarkAmber;
        public static Color Bad = Theme.DarkRed;
        public static Color Info = Theme.DarkBlue;
        public static Color Green = Theme.DarkGreen;
        public static Color Green2 = Theme.DarkGreen2;
        public static Color Blue = Theme.DarkBlue;
        public static Color Red = Theme.DarkRed;
        public static Color RedName = Theme.DarkRedName;
        public static Color Amber = Theme.DarkAmber;
        public static Color Track = Theme.DarkTrack;
        public static Color HeadLine = Theme.DarkHeadLine;
        public static Color Field = Theme.DarkField;
        public static Color OnAcc = Theme.C(0x04120F);

        /// <summary>IBM Plex Sans Arabic, embedded in the exe; Segoe UI is the fallback if the resource ever fails.</summary>
        public static FontFamily Font = MakeFont();
        public static FontFamily NumFont = Font;

        private static FontFamily MakeFont()
        {
            try
            {
                return new FontFamily(new Uri("pack://application:,,,/"),
                    "./Assets/Fonts/#IBM Plex Sans Arabic, Segoe UI, Tahoma");
            }
            catch { return new FontFamily("Segoe UI, Tahoma, Arial"); }
        }

        public static Brush B(Color c) => new SolidColorBrush(c);

        /// <summary>A wash of any semantic colour, for tags and highlights that must follow the theme.</summary>
        public static Brush Soft(Color c, byte alpha) => B(Color.FromArgb(alpha, c.R, c.G, c.B));

        public static Brush BrBg = new SolidColorBrush(), BrBg2 = new SolidColorBrush(), BrPanel = new SolidColorBrush(),
            BrPanel2 = new SolidColorBrush(), BrLine = new SolidColorBrush(), BrHeadLine = new SolidColorBrush(),
            BrField = new SolidColorBrush(), BrTxt = new SolidColorBrush(), BrDim = new SolidColorBrush(),
            BrMute = new SolidColorBrush(), BrAcc = new SolidColorBrush(), BrAcc2 = new SolidColorBrush(),
            BrGreen = new SolidColorBrush(), BrGreen2 = new SolidColorBrush(), BrBlue = new SolidColorBrush(),
            BrInfo = new SolidColorBrush(), BrRed = new SolidColorBrush(), BrBad = new SolidColorBrush(),
            BrRedName = new SolidColorBrush(), BrAmber = new SolidColorBrush(), BrWarn = new SolidColorBrush(),
            BrTrack = new SolidColorBrush(), BrAccSoft = new SolidColorBrush(), BrAccLine = new SolidColorBrush(),
            BrBadSoft = new SolidColorBrush(), BrWarnSoft = new SolidColorBrush(), BrDimLayer = new SolidColorBrush(),
            BrOnAcc = new SolidColorBrush();
        public static Brush BrPanel2Soft = BrPanel2;
        public static LinearGradientBrush BrPage = new LinearGradientBrush();
        public static LinearGradientBrush BrLowRow = new LinearGradientBrush();
        public static LinearGradientBrush BrBarOk = new LinearGradientBrush();

        static Ui()
        {
            SetTheme("dark");
        }

        public static void Init()
        {
            Application.Current.Resources["UiFont"] = Font;
            PublishResources();
        }

        /// <summary>The two colours the scroll bars in App.xaml read. Called on every theme change and
        /// once at startup, because the palette is first built before the application exists.</summary>
        private static void PublishResources()
        {
            var app = Application.Current;
            if (app == null) return;
            app.Resources["UiScrollThumb"] = B(Theme.Dark ? Theme.C(0x2A3440) : Theme.C(0xCFC9B8));
            app.Resources["UiScrollThumbHover"] = B(Theme.Dark ? Theme.C(0x3D4B5A) : Theme.C(0xB9B2A0));
        }

        /// <summary>Switches the whole app between the approved dark skin and its light twin, in place.</summary>
        public static void SetTheme(string theme)
        {
            Theme.Dark = !string.Equals(theme, "light", StringComparison.OrdinalIgnoreCase);
            if (Theme.Dark)
            {
                Bg = Theme.DarkPage; Bg2 = Theme.DarkSide; Panel = Theme.DarkPageTop; Panel2 = Theme.DarkHover;
                Line = Theme.DarkRowLine; HeadLine = Theme.DarkHeadLine; Field = Theme.DarkField;
                Txt = Theme.DarkText; TxtDim = Theme.DarkDim; TxtMute = Theme.DarkMute;
                Acc = Theme.DarkGreen; Acc2 = Theme.DarkGreen2; Green = Theme.DarkGreen; Green2 = Theme.DarkGreen2;
                Blue = Theme.DarkBlue; Info = Theme.DarkBlue; Red = Theme.DarkRed; Bad = Theme.DarkRed;
                RedName = Theme.DarkRedName; Amber = Theme.DarkAmber; Warn = Theme.DarkAmber; Track = Theme.DarkTrack;
                OnAcc = Theme.C(0x04120F);
            }
            else
            {
                Bg = Theme.LightPage; Bg2 = Theme.LightSide; Panel = Theme.LightPageTop; Panel2 = Theme.LightHover;
                Line = Theme.LightRowLine; HeadLine = Theme.LightHeadLine; Field = Theme.LightField;
                Txt = Theme.LightText; TxtDim = Theme.LightDim; TxtMute = Theme.LightMute;
                Acc = Theme.LightGreen; Acc2 = Theme.LightGreen2; Green = Theme.LightGreen; Green2 = Theme.LightGreen2;
                Blue = Theme.LightBlue; Info = Theme.LightBlue; Red = Theme.LightRed; Bad = Theme.LightRed;
                RedName = Theme.LightRedName; Amber = Theme.LightAmber; Warn = Theme.LightAmber; Track = Theme.LightTrack;
                OnAcc = Theme.C(0xFFFFFF);
            }

            BrBg = Recolor(BrBg, Bg);
            BrBg2 = Recolor(BrBg2, Bg2);
            BrPanel = Recolor(BrPanel, Panel);
            BrPanel2 = Recolor(BrPanel2, Panel2);
            BrPanel2Soft = BrPanel2;
            BrLine = Recolor(BrLine, Line);
            BrHeadLine = Recolor(BrHeadLine, HeadLine);
            BrField = Recolor(BrField, Field);
            BrTxt = Recolor(BrTxt, Txt);
            BrDim = Recolor(BrDim, TxtDim);
            BrMute = Recolor(BrMute, TxtMute);
            BrAcc = Recolor(BrAcc, Acc);
            BrAcc2 = Recolor(BrAcc2, Acc2);
            BrGreen = Recolor(BrGreen, Green);
            BrGreen2 = Recolor(BrGreen2, Green2);
            BrBlue = Recolor(BrBlue, Blue);
            BrInfo = Recolor(BrInfo, Info);
            BrRed = Recolor(BrRed, Red);
            BrBad = Recolor(BrBad, Bad);
            BrRedName = Recolor(BrRedName, RedName);
            BrAmber = Recolor(BrAmber, Amber);
            BrWarn = Recolor(BrWarn, Warn);
            BrTrack = Recolor(BrTrack, Track);
            BrOnAcc = Recolor(BrOnAcc, OnAcc);
            BrAccSoft = Recolor(BrAccSoft, Color.FromArgb(0x24, Acc.R, Acc.G, Acc.B));
            BrAccLine = Recolor(BrAccLine, Color.FromArgb(0x66, Acc.R, Acc.G, Acc.B));
            BrBadSoft = Recolor(BrBadSoft, Color.FromArgb(0x24, Red.R, Red.G, Red.B));
            BrWarnSoft = Recolor(BrWarnSoft, Color.FromArgb(0x1E, Amber.R, Amber.G, Amber.B));
            BrDimLayer = Recolor(BrDimLayer, Color.FromArgb(Theme.Dark ? (byte)0xC8 : (byte)0x66, 0x04, 0x08, 0x06));
            PaintPage();
            PaintLowRow();
            PaintBar();

            PublishResources();
        }

        /// <summary>Recolours a shared brush in place. A frozen brush cannot be changed, so a fresh one
        /// takes its place and anything still holding the old one keeps its colour until it is rebuilt.</summary>
        private static Brush Recolor(Brush brush, Color colour)
        {
            var solid = brush as SolidColorBrush;
            if (solid != null && !solid.IsFrozen)
            {
                solid.Color = colour;
                return solid;
            }
            return B(colour);
        }

        private static LinearGradientBrush Gradient(LinearGradientBrush target, Point from, Point to,
            Color a, double offA, Color b, double offB, Color c, double offC)
        {
            if (target != null && !target.IsFrozen && target.GradientStops.Count == 3)
            {
                target.StartPoint = from;
                target.EndPoint = to;
                target.GradientStops[0].Color = a; target.GradientStops[0].Offset = offA;
                target.GradientStops[1].Color = b; target.GradientStops[1].Offset = offB;
                target.GradientStops[2].Color = c; target.GradientStops[2].Offset = offC;
                return target;
            }
            var g = new LinearGradientBrush { StartPoint = from, EndPoint = to };
            g.GradientStops.Add(new GradientStop(a, offA));
            g.GradientStops.Add(new GradientStop(b, offB));
            g.GradientStops.Add(new GradientStop(c, offC));
            return g;
        }

        /// <summary>The page is not flat: it is a touch lighter at the top, as in the approved export.</summary>
        private static void PaintPage()
        {
            var top = Theme.Dark ? Theme.DarkPageTop : Theme.LightPageTop;
            BrPage = Gradient(BrPage, new Point(0.5, 0), new Point(0.5, 1), top, 0, Bg, 0.34, Bg, 1);
        }

        /// <summary>The tinted background an alert row carries: strong at the start, gone by 65%.</summary>
        private static void PaintLowRow()
        {
            var head = Color.FromArgb((byte)(Theme.Dark ? 0x24 : 0x12), Red.R, Red.G, Red.B);
            var clear = Color.FromArgb(0, Red.R, Red.G, Red.B);
            BrLowRow = Gradient(BrLowRow, new Point(1, 0.5), new Point(0, 0.5), head, 0, clear, 0.65, Colors.Transparent, 1);
        }

        private static void PaintBar()
        {
            BrBarOk = Gradient(BrBarOk, new Point(1, 0.5), new Point(0, 0.5), Green, 0, Green2, 1, Green2, 1);
        }

        /// <summary>The live brush for a named text role, from the palette's role table.</summary>
        public static Brush Role(string role)
        {
            foreach (var r in IMenu.Inventory.Core.Palette.TextRoles)
                if (r.Name == role) return Token(r.Ink);
            return BrTxt;
        }

        /// <summary>The live brush for a palette token, so a role name can never point at a stale colour.</summary>
        public static Brush Token(string token)
        {
            switch (token)
            {
                case "page": return BrBg;
                case "pageTop": return BrPanel;
                case "side": return BrBg2;
                case "field": return BrField;
                case "hover": return BrPanel2;
                case "rowLine": return BrLine;
                case "headLine": return BrHeadLine;
                case "text": return BrTxt;
                case "dim": return BrDim;
                case "mute": return BrMute;
                case "green": return BrGreen;
                case "green2": return BrGreen2;
                case "blue": return BrBlue;
                case "red": return BrRed;
                case "redName": return BrRedName;
                case "amber": return BrAmber;
                case "track": return BrTrack;
                case "onAcc": return BrOnAcc;
                case "printInk": return B(Theme.C(IMenu.Inventory.Core.Palette.Value("dark", "printInk")));
                case "printInkDim": return B(Theme.C(IMenu.Inventory.Core.Palette.Value("dark", "printInkDim")));
                case "printPaper": return B(Theme.C(IMenu.Inventory.Core.Palette.Value("dark", "printPaper")));
                default: return BrTxt;
            }
        }

        /// <summary>The alert row wash, shared so a theme switch recolours rows already on screen.</summary>
        public static Brush LowRow()
        {
            return BrLowRow;
        }

        /// <summary>Green bar fill, amber/red when a row is close to or under its minimum.</summary>
        public static Brush BarFill(string state)
        {
            if (state == "low") return BrRed;
            if (state == "warn") return BrAmber;
            return BrBarOk;
        }

        public static TextBlock T(string text, double size = 13, Brush brush = null, bool bold = false,
            FontWeight? weight = null)
        {
            var t = new TextBlock
            {
                Text = text ?? "",
                FontFamily = Font,
                FontSize = size,
                Foreground = brush ?? BrTxt,
                FontWeight = weight ?? (bold ? FontWeights.SemiBold : FontWeights.Normal),
                TextWrapping = TextWrapping.Wrap,
                VerticalAlignment = VerticalAlignment.Center
            };
            // every figure in this app lines up in a column
            Typography.SetNumeralAlignment(t, FontNumeralAlignment.Tabular);
            return t;
        }

        /// <summary>The mockup's 500 weight: between body and the 600 used for names and figures.</summary>
        public static TextBlock Medium(string text, double size = 13, Brush brush = null)
        {
            return T(text, size, brush, false, FontWeights.Medium);
        }

        public static TextBlock Num(string text, double size = 13, Brush brush = null, bool bold = false,
            FontWeight? weight = null)
        {
            var t = T(text, size, brush, bold, weight);
            t.FontFamily = NumFont;
            t.FlowDirection = FlowDirection.LeftToRight;
            t.TextAlignment = TextAlignment.Right;
            Typography.SetNumeralAlignment(t, FontNumeralAlignment.Tabular);
            return t;
        }

        /// <summary>
        /// A section on the page. The approved design has no boxes: sections sit on the page
        /// surface and are separated by a hairline and air, so this stays flat on purpose.
        /// </summary>
        public static Border Card(UIElement child, Thickness? pad = null)
        {
            return new Border
            {
                Background = Brushes.Transparent,
                BorderBrush = BrHeadLine,
                BorderThickness = new Thickness(0, 1, 0, 0),
                CornerRadius = new CornerRadius(0),
                Padding = pad ?? new Thickness(0, 16, 0, 0),
                Margin = new Thickness(0, 20, 0, 0),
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
                Foreground = primary ? BrOnAcc : BrTxt,
                BorderBrush = primary ? BrAcc : BrLine,
                BorderThickness = new Thickness(1),
                Cursor = System.Windows.Input.Cursors.Hand,
                FontWeight = primary ? FontWeights.Bold : FontWeights.Normal,
                Template = RoundTemplate()
            };
            if (onClick != null) b.Click += onClick;
            return b;
        }

        public static ControlTemplate RoundTemplate(double radius = 10)
        {
            var border = new FrameworkElementFactory(typeof(Border));
            border.SetValue(Border.CornerRadiusProperty, new CornerRadius(radius));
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
            var ink = BrOnAcc;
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
            stack.Children.Add(T(label, 13, BrMute));
            var v = Num(value, 36, accent ?? BrTxt, false, FontWeights.SemiBold);
            v.Margin = new Thickness(0, 4, 0, 0);
            stack.Children.Add(v);
            if (!string.IsNullOrEmpty(foot))
            {
                var f = T(foot, 13, BrMute);
                f.Margin = new Thickness(0, 6, 0, 0);
                stack.Children.Add(f);
            }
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
