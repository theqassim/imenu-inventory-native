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
            X("CREATE TABLE products(id INTEGER PRIMARY KEY,name TEXT,price REAL,category TEXT,ingredients TEXT)");
            X("CREATE TABLE orders(id INTEGER PRIMARY KEY,items TEXT,totalPrice REAL,createdAt TEXT,status TEXT)");
            X("INSERT INTO products(name,price,category) VALUES('برجر',60,'ساندوتش')");
            Console.WriteLine("wal file exists: " + File.Exists(db + "-wal") + ", size " + (File.Exists(db + "-wal") ? new FileInfo(db + "-wal").Length : 0) + ", db size " + new FileInfo(db).Length);
            var d = CashierReader.Read(db, DateTime.Now.ToString("yyyy-MM-dd"));
            Console.WriteLine("ok=" + d.Ok + " products=" + d.Products.Count + " err=" + d.Error);
            Console.WriteLine(d.Ok && d.Products.Count == 1 ? "PASS wal rows read" : "FAIL");
            Console.WriteLine("source wal still present: " + File.Exists(db + "-wal"));
        }
    }
}
