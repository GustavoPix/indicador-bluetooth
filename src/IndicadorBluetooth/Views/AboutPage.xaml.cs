using System.Reflection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace IndicadorBluetooth.Views;

public sealed partial class AboutPage : Page
{
    public AboutPage()
    {
        InitializeComponent();

        var version = typeof(App).Assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
            .Split('+')[0];
        VersionText.Text = $"Versão {version}";

        AuthorText.Text = $"Feito por {Credits.AuthorName}";

        // Sem endereço do site: mostra só o texto.
        if (string.IsNullOrEmpty(Credits.SiteUrl))
        {
            SiteLink.Visibility = Visibility.Collapsed;
            SiteText.Text = Credits.SiteText;
        }
        else
        {
            SiteLink.Content = Credits.SiteText;
            SiteLink.NavigateUri = new Uri(Credits.SiteUrl);
            SiteText.Visibility = Visibility.Collapsed;
        }

        GitHubLink.Content = Credits.GitHubText;
        GitHubLink.NavigateUri = new Uri(Credits.GitHubUrl);
        RepoLink.NavigateUri = new Uri(Credits.RepositoryUrl);
    }
}
