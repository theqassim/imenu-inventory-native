using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using IMenu.Inventory.Core;

namespace IMenu.Inventory.App
{
    internal static class V
    {
        public static InventoryState S => AppState.State;

        public static Grid Rows(params string[] headers)
        {
            var g = new Grid();
            foreach (var h in headers)
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            for (int i = 0; i < headers.Length; i++)
            {
                var t = Ui.T(headers[i], 11, Ui.BrMute, true);
                t.Margin = new Thickness(0, 0, 0, 6);
                Grid.SetColumn(t, i);
                g.Children.Add(t);
            }
            return g;
        }

        public static void AddRow(Grid grid, int index, params UIElement[] cells)
        {
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            for (int i = 0; i < cells.Length; i++)
            {
                var host = new Border
                {
                    BorderBrush = Ui.BrLine,
                    BorderThickness = new Thickness(0, 0, 0, 1),
                    Padding = new Thickness(0, 8, 0, 8),
                    Child = cells[i]
                };
                Grid.SetRow(host, index);
                Grid.SetColumn(host, i);
                grid.Children.Add(host);
            }
        }

        public static TextBlock Cell(string text, Brush brush = null, bool num = false, bool bold = false)
        {
            var t = num ? Ui.Num(text, 13, brush, bold) : Ui.T(text, 13, brush, bold);
            t.HorizontalAlignment = HorizontalAlignment.Right;
            return t;
        }
    }

    public class DashboardView
    {
        private readonly MainWindow _win;
        public DashboardView(MainWindow win) { _win = win; }

        public UIElement Build()
        {
            var s = V.S;
            var d = InvMath.Dashboard(s, InvMath.Today());
            var root = new StackPanel();

            var kpis = new UniformGrid { Columns = 4, Margin = new Thickness(0, 0, 0, 14) };
            kpis.Children.Add(Ui.Card(Ui.Kpi("مبيعات النهاردة", InvMath.Money(s, d.SalesTotal), d.SalesCount + " أوردر من الكاشير", Ui.BrAcc)));
            kpis.Children.Add(Ui.Card(Ui.Kpi("قيمة الاستهلاك", InvMath.Money(s, d.Consumption), "من وصفات المنتجات")));
            kpis.Children.Add(Ui.Card(Ui.Kpi("عجز النهاردة", InvMath.Money(s, Math.Abs(d.Shortage)), d.CountedRestaurant ? "من جرد المطعم" : "لسه ما اتعملش جرد", d.Shortage != 0 ? Ui.BrBad : null)));
            kpis.Children.Add(Ui.Card(Ui.Kpi("زيادة النهاردة", InvMath.Money(s, d.Surplus), d.CountedRestaurant ? "من جرد المطعم" : "لسه ما اتعملش جرد")));
            root.Children.Add(kpis);

            var mid = new UniformGrid { Columns = 2 };
            var stores = new StackPanel();
            stores.Children.Add(Ui.T("المخازن", 14, Ui.BrTxt, true));
            stores.Children.Add(Line("قيمة مخزن المصنع", InvMath.Money(s, d.FactoryValue)));
            stores.Children.Add(Line("قيمة مخزن المطعم", InvMath.Money(s, d.RestaurantValue)));
            stores.Children.Add(Line("هالك النهاردة", InvMath.Money(s, d.WasteValue)));
            mid.Children.Add(Ui.Card(stores));

            var alerts = new StackPanel();
            alerts.Children.Add(Ui.T("تنبيهات", 14, Ui.BrTxt, true));
            if (d.Low.Count == 0 && d.NoRecipe.Count == 0)
                alerts.Children.Add(Ui.T("مفيش تنبيهات النهاردة", 13, Ui.BrMute));
            foreach (var l in d.Low.Take(6))
                alerts.Children.Add(Line(l.Name + " في " + (l.Store == StoreKind.Factory ? "المصنع" : "المطعم"),
                    InvMath.FmtQty(s, InvMath.Material(s, l.MaterialId), l.Balance), Ui.BrWarn));
            if (d.NoRecipe.Count > 0)
                alerts.Children.Add(Line(d.NoRecipe.Count + " منتج من غير وصفة", "مش بيسحب خامات", Ui.BrBad));
            mid.Children.Add(Ui.Card(alerts));
            root.Children.Add(mid);
            return root;
        }

        private UIElement Line(string label, string value, Brush color = null)
        {
            var g = new Grid { Margin = new Thickness(0, 6, 0, 0) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.Children.Add(Ui.T(label, 13, Ui.BrDim));
            var v = Ui.Num(value, 13, color ?? Ui.BrTxt, true);
            Grid.SetColumn(v, 1);
            g.Children.Add(v);
            return g;
        }
    }

    public class DailyCountView
    {
        private readonly MainWindow _win;
        private StoreKind _store = StoreKind.Restaurant;
        private string _date = InvMath.Today();
        private readonly Dictionary<string, TextBox> _inputs = new Dictionary<string, TextBox>();
        private readonly StackPanel _table = new StackPanel();
        private readonly TextBlock _totals = Ui.T("", 13, Ui.BrDim);

        public DailyCountView(MainWindow win) { _win = win; }

        public UIElement Build()
        {
            var s = V.S;
            var root = new StackPanel();
            var bar = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 12) };
            var storeBtn = Ui.Btn(_store == StoreKind.Restaurant ? "المطعم" : "المصنع", true, (a, b) =>
            {
                _store = _store == StoreKind.Restaurant ? StoreKind.Factory : StoreKind.Restaurant;
                _win.Refresh();
            });
            bar.Children.Add(storeBtn);
            var save = Ui.Btn("حفظ الجرد", true, (a, b) => SaveCount());
            save.Margin = new Thickness(8, 0, 0, 0);
            bar.Children.Add(save);
            root.Children.Add(bar);

            if (s.Materials.Count == 0)
            {
                root.Children.Add(Ui.Card(Ui.T("لسه مفيش خامات — ضيف الخامات الأول من شاشة الخامات والوحدات", 13, Ui.BrMute)));
                return root;
            }

            var grid = V.Rows("الخامة", "افتتاحي", "وارد", "منصرف", "هالك", "المتوقع", "الفعلي", "الفرق");
            var lines = InvMath.StocktakeLines(s, _store, _date);
            var saved = InvMath.CountOf(s, _store, _date);
            int i = 1;
            foreach (var l in lines)
            {
                var tb = new TextBox
                {
                    Width = 90, HorizontalAlignment = HorizontalAlignment.Right,
                    Background = Ui.BrBg2, Foreground = Ui.BrTxt, BorderBrush = Ui.BrLine,
                    Padding = new Thickness(6, 4, 6, 4), FlowDirection = FlowDirection.LeftToRight
                };
                var prior = saved?.Lines.FirstOrDefault(x => x.MaterialId == l.MaterialId);
                if (prior != null && prior.Actual.HasValue) tb.Text = prior.Actual.Value.ToString("0.###");
                _inputs[l.MaterialId] = tb;
                var diffCell = V.Cell("—", Ui.BrMute, true);
                tb.TextChanged += (a, b) =>
                {
                    double v;
                    if (double.TryParse(tb.Text, out v))
                    {
                        var diff = Math.Round(v - l.Expected, 3);
                        diffCell.Text = (diff > 0 ? "+" : "") + InvMath.FmtNum(diff);
                        diffCell.Foreground = diff < 0 ? Ui.BrBad : diff > 0 ? Ui.BrAcc : Ui.BrMute;
                    }
                    else { diffCell.Text = "—"; diffCell.Foreground = Ui.BrMute; }
                };
                V.AddRow(grid, i++,
                    V.Cell(l.Name, null, false, true),
                    V.Cell(InvMath.FmtNum(l.Opening), null, true),
                    V.Cell(l.Ins > 0 ? "+" + InvMath.FmtNum(l.Ins) : "—", Ui.BrAcc, true),
                    V.Cell(l.Outs > 0 ? "-" + InvMath.FmtNum(l.Outs) : "—", Ui.BrBad, true),
                    V.Cell(l.Waste > 0 ? "-" + InvMath.FmtNum(l.Waste) : "—", Ui.BrWarn, true),
                    V.Cell(InvMath.FmtNum(l.Expected), null, true, true),
                    tb,
                    diffCell);
            }
            var card = new StackPanel();
            card.Children.Add(Ui.T("جرد " + (_store == StoreKind.Restaurant ? "المطعم" : "المصنع") + " — " + _date, 14, Ui.BrTxt, true));
            card.Children.Add(grid);
            card.Children.Add(_totals);
            _table.Children.Add(Ui.Card(card));
            root.Children.Add(_table);
            return root;
        }

        private void SaveCount()
        {
            var actuals = new Dictionary<string, double?>();
            foreach (var kv in _inputs)
            {
                double v;
                if (double.TryParse(kv.Value.Text, out v)) actuals[kv.Key] = v;
            }
            if (actuals.Count == 0) { MessageBox.Show("اكتب الفعلي لخامة واحدة على الأقل"); return; }
            var day = InvMath.SaveCount(V.S, _store, _date, actuals, "");
            AppState.Save();
            MessageBox.Show("اتحفظ الجرد. عجز " + InvMath.FmtNum(Math.Abs(day.Totals.Shortage)) + " وزيادة " + InvMath.FmtNum(day.Totals.Surplus));
            _win.Refresh();
        }
    }

    public class FactoryView
    {
        private readonly MainWindow _win;
        public FactoryView(MainWindow win) { _win = win; }
        public UIElement Build()
        {
            var s = V.S;
            var root = new StackPanel();
            var grid = V.Rows("الخامة", "النوع", "الرصيد", "السعر", "القيمة");
            int i = 1;
            foreach (var m in s.Materials)
            {
                var b = InvMath.Balance(s, m.Id, StoreKind.Factory);
                V.AddRow(grid, i++,
                    V.Cell(m.Name, null, false, true),
                    V.Cell(m.IsOperating ? "تشغيلية" : "أساسية", m.IsOperating ? Ui.BrAcc : Ui.BrDim),
                    V.Cell(InvMath.FmtQty(s, m, b), null, true),
                    V.Cell(InvMath.FmtNum(m.Price), null, true),
                    V.Cell(InvMath.Money(s, b * m.Price), null, true));
            }
            var card = new StackPanel();
            card.Children.Add(Ui.T("أرصدة المصنع", 14, Ui.BrTxt, true));
            card.Children.Add(grid);
            root.Children.Add(Ui.Card(card));
            return root;
        }
    }

    public class MaterialsView
    {
        private readonly MainWindow _win;
        public MaterialsView(MainWindow win) { _win = win; }
        public UIElement Build()
        {
            var s = V.S;
            var root = new StackPanel();
            var grid = V.Rows("الخامة", "النوع", "الوحدة", "السعر", "حد التنبيه", "المصنع", "المطعم");
            int i = 1;
            foreach (var m in s.Materials)
                V.AddRow(grid, i++,
                    V.Cell(m.Name, null, false, true),
                    V.Cell(m.IsOperating ? "تشغيلية" : "أساسية", m.IsOperating ? Ui.BrAcc : Ui.BrDim),
                    V.Cell(InvMath.UnitLabel(s, m)),
                    V.Cell(InvMath.FmtNum(m.Price), null, true),
                    V.Cell(InvMath.FmtNum(m.Alert), null, true),
                    V.Cell(InvMath.FmtQty(s, m, InvMath.Balance(s, m.Id, StoreKind.Factory)), null, true),
                    V.Cell(InvMath.FmtQty(s, m, InvMath.Balance(s, m.Id, StoreKind.Restaurant)), null, true));
            var card = new StackPanel();
            card.Children.Add(Ui.T("الخامات", 14, Ui.BrTxt, true));
            card.Children.Add(grid);
            root.Children.Add(Ui.Card(card));
            return root;
        }
    }

    public class PrepView
    {
        public UIElement Build()
        {
            var s = V.S;
            var root = new StackPanel();
            foreach (var r in s.PrepRecipes)
            {
                var stack = new StackPanel();
                var outMat = InvMath.Material(s, r.OutputMaterialId);
                stack.Children.Add(Ui.T(r.Name + " — بتطلع " + InvMath.FmtQty(s, outMat, r.OutputQty), 14, Ui.BrTxt, true));
                foreach (var inp in r.Inputs)
                {
                    var m = InvMath.Material(s, inp.MaterialId);
                    stack.Children.Add(Ui.T("• " + (m != null ? m.Name : "") + "  " + InvMath.FmtNum(inp.Qty), 12, Ui.BrDim));
                }
                root.Children.Add(Ui.Card(stack));
            }
            return root;
        }
    }

    public class RecipesView
    {
        private readonly MainWindow _win;
        public RecipesView(MainWindow win) { _win = win; }
        public UIElement Build()
        {
            var s = V.S;
            var root = new StackPanel();
            var grid = V.Rows("المنتج", "السعر", "الوصفة", "الحالة");
            int i = 1;
            foreach (var p in s.Products)
            {
                var rec = InvMath.RecipeForProduct(s, p.Id);
                var lines = rec == null ? "—" : string.Join(" + ", rec.Lines.Select(l =>
                {
                    var m = InvMath.Material(s, l.MaterialId);
                    return (m != null ? m.Name : "") + " " + InvMath.FmtNum(l.Qty);
                }));
                V.AddRow(grid, i++,
                    V.Cell(p.Name, null, false, true),
                    V.Cell(InvMath.FmtNum(p.Price), null, true),
                    V.Cell(lines, Ui.BrDim),
                    V.Cell(rec == null ? "من غير وصفة" : "مربوط", rec == null ? Ui.BrBad : Ui.BrAcc));
            }
            var card = new StackPanel();
            card.Children.Add(Ui.T("منتجات الكاشير", 14, Ui.BrTxt, true));
            card.Children.Add(grid);
            root.Children.Add(Ui.Card(card));
            return root;
        }
    }

    public class TransfersView
    {
        public UIElement Build()
        {
            var s = V.S;
            var root = new StackPanel();
            var grid = V.Rows("التاريخ", "الخامة", "الكمية", "القيمة");
            int i = 1;
            foreach (var mv in s.Movements.Where(x => x.Kind == "transfer" && x.Store == StoreKind.Restaurant).OrderByDescending(x => x.Date).Take(80))
            {
                var m = InvMath.Material(s, mv.MaterialId);
                V.AddRow(grid, i++, V.Cell(mv.Date), V.Cell(m != null ? m.Name : "", null, false, true),
                    V.Cell(InvMath.FmtQty(s, m, mv.Qty), null, true), V.Cell(InvMath.Money(s, mv.Qty * (m != null ? m.Price : 0)), null, true));
            }
            var card = new StackPanel();
            card.Children.Add(Ui.T("سجل التحويلات", 14, Ui.BrTxt, true));
            card.Children.Add(grid);
            root.Children.Add(Ui.Card(card));
            return root;
        }
    }

    public class SalesView
    {
        public UIElement Build()
        {
            var s = V.S;
            var date = InvMath.Today();
            var root = new StackPanel();
            var cons = s.Movements.Where(m => m.Date == date && (m.Kind == "sale" || m.Kind == "saleReturn"))
                                   .GroupBy(m => m.MaterialId)
                                   .Select(g => new { id = g.Key, qty = -g.Sum(x => x.Qty) }).ToList();
            var grid = V.Rows("الخامة", "الكمية", "القيمة");
            int i = 1;
            foreach (var c in cons)
            {
                var m = InvMath.Material(s, c.id);
                V.AddRow(grid, i++, V.Cell(m != null ? m.Name : "", null, false, true),
                    V.Cell(InvMath.FmtQty(s, m, c.qty), null, true),
                    V.Cell(InvMath.Money(s, c.qty * (m != null ? m.Price : 0)), null, true));
            }
            var sales = InvMath.SalesDay(s, date);
            var card = new StackPanel();
            card.Children.Add(Ui.T("مبيعات النهاردة " + InvMath.Money(s, sales.Total) + " — " + sales.Count + " أوردر", 14, Ui.BrTxt, true));
            card.Children.Add(grid);
            root.Children.Add(Ui.Card(card));
            return root;
        }
    }

    public class MonthlyView
    {
        public UIElement Build()
        {
            var s = V.S;
            var month = InvMath.Today().Substring(0, 7);
            var mc = InvMath.MonthlyClose(s, month);
            var root = new StackPanel();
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
        public UIElement Build()
        {
            var s = V.S;
            var root = new StackPanel();
            var grid = V.Rows("التاريخ", "النوع", "البنود", "عجز", "زيادة");
            int i = 1;
            foreach (var date in s.Counts.Keys.OrderByDescending(x => x))
            {
                foreach (var kv in s.Counts[date])
                {
                    V.AddRow(grid, i++, V.Cell(date, null, false, true), V.Cell(kv.Key == "factory" ? "المصنع" : "المطعم"),
                        V.Cell(kv.Value.Totals.Counted + " / " + kv.Value.Totals.Items, null, true),
                        V.Cell(InvMath.FmtNum(Math.Abs(kv.Value.Totals.Shortage)), Ui.BrBad, true),
                        V.Cell(InvMath.FmtNum(kv.Value.Totals.Surplus), Ui.BrAcc, true));
                }
            }
            var card = new StackPanel();
            card.Children.Add(Ui.T("الأرشيف", 14, Ui.BrTxt, true));
            card.Children.Add(grid);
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
            stack.Children.Add(Ui.T("مسار قاعدة بيانات الكاشير", 11, Ui.BrMute));
            var path = new TextBox
            {
                Text = s.Settings.CashierDbPath ?? "",
                Background = Ui.BrBg2, Foreground = Ui.BrTxt, BorderBrush = Ui.BrLine,
                Padding = new Thickness(8, 6, 8, 6), FlowDirection = FlowDirection.LeftToRight
            };
            stack.Children.Add(path);
            var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 10, 0, 0) };
            row.Children.Add(Ui.Btn("حفظ", true, (a, b) =>
            {
                s.Settings.CashierDbPath = path.Text.Trim();
                AppState.Save();
                MessageBox.Show("اتحفظ");
            }));
            var demo = Ui.Btn("تحميل بيانات تجريبية", false, (a, b) => { AppState.ResetToDemo(); _win.Refresh(); });
            demo.Margin = new Thickness(8, 0, 0, 0);
            row.Children.Add(demo);
            stack.Children.Add(row);
            root.Children.Add(Ui.Card(stack));
            return root;
        }
    }
}
