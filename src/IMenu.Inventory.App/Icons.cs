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

        /// <summary>Button with an icon and Arabic label, in the approved look.</summary>
        public static Button With(string kind, string label, bool primary = false, RoutedEventHandler onClick = null, bool small = false)
        {
            var b = Ui.Btn(label, primary, onClick, small);
            var row = new StackPanel { Orientation = Orientation.Horizontal };
            row.Children.Add(Icon(kind, small ? 13 : 15, primary ? Ui.B(Color.FromRgb(4, 18, 15)) : Ui.BrDim));
            if (!string.IsNullOrEmpty(label))
            {
                var t = Ui.T(label, small ? 12 : 13, primary ? Ui.B(Color.FromRgb(4, 18, 15)) : Ui.BrTxt, primary);
                t.Margin = new Thickness(6, 0, 0, 0);
                row.Children.Add(t);
            }
            b.Content = row;
            return b;
        }
    }
}
