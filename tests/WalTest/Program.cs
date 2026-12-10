using System;
using System.Data.SQLite;
using System.IO;
using IMenu.Inventory.Core;
class T
{
    static void Main()
    {
        var db = Path.Combine(Path.GetTempPath(), "waltest-" + Guid.NewGuid().ToString("N") + ".db");
        using (var cn = new SQLiteConnection("Data Source=" + db + ";Version=3;"))
        {
            cn.Open();
            void X(string q) { using (var c = cn.CreateCommand()) { c.CommandText = q; c.ExecuteNonQuery(); } }
            X("PRAGMA journal_mode=WAL");
            X("PRAGMA wal_autocheckpoint=0");
            // schema as in imenu-offline server.js (master): names are JSON {"ar","en"}, stock_logs carries refunds
            X("CREATE TABLE products(id INTEGER PRIMARY KEY,name TEXT,price REAL,category TEXT,ingredients TEXT)");
            X("CREATE TABLE stock_items(id INTEGER PRIMARY KEY,name TEXT)");
            X("CREATE TABLE stock_logs(id INTEGER PRIMARY KEY,stockItem INTEGER,changeAmount REAL,type TEXT,orderId INTEGER,date TEXT)");
            X("CREATE TABLE orders(id INTEGER PRIMARY KEY,items TEXT,totalPrice REAL,createdAt TEXT,status TEXT)");
            X("INSERT INTO stock_items VALUES(5,'{\"ar\":\"لحمة\",\"en\":\"Beef\"}')");
            X("INSERT INTO products(name,price,category,ingredients) VALUES('{\"ar\":\"برجر\",\"en\":\"Burger\"}',60,'ساندوتش','[{\"stockItem\":5,\"quantity\":0.15}]')");
            var today = DateTime.Now.ToString("yyyy-MM-dd");
            X("INSERT INTO orders VALUES(1,'[{\"productId\":1,\"qty\":2,\"name\":\"Burger\"}]',120,'" + today + " 10:00:00','completed')");
            X("INSERT INTO orders VALUES(2,'[{\"productId\":1,\"qty\":1}]',60,'" + today + " 11:00:00','canceled')");
            X("INSERT INTO stock_logs VALUES(1,5,0.15,'refund',2,'" + today + " 11:05:00')");
            Console.WriteLine("wal file exists: " + File.Exists(db + "-wal") + ", size " + (File.Exists(db + "-wal") ? new FileInfo(db + "-wal").Length : 0) + ", db size " + new FileInfo(db).Length);
            var d = CashierReader.Read(db, DateTime.Now.ToString("yyyy-MM-dd"));
            Console.WriteLine("ok=" + d.Ok + " products=" + d.Products.Count + " err=" + d.Error);
            Console.WriteLine(d.Ok && d.Products.Count == 1 ? "PASS wal rows read" : "FAIL wal rows read");
            Console.WriteLine(d.Products[0].Name == "برجر" ? "PASS product name decoded from JSON: " + d.Products[0].Name : "FAIL name: " + d.Products[0].Name);
            Console.WriteLine(d.Orders.Count == 1 && d.Orders[0].Items.Count == 1 && d.Orders[0].Items[0].Qty == 2 ? "PASS completed order only, items parsed" : "FAIL orders " + d.Orders.Count);
            Console.WriteLine(d.Returns.Count == 1 && d.Returns[0].OrderId == 2 ? "PASS refund read from stock_logs" : "FAIL returns " + d.Returns.Count);
            Console.WriteLine(d.Suggestions.Count == 1 && d.Suggestions[0].ProductName == "برجر" && d.Suggestions[0].Lines.Count == 1 && d.Suggestions[0].Lines[0].MaterialId == "لحمة" ? "PASS suggestion from ingredients" : "FAIL suggestions " + d.Suggestions.Count);
            Console.WriteLine("source wal still present: " + File.Exists(db + "-wal"));
        }
    }
}
