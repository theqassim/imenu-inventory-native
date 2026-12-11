using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using IMenu.Inventory.Core;

namespace IMenu.Inventory.App
{
    /// <summary>
    /// Printed pages in the same shape as the cashier's reports: a white sheet, a ruled table with
    /// vertical lines, thousands separators and ج.م, totals under the table and signature lines.
    /// Pages are rendered to a bitmap and written straight to a PDF in Downloads, like the
    /// stocktake app does, or sent to a printer through the normal Windows dialog.
    /// </summary>
    public static class Printing
    {
        public const double PageW = 793.7;   // A4 at 96 dpi
        public const double PageH = 1122.5;
        private const double PxScale = 2.0;  // 192 dpi in the PDF

        // the sheet is white in both themes, so its ink comes from the palette's print tokens
        private static readonly Brush Ink = Ui.Token("printInk");
        private static readonly Brush InkDim = Ui.Token("printInkDim");
        private static readonly Brush Rule = new SolidColorBrush(Color.FromRgb(0x9C, 0xA3, 0xAB));
        private static readonly Brush HeadBg = new SolidColorBrush(Color.FromRgb(0xEE, 0xF1, 0xF5));
        // the one red on a printed sheet: a negative المبيع, which is a shortage
        private static readonly Brush PrintBad = new SolidColorBrush(Color.FromRgb(0xB8, 0x33, 0x1F));
        private static readonly Brush FootBg = new SolidColorBrush(Color.FromRgb(0xF7, 0xF9, 0xFB));

        private static TextBlock T(string text, double size, Brush brush, bool bold = false, bool num = false)
        {
            var t = new TextBlock
            {
                Text = text ?? "",
                FontFamily = Ui.Font,
                FontSize = size,
                Foreground = brush,
                FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal,
                TextWrapping = TextWrapping.NoWrap,
                TextTrimming = TextTrimming.CharacterEllipsis,
                TextAlignment = TextAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center
            };
            if (num) { t.FlowDirection = FlowDirection.LeftToRight; t.FontFamily = Ui.NumFont; }
            return t;
        }

        private static Border Cell(UIElement child, bool head, bool last, bool compact = false)
        {
            var vpad = head ? (compact ? 4 : 6) : (compact ? 3 : 5);
            return new Border
            {
                Background = head ? HeadBg : Brushes.Transparent,
                BorderBrush = Rule,
                BorderThickness = new Thickness(last ? 0 : 0.7, 0, 0, 0.7),
                Padding = new Thickness(5, vpad, 5, vpad),
                Child = child
            };
        }

        // ------------------------------------------------------------------ count sheet
        public static List<UIElement> CountPages(InventoryState s, StoreKind store, string date, bool blank, IList<string> shiftIds = null)
        {
            var want = InvMath.Normalize(shiftIds);
            var span = InvMath.Span(s, want);
            var saved = InvMath.CountFor(s, store, date, want);
            var phoneDay = store == StoreKind.Restaurant ? InvMath.PhoneDay(s, date) : null;
            var lines = InvMath.StocktakeLines(s, store, date, want, saved == null ? null : saved.Id,
                                               phoneDay == null ? null : phoneDay.PhoneRows);
            var rows = new List<string[]>();
            foreach (var l in lines)
            {
                var m = InvMath.Material(s, l.MaterialId);
                var prior = saved == null ? null : saved.Lines.FirstOrDefault(x => x.MaterialId == l.MaterialId);
                var actual = prior != null && prior.Actual.HasValue ? prior.Actual.Value : (double?)null;
                var diff = actual.HasValue ? InvMath.Round(actual.Value - l.Expected) : (double?)null;
                var value = diff.HasValue ? InvMath.Round(diff.Value * (m != null ? m.Price : 0)) : (double?)null;
                var u = InvMath.Unit(s, m == null ? null : m.UnitId);
                rows.Add(new[]
                {
                    l.Name,
                    InvMath.UnitLabel(s, m),
                    Qty.FormatRtl(l.Opening, u),
                    l.Ins != 0 ? Qty.FormatRtl(l.Ins, u) : "—",
                    l.Outs != 0 ? Qty.FormatRtl(-l.Outs, u) : "—",
                    l.Waste != 0 ? Qty.FormatRtl(-l.Waste, u) : "—",
                    Qty.FormatRtl(l.Expected, u),
                    blank || !actual.HasValue ? "" : Qty.FormatRtl(actual.Value, u),
                    blank || !diff.HasValue ? "" : Qty.FormatRtl(diff.Value, u),
                    blank || !value.HasValue ? "" : InvMath.FmtNum(value.Value)
                });
            }

            var totals = new List<string>();
            if (saved != null && !blank)
            {
                totals.Add("إجمالي العجز: " + InvMath.Money(s, Math.Abs(saved.Totals.Shortage)));
                totals.Add("إجمالي الزيادة: " + InvMath.Money(s, saved.Totals.Surplus));
                var wasteValue = 0.0;
                foreach (var l in lines)
                {
                    var m = InvMath.Material(s, l.MaterialId);
                    wasteValue += l.Waste * (m != null ? m.Price : 0);
                }
                totals.Add("قيمة الهالك: " + InvMath.Money(s, InvMath.Round(wasteValue)));
                totals.Add("بنود معدودة: " + saved.Totals.Counted + " من " + saved.Totals.Items);
            }
            else
            {
                var wasteValue = 0.0;
                foreach (var l in lines)
                {
                    var m = InvMath.Material(s, l.MaterialId);
                    wasteValue += l.Waste * (m != null ? m.Price : 0);
                }
                totals.Add("قيمة الهالك: " + InvMath.Money(s, InvMath.Round(wasteValue)));
            }

            var storeName = store == StoreKind.Factory ? "المصنع" : "المطعم";
            var scoped = span.Any && !blank;
            var title = (blank ? "ورقة جرد فاضية — " : "جرد ") + storeName + " — " + date +
                        (scoped ? " — ورديات " + span.Label : "");
            var subtitle = blank
                ? "تُكتب الكميات الفعلية بخط اليد، وتُدخل بعدها في البرنامج"
                : (saved == null ? "لسه ما اتحفظش جرد في اليوم ده — المتوقع محسوب من الحركات" : "اتحفظ في " + saved.SavedAt.ToString("dd/MM/yyyy HH:mm"));
            if (scoped)
                subtitle = "الورديات: " + span.Label + (span.Timed ? " — من " + span.From.ToString("HH:mm") + " لـ " + span.To.ToString("HH:mm") : "") +
                           " • " + subtitle;

            // the one explicit line about how the non-sale movements were attributed
            var footNote = scoped
                ? (span.Timed
                    ? "المبيعات محسوبة على وردياتها، والحركات غير البيعية (توريد / تحويل / هالك / تحضير) محسوبة بالوقت من " +
                      span.From.ToString("HH:mm") + " لـ " + span.To.ToString("HH:mm") +
                      ". أي حركة اتسجلت بره الفترة دي مش داخلة في الجرد ده." +
                      (span.From.Date != span.To.Date
                          ? " الوردية دي بتعدي نص الليل، فالأوردرات والحركات اللي بعد 12 بالليل بتتحسب على اليوم اللي بعده."
                          : "")
                    : "المبيعات محسوبة على وردياتها، والحركات غير البيعية مش داخلة لأن وقت الورديات مش معروف.")
                : null;

            var headers = new[] { "الخامة", "الوحدة", "افتتاحي", "وارد", "منصرف", "هالك", "المتوقع", "الفعلي", "الفرق", "القيمة" };
            var widths = new[] { 2.2, 0.9, 0.85, 0.8, 0.8, 0.8, 0.9, 0.95, 0.9, 1.0 };
            return TablePages(title, subtitle, headers, widths, rows, totals, footNote);
        }

        // ------------------------------------------------------------------ monthly close
        public static List<UIElement> MonthPages(InventoryState s, string month)
        {
            var mc = InvMath.MonthlyClose(s, month);
            var pages = new List<UIElement>();
            foreach (var store in new[] { StoreKind.Factory, StoreKind.Restaurant })
            {
                var rows = new List<string[]>();
                foreach (var r in mc.Rows[store])
                {
                    var m = InvMath.Material(s, r.MaterialId);
                    if (Math.Abs(r.Expected) < 0.0005 && r.Waste < 0.0005) continue;
                    rows.Add(new[]
                    {
                        r.Name,
                        InvMath.UnitLabel(s, m),
                        InvMath.FmtNum(r.Expected),
                        InvMath.FmtNum(InvMath.Round(r.Expected * (m != null ? m.Price : 0))),
                        InvMath.FmtNum(r.Waste),
                        InvMath.FmtNum(InvMath.Round(r.Waste * (m != null ? m.Price : 0)))
                    });
                }
                var totals = new List<string>
                {
                    "قيمة المخزن آخر الشهر: " + InvMath.Money(s, mc.Value[store]),
                    "هالك الشهر: " + InvMath.Money(s, mc.WasteValue[store])
                };
                var headers = new[] { "الخامة", "الوحدة", "الرصيد", "القيمة", "هالك الشهر", "قيمة الهالك" };
                var widths = new[] { 2.4, 0.9, 1.0, 1.1, 1.0, 1.1 };
                pages.AddRange(TablePages("الجرد الشهري — " + (store == StoreKind.Factory ? "المصنع" : "المطعم") + " — " + month,
                    "أرصدة آخر الشهر وإقفال الشهر", headers, widths, rows, totals, null));
            }
            return pages;
        }

        /// <summary>
        /// The daily report: the day exactly as the phone sent it, printed in the app's own words.
        /// المبيع is the phone's own difference and it stays negative when he counted more than the
        /// books expected - that negative is the shortage he chose to keep, so nothing clamps it and
        /// there is no زيادة column. Units that cannot be split print whole numbers (DailyReport.Num).
        /// </summary>
        public static List<UIElement> DailyReportPages(InventoryState s, ReceivedDay day, StoreKind store)
        {
            var lines = DailyReport.Lines(day);
            var rows = new List<string[]>();
            foreach (var l in lines)
            {
                rows.Add(new[]
                {
                    l.Name,
                    DailyReport.Num(l, l.Opening),
                    DailyReport.Num(l, l.Added),
                    DailyReport.Num(l, l.Waste),
                    DailyReport.Num(l, l.Counted),
                    DailyReport.Num(l, l.Sold)
                });
            }
            // no unit column: every quantity now carries its unit inside the number
            var headers = new[] { "الخامة", "الافتتاحي", "وارد", "هالك", "العد", "المبيع" };
            var widths = new[] { 2.0, 1.3, 1.2, 1.0, 1.3, 1.35 };
            var title = "تقرير الجرد اليومي — " + (store == StoreKind.Factory ? "المصنع" : "المطعم") +
                        " — " + DailyReport.DateLabel(day);
            Func<int, int, string, Brush> ink = (r, c, text) =>
                c == 5 && !string.IsNullOrEmpty(text) && text.StartsWith("-", StringComparison.Ordinal) ? PrintBad : null;
            return TablePages(title, DailyReport.Subtitle(day), headers, widths, rows,
                DailyReport.Totals(day),
                "نظام الجرد المرتبط بالكاشير • الكميات بالوحدة المكتوبة في عمود الوحدة • المبيع = الافتتاحي + وارد − هالك − العد",
                DailyReport.Notes(day), "ملاحظات الجرد من الموبايل", ink, true, false, 34, 45);
        }

        // ------------------------------------------------------------------ generic table pages
        private static List<UIElement> TablePages(string docTitle, string subtitle, string[] headers, double[] widths,
                                                 List<string[]> rows, List<string> totals, string footNote,
                                                 List<string> notes = null, string notesTitle = null,
                                                 Func<int, int, string, Brush> ink = null, bool compact = false,
                                                 bool numLtr = true, int firstCap = 22, int restCap = 31)
        {
            var pages = new List<UIElement>();
            int pageCount = EstimatePages(rows.Count, firstCap, restCap);
            int index = 0;
            int pageNo = 1;
            while (true)
            {
                int cap = pageNo == 1 ? firstCap : restCap;
                var chunk = rows.Skip(index).Take(cap).ToList();
                int offset = index;
                index += chunk.Count;
                bool last = index >= rows.Count;
                pages.Add(Page(docTitle, subtitle, headers, widths, chunk, last ? totals : null, last ? footNote : null,
                               pageNo, pageCount, last ? notes : null, notesTitle, ink, offset, compact, numLtr));
                if (last) break;
                pageNo++;
            }
            return pages;
        }

        private static int EstimatePages(int rowCount, int firstCap, int restCap)
        {
            if (rowCount <= firstCap) return 1;
            var left = rowCount - firstCap;
            return 1 + (int)Math.Ceiling(left / (double)restCap);
        }

        private static UIElement Page(string docTitle, string subtitle, string[] headers, double[] widths,
                                      List<string[]> chunk, List<string> totals, string footNote, int pageNo, int pageCount,
                                      List<string> notes, string notesTitle, Func<int, int, string, Brush> ink,
                                      int rowOffset, bool compact, bool numLtr)
        {
            var s = AppState.State;
            var root = new Grid { Background = Brushes.White, Width = PageW, Height = PageH, FlowDirection = FlowDirection.RightToLeft };
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            // header
            var head = new Grid { Margin = new Thickness(34, 30, 34, 10) };
            head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var titles = new StackPanel();
            var brand = T("I-Menu  ·  نظام الجرد", 10.5, InkDim, true);
            brand.Margin = new Thickness(0, 0, 0, 6);
            titles.Children.Add(brand);
            titles.Children.Add(T(docTitle, 17, Ink, true));
            var sub = T(subtitle, 10.5, InkDim);
            sub.Margin = new Thickness(0, 4, 0, 0);
            titles.Children.Add(sub);
            head.Children.Add(titles);

            var meta = new StackPanel { VerticalAlignment = VerticalAlignment.Bottom };
            if (!string.IsNullOrEmpty(s.Settings.Branch))
                meta.Children.Add(T(s.Settings.Branch, 11, Ink, false));
            var printed = T("طُبع " + DateTime.Now.ToString("dd/MM/yyyy HH:mm"), 10.5, InkDim);
            printed.Margin = new Thickness(0, 3, 0, 0);
            meta.Children.Add(printed);
            var pg = T("صفحة " + pageNo + " من " + pageCount, 10.5, InkDim);
            pg.Margin = new Thickness(0, 3, 0, 0);
            meta.Children.Add(pg);
            Grid.SetColumn(meta, 1);
            head.Children.Add(meta);
            Grid.SetRow(head, 0);
            root.Children.Add(head);

            // table
            var table = new Grid { Margin = new Thickness(34, 4, 34, 8), VerticalAlignment = VerticalAlignment.Top };
            for (int i = 0; i < widths.Length; i++)
                table.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(widths[i], GridUnitType.Star) });
            for (int r = 0; r <= chunk.Count; r++)
                table.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            for (int c = 0; c < headers.Length; c++)
            {
                var cell = Cell(T(headers[c], 10.5, Ink, true), true, c == headers.Length - 1, compact);
                Grid.SetRow(cell, 0);
                Grid.SetColumn(cell, c);
                table.Children.Add(cell);
            }
            for (int r = 0; r < chunk.Count; r++)
            {
                var row = chunk[r];
                for (int c = 0; c < headers.Length; c++)
                {
                    var text = c < row.Length ? row[c] : "";
                    // a compound quantity ("6 كجم و750 جرام") is Arabic text with numbers inside it, so
                    // it reads right to left; forcing it left to right would print جرام first
                    var isNum = c >= 2 && numLtr;
                    var brush = ink != null ? ink(rowOffset + r, c, text) : null;
                    var cell = Cell(T(text, 10.5, brush ?? Ink, c == 0, isNum), false, c == headers.Length - 1, compact);
                    Grid.SetRow(cell, r + 1);
                    Grid.SetColumn(cell, c);
                    table.Children.Add(cell);
                }
            }
            Grid.SetRow(table, 1);
            root.Children.Add(table);

            // totals + signatures (last page only)
            var bottom = new StackPanel { Margin = new Thickness(34, 0, 34, 0) };
            if (totals != null && totals.Count > 0)
            {
                var tot = new Grid();
                tot.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                tot.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                var box = new StackPanel
                {
                    HorizontalAlignment = HorizontalAlignment.Left,
                    Margin = new Thickness(0, 6, 0, 0)
                };
                foreach (var line in totals)
                {
                    var t = T(line, 11.5, Ink, true);
                    t.TextAlignment = TextAlignment.Right;
                    t.Margin = new Thickness(0, 2, 0, 2);
                    box.Children.Add(t);
                }
                Grid.SetColumn(box, 1);
                tot.Children.Add(box);
                bottom.Children.Add(tot);
            }
            if (notes != null && notes.Count > 0)
            {
                var noteBox = new StackPanel { HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 10, 0, 0) };
                if (!string.IsNullOrEmpty(notesTitle))
                {
                    var h = T(notesTitle, 10.5, InkDim, true);
                    h.Margin = new Thickness(0, 0, 0, 3);
                    noteBox.Children.Add(h);
                }
                foreach (var line in notes)
                {
                    var t = T(line, 10.5, Ink);
                    t.Margin = new Thickness(0, 1, 0, 1);
                    noteBox.Children.Add(t);
                }
                bottom.Children.Add(noteBox);
            }
            var sig = new Grid { Margin = new Thickness(0, 34, 0, 6) };
            var labels = new[] { "توقيع المسؤول", "توقيع الكاشير", "التاريخ" };
            for (int i = 0; i < labels.Length; i++)
            {
                sig.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                var b = new Border
                {
                    BorderBrush = Rule,
                    BorderThickness = new Thickness(0, 0.8, 0, 0),
                    Margin = new Thickness(i == 0 ? 0 : 22, 0, i == labels.Length - 1 ? 0 : 22, 0),
                    Padding = new Thickness(0, 6, 0, 0),
                    Child = T(labels[i], 10.5, InkDim)
                };
                Grid.SetColumn(b, i);
                sig.Children.Add(b);
            }
            bottom.Children.Add(sig);
            Grid.SetRow(bottom, 2);
            root.Children.Add(bottom);

            // footer
            var foot = new Border
            {
                Background = FootBg,
                BorderBrush = Rule,
                BorderThickness = new Thickness(0, 0.8, 0, 0),
                Padding = new Thickness(34, 6, 34, 6),
                Margin = new Thickness(0, 6, 0, 0),
                Child = FootText(footNote)
            };
            Grid.SetRow(foot, 3);
            root.Children.Add(foot);
            return root;
        }

        /// <summary>The footer line. A note about the shift window is long, so it wraps instead of being cut.</summary>
        private static TextBlock FootText(string footNote)
        {
            if (string.IsNullOrEmpty(footNote)) return T("نظام الجرد المرتبط بالكاشير", 9.5, InkDim);
            var t = T(footNote, 9.5, InkDim);
            t.TextWrapping = TextWrapping.Wrap;
            t.TextTrimming = TextTrimming.None;
            return t;
        }

        // ------------------------------------------------------------------ output
        public static string DownloadsDir()
        {
            try
            {
                var p = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
                if (!Directory.Exists(p)) Directory.CreateDirectory(p);
                if (Directory.Exists(p)) return p;
            }
            catch { }
            return AppState.DataDir;
        }

        public static string UniquePath(string dir, string baseName, string ext)
        {
            var safe = string.Join("_", (baseName ?? "تقرير").Split(Path.GetInvalidFileNameChars()));
            var path = Path.Combine(dir, safe + ext);
            int n = 2;
            while (File.Exists(path))
            {
                path = Path.Combine(dir, safe + " (" + n + ")" + ext);
                n++;
            }
            return path;
        }

        public static byte[] RenderJpeg(UIElement page)
        {
            var host = new Border { Background = Brushes.White, Child = page };
            host.Measure(new Size(PageW, PageH));
            host.Arrange(new Rect(0, 0, PageW, PageH));
            host.UpdateLayout();
            var rtb = new RenderTargetBitmap((int)Math.Round(PageW * PxScale), (int)Math.Round(PageH * PxScale), 96 * PxScale, 96 * PxScale, PixelFormats.Pbgra32);
            rtb.Render(host);
            var enc = new JpegBitmapEncoder { QualityLevel = 88 };
            enc.Frames.Add(BitmapFrame.Create(rtb));
            using (var ms = new MemoryStream())
            {
                enc.Save(ms);
                return ms.ToArray();
            }
        }

        /// <summary>Writes the pages as one PDF in Downloads and returns the full path.</summary>
        public static string SavePdf(IList<UIElement> pages, string baseName)
        {
            var dir = DownloadsDir();
            var path = UniquePath(dir, baseName, ".pdf");
            var jpegs = new List<byte[]>();
            foreach (var p in pages) jpegs.Add(RenderJpeg(p));
            PdfImageWriter.Write(path, jpegs,
                (int)Math.Round(PageW * PxScale), (int)Math.Round(PageH * PxScale),
                595.28, 841.89);
            return path;
        }

        public static bool PrintPages(Window owner, IList<UIElement> pages, string jobName)
        {
            var dlg = new PrintDialog();
            if (dlg.ShowDialog() != true) return false;
            var doc = new FixedDocument();
            doc.DocumentPaginator.PageSize = new Size(PageW, PageH);
            foreach (var p in pages)
            {
                var fp = new FixedPage { Width = PageW, Height = PageH, Background = Brushes.White };
                p.Measure(new Size(PageW, PageH));
                p.Arrange(new Rect(0, 0, PageW, PageH));
                fp.Children.Add(p);
                var content = new PageContent();
                ((IAddChild)content).AddChild(fp);
                doc.Pages.Add(content);
            }
            dlg.PrintDocument(doc.DocumentPaginator, jobName);
            return true;
        }
    }
}
