using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace IMenu.Inventory.Core
{
    /// <summary>
    /// Reads the offline cashier's SQLite database. Read only: the file is copied first,
    /// so the live cashier is never locked and never written to.
    /// </summary>
    public static class CashierReader
    {
        public static CashierData Read(string dbPath, string date)
        {
            var data = new CashierData();
            if (string.IsNullOrWhiteSpace(dbPath)) { data.Error = "مفيش مسار لقاعدة الكاشير"; return data; }
            if (!File.Exists(dbPath)) { data.Error = "الملف مش موجود: " + dbPath; return data; }

            var tmp = Path.Combine(Path.GetTempPath(), "imenu-cashier-" + Guid.NewGuid().ToString("N") + ".db");
            try
            {
                File.Copy(dbPath, tmp, true);
                // a WAL-mode db keeps recent writes in -wal/-shm beside it: copy them too (read only, source untouched)
                foreach (var ext in new[] { "-wal", "-shm" })
                    if (File.Exists(dbPath + ext))
                        try { File.Copy(dbPath + ext, tmp + ext, true); } catch { }
                var cs = "Data Source=" + tmp + ";Version=3;Read Only=True;Pooling=False;";
                using (var cn = new SQLiteConnection(cs))
                {
                    cn.Open();
                    data.Products = ReadProducts(cn);
                    data.Orders = ReadOrders(cn, date);
                    data.Returns = ReadReturns(cn, date);
                    data.Suggestions = ReadSuggestions(cn, data.Products);
                }
                data.Ok = true;
            }
            catch (Exception ex)
            {
                data.Error = Explain(ex);
            }
            finally
            {
                foreach (var f in new[] { tmp, tmp + "-wal", tmp + "-shm", tmp + "-journal" })
                    try { if (File.Exists(f)) File.Delete(f); } catch { }
            }
            return data;
        }

        /// <summary>
        /// Where the one-file build records the native driver it unpacked (see App\Bundle.cs). Kept as a
        /// constant so both sides agree on the name; a constant is compiled in, so reading it here never
        /// needs the app assembly loaded.
        /// </summary>
        public const string InteropDataKey = "IMenuInventory.SQLiteInterop";

        /// <summary>
        /// On .NET Framework the native half of the driver, SQLite.Interop.dll, has to sit in x86\ or x64\
        /// beside the exe. Returns null when it is where the loader looks (or when the runtime sorts it out
        /// itself, as on .NET 8), else a plain Arabic sentence naming the file.
        /// </summary>
        public static string InteropProblem()
        {
#if NETFRAMEWORK
            try
            {
                // the one-file build unpacks it to app-data and points the provider there instead
                var bundled = AppDomain.CurrentDomain.GetData(InteropDataKey) as string;
                if (!string.IsNullOrEmpty(bundled) && File.Exists(bundled)) return null;
                var dir = AppDomain.CurrentDomain.BaseDirectory;
                if (File.Exists(Path.Combine(dir, "SQLite.Interop.dll"))) return null;
                var arch = Environment.Is64BitProcess ? "x64" : "x86";
                var expected = Path.Combine(dir, arch, "SQLite.Interop.dll");
                if (File.Exists(expected)) return null;
                return "ملف SQLite.Interop.dll مش موجود جنب البرنامج. لازم يكون في مجلد " + arch +
                       " جوه مجلد البرنامج: " + expected +
                       ". شغّل build-windows.cmd تاني، وبعدها افتح البرنامج من dist\\IMenuInventory.";
            }
            catch { return null; }
#else
            return null;
#endif
        }

        /// <summary>Plain Arabic instead of a raw HRESULT when the native driver is missing.</summary>
        private static string Explain(Exception ex)
        {
            var text = ex == null ? "" : ex.ToString();
            var problem = InteropProblem();
            var looksLikeInterop = text.IndexOf("SQLite.Interop", StringComparison.OrdinalIgnoreCase) >= 0
                                   || text.IndexOf("0x8007007E", StringComparison.OrdinalIgnoreCase) >= 0
                                   || text.IndexOf("Unable to load DLL", StringComparison.OrdinalIgnoreCase) >= 0;
            if (problem != null && looksLikeInterop) return problem;
            return ex == null ? "" : ex.Message;
        }

        /// <summary>The cashier stores product names and descriptions as JSON text {"ar":"..","en":".."}. Returns the Arabic text, else English, else the raw text.</summary>
        public static string Loc(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return "";
            var s = raw.Trim();
            if (s[0] != '{') return s;
            try
            {
                using (var doc = JsonDocument.Parse(s))
                {
                    JsonElement v;
                    if (doc.RootElement.TryGetProperty("ar", out v) && v.ValueKind == JsonValueKind.String && v.GetString().Trim().Length > 0) return v.GetString().Trim();
                    if (doc.RootElement.TryGetProperty("en", out v) && v.ValueKind == JsonValueKind.String && v.GetString().Trim().Length > 0) return v.GetString().Trim();
                }
            }
            catch { }
            return s;
        }

        /// <summary>Where the offline cashier keeps its database: %APPDATA%\iMenuData\database.db (SQLite exported by sql.js, no WAL).</summary>
        public static string DefaultDbPath()
        {
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "iMenuData", "database.db");
        }

        private static List<Product> ReadProducts(SQLiteConnection cn)
        {
            var list = new List<Product>();
            using (var cmd = cn.CreateCommand())
            {
                cmd.CommandText = "SELECT id, name, price, category FROM products";
                using (var r = cmd.ExecuteReader())
                    while (r.Read())
                        list.Add(new Product
                        {
                            Id = Convert.ToInt64(r["id"]),
                            Name = r["name"] == DBNull.Value ? "" : Loc(Convert.ToString(r["name"])),
                            Price = r["price"] == DBNull.Value ? 0 : Convert.ToDouble(r["price"]),
                            Category = r["category"] == DBNull.Value ? "" : Loc(Convert.ToString(r["category"]))
                        });
            }
            return list;
        }

        private static List<CashierOrder> ReadOrders(SQLiteConnection cn, string date)
        {
            var list = new List<CashierOrder>();
            using (var cmd = cn.CreateCommand())
            {
                cmd.CommandText = "SELECT id, items, totalPrice, createdAt FROM orders WHERE status='completed' AND date(createdAt)=date(@d) ORDER BY id";
                cmd.Parameters.AddWithValue("@d", date);
                using (var r = cmd.ExecuteReader())
                    while (r.Read())
                        list.Add(new CashierOrder
                        {
                            Id = Convert.ToInt64(r["id"]),
                            Total = r["totalPrice"] == DBNull.Value ? 0 : Convert.ToDouble(r["totalPrice"]),
                            CreatedAt = r["createdAt"] == DBNull.Value ? date : Convert.ToString(r["createdAt"]),
                            Items = ParseItems(r["items"] == DBNull.Value ? "[]" : Convert.ToString(r["items"]))
                        });
            }
            return list;
        }

        private static List<CashierReturn> ReadReturns(SQLiteConnection cn, string date)
        {
            // The cashier has no returns table. A return is an order that was cancelled or refunded and gave its
            // stock back: its stock_logs row has type 'refund'. The id is the order id, the date is the refund date.
            var list = new List<CashierReturn>();
            try
            {
                using (var cmd = cn.CreateCommand())
                {
                    cmd.CommandText = "SELECT o.id AS id, o.items AS items, MIN(l.date) AS refundedAt FROM orders o " +
                                      "JOIN stock_logs l ON l.orderId = o.id AND l.type = 'refund' " +
                                      "WHERE o.status IN ('canceled','cancelled','refunded') AND date(l.date) = date(@d) " +
                                      "GROUP BY o.id ORDER BY o.id";
                    cmd.Parameters.AddWithValue("@d", date);
                    using (var r = cmd.ExecuteReader())
                        while (r.Read())
                        {
                            var at = r["refundedAt"] == DBNull.Value ? date : Convert.ToString(r["refundedAt"]);
                            list.Add(new CashierReturn
                            {
                                Id = Convert.ToInt64(r["id"]),
                                OrderId = Convert.ToInt64(r["id"]),
                                Date = at.Length >= 10 ? at.Substring(0, 10) : date,
                                Items = ParseItems(r["items"] == DBNull.Value ? "[]" : Convert.ToString(r["items"]))
                            });
                        }
                }
            }
            catch { /* no stock_logs table: no returns */ }
            return list;
        }

        private static List<Suggestion> ReadSuggestions(SQLiteConnection cn, List<Product> products)
        {
            var list = new List<Suggestion>();
            var stock = new Dictionary<string, string>();
            try
            {
                using (var cmd = cn.CreateCommand())
                {
                    cmd.CommandText = "SELECT id, name FROM stock_items";
                    using (var r = cmd.ExecuteReader())
                        while (r.Read()) stock[Convert.ToString(r["id"])] = Loc(Convert.ToString(r["name"]));
                }
                using (var cmd = cn.CreateCommand())
                {
                    cmd.CommandText = "SELECT id, name, ingredients FROM products WHERE ingredients IS NOT NULL AND ingredients <> ''";
                    using (var r = cmd.ExecuteReader())
                        while (r.Read())
                        {
                            var raw = r["ingredients"] == DBNull.Value ? "" : Convert.ToString(r["ingredients"]);
                            if (string.IsNullOrWhiteSpace(raw)) continue;
                            var lines = new List<RecipeLine>();
                            try
                            {
                                using (var doc = JsonDocument.Parse(raw))
                                    foreach (var el in doc.RootElement.EnumerateArray())
                                    {
                                        string sid = null; double qty = 1;
                                        JsonElement v;
                                        if (el.TryGetProperty("stockItem", out v) && v.ValueKind != JsonValueKind.Null) sid = v.ToString();
                                        else if (el.TryGetProperty("stockItemId", out v) && v.ValueKind != JsonValueKind.Null) sid = v.ToString();
                                        if (el.TryGetProperty("quantity", out v) && v.ValueKind == JsonValueKind.Number) qty = v.GetDouble();
                                        if (sid != null && stock.ContainsKey(sid)) lines.Add(new RecipeLine { MaterialId = stock[sid], Qty = qty });
                                    }
                            }
                            catch { }
                            if (lines.Count > 0)
                                list.Add(new Suggestion
                                {
                                    ProductId = Convert.ToInt64(r["id"]),
                                    ProductName = Loc(Convert.ToString(r["name"])),
                                    Lines = lines
                                });
                        }
                }
            }
            catch { }
            return list;
        }

        private static List<CashierOrderItem> ParseItems(string raw)
        {
            var list = new List<CashierOrderItem>();
            try
            {
                using (var doc = JsonDocument.Parse(raw ?? "[]"))
                    foreach (var el in doc.RootElement.EnumerateArray())
                    {
                        long pid = 0; double qty = 0; string name = "";
                        JsonElement v;
                        if (el.TryGetProperty("productId", out v) && v.ValueKind != JsonValueKind.Null) pid = v.GetInt64();
                        else if (el.TryGetProperty("id", out v) && v.ValueKind != JsonValueKind.Null) pid = v.GetInt64();
                        if (el.TryGetProperty("qty", out v) && v.ValueKind == JsonValueKind.Number) qty = v.GetDouble();
                        else if (el.TryGetProperty("quantity", out v) && v.ValueKind == JsonValueKind.Number) qty = v.GetDouble();
                        if (el.TryGetProperty("name", out v)) name = v.ValueKind == JsonValueKind.String ? Loc(v.GetString()) : (v.ValueKind == JsonValueKind.Object ? Loc(v.GetRawText()) : "");
                        if (pid != 0 && qty > 0) list.Add(new CashierOrderItem { ProductId = pid, Qty = qty, Name = name ?? "" });
                    }
            }
            catch { }
            return list;
        }
    }
}
