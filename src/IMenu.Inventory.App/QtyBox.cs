using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using IMenu.Inventory.Core;

namespace IMenu.Inventory.App
{
    /// <summary>
    /// The approved quantity field: [big] كجم + [small] جرام, in that order right to left.
    /// The small part only shows for units that have one, and it takes whole numbers.
    /// The value stays one number in the big unit, exactly like before.
    /// </summary>
    public class QtyBox : StackPanel
    {
        private readonly TextBox _big = F.Input("", true);
        private readonly TextBox _small = F.Input("", true);
        private readonly TextBlock _bigUnit = Ui.T("", 12, Ui.BrDim, true);
        private readonly TextBlock _smallUnit = Ui.T("", 12, Ui.BrDim, true);
        private readonly TextBlock _plus = Ui.T("و", 13, Ui.BrMute);
        private readonly TextBlock _note = Ui.T("", 11, Ui.BrAcc);
        private Unit _unit;
        private bool _quiet;
        private bool _compact;

        /// <summary>Raised whenever the typed quantity changes, including after normalising on blur.</summary>
        public event EventHandler Changed;

        public QtyBox()
        {
            Orientation = Orientation.Vertical;

            var fields = new StackPanel { Orientation = Orientation.Horizontal };
            ApplyWidths();
            fields.Children.Add(_big);
            fields.Children.Add(_bigUnit);
            fields.Children.Add(_plus);
            fields.Children.Add(_small);
            fields.Children.Add(_smallUnit);
            Children.Add(fields);

            _note.Visibility = Visibility.Collapsed;
            _note.Margin = new Thickness(0, 2, 0, 0);
            Children.Add(_note);

            _big.TextChanged += (s, e) => OnTyped();
            _small.TextChanged += (s, e) => OnTyped();
            _big.LostFocus += (s, e) => Normalise();
            _small.LostFocus += (s, e) => Normalise();

            ApplyLayout();
        }

        public Unit Unit { get { return _unit; } }

        /// <summary>
        /// Narrower fields, for the one place a quantity is typed inside a table row. Same two parts,
        /// same units, same rules: it is the same field, not a second kind of one.
        /// </summary>
        public bool Compact
        {
            get { return _compact; }
            set { _compact = value; ApplyWidths(); }
        }

        private void ApplyWidths()
        {
            _big.Width = _compact ? 42 : 64;
            _small.Width = _compact ? 36 : 52;
            _bigUnit.Margin = new Thickness(_compact ? 4 : 6, 0, 0, 0);
            _smallUnit.Margin = new Thickness(_compact ? 4 : 6, 0, 0, 0);
            _plus.Margin = new Thickness(_compact ? 3 : 6, 0, _compact ? 3 : 6, 0);
        }

        public void SetUnit(Unit u)
        {
            var keep = Value;
            _unit = u;
            ApplyLayout();
            if (keep.HasValue) ApplyValue(keep.Value, false);
        }

        private void ApplyLayout()
        {
            var hasSub = _unit != null && _unit.SubPer > 0;
            _bigUnit.Text = _unit == null ? "" : _unit.Name;
            _smallUnit.Text = hasSub ? (_unit.SubName ?? "") : "";
            _plus.Visibility = hasSub ? Visibility.Visible : Visibility.Collapsed;
            _small.Visibility = hasSub ? Visibility.Visible : Visibility.Collapsed;
            _smallUnit.Visibility = hasSub ? Visibility.Visible : Visibility.Collapsed;
        }

        /// <summary>The stored value, or null when nothing usable is typed.</summary>
        public double? Value
        {
            get
            {
                double v;
                string err;
                if (!Qty.TryParse(_big.Text, _small.Text, _unit, out v, out err)) return null;
                return v;
            }
        }

        public double Num { get { var v = Value; return v ?? 0; } }
        public bool HasValue { get { return Value.HasValue; } }

        /// <summary>True when something was typed but it is not a usable quantity.</summary>
        public bool Invalid
        {
            get
            {
                double v;
                string err;
                return !Qty.TryParse(_big.Text, _small.Text, _unit, out v, out err) && err != null;
            }
        }

        public string Error
        {
            get
            {
                double v;
                string err;
                Qty.TryParse(_big.Text, _small.Text, _unit, out v, out err);
                return err;
            }
        }

        /// <summary>Plain numeric text, for code that used to read a TextBox.</summary>
        public string Text
        {
            get
            {
                var v = Value;
                return v.HasValue ? InvMath.Round(v.Value).ToString("0.###", CultureInfo.InvariantCulture) : "";
            }
            set
            {
                double v;
                if (Qty.TryNum(value, out v)) ApplyValue(InvMath.Round(v), false);
                else ClearAll();
            }
        }

        /// <summary>
        /// Sets the value as a number, straight into the two fields. The sheet fills الفعلي from the
        /// phone with this: no number-to-text-to-number trip, so no culture, no separator and no parse
        /// can leave the field empty while the sheet knows the count.
        /// </summary>
        public void SetValue(double value)
        {
            ApplyValue(InvMath.Round(value), false);
        }

        public void Clear()
        {
            ClearAll();
            if (Changed != null) Changed(this, EventArgs.Empty);
        }

        private void ClearAll()
        {
            _quiet = true;
            _big.Text = "";
            _small.Text = "";
            _quiet = false;
            HideNote();
        }

        private void ApplyValue(double value, bool showNote)
        {
            var before = (_big.Text ?? "").Trim() + "|" + (_small.Text ?? "").Trim();
            double big, sub;
            Qty.Split(value, _unit, out big, out sub);

            _quiet = true;
            _big.Text = big.ToString("0.###", CultureInfo.InvariantCulture);
            _small.Text = _unit != null && _unit.SubPer > 0 && sub > 0 ? sub.ToString("0", CultureInfo.InvariantCulture) : "";
            _quiet = false;

            var after = (_big.Text ?? "").Trim() + "|" + (_small.Text ?? "").Trim();
            if (showNote && before != after) ShowNote("= " + Qty.Format(value, _unit), true);
            else HideNote();
        }

        private void OnTyped()
        {
            if (_quiet) return;
            double v;
            string err;
            if (!Qty.TryParse(_big.Text, _small.Text, _unit, out v, out err))
            {
                if (err != null) ShowNote(err, false);
                else HideNote();
            }
            else
            {
                HideNote();
            }
            if (Changed != null) Changed(this, EventArgs.Empty);
        }

        private void Normalise()
        {
            double v;
            string err;
            if (!Qty.TryParse(_big.Text, _small.Text, _unit, out v, out err))
            {
                if (err != null) ShowNote(err, false);
                return;
            }
            ApplyValue(v, true);
        }

        private void ShowNote(string text, bool good)
        {
            _note.Text = text ?? "";
            _note.Foreground = good ? Ui.BrAcc : Ui.BrBad;
            _note.Visibility = string.IsNullOrEmpty(text) ? Visibility.Collapsed : Visibility.Visible;
        }

        private void HideNote()
        {
            _note.Text = "";
            _note.Visibility = Visibility.Collapsed;
        }
    }
}
