using PlantCare.Pages;

namespace PlantCare;

public class AppShell : Shell
{
    public AppShell(MainPage inicio, IdentifyPage identificar,
                    ExplorePage explorar, MyPlantsPage misPlantas, SettingsPage ajustes)
    {
        FlyoutBehavior = FlyoutBehavior.Disabled;
        Shell.SetBackgroundColor(this, PageHelpers.Cream);
        Shell.SetForegroundColor(this, Colors.Black);
        Shell.SetTitleColor(this, Colors.Black);
        Shell.SetTabBarBackgroundColor(this, PageHelpers.Cream);
        Shell.SetTabBarTitleColor(this, Colors.Black);
        Shell.SetTabBarUnselectedColor(this, Colors.Black);
        var tabs = new TabBar();

        tabs.Items.Add(new ShellContent
        {
            Title = "Inicio",
            Route = "inicio",
            Content = inicio
        });
        tabs.Items.Add(new ShellContent
        {
            Title = "Identificar",
            Route = "identificar",
            Content = identificar
        });
        tabs.Items.Add(new ShellContent
        {
            Title = "Explorar",
            Route = "explorar",
            Content = explorar
        });
        tabs.Items.Add(new ShellContent
        {
            Title = "Mis plantas",
            Route = "misplantas",
            Content = misPlantas
        });
        tabs.Items.Add(new ShellContent
        {
            Title = "Ajustes",
            Route = "ajustes",
            Content = ajustes
        });

        Routing.RegisterRoute(nameof(ResultPage), typeof(ResultPage));
        Routing.RegisterRoute(nameof(TaxonDetailPage), typeof(TaxonDetailPage));
        Items.Add(tabs);
    }
}