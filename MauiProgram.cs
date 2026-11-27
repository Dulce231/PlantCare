using Microsoft.Extensions.Logging;
using PlantCare.Services;
using PlantCare.Pages;

namespace PlantCare;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
            });

        builder.Services.AddSingleton<PlantStorageService>();
        builder.Services.AddSingleton<PlantNetService>();
        builder.Services.AddSingleton<PerenualService>();
        builder.Services.AddSingleton<INaturalistService>();
        builder.Services.AddSingleton<AppShell>();
        builder.Services.AddSingleton<MainPage>();
        builder.Services.AddSingleton<IdentifyPage>();
        builder.Services.AddSingleton<ExplorePage>();
        builder.Services.AddSingleton<MyPlantsPage>();
        builder.Services.AddTransient<ResultPage>();
        builder.Services.AddTransient<TaxonDetailPage>();

#if DEBUG
        builder.Logging.AddDebug();
#endif
        return builder.Build();
    }
}