using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media.Animation;
using System.Windows.Media;
using IMenu.Inventory.Core;

namespace IMenu.Inventory.App
{
    internal static class V
    {
        public static InventoryState S => AppState.State;

        /// <summary>Table header: the mockup's 13px label row over a single hairline.</summary>
        public static Grid Rows(params string[] headers)
        {
            return Rows(null, headers);
        }

        /// <summary>
        /// The same header row with real column widths: a zero takes the rest of the width, a positive
        /// number is that many pixels. A table of eight equal columns cuts the wide cells - the compound
        /// quantity and the two-field الفعلي need their own room - so the screens that carry numbers
        /// pass their widths here instead of taking an equal share each.
        /// </summary>
        public static Grid Rows(double[] widths, params string[] headers)
        {
            var g = new Grid();
            for (int c = 0; c < headers.Length; c++)
            {
                var w = widths != null && c < widths.Length ? widths[c] : 0;
                g.ColumnDefinitions.Add(w > 0
                    ? new ColumnDefinition { Width = new GridLength(w), MinWidth = w }
                    : new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star), MinWidth = MinStar });
            }
            g.MinWidth = TotalWidth(widths, headers.Length);
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            for (int i = 0; i < headers.Length; i++)
            {
                var t = Ui.T(headers[i], 12, Ui.Role("table header"), false, FontWeights.Medium);
                var host = new Border
                {
                    BorderBrush = Ui.BrHeadLine, BorderThickness = new Thickness(0, 0, 0, 1),
                    Padding = new Thickness(0, 0, 0, 9), Child = t
                };
                Grid.SetColumn(host, i);
                g.Children.Add(host);
            }
            return g;
        }

        /// <summary>The narrowest a flexible column may get before the table scrolls instead of cutting.</summary>
        private const double MinStar = 232;

        private static double TotalWidth(double[] widths, int count)
        {
            var total = MinStar;
            if (widths != null) for (int c = 0; c < count && c < widths.Length; c++) if (widths[c] > 0) total += widths[c];
            return total;
        }

        /// <summary>
        /// Holds a table that may be wider than the window: at his size nothing scrolls, and in a narrow
        /// window the table scrolls sideways rather than losing the right-hand end of a cell.
        /// </summary>
        public static UIElement Scroll(Grid table)
        {
            return new ScrollViewer
            {
                Content = table,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
                VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Focusable = false,
                Padding = new Thickness(0)
            };
        }

        public static void AddRow(Grid grid, int index, params UIElement[] cells)
        {
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            for (int i = 0; i < cells.Length; i++)
            {
                // same rule for buttons, chips and inputs: start edge (visual right in RTL) like the header
                var fe = cells[i] as FrameworkElement;
                if (fe != null && fe.HorizontalAlignment == HorizontalAlignment.Right) fe.HorizontalAlignment = HorizontalAlignment.Left;
                var host = new Border
                {
                    BorderBrush = Ui.BrLine,
                    BorderThickness = new Thickness(0, 0, 0, 1),
                    Padding = new Thickness(0, 6, 0, 6),
                    MinHeight = 46,
                    Child = cells[i]
                };
                host.MouseEnter += (a, e) => host.Background = Ui.BrPanel2;
                host.MouseLeave += (a, e) => host.Background = Brushes.Transparent;
                Grid.SetRow(host, index);
                Grid.SetColumn(host, i);
                grid.Children.Add(host);
            }
        }

        public static TextBlock Cell(string text, Brush brush = null, bool num = false, bool bold = false)
        {
            var t = num ? Ui.Num(text, 14, brush, bold) : Ui.T(text, 14, brush, bold);
            // Stretch: the cell starts at the same edge as its header. HorizontalAlignment.Right in an
            // RTL window is the visual LEFT, which pushed every value away from its label.
            t.HorizontalAlignment = HorizontalAlignment.Stretch;
            return t;
        }

        /// <summary>
        /// The same cell at 13px, for the count sheet: eight columns of compound quantities (21 كجم و500
        /// جرام) do not fit at 14, and a wrapped quantity reads worse than a slightly smaller one. It
        /// still wraps rather than cutting if a window is narrower than the table's own minimum.
        /// </summary>
        public static TextBlock CellS(string text, Brush brush = null, bool num = false, bool bold = false)
        {
            var t = num ? Ui.Num(text, 13, brush, bold) : Ui.T(text, 13, brush, bold);
            t.HorizontalAlignment = HorizontalAlignment.Stretch;
            return t;
        }
        /// <summary>Row of action buttons above a table.</summary>
        public static WrapPanel Bar(params UIElement[] items)
        {
            var p = new WrapPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 12) };
            foreach (var it in items)
            {
                var f = it as FrameworkElement;
                if (f != null) f.Margin = new Thickness(0, 0, 8, 8);
                p.Children.Add(it);
            }
            return p;
        }

        /// <summary>The one search field in the app, so every list filters the same way.</summary>
        public static SearchBox Search(string placeholder, string initial, double width = 300)
        {
            var box = new SearchBox(placeholder, width);
            box.Text = initial ?? "";
            return box;
        }

        /// <summary>Card header: the title and its count line on the right, the search field on the left.</summary>
        public static UIElement Head(string title, UIElement sub, SearchBox search)
        {
            var head = new Grid();
            head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var titles = new StackPanel();
            titles.Children.Add(Ui.T(title, 14, Ui.BrTxt, true));
            if (sub != null) titles.Children.Add(sub);
            head.Children.Add(titles);
            if (search != null)
            {
                search.VerticalAlignment = VerticalAlignment.Top;
                Grid.SetColumn(search, 1);
                head.Children.Add(search);
            }
            return head;
        }

        /// <summary>Same rule as the materials screen: name, kind, unit and section all answer the box.</summary>
        public static bool Hit(InventoryState s, Material m, string query)
        {
            if (query == null || query.Trim().Length == 0) return true;
            var text = m.Name + " " + (m.IsOperating ? "تشغيلية" : "أساسية") + " " + InvMath.UnitLabel(s, m) + " " + (m.Section ?? "");
            return InvMath.SearchHit(text, query);
        }

        public static TextBlock CountLine()
        {
            var t = Ui.T("", 12, Ui.Role("footer legend"));
            t.Margin = new Thickness(0, 4, 0, 8);
            return t;
        }

        public static Button RowButton(string kind, string label, RoutedEventHandler onClick)
        {
            var b = Icons.With(kind, label, false, onClick, true);
            b.HorizontalAlignment = HorizontalAlignment.Right;
            return b;
        }

        public static UIElement PrintCount(MainWindow win, StoreKind store, string date, bool blank, IList<string> shiftIds = null)
        {
            try
            {
                var pages = Printing.CountPages(AppState.State, store, date, blank, shiftIds);
                var name = (blank ? "ورقة جرد فاضية - " : "ورقة جرد - ") + date + " - " +
                           (store == StoreKind.Factory ? "المصنع" : "المطعم");
                var path = Printing.SavePdf(pages, name);
                AppState.Flash = "اتحفظ PDF في " + path;
            }
            catch (Exception ex)
            {
                AppState.Flash = "مش عارف أطلع الـ PDF: " + ex.Message;
            }
            win.Refresh();
            return null;
        }

        public static UIElement PrintCountToPrinter(MainWindow win, StoreKind store, string date, IList<string> shiftIds = null)
        {
            try
            {
                var pages = Printing.CountPages(AppState.State, store, date, false, shiftIds);
                if (Printing.PrintPages(win, pages, "جرد " + date))
                    AppState.Flash = "اتبعت للطابعة";
            }
            catch (Exception ex)
            {
                AppState.Flash = "الطباعة وقفت: " + ex.Message;
            }
            win.Refresh();
            return null;
        }
    }

    public class DashboardView
    {
        private readonly MainWindow _win;
        public DashboardView(MainWindow win) { _win = win; }

        private static string Pct(double now, double before, out Brush color, bool upIsGood)
        {
            color = Ui.BrMute;
            if (before <= 0) return "";
            var p = (now - before) / before * 100.0;
            var good = upIsGood ? p >= 0 : p <= 0;
            color = Math.Abs(p) < 0.5 ? Ui.BrMute : (good ? Ui.BrAcc : Ui.BrBad);
            return (p >= 0 ? "▲ " : "▼ ") + Math.Abs(Math.Round(p)) + "% عن امبارح";
        }

        private UIElement Kpi(string label, double value, Func<double, string> fmt, string foot, Brush footColor, Brush accent, int delay)
        {
            var stack = new StackPanel();
            stack.Children.Add(Ui.T(label, 11, Ui.BrMute));
            var v = Ui.T("", 24, accent ?? Ui.BrTxt, true);
            v.Margin = new Thickness(0, 6, 0, 2);
            stack.Children.Add(v);
            v.Text = fmt(value);
            stack.Children.Add(Ui.T(foot, 11, footColor ?? Ui.BrDim));
            var card = Ui.Card(stack);
            card.Margin = new Thickness(0, 0, 0, 0);
            return card;
        }

        public UIElement Build()
        {
            var s = V.S;
            var today = InvMath.Today();
            var yesterday = InvMath.ShiftDate(today, -1);
            var d = InvMath.Dashboard(s, today);
            var sales = InvMath.SalesDay(s, today);
            var ySales = InvMath.SalesDay(s, yesterday);
            var yc = InvMath.CountOf(s, StoreKind.Restaurant, yesterday);
            var root = new StackPanel();
            Func<double, string> money = x => InvMath.Money(s, x);
            Brush c1, c2, c3;
            var f1 = Pct(sales.Total, ySales.Total, out c1, true);
            var ratio = sales.Total > 0 ? Math.Round(d.Consumption / sales.Total * 100, 1) : 0;
            var yShort = yc == null ? 0 : Math.Abs(yc.Totals.Shortage);
            var f3 = d.CountedRestaurant ? (yc == null ? "من جرد المطعم" : Pct(Math.Abs(d.Shortage), yShort, out c3, false)) : "لسه ما اتعملش جرد";
            c3 = Ui.BrDim;
            if (d.CountedRestaurant && yc != null) Pct(Math.Abs(d.Shortage), yShort, out c3, false);

            var kpis = new UniformGrid { Columns = 4, Margin = new Thickness(0, 0, 0, 12) };
            var k1 = Kpi("مبيعات النهاردة", sales.Total, money, (f1 == "" ? "" : f1 + " • ") + sales.Count + " أوردر", f1 == "" ? Ui.BrDim : c1, Ui.BrAcc, 0);
            var k2 = Kpi("قيمة الاستهلاك", d.Consumption, money, (sales.Total > 0 ? ratio + "% من المبيعات" : "من وصفات المنتجات"), Ui.BrDim, null, 60);
            var k3 = Kpi("عجز النهاردة", Math.Abs(d.Shortage), money, f3, c3, d.Shortage != 0 ? Ui.BrBad : null, 120);
            var k4 = Kpi("هالك النهاردة", d.WasteValue, money, s.Movements.Count(m => m.Date == today && m.Kind == "waste") + " حركات", Ui.BrDim, Ui.BrWarn, 180);
            foreach (var kc in new[] { k1, k2, k3, k4 }) { ((FrameworkElement)kc).Margin = new Thickness(0, 0, 12, 0); kpis.Children.Add(kc); }
            root.Children.Add(kpis);

            // chart + top materials
            var mid = new Grid { Margin = new Thickness(0, 0, 0, 12) };
            mid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.6, GridUnitType.Star) });
            mid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var days = new List<string>();
            for (int i = 6; i >= 0; i--) days.Add(InvMath.ShiftDate(today, -i));
            var vals = days.Select(x => InvMath.SalesDay(s, x).Total).ToList();
            var chart = new StackPanel();
            chart.Children.Add(Ui.T("المبيعات آخر 7 أيام", 14, Ui.BrTxt, true));
            var cs = Ui.T("حسب اليوم", 11, Ui.BrMute);
            cs.Margin = new Thickness(0, 2, 0, 6);
            chart.Children.Add(cs);
            var max = Math.Max(1, vals.Max());
            var pts = new List<string>();
            for (int i = 0; i < 7; i++)
                pts.Add((i * 100.0 / 6).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) + "," +
                        (92 - vals[i] / max * 78).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture));
            var line = "M" + string.Join(" L", pts);
            var area = new System.Windows.Shapes.Path
            {
                Data = Geometry.Parse(line + " L100,100 L0,100 Z"),
                Fill = new LinearGradientBrush(Color.FromArgb(0x5A, Ui.Acc.R, Ui.Acc.G, Ui.Acc.B), Color.FromArgb(0, Ui.Acc.R, Ui.Acc.G, Ui.Acc.B), 90),
                Stretch = Stretch.Fill
            };
            var stroke = new System.Windows.Shapes.Path
            {
                Data = Geometry.Parse(line), Stroke = Ui.BrAcc, StrokeThickness = 2.5, StrokeLineJoin = PenLineJoin.Round,
                Stretch = Stretch.Fill, Fill = Brushes.Transparent
            };
            var plot = new Grid { Height = 150, FlowDirection = FlowDirection.LeftToRight };
            plot.Children.Add(area);
            plot.Children.Add(stroke);
            chart.Children.Add(plot);
            var labels = new UniformGrid { Columns = 7, FlowDirection = FlowDirection.LeftToRight, Margin = new Thickness(0, 6, 0, 0) };
            for (int i = 0; i < 7; i++)
            {
                var t = Ui.Num(DateTime.ParseExact(days[i], "yyyy-MM-dd", null).ToString("dd/MM"), 10, Ui.BrMute);
                t.TextAlignment = TextAlignment.Center;
                labels.Children.Add(t);
            }
            chart.Children.Add(labels);
            var chartCard = Ui.Card(chart);
            chartCard.Margin = new Thickness(0, 0, 12, 0);
            mid.Children.Add(chartCard);

            var top = new StackPanel();
            top.Children.Add(Ui.T("أكتر الخامات استهلاكاً النهاردة", 14, Ui.BrTxt, true));
            var cons = s.Movements.Where(m => m.Date == today && m.Kind == "sale")
                .GroupBy(m => m.MaterialId).Select(g => new { id = g.Key, qty = -g.Sum(x => x.Qty) })
                .Select(x => new { x.id, x.qty, val = x.qty * (InvMath.Material(s, x.id) != null ? InvMath.Material(s, x.id).Price : 0) })
                .OrderByDescending(x => x.val).Take(5).ToList();
            if (cons.Count == 0) { var e = Ui.T("مفيش استهلاك لسه — هيظهر أول ما تصل وردية من الكاشير", 12, Ui.BrMute); e.Margin = new Thickness(0, 10, 0, 0); top.Children.Add(e); }
            var topMax = cons.Count == 0 ? 1 : Math.Max(1, cons.Max(x => x.val));
            var palette = new[] { Ui.BrBad, Ui.BrWarn, Ui.BrAcc, Ui.BrAcc, Ui.BrInfo };
            int bi = 0;
            foreach (var c in cons)
            {
                var m = InvMath.Material(s, c.id);
                var row = new Grid { Margin = new Thickness(0, 10, 0, 0) };
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(70) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(90) });
                row.Children.Add(Ui.T(m != null ? m.Name : "", 12, Ui.BrDim));
                var track = new Grid { Margin = new Thickness(8, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center };
                track.Children.Add(new Border { Height = 8, CornerRadius = new CornerRadius(5), Background = Ui.BrPanel2 });
                var fill = new Border { Height = 8, CornerRadius = new CornerRadius(5), Background = palette[bi % palette.Length], HorizontalAlignment = HorizontalAlignment.Stretch };
                var host = new Grid { HorizontalAlignment = HorizontalAlignment.Right };
                var wrap = new Grid();
                wrap.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Math.Max(0.02, c.val / topMax), GridUnitType.Star) });
                wrap.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Math.Max(0.0001, 1 - c.val / topMax), GridUnitType.Star) });
                wrap.Children.Add(fill);
                track.Children.Add(wrap);
                Grid.SetColumn(track, 1);
                row.Children.Add(track);
                var vv = Ui.Num(InvMath.FmtNum(c.val), 12, Ui.BrTxt, true);
                Grid.SetColumn(vv, 2);
                row.Children.Add(vv);
                top.Children.Add(row);
                bi++;
            }
            var topCard = Ui.Card(top);
            Grid.SetColumn(topCard, 1);
            mid.Children.Add(topCard);
            root.Children.Add(mid);

            // shifts of today
            var shifts = s.Shifts.Values.Where(x => x.Date == today).OrderByDescending(x => x.ClosedAt).ToList();
            var sg = V.Rows("الوردية", "الكاشير", "أوردرات", "المبيعات", "الاستهلاك", "وصلت");
            int k = 1;
            foreach (var sh in shifts)
            {
                var cv = s.Movements.Where(m => m.Shift == sh.ShiftNumber && m.Kind == "sale")
                    .Sum(m => { var mm = InvMath.Material(s, m.MaterialId); return Math.Abs(m.Qty) * (mm != null ? mm.Price : 0); });
                V.AddRow(sg, k++, V.Cell("#" + sh.ShiftNumber, Ui.BrAcc, true, true), V.Cell(string.IsNullOrEmpty(sh.Cashier) ? "—" : sh.Cashier),
                    V.Cell(sh.OrdersCount.ToString(), null, true), V.Cell(InvMath.FmtNum(sh.SalesTotal), null, true),
                    V.Cell(InvMath.FmtNum(cv), null, true), V.Cell(sh.ReceivedAt.ToString("HH:mm"), Ui.BrMute, true));
            }
            var shiftStack = new StackPanel();
            var st = Ui.T("الورديات المقفولة النهاردة", 14, Ui.BrTxt, true);
            st.Margin = new Thickness(0, 0, 0, 8);
            shiftStack.Children.Add(st);
            if (shifts.Count == 0) shiftStack.Children.Add(Ui.T("لسه مفيش وردية اتقفلت وجت من الكاشير", 13, Ui.BrMute));
            else shiftStack.Children.Add(sg);
            var shiftCard = Ui.Card(shiftStack);
            root.Children.Add(shiftCard);

            // stores + alerts: one grid, so the two halves share their rows. Two stacks side by side
            // drifted apart as soon as one row grew, and the figures never sat on a shared line. Every
            // row is one line (no wrapping, ellipsis instead), both sides have the same number of rows,
            // and each value sits in a fixed-width column so a longer number cannot push its label.
            var low = new Grid();
            low.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            low.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(ValueColumn) });
            low.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(32) });
            low.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            low.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(ValueColumn) });
            var storeRows = StoreCard.StoreLines(s);
            var alertRows = StoreCard.AlertLines(s);
            var heads = new[] { Ui.T("المخازن", 14, Ui.BrTxt, true), Ui.T("تنبيهات", 14, Ui.BrTxt, true) };
            for (int h = 0; h < 2; h++)
            {
                heads[h].Margin = new Thickness(0, 0, 0, 2);
                Grid.SetColumn(heads[h], h == 0 ? 0 : 3);
                low.Children.Add(heads[h]);
            }
            low.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            for (int i = 0; i < StoreCard.RowCount(s); i++)
            {
                low.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                if (i < storeRows.Count)
                {
                    var lb = CardLabel(storeRows[i].Label); Grid.SetRow(lb, i + 1); Grid.SetColumn(lb, 0); low.Children.Add(lb);
                    var v = CardValue(storeRows[i], Ui.BrTxt); Grid.SetRow(v, i + 1); Grid.SetColumn(v, 1); low.Children.Add(v);
                }
                if (i < alertRows.Count)
                {
                    var lb = CardLabel(alertRows[i].Label); Grid.SetRow(lb, i + 1); Grid.SetColumn(lb, 3); low.Children.Add(lb);
                    if (alertRows[i].Value.Length > 0)
                    {
                        var v = CardValue(alertRows[i], BrushFor(alertRows[i].Level));
                        Grid.SetRow(v, i + 1); Grid.SetColumn(v, 4); low.Children.Add(v);
                    }
                }
            }
            root.Children.Add(Ui.Card(low));

            var quick = V.Bar(
                Icons.With("cart", "تحديث من الكاشير", false, (a, b) => { Entry.PullFromCashier(_win); _win.Refresh(); }),
                Icons.With("transfer", "تحويل للمطعم", false, (a, b) => { if (Entry.Transfer(_win)) _win.Refresh(); }),
                Icons.With("box", "توريد للمصنع", false, (a, b) => { if (Entry.Supply(_win)) _win.Refresh(); }),
                Icons.With("waste", "تسجيل هالك", false, (a, b) => { if (Entry.Waste(_win, StoreKind.Restaurant)) _win.Refresh(); }));
            quick.Margin = new Thickness(0, 14, 0, 0);
            root.Children.Add(quick);
            return root;
        }

        /// <summary>Width of a figure column: wide enough for a real number, fixed so it never moves a label.</summary>
        private const double ValueColumn = 132;

        private static Brush BrushFor(string level)
        {
            switch (level)
            {
                case "warn": return Ui.BrWarn;
                case "bad": return Ui.BrBad;
                case "mute": return Ui.BrMute;
                default: return Ui.BrTxt;
            }
        }

        /// <summary>One line, never wrapped: a long name ends in an ellipsis instead of pushing the row.</summary>
        private static TextBlock CardLabel(string text)
        {
            var t = Ui.T(text, 13, Ui.BrDim);
            t.TextWrapping = TextWrapping.NoWrap;
            t.TextTrimming = TextTrimming.CharacterEllipsis;
            t.VerticalAlignment = VerticalAlignment.Center;
            t.Margin = new Thickness(0, 7, 0, 0);
            return t;
        }

        /// <summary>The figure for one row: the number font for a quantity or an amount, right-aligned in
        /// its fixed column so it sits against its label and lines up with the figures above and below.</summary>
        private static TextBlock CardValue(StoreCard.Row row, Brush brush)
        {
            var t = row.IsQuantity ? Ui.Num(row.Value, 13, brush, true) : Ui.T(row.Value, 13, brush);
            t.TextWrapping = TextWrapping.NoWrap;
            t.TextTrimming = TextTrimming.CharacterEllipsis;
            t.TextAlignment = TextAlignment.Right;
            t.VerticalAlignment = VerticalAlignment.Center;
            t.Margin = new Thickness(0, 7, 0, 0);
            return t;
        }

    }

    public class DailyCountView
    {
        private readonly MainWindow _win;
        // The screen is rebuilt on every refresh, so the store, the day and the chosen shifts live
        // outside it: they belong to the person counting, not to the control tree.
        private static StoreKind _store = StoreKind.Restaurant;
        private static string _date = "";
        private static List<string> _shifts = new List<string>();
        /// <summary>What was typed but not saved yet: picking different shifts must not wipe the counted numbers.</summary>
        private static readonly Dictionary<string, string> _typed = new Dictionary<string, string>();
        /// <summary>The box on the counting table; kept outside the rebuild like the rest of the screen state.</summary>
        private static string _q = "";
        /// <summary>
        /// The sheet's columns. The name takes the rest; every number column is as wide as the words it
        /// prints (21 كجم و500 جرام), and الفعلي gets the compact field plus its unit word, so جرام is
        /// never the thing that falls off the edge.
        /// </summary>
        private static readonly double[] CountCols = { 0, 126, 126, 134, 78, 126, 186, 70 };
        private readonly TextBlock _notice = Ui.T("", 12, Ui.BrBad);

        public DailyCountView(MainWindow win) { _win = win; }

        public UIElement Build()
        {
            var s = V.S;
            var today = InvMath.Today();
            if (_date != today) { _date = today; _shifts = new List<string>(); _typed.Clear(); }
            var root = new StackPanel();

            var bar = V.Bar(
                Ui.Btn(_store == StoreKind.Restaurant ? "المطعم" : "المصنع", true, (a, b) =>
                {
                    _store = _store == StoreKind.Restaurant ? StoreKind.Factory : StoreKind.Restaurant;
                    _shifts = new List<string>();
                    _typed.Clear();
                    _win.Refresh();
                }),
                Icons.With("save", "حفظ الجرد", true, (a, b) => SaveCount()),
                ShiftButton(s),
                Icons.With("waste", "تسجيل هالك", false, (a, b) =>
                {
                    if (Entry.Waste(_win, _store)) _win.Refresh();
                }),
                Icons.With("pdf", "طباعة PDF", false, (a, b) => V.PrintCount(_win, _store, _date, false, _shifts)),
                Icons.With("print", "طابعة", false, (a, b) => V.PrintCountToPrinter(_win, _store, _date, _shifts)),
                Icons.With("edit", "ورقة جرد فاضية", false, (a, b) => V.PrintCount(_win, _store, _date, true, _shifts)));
            root.Children.Add(bar);
            root.Children.Add(_notice);

            if (InvMath.Live(s).Count == 0)
            {
                root.Children.Add(Ui.Card(Ui.T("لسه مفيش خامات — ضيف الخامات الأول من شاشة الخامات والوحدات", 13, Ui.BrMute)));
                return root;
            }

            var saved = InvMath.CountFor(s, _store, _date, _shifts);
            // the phone's stocktake fills الفعلي: the sheet he opens already holds what he counted on it
            var phone = PhoneDayFor(s, _date, saved);
            var lines = InvMath.StocktakeLines(s, _store, _date, _shifts, saved == null ? null : saved.Id,
                                               phone == null ? null : phone.PhoneRows);
            var host = new StackPanel();
            var count = V.CountLine();
            Action render = () =>
            {
                host.Children.Clear();
                var hits = lines.Where(l => InvMath.SearchHit(l.Name + " " + l.UnitLabel, _q)).ToList();
                count.Text = _q.Trim().Length == 0
                    ? lines.Count + " خامة في الجرد"
                    : hits.Count + " من " + lines.Count + " خامة";
                if (hits.Count == 0)
                {
                    host.Children.Add(Ui.T("مفيش خامة بالاسم ده — جرّب جزء من الاسم أو اسم الوحدة", 13, Ui.BrMute));
                    return;
                }
                var grid = V.Rows(CountCols, "الخامة", "افتتاحي", "وارد", "منصرف", "هالك", "المتوقع", "الفعلي", "الفرق");
                int i = 1;
                foreach (var l in hits)
                {
                    // Every number on this sheet is the compound form he reads: 21 كجم + 500 جرام, and a
                    // whole number for a unit that cannot be split. الفعلي is the same approved field the
                    // entry screens use, so it takes كجم and جرام and refuses a fraction on a piece.
                    var u = InvMath.UnitOfMaterial(s, l.MaterialId);
                    var box = new QtyBox { Compact = true };
                    box.SetUnit(u);
                    var prior = saved?.Lines.FirstOrDefault(x => x.MaterialId == l.MaterialId);
                    string typed;
                    _typed.TryGetValue(l.MaterialId, out typed);
                    // one place decides what الفعلي holds: what he typed, else the phone's العد, else the
                    // number of a saved count. It reads the phone's own row too, so a day whose two maps
                    // disagree can never show the count in المتوقع and an empty field beside it.
                    var fill = SheetFill.For(l, phone, typed, prior != null && prior.Actual.HasValue ? prior.Actual : (double?)null);
                    if (fill.Has) box.SetValue(fill.Value);
                    var diffCell = V.Cell("—", Ui.BrMute, false);
                    Action sync = () =>
                    {
                        _typed[l.MaterialId] = box.Text;
                        var diff = SheetFill.Diff(l, box.Value);
                        if (diff.HasValue)
                        {
                            diffCell.Text = Qty.FormatRtl(diff.Value, u);
                            diffCell.Foreground = diff.Value < 0 ? Ui.BrBad : diff.Value > 0 ? Ui.BrAcc : Ui.BrMute;
                        }
                        else { diffCell.Text = "—"; diffCell.Foreground = Ui.BrMute; }
                    };
                    box.Changed += (a, b) => sync();
                    V.AddRow(grid, i++,
                        V.CellS(l.Name, null, false, true),
                        V.CellS(Qty.FormatRtl(l.Opening, u), null, false),
                        V.CellS(l.Ins != 0 ? Qty.FormatRtl(l.Ins, u) : "—", Ui.BrAcc, false),
                        V.CellS(l.Outs != 0 ? Qty.FormatRtl(-l.Outs, u) : "—", l.Outs < 0 ? Ui.BrAcc : Ui.BrBad, false),
                        V.CellS(l.Waste != 0 ? Qty.FormatRtl(-l.Waste, u) : "—", Ui.BrWarn, false),
                        V.CellS(Qty.FormatRtl(l.Expected, u), null, false, true),
                        box,
                        diffCell);
                    sync();
                }
                host.Children.Add(V.Scroll(grid));
            };
            var search = V.Search("ابحث باسم الخامة أو الوحدة", _q);
            search.Changed += (a, b) => { _q = search.Text; render(); };
            render();

            var titles = new StackPanel();
            var span = InvMath.Span(s, _shifts);
            if (span.Any)
            {
                var sub = Ui.T(ShiftLine(s, span), 12, Ui.BrDim);
                sub.Margin = new Thickness(0, 4, 0, 0);
                titles.Children.Add(sub);
            }
            titles.Children.Add(count);
            var card = new StackPanel();
            card.Children.Add(V.Head("جرد " + (_store == StoreKind.Restaurant ? "المطعم" : "المصنع") + " — " + _date, titles, search));
            card.Children.Add(host);
            root.Children.Add(Ui.Card(card));

            var received = ReceivedPanel(s, _date);
            if (received != null) root.Children.Add(received);
            return root;
        }

        /// <summary>The day as it arrived from the phone: stored beside our own data, never merged into it.</summary>
        private UIElement ReceivedPanel(InventoryState s, string date)
        {
            var days = new List<ReceivedDay>();
            foreach (var kv in s.Received)
                if (kv.Value.Date == date) days.Add(kv.Value);
            if (days.Count == 0) return null;

            var stack = new StackPanel();
            stack.Children.Add(Ui.T("جاي من الموبايل", 14, Ui.BrTxt, true));
            foreach (var day in days)
            {
                var line = Ui.T("شيفت " + (string.IsNullOrEmpty(day.Shift) ? "—" : day.Shift) +
                                " • " + day.RowsCount + " بند (" + day.QtyRows + " بمقاس)" +
                                " • وصل " + day.ReceivedAt.ToString("dd/MM HH:mm") +
                                " • " + (day.Source == "bluetooth" ? "بلوتوث" : "واي فاي") +
                                " • نسخة " + day.Rev, 12, Ui.BrDim);
                line.Margin = new Thickness(0, 4, 0, 8);
                stack.Children.Add(line);

                var grid = V.Rows("الخامة", "العد", "وارد", "هالك", "قبل", "الفرق");
                int i = 1;
                foreach (var row in day.Rows)
                {
                    // counted - expected, the same sign as every other الفرق in the app: a shortage is
                    // negative and red. The phone's own Diff is the other way round, so it is not drawn.
                    var shown = DailyReport.Show(row);
                    var gap = shown.Sold.HasValue ? -shown.Sold.Value : (double?)null;
                    V.AddRow(grid, i++,
                        V.Cell(row.Name, null, false, true),
                        // every quantity in his own compound form, no decimal point anywhere, rounded once
                        // so the row adds up on screen exactly as it does on the printed page
                        V.Cell(DailyReport.Num(shown, shown.Counted), null, true),
                        V.Cell(shown.Added.HasValue && shown.Added.Value != 0 ? DailyReport.Num(shown, shown.Added) : "—", Ui.BrAcc, true),
                        V.Cell(shown.Waste.HasValue && shown.Waste.Value != 0 ? DailyReport.Num(shown, shown.Waste) : "—", Ui.BrWarn, true),
                        V.Cell(DailyReport.Num(shown, shown.Opening), null, true),
                        V.Cell(gap.HasValue && gap.Value != 0 ? DailyReport.Num(shown, gap) : "—",
                               gap.HasValue && gap.Value < 0 ? Ui.BrBad : gap.HasValue && gap.Value > 0 ? Ui.BrAcc : Ui.BrMute, true));
                }
                stack.Children.Add(grid);
                if (!string.IsNullOrEmpty(day.Notes)) stack.Children.Add(Ui.T(day.Notes, 12, Ui.BrMute));
                var reportActions = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 8, 0, 0) };
                reportActions.Children.Add(Icons.With("pdf", "تقرير اليوم PDF", false, (a, b) => PrintDaily(day, true), true));
                reportActions.Children.Add(Icons.With("print", "طباعة التقرير", false, (a, b) => PrintDaily(day, false), true));
                stack.Children.Add(reportActions);
            }
            var card = Ui.Card(stack);
            card.Margin = new Thickness(0, 12, 0, 0);
            return card;
        }

        /// <summary>
        /// The phone's day for this date, when its numbers are the freshest thing we have. The phone
        /// counts the restaurant's kitchen, so its rows fill that sheet and leave the factory's alone.
        /// A count saved on this machine after the sync landed keeps its own numbers; anything older
        /// gives way to the phone. Nothing is written to the count until he presses حفظ الجرد.
        /// </summary>
        private ReceivedDay PhoneDayFor(InventoryState s, string date, CountDay saved)
        {
            if (_store != StoreKind.Restaurant) return null;
            var day = InvMath.PhoneDay(s, date);
            if (day == null) return null;
            if (day.Actuals == null || day.Actuals.Count == 0)
            {
                // a day that arrived before the sheet could read it: match it to materials now
                var r = PhoneAdopt.Apply(s, day);
                if (r.Created > 0 || r.Reactivated > 0) AppState.Save();
            }
            else if (PhoneAdopt.Repair(s, day) > 0)
            {
                // rows the phone counted but the map lost: الفعلي fills from them again, and the file heals
                AppState.Save();
            }
            if (saved != null && saved.SavedAt >= day.ReceivedAt) return null;
            return day;
        }

        /// <summary>
        /// The daily report, as a PDF in Downloads or straight to the printer. It is the phone's day
        /// printed the way the app says things, so the sheet and the screen cannot disagree about what
        /// a shortage is: المبيع is negative for a shortage, red, and there is no زيادة column.
        /// </summary>
        private void PrintDaily(ReceivedDay day, bool toFile)
        {
            try
            {
                var pages = Printing.DailyReportPages(AppState.State, day, _store);
                if (toFile)
                {
                    var path = Printing.SavePdf(pages, "تقرير الجرد اليومي - " + day.Date);
                    AppState.Flash = "اتحفظ PDF في " + path;
                }
                else if (Printing.PrintPages(_win, pages, "تقرير جرد " + day.Date))
                {
                    AppState.Flash = "اتبعت للطابعة";
                }
            }
            catch (Exception ex)
            {
                AppState.Flash = "مش عارف أطلع التقرير: " + ex.Message;
            }
            _win.Refresh();
        }

        private void SaveCount()
        {
            // _typed holds every row he typed, including the ones a search has hidden: filtering must
            // never drop a counted material out of the save.
            var actuals = new Dictionary<string, double?>();
            foreach (var kv in _typed)
            {
                double v;
                if (Qty.TryNum(kv.Value, out v)) actuals[kv.Key] = v;
            }
            if (actuals.Count == 0)
            {
                _notice.Text = "اكتب الفعلي لخامة واحدة على الأقل";
                _notice.Foreground = Ui.BrBad;
                return;
            }
            var day = InvMath.SaveCount(V.S, _store, _date, actuals, _shifts, "");
            AppState.Save();
            _typed.Clear();
            var span = InvMath.Span(V.S, _shifts);
            AppState.Flash = "اتحفظ الجرد" + (span.Any ? " على ورديات " + span.Label : "") + " — عجز " +
                             InvMath.Money(V.S, Math.Abs(day.Totals.Shortage)) +
                             " وزيادة " + InvMath.Money(V.S, day.Totals.Surplus);
            _win.Refresh();
        }

        /// <summary>The shifts button: "الورديات: #12 + #13", or a plain day when nothing is picked.</summary>
        private Button ShiftButton(InventoryState s)
        {
            var span = InvMath.Span(s, _shifts);
            var teal = Ui.BrAcc;
            var b = Ui.Btn("", false, (a, c) =>
            {
                var picked = ShiftPickerDialog.Show(_win, _store, _date, _shifts);
                if (picked == null) return;
                _shifts = picked;
                _win.Refresh();
            });
            b.Background = Ui.BrAccSoft;
            b.BorderBrush = Ui.BrAccLine;
            var row = new StackPanel { Orientation = Orientation.Horizontal };
            row.Children.Add(Icons.Icon("calendar", 15, span.Any ? teal : Ui.BrAcc));
            var t = Ui.T(span.Any ? "الورديات: " + span.Label : "الورديات: يوم كامل", 13, span.Any ? teal : Ui.BrAcc, true);
            t.Margin = new Thickness(6, 0, 0, 0);
            row.Children.Add(t);
            b.Content = row;
            return b;
        }

        /// <summary>"الورديات: #12 من 08:00 لـ 14:58 + #13 من 15:00 لـ 22:40 — 55 أوردر، 7,030 ج.م"</summary>
        private static string ShiftLine(InventoryState s, InvMath.ShiftSpan span)
        {
            var parts = new List<string>();
            foreach (var sh in span.Shifts)
            {
                var o = InvMath.TimeOf(sh.OpenedAt);
                var c = InvMath.TimeOf(sh.ClosedAt);
                var num = "#" + (string.IsNullOrEmpty(sh.ShiftNumber) ? sh.ShiftId : sh.ShiftNumber);
                if (o.HasValue && c.HasValue) parts.Add(num + " من " + o.Value.ToString("HH:mm") + " لـ " + c.Value.ToString("HH:mm"));
                else parts.Add(num);
            }
            var text = "الورديات: " + string.Join(" + ", parts);
            var orders = span.Shifts.Sum(x => x.OrdersCount);
            var sales = InvMath.Round2(span.Shifts.Sum(x => x.SalesTotal));
            if (orders > 0 || sales > 0) text += " — " + orders + " أوردر، " + InvMath.Money(s, sales);
            return text;
        }
    }

    public class FactoryView
    {
        private readonly MainWindow _win;
        private static string _q = "";
        public FactoryView(MainWindow win) { _win = win; }

        public UIElement Build()
        {
            var s = V.S;
            var root = new StackPanel();

            root.Children.Add(V.Bar(
                Icons.With("box", "توريد جديد", true, (a, b) => { if (Entry.Supply(_win)) _win.Refresh(); }),
                Icons.With("recipe", "تشغيل وصفة تحضير", false, (a, b) => { if (Entry.RunPrepPicker(_win)) _win.Refresh(); }),
                Icons.With("transfer", "تحويل للمطعم", false, (a, b) => { if (Entry.Transfer(_win)) _win.Refresh(); }),
                Icons.With("waste", "تسجيل هالك", false, (a, b) => { if (Entry.Waste(_win, StoreKind.Factory)) _win.Refresh(); })));

            var host = new StackPanel();
            var count = V.CountLine();
            Action render = () =>
            {
                host.Children.Clear();
                var hits = s.Materials.Where(m => m != null && !m.Deleted && V.Hit(s, m, _q)).ToList();
                count.Text = _q.Trim().Length == 0
                    ? InvMath.Live(s).Count + " خامة في المصنع"
                    : hits.Count + " من " + InvMath.Live(s).Count + " خامة";
                if (hits.Count == 0)
                {
                    host.Children.Add(Ui.T("مفيش خامة بالاسم ده — جرّب جزء من الاسم أو اسم الوحدة", 13, Ui.BrMute));
                    return;
                }
                var grid = V.Rows("الخامة", "النوع", "الرصيد", "السعر", "القيمة");
                int i = 1;
                foreach (var m in hits)
                {
                    var b = InvMath.Balance(s, m.Id, StoreKind.Factory);
                    V.AddRow(grid, i++,
                        V.Cell(m.Name, null, false, true),
                        V.Cell(m.IsOperating ? "تشغيلية" : "أساسية", m.IsOperating ? Ui.BrAcc : Ui.BrDim),
                        V.Cell(InvMath.FmtQty(s, m, b), null, true),
                        V.Cell(InvMath.FmtNum(m.Price), null, true),
                        V.Cell(InvMath.Money(s, b * m.Price), null, true));
                }
                host.Children.Add(grid);
            };
            var search = V.Search("ابحث بالاسم أو الوحدة أو النوع", _q);
            search.Changed += (a, b) => { _q = search.Text; render(); };
            render();
            var card = new StackPanel();
            card.Children.Add(V.Head("أرصدة المصنع", count, search));
            card.Children.Add(host);
            root.Children.Add(Ui.Card(card));

            var supplies = s.Movements.Where(m => m.Kind == "supply").OrderByDescending(m => m.Ts).Take(10).ToList();
            if (supplies.Count > 0)
            {
                var g2 = V.Rows("التاريخ", "الخامة", "الكمية", "المورد");
                int j = 1;
                foreach (var mv in supplies)
                {
                    var m = InvMath.Material(s, mv.MaterialId);
                    V.AddRow(g2, j++, V.Cell(mv.Date), V.Cell(m != null ? m.Name : "", null, false, true),
                        V.Cell("+" + InvMath.FmtQty(s, m, mv.Qty), Ui.BrAcc, true), V.Cell(string.IsNullOrEmpty(mv.Reason) ? "—" : mv.Reason));
                }
                var c2 = new StackPanel();
                var t2 = Ui.T("آخر التوريدات", 14, Ui.BrTxt, true);
                t2.Margin = new Thickness(0, 0, 0, 6);
                c2.Children.Add(t2);
                c2.Children.Add(g2);
                var card2 = Ui.Card(c2);
                card2.Margin = new Thickness(0, 12, 0, 0);
                root.Children.Add(card2);
            }
            return root;
        }
    }

    /// <summary>
    /// The screen the approved mockup draws: a 120px summary strip, the الكل/تحت الحد/رصيد صفر tabs,
    /// and rows that carry both store balances, the row value and the alert track.
    /// </summary>
    public class MaterialsView
    {
        private readonly MainWindow _win;
        /// <summary>Kept outside the screen so the filter survives the rebuild after a save.</summary>
        private static string _query = "";
        private static string _tab = "all";

        public MaterialsView(MainWindow win) { _win = win; }

        public UIElement Build()
        {
            var s = V.S;
            var root = new StackPanel();

            root.Children.Add(SummaryBand(s));

            var tableHost = new StackPanel();
            // the محذوفة list lives under the table and is rebuilt with it: a safety net for a wrong
            // delete, not a second home for materials - it is empty and invisible until something is deleted
            var deletedHost = new StackPanel();
            Action render = () =>
            {
                tableHost.Children.Clear();
                var hits = MaterialFilter.Apply(s, s.Materials, _tab, _query);
                PaintTabs(s);
                if (hits.Count == 0)
                {
                    var empty = Ui.T(_query.Trim().Length == 0
                        ? (_tab == MaterialFilter.Low ? "مفيش خامة تحت حد التنبيه دلوقتي" : "مفيش خامة برصيد صفر دلوقتي")
                        : "مفيش خامة بالاسم ده — جرّب جزء من الاسم أو اسم الوحدة", 13, Ui.Role("footer legend"));
                    empty.Margin = new Thickness(0, 18, 0, 18);
                    tableHost.Children.Add(empty);
                }
                else
                {
                    tableHost.Children.Add(TableHead());
                    int i = 0;
                    foreach (var m in hits) tableHost.Children.Add(Row(s, m, i++));
                }
                var foot = Ui.T("عرض " + hits.Count + " من " + InvMath.Live(s).Count + " خامة · العلامة في الشريط هي حد التنبيه", 13, Ui.Role("footer legend"));
                foot.Margin = new Thickness(0, 16, 0, 0);
                foot.TextAlignment = TextAlignment.Left;
                tableHost.Children.Add(foot);
                PaintDeleted(deletedHost);
            };

            var search = new SearchBox("ابحث باسم الخامة", 320);
            search.Text = _query;
            search.Changed += (a, b) => { _query = search.Text; render(); };

            var tabs = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            tabs.Children.Add(Tab(MaterialFilter.All, render));
            tabs.Children.Add(Tab(MaterialFilter.Low, render));
            tabs.Children.Add(Tab(MaterialFilter.Zero, render));

            var tools = new Grid { Height = 44, Margin = new Thickness(0, 24, 0, 0) };
            tools.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            tools.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            tools.Children.Add(search);
            search.VerticalAlignment = VerticalAlignment.Center;
            search.HorizontalAlignment = HorizontalAlignment.Right;
            Grid.SetColumn(tabs, 1);
            tools.Children.Add(tabs);
            root.Children.Add(tools);

            var actions = V.Bar(
                Icons.With("plus", "خامة جديدة", true, (a, b) => { if (Entry.Material(_win, null)) _win.Refresh(); }),
                Icons.With("unit", "الوحدات", false, (a, b) =>
                {
                    string picked;
                    UnitPickerDialog.Show(_win, null, out picked);
                    _win.Refresh();
                }));
            actions.Margin = new Thickness(0, 20, 0, 0);
            root.Children.Add(actions);

            render();
            root.Children.Add(tableHost);
            root.Children.Add(deletedHost);
            return root;
        }

        /// <summary>
        /// The محذوفة card: every deleted material with the way back. Nothing is drawn while there is
        /// nothing deleted, so the screen looks exactly as approved on a normal day.
        /// </summary>
        private void PaintDeleted(StackPanel host)
        {
            host.Children.Clear();
            var gone = InvMath.Deleted(V.S);
            if (gone.Count == 0) return;

            var card = new StackPanel();
            var head = new Grid();
            head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var titles = new StackPanel();
            var t = Ui.T("محذوفة", 15, Ui.BrTxt, true);
            titles.Children.Add(t);
            var sub = Ui.T("مش في الشيت ومش في أي إجمالي · رجّعها لو اتحذفت بالغلط", 12, Ui.BrMute);
            sub.Margin = new Thickness(0, 4, 0, 0);
            titles.Children.Add(sub);
            head.Children.Add(titles);
            var count = Ui.Num(gone.Count.ToString(), 15, Ui.BrMute, false);
            count.VerticalAlignment = VerticalAlignment.Top;
            Grid.SetColumn(count, 1);
            head.Children.Add(count);
            card.Children.Add(head);

            foreach (var m in gone)
            {
                var row = new Grid { Margin = new Thickness(0, 14, 0, 0) };
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                var names = new StackPanel();
                names.Children.Add(Ui.T(m.Name ?? "", 14, Ui.BrDim, true));
                var bits = new List<string>();
                if (!string.IsNullOrWhiteSpace(m.Section)) bits.Add(m.Section);
                var unit = InvMath.UnitLabel(V.S, m);
                if (!string.IsNullOrWhiteSpace(unit)) bits.Add(unit);
                if (bits.Count > 0)
                {
                    var line = Ui.T(string.Join(" · ", bits.ToArray()), 12, Ui.BrMute);
                    line.Margin = new Thickness(0, 3, 0, 0);
                    names.Children.Add(line);
                }
                row.Children.Add(names);
                var back = Icons.With("restore", "رجّع", false, (a, b) =>
                {
                    var r = MaterialAdmin.Restore(AppState.State, m.Id);
                    if (!r.Ok) { AppState.Flash = string.IsNullOrEmpty(r.Refused) ? "مش عارف أرجّع الخامة" : r.Refused; return; }
                    AppState.Save();
                    AppState.Flash = "رجعت خامة " + r.Name;
                    _win.Refresh();
                }, true);
                back.VerticalAlignment = VerticalAlignment.Center;
                Grid.SetColumn(back, 1);
                row.Children.Add(back);
                card.Children.Add(row);
            }

            var box = Ui.Card(card);
            box.Margin = new Thickness(0, 18, 0, 0);
            host.Children.Add(box);
        }

        // ------------------------------------------------------------------ summary strip
        private static UIElement SummaryBand(InventoryState s)
        {
            // the strip never clips its own sub-labels: it is a minimum, not a fixed height
            var band = new Grid { MinHeight = 120 };
            band.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.4, GridUnitType.Star) });
            band.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            band.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var total = new StackPanel { Margin = new Thickness(0, 16, 0, 0) };
            total.Children.Add(StripLabel("قيمة المخزون كله"));
            total.Children.Add(MoneyFigure(StockSummary.TotalText(s), Ui.Role("figure")));
            total.Children.Add(SplitBar(StockSummary.TotalValue(s) - StockSummary.FactoryValue(s), StockSummary.FactoryValue(s)));
            band.Children.Add(total);

            var factory = Block("قيمة مخزن المصنع", StockSummary.FactoryText(s), Ui.Role("figure factory"),
                StockSummary.FactoryNote(s));
            Grid.SetColumn(factory, 1);
            band.Children.Add(factory);

            var low = CountBlock("خامات تحت حد التنبيه", StockSummary.LowText(s), Ui.Role("figure alert"),
                StockSummary.LowNote(s), Ui.Role("alert row name"));
            Grid.SetColumn(low, 2);
            band.Children.Add(low);

            var line = new Border { BorderBrush = Ui.BrLine, BorderThickness = new Thickness(0, 0, 0, 1), Child = band };
            var top = new Border { BorderBrush = Ui.BrHeadLine, BorderThickness = new Thickness(0, 1, 0, 0), Child = line, Margin = new Thickness(0, 24, 0, 0) };
            return top;
        }

        /// <summary>A money figure: the number and the currency, as the export draws it.</summary>
        private static UIElement Block(string label, string figure, Brush figureBrush, string note, Brush labelBrush = null)
        {
            return Block(label, MoneyFigure(figure, figureBrush), note, labelBrush);
        }

        private static UIElement Block(string label, UIElement figure, string note, Brush labelBrush = null)
        {
            var p = new StackPanel { Margin = new Thickness(20, 16, 20, 16) };
            p.Children.Add(StripLabel(label, labelBrush));
            p.Children.Add(figure);
            if (!string.IsNullOrEmpty(note)) p.Children.Add(Note(note));
            return new Border { BorderBrush = Ui.BrLine, BorderThickness = new Thickness(0, 0, 1, 0), Child = p };
        }

        /// <summary>A strip label: one line, never wrapped into the card's bottom edge.</summary>
        private static TextBlock StripLabel(string text, Brush brush = null)
        {
            var t = Ui.T(text, 13, brush ?? Ui.Role("page description"));
            t.TextWrapping = TextWrapping.NoWrap;
            t.TextTrimming = TextTrimming.CharacterEllipsis;
            return t;
        }

        /// <summary>The line under a figure: one line, small, trimmed with an ellipsis when the
        /// window is narrow rather than wrapping down past the card edge.</summary>
        private static TextBlock Note(string text)
        {
            var t = Ui.T(text, 12, Ui.Role("page description"));
            t.TextWrapping = TextWrapping.NoWrap;
            t.TextTrimming = TextTrimming.CharacterEllipsis;
            t.Margin = new Thickness(0, 10, 0, 0);
            return t;
        }

        /// <summary>A count figure: no currency, because it is a number of materials, not money.</summary>
        private static UIElement CountBlock(string label, string count, Brush figureBrush, string note, Brush labelBrush = null)
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 4, 0, 0) };
            row.Children.Add(Ui.Num(count, 36, figureBrush, false, FontWeights.SemiBold));
            return Block(label, row, note, labelBrush);
        }

        private static UIElement MoneyFigure(string text, Brush brush)
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 4, 0, 0) };
            row.Children.Add(Ui.Num(text, 36, brush, false, FontWeights.SemiBold));
            var unit = Ui.T("ج.م", 15, Ui.Role("page description"));
            unit.Margin = new Thickness(6, 0, 0, 4);
            unit.VerticalAlignment = VerticalAlignment.Bottom;
            row.Children.Add(unit);
            return row;
        }

        /// <summary>The 300x6 split: restaurant on the right, factory on the left, 2px apart.</summary>
        private static UIElement SplitBar(double restValue, double factValue)
        {
            var host = new Grid { MaxWidth = 300, Height = 6, Margin = new Thickness(0, 12, 0, 0), HorizontalAlignment = HorizontalAlignment.Stretch };
            host.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            host.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(2) });
            host.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            var total = restValue + factValue;
            var restPart = total > 0 ? Math.Max(0.02, restValue / total) : 0.5;
            host.ColumnDefinitions[0].Width = new GridLength(restPart, GridUnitType.Star);
            host.ColumnDefinitions[2].Width = new GridLength(Math.Max(0.02, 1 - restPart), GridUnitType.Star);
            var green = new Border { Background = Ui.BrGreen, CornerRadius = new CornerRadius(0, 3, 3, 0), Margin = new Thickness(0) };
            Grid.SetColumn(green, 0);
            host.Children.Add(green);
            var blue = new Border { Background = Ui.BrBlue, CornerRadius = new CornerRadius(3, 0, 0, 3) };
            Grid.SetColumn(blue, 2);
            host.Children.Add(blue);
            return host;
        }

        private static Color Green()
        {
            return Ui.Green;
        }

        // ------------------------------------------------------------------ tabs
        private readonly Dictionary<string, Button> _tabButtons = new Dictionary<string, Button>();

        /// <summary>
        /// One tab. A real button with a Click handler, not a bare border: the label used to be the
        /// only thing under the mouse and the tab never took the click, which is why the tabs felt dead.
        /// </summary>
        private UIElement Tab(string id, Action render)
        {
            var t = Ui.T("", 15, Ui.Role("tab label"), false, FontWeights.Medium);
            var b = new Button
            {
                Content = t, Padding = new Thickness(2, 8, 2, 8), Margin = new Thickness(22, 0, 0, 0),
                Background = Brushes.Transparent, BorderThickness = new Thickness(0, 0, 0, 2),
                BorderBrush = Brushes.Transparent, Cursor = System.Windows.Input.Cursors.Hand,
                Template = Ui.RoundTemplate(0), Focusable = true
            };
            _tabButtons[id] = b;
            b.Click += (a, e) => { _tab = id; render(); };
            return b;
        }

        /// <summary>Repaints the three tabs from the current selection and its counts. Nothing is
        /// recreated, so the tab he just clicked stays alive under the mouse.</summary>
        private void PaintTabs(InventoryState s)
        {
            var order = new[] { MaterialFilter.All, MaterialFilter.Low, MaterialFilter.Zero };
            var names = new Dictionary<string, string>
            {
                { MaterialFilter.All, "الكل" },
                { MaterialFilter.Low, "تحت الحد" },
                { MaterialFilter.Zero, "رصيد صفر" }
            };
            foreach (var id in order)
            {
                Button b;
                if (!_tabButtons.TryGetValue(id, out b)) continue;
                var on = _tab == id;
                b.BorderBrush = on ? Ui.BrAcc : Brushes.Transparent;
                var label = b.Content as TextBlock;
                if (label == null) continue;
                label.Text = names[id] + " (" + MaterialFilter.Count(s, s.Materials, id) + ")";
                label.Foreground = on ? Ui.Role("tab label active") : Ui.Role("tab label");
            }
        }

        // ------------------------------------------------------------------ table
        /// <summary>
        /// The row's columns: the name takes the rest, and the four numeric columns are as wide as what
        /// they print. They used to be 250/210/150/230, which left the name about 186px at his window
        /// and cut "سيج شاورما لحم" in half.
        /// </summary>
        private static readonly double[] Cols = { 0, 220, 190, 140, 210, 44 };

        /// <summary>The name column's floor: below this the name is cut, so the row scrolls instead.</summary>
        private const double NameFloor = 240;

        private static Grid Shell()
        {
            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star), MinWidth = NameFloor });
            for (int i = 1; i < Cols.Length; i++)
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Cols[i]), MinWidth = Cols[i] });
            var total = NameFloor;
            for (int i = 1; i < Cols.Length; i++) total += Cols[i];
            g.MinWidth = total;
            return g;
        }

        private static UIElement TableHead()
        {
            var g = Shell();
            g.Margin = new Thickness(0, 20, 0, 0);
            var h = new Border { BorderBrush = Ui.BrHeadLine, BorderThickness = new Thickness(0, 0, 0, 1), Height = 40, Child = g };
            var cells = new[]
            {
                Ui.T("الخامة", 13, Ui.Role("table header"), false, FontWeights.Medium),
                Swatched("رصيد المطعم", Ui.BrGreen),
                Swatched("رصيد المصنع", Ui.BrBlue),
                Ui.T("القيمة (ج.م)", 13, Ui.Role("table header"), false, FontWeights.Medium),
                Ui.T("الحالة", 13, Ui.Role("table header"), false, FontWeights.Medium)
            };
            for (int i = 0; i < cells.Length; i++)
            {
                var fe = cells[i] as FrameworkElement;
                if (fe != null) { fe.Margin = new Thickness(8, 0, i == 0 ? 8 : 24, 0); fe.VerticalAlignment = VerticalAlignment.Center; }
                Grid.SetColumn(cells[i], i);
                g.Children.Add(cells[i]);
            }
            return h;
        }

        /// <summary>Header label with the 8x8 colour square that says which store the column belongs to.</summary>
        private static UIElement Swatched(string label, Brush colour)
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            var sq = new Border { Width = 8, Height = 8, CornerRadius = new CornerRadius(2), Background = colour, Margin = new Thickness(8, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
            row.Children.Add(Ui.T(label, 13, Ui.Role("table header"), false, FontWeights.Medium));
            row.Children.Add(sq);
            return row;
        }

        private UIElement Row(InventoryState s, Material m, int index)
        {
            var state = State(s, m);
            var rest = InvMath.Balance(s, m.Id, StoreKind.Restaurant);
            var fact = InvMath.Balance(s, m.Id, StoreKind.Factory);
            var g = Shell();
            // a fixed 60 cut a long name at the cell edge: the row grows instead, and the name wraps
            g.MinHeight = 60;
            g.Margin = new Thickness(8, 0, 8, 0);

            // name + section, with the pulsing dot the mockup puts on an alert row
            var nameRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            if (state == "low")
            {
                var dot = new Border { Width = 8, Height = 8, CornerRadius = new CornerRadius(4), Background = Ui.BrRed, Margin = new Thickness(0, 0, 12, 0), VerticalAlignment = VerticalAlignment.Center };
                nameRow.Children.Add(dot);
            }
            var nameText = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            var nameLine = Ui.T(m.Name, 18, state == "low" ? Ui.Role("alert row name") : Ui.Role("table cell"), true);
            // the whole name, on two lines if it needs them: never an ellipsis, never a cut word
            nameLine.TextWrapping = TextWrapping.Wrap;
            nameLine.TextTrimming = TextTrimming.None;
            nameText.Children.Add(nameLine);
            var sectionLine = Ui.T(string.IsNullOrWhiteSpace(m.Section) ? (m.IsOperating ? "تشغيلية" : "أساسية") : m.Section, 13, Ui.BrMute);
            sectionLine.TextWrapping = TextWrapping.Wrap;
            sectionLine.TextTrimming = TextTrimming.None;
            nameText.Children.Add(sectionLine);
            nameRow.Children.Add(nameText);
            Grid.SetColumn(nameRow, 0);
            g.Children.Add(nameRow);

            var restCell = Qty(s, m, rest, Ui.BrTxt);
            restCell.Margin = new Thickness(0, 0, 24, 0);
            Grid.SetColumn(restCell, 1);
            g.Children.Add(restCell);

            UIElement factCell;
            if (Math.Abs(fact) < 0.0005)
            {
                var dash = Ui.T("—", 18, Ui.BrMute);
                dash.Margin = new Thickness(0, 0, 24, 0);
                factCell = dash;
            }
            else
            {
                factCell = Qty(s, m, fact, Ui.BrTxt);
                ((FrameworkElement)factCell).Margin = new Thickness(0, 0, 24, 0);
            }
            Grid.SetColumn(factCell, 2);
            g.Children.Add(factCell);

            var value = Ui.Num(InvMath.FmtNum(Math.Abs(rest + fact) * m.Price), 18, Ui.BrTxt, false, FontWeights.Medium);
            value.Margin = new Thickness(0, 0, 24, 0);
            value.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(value, 3);
            g.Children.Add(value);

            var status = Status(s, m, state, Math.Abs(rest + fact));
            Grid.SetColumn(status, 4);
            g.Children.Add(status);

            // the row action: delete sits at the end of the row and only shows under the mouse, so the
            // approved row keeps its shape and the way to remove a material is still one click away
            var del = Icons.With("waste", "", false, (a, b) =>
            {
                if (MaterialDeleteDialog.Show(_win, s, m)) _win.Refresh();
            }, true);
            del.Opacity = 0;
            del.Margin = new Thickness(8, 0, 0, 0);
            del.VerticalAlignment = VerticalAlignment.Center;
            del.HorizontalAlignment = HorizontalAlignment.Left;
            del.ToolTip = "حذف الخامة";
            Grid.SetColumn(del, 5);
            g.Children.Add(del);

            var host = new Border
            {
                BorderBrush = Ui.BrLine, BorderThickness = new Thickness(0, 0, 0, 1), Child = g,
                Background = state == "low" ? Ui.LowRow() : Brushes.Transparent,
                Cursor = System.Windows.Input.Cursors.Hand
            };
            if (state != "low")
            {
                host.MouseEnter += (a, e) => { host.Background = Ui.BrPanel2; del.Opacity = 1; };
                host.MouseLeave += (a, e) => { host.Background = Brushes.Transparent; del.Opacity = 0; };
            }
            else
            {
                host.MouseEnter += (a, e) => { del.Opacity = 1; };
                host.MouseLeave += (a, e) => { del.Opacity = 0; };
            }
            // a click anywhere on the row opens the same تعديل خامة dialog, except a click on the trash
            host.MouseLeftButtonUp += (a, e) =>
            {
                if (FromButton(e.OriginalSource)) return;
                if (Entry.Material(_win, m.Id)) _win.Refresh();
            };
            return host;
        }

        /// <summary>True when the click landed inside a button, so the row's own click stays out of it.</summary>
        private static bool FromButton(object source)
        {
            var v = source as Visual;
            while (v != null)
            {
                if (v is Button) return true;
                v = VisualTreeHelper.GetParent(v) as Visual;
            }
            return false;
        }

        /// <summary>"25 كجم + 222 جرام" as the mockup draws it: number, small unit, then the remainder.</summary>
        private static StackPanel Qty(InventoryState s, Material m, double qty, Brush numBrush)
        {
            var u = InvMath.Unit(s, m.UnitId);
            var row = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            var n = InvMath.Round(qty);
            var sign = n < 0 ? "-" : "";
            n = Math.Abs(n);
            Action<string, string> pair = (num, unit) =>
            {
                var numText = Ui.Num(num, 18, numBrush, false, FontWeights.Medium);
                numText.Width = 40;
                row.Children.Add(numText);
                var unitText = Ui.T(unit, 13, Ui.BrMute);
                unitText.Width = 26;
                row.Children.Add(unitText);
            };
            if (u == null)
            {
                row.Children.Add(Ui.Num(sign + n.ToString("0.###"), 18, numBrush, false, FontWeights.Medium));
                return row;
            }
            if (u.SubPer > 0)
            {
                var whole = (int)Math.Floor(n + 1e-9);
                var sub = (int)Math.Round((n - whole) * u.SubPer);
                if (sub == (int)u.SubPer) { whole += 1; sub = 0; }
                if (whole > 0)
                {
                    pair(sign + whole, u.Name);
                    if (sub > 0)
                    {
                        // the connector he set for every quantity in the app: 6 كجم و750 جرام, not a bare gap
                        var and = Ui.T("و", 13, Ui.BrMute);
                        and.Margin = new Thickness(6, 0, 6, 0);
                        row.Children.Add(and);
                        pair(sub.ToString(), u.SubName);
                    }
                }
                else if (sub > 0) pair(sub.ToString(), u.SubName);
                else pair("0", u.Name);
                return row;
            }
            pair(sign + (Math.Abs(n - Math.Round(n)) < 0.001 ? Math.Round(n).ToString("0") : n.ToString("0.###")), u.Name);
            return row;
        }

        /// <summary>80x6 track with the alert mark at 30% and the fill growing out of the start edge.</summary>
        private static UIElement Status(InventoryState s, Material m, string state, double total)
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            var canvas = new Canvas { Width = 80, Height = 12, VerticalAlignment = VerticalAlignment.Center };
            var track = new Border
            {
                Width = 80, Height = 6, CornerRadius = new CornerRadius(3), Background = Ui.BrTrack,
                HorizontalAlignment = HorizontalAlignment.Right
            };
            Canvas.SetTop(track, 3);
            canvas.Children.Add(track);

            var max = m.Alert > 0 ? m.Alert * 3.33 : Math.Max(total, 1);
            var pct = Math.Max(0, Math.Min(1, total / max));
            var fill = new Border
            {
                Height = 6, Width = Math.Max(2, 80 * pct), CornerRadius = new CornerRadius(3),
                Background = Ui.BarFill(state), HorizontalAlignment = HorizontalAlignment.Right
            };
            Canvas.SetTop(fill, 3);
            Canvas.SetLeft(fill, 0);
            canvas.Children.Add(fill);

            if (m.Alert > 0)
            {
                var tick = new Border { Width = 2, Height = 12, Background = Ui.BrTxt, Opacity = 0.85 };
                Canvas.SetTop(tick, 0);
                Canvas.SetLeft(tick, 54);
                canvas.Children.Add(tick);
            }
            row.Children.Add(canvas);

            if (state == "low" || state == "warn")
            {
                var label = Ui.T(state == "low" ? "تحت الحد" : "قريب من الحد", 14, Ui.Role(state == "low" ? "alert row label" : "near limit label"), true);
                label.Margin = new Thickness(12, 0, 0, 0);
                row.Children.Add(label);
            }
            return row;
        }

        // ------------------------------------------------------------------ maths
        private static double Total(InventoryState s, Material m) => MaterialFilter.Total(s, m);

        private static string State(InventoryState s, Material m) => MaterialFilter.State(s, m);
    }

    public class PrepView
    {
        private readonly MainWindow _win;
        private static string _q = "";
        public PrepView(MainWindow win) { _win = win; }

        public UIElement Build()
        {
            var s = V.S;
            var root = new StackPanel();
            root.Children.Add(V.Bar(
                Icons.With("plus", "وصفة تحضير جديدة", true, (a, b) => { Entry.PrepRecipe(_win, null); _win.Refresh(); })));

            if (s.PrepRecipes.Count == 0)
                root.Children.Add(Ui.Card(Ui.T("لسه مفيش وصفات تحضير — التومية وأمثالها بتتعمل هنا من الخامات الأساسية", 13, Ui.BrMute)));

            var host = new StackPanel();
            var count = V.CountLine();
            Action render = () =>
            {
                host.Children.Clear();
                var hits = s.PrepRecipes.Where(r => PrepHit(s, r, _q)).ToList();
                count.Text = _q.Trim().Length == 0
                    ? s.PrepRecipes.Count + " وصفة تحضير"
                    : hits.Count + " من " + s.PrepRecipes.Count + " وصفة";
                if (hits.Count == 0)
                {
                    host.Children.Add(Ui.T("مفيش وصفة بالاسم ده — جرّب اسم الوصفة أو اسم الخامة اللي فيها", 13, Ui.BrMute));
                    return;
                }
                foreach (var r in hits)
                    host.Children.Add(PrepCard(s, r));
            };
            var search = V.Search("ابحث باسم الوصفة أو خاماتها", _q);
            search.Changed += (a, b) => { _q = search.Text; render(); };
            render();
            var shell = new StackPanel();
            shell.Children.Add(V.Head("وصفات التحضير", count, search));
            shell.Children.Add(host);
            var shellCard = Ui.Card(shell);
            root.Children.Add(shellCard);
            return root;
        }

        /// <summary>A recipe answers by its own name and by every material that goes into it.</summary>
        private static bool PrepHit(InventoryState s, PrepRecipe r, string query)
        {
            var text = r.Name;
            var outMat = InvMath.Material(s, r.OutputMaterialId);
            if (outMat != null) text += " " + outMat.Name;
            foreach (var inp in r.Inputs)
            {
                var m = InvMath.Material(s, inp.MaterialId);
                if (m != null) text += " " + m.Name;
            }
            return InvMath.SearchHit(text, query);
        }

        private UIElement PrepCard(InventoryState s, PrepRecipe r)
        {
                var stack = new StackPanel();
                var head = new Grid();
                head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                var outMat = InvMath.Material(s, r.OutputMaterialId);
                var title = Ui.T(r.Name + " — بتطلع " + InvMath.FmtQty(s, outMat, r.OutputQty), 14, Ui.BrTxt, true);
                head.Children.Add(title);
                var actions = new StackPanel { Orientation = Orientation.Horizontal };
                var id = r.Id;
                var run = Icons.With("check", "تشغيل", true, (a, b) => { if (Entry.RunPrep(_win, id)) _win.Refresh(); }, true);
                run.Margin = new Thickness(6, 0, 0, 0);
                actions.Children.Add(Icons.With("edit", "تعديل", false, (a, b) => { Entry.PrepRecipe(_win, id); _win.Refresh(); }, true));
                actions.Children.Add(run);
                Grid.SetColumn(actions, 1);
                head.Children.Add(actions);
                stack.Children.Add(head);
                foreach (var inp in r.Inputs)
                {
                    var m = InvMath.Material(s, inp.MaterialId);
                    var line = Ui.T("• " + (m != null ? m.Name : "") + "  " + InvMath.FmtNum(inp.Qty) +
                                    (inp.LossPct.HasValue ? "  (فقد " + InvMath.FmtNum(inp.LossPct.Value) + "%)" : ""), 12, Ui.BrDim);
                    line.Margin = new Thickness(0, 4, 0, 0);
                    stack.Children.Add(line);
                }
                var card = Ui.Card(stack);
                card.Margin = new Thickness(0, 0, 0, 10);
                return card;
        }
    }

    public class RecipesView
    {
        private readonly MainWindow _win;
        private static string _q = "";
        public RecipesView(MainWindow win) { _win = win; }

        public UIElement Build()
        {
            var s = V.S;
            var root = new StackPanel();
            root.Children.Add(V.Bar(
                Icons.With("cart", "تحديث من الكاشير", true, (a, b) => { Entry.PullFromCashier(_win); _win.Refresh(); }),
                Icons.With("recipe", "مقترحات الكاشير (" + s.Suggestions.Count + ")", false, (a, b) =>
                {
                    if (Entry.Suggestions(_win)) _win.Refresh();
                })));

            if (s.Products.Count == 0)
                root.Children.Add(Ui.Card(Ui.T("لسه مفيش منتجات — اضغط \"تحديث من الكاشير\" وتقرا منتجات الكاشير", 13, Ui.BrMute)));

            var host = new StackPanel();
            var count = V.CountLine();
            Action render = () =>
            {
                host.Children.Clear();
                var hits = s.Products.Where(p => ProductHit(s, p, _q)).ToList();
                count.Text = _q.Trim().Length == 0
                    ? s.Products.Count + " منتج"
                    : hits.Count + " من " + s.Products.Count + " منتج";
                if (hits.Count == 0)
                {
                    host.Children.Add(Ui.T("مفيش منتج بالاسم ده — جرّب اسم المنتج أو اسم خامة في وصفته", 13, Ui.BrMute));
                    return;
                }
                var grid = V.Rows("المنتج", "السعر", "الوصفة", "الحالة", "");
                int i = 1;
                foreach (var p in hits)
                {
                    var rec = InvMath.RecipeForProduct(s, p.Id);
                    var lines = rec == null ? "—" : string.Join(" + ", rec.Lines.Select(l =>
                    {
                        var m = InvMath.Material(s, l.MaterialId);
                        return (m != null ? m.Name : "") + " " + InvMath.FmtNum(l.Qty);
                    }));
                    var pid = p.Id;
                    V.AddRow(grid, i++,
                        V.Cell(p.Name, null, false, true),
                        V.Cell(InvMath.FmtNum(p.Price), null, true),
                        V.Cell(lines, Ui.BrDim),
                        V.Cell(rec == null ? "من غير وصفة" : "مربوط", rec == null ? Ui.BrBad : Ui.BrAcc),
                        V.RowButton("edit", "", (a, b) => { if (Entry.ProductRecipe(_win, pid)) _win.Refresh(); }));
                }
                host.Children.Add(grid);
            };
            var search = V.Search("ابحث باسم المنتج أو خامة في وصفته", _q);
            search.Changed += (a, b) => { _q = search.Text; render(); };
            render();
            var card = new StackPanel();
            card.Children.Add(V.Head("منتجات الكاشير", count, search));
            card.Children.Add(host);
            root.Children.Add(Ui.Card(card));
            return root;
        }

        /// <summary>A product answers by its name and by anything in its recipe.</summary>
        private static bool ProductHit(InventoryState s, Product p, string query)
        {
            var text = p.Name;
            var rec = InvMath.RecipeForProduct(s, p.Id);
            if (rec == null) text += " من غير وصفة";
            else
            {
                text += " مربوط";
                foreach (var l in rec.Lines)
                {
                    var m = InvMath.Material(s, l.MaterialId);
                    if (m != null) text += " " + m.Name;
                }
            }
            return InvMath.SearchHit(text, query);
        }
    }

    public class TransfersView
    {
        private readonly MainWindow _win;
        private static string _q = "";
        public TransfersView(MainWindow win) { _win = win; }

        public UIElement Build()
        {
            var s = V.S;
            var root = new StackPanel();
            root.Children.Add(V.Bar(
                Icons.With("transfer", "تحويل جديد", true, (a, b) => { if (Entry.Transfer(_win)) _win.Refresh(); })));

            var all = s.Movements.Where(x => x.Kind == "transfer" && x.Store == StoreKind.Restaurant)
                                  .OrderByDescending(x => x.Ts).Take(80).ToList();
            var host = new StackPanel();
            var count = V.CountLine();
            Action render = () =>
            {
                host.Children.Clear();
                var hits = all.Where(mv =>
                {
                    var m = InvMath.Material(s, mv.MaterialId);
                    return InvMath.SearchHit((m != null ? m.Name : "") + " " + mv.Date + " " + (mv.Reason ?? ""), _q);
                }).ToList();
                count.Text = _q.Trim().Length == 0
                    ? all.Count + " تحويل"
                    : hits.Count + " من " + all.Count + " تحويل";
                if (hits.Count == 0)
                {
                    host.Children.Add(Ui.T("مفيش تحويل بالاسم ده — جرّب اسم الخامة أو التاريخ", 13, Ui.BrMute));
                    return;
                }
                var grid = V.Rows("التاريخ", "الخامة", "الكمية", "القيمة");
                int i = 1;
                foreach (var mv in hits)
                {
                    var m = InvMath.Material(s, mv.MaterialId);
                    V.AddRow(grid, i++, V.Cell(mv.Date), V.Cell(m != null ? m.Name : "", null, false, true),
                        V.Cell(InvMath.FmtQty(s, m, mv.Qty), null, true), V.Cell(InvMath.Money(s, mv.Qty * (m != null ? m.Price : 0)), null, true));
                }
                host.Children.Add(grid);
            };
            var search = V.Search("ابحث باسم الخامة أو التاريخ", _q);
            search.Changed += (a, b) => { _q = search.Text; render(); };
            render();
            var card = new StackPanel();
            card.Children.Add(V.Head("سجل التحويلات", count, search));
            card.Children.Add(host);
            root.Children.Add(Ui.Card(card));
            return root;
        }
    }

    public class SalesView
    {
        private readonly MainWindow _win;
        public SalesView(MainWindow win) { _win = win; }

        public UIElement Build()
        {
            var s = V.S;
            var date = InvMath.Today();
            var root = new StackPanel();
            root.Children.Add(V.Bar(
                Icons.With("cart", "تحديث من الكاشير", true, (a, b) => { Entry.PullFromCashier(_win); _win.Refresh(); })));

            // closed shifts that arrived from the cashier
            var shifts = s.Shifts.Values.OrderByDescending(x => x.ClosedAt).Take(12).ToList();
            var sg = V.Rows("رقم الوردية", "الكاشير", "قُفلت", "أوردرات", "المبيعات", "وصلت");
            int k = 1;
            foreach (var sh in shifts)
                V.AddRow(sg, k++, V.Cell("#" + sh.ShiftNumber, Ui.BrAcc, true, true), V.Cell(string.IsNullOrEmpty(sh.Cashier) ? "—" : sh.Cashier),
                    V.Cell(sh.ClosedAt.Length >= 16 ? sh.ClosedAt.Substring(0, 16).Replace('T', ' ') : sh.ClosedAt, null, true),
                    V.Cell(sh.OrdersCount.ToString(), null, true), V.Cell(InvMath.Money(s, sh.SalesTotal), null, true),
                    V.Cell(sh.ReceivedAt.ToString("HH:mm"), Ui.BrMute, true));
            var shiftCard = new StackPanel();
            var shT = Ui.T("ورديات الكاشير المقفولة", 14, Ui.BrTxt, true);
            shT.Margin = new Thickness(0, 0, 0, 6);
            shiftCard.Children.Add(shT);
            if (shifts.Count == 0) shiftCard.Children.Add(Ui.T("لسه مفيش وردية وصلت من الكاشير", 13, Ui.BrMute));
            else shiftCard.Children.Add(sg);
            root.Children.Add(Ui.Card(shiftCard));

            var cons = s.Movements.Where(m => m.Date == date && (m.Kind == "sale" || m.Kind == "saleReturn"))
                                   .GroupBy(m => new { m.MaterialId, Shift = m.Shift ?? "" })
                                   .Select(g => new { id = g.Key.MaterialId, shift = g.Key.Shift, qty = -g.Sum(x => x.Qty) }).OrderBy(x => x.shift).ToList();
            var grid = V.Rows("الوردية", "الخامة", "الكمية", "القيمة");
            int i = 1;
            foreach (var c in cons)
            {
                var m = InvMath.Material(s, c.id);
                V.AddRow(grid, i++, V.Cell(string.IsNullOrEmpty(c.shift) ? "—" : "#" + c.shift, Ui.BrAcc, true), V.Cell(m != null ? m.Name : "", null, false, true),
                    V.Cell(InvMath.FmtQty(s, m, c.qty), null, true),
                    V.Cell(InvMath.Money(s, c.qty * (m != null ? m.Price : 0)), null, true));
            }

            var sales = InvMath.SalesDay(s, date);
            var card = new StackPanel();
            card.Children.Add(Ui.T("مبيعات النهاردة " + InvMath.Money(s, sales.Total) + " — " + sales.Count + " أوردر", 14, Ui.BrTxt, true));
            card.Children.Add(grid);
            var cardB = Ui.Card(card);
            cardB.Margin = new Thickness(0, 12, 0, 0);
            root.Children.Add(cardB);

            var waste = s.Movements.Where(m => m.Date == date && m.Kind == "waste").ToList();
            if (waste.Count > 0)
            {
                var wg = V.Rows("الخامة", "المخزن", "الكمية", "السبب");
                int j = 1;
                foreach (var w in waste)
                {
                    var m = InvMath.Material(s, w.MaterialId);
                    V.AddRow(wg, j++, V.Cell(m != null ? m.Name : "", null, false, true),
                        V.Cell(w.Store == StoreKind.Factory ? "المصنع" : "المطعم"),
                        V.Cell(InvMath.FmtQty(s, m, Math.Abs(w.Qty)), Ui.BrWarn, true),
                        V.Cell(string.IsNullOrEmpty(w.Reason) ? "—" : w.Reason));
                }
                var wc = new StackPanel();
                var wt = Ui.T("هالك النهاردة", 14, Ui.BrTxt, true);
                wt.Margin = new Thickness(0, 0, 0, 6);
                wc.Children.Add(wt);
                wc.Children.Add(wg);
                var wcard = Ui.Card(wc);
                wcard.Margin = new Thickness(0, 12, 0, 0);
                root.Children.Add(wcard);
            }
            return root;
        }
    }

    public class MonthlyView
    {
        private readonly MainWindow _win;
        public MonthlyView(MainWindow win) { _win = win; }

        public UIElement Build()
        {
            var s = V.S;
            var month = InvMath.Today().Substring(0, 7);
            var mc = InvMath.MonthlyClose(s, month);
            var root = new StackPanel();
            root.Children.Add(V.Bar(
                Icons.With("pdf", "طباعة PDF", true, (a, b) =>
                {
                    try
                    {
                        var path = Printing.SavePdf(Printing.MonthPages(AppState.State, month), "جرد شهري - " + month);
                        AppState.Flash = "اتحفظ PDF في " + path;
                    }
                    catch (Exception ex) { AppState.Flash = "مش عارف أطلع الـ PDF: " + ex.Message; }
                    _win.Refresh();
                }),
                Icons.With("print", "طابعة", false, (a, b) =>
                {
                    try
                    {
                        if (Printing.PrintPages(_win, Printing.MonthPages(AppState.State, month), "جرد شهري " + month))
                            AppState.Flash = "اتبعت للطابعة";
                    }
                    catch (Exception ex) { AppState.Flash = "الطباعة وقفت: " + ex.Message; }
                    _win.Refresh();
                })));

            var g = new UniformGrid { Columns = 2 };
            foreach (var store in new[] { StoreKind.Restaurant, StoreKind.Factory })
            {
                var stack = new StackPanel();
                stack.Children.Add(Ui.T("مخزن " + (store == StoreKind.Restaurant ? "المطعم" : "المصنع"), 14, Ui.BrTxt, true));
                stack.Children.Add(Ui.T("قيمة آخر الشهر " + InvMath.Money(s, mc.Value[store]), 13, Ui.BrDim));
                stack.Children.Add(Ui.T("هالك الشهر " + InvMath.Money(s, mc.WasteValue[store]), 13, Ui.BrWarn));
                g.Children.Add(Ui.Card(stack));
            }
            root.Children.Add(g);
            return root;
        }
    }

    public class ArchiveView
    {
        private readonly MainWindow _win;
        private static string _q = "";
        public ArchiveView(MainWindow win) { _win = win; }

        public UIElement Build()
        {
            var s = V.S;
            var root = new StackPanel();
            var records = s.CountRecords == null ? new List<CountDay>() : s.CountRecords.Where(x => x != null).ToList();
            records.Sort((a, b) =>
            {
                var byDate = string.CompareOrdinal(b.Date, a.Date);
                return byDate != 0 ? byDate : b.SavedAt.CompareTo(a.SavedAt);
            });
            var host = new StackPanel();
            var count = V.CountLine();
            Action render = () =>
            {
                host.Children.Clear();
                var hits = records.Where(rec => InvMath.SearchHit(
                    rec.Date + " " + (rec.StoreKey == "factory" ? "المصنع" : "المطعم") + " " +
                    (InvMath.Normalize(rec.ShiftIds).Count == 0 ? "يوم كامل" : rec.ShiftLabel), _q)).ToList();
                count.Text = _q.Trim().Length == 0
                    ? records.Count + " جرد محفوظ"
                    : hits.Count + " من " + records.Count + " جرد";
                if (hits.Count == 0)
                {
                    host.Children.Add(Ui.T("مفيش جرد بالتاريخ ده — جرّب تاريخ أو اسم مخزن", 13, Ui.BrMute));
                    return;
                }
                var grid = V.Rows("التاريخ", "النوع", "الورديات", "البنود", "عجز", "زيادة", "");
                int i = 1;
                foreach (var rec in hits)
                {
                    var store = rec.StoreKey == "factory" ? StoreKind.Factory : StoreKind.Restaurant;
                    var d = rec.Date;
                    var shifts = InvMath.Normalize(rec.ShiftIds);
                    V.AddRow(grid, i++, V.Cell(d, null, false, true), V.Cell(store == StoreKind.Factory ? "المصنع" : "المطعم"),
                        V.Cell(shifts.Count == 0 ? "يوم كامل" : rec.ShiftLabel, shifts.Count == 0 ? Ui.BrMute : Ui.BrAcc, false, shifts.Count > 0),
                        V.Cell(rec.Totals.Counted + " / " + rec.Totals.Items, null, true),
                        V.Cell(InvMath.FmtNum(Math.Abs(rec.Totals.Shortage)), Ui.BrBad, true),
                        V.Cell(InvMath.FmtNum(rec.Totals.Surplus), Ui.BrAcc, true),
                        V.RowButton("pdf", "PDF", (a, b) => V.PrintCount(_win, store, d, false, shifts)));
                }
                host.Children.Add(grid);
            };
            var search = V.Search("ابحث بالتاريخ أو المخزن", _q);
            search.Changed += (a, b) => { _q = search.Text; render(); };
            render();
            var card = new StackPanel();
            card.Children.Add(V.Head("الأرشيف", count, search));
            card.Children.Add(host);
            root.Children.Add(Ui.Card(card));
            return root;
        }
    }

    public class SettingsView
    {
        private readonly MainWindow _win;
        public SettingsView(MainWindow win) { _win = win; }

        public UIElement Build()
        {
            var s = V.S;
            var root = new StackPanel();
            var stack = new StackPanel();
            stack.Children.Add(Ui.T("مسار قاعدة بيانات الكاشير (قراءة فقط)", 11, Ui.BrMute));
            var path = new TextBox
            {
                Text = s.Settings.CashierDbPath ?? "",
                Background = Ui.BrBg2, Foreground = Ui.BrTxt, BorderBrush = Ui.BrLine,
                Padding = new Thickness(8, 6, 8, 6), FlowDirection = FlowDirection.LeftToRight
            };
            stack.Children.Add(path);
            var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 10, 0, 0) };
            row.Children.Add(Icons.With("save", "حفظ", true, (a, b) =>
            {
                s.Settings.CashierDbPath = path.Text.Trim();
                AppState.Save();
                AppState.Flash = "اتحفظ المسار";
                _win.Refresh();
            }));
            var pull = Icons.With("cart", "تحديث من الكاشير", false, (a, b) =>
            {
                s.Settings.CashierDbPath = path.Text.Trim();
                AppState.Save();
                Entry.PullFromCashier(_win);
                _win.Refresh();
            });
            pull.Margin = new Thickness(8, 0, 0, 0);
            row.Children.Add(pull);
            var demo = Icons.With("box", "بيانات تجريبية", false, (a, b) =>
            {
                AppState.ResetToDemo();
                AppState.Flash = "اتحمّلت بيانات تجريبية";
                _win.Refresh();
            });
            demo.Margin = new Thickness(8, 0, 0, 0);
            row.Children.Add(demo);
            stack.Children.Add(row);
            root.Children.Add(Ui.Card(stack));

            var intro = new StackPanel();
            intro.Children.Add(Ui.T("شاشة الترحيب", 14, Ui.BrTxt, true));
            var introNote = Ui.T("بتظهر أول مرة تفتح البرنامج في اليوم، وباقي اليوم بتتخطى لوحدها. قفلها من هنا لو مش عايزها خالص.", 12, Ui.BrDim);
            introNote.Margin = new Thickness(0, 6, 0, 10);
            intro.Children.Add(introNote);
            var introRow = new StackPanel { Orientation = Orientation.Horizontal };
            var introOn = Ui.Btn("مفتوحة", s.Settings.IntroEnabled, (a, b) =>
            {
                s.Settings.IntroEnabled = true;
                AppState.Save();
                AppState.Flash = "شاشة الترحيب مفتوحة";
                _win.Refresh();
            }, true);
            introRow.Children.Add(introOn);
            var introOff = Ui.Btn("مقفولة", !s.Settings.IntroEnabled, (a, b) =>
            {
                s.Settings.IntroEnabled = false;
                AppState.Save();
                AppState.Flash = "شاشة الترحيب مقفولة";
                _win.Refresh();
            }, true);
            introOff.Margin = new Thickness(8, 0, 0, 0);
            introRow.Children.Add(introOff);
            var introShow = Ui.Btn("اعرضها دلوقتي", false, (a, b) => _win.Navigate("intro"), true);
            introShow.Margin = new Thickness(16, 0, 0, 0);
            introRow.Children.Add(introShow);
            intro.Children.Add(introRow);
            var introCard = Ui.Card(intro);
            introCard.Margin = new Thickness(0, 12, 0, 0);
            root.Children.Add(introCard);

            var sync = new StackPanel();
            sync.Children.Add(Ui.T("استقبال الجرد من الموبايل", 14, Ui.BrTxt, true));
            sync.Children.Add(Ui.T("الحالة: " + SyncService.Status, 12, Ui.BrDim));
            sync.Children.Add(Ui.T("آخر استقبال: " + (s.Settings.LastPhoneReceiveAt.HasValue ? s.Settings.LastPhoneReceiveAt.Value.ToString("dd/MM/yyyy HH:mm") : "لسه مفيش"), 12, Ui.BrDim));

            sync.Children.Add(Ui.T("اسم الجهاز على الشبكة", 11, Ui.BrMute));
            var name = new TextBox { Text = s.Settings.SyncDisplayName ?? "LAB-PC", Background = Ui.BrBg2, Foreground = Ui.BrTxt, BorderBrush = Ui.BrLine, Padding = new Thickness(8, 6, 8, 6), FlowDirection = FlowDirection.LeftToRight };
            sync.Children.Add(name);

            sync.Children.Add(Ui.T("كود الربط (اختياري — سيبه فاضي وكل جهاز على الشبكة هيتبعت)", 11, Ui.BrMute));
            var pair = new TextBox { Text = s.Settings.SyncPairKey ?? "", Background = Ui.BrBg2, Foreground = Ui.BrTxt, BorderBrush = Ui.BrLine, Padding = new Thickness(8, 6, 8, 6), FlowDirection = FlowDirection.LeftToRight };
            sync.Children.Add(pair);

            sync.Children.Add(Ui.T("منفذ البلوتوث (COM) لو الموبايل هيبعت من غير شبكة", 11, Ui.BrMute));
            var com = new TextBox { Text = s.Settings.BtComPort ?? "", Background = Ui.BrBg2, Foreground = Ui.BrTxt, BorderBrush = Ui.BrLine, Padding = new Thickness(8, 6, 8, 6), FlowDirection = FlowDirection.LeftToRight };
            sync.Children.Add(com);

            sync.Children.Add(Ui.T("مفتاح ورديات الكاشير (لازم يتحط في الكاشير، من غيره الورديات بتترفض)", 11, Ui.BrMute));
            var keyRow = new StackPanel { Orientation = Orientation.Horizontal };
            var keyBox = new TextBox { Text = SyncService.EnsureShiftKey(s), IsReadOnly = true, Width = 190, Background = Ui.BrBg2, Foreground = Ui.BrAcc, BorderBrush = Ui.BrLine, Padding = new Thickness(8, 6, 8, 6), FlowDirection = FlowDirection.LeftToRight, FontFamily = Ui.NumFont, FontWeight = FontWeights.Bold };
            keyRow.Children.Add(keyBox);
            var regen = Icons.With("gear", "مفتاح جديد", false, (a, b) =>
            {
                s.Settings.ShiftKey = SyncService.NewKey();
                AppState.Save();
                SyncService.Start();
                AppState.Flash = "اتغير المفتاح — حطه في الكاشير من جديد";
                _win.Refresh();
            }, true);
            regen.Margin = new Thickness(8, 0, 0, 0);
            keyRow.Children.Add(regen);
            sync.Children.Add(keyRow);

            var srow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 10, 0, 0) };
            srow.Children.Add(Icons.With("save", "حفظ وإعادة التشغيل", true, (a, b) =>
            {
                s.Settings.SyncDisplayName = name.Text.Trim();
                s.Settings.SyncPairKey = pair.Text.Trim();
                s.Settings.BtComPort = com.Text.Trim();
                AppState.Save();
                SyncService.Start();
                AppState.Flash = "اتحفظ. " + SyncService.Status;
                _win.Refresh();
            }));
            var fw = Icons.With("check", "فتح البورت في الفايروول", false, (a, b) =>
            {
                AppState.Flash = SyncService.AddFirewallRules();
                _win.Refresh();
            });
            fw.Margin = new Thickness(8, 0, 0, 0);
            srow.Children.Add(fw);
            sync.Children.Add(srow);
            var syncCard = Ui.Card(sync);
            syncCard.Margin = new Thickness(0, 12, 0, 0);
            root.Children.Add(syncCard);

            // which build is running: the exe he actually started and when it was written. Without this
            // a screen that behaves like an older build cannot be told apart from a bug in the new one.
            var build = new StackPanel();
            build.Children.Add(Ui.T("نسخة البرنامج", 14, Ui.BrTxt, true));
            string exePath = "", exeWhen = "؟";
            try
            {
                exePath = System.Diagnostics.Process.GetCurrentProcess().MainModule.FileName;
                exeWhen = System.IO.File.GetLastWriteTime(exePath).ToString("yyyy-MM-dd HH:mm", System.Globalization.CultureInfo.InvariantCulture);
            }
            catch { }
            var buildLine = Ui.T("ملف التشغيل: " + (exePath.Length == 0 ? "؟" : exePath) + " — اتكتب " + exeWhen, 12, Ui.BrDim);
            buildLine.TextWrapping = TextWrapping.Wrap;
            buildLine.FlowDirection = FlowDirection.LeftToRight;
            build.Children.Add(buildLine);
            var dataLine = Ui.T("ملف البيانات: " + AppState.DataFile, 12, Ui.BrDim);
            dataLine.TextWrapping = TextWrapping.Wrap;
            dataLine.FlowDirection = FlowDirection.LeftToRight;
            dataLine.Margin = new Thickness(0, 4, 0, 0);
            build.Children.Add(dataLine);
            var buildCard = Ui.Card(build);
            buildCard.Margin = new Thickness(0, 12, 0, 0);
            root.Children.Add(buildCard);

            var danger = new StackPanel();
            danger.Children.Add(Ui.T("منطقة الخطر", 14, Ui.BrBad, true));
            var dangerNote = Ui.T("تصفير البيانات بيمسح الخامات والمنتجات والوصفات والحركات والجرد والورديات، وبيسيب الإعدادات والوحدات ومفتاح الكاشير زي ما هي. البرنامج بيعمل نسخة احتياطية الأول.", 12, Ui.BrDim);
            dangerNote.Margin = new Thickness(0, 6, 0, 10);
            danger.Children.Add(dangerNote);
            var resetBtn = Ui.Danger("waste", "تصفير البيانات", (a, b) =>
            {
                if (ResetDialog.Show(_win)) _win.Refresh();
            });
            resetBtn.HorizontalAlignment = HorizontalAlignment.Left;
            danger.Children.Add(resetBtn);
            var dangerCard = Ui.Card(danger);
            dangerCard.Margin = new Thickness(0, 12, 0, 0);
            root.Children.Add(dangerCard);
            return root;
        }
    }
}
