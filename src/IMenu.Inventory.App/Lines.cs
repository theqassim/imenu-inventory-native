using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using IMenu.Inventory.Core;

namespace IMenu.Inventory.App
{
    /// <summary>Editable list of recipe lines: any material, any number of lines, optional loss override.</summary>
    public class RecipeLineList : StackPanel
    {
        public Func<List<PickerItem>> ItemsProvider;
        public StoreKind? BalanceStore;
        private readonly StackPanel _rows = new StackPanel();
        private readonly List<LineUi> _uis = new List<LineUi>();
        private readonly bool _showLoss;

        private class LineUi
        {
            public Grid Host;
            public Picker Pick;
            public QtyBox Qty;
            public TextBox Loss;
        }

        public RecipeLineList(bool showLoss = true, string addLabel = "خامة")
        {
            _showLoss = showLoss;

            var head = new Grid { Margin = new Thickness(0, 0, 0, 4) };
            head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(200) });
            if (_showLoss) head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(88) });
            head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(34) });
            AddHeadCell(head, "الخامة", 0);
            AddHeadCell(head, "الكمية", 1);
            if (_showLoss) AddHeadCell(head, "الفقد %", 2);
            Children.Add(head);
            Children.Add(_rows);

            var add = Icons.With("plus", addLabel, false, (a, b) => Add(null), true);
            add.HorizontalAlignment = HorizontalAlignment.Right;
            add.Margin = new Thickness(0, 8, 0, 0);
            Children.Add(add);
        }

        private static void AddHeadCell(Grid head, string text, int col)
        {
            var t = Ui.T(text, 11, Ui.BrMute);
            Grid.SetColumn(t, col);
            head.Children.Add(t);
        }

        public void Add(RecipeLine line)
        {
            var ui = new LineUi();
            ui.Pick = new Picker();
            ui.Pick.SetItems(ItemsProvider != null ? ItemsProvider() : new List<PickerItem>());
            if (line != null && !string.IsNullOrEmpty(line.MaterialId)) ui.Pick.SelectKey(line.MaterialId);

            ui.Qty = new QtyBox();
            // the unit follows the material the picker already shows: a fresh line comes with the
            // first material selected, and its كجم + جرام fields must be there from the start
            ui.Qty.SetUnit(UnitOf(ui.Pick.SelectedKey));
            if (line != null && line.Qty > 0) ui.Qty.Text = InvMath.Round(line.Qty).ToString("0.###");
            ui.Loss = F.Input(line != null && line.LossPct.HasValue ? line.LossPct.Value.ToString("0.##") : "", true);

            ui.Pick.Picked += item => ui.Qty.SetUnit(UnitOf(item == null ? null : item.Key));

            var host = new Grid { Margin = new Thickness(0, 0, 0, 6) };
            host.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            host.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(200) });
            if (_showLoss) host.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(88) });
            host.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(34) });

            host.Children.Add(ui.Pick);
            Grid.SetColumn(ui.Qty, 1); ui.Qty.Margin = new Thickness(6, 0, 0, 0); host.Children.Add(ui.Qty);
            if (_showLoss)
            {
                Grid.SetColumn(ui.Loss, 2);
                ui.Loss.Margin = new Thickness(6, 0, 0, 0);
                ui.Loss.ToolTip = "فاضي = نسبة الخامة";
                host.Children.Add(ui.Loss);
            }
            var del = Icons.With("close", "", false, (a, b) =>
            {
                if (_uis.Count <= 1) { ui.Pick.SetItems(ItemsProvider != null ? ItemsProvider() : new List<PickerItem>()); ui.Qty.Clear(); ui.Loss.Text = ""; return; }
                _rows.Children.Remove(host);
                _uis.Remove(ui);
            }, true);
            del.Margin = new Thickness(6, 0, 0, 0);
            Grid.SetColumn(del, _showLoss ? 3 : 2);
            host.Children.Add(del);

            ui.Host = host;
            _uis.Add(ui);
            _rows.Children.Add(host);
        }

        private static Unit UnitOf(string materialId) => InvMath.UnitOfMaterial(AppState.State, materialId);

        public List<RecipeLine> Read()
        {
            var list = new List<RecipeLine>();
            foreach (var ui in _uis)
            {
                if (ui.Pick.Selected == null) continue;
                if (!ui.Qty.HasValue || ui.Qty.Num <= 0) continue;
                var line = new RecipeLine { MaterialId = ui.Pick.SelectedKey, Qty = InvMath.Round(ui.Qty.Num) };
                double lv;
                if (_showLoss && F.TryNum(ui.Loss, out lv) && lv > 0) line.LossPct = lv;
                list.Add(line);
            }
            return list;
        }
    }
}
