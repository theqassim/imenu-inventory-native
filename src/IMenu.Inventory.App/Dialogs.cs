using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace IMenu.Inventory.App
{
    /// <summary>The dark modal sheet every entry dialog sits in.</summary>
    public class Sheet : Window
    {
        public bool Ok;
        public readonly StackPanel Body = new StackPanel();
        public readonly StackPanel Footer = new StackPanel { Orientation = Orientation.Horizontal };
        public readonly TextBlock ErrorText = Ui.T("", 12, Ui.BrBad);

        public Sheet(Window owner, string title, double width = 680, double maxBody = 520, string subtitle = null)
        {
            Owner = owner;
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ResizeMode = ResizeMode.NoResize;
            ShowInTaskbar = false;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            SizeToContent = SizeToContent.Height;
            Width = width;
            FlowDirection = FlowDirection.RightToLeft;
            FontFamily = Ui.Font;
            Title = title;

            var outer = new Border
            {
                Background = Ui.BrPanel,
                BorderBrush = Ui.BrLine,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(16)
            };
            var stack = new StackPanel();

            var head = new Grid { Margin = new Thickness(20, 16, 20, 12) };
            head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var titles = new StackPanel();
            titles.Children.Add(Ui.T(title, 16, Ui.BrTxt, true));
            if (!string.IsNullOrEmpty(subtitle))
            {
                var sub = Ui.T(subtitle, 11, Ui.BrMute);
                sub.Margin = new Thickness(0, 3, 0, 0);
                titles.Children.Add(sub);
            }
            head.Children.Add(titles);
            var close = Ui.Btn("", false, (a, b) => { Ok = false; Close(); }, true);
            close.Content = Icons.Icon("close", 13, Ui.BrDim);
            close.Padding = new Thickness(9, 7, 9, 7);
            close.VerticalAlignment = VerticalAlignment.Top;
            Grid.SetColumn(close, 1);
            head.Children.Add(close);
            stack.Children.Add(head);
            stack.Children.Add(new Border { Height = 1, Background = Ui.BrLine });

            stack.Children.Add(new ScrollViewer
            {
                MaxHeight = maxBody,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Padding = new Thickness(20, 14, 20, 6),
                Content = Body
            });

            ErrorText.Visibility = Visibility.Collapsed;
            ErrorText.Margin = new Thickness(20, 4, 20, 0);
            stack.Children.Add(ErrorText);

            stack.Children.Add(new Border
            {
                Background = Ui.BrBg2,
                CornerRadius = new CornerRadius(0, 0, 15, 15),
                Padding = new Thickness(20, 12, 20, 14),
                Margin = new Thickness(0, 12, 0, 0),
                Child = Footer
            });

            outer.Child = stack;
            Content = outer;
            PreviewKeyDown += (s, e) => { if (e.Key == Key.Escape) { Ok = false; Close(); } };
            Loaded += (s, e) => Anim.FadeSlide(outer, 0, 10, 200);
        }

        public void Fail(string message)
        {
            ErrorText.Text = message ?? "";
            ErrorText.Visibility = string.IsNullOrEmpty(message) ? Visibility.Collapsed : Visibility.Visible;
        }

        public Button AddButton(string kind, string label, bool primary, RoutedEventHandler onClick)
        {
            var b = Icons.With(kind, label, primary, onClick);
            b.Margin = new Thickness(0, 0, 8, 0);
            Footer.Children.Add(b);
            return b;
        }

        public bool Run()
        {
            ShowDialog();
            return Ok;
        }
    }

    /// <summary>Field builders shared by every dialog.</summary>
    public static class F
    {
        public static TextBox Input(string value = "", bool numeric = false, string hint = null)
        {
            var tb = new TextBox
            {
                Text = value ?? "",
                Background = Ui.BrBg2,
                Foreground = Ui.BrTxt,
                BorderBrush = Ui.BrLine,
                BorderThickness = new Thickness(1),
                Padding = new Thickness(8, 6, 8, 6),
                FontFamily = Ui.Font,
                FontSize = 13,
                CaretBrush = Ui.BrTxt,
                FlowDirection = numeric ? FlowDirection.LeftToRight : FlowDirection.RightToLeft,
                ToolTip = hint
            };
            return tb;
        }

        public static FrameworkElement Group(string label, FrameworkElement control, string hint = null)
        {
            var p = new StackPanel { Margin = new Thickness(0, 0, 0, 10) };
            p.Children.Add(Ui.T(label, 11, Ui.BrMute));
            control.Margin = new Thickness(0, 4, 0, 0);
            p.Children.Add(control);
            if (!string.IsNullOrEmpty(hint))
            {
                var h = Ui.T(hint, 11, Ui.BrMute);
                h.Margin = new Thickness(0, 3, 0, 0);
                p.Children.Add(h);
            }
            return p;
        }

        /// <summary>Equal columns, right to left.</summary>
        public static Grid Row(params FrameworkElement[] cells)
        {
            var g = new Grid();
            for (int i = 0; i < cells.Length; i++)
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            for (int i = 0; i < cells.Length; i++)
            {
                var c = cells[i];
                c.Margin = new Thickness(i == 0 ? 0 : 6, 0, i == cells.Length - 1 ? 0 : 6, 0);
                Grid.SetColumn(c, i);
                g.Children.Add(c);
            }
            return g;
        }

        public static string Val(TextBox tb) => (tb.Text ?? "").Trim();

        public static bool TryNum(TextBox tb, out double value)
        {
            value = 0;
            var text = (tb.Text ?? "").Trim();
            if (text.Length == 0) return false;
            if (double.TryParse(text, NumberStyles.Any, CultureInfo.InvariantCulture, out value)) return true;
            return double.TryParse(text, NumberStyles.Any, CultureInfo.CurrentCulture, out value);
        }

        public static double Num(TextBox tb) { double v; return TryNum(tb, out v) ? v : 0; }

        public static double? NumOrNull(TextBox tb)
        {
            double v;
            return TryNum(tb, out v) ? v : (double?)null;
        }

        public static bool IsDate(string text)
        {
            DateTime d;
            return DateTime.TryParseExact(text ?? "", "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out d);
        }
    }

    public class PickerItem
    {
        public string Key;
        public string Caption;
        public string Note;
        public object Tag;

        public PickerItem(string key, string caption, string note = null)
        {
            Key = key;
            Caption = caption ?? "";
            Note = note ?? "";
        }
    }

    /// <summary>Dark drop-down that replaces the system combo box (which cannot be themed on Windows 7).</summary>
    public class Picker : Border
    {
        private readonly TextBlock _cap = Ui.T("", 13, Ui.BrTxt, true);
        private readonly TextBlock _note = Ui.T("", 11, Ui.BrMute);
        private readonly Popup _popup = new Popup { AllowsTransparency = true, StaysOpen = false, Placement = PlacementMode.Bottom };
        private readonly StackPanel _list = new StackPanel();
        private readonly TextBox _search = F.Input("");
        private readonly StackPanel _popupStack = new StackPanel();

        public List<PickerItem> Items = new List<PickerItem>();
        public PickerItem Selected { get; private set; }
        public string Placeholder = "اختر";
        public event Action<PickerItem> Picked;

        public string SelectedKey { get { return Selected == null ? null : Selected.Key; } }

        public Picker(double width = 0)
        {
            Background = Ui.BrBg2;
            BorderBrush = Ui.BrLine;
            BorderThickness = new Thickness(1);
            CornerRadius = new CornerRadius(10);
            Padding = new Thickness(10, 6, 10, 6);
            Cursor = Cursors.Hand;
            if (width > 0) Width = width;

            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var texts = new StackPanel();
            _cap.Text = Placeholder;
            _cap.TextWrapping = TextWrapping.NoWrap;
            texts.Children.Add(_cap);
            _note.FontSize = 10.5;
            texts.Children.Add(_note);
            g.Children.Add(texts);
            var chev = Icons.Icon("chevron", 13, Ui.BrMute);
            chev.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(chev, 1);
            g.Children.Add(chev);
            Child = g;

            _search.Visibility = Visibility.Collapsed;
            _search.Margin = new Thickness(0, 0, 0, 6);
            _search.TextChanged += (s, e) => RenderList();
            _popupStack.Children.Add(_search);
            _popupStack.Children.Add(new ScrollViewer
            {
                MaxHeight = 260,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Content = _list
            });
            _popup.Child = new Border
            {
                Background = Ui.BrPanel,
                BorderBrush = Ui.BrLine,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(6),
                Child = _popupStack,
                MinWidth = 240
            };
            _popup.PlacementTarget = this;
            MouseLeftButtonUp += (s, e) => Toggle();
        }

        public void SetItems(IEnumerable<PickerItem> items, string keepKey = null)
        {
            var key = keepKey ?? SelectedKey;
            Items = (items ?? Enumerable.Empty<PickerItem>()).ToList();
            if (key != null)
            {
                var match = Items.FirstOrDefault(i => i.Key == key);
                if (match != null) { Apply(match, false); return; }
            }
            if (Items.Count > 0) Apply(Items[0], false);
            else { Selected = null; _cap.Text = Placeholder; _note.Text = ""; }
        }

        public void SelectKey(string key)
        {
            var match = Items.FirstOrDefault(i => i.Key == key);
            if (match != null) Apply(match, false);
        }

        private void Apply(PickerItem item, bool fire)
        {
            Selected = item;
            _cap.Text = item.Caption;
            _note.Text = item.Note;
            if (fire && Picked != null) Picked(item);
        }

        private void Toggle()
        {
            if (_popup.IsOpen) { _popup.IsOpen = false; return; }
            _search.Visibility = Items.Count > 7 ? Visibility.Visible : Visibility.Collapsed;
            _search.Text = "";
            RenderList();
            _popup.IsOpen = true;
        }

        private void RenderList()
        {
            _list.Children.Clear();
            var q = (_search.Text ?? "").Trim();
            foreach (var item in Items)
            {
                if (q.Length > 0 && item.Caption.IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0
                    && (item.Note ?? "").IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0) continue;
                _list.Children.Add(RowFor(item));
            }
            if (_list.Children.Count == 0)
            {
                var empty = Ui.T("مفيش نتايج", 12, Ui.BrMute);
                empty.Margin = new Thickness(8, 10, 8, 10);
                _list.Children.Add(empty);
            }
        }

        private UIElement RowFor(PickerItem item)
        {
            var b = new Border
            {
                Background = Brushes.Transparent,
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(9, 7, 9, 7),
                Cursor = Cursors.Hand
            };
            var stack = new StackPanel();
            stack.Children.Add(Ui.T(item.Caption, 13, Ui.BrTxt, item == Selected));
            if (!string.IsNullOrEmpty(item.Note))
            {
                var n = Ui.T(item.Note, 10.5, Ui.BrMute);
                n.Margin = new Thickness(0, 2, 0, 0);
                stack.Children.Add(n);
            }
            b.Child = stack;
            b.MouseEnter += (s, e) => b.Background = Ui.BrPanel2;
            b.MouseLeave += (s, e) => b.Background = Brushes.Transparent;
            b.MouseLeftButtonUp += (s, e) =>
            {
                e.Handled = true;
                _popup.IsOpen = false;
                Apply(item, true);
            };
            return b;
        }
    }
}
