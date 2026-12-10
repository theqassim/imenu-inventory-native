using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using IMenu.Inventory.Core;

namespace IMenu.Inventory.App
{
    /// <summary>
    /// "ورديات الجرد" as approved: the closed shifts of the day, each with its cashier, its window,
    /// its sales and its order count. A shift already covered by another count of the same day shows
    /// grey with "اتجردت" and cannot be picked again. An empty selection keeps a whole-day count.
    /// </summary>
    public static class ShiftPickerDialog
    {
        private static readonly Brush Teal = Ui.B(Color.FromRgb(0x9F, 0xE9, 0xD6));
        private static readonly Brush BoxLine = Ui.B(Color.FromRgb(0x3A, 0x47, 0x57));
        private static readonly Brush Ink = Ui.B(Color.FromRgb(4, 18, 15));

        /// <summary>Returns the new selection, or null when the sheet was cancelled.</summary>
        public static List<string> Show(Window owner, StoreKind store, string date, IList<string> current)
        {
            var s = AppState.State;
            var sheet = new Sheet(owner, "ورديات الجرد", 560, 470,
                "اختار وردية أو أكتر، والجرد بيتحسب عليهم بس", "check");

            var sel = new HashSet<string>(InvMath.Normalize(current));
            var mine = InvMath.CountFor(s, store, date, sel);

            // a shift another count of this day already covers cannot be picked again
            var taken = new HashSet<string>();
            foreach (var c in InvMath.CountsOn(s, store, date))
            {
                if (mine != null && c.Id == mine.Id) continue;
                foreach (var id in InvMath.Normalize(c.ShiftIds)) taken.Add(id);
            }
            // a shift that already belongs to another count of the day is out of this one
            sel.RemoveWhere(id => taken.Contains(id));

            var shifts = s.Shifts == null
                ? new List<ShiftDay>()
                : s.Shifts.Values.Where(x => x != null && x.Date == date)
                          .OrderBy(x => string.IsNullOrEmpty(x.OpenedAt) ? "9" : x.OpenedAt, StringComparer.Ordinal).ToList();

            var list = new StackPanel();
            var hint = Ui.T("لو سيبتها كلها فاضية، الجرد يبقى ليوم كامل زي الأول.", 11, Ui.BrMute);
            hint.Margin = new Thickness(2, 2, 2, 10);

            var strip = new Border
            {
                Background = Ui.B(Color.FromArgb(0x14, 0x2F, 0xBF, 0x9B)),
                BorderBrush = Ui.B(Color.FromArgb(0x40, 0x2F, 0xBF, 0x9B)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(12, 9, 12, 9)
            };

            Action render = null;
            render = () =>
            {
                list.Children.Clear();
                if (shifts.Count == 0)
                {
                    list.Children.Add(Ui.T("لسه مفيش وردية مقفولة وصلت من الكاشير في اليوم ده.", 12.5, Ui.BrMute));
                }
                foreach (var sh in shifts)
                {
                    var locked = taken.Contains(sh.ShiftId);
                    var on = sel.Contains(sh.ShiftId);
                    list.Children.Add(Row(s, sh, on, locked, () =>
                    {
                        if (locked) return;
                        if (sel.Contains(sh.ShiftId)) sel.Remove(sh.ShiftId); else sel.Add(sh.ShiftId);
                        render();
                    }));
                }
                RenderStrip(strip, s, date, sel);
                sheet.SetTotal(sel.Count == 0 ? "" : TotalLine(s, sel));
            };

            sheet.Body.Children.Add(F.Section("ورديات النهاردة — المقفولة"));
            sheet.Body.Children.Add(list);
            sheet.Body.Children.Add(hint);
            sheet.Body.Children.Add(strip);

            List<string> result = null;
            sheet.AddButton("save", "حفظ الورديات", true, (a, b) =>
            {
                result = InvMath.Normalize(sel);
                sheet.Ok = true;
                sheet.Close();
            });
            sheet.AddButton("close", "إلغاء", false, (a, b) => { result = null; sheet.Ok = false; sheet.Close(); });

            render();
            sheet.Run();
            return result;
        }

        private static FrameworkElement Row(InventoryState s, ShiftDay sh, bool on, bool locked, Action toggle)
        {
            var row = new Border
            {
                Background = Ui.BrBg2,
                BorderBrush = Ui.BrLine,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(12, 0, 12, 0),
                Height = 52,
                Margin = new Thickness(0, 0, 0, 6),
                Opacity = locked ? 0.45 : 1,
                Cursor = locked ? Cursors.Arrow : Cursors.Hand
            };
            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            if (locked) g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            // checkbox
            var box = new Border
            {
                Width = 18, Height = 18, CornerRadius = new CornerRadius(6),
                BorderThickness = new Thickness(1.6),
                BorderBrush = on ? Ui.BrAcc : BoxLine,
                Background = on ? Ui.BrAcc : Brushes.Transparent,
                VerticalAlignment = VerticalAlignment.Center
            };
            if (on) box.Child = Icons.Icon("check", 11, Ink, 2.2);
            g.Children.Add(box);

            // shift number
            var num = Ui.Num("#" + (string.IsNullOrEmpty(sh.ShiftNumber) ? sh.ShiftId : sh.ShiftNumber), 13, Ui.BrAcc, true);
            num.Margin = new Thickness(10, 0, 0, 0);
            Grid.SetColumn(num, 1);
            g.Children.Add(num);

            // cashier + window
            var who = new StackPanel { Margin = new Thickness(12, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
            who.Children.Add(Ui.T(string.IsNullOrEmpty(sh.Cashier) ? "—" : sh.Cashier, 12.5, Ui.BrTxt));
            var win = Ui.T(WindowOf(sh), 11, Ui.BrMute);
            win.Margin = new Thickness(0, 2, 0, 0);
            who.Children.Add(win);
            Grid.SetColumn(who, 2);
            g.Children.Add(who);

            // sales + orders
            var money = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Left };
            var amt = Ui.T(InvMath.Money(s, sh.SalesTotal), 12.5, Ui.BrTxt, true);
            amt.HorizontalAlignment = HorizontalAlignment.Left;
            money.Children.Add(amt);
            var cnt = Ui.Num(sh.OrdersCount + " أوردر", 10.5, Ui.BrMute);
            cnt.Margin = new Thickness(0, 2, 0, 0);
            cnt.HorizontalAlignment = HorizontalAlignment.Left;
            money.Children.Add(cnt);
            Grid.SetColumn(money, 3);
            g.Children.Add(money);

            if (locked)
            {
                var tag = Ui.Tag("اتجردت", Ui.BrWarn, Ui.B(Color.FromArgb(0x1A, 0xE2, 0xA3, 0x3C)));
                tag.Margin = new Thickness(12, 0, 0, 0);
                tag.VerticalAlignment = VerticalAlignment.Center;
                tag.HorizontalAlignment = HorizontalAlignment.Left;
                Grid.SetColumn(tag, 4);
                g.Children.Add(tag);
            }

            row.Child = g;
            if (!locked)
            {
                row.MouseLeftButtonUp += (a, b) => toggle();
                row.MouseEnter += (a, b) => row.Background = Ui.BrPanel2;
                row.MouseLeave += (a, b) => row.Background = Ui.BrBg2;
            }
            return row;
        }

        private static string WindowOf(ShiftDay sh)
        {
            var o = InvMath.TimeOf(sh.OpenedAt);
            var c = InvMath.TimeOf(sh.ClosedAt);
            if (o.HasValue && c.HasValue) return o.Value.ToString("HH:mm") + " → " + c.Value.ToString("HH:mm");
            if (o.HasValue) return "من " + o.Value.ToString("HH:mm");
            if (c.HasValue) return "لـ " + c.Value.ToString("HH:mm");
            return "الوقت مش معروف";
        }

        private static void RenderStrip(Border strip, InventoryState s, string date, HashSet<string> sel)
        {
            var span = InvMath.Span(s, sel);
            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            string title;
            if (!span.Any) title = "من غير ورديات: الجرد بيغطي اليوم كله";
            else if (span.Shifts.Count == 1) title = "هيتحسب على وردية واحدة: " + span.Label;
            else if (span.Shifts.Count == 2) title = "هيتحسب على ورديتين: " + span.Label;
            else title = "هيتحسب على " + span.Shifts.Count + " ورديات: " + span.Label;

            var left = Ui.T(title, 12.5, Teal, true);
            g.Children.Add(left);

            if (span.Any)
            {
                var right = Ui.T("منصرف الورديات " + InvMath.Money(s, Consumption(s, date, span.Numbers)), 11.5, Ui.BrDim);
                Grid.SetColumn(right, 1);
                g.Children.Add(right);
            }
            strip.Child = g;
        }

        private static string TotalLine(InventoryState s, HashSet<string> sel)
        {
            var span = InvMath.Span(s, sel);
            return span.Window.Length == 0 ? "المتوقع محسوب على الورديات المختارة" : "المتوقع محسوب من " + span.Window;
        }

        /// <summary>Value of what those shifts consumed, from the sales movements already stored.</summary>
        private static double Consumption(InventoryState s, string date, HashSet<string> numbers)
        {
            double v = 0;
            foreach (var m in s.Movements)
            {
                if (m.Kind != "sale" || m.Date != date || string.IsNullOrEmpty(m.Shift)) continue;
                if (!numbers.Contains(m.Shift)) continue;
                var mm = InvMath.Material(s, m.MaterialId);
                v += Math.Abs(m.Qty) * (mm != null ? mm.Price : 0);
            }
            return InvMath.Round(v);
        }
    }
}
