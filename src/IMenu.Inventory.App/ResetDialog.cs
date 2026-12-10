using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using IMenu.Inventory.Core;

namespace IMenu.Inventory.App
{
    /// <summary>
    /// "تصفير البيانات" exactly as approved: what goes, what stays, the backup file, and the
    /// typed word before the red button opens. The backup is written before anything is cleared.
    /// </summary>
    public static class ResetDialog
    {
        public static bool Show(Window owner)
        {
            var s = AppState.State;
            var sheet = new Sheet(owner, "تصفير البيانات", 560, 470, "مسح بيانات التجربة والبدء من أول", "alert", true);

            // ---- what goes
            sheet.Body.Children.Add(Ui.T("هيتمسح نهائياً من البرنامج", 13, Ui.BrBad, true));
            sheet.Body.Children.Add(new Border { Height = 1, Background = Ui.BrLine, Margin = new Thickness(0, 6, 0, 10) });

            int countDays = s.Counts == null ? 0 : s.Counts.Sum(d => d.Value == null ? 0 : d.Value.Count);
            sheet.Body.Children.Add(Row("الخامات", s.Materials.Count));
            sheet.Body.Children.Add(Row("المنتجات اللي جاية من الكاشير", s.Products.Count));
            sheet.Body.Children.Add(Row("وصفات التحضير", s.PrepRecipes.Count));
            sheet.Body.Children.Add(Row("وصفات المنتجات", s.ProductRecipes.Count));
            sheet.Body.Children.Add(Row("مقترحات الوصفات", s.Suggestions.Count));
            sheet.Body.Children.Add(Row("الحركات (توريد / تحويل / هالك / استهلاك)", s.Movements.Count));
            sheet.Body.Children.Add(Row("أيام الجرد اليومي", countDays));
            sheet.Body.Children.Add(Row("إقفالات الشهر", s.MonthCloses == null ? 0 : s.MonthCloses.Count));
            sheet.Body.Children.Add(Row("جرد الموبايل اللي وصل", s.Received == null ? 0 : s.Received.Count));
            sheet.Body.Children.Add(Row("ورديات الكاشير", s.Shifts == null ? 0 : s.Shifts.Count));

            // ---- what stays
            var keepTitle = Ui.T("هيفضل زي ما هو", 13, Ui.BrAcc, true);
            keepTitle.Margin = new Thickness(0, 16, 0, 0);
            sheet.Body.Children.Add(keepTitle);
            sheet.Body.Children.Add(new Border { Height = 1, Background = Ui.BrLine, Margin = new Thickness(0, 6, 0, 10) });

            var customUnits = s.Units == null ? 0 : s.Units.Count(u => !u.Builtin);
            sheet.Body.Children.Add(Keep("مسار قاعدة الكاشير", string.IsNullOrWhiteSpace(s.Settings.CashierDbPath) ? "لسه مش محدد" : "محفوظ"));
            sheet.Body.Children.Add(Keep("مفتاح ورديات الكاشير", string.IsNullOrWhiteSpace(s.Settings.ShiftKey) ? "لسه مش متولد" : "محفوظ"));
            sheet.Body.Children.Add(Keep("اسم وكود الموبايل", (s.Settings.SyncDisplayName ?? "—") + (string.IsNullOrWhiteSpace(s.Settings.SyncPairKey) ? "" : " • بكود")));
            sheet.Body.Children.Add(Keep("الوحدات", (s.Units == null ? 0 : s.Units.Count) + " وحدة، منها " + customUnits + " من عندك"));

            // ---- backup note
            var note = Ui.T("قبل أي مسح، البرنامج بيعمل نسخة كاملة في backups\\before-reset-" +
                            DateTime.Now.ToString("yyyy-MM-dd-HH-mm-ss") + ".json — النسخ دي مش بتتمسح لوحدها.", 11.5, Ui.BrDim);
            note.Margin = new Thickness(0, 14, 0, 0);
            sheet.Body.Children.Add(note);

            // ---- typed confirmation
            var confirm = F.Input("");
            var confirmGroup = F.Group("اكتب كلمة: تصفير", confirm, "الزرار الأحمر مش بيتفتح غير لما تكتبها");
            confirmGroup.Margin = new Thickness(0, 14, 0, 0);
            sheet.Body.Children.Add(confirmGroup);

            Button red = null;
            red = sheet.AddButton("waste", "تصفير دلوقتي", false, (a, b) =>
            {
                if ((confirm.Text ?? "").Trim() != "تصفير") { sheet.Fail("اكتب كلمة تصفير الأول"); return; }
                string backup;
                try
                {
                    backup = AppState.WipeWithBackup();
                }
                catch (Exception ex)
                {
                    sheet.Fail("مش عارف أعمل النسخة الاحتياطية، فممسحتش حاجة: " + ex.Message);
                    return;
                }
                AppState.Flash = "اتصفّرت البيانات — نسخة قبل التصفير في " + System.IO.Path.GetFileName(backup);
                sheet.Ok = true;
                sheet.Close();
            });
            // the same red look as the mock, and it stays shut until the word is typed
            var ink = Ui.B(Ui.Bg);
            red.Background = Ui.BrBad;
            red.BorderBrush = Ui.BrBad;
            red.IsEnabled = false;
            var row = new StackPanel { Orientation = Orientation.Horizontal };
            row.Children.Add(Icons.Icon("waste", 15, ink));
            var label = Ui.T("تصفير دلوقتي", 13, ink, true);
            label.Margin = new Thickness(6, 0, 0, 0);
            row.Children.Add(label);
            red.Content = row;
            confirm.TextChanged += (a, b) => { red.IsEnabled = (confirm.Text ?? "").Trim() == "تصفير"; };

            sheet.AddButton("close", "إلغاء", true, (a, b) => { sheet.Ok = false; sheet.Close(); });
            return sheet.Run();
        }

        private static FrameworkElement Row(string label, int value)
        {
            var g = new Grid { Margin = new Thickness(0, 0, 0, 7) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.Children.Add(Ui.T(label, 12.5, Ui.BrDim));
            var v = Ui.Num(value.ToString(), 12.5, value > 0 ? Ui.BrBad : Ui.BrMute, value > 0);
            Grid.SetColumn(v, 1);
            g.Children.Add(v);
            return g;
        }

        private static FrameworkElement Keep(string label, string value)
        {
            var g = new Grid { Margin = new Thickness(0, 0, 0, 7) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.Children.Add(Ui.T(label, 12.5, Ui.BrDim));
            var v = Ui.T(value, 12, Ui.BrAcc);
            Grid.SetColumn(v, 1);
            g.Children.Add(v);
            return g;
        }
    }
}
