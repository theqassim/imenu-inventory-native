using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shell;
using IMenu.Inventory.Core;

namespace IMenu.Inventory.App
{
    public class MainWindow : Window
    {
        private readonly ContentControl _host = new ContentControl();
        private readonly TextBlock _title = Ui.T("الرئيسية", 26, Ui.Role("page title"), true);
        private readonly TextBlock _sub = Ui.T("", 13, Ui.Role("page description"));
        private readonly Dictionary<string, Button> _navButtons = new Dictionary<string, Button>();
        private readonly Dictionary<string, string[]> _navInfo = new Dictionary<string, string[]>();
        private string _route = "dashboard";
        /// <summary>The screen on show right now, so a last-resort handler knows what it was looking at.</summary>
        public string Route { get { return _route; } }
        private readonly TextBlock _flash = Ui.T("", 12, Ui.BrAcc);
        private readonly Border _flashBox = new Border { Visibility = Visibility.Collapsed, CornerRadius = new CornerRadius(8), Padding = new Thickness(10, 6, 10, 6), HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top };
        private readonly TextBlock _err = Ui.T("", 12, Ui.BrBad);
        private readonly Border _errBox = new Border { Visibility = Visibility.Collapsed, CornerRadius = new CornerRadius(8), Padding = new Thickness(12, 6, 6, 6), HorizontalAlignment = HorizontalAlignment.Stretch, VerticalAlignment = VerticalAlignment.Top };
        /// <summary>
        /// One row under the header for the save confirmation and the red reason, always the same height.
        /// The message used to live inside the header, so showing one pushed the page down; and its text sat
        /// in a horizontal stack, which measures a TextBlock with no width limit, so a long reason ran past
        /// the card and was cut at the window edge. Its own row holds the header and the page still, and a
        /// grid gives the text a real width so it wraps.
        /// </summary>
        private Grid _msgSlot;
        private RowDefinition _msgRow;
        private const double MsgRowHeight = 44;
        private readonly TextBlock _chip = Ui.T("", 11, Ui.BrDim);
        private TextBlock _themeLabel;
        private ContentControl _themeIcon;
        private readonly Button _maxBtn;
        private readonly ScrollViewer _scroll;
        private ScrollViewer _sideScroll;
        private SmoothScroll _sideSmooth;
        private IntroView _intro;
        private Grid _header;

        public MainWindow()
        {
            Title = "I-Menu Inventory";
            Width = 1360; Height = 880; MinWidth = 1080; MinHeight = 680;
            Ui.SetTheme(AppState.State.Settings.Theme);
            Background = Ui.BrPage;
            FlowDirection = FlowDirection.RightToLeft;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.CanResize;
            WindowState = WindowState.Maximized;
            // software rendering on Windows 7: whole-pixel layout keeps text from being re-rasterised
            UseLayoutRounding = true;
            SnapsToDevicePixels = true;
            FontFamily = Ui.Font;
            WindowChrome.SetWindowChrome(this, new WindowChrome
            {
                CaptionHeight = 38,
                ResizeBorderThickness = new Thickness(5),
                GlassFrameThickness = new Thickness(0),
                CornerRadius = new CornerRadius(0),
                UseAeroCaptionButtons = false
            });
            _maxBtn = CaptionButton("max", (a, b) => ToggleMax(), false);
            _scroll = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Padding = new Thickness(32, 4, 32, 32),
                Content = _host
            };
            Content = Build();
            SourceInitialized += (s, e) =>
            {
                var src = HwndSource.FromHwnd(new WindowInteropHelper(this).Handle);
                if (src != null) src.AddHook(WndProc);
            };
            StateChanged += (s, e) => UpdateMaxIcon();
            // come up active: an inactive window spends the user's first click on activating it
            Loaded += (s, e) => { try { Activate(); } catch (Exception ex) { CrashLog.Write("activate", ex); } };
            // The welcome page has no header of its own and is laid out from the live page size, so it
            // follows a resize and a maximise without being rebuilt.
            SizeChanged += (s, e) =>
            {
                if (_route != "intro" || _intro == null) return;
                try { _intro.ApplyLayout(_scroll.ActualWidth, _scroll.ActualHeight); } catch (Exception ex) { CrashLog.Write("intro layout", ex); }
            };
            PreviewKeyDown += (s, e) =>
            {
                if (_route != "intro" || _intro == null) return;
                // RTL window: the physical left arrow is "forward", which is what the mockup shows.
                if (e.Key == Key.Escape) { Navigate("dashboard"); e.Handled = true; }
                else if (e.Key == Key.Left) { _intro.Next(); e.Handled = true; }
                else if (e.Key == Key.Right) { _intro.Prev(); e.Handled = true; }
            };
            StartRoute();
        }

        /// <summary>
        /// Picks the first screen. A settings block that will not read, or a clock that will not parse,
        /// must never leave him staring at nothing: the page shows once and the app carries on.
        /// </summary>
        private void StartRoute()
        {
            var route = "dashboard";
            try
            {
                var st = AppState.State.Settings;
                if (Intro.ShouldShow(st.IntroEnabled, st.IntroSeenOn, DateTime.Now)) route = "intro";
            }
            catch (Exception ex)
            {
                CrashLog.Write("intro decision", ex);
                route = "intro";
            }
            Navigate(route);
        }

        /// <summary>Records that today's welcome page was seen. Failure here is not worth a crash.</summary>
        private void MarkIntroSeen()
        {
            try
            {
                Intro.MarkSeen(AppState.State.Settings, DateTime.Now);
                AppState.Save();
            }
            catch (Exception ex) { CrashLog.Write("intro seen", ex); }
        }

        // ---------------------------------------------------------------- window frame
        private Button CaptionButton(string icon, RoutedEventHandler click, bool danger)
        {
            var b = new Button
            {
                Width = 46, Height = 38, Background = Brushes.Transparent, BorderThickness = new Thickness(0),
                Content = Icons.Icon(icon, 12, Ui.BrDim, 1.6), Cursor = Cursors.Hand, Focusable = false,
                Template = CaptionTemplate(danger)
            };
            WindowChrome.SetIsHitTestVisibleInChrome(b, true);
            b.Click += click;
            // hover reads the live palette, so it follows a theme switch without a rebuild
            b.MouseEnter += (s2, e2) => b.Background = danger ? Ui.BrBad : Ui.BrPanel2;
            b.MouseLeave += (s2, e2) => b.Background = Brushes.Transparent;
            return b;
        }

        private static ControlTemplate CaptionTemplate(bool danger)
        {
            var border = new FrameworkElementFactory(typeof(Border));
            border.Name = "bd";
            border.SetValue(Border.BackgroundProperty, Brushes.Transparent);
            var cp = new FrameworkElementFactory(typeof(ContentPresenter));
            cp.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            cp.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            border.AppendChild(cp);
            var t = new ControlTemplate(typeof(Button)) { VisualTree = border };
            var trig = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
            t.Triggers.Add(trig);
            return t;
        }

        private void ToggleMax()
        {
            WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
        }

        private void UpdateMaxIcon()
        {
            _maxBtn.Content = Icons.Icon(WindowState == WindowState.Maximized ? "restore" : "max", 12, Ui.BrDim, 1.6);
        }

        private UIElement TitleBar()
        {
            var bar = new Grid { Height = 38, Background = Ui.BrBg2 };
            bar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            bar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            bar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            bar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var left = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(12, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
            left.Children.Add(Icons.Logo(22));
            var name = Ui.T("نظام الجرد — I-Menu", 12, Ui.Role("title bar label"));
            name.Margin = new Thickness(10, 0, 0, 0);
            left.Children.Add(name);
            bar.Children.Add(left);

            var chipBox = new Border
            {
                Background = Ui.BrPanel2, BorderBrush = Ui.BrLine, BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(99), Padding = new Thickness(10, 2, 10, 2), Child = _chip,
                VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0)
            };
            Grid.SetColumn(chipBox, 2);
            bar.Children.Add(chipBox);

            var themeBtn = ThemeSwitch();
            Grid.SetColumn(themeBtn, 2);
            themeBtn.Margin = new Thickness(0, 0, 6, 0);
            bar.Children.Add(themeBtn);

            var wc = new StackPanel { Orientation = Orientation.Horizontal, FlowDirection = FlowDirection.LeftToRight };
            wc.Children.Add(CaptionButton("min", (a, b) => WindowState = WindowState.Minimized, false));
            wc.Children.Add(_maxBtn);
            wc.Children.Add(CaptionButton("close", (a, b) => Close(), true));
            Grid.SetColumn(wc, 3);
            bar.Children.Add(wc);
            return bar;
        }

        /// <summary>The visible light/dark control. The choice is stored in the data file, so it survives a restart.</summary>
        private Button ThemeSwitch()
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal };
            _themeIcon = new ContentControl { Content = Icons.Icon(Theme.Dark ? "sun" : "moon", 13, Ui.BrDim, 1.6), VerticalAlignment = VerticalAlignment.Center };
            row.Children.Add(_themeIcon);
            _themeLabel = Ui.T(Theme.Dark ? "فاتح" : "داكن", 12, Ui.BrDim);
            _themeLabel.Margin = new Thickness(6, 0, 0, 0);
            row.Children.Add(_themeLabel);
            var b = new Button
            {
                Content = row, Background = Ui.BrPanel2, BorderThickness = new Thickness(1),
                BorderBrush = Ui.BrLine, Padding = new Thickness(9, 2, 9, 2), Cursor = Cursors.Hand,
                Focusable = false, VerticalAlignment = VerticalAlignment.Center,
                Template = Ui.RoundTemplate(6),
                ToolTip = Theme.Dark ? "التبديل للوضع الفاتح" : "التبديل للوضع الغامق"
            };
            WindowChrome.SetIsHitTestVisibleInChrome(b, true);
            b.Click += (s, e) => ToggleTheme();
            return b;
        }

        public void ToggleTheme()
        {
            var before = AppState.State.Settings.Theme;
            AppState.State.Settings.Theme = Theme.Dark ? "light" : "dark";
            if (ApplyTheme())
            {
                AppState.Save();
            }
            else
            {
                AppState.State.Settings.Theme = before;
            }
        }

        /// <summary>
        /// Recolours the palette in place: every brush the app handed out is the same object, so the
        /// screen, the sidebar, the title bar and any open dialog repaint where they are. No window
        /// is rebuilt, so focus and scroll position are untouched. If anything throws, the previous
        /// theme is put back and the error is shown instead of taking the app down.
        /// </summary>
        private bool ApplyTheme()
        {
            var before = Theme.Dark ? "dark" : "light";
            try
            {
                Ui.SetTheme(AppState.State.Settings.Theme);
                Repaint();
                return true;
            }
            catch (Exception ex)
            {
                CrashLog.Write("theme switch to " + AppState.State.Settings.Theme, ex);
                try
                {
                    Ui.SetTheme(before);
                    AppState.State.Settings.Theme = before;
                    Repaint();
                }
                catch (Exception ex2)
                {
                    CrashLog.Write("theme rollback", ex2);
                }
                AppState.Error = "مش عارف أبدّل الثيم، رجعت للوضع اللي قبله: " + ex.Message;
                Refresh();
                return false;
            }
        }

        /// <summary>The window's own pieces, for anything that is not holding a shared brush.</summary>
        private void Repaint()
        {
            Background = Ui.BrPage;
            _title.Foreground = Ui.Role("page title");
            _sub.Foreground = Ui.Role("page description");
            _chip.Foreground = Ui.Role("title bar label");
            _flash.Foreground = Ui.BrAcc;
            _err.Foreground = Ui.BrBad;
            _flashBox.Background = Ui.BrPanel2;
            _flashBox.BorderBrush = Ui.BrAcc2;
            _errBox.Background = Ui.BrPanel2;
            _errBox.BorderBrush = Ui.BrBad;
            if (_intro != null)
            {
                // The art is drawn with alpha washes mixed from the palette at build time, so it is the one
                // thing the shared brushes cannot recolour on their own: redraw it in the new colours.
                try { _intro.Repaint(); } catch (Exception ex) { CrashLog.Write("intro repaint", ex); }
            }
            if (_themeLabel != null) _themeLabel.Text = Theme.Dark ? "فاتح" : "داكن";
            if (_themeIcon != null) _themeIcon.Content = Icons.Icon(Theme.Dark ? "sun" : "moon", 13, Ui.BrDim, 1.6);
        }

        // Keeps the maximized window inside the work area, so the taskbar stays visible (also on Windows 7).
        private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg == 0x0024)
            {
                var mmi = (MINMAXINFO)Marshal.PtrToStructure(lParam, typeof(MINMAXINFO));
                var mon = MonitorFromWindow(hwnd, 2);
                if (mon != IntPtr.Zero)
                {
                    var info = new MONITORINFO { cbSize = Marshal.SizeOf(typeof(MONITORINFO)) };
                    if (GetMonitorInfo(mon, ref info))
                    {
                        mmi.ptMaxPosition.x = info.rcWork.left - info.rcMonitor.left;
                        mmi.ptMaxPosition.y = info.rcWork.top - info.rcMonitor.top;
                        mmi.ptMaxSize.x = info.rcWork.right - info.rcWork.left;
                        mmi.ptMaxSize.y = info.rcWork.bottom - info.rcWork.top;
                        Marshal.StructureToPtr(mmi, lParam, true);
                    }
                }
            }
            return IntPtr.Zero;
        }

        [StructLayout(LayoutKind.Sequential)] private struct POINT { public int x, y; }
        [StructLayout(LayoutKind.Sequential)] private struct RECT { public int left, top, right, bottom; }
        [StructLayout(LayoutKind.Sequential)] private struct MINMAXINFO { public POINT ptReserved, ptMaxSize, ptMaxPosition, ptMinTrackSize, ptMaxTrackSize; }
        [StructLayout(LayoutKind.Sequential)] private struct MONITORINFO { public int cbSize; public RECT rcMonitor, rcWork; public int dwFlags; }
        [DllImport("user32.dll")] private static extern IntPtr MonitorFromWindow(IntPtr hwnd, int flags);
        [DllImport("user32.dll")] private static extern bool GetMonitorInfo(IntPtr hMonitor, ref MONITORINFO info);

        // ---------------------------------------------------------------- layout
        private UIElement Build()
        {
            var shell = new Grid();
            shell.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            shell.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            shell.Children.Add(TitleBar());

            var root = new Grid();
            Grid.SetRow(root, 1);
            shell.Children.Add(root);
            root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(236) });
            root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var side = new Border
            {
                Background = Ui.BrBg2, BorderBrush = Ui.BrLine, BorderThickness = new Thickness(1, 0, 0, 0),
                Padding = new Thickness(12, 16, 12, 12)
            };
            var sideStack = new StackPanel();
            var brand = Ui.HStack();
            brand.Children.Add(Icons.Logo(36));
            var brandText = new StackPanel { Margin = new Thickness(10, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
            brandText.Children.Add(Ui.T("نظام الجرد", 14, Ui.BrTxt, true));
            brandText.Children.Add(Ui.T("مرتبط بالكاشير", 11, Ui.BrMute));
            brand.Children.Add(brandText);
            sideStack.Children.Add(brand);

            AddGroup(sideStack, "الشغل اليومي");
            AddNav(sideStack, "dashboard", "الرئيسية", "home");
            AddNav(sideStack, "count", "الجرد اليومي", "recipe");
            AddNav(sideStack, "monthly", "الجرد الشهري", "calendar");
            AddNav(sideStack, "sales", "المبيعات والاستهلاك", "chart");
            AddGroup(sideStack, "المخازن");
            AddNav(sideStack, "factory", "مخزن المصنع", "factory");
            AddNav(sideStack, "transfers", "التحويلات للمطعم", "transfer");
            AddGroup(sideStack, "التعريفات");
            AddNav(sideStack, "materials", "الخامات والوحدات", "box");
            AddNav(sideStack, "prep", "وصفات التحضير", "recipe");
            AddNav(sideStack, "recipes", "وصفات المنتجات", "cart");
            AddGroup(sideStack, "النظام");
            AddNav(sideStack, "archive", "الأرشيف", "archive");
            AddNav(sideStack, "settings", "الإعدادات", "gear");
            // The menu used to sit straight in the border: with no scroll viewer it measured as tall as
            // its items, the window clipped the overflow, and the wheel had nothing to turn. The grid row
            // gives the border a bounded height, the scroll viewer fills it, and the list scrolls inside.
            _sideScroll = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                CanContentScroll = false,
                Focusable = false,
                Content = sideStack
            };
            ScrollViewer.SetPanningMode(_sideScroll, PanningMode.VerticalOnly);
            _sideSmooth = new SmoothScroll(_sideScroll);
            _sideScroll.PreviewMouseWheel += (a, e) =>
            {
                if (_sideSmooth.Wheel(e.Delta)) e.Handled = true;
            };
            side.Child = _sideScroll;
            root.Children.Add(side);

            var main = new Grid();
            main.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            _msgRow = new RowDefinition { Height = new GridLength(MsgRowHeight) };
            main.RowDefinitions.Add(_msgRow);
            main.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            _header = new Grid { Margin = new Thickness(32, 24, 32, 4) };
            _header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            _header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var sync = Ui.T(LastSyncText(), 13, Ui.Role("last sync line"));
            sync.VerticalAlignment = VerticalAlignment.Bottom;
            sync.Margin = new Thickness(0, 0, 0, 4);
            Grid.SetColumn(sync, 1);
            _header.Children.Add(sync);
            var titles = new StackPanel();
            titles.Children.Add(_title);
            titles.Children.Add(_sub);
            _flashBox.Background = Ui.BrPanel2; _flashBox.BorderBrush = Ui.BrAcc2; _flashBox.BorderThickness = new Thickness(1); _flashBox.Child = _flash;
            {
                // Two lines at most inside the card, with the whole reason in the tooltip and in the log.
                _err.TextWrapping = TextWrapping.Wrap;
                _err.TextTrimming = TextTrimming.CharacterEllipsis;
                _err.MaxHeight = 32;
                var eg = new Grid();
                eg.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                eg.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                eg.Children.Add(_err);
                var x = new Button
                {
                    Content = Icons.Icon("close", 11, Ui.BrBad), Background = Brushes.Transparent, BorderThickness = new Thickness(0),
                    Padding = new Thickness(8, 4, 8, 4), Margin = new Thickness(8, 0, 0, 0), Cursor = Cursors.Hand, VerticalAlignment = VerticalAlignment.Top
                };
                x.Click += (a, b) => { AppState.Error = null; _errBox.Visibility = Visibility.Collapsed; _errBox.ToolTip = null; _err.ToolTip = null; };
                Grid.SetColumn(x, 1);
                eg.Children.Add(x);
                _errBox.Background = Ui.BrPanel2; _errBox.BorderBrush = Ui.BrBad; _errBox.BorderThickness = new Thickness(1); _errBox.Child = eg;
            }
            _header.Children.Add(titles);
            main.Children.Add(_header);
            _msgSlot = new Grid { Margin = new Thickness(32, 0, 32, 0), VerticalAlignment = VerticalAlignment.Top };
            _msgSlot.Children.Add(_flashBox);
            _msgSlot.Children.Add(_errBox);
            Grid.SetRow(_msgSlot, 1);
            main.Children.Add(_msgSlot);
            Grid.SetRow(_scroll, 2);
            main.Children.Add(_scroll);
            Grid.SetColumn(main, 1);
            root.Children.Add(main);
            return shell;
        }

        private void AddGroup(Panel panel, string text)
        {
            var t = Ui.T(text, 11, Ui.Role("sidebar group label"), false, FontWeights.Medium);
            t.Margin = new Thickness(10, 18, 10, 6);
            panel.Children.Add(t);
        }

        private void AddNav(Panel panel, string route, string label, string icon)
        {
            var b = Ui.Btn("");
            b.HorizontalContentAlignment = HorizontalAlignment.Right;
            b.HorizontalAlignment = HorizontalAlignment.Stretch;
            b.Margin = new Thickness(0, 1, 0, 1);
            b.Background = Brushes.Transparent;
            b.BorderBrush = Brushes.Transparent;
            b.Click += (s, e) => Navigate(route);
            b.MouseEnter += (s, e) => { if (_route != route) b.Background = Ui.BrPanel2; };
            b.MouseLeave += (s, e) => { if (_route != route) b.Background = Brushes.Transparent; };
            _navButtons[route] = b;
            _navInfo[route] = new[] { label, icon };
            panel.Children.Add(b);
        }

        private void PaintNav(string route, bool on)
        {
            var b = _navButtons[route];
            var info = _navInfo[route];
            var fg = on ? Ui.Role("sidebar label active") : Ui.Role("sidebar label");
            var row = new StackPanel { Orientation = Orientation.Horizontal };
            if (on)
            {
                var bar = new Border { Width = 2, Height = 18, CornerRadius = new CornerRadius(1), Background = Ui.BrAcc, Margin = new Thickness(0, 0, 10, 0) };
                row.Children.Add(bar);
            }
            else
            {
                var pad = new Border { Width = 2, Margin = new Thickness(0, 0, 10, 0) };
                row.Children.Add(pad);
            }
            row.Children.Add(Icons.Icon(info[1], 16, fg));
            var t = Ui.T(info[0], 14, fg, on);
            t.Margin = new Thickness(10, 0, 0, 0);
            row.Children.Add(t);
            b.Content = row;
            b.Background = Brushes.Transparent;
            b.BorderBrush = Brushes.Transparent;
        }

        /// <summary>Brings the selected menu item into view after layout, so a short window still shows it.</summary>
        private void KeepActiveNavVisible()
        {
            Button active;
            if (_sideScroll == null || !_navButtons.TryGetValue(_route, out active)) return;
            Dispatcher.BeginInvoke(new Action(() =>
            {
                try { active.BringIntoView(); } catch { }
            }), System.Windows.Threading.DispatcherPriority.Loaded);
        }

        /// <summary>The one line the mockup keeps opposite the title: when the cashier last answered.</summary>
        private static string LastSyncText()
        {
            try
            {
                var at = AppState.State.Settings.LastSyncAt;
                if (!at.HasValue) return "لسه مفيش مزامنة مع الكاشير";
                return "آخر مزامنة مع الكاشير " + at.Value.ToString("h:mm tt", System.Globalization.CultureInfo.InvariantCulture);
            }
            catch { return ""; }
        }

        public void Navigate(string route)
        {
            // Leaving the welcome page is what counts as seeing it: تخطي, ابدأ, Esc and any sidebar click
            // all come through here, so a page closed half way never returns the same day.
            if (_route == "intro" && route != "intro") MarkIntroSeen();
            _route = route;
            _intro = null;
            foreach (var kv in _navButtons) PaintNav(kv.Key, kv.Key == route);
            string title, sub;
            UIElement view;
            switch (route)
            {
                case "intro": title = ""; sub = ""; _intro = new IntroView(this, () => Navigate("dashboard")); view = _intro.Build(); break;
                case "count": title = "الجرد اليومي"; sub = "الفعلي اللي بتكتبه، والفرق عجز أو زيادة"; view = new DailyCountView(this).Build(); break;
                case "monthly": title = "الجرد الشهري"; sub = "إقفال الشهر والرصيد الافتتاحي للشهر الجديد"; view = new MonthlyView(this).Build(); break;
                case "sales": title = "المبيعات والاستهلاك"; sub = "الأوردرات الواردة من الكاشير بالوردية والاستهلاك المحسوب منها"; view = new SalesView(this).Build(); break;
                case "factory": title = "مخزن المصنع"; sub = "التوريدات وتشغيل الوصفات والتحويلات للمطعم"; view = new FactoryView(this).Build(); break;
                case "transfers": title = "التحويلات للمطعم"; sub = "كل تحويل بيتخصم من المصنع ويتضاف للمطعم"; view = new TransfersView(this).Build(); break;
                case "materials": title = "الخامات والوحدات"; sub = "الخامات الأساسية وخامات التشغيل"; view = new MaterialsView(this).Build(); break;
                case "prep": title = "وصفات التحضير"; sub = "خامات أساسية تتحول لخامات تشغيل في المصنع"; view = new PrepView(this).Build(); break;
                case "recipes": title = "وصفات المنتجات"; sub = "كل منتج على الكاشير وكمية الخامات اللي بيسحبها"; view = new RecipesView(this).Build(); break;
                case "archive": title = "الأرشيف"; sub = "كل جرد يومي وكل إقفال شهري محفوظين"; view = new ArchiveView(this).Build(); break;
                case "settings": title = "الإعدادات"; sub = "ربط قاعدة الكاشير والفرع والنسخ الاحتياطي"; view = new SettingsView(this).Build(); break;
                default: title = "الرئيسية"; sub = "ملخص النهاردة من الكاشير والمخازن — شغال لحظياً على الشبكة"; view = new DashboardView(this).Build(); break;
            }
            _title.Text = title;
            _sub.Text = sub;
            KeepActiveNavVisible();
            var fl = AppState.Flash; AppState.Flash = null;
            _flash.Text = fl ?? "";
            var err = AppState.Error ?? "";
            // one message at a time, and the red reason wins: that is the one he must not miss
            _flashBox.Visibility = string.IsNullOrEmpty(fl) || err.Length > 0 ? Visibility.Collapsed : Visibility.Visible;
            _err.Text = err;
            _err.ToolTip = err.Length > 0 ? err : null;
            _errBox.ToolTip = err.Length > 0 ? err : null;
            _errBox.Visibility = err.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
            _host.Content = view;
            _header.Visibility = route == "intro" ? Visibility.Collapsed : Visibility.Visible;
            // the welcome page is full bleed: no header, and no empty message row either
            _msgRow.Height = route == "intro" ? new GridLength(0) : new GridLength(MsgRowHeight);
            _msgSlot.Visibility = route == "intro" ? Visibility.Collapsed : Visibility.Visible;
            _scroll.Padding = route == "intro" ? new Thickness(0) : new Thickness(32, 0, 32, 32);
            if (route == "intro" && _intro != null)
            {
                var iv = _intro;
                Dispatcher.BeginInvoke(new Action(() =>
                {
                    try { iv.ApplyLayout(_scroll.ActualWidth, _scroll.ActualHeight); } catch (Exception ex) { CrashLog.Write("intro layout", ex); }
                }), System.Windows.Threading.DispatcherPriority.Loaded);
            }
            RefreshChip();
            AppState.Save();
        }

        private void RefreshChip()
        {
            var s = AppState.State;
            ShiftDay last = null;
            foreach (var sh in s.Shifts.Values)
                if (last == null || string.CompareOrdinal(sh.ClosedAt, last.ClosedAt) > 0) last = sh;
            _chip.Text = last == null ? "مستني ورديات الكاشير" : "متصل بالكاشير • آخر وردية #" + last.ShiftNumber;
            UpdateMaxIcon();
        }

        public void Refresh() { Navigate(_route); }
    }
}
