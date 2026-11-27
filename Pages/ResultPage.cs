using PlantCare.Models;
using PlantCare.Services;

namespace PlantCare.Pages;

public class ResultPage : ContentPage, IQueryAttributable
{
    private readonly PlantStorageService _storage;

    public ResultPage(PlantStorageService storage)
    {
        _storage = storage;
        Title = "Resultado";
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (!query.TryGetValue("plant", out var value) || value is not Plant plant)
        {
            Content = PageHelpers.Layout(PageHelpers.Body("No se recibió la planta identificada."));
            return;
        }

        var photo = new Image { Source = PageHelpers.PlantImage(plant.PhotoPath),
            HeightRequest = 230, Aspect = Aspect.AspectFill };
        var name = PageHelpers.Heading(plant.CommonName, 25);
        var scientific = new Label { Text = plant.ScientificName,
            FontAttributes = FontAttributes.Italic, HorizontalOptions = LayoutOptions.Center };
        var confidence = PageHelpers.Body($"Confianza estimada: {plant.Confidence:P0}");
        var description = PageHelpers.Body($"Información general: {plant.Description}");
        var care = PageHelpers.Heading("Cuidados recomendados", 20);
        var watering = PageHelpers.Body($"💧 Riego: {plant.Watering}");
        var sunlight = PageHelpers.Body($"☀️ Luz: {plant.Sunlight}");
        var temperature = PageHelpers.Body($"🌡️ {plant.Temperature}");
        var save = PageHelpers.GreenButton("♡ Guardar planta", async () =>
        {
            try
            {
                await _storage.SavePlantAsync(plant);
                await DisplayAlertAsync("Guardada", "La planta se agregó a Mis plantas.", "Aceptar");
            }
            catch (Exception ex)
            {
                await DisplayAlertAsync("No se pudo guardar", ex.Message, "Aceptar");
            }
        });

        Content = new ScrollView { Content = PageHelpers.Layout(photo, name, scientific,
            confidence, description, care, watering, sunlight, temperature, save) };
    }
}
