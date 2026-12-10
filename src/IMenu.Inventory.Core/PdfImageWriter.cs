using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace IMenu.Inventory.Core
{
    /// <summary>
    /// Writes a PDF where every page is one full-page JPEG. No external library, so it runs
    /// on .NET Framework 4.8 and 32-bit Windows without shipping anything extra.
    /// Arabic text is shaped by WPF before it reaches here: the page is rendered to a bitmap,
    /// so the PDF always looks exactly like the page on screen.
    /// </summary>
    public static class PdfImageWriter
    {
        public static void Write(string path, IList<byte[]> jpegs, int pixelWidth, int pixelHeight, double pageWidthPt, double pageHeightPt)
        {
            if (jpegs == null || jpegs.Count == 0) throw new ArgumentException("لا توجد صفحات");
            var inv = CultureInfo.InvariantCulture;

            using (var fs = new FileStream(path, FileMode.Create, FileAccess.Write))
            {
                Action<string> W = s =>
                {
                    var bytes = Encoding.ASCII.GetBytes(s);
                    fs.Write(bytes, 0, bytes.Length);
                };
                Func<double, string> N = d => d.ToString("0.###", inv);

                W("%PDF-1.4\n");
                fs.WriteByte(0x25); fs.WriteByte(0xE2); fs.WriteByte(0xE3); fs.WriteByte(0xCF); fs.WriteByte(0xD3);
                W("\n");

                int pageCount = jpegs.Count;
                int firstPageObj = 3;
                int objectCount = 2 + pageCount * 3;
                var offsets = new long[objectCount + 1];

                var kids = new StringBuilder();
                for (int i = 0; i < pageCount; i++) kids.Append(firstPageObj + i * 3).Append(" 0 R ");

                offsets[1] = fs.Position;
                W("1 0 obj\n<< /Type /Catalog /Pages 2 0 R >>\nendobj\n");

                offsets[2] = fs.Position;
                W("2 0 obj\n<< /Type /Pages /Count " + pageCount.ToString(inv) + " /Kids [" + kids.ToString().Trim() + "] >>\nendobj\n");

                for (int i = 0; i < pageCount; i++)
                {
                    int pageId = firstPageObj + i * 3;
                    int contentId = pageId + 1;
                    int imageId = pageId + 2;

                    offsets[pageId] = fs.Position;
                    W(pageId + " 0 obj\n<< /Type /Page /Parent 2 0 R /MediaBox [0 0 " + N(pageWidthPt) + " " + N(pageHeightPt) +
                      "] /Resources << /XObject << /Im0 " + imageId + " 0 R >> >> /Contents " + contentId + " 0 R >>\nendobj\n");

                    var content = "q\n" + N(pageWidthPt) + " 0 0 " + N(pageHeightPt) + " 0 0 cm\n/Im0 Do\nQ\n";
                    var contentBytes = Encoding.ASCII.GetBytes(content);
                    offsets[contentId] = fs.Position;
                    W(contentId + " 0 obj\n<< /Length " + contentBytes.Length.ToString(inv) + " >>\nstream\n");
                    fs.Write(contentBytes, 0, contentBytes.Length);
                    W("endstream\nendobj\n");

                    var jpg = jpegs[i];
                    offsets[imageId] = fs.Position;
                    W(imageId + " 0 obj\n<< /Type /XObject /Subtype /Image /Width " + pixelWidth.ToString(inv) +
                      " /Height " + pixelHeight.ToString(inv) + " /ColorSpace /DeviceRGB /BitsPerComponent 8" +
                      " /Filter /DCTDecode /DecodeParms << /ColorTransform 1 >> /Length " + jpg.Length.ToString(inv) + " >>\nstream\n");
                    fs.Write(jpg, 0, jpg.Length);
                    W("\nendstream\nendobj\n");
                }

                long xref = fs.Position;
                W("xref\n0 " + (objectCount + 1).ToString(inv) + "\n");
                W("0000000000 65535 f \n");
                for (int id = 1; id <= objectCount; id++)
                    W(offsets[id].ToString("0000000000", inv) + " 00000 n \n");
                W("trailer\n<< /Size " + (objectCount + 1).ToString(inv) + " /Root 1 0 R >>\nstartxref\n" +
                  xref.ToString(inv) + "\n%%EOF\n");
            }
        }
    }
}
