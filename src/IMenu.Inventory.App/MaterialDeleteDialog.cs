using System.Windows;
using System.Windows.Controls;
using IMenu.Inventory.Core;

namespace IMenu.Inventory.App
{
    /// <summary>
    /// "حذف خامة" as he asked for it: one confirmation that says what the delete costs, and the same
    /// red the data reset uses. What it costs is counted from the state before anything changes, so
    /// the number in the dialog is the real number of recipes and saved counts that point at it.
    /// </summary>
    public static class MaterialDeleteDialog
    {
        public static bool Show(Window owner, InventoryState s, Material m)
        {
            if (m == null) return false;
            var impact = MaterialAdmin.Impact(s, m);
            var sheet = new Sheet(owner, "حذف خامة", 560, 430, "الحذف نهائي، والرجوع ليه من قايمة «محذوفة»", "waste", true);

            var name = Ui.T(m.Name ?? "", 15, Ui.BrTxt, true);
            sheet.Body.Children.Add(name);

            var lead = Ui.T("هتتشال من شاشة الخامات ومن كل شيت جرد جديد، ومش هتتحسب في أي إجمالي تاني.", 13, Ui.BrDim);
            lead.Margin = new Thickness(0, 6, 0, 0);
            lead.TextWrapping = TextWrapping.Wrap;
            sheet.Body.Children.Add(lead);

            sheet.Body.Children.Add(new Border { Height = 1, Background = Ui.BrLine, Margin = new Thickness(0, 12, 0, 12) });

            // what survives: the whole point of keeping the row
            var keep = Ui.T("اللي محفوظ بيفضل زي ما هو", 13, Ui.BrAcc, true);
            sheet.Body.Children.Add(keep);
            sheet.Body.Children.Add(Line("كل جرد أو حركة أو تحويل فات: بيفضل فيه اسم الخامة وأرقامه"));
            if (impact.Counts > 0) sheet.Body.Children.Add(Line("محفوظ عليها " + impact.Counts + " جرد"));
            if (impact.Movements > 0) sheet.Body.Children.Add(Line("عليها " + impact.Movements + " حركة مخزن"));
            if (impact.Recipes > 0) sheet.Body.Children.Add(Line("داخلة في " + impact.Recipes + " وصفة، والوصفة بتفضل زي ما هي"));

            var warn = Ui.T("ولو جاية من الموبايل، مش هترجع تاني مع المزامنة.", 13, Ui.BrWarn, true);
            warn.Margin = new Thickness(0, 12, 0, 0);
            warn.TextWrapping = TextWrapping.Wrap;
            sheet.Body.Children.Add(warn);

            var back = Ui.T("تقدر ترجّعها من قايمة «محذوفة» اللي تحت جدول الخامات.", 12, Ui.BrMute);
            back.Margin = new Thickness(0, 6, 0, 0);
            sheet.Body.Children.Add(back);

            var red = sheet.AddButton("waste", "حذف", false, (a, b) =>
            {
                var r = MaterialAdmin.Delete(AppState.State, m.Id);
                if (!r.Ok)
                {
                    sheet.Fail(string.IsNullOrEmpty(r.Refused) ? "مش عارف أحذف الخامة" : r.Refused);
                    return;
                }
                AppState.Save();
                AppState.Flash = "اتحذفت خامة " + r.Name + " — ترجّعها من «محذوفة»";
                sheet.Ok = true;
                sheet.Close();
            });
            // the same red look as the data reset
            var ink = Ui.BrOnAcc;
            red.Background = Ui.BrBad;
            red.BorderBrush = Ui.BrBad;
            var row = new StackPanel { Orientation = Orientation.Horizontal };
            row.Children.Add(Icons.Icon("waste", 15, ink));
            var label = Ui.T("حذف", 13, ink, true);
            label.Margin = new Thickness(6, 0, 0, 0);
            row.Children.Add(label);
            red.Content = row;

            sheet.AddButton("close", "إلغاء", true, (a, b) => { sheet.Ok = false; sheet.Close(); });
            return sheet.Run();
        }

        private static FrameworkElement Line(string text)
        {
            var t = Ui.T("• " + text, 12.5, Ui.BrDim);
            t.Margin = new Thickness(0, 6, 0, 0);
            t.TextWrapping = TextWrapping.Wrap;
            return t;
        }
    }
}
