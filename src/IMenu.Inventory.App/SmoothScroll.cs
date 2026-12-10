using System;
using System.Diagnostics;
using System.Windows.Controls;
using System.Windows.Threading;

namespace IMenu.Inventory.App
{
    /// <summary>
    /// Wheel scrolling that glides instead of snapping. WPF's default moves a fixed number of lines
    /// per notch in one step; this walks the offset to the new target over a short eased run, and a
    /// second notch retargets from where the content is now rather than queueing behind the first.
    /// Only the menu uses it: the page keeps the standard behaviour.
    /// </summary>
    internal sealed class SmoothScroll
    {
        private readonly ScrollViewer _view;
        private readonly DispatcherTimer _timer;
        private readonly Stopwatch _clock = new Stopwatch();
        private double _from;
        private double _to;
        private double _lastSet = -1;
        private readonly int _durationMs;

        public SmoothScroll(ScrollViewer view, int durationMs = 190)
        {
            _view = view;
            _durationMs = durationMs;
            // render priority keeps the glide even with the CPU busy, and 15ms is one frame on the
            // 60Hz screens this runs on without a graphics card
            _timer = new DispatcherTimer(DispatcherPriority.Render) { Interval = TimeSpan.FromMilliseconds(15) };
            _timer.Tick += Tick;
        }

        /// <summary>One wheel notch, in the wheel's own units. False when there is nothing to scroll,
        /// so the caller can let the event travel on.</summary>
        public bool Wheel(int delta)
        {
            if (_view == null || _view.ScrollableHeight <= 0) return false;
            var step = delta / 120.0 * 64.0;
            To(_view.VerticalOffset - step);
            return true;
        }

        public void To(double target)
        {
            if (_view == null) return;
            var clamped = Math.Max(0, Math.Min(_view.ScrollableHeight, target));
            _from = _view.VerticalOffset;
            _to = clamped;
            if (Math.Abs(_to - _from) < 0.5) return;
            _clock.Restart();
            if (!_timer.IsEnabled) _timer.Start();
        }

        private void Tick(object sender, EventArgs e)
        {
            // the bar was dragged (or the list re-measured): let the user's own position win
            if (_lastSet >= 0 && Math.Abs(_view.VerticalOffset - _lastSet) > 2)
            {
                _timer.Stop();
                return;
            }
            var p = _clock.Elapsed.TotalMilliseconds / _durationMs;
            if (p >= 1)
            {
                _timer.Stop();
                _lastSet = _to;
                _view.ScrollToVerticalOffset(_to);
                return;
            }
            var eased = 1 - Math.Pow(1 - p, 3);
            _lastSet = _from + (_to - _from) * eased;
            _view.ScrollToVerticalOffset(_lastSet);
        }
    }
}
