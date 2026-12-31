using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Threading;

namespace AcrSteerLock
{
    public class SettingsView : UserControl
    {
        readonly DispatcherTimer refresh = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };

        public SettingsView(SteerLockPlugin plugin)
        {
            var s = plugin.Settings;
            var panel = new StackPanel { Margin = new Thickness(16) };
            var status = new TextBlock { FontSize = 18, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 16) };
            panel.Children.Add(status);

            var on = new CheckBox { Content = "Set the base's hard stop to the car's steering angle", IsChecked = s.Enabled };
            on.Click += (a, b) => { s.Enabled = on.IsChecked == true; plugin.Save(); };
            panel.Children.Add(on);

            bool filling = false;
            var firmPanel = new StackPanel { Visibility = Visibility.Collapsed };   // shown once a base with levels is found
            firmPanel.Children.Add(new TextBlock { Text = "Firmness of the stop", Margin = new Thickness(0, 12, 0, 4) });
            var firm = new ComboBox { Width = 160, HorizontalAlignment = HorizontalAlignment.Left };
            firm.SelectionChanged += (a, b) => { if (!filling) { s.Firmness = firm.SelectedIndex; plugin.Save(); } };
            firmPanel.Children.Add(firm);
            panel.Children.Add(firmPanel);

            panel.Children.Add(new TextBlock { Text = "Extra degrees past the car's angle (0 to 90)", Margin = new Thickness(0, 12, 0, 4) });
            var extra = new TextBox { Width = 160, HorizontalAlignment = HorizontalAlignment.Left, Text = s.ExtraDegrees.ToString() };
            extra.LostFocus += (a, b) =>
            {
                int v;
                if (int.TryParse(extra.Text, out v) && v >= 0 && v <= 90) { s.ExtraDegrees = v; plugin.Save(); }
                else extra.Text = s.ExtraDegrees.ToString();
            };
            panel.Children.Add(extra);

            panel.Children.Add(new TextBlock { Text = "Cars seen so far. Type an angle in Override to use it instead; empty it to go back.", Margin = new Thickness(0, 16, 0, 4) });
            var grid = new DataGrid { AutoGenerateColumns = false, CanUserAddRows = false, CanUserDeleteRows = false, ItemsSource = s.Cars.ToList() };
            grid.Columns.Add(new DataGridTextColumn { Header = "Car", Binding = new Binding("Name"), IsReadOnly = true, Width = 260 });
            grid.Columns.Add(new DataGridTextColumn { Header = "Game angle", Binding = new Binding("Angle"), IsReadOnly = true, Width = 110 });
            var over = new Binding("Override") { TargetNullValue = "" };
            over.ValidationRules.Add(new AngleRule());
            grid.Columns.Add(new DataGridTextColumn { Header = "Override", Binding = over, Width = 110 });
            grid.RowEditEnding += (a, b) => Dispatcher.BeginInvoke(new Action(plugin.Save), DispatcherPriority.Background);
            panel.Children.Add(grid);

            Content = new ScrollViewer { Content = panel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            IWheelBase shown = null;
            Action show = () =>
            {
                var wheel = plugin.Controller.Wheel ?? shown ?? WheelBases.All.FirstOrDefault(b => b.IsConnected());
                if (wheel != null && wheel != shown)
                {
                    shown = wheel;
                    var levels = wheel.FirmnessLevels;
                    filling = true;
                    firm.ItemsSource = levels;
                    firm.SelectedIndex = Math.Min(s.Firmness ?? levels.Length - 1, levels.Length - 1);
                    filling = false;
                    firmPanel.Visibility = levels.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
                }
                status.Text = (plugin.Controller.Car != "" ? plugin.Controller.Car + ": " : "") + plugin.StatusText;
                if (grid.Items.Count != s.Cars.Count) grid.ItemsSource = s.Cars.ToList();
            };
            refresh.Tick += (a, b) => show();
            Loaded += (a, b) => { show(); refresh.Start(); };
            Unloaded += (a, b) => refresh.Stop();
        }

        class AngleRule : ValidationRule
        {
            public override ValidationResult Validate(object value, System.Globalization.CultureInfo culture)
            {
                int v; var t = (value as string ?? "").Trim();
                return t == "" || (int.TryParse(t, out v) && v >= 90 && v <= 2520)
                    ? ValidationResult.ValidResult : new ValidationResult(false, "90 to 2520");
            }
        }
    }
}
