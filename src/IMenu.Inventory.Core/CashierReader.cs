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
                data.Error = ex.Message;
            }
            finally
            {
                foreach (var f in new[] { tmp, tmp + "-wal", tmp + "-shm", tmp + "-journal" })
                    try { if (File.Exists(f)) File.Delete(f); } catch { }
            }
            return data;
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
                            Name = r["name"] == DBNull.Value ? "" : Convert.ToString(r["name"]),
                            Price = r["price"] == DBNull.Value ? 0 : Convert.ToDouble(r["price"]),
                            Category = r["category"] == DBNull.Value ? "" : Convert.ToString(r["category"])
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
            var list = new List<CashierReturn>();
            try
            {
                using (var cmd = cn.CreateCommand())
                {
                    cmd.CommandText = "SELECT id, orderId, items, createdAt FROM acc_returns WHERE date(createdAt)=date(@d) ORDER BY id";
                    cmd.Parameters.AddWithValue("@d", date);
                    using (var r = cmd.ExecuteReader())
                        while (r.Read())
                            list.Add(new CashierReturn
                            {
                                Id = Convert.ToInt64(r["id"]),
                                OrderId = r["orderId"] == DBNull.Value ? 0 : Convert.ToInt64(r["orderId"]),
                                Date = r["createdAt"] == DBNull.Value ? date : Convert.ToString(r["createdAt"]).Substring(0, Math.Min(10, Convert.ToString(r["createdAt"]).Length)),
                                Items = ParseItems(r["items"] == DBNull.Value ? "[]" : Convert.ToString(r["items"]))
                            });
                }
            }
            catch { /* the returns table only exists on newer cashiers */ }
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
                        while (r.Read()) stock[Convert.ToString(r["id"])] = Convert.ToString(r["name"]);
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
                                    ProductName = Convert.ToString(r["name"]),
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
                        if (el.TryGetProperty("name", out v) && v.ValueKind == JsonValueKind.String) name = v.GetString();
                        if (pid != 0 && qty > 0) list.Add(new CashierOrderItem { ProductId = pid, Qty = qty, Name = name ?? "" });
                    }
            }
            catch { }
            return list;
        }
    }
}
