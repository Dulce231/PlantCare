using PlantCare.Pages;

namespace PlantCare;

public class AppShell : Shell
{
    public AppShell(MainPage inicio, IdentifyPage identificar, ExplorePage explorar, MyPlantsPage misPlantas)
    {
        FlyoutBehavior = FlyoutBehavior.Disabled;

        // Barra superior (pantallas de detalle) y barra de pestañas.
        SetBackgroundColor(this, Ui.Background);
        SetForegroundColor(this, Ui.Ink);
        SetTitleColor(this, Ui.Ink);
        SetNavBarHasShadow(this, false);
        SetTabBarBackgroundColor(this, Colors.White);
        SetTabBarForegroundColor(this, Ui.Primary);
        SetTabBarTitleColor(this, Ui.Primary);
        SetTabBarUnselectedColor(this, Ui.InkMuted);

        var tabs = new TabBar();
        tabs.Items.Add(Tab("Inicio", "inicio", "tab_home.png", inicio));
        tabs.Items.Add(Tab("Identificar", "identificar", "tab_camera.png", identificar));
        tabs.Items.Add(Tab("Explorar", "explorar", "tab_search.png", explorar));
        tabs.Items.Add(Tab("Mis plantas", "misplantas", "tab_leaf.png", misPlantas));
        Items.Add(tabs);

        Routing.RegisterRoute(nameof(ResultPage), typeof(ResultPage));
        Routing.RegisterRoute(nameof(TaxonDetailPage), typeof(TaxonDetailPage));
    }

    private static ShellContent Tab(string title, string route, string icon, Page page) => new()
    {
        Title = title, Route = route, Icon = icon, Content = page
    };
}
