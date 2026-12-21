using IndicadorBluetooth.Core.Models;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace IndicadorBluetooth.Views;

public sealed partial class DevicesPage : Page
{
    public DevicesPage()
    {
        InitializeComponent();
        Loaded += (_, _) =>
        {
            App.Devices.Changed += Devices_Changed;
            Reload();
        };
        Unloaded += (_, _) => App.Devices.Changed -= Devices_Changed;
    }

    private void Devices_Changed(object? sender, EventArgs e) => DispatcherQueue.TryEnqueue(Reload);

    private void Reload()
    {
        var items = App.Devices.GetAll().Select(d => new DeviceItem(d)).ToList();
        List.ItemsSource = items;
        EmptyText.Visibility = items.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private async void Edit_Click(object sender, RoutedEventArgs e)
    {
        var device = App.Devices.Find((string)((Button)sender).Tag);
        if (device is null) return;

        var nameBox = new TextBox { Header = "Nome", Text = device.DisplayName, PlaceholderText = device.Name };

        var typeBox = new ComboBox { Header = "Ícone", HorizontalAlignment = HorizontalAlignment.Stretch };
        foreach (var type in Enum.GetValues<DeviceType>())
            typeBox.Items.Add(new ComboBoxItem { Content = type.ToDisplayName(), Tag = type });
        SelectType(typeBox, device.DisplayType);

        var restore = new HyperlinkButton { Content = "Restaurar nome e ícone detectados" };
        restore.Click += (_, _) =>
        {
            nameBox.Text = device.Name;
            SelectType(typeBox, device.Type);
        };

        var dialog = new ContentDialog
        {
            XamlRoot = XamlRoot,
            Title = "Editar dispositivo",
            Content = new StackPanel { Spacing = 12, MinWidth = 320, Children = { nameBox, typeBox, restore } },
            PrimaryButtonText = "Salvar",
            CloseButtonText = "Cancelar",
            DefaultButton = ContentDialogButton.Primary,
        };

        if (await dialog.ShowAsync() != ContentDialogResult.Primary) return;

        var name = nameBox.Text.Trim();
        var chosen = (DeviceType)((ComboBoxItem)typeBox.SelectedItem).Tag;
        App.Devices.Edit(
            device.Id,
            name == device.Name ? null : name,
            chosen == device.Type ? null : chosen);
    }

    private async void Delete_Click(object sender, RoutedEventArgs e)
    {
        var device = App.Devices.Find((string)((Button)sender).Tag);
        if (device is null) return;

        var dialog = new ContentDialog
        {
            XamlRoot = XamlRoot,
            Title = "Excluir dispositivo?",
            Content = $"\"{device.DisplayName}\" sai da lista. Se ele conectar de novo, volta como um dispositivo novo.",
            PrimaryButtonText = "Excluir",
            CloseButtonText = "Cancelar",
            DefaultButton = ContentDialogButton.Close,
        };

        if (await dialog.ShowAsync() == ContentDialogResult.Primary)
            App.Devices.Delete(device.Id);
    }

    private static void SelectType(ComboBox box, DeviceType type) =>
        box.SelectedItem = box.Items.Cast<ComboBoxItem>().First(i => (DeviceType)i.Tag == type);
}
