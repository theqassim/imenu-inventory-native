using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using IMenu.Inventory.Core;

namespace IMenu.Inventory.App
{
    public class MainWindow : Window
    {
        private readonly ContentControl _host = new ContentControl();
        private readonly StackPanel _nav = new StackPanel();
        private readonly TextBlock _title = Ui.T("الرئيسية", 19, Ui.BrTxt, true);
        private readonly TextBlock _sub = Ui.T("", 12, Ui.BrMute);
        private readonly StackPanel _topRight = Ui.HStack();
        private readonly Dictionary<string, Button> _navButtons = new Dictionary<string, Button>();
        private string _route = "dashboard";
        private readonly TextBlock _flash = Ui.T("", 12, Ui.BrAcc);
        private readonly Border _flashBox = new Border { Visibility = Visibility.Collapsed, CornerRadius = new CornerRadius(8), Padding = new Thickness(10, 6, 10, 6), Margin = new Thickness(0, 8, 0, 0), HorizontalAlignment = HorizontalAlignment.Right };

        public MainWindow()
        {
            Title = "I-Menu Inventory";
            Width = 1360; Height = 880; MinWidth = 1080; MinHeight = 680;
            Background = Ui.BrBg;
            FlowDirection = FlowDirection.RightToLeft;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            FontFamily = Ui.Font;
            Content = Build();
            Navigate("dashboard");
        }

        private UIElement Build()
        {
            var root = new Grid();
            root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(236) });
            root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            // sidebar on the right in RTL: first column is right
            var side = new Border
            {
                Background = Ui.BrBg2,
                BorderBrush = Ui.BrLine,
                BorderThickness = new Thickness(1, 0, 0, 0),
                Padding = new Thickness(12, 16, 12, 12)
            };
            var sideStack = new StackPanel();
            var brand = Ui.HStack();
            var mark = new Border
            {
                Width = 36, Height = 36, CornerRadius = new CornerRadius(11),
                Background = new LinearGradientBrush(Ui.Acc, Color.FromRgb(0x2B, 0x7F, 0x9E), 45),
                Child = Ui.T("ج", 17, Ui.B(Color.FromRgb(4, 18, 15)), true),
                VerticalAlignment = VerticalAlignment.Center
            };
            ((TextBlock)mark.Child).HorizontalAlignment = HorizontalAlignment.Center;
            brand.Children.Add(mark);
            var brandText = new StackPanel { Margin = new Thickness(10, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
            brandText.Children.Add(Ui.T("نظام الجرد", 14, Ui.BrTxt, true));
            brandText.Children.Add(Ui.T("مرتبط بالكاشير", 11, Ui.BrMute));
            brand.Children.Add(brandText);
            sideStack.Children.Add(brand);

            AddGroup(sideStack, "الشغل اليومي");
            AddNav(sideStack, "dashboard", "الرئيسية");
            AddNav(sideStack, "count", "الجرد اليومي");
            AddNav(sideStack, "monthly", "الجرد الشهري");
            AddNav(sideStack, "sales", "المبيعات والاستهلاك");
            AddGroup(sideStack, "المخازن");
            AddNav(sideStack, "factory", "مخزن المصنع");
            AddNav(sideStack, "transfers", "التحويلات للمطعم");
            AddGroup(sideStack, "التعريفات");
            AddNav(sideStack, "materials", "الخامات والوحدات");
            AddNav(sideStack, "prep", "وصفات التحضير");
            AddNav(sideStack, "recipes", "وصفات المنتجات");
            AddGroup(sideStack, "النظام");
            AddNav(sideStack, "archive", "الأرشيف");
            AddNav(sideStack, "settings", "الإعدادات");
            side.Child = sideStack;
            Grid.SetColumn(side, 0);
            root.Children.Add(side);

            var main = new Grid();
            main.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            main.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            var header = new Grid { Margin = new Thickness(24, 18, 24, 12) };
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var titles = new StackPanel();
            titles.Children.Add(_title);
            titles.Children.Add(_sub);
            _flashBox.Background = Ui.BrPanel2; _flashBox.BorderBrush = Ui.BrAcc2; _flashBox.BorderThickness = new Thickness(1); _flashBox.Child = _flash;
            titles.Children.Add(_flashBox);
            header.Children.Add(titles);
            _topRight.VerticalAlignment = VerticalAlignment.Top;
            Grid.SetColumn(_topRight, 1);
            header.Children.Add(_topRight);
            main.Children.Add(header);

            var scroll = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Padding = new Thickness(24, 4, 24, 32),
                Content = _host
            };
            Grid.SetRow(scroll, 1);
            main.Children.Add(scroll);
            Grid.SetColumn(main, 1);
            root.Children.Add(main);
            return root;
        }

        private void AddGroup(Panel panel, string text)
        {
            var t = Ui.T(text, 10, Ui.BrMute);
            t.Margin = new Thickness(11, 14, 11, 5);
            panel.Children.Add(t);
        }

        private void AddNav(Panel panel, string route, string label)
        {
            var b = Ui.Btn(label);
            b.HorizontalContentAlignment = HorizontalAlignment.Right;
            b.HorizontalAlignment = HorizontalAlignment.Stretch;
            b.Margin = new Thickness(0, 1, 0, 1);
            b.Background = Brushes.Transparent;
            b.BorderBrush = Brushes.Transparent;
            b.Foreground = Ui.BrDim;
            b.Click += (s, e) => Navigate(route);
            _navButtons[route] = b;
            panel.Children.Add(b);
        }

        public void Navigate(string route)
        {
            _route = route;
            foreach (var kv in _navButtons)
            {
                var on = kv.Key == route;
                kv.Value.Background = on ? Ui.B(Ui.Acc) : Brushes.Transparent;
                kv.Value.Foreground = on ? Ui.B(Color.FromRgb(4, 18, 15)) : Ui.BrDim;
                kv.Value.FontWeight = on ? FontWeights.Bold : FontWeights.Normal;
                kv.Value.BorderBrush = on ? Ui.BrAcc : Brushes.Transparent;
            }
            _topRight.Children.Clear();
            string title, sub;
            UIElement view;
            switch (route)
            {
                case "count": title = "الجرد اليومي"; sub = "الفعلي اللي بتكتبه، والفرق عجز أو زيادة"; view = new DailyCountView(this).Build(); break;
                case "monthly": title = "الجرد الشهري"; sub = "إقفال الشهر والرصيد الافتتاحي للشهر الجديد"; view = new MonthlyView(this).Build(); break;
                case "sales": title = "المبيعات والاستهلاك"; sub = "الأوردرات الواردة من الكاشير والاستهلاك المحسوب منها"; view = new SalesView(this).Build(); break;
                case "factory": title = "مخزن المصنع"; sub = "التوريدات وتشغيل الوصفات والتحويلات للمطعم"; view = new FactoryView(this).Build(); break;
                case "transfers": title = "التحويلات للمطعم"; sub = "كل تحويل بيتخصم من المصنع ويتضاف للمطعم"; view = new TransfersView(this).Build(); break;
                case "materials": title = "الخامات والوحدات"; sub = "الخامات الأساسية وخامات التشغيل"; view = new MaterialsView(this).Build(); break;
                case "prep": title = "وصفات التحضير"; sub = "خامات أساسية تتحول لخامات تشغيل في المصنع"; view = new PrepView(this).Build(); break;
                case "recipes": title = "وصفات المنتجات"; sub = "كل منتج على الكاشير وكمية الخامات اللي بيسحبها"; view = new RecipesView(this).Build(); break;
                case "archive": title = "الأرشيف"; sub = "كل جرد يومي وكل إقفال شهري محفوظين"; view = new ArchiveView(this).Build(); break;
                case "settings": title = "الإعدادات"; sub = "ربط قاعدة الكاشير والفرع والنسخ الاحتياطي"; view = new SettingsView(this).Build(); break;
                default: title = "الرئيسية"; sub = "ملخص النهاردة من الكاشير والمخازن"; view = new DashboardView(this).Build(); break;
            }
            _title.Text = title;
            _sub.Text = sub;
            var fl = AppState.Flash; AppState.Flash = null;
            _flash.Text = fl ?? "";
            _flashBox.Visibility = string.IsNullOrEmpty(fl) ? Visibility.Collapsed : Visibility.Visible;
            _host.Content = view;
            AppState.Save();
        }

        public void Refresh() { Navigate(_route); }
    }
}
