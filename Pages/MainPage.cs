using PlantCare.Services;

namespace PlantCare.Pages;

public class MainPage : ContentPage
{
    public MainPage(PlantStorageService storage) 
    {
        Title = "PlantCare";
        BackgroundColor = PageHelpers.Cream;

        var logo = new Label
        {
            Text = "🌱 PlantCare",
            FontSize = 34, FontAttributes = FontAttributes.Bold,
            TextColor = Colors.Black, HorizontalOptions = LayoutOptions.Center
        };
        var subtitle = new Label
        {
            Text = "Identifica. Aprende. Cuida.",
            FontSize = 16, HorizontalOptions = LayoutOptions.Center
        };
        var image = new Image
        {
            HeightRequest = 190,
            Aspect = Aspect.AspectFit, HorizontalOptions = LayoutOptions.Center
        };
        var identify = PageHelpers.GreenButton("📷  Identificar planta",
            async () => await Shell.Current.GoToAsync("//identificar"));
        var explore = PageHelpers.GreenButton("🔎  Explorar especies",
            async () => await Shell.Current.GoToAsync("//explorar"));
        var collection = PageHelpers.GreenButton("🌿  Mi colección",
            async () => await Shell.Current.GoToAsync("//misplantas"));
        var recent = new Label { Text = "Mis últimas plantas", FontSize = 20,
            FontAttributes = FontAttributes.Bold, TextColor = Colors.Black };
        var recentList = new VerticalStackLayout { Spacing = 6 };

        Content = new ScrollView
        {
            Content = PageHelpers.Layout(logo, subtitle, image, identify, explore, recent,
                recentList, collection)
        };

        Appearing += async (_, _) =>
        {
            recentList.Children.Clear();
            var plants = await storage.GetPlantsAsync();
            foreach (var p in plants.Take(3))
                recentList.Children.Add(PageHelpers.Body($"🌱 {p.CommonName} — {p.IdentifiedAt:dd/MM/yyyy}"));
            if (plants.Count == 0)
                recentList.Children.Add(PageHelpers.Body("Todavía no has guardado plantas."));
        };
    }
}