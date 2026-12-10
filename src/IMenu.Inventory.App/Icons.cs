using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace IMenu.Inventory.App
{
    /// <summary>Small drawn icons. Vector paths, no glyph fonts and no emojis.</summary>
    public static class Icons
    {
        private static string Data(string kind)
        {
            switch (kind)
            {
                case "plus": return "M12 5V19 M5 12H19";
                case "close": return "M6 6L18 18 M18 6L6 18";
                case "edit": return "M4 20H8L19 9L15 5L4 16Z M13 7L17 11";
                case "print": return "M7 8V3H17V8 M5 17V9H19V17H17 M7 13H17V21H7Z";
                case "pdf": return "M6 3H14L19 8V21H6Z M14 3V8H19 M9 13H16 M9 17H16";
                case "box": return "M3 8L12 3L21 8V16L12 21L3 16Z M3 8L12 13L21 8 M12 13V21";
                case "factory": return "M3 21V11L9 14V11L15 14V6H21V21Z";
                case "transfer": return "M4 8H17 M13 4L17 8L13 12 M20 16H7 M11 12L7 16L11 20";
                case "waste": return "M5 7H19 M9 7V4H15V7 M7 7L8 21H16L17 7 M10 11V17 M14 11V17";
                case "unit": return "M3 9H21V15H3Z M7 9V12 M11 9V12 M15 9V12 M19 9V12";
                case "check": return "M4 13L9 18L20 6";
                case "save": return "M12 4V15 M7 11L12 16L17 11 M5 20H19";
                case "chevron": return "M7 10L12 15L17 10";
                case "search": return "M11 4A7 7 0 1 0 11 18A7 7 0 1 0 11 4Z M16.5 16.5L21 21";
                case "cart": return "M4 5H7L10 16H18L20 8H8 M10 20A1 1 0 1 0 10 19.9 M17 20A1 1 0 1 0 17 19.9";
                case "recipe": return "M6 4H18V20H6Z M9 9H15 M9 13H15 M9 17H13";
                case "home": return "M4 11L12 4L20 11V20H14V14H10V20H4Z";
                case "chart": return "M4 20H20 M7 16V11 M12 16V6 M17 16V9";
                case "calendar": return "M4 6H20V20H4Z M4 10H20 M8 3V7 M16 3V7";
                case "gear": return "M12 9A3 3 0 1 0 12 15A3 3 0 1 0 12 9Z M12 3V6 M12 18V21 M3 12H6 M18 12H21 M5.6 5.6L7.8 7.8 M16.2 16.2L18.4 18.4 M5.6 18.4L7.8 16.2 M16.2 7.8L18.4 5.6";
                case "archive": return "M3 5H21V9H3Z M5 9V20H19V9 M10 13H14";
                case "min": return "M6 12H18";
                case "max": return "M6 6H18V18H6Z";
                case "restore": return "M8 8H18V18H8Z M6 15V6H15";
                case "wifi": return "M3 9C8 4 16 4 21 9 M6.5 13C10 10 14 10 17.5 13 M10 17C11 16 13 16 14 17";
                case "sun": return "M12 8A4 4 0 1 0 12 16A4 4 0 1 0 12 8Z M12 2V4.5 M12 19.5V22 M2 12H4.5 M19.5 12H22 M4.9 4.9L6.7 6.7 M17.3 17.3L19.1 19.1 M4.9 19.1L6.7 17.3 M17.3 6.7L19.1 4.9";
                case "moon": return "M20 14.5A8 8 0 0 1 9.5 4 8.5 8.5 0 1 0 20 14.5Z";
                case "alert": return "M12 4L21 20H3Z M12 10V14 M12 17V17.2";
                default: return "M4 4H20V20H4Z";
            }
        }

        public static FrameworkElement Icon(string kind, double size = 15, Brush brush = null, double thickness = 1.7)
        {
            var path = new System.Windows.Shapes.Path
            {
                Data = Geometry.Parse(Data(kind)),
                Stroke = brush ?? Ui.BrTxt,
                StrokeThickness = thickness,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                StrokeLineJoin = PenLineJoin.Round,
                Fill = Brushes.Transparent,
                Stretch = Stretch.Uniform,
                Margin = new Thickness(1)
            };
            return new Viewbox { Width = size, Height = size, Child = path, FlowDirection = FlowDirection.LeftToRight, VerticalAlignment = VerticalAlignment.Center };
        }

        /// <summary>The app logo, drawn: teal gradient tile with a box mark.</summary>
        public static FrameworkElement Logo(double size)
        {
            var g = new Grid { Width = size, Height = size, FlowDirection = FlowDirection.LeftToRight, VerticalAlignment = VerticalAlignment.Center };
            g.Children.Add(new Border
            {
                CornerRadius = new CornerRadius(size * 0.28),
                Background = new LinearGradientBrush(Ui.Acc, Color.FromRgb(0x2B, 0x7F, 0x9E), 45)
            });
            var ink = Ui.BrOnAcc;
            var mark = new System.Windows.Shapes.Path
            {
                Data = Geometry.Parse("M8 12L16 8L24 12V21L16 25L8 21Z M8 12L16 16L24 12 M16 16V25"),
                Stroke = ink, StrokeThickness = 2, StrokeLineJoin = PenLineJoin.Round,
                Stretch = Stretch.Uniform, Margin = new Thickness(size * 0.22)
            };
            g.Children.Add(mark);
            return g;
        }

        /// <summary>Button with an icon and Arabic label, in the approved look.</summary>
        public static Button With(string kind, string label, bool primary = false, RoutedEventHandler onClick = null, bool small = false)
        {
            var b = Ui.Btn(label, primary, onClick, small);
            var row = new StackPanel { Orientation = Orientation.Horizontal };
            row.Children.Add(Icon(kind, small ? 13 : 15, primary ? Ui.BrOnAcc : Ui.BrDim));
            if (!string.IsNullOrEmpty(label))
            {
                var t = Ui.T(label, small ? 12 : 13, primary ? Ui.BrOnAcc : Ui.BrTxt, primary);
                t.Margin = new Thickness(6, 0, 0, 0);
                row.Children.Add(t);
            }
            b.Content = row;
            return b;
        }
    }
}
