using System;
using System.Collections.Generic;
using System.Linq;
using IMenu.Inventory.Core;

namespace IMenu.Inventory.App
{
    /// <summary>Demo data for the first-run walkthrough (settings can load it or wipe it).</summary>
    public static class DemoData
    {
        public static InventoryState Build()
        {
            var s = InventoryState.CreateEmpty();
            var d0 = InvMath.Today();
            var d1 = InvMath.ShiftDate(d0, -1);
            var d2 = InvMath.ShiftDate(d0, -2);
            s.Settings.Branch = "شارع التسعين";
            s.Settings.CashierDbPath = IMenu.Inventory.Core.CashierReader.DefaultDbPath();

            void M(string id, string name, string kind, string unit, double price, double alert, string section, double loss = 0)
                => s.Materials.Add(new Material { Id = id, Name = name, Kind = kind, UnitId = unit, Price = price, Alert = alert, Section = section, LossPct = loss });

            M("m_garlic", "ثوم", "base", "u_kg", 42, 5, "خضار");
            M("m_salt", "ملح", "base", "u_kg", 8, 2, "بقالة");
            M("m_oil", "زيت ذرة", "base", "u_l", 68, 4, "بقالة");
            M("m_meat", "لحم شاورما", "base", "u_kg", 340, 8, "لحوم", 8);
            M("m_bread", "عيش بلدي", "base", "u_pc", 1.5, 60, "مخبوزات");
            M("m_tomato", "طماطم", "base", "u_kg", 18, 5, "خضار");
            M("m_onion", "بصل", "base", "u_kg", 12, 4, "خضار");
            M("m_cheese", "جبنة موزاريلا", "base", "u_kg", 210, 3, "ألبان");
            M("m_flour", "دقيق", "base", "u_kg", 22, 10, "بقالة");
            M("m_toum", "تومية", "operating", "u_kg", 78, 1, "خامات تشغيل", 3);
            M("m_sauce", "صوص بيتزا", "operating", "u_kg", 34, 1, "خامات تشغيل");

            s.Products = new List<Product>
            {
                new Product { Id = 11, Name = "ساندوتش شاورما", Price = 95, Category = "ساندوتشات" },
                new Product { Id = 12, Name = "ساندوتش شاورما دوبل", Price = 140, Category = "ساندوتشات" },
                new Product { Id = 21, Name = "بيتزا مارجريتا وسط", Price = 160, Category = "بيتزا" },
                new Product { Id = 22, Name = "بيتزا شاورما وسط", Price = 210, Category = "بيتزا" },
                new Product { Id = 31, Name = "بطاطس مقلية", Price = 45, Category = "سايد" }
            };

            s.PrepRecipes.Add(new PrepRecipe
            {
                Id = "p_toum", Name = "تومية", OutputMaterialId = "m_toum", OutputQty = 10,
                Inputs = new List<RecipeLine> {
                    new RecipeLine { MaterialId = "m_garlic", Qty = 8 },
                    new RecipeLine { MaterialId = "m_salt", Qty = 1 },
                    new RecipeLine { MaterialId = "m_oil", Qty = 1 } }
            });
            s.PrepRecipes.Add(new PrepRecipe
            {
                Id = "p_sauce", Name = "صوص بيتزا", OutputMaterialId = "m_sauce", OutputQty = 10,
                Inputs = new List<RecipeLine> {
                    new RecipeLine { MaterialId = "m_tomato", Qty = 7 },
                    new RecipeLine { MaterialId = "m_onion", Qty = 1 },
                    new RecipeLine { MaterialId = "m_oil", Qty = 0.5 } }
            });

            s.ProductRecipes.Add(new ProductRecipe
            {
                Id = "pr1", ProductId = 11, ProductName = "ساندوتش شاورما",
                Lines = new List<RecipeLine> {
                    new RecipeLine { MaterialId = "m_meat", Qty = 0.12 },
                    new RecipeLine { MaterialId = "m_bread", Qty = 1 },
                    new RecipeLine { MaterialId = "m_toum", Qty = 0.03 } }
            });
            s.ProductRecipes.Add(new ProductRecipe
            {
                Id = "pr2", ProductId = 21, ProductName = "بيتزا مارجريتا وسط",
                Lines = new List<RecipeLine> {
                    new RecipeLine { MaterialId = "m_flour", Qty = 0.25 },
                    new RecipeLine { MaterialId = "m_cheese", Qty = 0.15 },
                    new RecipeLine { MaterialId = "m_sauce", Qty = 0.12 } }
            });

            InvMath.AddSupply(s, "m_garlic", 40, 42, "سوق الخضار", d2);
            InvMath.AddSupply(s, "m_salt", 10, null, "", d2);
            InvMath.AddSupply(s, "m_oil", 30, 68, "", d2);
            InvMath.AddSupply(s, "m_meat", 60, 340, "اللحوم الطازة", d1);
            InvMath.AddSupply(s, "m_bread", 600, null, "", d1);
            InvMath.AddSupply(s, "m_tomato", 25, null, "", d2);
            InvMath.AddSupply(s, "m_onion", 20, null, "", d2);
            InvMath.AddSupply(s, "m_cheese", 20, null, "", d1);
            InvMath.AddSupply(s, "m_flour", 50, null, "", d1);

            InvMath.RunPrep(s, s.PrepRecipes[0], 10, d2);
            InvMath.RunPrep(s, s.PrepRecipes[1], 10, d1);

            InvMath.Transfer(s, "m_toum", 4, d1);
            InvMath.Transfer(s, "m_toum", 2, d0);
            InvMath.Transfer(s, "m_sauce", 5, d1);
            InvMath.Transfer(s, "m_sauce", 2, d0);
            InvMath.Transfer(s, "m_meat", 20, d1);
            InvMath.Transfer(s, "m_meat", 15, d0);
            InvMath.Transfer(s, "m_bread", 200, d1);
            InvMath.Transfer(s, "m_bread", 150, d0);
            InvMath.Transfer(s, "m_cheese", 8, d1);
            InvMath.Transfer(s, "m_cheese", 6, d0);
            InvMath.Transfer(s, "m_flour", 20, d1);
            InvMath.Transfer(s, "m_flour", 15, d0);

            var orders = new List<CashierOrder>
            {
                new CashierOrder { Id = 1043, Total = 860, CreatedAt = d0 + " 12:40:00", Items = new List<CashierOrderItem> {
                    new CashierOrderItem { ProductId = 11, Qty = 5 }, new CashierOrderItem { ProductId = 21, Qty = 2 }, new CashierOrderItem { ProductId = 31, Qty = 1 } } },
                new CashierOrder { Id = 1044, Total = 560, CreatedAt = d0 + " 13:15:00", Items = new List<CashierOrderItem> {
                    new CashierOrderItem { ProductId = 12, Qty = 3 }, new CashierOrderItem { ProductId = 22, Qty = 1 } } },
                new CashierOrder { Id = 1045, Total = 215, CreatedAt = d0 + " 14:30:00", Items = new List<CashierOrderItem> {
                    new CashierOrderItem { ProductId = 11, Qty = 1 }, new CashierOrderItem { ProductId = 31, Qty = 1 } } }
            };
            InvMath.SyncSales(s, orders, new List<CashierReturn>(), d0);

            InvMath.AddWaste(s, "m_toum", 0.15, StoreKind.Restaurant, "تلف", d0, "طبق رجع من الصالة");
            InvMath.AddWaste(s, "m_meat", 0.4, StoreKind.Restaurant, "تقطيع وتنضيف", d0);
            InvMath.AddWaste(s, "m_garlic", 1.2, StoreKind.Factory, "تقطيع وتنضيف", d0);

            var lines = InvMath.StocktakeLines(s, StoreKind.Restaurant, d1);
            var actuals = new Dictionary<string, double?>();
            foreach (var l in lines)
            {
                if (l.Ins == 0 && l.Outs == 0) continue;
                actuals[l.MaterialId] = Math.Round(l.Expected * (l.MaterialId == "m_meat" ? 0.97 : 1), 3);
            }
            InvMath.SaveCount(s, StoreKind.Restaurant, d1, actuals, "جرد إقفال اليوم");
            return s;
        }
    }
}
