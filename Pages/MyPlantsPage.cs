using PlantCare.Models;
using PlantCare.Services;

namespace PlantCare.Pages;

public class MyPlantsPage : ContentPage
{
    private readonly PlantStorageService _storage;
    private readonly VerticalStackLayout _list = new() { Spacing = 12 };

    public MyPlantsPage(PlantStorageService storage)
    {
        _storage = storage;
        Title = "Mis plantas";
        var refresh = new Button { Text = "Actualizar lista", BackgroundColor = PageHelpers.Green,
            TextColor = Colors.White, CornerRadius = 20 };
        refresh.Clicked += async (_, _) => await LoadPlants();
        Content = new ScrollView { Content = PageHelpers.Layout(
            PageHelpers.Heading("Mis plantas"), PageHelpers.Body("Tu colección guardada en este dispositivo."),
            refresh, _list) };
        Appearing += async (_, _) => await LoadPlants();
    }

    private async Task LoadPlants()
    {
        _list.Children.Clear();
        var plants = await _storage.GetPlantsAsync();
        if (plants.Count == 0)
        {
            _list.Children.Add(PageHelpers.Body("Aún no hay plantas guardadas. Ve a Identificar para agregar una."));
            return;
        }

        foreach (var plant in plants)
        {
            var name = new Label { Text = $"{plant.CommonName}\n{plant.ScientificName}",
                VerticalOptions = LayoutOptions.Center, HorizontalOptions = LayoutOptions.FillAndExpand };
            var details = new Button { Text = "Ver", BackgroundColor = PageHelpers.Green,
                TextColor = Colors.White, CornerRadius = 16 };
            details.Clicked += async (_, _) => await Shell.Current.GoToAsync(nameof(ResultPage),
                new Dictionary<string, object> { ["plant"] = plant });
            var delete = new Button { Text = "Eliminar", BackgroundColor = Color.FromArgb("#B94A48"),
                TextColor = Colors.White, CornerRadius = 16 };
            delete.Clicked += async (_, _) =>
            {
                var confirm = await DisplayAlert("Eliminar", $"¿Eliminar {plant.CommonName}?", "Sí", "No");
                if (confirm) await _storage.DeletePlantAsync(plant.Id);
                await LoadPlants();
            };
            var row = new Grid { ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Auto)
            }, Padding = 12, BackgroundColor = Colors.White };
            row.Add(name, 0, 0);
            row.Add(details, 1, 0);
            row.Add(delete, 2, 0);
            _list.Children.Add(row);
        }
    }
}
