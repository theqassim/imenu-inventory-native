using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace IMenu.Inventory.App
{
    /// <summary>
    /// The one search field in the app: magnifier on the right, placeholder text, and a small clear
    /// button once something is typed. It filters as you type; nothing to press.
    /// </summary>
    public class SearchBox : Border
    {
        private readonly TextBox _input = new TextBox();
        private readonly TextBlock _placeholder;
        private readonly Button _clear;

        public event EventHandler Changed;

        public SearchBox(string placeholder, double width = 300)
        {
            Width = width;
            Height = 40;
            Background = Ui.BrField;
            BorderBrush = Ui.BrHeadLine;
            BorderThickness = new Thickness(1);
            CornerRadius = new CornerRadius(6);
            Padding = new Thickness(12, 0, 12, 0);

            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var fieldHost = new Grid { VerticalAlignment = VerticalAlignment.Center };
            _input.Background = Brushes.Transparent;
            _input.BorderThickness = new Thickness(0);
            _input.Foreground = Ui.BrTxt;
            _input.CaretBrush = Ui.BrTxt;
            _input.FontFamily = Ui.Font;
            _input.FontSize = 15;
            _input.VerticalContentAlignment = VerticalAlignment.Center;
            fieldHost.Children.Add(_input);

            _placeholder = Ui.T(placeholder ?? "", 15, Ui.BrMute);
            _placeholder.IsHitTestVisible = false;
            _placeholder.Margin = new Thickness(2, 0, 0, 0);
            fieldHost.Children.Add(_placeholder);
            g.Children.Add(fieldHost);

            var icon = Icons.Icon("search", 16, Ui.BrMute);
            icon.Margin = new Thickness(8, 0, 0, 0);
            Grid.SetColumn(icon, 1);
            g.Children.Add(icon);

            _clear = Ui.Btn("", false, (a, b) => { Text = ""; }, true);
            _clear.Content = Icons.Icon("close", 11, Ui.BrMute);
            _clear.Width = 24;
            _clear.Height = 24;
            _clear.Padding = new Thickness(0);
            _clear.Margin = new Thickness(6, 0, 0, 0);
            _clear.VerticalAlignment = VerticalAlignment.Center;
            _clear.Visibility = Visibility.Collapsed;
            Grid.SetColumn(_clear, 2);
            g.Children.Add(_clear);

            Child = g;

            // clicking the padding or the icon should put the caret in the field
            MouseLeftButtonUp += (s, e) => FocusInput();

            _input.TextChanged += (s, e) =>
            {
                _placeholder.Visibility = _input.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
                _clear.Visibility = _input.Text.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
                if (Changed != null) Changed(this, EventArgs.Empty);
            };
        }

        public string Text
        {
            get { return _input.Text ?? ""; }
            set
            {
                _input.Text = value ?? "";
                _placeholder.Visibility = _input.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
                _clear.Visibility = _input.Text.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
            }
        }

        public void FocusInput()
        {
            _input.Focus();
            _input.CaretIndex = _input.Text.Length;
        }
    }
}
