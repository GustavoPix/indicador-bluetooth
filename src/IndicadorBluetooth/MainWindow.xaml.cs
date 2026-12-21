using IndicadorBluetooth.Views;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace IndicadorBluetooth;

public sealed partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        AppWindow.Resize(new Windows.Graphics.SizeInt32(820, 600));
        AppWindow.SetIcon(Path.Combine(AppContext.BaseDirectory, "Assets", "app.ico"));

        // Fechar a janela só esconde: o app continua na bandeja.
        Closed += (_, args) =>
        {
            args.Handled = true;
            AppWindow.Hide();
        };

        Navigate("devices");
    }

    public void Navigate(string page)
    {
        var item = Nav.MenuItems.OfType<NavigationViewItem>().First(i => (string)i.Tag == page);
        Nav.SelectedItem = item;
    }

    private void Nav_SelectionChanged(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
    {
        var page = (args.SelectedItem as NavigationViewItem)?.Tag as string;
        var type = page switch
        {
            "settings" => typeof(SettingsPage),
            "about" => typeof(AboutPage),
            _ => typeof(DevicesPage),
        };
        if (ContentFrame.CurrentSourcePageType != type) ContentFrame.Navigate(type);
    }
}
