using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace IMenu.Inventory.App
{
    /// <summary>
    /// The date field: same 40px look as every other field, with a drawn calendar icon that opens
    /// a small dark month grid. The text it produces is still "yyyy-MM-dd", so nothing else changes.
    /// </summary>
    public class DateBox : Border
    {
        private readonly TextBlock _cap = Ui.Num("", 13, Ui.BrTxt, true);
        private readonly Popup _popup = new Popup { AllowsTransparency = true, StaysOpen = false, Placement = PlacementMode.Bottom };
        private readonly TextBlock _month = Ui.T("", 13, Ui.BrTxt, true);
        private readonly Grid _days = new Grid();
        private DateTime _shown;
        private DateTime _value;

        private static readonly string[] DayNames = { "أحد", "اثنين", "ثلاثاء", "أربعاء", "خميس", "جمعة", "سبت" };

        public DateBox(string date = null)
        {
            Height = 40;
            Background = Ui.BrBg2;
            BorderBrush = Ui.BrLine;
            BorderThickness = new Thickness(1);
            CornerRadius = new CornerRadius(10);
            Padding = new Thickness(10, 0, 10, 0);
            Cursor = Cursors.Hand;

            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            var icon = Icons.Icon("calendar", 15, Ui.BrDim);
            icon.VerticalAlignment = VerticalAlignment.Center;
            g.Children.Add(icon);
            _cap.VerticalAlignment = VerticalAlignment.Center;
            _cap.Margin = new Thickness(8, 0, 0, 0);
            Grid.SetColumn(_cap, 1);
            g.Children.Add(_cap);
            Child = g;

            BuildPopup();
            SetDate(Parse(date), false);

            MouseLeftButtonUp += (s, e) => Toggle();
            MouseEnter += (s, e) => { if (!_popup.IsOpen) BorderBrush = Ui.B(Color.FromRgb(0x33, 0x41, 0x4F)); };
            MouseLeave += (s, e) => { if (!_popup.IsOpen) BorderBrush = Ui.BrLine; };
        }

        public DateTime Value { get { return _value; } }

        /// <summary>"yyyy-MM-dd", the format the rest of the app already reads.</summary>
        public string Text
        {
            get { return _value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture); }
            set { SetDate(Parse(value), false); }
        }

        private static DateTime Parse(string text)
        {
            DateTime d;
            if (!string.IsNullOrEmpty(text) &&
                DateTime.TryParseExact(text.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out d))
                return d;
            return DateTime.Today;
        }

        private void SetDate(DateTime d, bool close)
        {
            _value = d.Date;
            _shown = new DateTime(_value.Year, _value.Month, 1);
            _cap.Text = _value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            if (_popup.IsOpen) RenderDays();
            if (close) _popup.IsOpen = false;
        }

        private void Toggle()
        {
            if (_popup.IsOpen) { _popup.IsOpen = false; return; }
            _shown = new DateTime(_value.Year, _value.Month, 1);
            RenderDays();
            _popup.PlacementTarget = this;
            _popup.IsOpen = true;
            BorderBrush = Ui.BrAcc;
        }

        private void BuildPopup()
        {
            var stack = new StackPanel();

            var head = new Grid { Margin = new Thickness(0, 0, 0, 8) };
            head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var prev = Arrow(-1);
            head.Children.Add(prev);
            _month.HorizontalAlignment = HorizontalAlignment.Center;
            Grid.SetColumn(_month, 1);
            head.Children.Add(_month);
            var next = Arrow(1);
            Grid.SetColumn(next, 2);
            head.Children.Add(next);
            stack.Children.Add(head);

            var names = new Grid { Margin = new Thickness(0, 0, 0, 2) };
            for (int i = 0; i < 7; i++)
            {
                names.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                var t = Ui.T(DayNames[i], 10, Ui.BrMute);
                t.TextAlignment = TextAlignment.Center;
                t.HorizontalAlignment = HorizontalAlignment.Stretch;
                Grid.SetColumn(t, i);
                names.Children.Add(t);
            }
            stack.Children.Add(names);

            for (int c = 0; c < 7; c++)
                _days.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            for (int r = 0; r < 6; r++)
                _days.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            stack.Children.Add(_days);

            _popup.Child = new Border
            {
                Background = Ui.BrPanel,
                BorderBrush = Ui.BrLine,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(10),
                Width = 258,
                Child = stack
            };
        }

        private Button Arrow(int dir)
        {
            var b = new Button
            {
                Content = Icons.Icon("chevron", 12, Ui.BrDim),
                Width = 26,
                Height = 26,
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                Cursor = Cursors.Hand
            };
            var rotate = new RotateTransform(dir < 0 ? 90 : -90);
            b.LayoutTransform = rotate;
            b.Click += (s, e) =>
            {
                _shown = _shown.AddMonths(dir);
                RenderDays();
            };
            return b;
        }

        private void RenderDays()
        {
            _month.Text = MonthLabel(_shown);
            _days.Children.Clear();

            var first = new DateTime(_shown.Year, _shown.Month, 1);
            var start = first.AddDays(-(int)first.DayOfWeek);
            for (int i = 0; i < 42; i++)
            {
                var d = start.AddDays(i);
                var cell = DayCell(d);
                Grid.SetRow(cell, i / 7);
                Grid.SetColumn(cell, i % 7);
                _days.Children.Add(cell);
            }
        }

        private Border DayCell(DateTime d)
        {
            var inMonth = d.Month == _shown.Month;
            var selected = d.Date == _value.Date;
            var today = d.Date == DateTime.Today;

            var b = new Border
            {
                Height = 30,
                Margin = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Background = selected ? Ui.BrAcc : Brushes.Transparent,
                BorderBrush = today && !selected ? Ui.BrAcc2 : Brushes.Transparent,
                BorderThickness = new Thickness(1),
                Cursor = Cursors.Hand,
                Child = Ui.Num(d.Day.ToString(CultureInfo.InvariantCulture), 12,
                    selected ? Ui.B(Ui.Bg) : (inMonth ? Ui.BrTxt : Ui.BrMute), selected)
            };
            if (b.Child is TextBlock tb) tb.TextAlignment = TextAlignment.Center;
            b.MouseEnter += (s, e) => { if (!selected) b.Background = Ui.BrPanel2; };
            b.MouseLeave += (s, e) => { if (!selected) b.Background = Brushes.Transparent; };
            b.MouseLeftButtonUp += (s, e) =>
            {
                e.Handled = true;
                SetDate(d, true);
                BorderBrush = Ui.BrLine;
            };
            return b;
        }

        private static string MonthLabel(DateTime d)
        {
            try
            {
                return d.ToString("MMMM yyyy", new CultureInfo("ar-EG"));
            }
            catch
            {
                return d.ToString("MMMM yyyy", CultureInfo.InvariantCulture);
            }
        }
    }
}
