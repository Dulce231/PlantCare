using PlantCare.Pages;

namespace PlantCare;

public class AppShell : Shell
{
    public AppShell(MainPage inicio, IdentifyPage identificar,
                    MyPlantsPage misPlantas, SettingsPage ajustes)
    {
        FlyoutBehavior = FlyoutBehavior.Disabled;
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
        Items.Add(tabs);
    }
}