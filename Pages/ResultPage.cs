using PlantCare.Models;
using PlantCare.Services;

namespace PlantCare.Pages;

/// <summary>Resultado de una identificación o ficha de una planta guardada.</summary>
public class ResultPage : ContentPage, IQueryAttributable
{
    private readonly PlantStorageService _storage;
    private readonly INaturalistService _inaturalist;
    private readonly PerenualService _perenual;
    private readonly ContentView _familySlot = new();
    private readonly ContentView _careSlot = new();
    private readonly ContentView _descriptionSlot = new();
    private Task _details = Task.CompletedTask;
    private readonly Label _nameLabel = Ui.Title("", 28);

    public ResultPage(PlantStorageService storage, INaturalistService inaturalist, PerenualService perenual)
    {
        _storage = storage;
        _inaturalist = inaturalist;
        _perenual = perenual;
        Title = "Tu planta";
        BackgroundColor = Ui.Background;
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (!query.TryGetValue("plant", out var value) || value is not Plant plant)
        {
            Content = Ui.EmptyState("icon_info.png", "Sin información", "No se recibió la planta.");
            return;
        }
        var saved = query.TryGetValue("saved", out var s) && s is true;
        Build(plant, saved);
        // Una planta recién identificada se muestra al instante; la descripción y los cuidados llegan después.
        if (!saved && !plant.IsDemo && string.IsNullOrWhiteSpace(plant.FullDescription))
            _details = LoadDetails(plant);
    }

    private async Task LoadDetails(Plant plant)
    {
        _descriptionSlot.Content = Ui.Card(new HorizontalStackLayout
        {
            Spacing = 10,
            Children =
            {
                new ActivityIndicator { IsRunning = true, Color = Ui.Primary, WidthRequest = 22, HeightRequest = 22 },
                Ui.Muted("Buscando información sobre esta planta...", 14)
            }
        });

        var care = Task.Run(async () =>
        {
            try { await _perenual.EnrichAsync(plant); }
            catch { /* Los cuidados son opcionales: se quedan los generales. */ }
        });
        await Task.WhenAll(_inaturalist.EnrichAsync(plant), care);
        if (plant.Description == new Plant().Description)
            plant.Description = PlantDescription.Simplify(plant.CommonName, plant.ScientificName, plant.Family, null);

        MainThread.BeginInvokeOnMainThread(() => FillDetails(plant));
    }

    private void FillDetails(Plant plant)
    {
        var family = PlantDescription.FriendlyFamily(plant.Family);
        _familySlot.Content = family is null ? null : Ui.Chip(family);
        _nameLabel.Text = plant.CommonName;
        _careSlot.Content = new VerticalStackLayout
        {
            Spacing = 14,
            Children =
            {
                Ui.InfoRow("icon_water.png", "Riego", plant.Watering),
                Ui.InfoRow("icon_sun.png", "Luz", plant.Sunlight),
                Ui.InfoRow("icon_thermometer.png", "Temperatura", plant.Temperature)
            }
        };
        _descriptionSlot.Content = Ui.DescriptionCard(plant.Description, plant.FullDescription);
    }

    private void Build(Plant plant, bool saved)
    {
        var children = new List<View> { Ui.Photo(Ui.PlantImage(plant.PhotoPath), 280) };

        if (plant.IsDemo)
            children.Add(Ui.Chip("Resultado de ejemplo (modo demostración)", Ui.AccentSoft, Color.FromArgb("#8A5A00")));

        var names = new VerticalStackLayout
        {
            Spacing = 2,
            Children =
            {
                _nameLabel,
                Ui.Muted($"Nombre científico: {plant.ScientificName}", 14)
            }
        };
        children.Add(names);

        FillDetails(plant);
        children.Add(_familySlot);

        if (plant.Confidence > 0 && plant.Confidence < 1)
            children.Add(ConfidenceCard(plant));

        children.Add(Ui.Section("Cuidados básicos"));
        children.Add(_careSlot);

        children.Add(Ui.Section("Sobre esta planta"));
        children.Add(_descriptionSlot);

        if (plant.Alternatives.Count > 0)
        {
            children.Add(Ui.Section("También podría ser"));
            var chips = new FlexLayout { Wrap = Microsoft.Maui.Layouts.FlexWrap.Wrap };
            foreach (var alt in plant.Alternatives)
                chips.Children.Add(Ui.Chip(alt, Ui.Surface, Ui.Ink).Also(c => c.Margin = new Thickness(0, 0, 8, 8)));
            children.Add(chips);
        }

        children.Add(saved ? SavedActions(plant) : NewActions(plant));

        Content = new ScrollView { Content = Ui.Stack(children.ToArray()) };
    }

    /// <summary>
    /// Pl@ntNet da porcentajes bajos aunque acierte, porque reparte la probabilidad entre especies parecidas.
    /// Por eso se usan umbrales realistas (50 % ya es alta) y se muestra también la seguridad del género.
    /// </summary>
    private static View ConfidenceCard(Plant plant)
    {
        var confidence = plant.Confidence;
        var (label, color) = confidence switch
        {
            >= 0.5 => ("Coincidencia alta", Ui.Primary),
            >= 0.2 => ("Coincidencia media", Color.FromArgb("#D79A1E")),
            _ => ("Coincidencia baja", Ui.Danger)
        };
        var row = new Grid { ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) } };
        row.Add(Ui.Muted(label, 14), 0, 0);
        row.Add(new Label { Text = $"{confidence:P0}", FontFamily = Ui.Bold, TextColor = color, FontSize = 15 }, 1, 0);

        var stack = new VerticalStackLayout
        {
            Spacing = 10,
            Children = { row, new ProgressBar { Progress = confidence, ProgressColor = color, HeightRequest = 8 } }
        };

        if (!string.IsNullOrWhiteSpace(plant.Genus) && plant.GenusConfidence >= 0.5 &&
            plant.GenusConfidence - confidence >= 0.1)
        {
            stack.Children.Add(Ui.Body(
                $"✅ Es casi seguro que es este tipo de planta ({plant.GenusConfidence:P0}). " +
                "Solo hay duda en la variedad exacta, porque existen varias muy parecidas.", 14));
        }
        else if (confidence < 0.2)
        {
            stack.Children.Add(Ui.Muted(
                "Prueba con otra foto: acércate a una sola hoja o flor, con buena luz y fondo sencillo.", 13));
        }

        return Ui.Card(stack, 14);
    }

    private View NewActions(Plant plant)
    {
        Button? save = null;
        save = Ui.PrimaryButton("Guardar en Mis plantas", async () =>
        {
            await _details; // Se guarda con la descripción completa aunque se toque antes de que termine de cargar.
            await _storage.SavePlantAsync(plant);
            save!.Text = "Guardada en Mis plantas";
            save.BackgroundColor = Ui.PrimaryDark;
        }, "icon_bookmark.png");
        var another = Ui.SecondaryButton("Identificar otra planta", () => Shell.Current.GoToAsync(".."), "tab_camera.png");
        return new VerticalStackLayout { Spacing = 10, Margin = new Thickness(0, 8, 0, 0), Children = { save, another } };
    }

    private View SavedActions(Plant plant)
    {
        var delete = Ui.DangerButton("Eliminar de Mis plantas", async () =>
        {
            var confirm = await DisplayAlertAsync("Eliminar planta",
                $"¿Quieres eliminar {plant.CommonName} de tu colección?", "Eliminar", "Cancelar");
            if (!confirm) return;
            await _storage.DeletePlantAsync(plant.Id);
            await Shell.Current.GoToAsync("..");
        }, "icon_trash.png");
        var saved = Ui.Muted($"Guardada el {plant.IdentifiedAt:dd 'de' MMMM 'de' yyyy}");
        saved.HorizontalOptions = LayoutOptions.Center;
        return new VerticalStackLayout { Spacing = 10, Margin = new Thickness(0, 8, 0, 0), Children = { saved, delete } };
    }
}
