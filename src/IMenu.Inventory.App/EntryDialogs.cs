using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using IMenu.Inventory.Core;

namespace IMenu.Inventory.App
{
    /// <summary>Every entry dialog. All of them save to the app's own data file; the cashier DB is never written.</summary>
    public static class Entry
    {
        private static string TodayText() { return InvMath.Today(); }

        public static List<PickerItem> MaterialItems(InventoryState s, bool operatingOnly = false, bool baseOnly = false, StoreKind? balanceStore = null)
        {
            return s.Materials
                .Where(m => m.Active && (!operatingOnly || m.IsOperating) && (!baseOnly || !m.IsOperating))
                .OrderBy(m => m.Name)
                .Select(m =>
                {
                    var note = (m.IsOperating ? "تشغيلية" : "أساسية") + " • " + InvMath.UnitLabel(s, m);
                    if (balanceStore.HasValue)
                        note += " • المتاح " + InvMath.FmtQty(s, m, InvMath.Balance(s, m.Id, balanceStore.Value));
                    return new PickerItem(m.Id, m.Name, note);
                })
                .ToList();
        }

        private static Picker StorePicker(StoreKind current)
        {
            var p = new Picker();
            p.SetItems(new List<PickerItem>
            {
                new PickerItem("restaurant", "المطعم", "الاستهلاك والجرد اليومي"),
                new PickerItem("factory", "المصنع", "التوريدات ووصفات التحضير")
            });
            p.SelectKey(current == StoreKind.Factory ? "factory" : "restaurant");
            return p;
        }

        private static StoreKind StoreOf(Picker p)
        {
            return p.SelectedKey == "factory" ? StoreKind.Factory : StoreKind.Restaurant;
        }

        private static string DateText()
        {
            return TodayText();
        }

        private static Unit UnitOf(string materialId) => InvMath.UnitOfMaterial(AppState.State, materialId);

        // ---------------------------------------------------------------- materials
        public static bool Material(Window owner, string id)
        {
            var s = AppState.State;
            var existing = id == null ? null : InvMath.Material(s, id);
            var sheet = new Sheet(owner, existing == null ? "خامة جديدة" : "تعديل خامة", 660, 500);

            var name = F.Input(existing == null ? "" : existing.Name);
            var kind = new Picker();
            kind.SetItems(new List<PickerItem>
            {
                new PickerItem("base", "خامة أساسية", "بتتورّد للمصنع"),
                new PickerItem("operating", "خامة تشغيلية", "بتتعمل في المصنع بوصفة تحضير")
            });
            kind.SelectKey(existing == null ? "base" : existing.Kind);

            var unitId = existing == null ? "u_kg" : existing.UnitId;
            var unitCap = Ui.T("", 13, Ui.BrTxt, true);
            Action refreshUnit = () =>
            {
                var u = InvMath.Unit(s, unitId);
                unitCap.Text = u == null ? "—" : u.Caption();
            };
            refreshUnit();
            var unitRow = new Grid();
            unitRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            unitRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            unitRow.Children.Add(unitCap);
            var changeUnit = Icons.With("unit", "تغيير", false, (a, b) =>
            {
                string picked;
                if (UnitPickerDialog.Show(sheet, unitId, out picked)) { unitId = picked; refreshUnit(); }
            }, true);
            Grid.SetColumn(changeUnit, 1);
            unitRow.Children.Add(changeUnit);

            var price = F.Input(existing == null || existing.Price == 0 ? "" : existing.Price.ToString("0.##"), true);
            var alert = F.Input(existing == null || existing.Alert == 0 ? "" : existing.Alert.ToString("0.##"), true);
            var loss = F.Input(existing == null || existing.LossPct == 0 ? "" : existing.LossPct.ToString("0.##"), true);
            var section = F.Input(existing == null ? "" : existing.Section);

            sheet.Body.Children.Add(F.Group("اسم الخامة", name));
            sheet.Body.Children.Add(F.Row(F.Group("النوع", kind), F.Group("الوحدة", unitRow)));
            sheet.Body.Children.Add(F.Row(
                F.Group("سعر الوحدة", price),
                F.Group("حد التنبيه", alert),
                F.Group("نسبة الفقد %", loss, "اختياري، وتقدر تغيّرها لكل سطر في الوصفة")));
            sheet.Body.Children.Add(F.Group("القسم", section, "اختياري، زي: خضار / لحوم / بقالة"));

            sheet.AddButton("save", "حفظ", true, (a, b) =>
            {
                var n = F.Val(name);
                if (n.Length == 0) { sheet.Fail("اكتب اسم الخامة"); return; }
                if (s.Materials.Any(m => m != null && !m.Deleted && m.Name == n && m.Id != (existing == null ? "" : existing.Id))) { sheet.Fail("فيه خامة بالاسم ده"); return; }
                // a deleted material keeps its name as a tombstone: adding the same name again would put
                // two rows under one folded name and make the sheet and the phone match ambiguous
                if (existing == null)
                {
                    var stone = MaterialAdmin.TombstoneFor(s, n);
                    if (stone != null) { sheet.Fail("فيه خامة محذوفة بالاسم ده — رجّعها من قايمة «محذوفة» تحت جدول الخامات بدل ما تضيفها تاني"); return; }
                }
                var m = existing;
                if (m == null)
                {
                    m = new Material { Id = "m_" + Guid.NewGuid().ToString("N").Substring(0, 8) };
                    s.Materials.Add(m);
                }
                m.Name = n;
                m.Kind = kind.SelectedKey;
                m.UnitId = unitId;
                m.Price = F.Num(price);
                m.Alert = F.Num(alert);
                m.LossPct = F.Num(loss);
                m.Section = F.Val(section);
                m.Active = true;
                AppState.Save();
                AppState.Flash = (existing == null ? "اتضافت خامة " : "اتحفظت خامة ") + n;
                sheet.Ok = true;
                sheet.Close();
            });
            sheet.AddButton("close", "إلغاء", false, (a, b) => { sheet.Ok = false; sheet.Close(); });
            return sheet.Run();
        }

        // ---------------------------------------------------------------- supply
        private class StockRow
        {
            public Picker Pick;
            public QtyBox Qty;
            public TextBox Price;
            public Grid Host;
        }

        public static bool Supply(Window owner, string materialId = null)
        {
            var s = AppState.State;
            if (InvMath.Live(s).Count == 0) { AppState.Flash = "ضيف الخامات الأول من شاشة الخامات والوحدات"; return false; }

            var sheet = new Sheet(owner, "توريد للمصنع", 780, 520, "اللي بيتورد بيتضاف لمخزن المصنع، ومنه بيتحول للمطعم");
            var rows = new StackPanel();
            var uis = new List<StockRow>();
            Action refreshTotal = null;
            refreshTotal = () =>
            {
                double sum = 0;
                foreach (var ui in uis)
                {
                    if (!ui.Qty.HasValue) continue;
                    var m = InvMath.Material(s, ui.Pick.SelectedKey);
                    double price;
                    if (!F.TryNum(ui.Price, out price)) price = m == null ? 0 : m.Price;
                    sum += ui.Qty.Num * price;
                }
                sheet.SetTotal(sum > 0 ? "الإجمالي " + InvMath.Money(s, sum) : "");
            };

            Action addRow = () =>
            {
                var ui = new StockRow();
                ui.Pick = new Picker();
                ui.Pick.SetItems(MaterialItems(s, false, false, StoreKind.Factory));
                if (materialId != null) ui.Pick.SelectKey(materialId);
                ui.Qty = new QtyBox();
                ui.Qty.SetUnit(UnitOf(ui.Pick.SelectedKey));
                ui.Price = F.Input("", true);
                ui.Pick.Picked += item => ui.Qty.SetUnit(UnitOf(item == null ? null : item.Key));
                var host = new Grid { Margin = new Thickness(0, 0, 0, 6) };
                host.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                host.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(200) });
                host.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(96) });
                host.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(34) });
                host.Children.Add(ui.Pick);
                Grid.SetColumn(ui.Qty, 1); ui.Qty.Margin = new Thickness(6, 0, 0, 0); host.Children.Add(ui.Qty);
                Grid.SetColumn(ui.Price, 2); ui.Price.Margin = new Thickness(6, 0, 0, 0); host.Children.Add(ui.Price);
                ui.Qty.Changed += (a, b) => { if (refreshTotal != null) refreshTotal(); };
                ui.Price.TextChanged += (a, b) => { if (refreshTotal != null) refreshTotal(); };
                var del = Icons.With("close", "", false, (a, b) =>
                {
                    if (uis.Count <= 1) { ui.Qty.Clear(); ui.Price.Text = ""; return; }
                    rows.Children.Remove(host);
                    uis.Remove(ui);
                }, true);
                del.Margin = new Thickness(6, 0, 0, 0);
                Grid.SetColumn(del, 3);
                host.Children.Add(del);
                ui.Host = host;
                uis.Add(ui);
                rows.Children.Add(host);
                if (refreshTotal != null) refreshTotal();
            };

            var head = new Grid { Margin = new Thickness(0, 0, 0, 4) };
            head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(200) });
            head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(96) });
            head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(34) });
            var h1 = Ui.T("الخامة", 11, Ui.BrMute); head.Children.Add(h1);
            var h2 = Ui.T("الكمية", 11, Ui.BrMute); Grid.SetColumn(h2, 1); head.Children.Add(h2);
            var h3 = Ui.T("سعر الوحدة", 11, Ui.BrMute); Grid.SetColumn(h3, 2); head.Children.Add(h3);
            sheet.Body.Children.Add(F.Section("بنود التوريد"));
            sheet.Body.Children.Add(head);
            sheet.Body.Children.Add(rows);
            addRow();

            var addBtn = Icons.With("plus", "بند", false, (a, b) => addRow(), true);
            addBtn.HorizontalAlignment = HorizontalAlignment.Right;
            addBtn.Margin = new Thickness(0, 6, 0, 0);
            sheet.Body.Children.Add(addBtn);
            sheet.Body.Children.Add(F.Hint("سعر الوحدة لو سيبته فاضي بياخد سعر الخامة الحالي"));

            sheet.Body.Children.Add(F.Section("بيانات التوريد"));
            var supplier = F.Input("");
            var date = new DateBox(DateText());
            var note = F.Input("");
            sheet.Body.Children.Add(F.Row(
                F.Group("المورد", supplier),
                F.Group("التاريخ", date),
                F.Group("ملاحظة", note)));

            sheet.AddButton("save", "حفظ التوريد", true, (a, b) =>
            {
                var dt = date.Text;
                if (!F.IsDate(dt)) { sheet.Fail("التاريخ لازم يكون بصيغة 2026-12-10"); return; }
                int n = 0;
                foreach (var ui in uis)
                {
                    if (ui.Pick.Selected == null) continue;
                    if (ui.Qty.Invalid) { sheet.Fail("الكمية في بند مش مظبوطة — أرقام بس"); return; }
                    if (!ui.Qty.HasValue || ui.Qty.Num <= 0) continue;
                    InvMath.AddSupply(s, ui.Pick.SelectedKey, ui.Qty.Num, F.NumOrNull(ui.Price), F.Val(supplier), dt, F.Val(note));
                    n++;
                }
                if (n == 0) { sheet.Fail("اكتب كمية في بند واحد على الأقل"); return; }
                AppState.Save();
                AppState.Flash = "اتحفظ توريد " + n + " بند للمصنع";
                sheet.Ok = true;
                sheet.Close();
            });
            sheet.AddButton("close", "إلغاء", false, (a, b) => { sheet.Ok = false; sheet.Close(); });
            return sheet.Run();
        }

        // ---------------------------------------------------------------- transfer
        public static bool Transfer(Window owner, string materialId = null)
        {
            var s = AppState.State;
            if (InvMath.Live(s).Count == 0) { AppState.Flash = "ضيف الخامات الأول"; return false; }

            var sheet = new Sheet(owner, "تحويل للمطعم", 720, 500, "كل تحويل بيتخصم من المصنع ويتضاف لمخزن المطعم في نفس اللحظة");
            var rows = new StackPanel();
            var uis = new List<StockRow>();

            Action addRow = () =>
            {
                var ui = new StockRow();
                ui.Pick = new Picker();
                ui.Pick.SetItems(MaterialItems(s, false, false, StoreKind.Factory));
                if (materialId != null) ui.Pick.SelectKey(materialId);
                ui.Qty = new QtyBox();
                ui.Qty.SetUnit(UnitOf(ui.Pick.SelectedKey));
                ui.Pick.Picked += item => ui.Qty.SetUnit(UnitOf(item == null ? null : item.Key));
                var host = new Grid { Margin = new Thickness(0, 0, 0, 6) };
                host.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                host.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(200) });
                host.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(34) });
                host.Children.Add(ui.Pick);
                Grid.SetColumn(ui.Qty, 1); ui.Qty.Margin = new Thickness(6, 0, 0, 0); host.Children.Add(ui.Qty);
                var del = Icons.With("close", "", false, (a, b) =>
                {
                    if (uis.Count <= 1) { ui.Qty.Clear(); return; }
                    rows.Children.Remove(host);
                    uis.Remove(ui);
                }, true);
                del.Margin = new Thickness(6, 0, 0, 0);
                Grid.SetColumn(del, 2);
                host.Children.Add(del);
                ui.Host = host;
                uis.Add(ui);
                rows.Children.Add(host);
            };

            var head = new Grid { Margin = new Thickness(0, 0, 0, 4) };
            head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(200) });
            head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(34) });
            head.Children.Add(Ui.T("الخامة", 11, Ui.BrMute));
            var hq = Ui.T("الكمية", 11, Ui.BrMute); Grid.SetColumn(hq, 1); head.Children.Add(hq);
            sheet.Body.Children.Add(F.Section("بنود التحويل"));
            sheet.Body.Children.Add(head);
            sheet.Body.Children.Add(rows);
            addRow();

            var addBtn = Icons.With("plus", "بند", false, (a, b) => addRow(), true);
            addBtn.HorizontalAlignment = HorizontalAlignment.Right;
            addBtn.Margin = new Thickness(0, 6, 0, 0);
            sheet.Body.Children.Add(addBtn);

            sheet.Body.Children.Add(F.Section("بيانات التحويل"));
            var date = new DateBox(DateText());
            var note = F.Input("");
            sheet.Body.Children.Add(F.Row(F.Group("التاريخ", date), F.Group("ملاحظة", note)));

            sheet.AddButton("save", "تحويل", true, (a, b) =>
            {
                var dt = date.Text;
                if (!F.IsDate(dt)) { sheet.Fail("التاريخ لازم يكون بصيغة 2026-12-10"); return; }
                var wanted = new Dictionary<string, double>();
                var lines = new List<Tuple<string, double>>();
                foreach (var ui in uis)
                {
                    if (ui.Pick.Selected == null) continue;
                    if (ui.Qty.Invalid) { sheet.Fail("الكمية في بند مش مظبوطة — أرقام بس"); return; }
                    if (!ui.Qty.HasValue || ui.Qty.Num <= 0) continue;
                    var q = ui.Qty.Num;
                    var key = ui.Pick.SelectedKey;
                    if (!wanted.ContainsKey(key)) wanted[key] = 0;
                    wanted[key] += q;
                    lines.Add(Tuple.Create(key, q));
                }
                if (lines.Count == 0) { sheet.Fail("اكتب كمية في بند واحد على الأقل"); return; }
                var shortLines = new List<string>();
                foreach (var kv in wanted)
                {
                    var avail = InvMath.Balance(s, kv.Key, StoreKind.Factory);
                    if (kv.Value > avail + 1e-9)
                    {
                        var m = InvMath.Material(s, kv.Key);
                        shortLines.Add((m != null ? m.Name : kv.Key) + ": متاح " + InvMath.FmtNum(avail) + " ومطلوب " + InvMath.FmtNum(kv.Value));
                    }
                }
                if (shortLines.Count > 0) { sheet.Fail("المتاح في المصنع أقل من كده — " + string.Join("، ", shortLines)); return; }
                foreach (var l in lines) InvMath.Transfer(s, l.Item1, l.Item2, dt, F.Val(note));
                AppState.Save();
                AppState.Flash = "اتحول " + lines.Count + " بند للمطعم";
                sheet.Ok = true;
                sheet.Close();
            });
            sheet.AddButton("close", "إلغاء", false, (a, b) => { sheet.Ok = false; sheet.Close(); });
            return sheet.Run();
        }

        // ---------------------------------------------------------------- waste
        public static bool Waste(Window owner, StoreKind store, string materialId = null)
        {
            var s = AppState.State;
            if (InvMath.Live(s).Count == 0) { AppState.Flash = "ضيف الخامات الأول"; return false; }

            var sheet = new Sheet(owner, "هالك", 660, 500, "الهالك حركة لوحدها، وبيفضل منفصل عن العجز والزيادة في التقرير");
            var pick = new Picker();
            pick.SetItems(MaterialItems(s, false, false, store));
            if (materialId != null) pick.SelectKey(materialId);
            var storePick = StorePicker(store);
            var qty = new QtyBox();
            qty.SetUnit(UnitOf(pick.SelectedKey));
            pick.Picked += item => qty.SetUnit(UnitOf(item == null ? null : item.Key));
            var reason = new Picker();
            reason.SetItems(new List<PickerItem>
            {
                new PickerItem("تلف", "تلف", ""),
                new PickerItem("انتهاء صلاحية", "انتهاء صلاحية", ""),
                new PickerItem("كسر", "كسر", ""),
                new PickerItem("خطأ تحضير", "خطأ تحضير", ""),
                new PickerItem("رجوع من عميل", "رجوع من عميل", ""),
                new PickerItem("تاني", "سبب تاني", "اكتبه تحت")
            });
            var otherReason = F.Input("");
            var date = new DateBox(DateText());
            var note = F.Input("");

            sheet.Body.Children.Add(F.Section("بيانات الهالك"));
            sheet.Body.Children.Add(F.Row(F.Group("الخامة", pick), F.Group("المخزن", storePick)));
            sheet.Body.Children.Add(F.Row(F.Group("الكمية", qty), F.Group("السبب", reason)));
            sheet.Body.Children.Add(F.Group("سبب تاني (اختياري)", otherReason));
            sheet.Body.Children.Add(F.Row(F.Group("التاريخ", date), F.Group("ملاحظة", note)));

            sheet.AddButton("save", "حفظ الهالك", true, (a, b) =>
            {
                if (pick.Selected == null) { sheet.Fail("اختار الخامة"); return; }
                if (qty.Invalid) { sheet.Fail(qty.Error); return; }
                if (!qty.HasValue || qty.Num <= 0) { sheet.Fail("اكتب الكمية"); return; }
                var q = qty.Num;
                var dt = date.Text;
                if (!F.IsDate(dt)) { sheet.Fail("التاريخ لازم يكون بصيغة 2026-12-10"); return; }
                var why = F.Val(otherReason);
                if (why.Length == 0) why = reason.Selected == null ? "" : reason.Selected.Caption;
                if (why.Length == 0) { sheet.Fail("اختار السبب"); return; }
                InvMath.AddWaste(s, pick.SelectedKey, q, StoreOf(storePick), why, dt, F.Val(note));
                AppState.Save();
                AppState.Flash = "اتسجل هالك " + InvMath.FmtQty(s, InvMath.Material(s, pick.SelectedKey), q) + " — " + why;
                sheet.Ok = true;
                sheet.Close();
            });
            sheet.AddButton("close", "إلغاء", false, (a, b) => { sheet.Ok = false; sheet.Close(); });
            return sheet.Run();
        }

        // ---------------------------------------------------------------- prep recipes
        public static bool PrepRecipe(Window owner, string id)
        {
            var s = AppState.State;
            var existing = id == null ? null : s.PrepRecipes.FirstOrDefault(r => r.Id == id);
            var operating = InvMath.OperatingMaterials(s);
            if (operating.Count == 0)
            {
                // the sheet needs an operating material as its output; say it out loud and open the screen
                // that creates one instead of returning quietly
                AppState.Flash = "محتاج خامة تشغيلية الأول (من الخامات والوحدات: النوع = تشغيلية) وبعدها اعمل وصفة التحضير";
                var go = NoOperatingSheet(owner);
                if (go && owner is MainWindow) ((MainWindow)owner).Navigate("materials");
                return false;
            }

            try
            {
                return PrepRecipeSheet(owner, existing);
            }
            catch (Exception ex)
            {
                AppState.Error = "مش عارف أفتح وصفة التحضير: " + ex.Message;
                return false;
            }
        }

        /// <summary>True when he asked to go to the materials screen.</summary>
        private static bool NoOperatingSheet(Window owner)
        {
            var sheet = new Sheet(owner, "محتاج خامة تشغيلية", 560, 300,
                "وصفة التحضير بتحول خامات أساسية لخامة تشغيلية، ومحتاجة الخامة دي تكون موجودة الأول", "recipe");
            sheet.Body.Children.Add(Ui.T("روح للخامات والوحدات، اعمل خامة جديدة وخلي نوعها \"خامة تشغيلية\" — زي التومية أو الصلصة. بعدها ارجع هنا واعمل الوصفة، واختارها في خانة الخامة الناتجة.", 13, Ui.BrDim));
            var go = false;
            sheet.AddButton("unit", "افتح الخامات والوحدات", true, (a, b) => { go = true; sheet.Ok = true; sheet.Close(); });
            sheet.AddButton("close", "تمام", false, (a, b) => { sheet.Ok = false; sheet.Close(); });
            sheet.Run();
            return go;
        }

        private static bool PrepRecipeSheet(Window owner, PrepRecipe existing)
        {
            var s = AppState.State;

            var sheet = new Sheet(owner, existing == null ? "وصفة تحضير جديدة" : "تعديل وصفة تحضير", 720, 520,
                "خامات أساسية تتحول لخامة تشغيلية في المصنع");
            var name = F.Input(existing == null ? "" : existing.Name);
            var operating = InvMath.OperatingMaterials(s);
            var output = new Picker();
            output.SetItems(operating.Select(m => new PickerItem(m.Id, m.Name, InvMath.UnitLabel(s, m))).ToList());
            if (existing != null) output.SelectKey(existing.OutputMaterialId);
            var outQty = new QtyBox();
            outQty.SetUnit(UnitOf(output.SelectedKey));
            if (existing != null && existing.OutputQty > 0) outQty.Text = InvMath.Round(existing.OutputQty).ToString("0.###");
            output.Picked += item => outQty.SetUnit(UnitOf(item == null ? null : item.Key));
            var lines = new RecipeLineList(true, "خامة أساسية");
            lines.ItemsProvider = () => MaterialItems(s, false, false, StoreKind.Factory);
            if (existing != null && existing.Inputs.Count > 0)
                foreach (var l in existing.Inputs) lines.Add(l);
            else
                lines.Add(null);

            sheet.Body.Children.Add(F.Row(F.Group("اسم الوصفة", name), F.Group("الخامة الناتجة", output), F.Group("الكمية الناتجة", outQty)));
            sheet.Body.Children.Add(F.Group("الخامات الداخلة", lines, "نسبة الفقد بتتخصم زيادة على كل سطر لوحده، ولو فاضية بتاخد نسبة الخامة نفسها"));

            sheet.AddButton("save", "حفظ", true, (a, b) =>
            {
                var n = F.Val(name);
                if (n.Length == 0) { sheet.Fail("اكتب اسم الوصفة"); return; }
                if (output.Selected == null) { sheet.Fail("اختار الخامة الناتجة"); return; }
                if (outQty.Invalid) { sheet.Fail(outQty.Error); return; }
                if (!outQty.HasValue || outQty.Num <= 0) { sheet.Fail("اكتب الكمية الناتجة"); return; }
                var oq = outQty.Num;
                var inputLines = lines.Read();
                if (inputLines.Count == 0) { sheet.Fail("ضيف خامة واحدة على الأقل"); return; }
                var loop = InvMath.PrepCycle(s, existing == null ? null : existing.Id, output.SelectedKey, inputLines);
                if (loop != null) { sheet.Fail("مينفعش تتحفظ: الخامة هتبقى معتمدة على نفسها (" + loop + "). شيل الخامة دي من الخامات الداخلة"); return; }
                var r = existing;
                if (r == null)
                {
                    r = new PrepRecipe { Id = "p_" + Guid.NewGuid().ToString("N").Substring(0, 8) };
                    s.PrepRecipes.Add(r);
                }
                r.Name = n;
                r.OutputMaterialId = output.SelectedKey;
                r.OutputQty = InvMath.Round(oq);
                r.Inputs = inputLines;
                AppState.Save();
                AppState.Flash = "اتحفظت وصفة " + n;
                sheet.Ok = true;
                sheet.Close();
            });
            if (existing != null)
                sheet.AddButton("waste", "مسح الوصفة", false, (a, b) =>
                {
                    s.PrepRecipes.RemoveAll(x => x.Id == existing.Id);
                    AppState.Save();
                    AppState.Flash = "اتمسحت وصفة " + existing.Name;
                    sheet.Ok = true;
                    sheet.Close();
                });
            sheet.AddButton("close", "إلغاء", false, (a, b) => { sheet.Ok = false; sheet.Close(); });
            return sheet.Run();
        }

        public static bool RunPrep(Window owner, string id)
        {
            var s = AppState.State;
            var r = s.PrepRecipes.FirstOrDefault(x => x.Id == id);
            if (r == null) return false;
            var outMat = InvMath.Material(s, r.OutputMaterialId);

            var sheet = new Sheet(owner, "تشغيل " + r.Name, 620, 420, "بيتخصم من المصنع بالنسبة، وبيتضاف خامة تشغيلية");
            var qty = new QtyBox();
            qty.SetUnit(outMat == null ? null : InvMath.Unit(s, outMat.UnitId));
            qty.Text = InvMath.Round(r.OutputQty).ToString("0.###");
            sheet.Body.Children.Add(F.Group("الكمية الناتجة", qty));
            var preview = new StackPanel();
            sheet.Body.Children.Add(preview);

            Action refresh = () =>
            {
                preview.Children.Clear();
                var q = qty.HasValue ? qty.Num : 0;
                var factor = q > 0 && r.OutputQty > 0 ? q / r.OutputQty : 1;
                foreach (var inp in r.Inputs)
                {
                    var m = InvMath.Material(s, inp.MaterialId);
                    var need = InvMath.PrepNeed(s, inp, factor);
                    var avail = InvMath.Balance(s, inp.MaterialId, StoreKind.Factory);
                    var row = new Grid { Margin = new Thickness(0, 5, 0, 0) };
                    row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                    row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                    row.Children.Add(Ui.T(m == null ? "" : m.Name, 12, Ui.BrDim));
                    var v = Ui.Num("هياخد " + InvMath.FmtNum(need) + " — المتاح " + InvMath.FmtNum(avail), 12, need > avail + 1e-9 ? Ui.BrBad : Ui.BrMute);
                    Grid.SetColumn(v, 1);
                    row.Children.Add(v);
                    preview.Children.Add(row);
                }
            };
            qty.Changed += (a, b) => refresh();
            refresh();

            sheet.AddButton("check", "تشغيل", true, (a, b) =>
            {
                if (qty.Invalid) { sheet.Fail(qty.Error); return; }
                if (!qty.HasValue || qty.Num <= 0) { sheet.Fail("اكتب الكمية الناتجة"); return; }
                var q = qty.Num;
                var res = InvMath.RunPrep(s, r, q, InvMath.Today());
                if (!res.Ok) { sheet.Fail(res.Error + (res.Short.Count > 0 ? ": " + string.Join("، ", res.Short) : "")); return; }
                AppState.Save();
                AppState.Flash = "اتشغلت " + r.Name + " — طلع " + InvMath.FmtQty(s, outMat, q);
                sheet.Ok = true;
                sheet.Close();
            });
            sheet.AddButton("close", "إلغاء", false, (a, b) => { sheet.Ok = false; sheet.Close(); });
            return sheet.Run();
        }

        // ---------------------------------------------------------------- product recipes
        public static bool ProductRecipe(Window owner, long productId, List<RecipeLine> prefill = null, string source = "manual", string productName = null)
        {
            var s = AppState.State;
            var product = s.Products.FirstOrDefault(p => p.Id == productId);
            var name = product != null ? product.Name : (productName ?? ("منتج " + productId));
            var existing = s.ProductRecipes.FirstOrDefault(r => r.ProductId == productId);

            var sheet = new Sheet(owner, "وصفة " + name, 760, 540,
                "أي خامة، أساسية أو تشغيلية، وبأي عدد من السطور — بتتخصم من مخزن المطعم مع كل وحدة تتباع");
            var lines = new RecipeLineList(true, "خامة");
            lines.ItemsProvider = () => MaterialItems(s, false, false, StoreKind.Restaurant);

            var seed = prefill ?? (existing != null ? existing.Lines : null);
            if (seed != null && seed.Count > 0)
                foreach (var l in seed) lines.Add(l);
            else
                lines.Add(null);

            if (string.Equals(source, "cashier", StringComparison.OrdinalIgnoreCase))
            {
                var note = Ui.T("الوصفة دي مقترحة من وصفات الكاشير — راجعها واحفظها لو صح، ومش بتتحسب غير بعد الحفظ.", 12, Ui.BrWarn);
                note.Margin = new Thickness(0, 0, 0, 10);
                sheet.Body.Children.Add(note);
            }
            sheet.Body.Children.Add(lines);

            sheet.AddButton("save", "حفظ الوصفة", true, (a, b) =>
            {
                var l = lines.Read();
                if (l.Count == 0) { sheet.Fail("ضيف خامة واحدة على الأقل بكمية"); return; }
                var r = existing;
                if (r == null)
                {
                    r = new ProductRecipe { Id = "r_" + Guid.NewGuid().ToString("N").Substring(0, 8), ProductId = productId, ProductName = name };
                    s.ProductRecipes.Add(r);
                }
                r.ProductId = productId;
                r.ProductName = name;
                r.Lines = l;
                r.Confirmed = true;
                r.Source = source ?? "manual";
                AppState.Save();
                AppState.Flash = "اتحفظت وصفة " + name;
                sheet.Ok = true;
                sheet.Close();
            });
            if (existing != null)
                sheet.AddButton("waste", "مسح الوصفة", false, (a, b) =>
                {
                    s.ProductRecipes.RemoveAll(x => x.ProductId == productId);
                    AppState.Save();
                    AppState.Flash = "اتمسحت وصفة " + name;
                    sheet.Ok = true;
                    sheet.Close();
                });
            sheet.AddButton("close", "إلغاء", false, (a, b) => { sheet.Ok = false; sheet.Close(); });
            return sheet.Run();
        }

        public static bool Suggestions(Window owner)
        {
            var s = AppState.State;
            var sheet = new Sheet(owner, "مقترحات وصفات من الكاشير", 700, 480,
                "دي مجرد اقتراح من ingredients اللي في الكاشير — مش بتتحسب غير لما تراجعها وتحفظها");
            if (s.Suggestions.Count == 0)
            {
                sheet.Body.Children.Add(Ui.T("مفيش مقترحات. اضغط \"تحديث من الكاشير\" الأول.", 13, Ui.BrMute));
            }
            foreach (var sug in s.Suggestions)
            {
                var card = new Border
                {
                    Background = Ui.BrBg2,
                    BorderBrush = Ui.BrLine,
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(10),
                    Padding = new Thickness(12),
                    Margin = new Thickness(0, 0, 0, 8)
                };
                var g = new Grid();
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                var stack = new StackPanel();
                stack.Children.Add(Ui.T(sug.ProductName, 13, Ui.BrTxt, true));
                var summary = string.Join(" + ", sug.Lines.Select(l =>
                {
                    var m = InvMath.Material(s, l.MaterialId);
                    return (m != null ? m.Name : l.MaterialId) + " " + InvMath.FmtNum(l.Qty);
                }));
                var t = Ui.T(summary, 11.5, Ui.BrDim);
                t.Margin = new Thickness(0, 3, 0, 0);
                stack.Children.Add(t);
                g.Children.Add(stack);
                var open = Icons.With("edit", "راجع", false, (a, b) =>
                {
                    sheet.Ok = false;
                    sheet.Close();
                    ProductRecipe(owner, sug.ProductId, sug.Lines, "cashier", sug.ProductName);
                }, true);
                Grid.SetColumn(open, 1);
                g.Children.Add(open);
                card.Child = g;
                sheet.Body.Children.Add(card);
            }
            sheet.AddButton("close", "إغلاق", true, (a, b) => { sheet.Ok = false; sheet.Close(); });
            return sheet.Run();
        }

        public static bool RunPrepPicker(Window owner)
        {
            var s = AppState.State;
            if (s.PrepRecipes.Count == 0) { AppState.Flash = "اعمل وصفة تحضير الأول من شاشة وصفات التحضير"; return false; }
            var sheet = new Sheet(owner, "تشغيل وصفة تحضير", 560, 360);
            var pick = new Picker();
            pick.SetItems(s.PrepRecipes.Select(r => new PickerItem(r.Id, r.Name, "")).ToList());
            sheet.Body.Children.Add(F.Group("الوصفة", pick));
            string chosen = null;
            sheet.AddButton("check", "التالي", true, (a, b) => { chosen = pick.SelectedKey; sheet.Ok = true; sheet.Close(); });
            sheet.AddButton("close", "إلغاء", false, (a, b) => { sheet.Ok = false; sheet.Close(); });
            if (!sheet.Run() || chosen == null) return false;
            return RunPrep(owner, chosen);
        }

        // ---------------------------------------------------------------- cashier pull
        public static bool PullFromCashier(Window owner)
        {
            var s = AppState.State;
            if (string.IsNullOrWhiteSpace(s.Settings.CashierDbPath) && System.IO.File.Exists(CashierReader.DefaultDbPath()))
                s.Settings.CashierDbPath = CashierReader.DefaultDbPath();
            if (string.IsNullOrWhiteSpace(s.Settings.CashierDbPath))
            {
                AppState.Error = "حدد مسار قاعدة الكاشير في الإعدادات الأول";
                return false;
            }
            var data = CashierReader.Read(s.Settings.CashierDbPath, InvMath.Today());
            if (!data.Ok)
            {
                AppState.Error = "مش عارف أقرا قاعدة الكاشير: " + data.Error;
                return false;
            }
            AppState.Error = null;
            int newProducts = 0;
            foreach (var p in data.Products)
            {
                var ex = s.Products.FirstOrDefault(x => x.Id == p.Id);
                if (ex == null) { s.Products.Add(p); newProducts++; }
                else { ex.Name = p.Name; ex.Price = p.Price; ex.Category = p.Category; }
            }
            s.Suggestions = data.Suggestions;
            var res = InvMath.SyncSales(s, data.Orders, data.Returns, InvMath.Today());
            AppState.Save();
            var msg = "اتقرأ من الكاشير: " + data.Products.Count + " منتج، " + data.Orders.Count + " أوردر، " +
                      res.Created + " حركة استهلاك، " + s.Suggestions.Count + " مقترح وصفة";
            if (res.Missing.Count > 0) msg += " — " + res.Missing.Count + " منتج من غير وصفة مش بيسحب خامات";
            AppState.Flash = msg;
            return true;
        }
    }
}
