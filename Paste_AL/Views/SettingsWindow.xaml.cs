using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Paste_AL.Models;

namespace Paste_AL.Views;

public partial class SettingsWindow : Window
{
    private readonly AppSettings _settings;
    private string _selectedColor;

    public AppSettings Result { get; private set; }

    public SettingsWindow(AppSettings currentSettings)
    {
        InitializeComponent();
        _settings = currentSettings;
        _selectedColor = currentSettings.AccentColor;
        Result = currentSettings;

        AutoStartCheck.IsChecked = currentSettings.AutoStart;
        BuildColorSwatches();
    }

    private void BuildColorSwatches()
    {
        var swatchStyle = (Style)FindResource("SwatchBtn");
        int idx = 0;

        foreach (var (name, hex) in AppSettings.Presets)
        {
            var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
            var isSelected = name == _settings.ThemePreset;
            var btn = new Button
            {
                Background = brush,
                Style = swatchStyle,
                Tag = isSelected ? "1" : "0",
                ToolTip = name
            };

            // Place in 2×3 grid
            int row = idx / 3;
            int col = idx % 3;
            Grid.SetRow(btn, row);
            Grid.SetColumn(btn, col);
            btn.HorizontalAlignment = HorizontalAlignment.Center;
            btn.VerticalAlignment = VerticalAlignment.Center;

            btn.Click += (_, _) =>
            {
                _selectedColor = hex;
                foreach (var child in ColorPresetsPanel.Children)
                {
                    if (child is Button b)
                        b.Tag = ReferenceEquals(b, btn) ? "1" : "0";
                }
            };
            ColorPresetsPanel.Children.Add(btn);
            idx++;
        }
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        Result = new AppSettings
        {
            AccentColor = _selectedColor,
            ThemePreset = AppSettings.Presets.FirstOrDefault(p => p.Value == _selectedColor).Key ?? "Custom",
            AutoStart = AutoStartCheck.IsChecked ?? false
        };

        DialogResult = true;
        Close();
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
