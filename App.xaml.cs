using PlantCare.Pages;

namespace PlantCare;

public partial class App : Application
{
    public App(MainPage mainPage, IdentifyPage identifyPage,
               MyPlantsPage myPlantsPage, SettingsPage settingsPage)
    {
        InitializeComponent();
        MainPage = new AppShell(mainPage, identifyPage, myPlantsPage, settingsPage);
    }
}