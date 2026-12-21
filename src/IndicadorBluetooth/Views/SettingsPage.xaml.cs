using IndicadorBluetooth.Core.Models;
using IndicadorBluetooth.Helpers;
using Microsoft.UI.Xaml.Controls;

namespace IndicadorBluetooth.Views;

public sealed partial class SettingsPage : Page
{
    private readonly bool _loading;

    public SettingsPage()
    {
        _loading = true;
        InitializeComponent();

        var s = App.Settings.Settings;
        TrayModeRadios.SelectedIndex = s.TrayMode == TrayMode.Single ? 1 : 0;
        StartupSwitch.IsOn = s.StartWithWindows;
        RefreshBox.Value = s.RefreshSeconds;

        _loading = false;
    }

    private void TrayMode_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (_loading) return;
        App.Settings.Settings.TrayMode = TrayModeRadios.SelectedIndex == 1 ? TrayMode.Single : TrayMode.PerDevice;
        App.Settings.Save();
    }

    private void Startup_Toggled(object sender, Microsoft.UI.Xaml.RoutedEventArgs e)
    {
        if (_loading) return;
        App.Settings.Settings.StartWithWindows = StartupSwitch.IsOn;
        App.Settings.Save();
        StartupManager.Apply(StartupSwitch.IsOn);
    }

    private void Refresh_Changed(NumberBox sender, NumberBoxValueChangedEventArgs args)
    {
        if (_loading || double.IsNaN(sender.Value)) return;
        App.Settings.Settings.RefreshSeconds = (int)Math.Clamp(sender.Value, 5, 600);
        App.Settings.Save();
    }
}
