using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using System.Windows.Controls;

namespace IMenu.Inventory.App
{
    /// <summary>Small, short animations. Nothing blocks input and everything ends on its final value.</summary>
    public static class Anim
    {
        private static readonly IEasingFunction Ease = new CubicEase { EasingMode = EasingMode.EaseOut };

        public static void FadeSlide(UIElement el, int delayMs = 0, double fromY = 14, int ms = 320)
        {
            var tt = new TranslateTransform(0, fromY);
            el.RenderTransform = tt;
            el.Opacity = 0;
            var begin = TimeSpan.FromMilliseconds(delayMs);
            el.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(ms)) { BeginTime = begin, EasingFunction = Ease });
            tt.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(fromY, 0, TimeSpan.FromMilliseconds(ms)) { BeginTime = begin, EasingFunction = Ease });
        }

        /// <summary>Grows along X from the right edge (RTL start).</summary>
        public static void GrowX(FrameworkElement el, int delayMs = 0, int ms = 700)
        {
            el.RenderTransformOrigin = new Point(1, 0.5);
            var st = new ScaleTransform(0, 1);
            el.RenderTransform = st;
            st.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(ms)) { BeginTime = TimeSpan.FromMilliseconds(delayMs), EasingFunction = Ease });
        }

        public static void GrowY(FrameworkElement el, int delayMs = 0, int ms = 700)
        {
            el.RenderTransformOrigin = new Point(0.5, 1);
            var st = new ScaleTransform(1, 0);
            el.RenderTransform = st;
            st.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(ms)) { BeginTime = TimeSpan.FromMilliseconds(delayMs), EasingFunction = Ease });
        }

        public static void CountUp(TextBlock tb, double target, Func<double, string> format, int ms = 700)
        {
            var start = DateTime.Now;
            var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(16) };
            tb.Text = format(0);
            timer.Tick += (s, e) =>
            {
                var t = (DateTime.Now - start).TotalMilliseconds / ms;
                if (t >= 1) { timer.Stop(); tb.Text = format(target); return; }
                var eased = 1 - Math.Pow(1 - t, 3);
                tb.Text = format(target * eased);
            };
            timer.Start();
        }

        /// <summary>Soft lift on hover for cards and buttons.</summary>
        public static void HoverLift(FrameworkElement el)
        {
            var tt = new TranslateTransform();
            el.RenderTransform = tt;
            el.MouseEnter += (s, e) => tt.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(-2, TimeSpan.FromMilliseconds(120)));
            el.MouseLeave += (s, e) => tt.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(0, TimeSpan.FromMilliseconds(160)));
        }
    }
}
