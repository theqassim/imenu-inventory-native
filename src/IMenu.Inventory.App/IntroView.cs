using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using IMenu.Inventory.Core;

namespace IMenu.Inventory.App
{
    internal sealed class IntroSlide
    {
        public string Eyebrow, Headline, Line1, Line2, Icon1, Icon2;
    }

    /// <summary>
    /// The welcome page: four slides, drawn with paths on one design grid, moved with opacity and
    /// translate only. Everything reads the shared palette brushes, so a theme switch repaints it
    /// where it stands.
    /// </summary>
    public class IntroView
    {
        // ---- the copy, in one place ----------------------------------------------------------
        private static readonly IntroSlide[] Slides =
        {
            new IntroSlide { Eyebrow = "الكاشير", Headline = "كل أوردر على الكاشير بيتحسب في المخزن",
                Line1 = "كل أوردر بيتقفل، والخامات بتتخصم منه فورًا.",
                Line2 = "شغال على الشبكة المحلية، ومن غير نت خالص.",
                Icon1 = "chart", Icon2 = "wifi" },
            new IntroSlide { Eyebrow = "المخازن", Headline = "مخزن المصنع ومخزن المطعم في نظام واحد",
                Line1 = "المصنع بيستلم التوريدات ويحضّر خامات التشغيل.",
                Line2 = "كل تحويل بيتخصم من المصنع ويتضاف لجرد المطعم.",
                Icon1 = "factory", Icon2 = "transfer" },
            new IntroSlide { Eyebrow = "الوصفات", Headline = "الوصفة هي اللي بتحسب الاستهلاك",
                Line1 = "وصفات التحضير بتحوّل خامات أساسية لخامات تشغيل.",
                Line2 = "وكل طبق على الكاشير مربوط بوصفة بتقول بيسحب إيه.",
                Icon1 = "recipe", Icon2 = "cart" },
            new IntroSlide { Eyebrow = "الجرد والأرشيف", Headline = "عدّ، اطبع، وأرشف كل شهر",
                Line1 = "جرد يومي وبالوردية، والفرق عجز أو زيادة قدامك.",
                Line2 = "شيت مطبوع للتوقيع، وكل شهر مقفول محفوظ في الأرشيف.",
                Icon1 = "check", Icon2 = "print" }
        };

        private readonly MainWindow _win;
        private readonly Action _onDone;
        private int _index;
        private int _anim;
        private int _lastClick;
        private bool _dismissing;
        private bool _pressActed;
        private int _pressAt;
        private bool _entranceDone;
        private double _pageWidth = 1124;

        private Grid _root, _hero, _artHost;
        private ColumnDefinition _artCol;
        private StackPanel _textCol, _lines;
        private StackPanel _eyebrowRow;
        private TextBlock _eyebrowLabel, _headline, _line1Text, _line2Text, _counter;
        private FrameworkElement _line1, _line2, _buttons, _steps;
        private Viewbox _artBox;
        private Button _primary, _ghost;
        private readonly List<Border> _dots = new List<Border>();
        private static readonly IEasingFunction Ease = new CubicEase { EasingMode = EasingMode.EaseOut };

        public IntroView(MainWindow win, Action onDone)
        {
            _win = win;
            _onDone = onDone;
        }

        // ================================================================== build
        public UIElement Build()
        {
            _root = new Grid { Background = Brushes.Transparent };

            _hero = new Grid { VerticalAlignment = VerticalAlignment.Stretch };
            _hero.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            _artCol = new ColumnDefinition { Width = new GridLength(620) };
            _hero.ColumnDefinitions.Add(_artCol);
            _root.Children.Add(_hero);

            // ---- text column (start = right in this window)
            _textCol = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Stretch };
            _textCol.Children.Add(Eyebrow());
            _headline = Ui.T("", 36, Ui.Role("page title"), false, FontWeights.SemiBold);
            _headline.LineHeight = 52;
            _headline.LineStackingStrategy = LineStackingStrategy.BlockLineHeight;
            _headline.MaxWidth = 580;
            _headline.Margin = new Thickness(0, 0, 0, 28);
            _headline.HorizontalAlignment = HorizontalAlignment.Right;
            _textCol.Children.Add(_headline);

            _lines = new StackPanel { MaxWidth = 520, HorizontalAlignment = HorizontalAlignment.Right };
            _line1 = Line(out _line1Text);
            _line2 = Line(out _line2Text);
            _lines.Children.Add(_line1);
            _lines.Children.Add(_line2);
            _textCol.Children.Add(_lines);

            _buttons = Buttons();
            _textCol.Children.Add(_buttons);
            Grid.SetColumn(_textCol, 0);
            _hero.Children.Add(_textCol);

            // ---- art column (end = left)
            _artHost = new Grid { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Stretch };
            _artBox = new Viewbox { Stretch = Stretch.Uniform, Width = 620, Height = 405, Child = Scene(0) };
            _artHost.Children.Add(_artBox);
            Grid.SetColumn(_artHost, 1);
            _hero.Children.Add(_artHost);

            // ---- steps, bottom start corner
            _steps = Steps();
            _root.Children.Add(_steps);

            ApplyLayout(_pageWidth, 842);
            Fill(0);
            LoadedHook();
            return _root;
        }

        private void LoadedHook()
        {
            _root.Loaded += (s, e) =>
            {
                if (!_entranceDone) Entrance();
                try { _primary.Focus(); } catch { }
            };
        }

        private UIElement Eyebrow()
        {
            _eyebrowRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 20) };
            var rule = new Border { Width = 22, Height = 2, CornerRadius = new CornerRadius(1), Background = Ui.BrAcc, VerticalAlignment = VerticalAlignment.Center };
            _eyebrowRow.Children.Add(rule);
            _eyebrowLabel = Ui.T("", 12, Ui.BrAcc, false, FontWeights.Medium);
            _eyebrowLabel.Margin = new Thickness(10, 0, 0, 0);
            _eyebrowRow.Children.Add(_eyebrowLabel);
            return _eyebrowRow;
        }

        private FrameworkElement Line(out TextBlock text)
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 16) };
            var iconHost = new ContentControl { VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 5, 12, 0) };
            row.Children.Add(iconHost);
            text = Ui.T("", 15.5, Ui.BrDim);
            text.LineHeight = 26;
            text.LineStackingStrategy = LineStackingStrategy.BlockLineHeight;
            text.MaxWidth = 490;
            row.Children.Add(text);
            row.Tag = iconHost;
            return row;
        }

        private FrameworkElement Buttons()
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 46, 0, 0), HorizontalAlignment = HorizontalAlignment.Right };
            _primary = new Button
            {
                Height = 40, Padding = new Thickness(20, 0, 20, 0), Background = Ui.BrAcc, BorderBrush = Ui.BrAcc,
                BorderThickness = new Thickness(1), Foreground = Ui.BrOnAcc, Cursor = Cursors.Hand,
                Template = Ui.RoundTemplate(10), Focusable = true
            };
            // The press is the action. A first click can be spent on focus or on the window becoming
            // active, and a button that needs two presses is a broken button; the latch makes sure the
            // press and the click that follows it are still one action, even when the press is held.
            _primary.PreviewMouseLeftButtonDown += (s, e) => { _pressActed = true; _pressAt = Environment.TickCount; Press(PressKind.Next); };
            _primary.Click += (s, e) => { if (SwallowClick()) return; Press(PressKind.Next); };
            _ghost = new Button
            {
                Height = 40, Padding = new Thickness(20, 0, 20, 0), Background = Ui.BrPanel2, BorderBrush = Ui.BrLine,
                BorderThickness = new Thickness(1), Foreground = Ui.BrTxt, Cursor = Cursors.Hand,
                Template = Ui.RoundTemplate(10), Focusable = true, Margin = new Thickness(12, 0, 0, 0)
            };
            _ghost.Content = Ui.T("تخطي", 13, Ui.BrTxt);
            _ghost.PreviewMouseLeftButtonDown += (s, e) => { _pressActed = true; _pressAt = Environment.TickCount; Press(PressKind.Skip); };
            _ghost.Click += (s, e) => { if (SwallowClick()) return; Press(PressKind.Skip); };
            row.Children.Add(_primary);
            row.Children.Add(_ghost);
            return row;
        }

        private FrameworkElement Steps()
        {
            var row = new StackPanel
            {
                Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(48, 0, 0, 40)
            };
            _counter = Ui.Num("1 / 4", 11, Ui.BrMute);
            _counter.FlowDirection = FlowDirection.LeftToRight;
            _counter.Margin = new Thickness(0, 0, 8, 0);
            _counter.VerticalAlignment = VerticalAlignment.Center;
            // RTL row: the first child sits on the right, so the dots go in first (slide 1 rightmost,
            // exactly as the approved render shows) and the counter is added last, on the far left.
            for (int i = 0; i < Slides.Length; i++)
            {
                var dot = new Border
                {
                    Width = 6, Height = 6, CornerRadius = new CornerRadius(99), Background = Ui.BrTrack,
                    Margin = new Thickness(9, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center
                };
                _dots.Add(dot);
                row.Children.Add(dot);
            }
            row.Children.Add(_counter);
            return row;
        }

        // ================================================================== layout
        /// <summary>Applies the spec's numbers for the current page size: default, narrow, or no art.</summary>
        public void ApplyLayout(double pageWidth, double pageHeight)
        {
            if (_root == null || pageWidth <= 0) return;
            _pageWidth = pageWidth;
            var narrow = pageWidth < 1000;
            // The minimum window is 1080 wide, which leaves an 844 page: the art has to stay there, because
            // the approved small render shows it at 470. This branch only catches a genuinely tiny viewport.
            var noArt = pageWidth < 820;

            _hero.Margin = narrow ? new Thickness(18, 0, 10, 14) : new Thickness(30, 0, 14, 22);
            _textCol.Margin = narrow ? new Thickness(0, 0, 28, 0) : new Thickness(0, 0, 46, 0);
            _artCol.Width = narrow ? new GridLength(470) : new GridLength(620);
            _artBox.Width = narrow ? 470 : 620;
            _artBox.Height = narrow ? 307 : 405;
            _artHost.Visibility = noArt ? Visibility.Collapsed : Visibility.Visible;
            _artCol.Width = noArt ? new GridLength(0) : _artCol.Width;

            _headline.FontSize = narrow ? 30 : 36;
            _headline.LineHeight = narrow ? 44 : 52;
            _headline.MaxWidth = noArt ? 640 : (narrow ? 430 : 580);
            _headline.Margin = new Thickness(0, 0, 0, narrow ? 22 : 28);
            _headline.HorizontalAlignment = noArt ? HorizontalAlignment.Center : HorizontalAlignment.Right;
            _textCol.HorizontalAlignment = noArt ? HorizontalAlignment.Center : HorizontalAlignment.Stretch;

            foreach (var t in new[] { _line1Text, _line2Text })
            {
                t.FontSize = narrow ? 14 : 15.5;
                t.LineHeight = narrow ? 24 : 26;
                t.MaxWidth = narrow ? 420 : 490;
            }
            _lines.MaxWidth = narrow ? 420 : 520;
            _lines.Margin = new Thickness(0, 0, 0, 0);
            foreach (var l in new[] { _line1, _line2 })
                if (l != null) l.Margin = new Thickness(0, 0, 0, narrow ? 12 : 16);
            _buttons.Margin = new Thickness(0, narrow ? 30 : 46, 0, 0);
            _steps.Margin = narrow ? new Thickness(30, 0, 0, 24) : new Thickness(48, 0, 0, 40);

        }

        // ================================================================== slides
        /// <summary>Puts the slide's words and art on screen with no animation.</summary>
        private void Fill(int index)
        {
            var s = Slides[index];
            _eyebrowLabel.Text = s.Eyebrow;
            _headline.Text = s.Headline;
            _line1Text.Text = s.Line1;
            _line2Text.Text = s.Line2;
            ((ContentControl)_line1.Tag).Content = Icons.Icon(s.Icon1, 18, Ui.BrAcc);
            ((ContentControl)_line2.Tag).Content = Icons.Icon(s.Icon2, 18, Ui.BrAcc);
            SetPrimaryLabel(index == Slides.Length - 1 ? "يلا نبدأ" : "التالي");
            _counter.Text = (index + 1) + " / " + Slides.Length;
            PaintDots(index, false);
            SwapArt(index, false);
        }

        private void SetPrimaryLabel(string text)
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal };
            row.Children.Add(Ui.T(text, 13, Ui.BrOnAcc, true));
            var arrow = new Viewbox { Width = 15, Height = 15, Margin = new Thickness(9, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
            arrow.Child = new Path
            {
                Data = Geometry.Parse("M19 12H5 M11 6L5 12L11 18"),
                Stroke = Ui.BrOnAcc, StrokeThickness = 2,
                StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round,
                Fill = Brushes.Transparent, Stretch = Stretch.Uniform
            };
            row.Children.Add(arrow);
            _primary.Content = row;
        }

        private void PaintDots(int index, bool animate)
        {
            for (int i = 0; i < _dots.Count; i++)
            {
                var dot = _dots[i];
                var active = i == index;
                dot.Background = active ? Ui.BrAcc : Ui.BrTrack;
                if (animate)
                {
                    var token = _anim;
                    var from = dot.Width;
                    var to = active ? 26.0 : 6.0;
                    var a = new DoubleAnimation(from, to, TimeSpan.FromMilliseconds(160))
                    { BeginTime = TimeSpan.FromMilliseconds(150), EasingFunction = Ease, FillBehavior = FillBehavior.HoldEnd };
                    a.Completed += (s, e) =>
                    {
                        if (token != _anim) return;
                        try { dot.BeginAnimation(FrameworkElement.WidthProperty, null); dot.Width = to; }
                        catch (Exception ex) { CrashLog.Write("intro dot done", ex); }
                    };
                    dot.BeginAnimation(FrameworkElement.WidthProperty, a);
                }
                else dot.Width = active ? 26 : 6;
            }
        }

        /// <summary>
        /// Puts a slide's art in place. Two rules keep this safe: a scene is always built fresh and never
        /// reused, and nothing already on screen is ever moved to another parent - the outgoing art stays
        /// where it is, a second copy is laid over it, and it is dropped when it has faded. Moving a live
        /// visual is what throws "disconnect the child from its current parent first".
        /// </summary>
        private void SwapArt(int index, bool animated)
        {
            var incoming = new Viewbox
            {
                Stretch = Stretch.Uniform,
                Width = _artBox.Width,
                Height = _artBox.Height,
                Child = Scene(index)
            };
            if (!animated)
            {
                _artHost.Children.Clear();
                _artBox = incoming;
                _artHost.Children.Add(incoming);
                return;
            }
            var outgoing = _artBox;
            // drop anything an interrupted change left behind, so the host never holds more than two
            for (int k = _artHost.Children.Count - 1; k >= 0; k--)
            {
                var c = _artHost.Children[k];
                if (!ReferenceEquals(c, outgoing)) _artHost.Children.RemoveAt(k);
            }
            incoming.Opacity = 0;
            _artHost.Children.Add(incoming);
            _artBox = incoming;
            var token = _anim;
            Fade(incoming, 1, 40, 160, token);
            SlideY(incoming, 6, 0, 40, 160, token);
            Fade(outgoing, 0, 0, 160, token, () => { try { _artHost.Children.Remove(outgoing); } catch (Exception ex) { CrashLog.Write("intro art done", ex); } });
        }

        // ================================================================== motion
        private void Entrance()
        {
            try { EntranceCore(); }
            catch (Exception ex)
            {
                // never leave the page invisible because a fade could not start
                CrashLog.Write("intro entrance", ex);
                foreach (var el in new FrameworkElement[] { _artHost, _eyebrowRow, _headline, _line1, _line2, _buttons, _steps })
                    if (el != null) el.Opacity = 1;
                try { foreach (var dot in _dots) dot.Width = 6; _dots[_index].Width = 26; } catch { }
            }
        }

        private void EntranceCore()
        {
            _entranceDone = true;
            _anim++;
            var token = _anim;

            _artHost.Opacity = 0;
            _eyebrowRow.Opacity = 0;
            _headline.Opacity = 0;
            _line1.Opacity = 0;
            _line2.Opacity = 0;
            _buttons.Opacity = 0;
            _steps.Opacity = 0;
            foreach (var dot in _dots) dot.Width = 6;

            Fade(_artHost, 1, 0, 240, token);
            SlideY(_artHost, 14, 0, 0, 240, token);
            Fade(_eyebrowRow, 1, 80, 220, token);
            SlideY(_eyebrowRow, 8, 0, 80, 220, token);
            Fade(_headline, 1, 140, 240, token);
            SlideY(_headline, 10, 0, 140, 240, token);
            Fade(_line1, 1, 220, 240, token);
            SlideY(_line1, 8, 0, 220, 240, token);
            Fade(_line2, 1, 290, 240, token);
            SlideY(_line2, 8, 0, 290, 240, token);
            Fade(_buttons, 1, 340, 220, token);
            SlideY(_buttons, 6, 0, 340, 220, token);
            Fade(_steps, 1, 420, 220, token);
            var dot0 = _dots[_index];
            var grow = new DoubleAnimation(6, 26, TimeSpan.FromMilliseconds(160))
            { BeginTime = TimeSpan.FromMilliseconds(480), EasingFunction = Ease, FillBehavior = FillBehavior.HoldEnd };
            grow.Completed += (s, e) =>
            {
                if (token != _anim) return;
                try { dot0.BeginAnimation(FrameworkElement.WidthProperty, null); dot0.Width = 26; }
                catch (Exception ex) { CrashLog.Write("intro dot grow done", ex); }
            };
            dot0.BeginAnimation(FrameworkElement.WidthProperty, grow);
        }

        private enum PressKind { Next, Skip }

        /// <summary>
        /// True when this click is the tail of a press that already acted. The window is a second, so a
        /// press that was dragged off and never produced a click cannot swallow a later keyboard press.
        /// </summary>
        private bool SwallowClick()
        {
            if (!_pressActed) return false;
            _pressActed = false;
            return unchecked((uint)(Environment.TickCount - _pressAt)) < 1000u;
        }

        /// <summary>What one press of either button means, with the one-press-one-change rule applied.</summary>
        private void Press(PressKind kind)
        {
            if (!Gate()) return;
            if (kind == PressKind.Skip) { Finish(); return; }
            if (_index >= Slides.Length - 1) { Finish(); return; }
            Step(1);
        }

        public void Next()
        {
            if (!Gate()) return;
            if (_index >= Slides.Length - 1) { Finish(); return; }
            Step(1);
        }

        public void Prev()
        {
            if (_index <= 0) return;
            if (!Gate()) return;
            Step(-1);
        }

        /// <summary>
        /// One click, one change. A double click lands its second press about a tenth of a second after the
        /// first, while the page is still moving; that second press is the same intention, so it is ignored
        /// rather than starting a second change on top of the first.
        /// </summary>
        private bool Gate()
        {
            var now = Environment.TickCount;
            if (!Intro.CanChange(now, _lastClick, _dismissing)) return false;
            _lastClick = now;
            return true;
        }

        /// <summary>
        /// One slide forward or back. If the animated change cannot run for any reason, the slide is
        /// still put on screen plainly: a page that cannot animate must never be a page that cannot move.
        /// </summary>
        private void Step(int delta)
        {
            var target = Math.Max(0, Math.Min(Slides.Length - 1, _index + delta));
            try { Go(target); }
            catch (Exception ex)
            {
                CrashLog.Write("intro slide change", ex);
                try { _index = target; Fill(target); }
                catch (Exception ex2) { CrashLog.Write("intro slide change (plain)", ex2); }
            }
        }

        /// <summary>
        /// Closes the page. The work is handed to the dispatcher so the click finishes first and the page
        /// is removed from the window with nothing of it still on the stack, and every failure is caught
        /// here: dismissing must never be able to end the program.
        /// </summary>
        public void Finish()
        {
            if (_dismissing) return;
            _dismissing = true;
            try { _primary.IsEnabled = false; _ghost.IsEnabled = false; } catch (Exception ex) { CrashLog.Write("intro dismiss (buttons)", ex); }
            var done = _onDone;
            if (done == null) return;
            // The page fades out first, then the next screen takes its place. That reads as a deliberate
            // exit, and it keeps the second press of a double click on this page instead of letting it
            // land on whatever the next screen happens to have in that spot.
            try { Fade(_root, 0, 0, 180, _anim + 1, null); } catch (Exception ex) { CrashLog.Write("intro dismiss (fade)", ex); }
            var d = _root != null ? _root.Dispatcher : null;
            if (d == null) { Run(done); return; }
            try
            {
                var timer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(200) };
                timer.Tick += (s1, e1) => { timer.Stop(); Run(done); };
                timer.Start();
            }
            catch (Exception ex)
            {
                CrashLog.Write("intro dismiss (queue)", ex);
                Run(done);
            }
        }

        private static void Run(Action done)
        {
            try { done(); }
            catch (Exception ex) { CrashLog.Write("intro dismiss", ex); }
        }

        /// <summary>One slide change. A second click retargets from whatever is on screen right now.</summary>
        private void Go(int index)
        {
            if (index == _index) return;
            var outgoing = _index;
            _index = index;
            _anim++;
            var token = _anim;

            // the old words leave toward the start edge; the old art just fades
            _counter.Text = (index + 1) + " / " + Slides.Length;
            SetPrimaryLabel(index == Slides.Length - 1 ? "يلا نبدأ" : "التالي");
            PaintDots(index, true);
            Fade(_textCol, 0, 0, 130, token, () =>
            {
                if (token != _anim) return;
                try { Fill(index); }
                catch (Exception ex)
                {
                    // the slide could not be drawn: say so and put the words back rather than leave a blank page
                    CrashLog.Write("intro fill", ex);
                    try { _textCol.Opacity = 1; } catch { }
                    return;
                }
                _textCol.Opacity = 1;
                Fade(_eyebrowRow, 1, 0, 200, token);
                SlideY(_eyebrowRow, 12, 0, 0, 200, token);
                Fade(_headline, 1, 20, 200, token);
                SlideY(_headline, 12, 0, 20, 200, token);
                Fade(_line1, 1, 80, 200, token);
                SlideY(_line1, 12, 0, 80, 200, token);
                Fade(_line2, 1, 140, 200, token);
                SlideY(_line2, 12, 0, 140, 200, token);
                Fade(_buttons, 1, 170, 200, token);
                SlideY(_buttons, 12, 0, 170, 200, token);
            });

            SwapArt(index, true);
        }

        /// <summary>
        /// Redraws the page in the palette that is current now. Called after a theme switch: the art washes
        /// are mixed from the palette when they are built, so the slide has to be drawn again.
        /// </summary>
        public void Repaint()
        {
            if (_root == null) return;
            Fill(_index);
        }

        private void Fade(UIElement el, double to, int startMs, int ms, int token, Action done = null)
        {
            var from = el.Opacity;
            var a = new DoubleAnimation(from, to, TimeSpan.FromMilliseconds(ms))
            { BeginTime = TimeSpan.FromMilliseconds(startMs), EasingFunction = Ease, FillBehavior = FillBehavior.HoldEnd };
            a.Completed += (s, e) =>
            {
                if (token != _anim) return;
                el.BeginAnimation(UIElement.OpacityProperty, null);
                el.Opacity = to;
                if (done != null) done();
            };
            el.BeginAnimation(UIElement.OpacityProperty, a);
        }

        private void SlideY(UIElement el, double fromY, double toY, int startMs, int ms, int token)
        {
            var tt = el.RenderTransform as TranslateTransform;
            if (tt == null) { tt = new TranslateTransform(0, toY); el.RenderTransform = tt; }
            tt.Y = fromY;
            var a = new DoubleAnimation(fromY, toY, TimeSpan.FromMilliseconds(ms))
            { BeginTime = TimeSpan.FromMilliseconds(startMs), EasingFunction = Ease, FillBehavior = FillBehavior.HoldEnd };
            a.Completed += (s, e) =>
            {
                if (token != _anim) return;
                try { tt.BeginAnimation(TranslateTransform.YProperty, null); tt.Y = toY; }
                catch (Exception ex) { CrashLog.Write("intro slide done", ex); }
            };
            tt.BeginAnimation(TranslateTransform.YProperty, a);
        }

        // ================================================================== the drawing
        /// <summary>One slide's art, drawn on the spec's 520 x 340 grid.</summary>
        private static Canvas Scene(int index)
        {
            var c = new Canvas { Width = 520, Height = 340 };
            var bigWash = new Ellipse { Width = 336, Height = 336, Fill = Ui.Soft(Ui.Green, Theme.Dark ? (byte)0x13 : (byte)0x11) };
            Canvas.SetLeft(bigWash, 270 - 168);
            Canvas.SetTop(bigWash, 180 - 168);
            c.Children.Add(bigWash);
            var smallWash = new Ellipse { Width = 156, Height = 156, Fill = Ui.Soft(Ui.Blue, Theme.Dark ? (byte)0x0E : (byte)0x0D) };
            Canvas.SetLeft(smallWash, 430 - 78);
            Canvas.SetTop(smallWash, 110 - 78);
            c.Children.Add(smallWash);
            var ground = new Line { X1 = 24, Y1 = 300, X2 = 496, Y2 = 300, Stroke = Ui.BrLine, StrokeThickness = 1.6 };
            c.Children.Add(ground);

            switch (index)
            {
                case 0:
                    Add(c, "till", 30, 150, 130, 150);
                    Add(c, "mon", 300, 160, 170, 140);
                    Connector(c, 168, 296, 228);
                    Chip(c, 232, 228, 26);
                    Add(c, "wifioff", 211, 207, 42, 42);
                    break;
                case 1:
                    Add(c, "factory", 14, 160, 180, 140);
                    Add(c, "resto", 312, 170, 168, 130);
                    Connector(c, 202, 308, 238);
                    Chip(c, 255, 238, 23);
                    Box(c);
                    break;
                case 2:
                    Add(c, "bowl", 10, 172, 168, 128);
                    Add(c, "jar", 226, 166, 96, 134);
                    Add(c, "card", 364, 152, 140, 148);
                    Connector(c, 186, 222, 238);
                    Connector(c, 330, 360, 238);
                    Caption(c, 94, "خامات أساسية");
                    Caption(c, 274, "خامات تشغيل");
                    Caption(c, 434, "وصفة المنتج");
                    break;
                default:
                    Add(c, "clip", 10, 158, 124, 142);
                    Add(c, "sheet", 196, 156, 116, 144);
                    Add(c, "drawer", 352, 160, 150, 140);
                    Connector(c, 142, 192, 238);
                    Connector(c, 320, 348, 238);
                    break;
            }
            return c;
        }

        private static void Caption(Canvas c, double centreX, string text)
        {
            var t = Ui.T(text, 12, Ui.BrDim);
            t.Width = 180;
            t.TextAlignment = TextAlignment.Center;
            t.TextWrapping = TextWrapping.NoWrap;
            Canvas.SetLeft(t, centreX - 90);
            Canvas.SetTop(t, 312);
            c.Children.Add(t);
        }

        private static void Chip(Canvas c, double cx, double cy, double r)
        {
            var chip = new Ellipse { Width = r * 2, Height = r * 2, Fill = Ui.BrBg, Stroke = Ui.BrLine, StrokeThickness = 1.5 };
            Canvas.SetLeft(chip, cx - r);
            Canvas.SetTop(chip, cy - r);
            c.Children.Add(chip);
        }

        private static void Box(Canvas c)
        {
            var box = new Rectangle { Width = 28, Height = 24, RadiusX = 4, RadiusY = 4, Stroke = Ui.BrAcc, StrokeThickness = 2, Fill = Ui.BrBg };
            Canvas.SetLeft(box, 241);
            Canvas.SetTop(box, 224);
            c.Children.Add(box);
            c.Children.Add(P("M241 234H269", 1.6, Ui.BrAcc, 0.6));
        }

        /// <summary>The dashed arrow between two objects, with its head.</summary>
        private static void Connector(Canvas c, double x1, double x2, double y)
        {
            var shaft = P("M" + F(x1) + " " + F(y) + "H" + F(x2), 2.2, Ui.BrAcc, 0.8, null, new double[] { 3, 9 });
            c.Children.Add(shaft);
            c.Children.Add(P("M" + F(x2 - 10) + " " + F(y - 7) + "L" + F(x2) + " " + F(y) + "L" + F(x2 - 10) + " " + F(y + 7), 2.2, Ui.BrAcc, 0.9));
        }

        private static string F(double v) => v.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);

        private static void Add(Canvas host, string kind, double x, double y, double w, double h)
        {
            var box = new Viewbox { Width = w, Height = h, Stretch = Stretch.Uniform, Child = Obj(kind) };
            Canvas.SetLeft(box, x);
            Canvas.SetTop(box, y);
            host.Children.Add(box);
        }

        private static Path P(string d, double thickness = 2.4, Brush stroke = null, double opacity = 1,
            Brush fill = null, double[] dash = null)
        {
            var p = new Path
            {
                Data = Geometry.Parse(d),
                Stroke = stroke ?? Ui.BrDim,
                StrokeThickness = thickness,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                StrokeLineJoin = PenLineJoin.Round,
                Fill = fill ?? Brushes.Transparent,
                Opacity = opacity
            };
            if (dash != null)
            {
                p.StrokeDashArray = new DoubleCollection(dash);
                p.StrokeDashCap = PenLineCap.Round;
            }
            return p;
        }

        private static Rectangle R(double x, double y, double w, double h, double r, double opacity = 1, Brush stroke = null, Brush fill = null)
        {
            return new Rectangle
            {
                Width = w, Height = h, RadiusX = r, RadiusY = r,
                Stroke = stroke ?? Ui.BrDim, StrokeThickness = 2.4, Fill = fill ?? Brushes.Transparent, Opacity = opacity,
                Margin = new Thickness(x, y, 0, 0), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top
            };
        }

        private static Ellipse D(double cx, double cy, double r, double opacity = 1, Brush stroke = null, Brush fill = null)
        {
            return new Ellipse
            {
                Width = r * 2, Height = r * 2, Stroke = stroke ?? Ui.BrDim, StrokeThickness = 2.4,
                Fill = fill ?? Brushes.Transparent, Opacity = opacity,
                Margin = new Thickness(cx - r, cy - r, 0, 0),
                HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top
            };
        }

        /// <summary>An object on its own little canvas: the coordinates are the spec's viewBox units.</summary>
        private static Canvas Obj(string kind)
        {
            double w = 130, h = 150;
            switch (kind)
            {
                case "till": w = 130; h = 150; break;
                case "mon": w = 170; h = 140; break;
                case "factory": w = 180; h = 140; break;
                case "resto": w = 160; h = 130; break;
                case "bowl": w = 150; h = 120; break;
                case "jar": w = 80; h = 110; break;
                case "card": w = 120; h = 130; break;
                case "clip": w = 120; h = 140; break;
                case "sheet": w = 110; h = 140; break;
                case "drawer": w = 140; h = 140; break;
                case "wifioff": w = 60; h = 60; break;
            }
            var c = new Canvas { Width = w, Height = h };
            Action<UIElement> add = e => c.Children.Add(e);

            switch (kind)
            {
                case "till":
                    add(P("M56 50V22L62 16L68 22L74 16L80 22L86 16L92 22L98 16V50"));
                    add(P("M63 30H91"));
                    add(P("M63 38H83"));
                    add(R(22, 50, 98, 92, 12));
                    add(R(36, 62, 70, 32, 6, 0.55));
                    add(P("M44 72H74", 2.4, null, 0.55));
                    add(P("M44 82H62", 2.4, null, 0.55));
                    add(P("M36 108H96", 2.4, null, 0.35));
                    add(D(46, 122, 3.2, 0.55)); add(D(64, 122, 3.2, 0.55)); add(D(82, 122, 3.2, 0.55));
                    add(D(46, 134, 3.2, 0.55)); add(D(64, 134, 3.2, 0.55)); add(D(82, 134, 3.2, 0.55));
                    break;
                case "mon":
                    add(R(6, 6, 158, 120, 10));
                    add(P("M6 32H164", 2.4, null, 0.45));
                    add(D(20, 19, 2.6, 0.55)); add(D(30, 19, 2.6, 0.55));
                    add(R(22, 46, 76, 9, 4.5, 0.3));
                    add(R(22, 46, 52, 9, 4.5, 1, Ui.BrAcc));
                    add(R(22, 66, 76, 9, 4.5, 0.3));
                    add(R(22, 66, 34, 9, 4.5, 1, Ui.BrAcc));
                    add(R(22, 86, 76, 9, 4.5, 0.3));
                    add(R(22, 86, 62, 9, 4.5, 1, Ui.BrBlue));
                    add(R(22, 106, 76, 9, 4.5, 0.3));
                    add(R(22, 106, 24, 9, 4.5, 1, Ui.BrBlue));
                    add(P("M114 112L126 92L138 102L152 70", 2.4, Ui.BrAcc, 0.9));
                    add(D(152, 70, 3.4, 1, Ui.BrAcc, Ui.BrBg));
                    break;
                case "factory":
                    add(P("M8 58V140H124V58L95 36V58L66 36V58L37 36V58L8 58Z"));
                    add(P("M132 140V30H150V140"));
                    add(R(127, 24, 28, 8, 2, 0.7));
                    add(R(20, 70, 14, 14, 3, 0.5));
                    add(R(44, 70, 14, 14, 3, 0.5));
                    add(R(68, 70, 14, 14, 3, 0.5));
                    add(P("M92 140V106H118V140", 2.4, Ui.BrAcc));
                    break;
                case "resto":
                    add(P("M34 92C34 66 52 50 80 50C108 50 126 66 126 92"));
                    add(P("M80 50V42"));
                    add(D(80, 38, 4, 1, Ui.BrAcc));
                    add(P("M24 92H136"));
                    add(P("M40 104H120", 2.4, null, 0.55));
                    add(P("M14 118H146", 2.4, null, 0.3));
                    add(P("M48 66L54 74", 2.4, null, 0.35));
                    break;
                case "bowl":
                    add(P("M18 58H132"));
                    add(P("M22 58C22 92 46 108 75 108C104 108 128 92 128 58"));
                    add(P("M50 82C60 88 90 88 100 82", 2.4, null, 0.35));
                    add(D(46, 34, 12, 1, Ui.BrAcc));
                    add(P("M46 22V18M42 21L46 24L50 21", 2.4, Ui.BrAcc));
                    add(P("M68 40C64 30 70 22 77 22C84 22 90 30 86 40C86 44 82 46 77 46C72 46 68 44 68 40Z", 2.4, null, 0.7));
                    add(P("M77 27V42", 2.4, null, 0.35));
                    add(P("M104 40C100 32 106 24 114 24C122 24 126 32 122 38C122 42 118 44 113 44C108 44 104 42 104 40Z", 2.4, null, 0.7));
                    add(P("M113 24V18", 2.4, null, 0.5));
                    break;
                case "jar":
                    add(R(16, 6, 48, 13, 4));
                    add(P("M20 19H60C63 27 63 36 63 56V90C63 99 57 104 48 104H32C23 104 17 99 17 90V56C17 36 17 27 20 19Z"));
                    add(P("M17 72C30 66 50 66 63 72", 2.4, Ui.BrAcc, 0.85));
                    add(P("M17 74V90C17 99 23 104 32 104H48C57 104 63 99 63 90V74", 2.4, Ui.BrAcc, 0.55, Ui.Soft(Ui.Green, 0x13)));
                    add(R(27, 42, 26, 18, 3, 0.5));
                    add(P("M32 49H48", 2.4, null, 0.45));
                    add(P("M32 55H42", 2.4, null, 0.45));
                    break;
                case "card":
                    add(R(8, 8, 104, 114, 10));
                    add(P("M8 36H112", 2.4, null, 0.45));
                    add(P("M20 22H72", 2.4, null, 0.55));
                    add(D(28, 54, 5, 1, Ui.BrAcc)); add(P("M40 54H98", 2.4, null, 0.5));
                    add(D(28, 74, 5, 1, Ui.BrAcc)); add(P("M40 74H88", 2.4, null, 0.5));
                    add(D(28, 94, 5, 1, Ui.BrAcc)); add(P("M40 94H94", 2.4, null, 0.5));
                    add(P("M24 51L27 54L32 48", 2.4, Ui.BrAcc));
                    add(P("M24 71L27 74L32 68", 2.4, Ui.BrAcc));
                    add(P("M24 91L27 94L32 88", 2.4, Ui.BrAcc));
                    break;
                case "clip":
                    add(R(12, 18, 96, 114, 10));
                    add(R(44, 8, 32, 18, 6));
                    add(P("M26 46H94", 2.4, null, 0.45));
                    add(P("M34 66H86", 2.4, null, 0.4));
                    add(P("M34 84H78", 2.4, null, 0.4));
                    add(P("M34 102H84", 2.4, null, 0.4));
                    add(P("M34 118H70", 2.4, null, 0.4));
                    add(P("M26 62L30 66L36 58", 2.4, Ui.BrAcc));
                    add(P("M26 80L30 84L36 76", 2.4, Ui.BrAcc));
                    add(P("M26 98L30 102L36 94", 2.4, Ui.BrAcc));
                    break;
                case "sheet":
                    add(P("M8 14H102V132H8Z"));
                    add(P("M8 14H102V36H8Z", 2.4, null, 1, Ui.Soft(Ui.Green, 0x13)));
                    add(P("M40 36V132", 2.4, null, 0.3));
                    add(P("M72 36V132", 2.4, null, 0.3));
                    add(P("M8 58H102", 2.4, null, 0.3));
                    add(P("M8 80H102", 2.4, null, 0.3));
                    add(P("M8 102H102", 2.4, null, 0.3));
                    add(P("M16 27H34", 2.4, null, 0.5));
                    add(P("M46 27H66", 2.4, null, 0.5));
                    add(P("M78 27H96", 2.4, null, 0.5));
                    add(D(80, 112, 15, 0.8, Ui.BrAcc));
                    add(P("M72 112L78 118L89 105", 2.4, Ui.BrAcc));
                    break;
                case "drawer":
                    add(R(12, 26, 116, 106, 8));
                    add(R(22, 36, 96, 26, 4, 0.55));
                    add(R(22, 68, 96, 26, 4, 0.55));
                    add(R(22, 100, 96, 26, 4, 0.55));
                    add(P("M58 49H82", 2.4, null, 0.55));
                    add(P("M58 81H82", 2.4, null, 0.55));
                    add(P("M58 113H82", 2.4, null, 0.55));
                    add(P("M30 36V20H46V36", 2.4, Ui.BrAcc));
                    add(P("M52 36V24H66V36", 2.4, Ui.BrAcc, 0.75));
                    add(P("M72 36V28H84V36", 2.4, Ui.BrAcc, 0.5));
                    break;
                case "wifioff":
                    add(P("M8 24C20 14 40 14 52 24", 2.4, null, 0.45));
                    add(P("M16 33C24 27 36 27 44 33", 2.4, null, 0.7));
                    add(P("M24 42C28 39 32 39 36 42", 2.4, null, 0.9));
                    add(D(30, 49, 2.4, 1, Ui.BrDim, Ui.BrDim));
                    add(P("M10 10L50 50", 2.4, Ui.BrAcc));
                    break;
            }
            return c;
        }
    }
}
