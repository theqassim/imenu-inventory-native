using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using IMenu.Inventory.Core;

namespace IMenu.Inventory.App
{
    /// <summary>
    /// The unit dialog exactly as approved: the built-in pairs, his own units with long-press delete,
    /// and "إضافة وحدة جديدة".
    /// </summary>
    public static class UnitPickerDialog
    {
        public static bool Show(Window owner, string currentId, out string pickedId)
        {
            var s = AppState.State;
            string result = currentId;
            bool chosen = false;

            var sheet = new Sheet(owner, "تحديد الوحدة", 560, 520);
            var builtinHost = new StackPanel();
            var customHost = new StackPanel();
            var addBox = new StackPanel { Visibility = Visibility.Collapsed };
            // the units list is a list like any other: it gets the same box
            var search = new SearchBox("ابحث باسم الوحدة", 508);
            search.Margin = new Thickness(0, 0, 0, 10);

            Action render = null;
            render = () =>
            {
                builtinHost.Children.Clear();
                customHost.Children.Clear();

                var q = search.Text;
                foreach (var u in s.Units.Where(x => x.Builtin && InvMath.SearchHit(x.Name + " " + (x.SubName ?? ""), q)))
                    builtinHost.Children.Add(RowFor(u, false, id =>
                    {
                        result = id;
                        chosen = true;
                        sheet.Ok = true;
                        sheet.Close();
                    }, sheet, render));

                var custom = s.Units.Where(x => !x.Builtin && InvMath.SearchHit(x.Name + " " + (x.SubName ?? ""), q)).ToList();
                if (custom.Count == 0)
                {
                    var empty = Ui.T(q.Trim().Length > 0 ? "مفيش وحدة بالاسم ده" : "لسه مفيش وحدات مضافة", 12, Ui.BrMute);
                    empty.HorizontalAlignment = HorizontalAlignment.Center;
                    empty.Margin = new Thickness(0, 8, 0, 8);
                    customHost.Children.Add(empty);
                }
                foreach (var u in custom)
                    customHost.Children.Add(RowFor(u, true, id =>
                    {
                        result = id;
                        chosen = true;
                        sheet.Ok = true;
                        sheet.Close();
                    }, sheet, render));
            };

            search.Changed += (a, b) => render();
            sheet.Body.Children.Add(search);
            sheet.Body.Children.Add(builtinHost);

            var hint = Ui.T("وحداتك المضافة • اضغط مطولاً للحذف", 11, Ui.BrMute);
            hint.HorizontalAlignment = HorizontalAlignment.Center;
            hint.Margin = new Thickness(0, 10, 0, 6);
            sheet.Body.Children.Add(hint);

            sheet.Body.Children.Add(new ScrollViewer
            {
                MaxHeight = 210,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Content = customHost
            });

            // --- add form -------------------------------------------------
            var nameBox = F.Input("", false, "جركن");
            var subBox = F.Input("", false, "ملي");
            var perBox = F.Input("", true, "20");
            addBox.Children.Add(F.Group("اسم الوحدة", nameBox));
            addBox.Children.Add(F.Row(
                F.Group("الوحدة الصغيرة منها (اختياري)", subBox),
                F.Group("كام فيها", perBox)));

            var addForm = new StackPanel();
            addForm.Children.Add(new Border { Height = 1, Background = Ui.BrLine, Margin = new Thickness(0, 4, 0, 10) });
            addForm.Children.Add(addBox);
            var createBtn = Icons.With("plus", "إضافة", true, (a, b) =>
            {
                var name = F.Val(nameBox);
                if (name.Length == 0) { sheet.Fail("اكتب اسم الوحدة"); return; }
                if (s.Units.Any(u => u.Name == name)) { sheet.Fail("فيه وحدة بالاسم ده"); return; }
                double per = F.Num(perBox);
                var sub = F.Val(subBox);
                if (sub.Length > 0 && per <= 0) { sheet.Fail("اكتب كام " + sub + " في " + name); return; }
                s.Units.Add(new Unit
                {
                    Id = "u_" + Guid.NewGuid().ToString("N").Substring(0, 6),
                    Name = name,
                    SubName = sub,
                    SubPer = sub.Length > 0 ? per : 0,
                    Builtin = false
                });
                AppState.Save();
                AppState.Flash = "اتضافت وحدة " + name;
                sheet.Fail("");
                nameBox.Text = ""; subBox.Text = ""; perBox.Text = "";
                addForm.Visibility = Visibility.Collapsed;
                render();
            });
            addForm.Children.Add(createBtn);
            addForm.Visibility = Visibility.Collapsed;

            var addBtn = Icons.With("plus", "إضافة وحدة جديدة", true, (a, b) =>
            {
                addForm.Visibility = addForm.Visibility == Visibility.Visible ? Visibility.Collapsed : Visibility.Visible;
            });
            addBtn.HorizontalAlignment = HorizontalAlignment.Stretch;
            addBtn.HorizontalContentAlignment = HorizontalAlignment.Center;
            addBtn.Margin = new Thickness(0, 10, 0, 0);
            sheet.Body.Children.Add(addBtn);
            sheet.Body.Children.Add(addForm);

            render();
            sheet.AddButton("close", "إغلاق", false, (a, b) => { sheet.Ok = false; sheet.Close(); });
            sheet.Run();
            pickedId = result;
            return chosen;
        }

        private static UIElement RowFor(Unit u, bool custom, Action<string> pick, Window host, Action refresh)
        {
            var row = new Border
            {
                Background = custom ? Ui.BrPanel2 : Ui.BrBg2,
                BorderBrush = Ui.BrLine,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(12, 9, 12, 9),
                Margin = new Thickness(0, 0, 0, 6),
                Cursor = Cursors.Hand
            };
            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var ico = Icons.Icon(u.SubPer > 0 ? "unit" : "box", 15, Ui.BrDim);
            ico.Margin = new Thickness(0, 0, 8, 0);
            g.Children.Add(ico);

            var cap = Ui.T(u.Caption(), 13, Ui.BrTxt, false);
            Grid.SetColumn(cap, 1);
            g.Children.Add(cap);

            if (custom)
            {
                var del = Icons.Icon("close", 12, Ui.BrMute);
                del.Margin = new Thickness(8, 0, 0, 0);
                Grid.SetColumn(del, 2);
                g.Children.Add(del);
            }
            row.Child = g;

            // short click picks, long press (700ms) asks to delete a custom unit
            var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(700) };
            bool fired = false;
            timer.Tick += (s, e) =>
            {
                timer.Stop();
                fired = true;
                if (custom) ConfirmDelete(u, host, refresh);
            };
            row.PreviewMouseLeftButtonDown += (s, e) => { fired = false; if (custom) timer.Start(); };
            row.PreviewMouseLeftButtonUp += (s, e) =>
            {
                timer.Stop();
                if (!fired) pick(u.Id);
            };
            row.MouseLeave += (s, e) => timer.Stop();
            row.MouseEnter += (s, e) => row.Background = Ui.BrPanel2;
            row.MouseLeave += (s, e) => row.Background = custom ? Ui.BrPanel2 : Ui.BrBg2;
            return row;
        }

        private static void ConfirmDelete(Unit u, Window host, Action refresh)
        {
            var s = AppState.State;
            var used = s.Materials.Where(m => m.UnitId == u.Id).Select(m => m.Name).ToList();
            if (used.Count > 0)
            {
                var warn = new Sheet(host, "الوحدة مستخدمة", 460, 240);
                warn.Body.Children.Add(Ui.T("الوحدة " + u.Name + " مستخدمة في: " + string.Join("، ", used.Take(6)) +
                                            ". غيّر وحدة الخامات دي الأول.", 13, Ui.BrDim));
                warn.AddButton("check", "تمام", true, (a, b) => { warn.Ok = false; warn.Close(); });
                warn.Run();
                return;
            }
            var sheet = new Sheet(host, "حذف وحدة", 460, 240);
            sheet.Body.Children.Add(Ui.T("تحذف وحدة " + u.Name + "؟ الخامات القديمة اللي استخدمتها مش هتتغير.", 13, Ui.BrDim));
            sheet.AddButton("check", "حذف", true, (a, b) =>
            {
                s.Units.RemoveAll(x => x.Id == u.Id);
                AppState.Save();
                AppState.Flash = "اتحذفت وحدة " + u.Name;
                sheet.Ok = true;
                sheet.Close();
            });
            sheet.AddButton("close", "إلغاء", false, (a, b) => { sheet.Ok = false; sheet.Close(); });
            sheet.Run();
            if (sheet.Ok && refresh != null) refresh();
        }
    }
}
