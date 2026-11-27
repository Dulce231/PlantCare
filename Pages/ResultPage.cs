using PlantCare.Models;
using PlantCare.Services;

namespace PlantCare.Pages;

/// <summary>Resultado de una identificación o ficha de una planta guardada.</summary>
public class ResultPage : ContentPage, IQueryAttributable
{
    private readonly PlantStorageService _storage;

    public ResultPage(PlantStorageService storage)
    {
        _storage = storage;
        Title = "Tu planta";
        BackgroundColor = Ui.Background;
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (!query.TryGetValue("plant", out var value) || value is not Plant plant)
        {
            Content = Ui.EmptyState("🤔", "Sin información", "No se recibió la planta.");
            return;
        }
        var saved = query.TryGetValue("saved", out var s) && s is true;
        Build(plant, saved);
    }

    private void Build(Plant plant, bool saved)
    {
        var children = new List<View> { Ui.Photo(Ui.PlantImage(plant.PhotoPath), 280) };

        if (plant.IsDemo)
            children.Add(Ui.Chip("✨ Resultado de ejemplo (modo demostración)", Ui.AccentSoft, Color.FromArgb("#8A5A00")));

        var names = new VerticalStackLayout
        {
            Spacing = 2,
            Children =
            {
                Ui.Title(plant.CommonName, 28),
                new Label { Text = plant.ScientificName, FontSize = 17, FontAttributes = FontAttributes.Italic,
                    TextColor = Ui.InkMuted }
            }
        };
        children.Add(names);

        if (!string.IsNullOrWhiteSpace(plant.Family))
            children.Add(Ui.Chip($"🌿 Familia {plant.Family}"));

        if (plant.Confidence > 0 && plant.Confidence < 1)
            children.Add(ConfidenceCard(plant.Confidence));

        children.Add(Ui.Section("Cuidados básicos"));
        children.Add(Ui.InfoRow("💧", "Riego", plant.Watering));
        children.Add(Ui.InfoRow("☀️", "Luz", plant.Sunlight));
        children.Add(Ui.InfoRow("🌡️", "Temperatura", plant.Temperature));

        children.Add(Ui.Section("Sobre esta planta"));
        children.Add(Ui.DescriptionCard(plant.Description, plant.FullDescription));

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

    private static View ConfidenceCard(double confidence)
    {
        var (label, color) = confidence switch
        {
            >= 0.6 => ("Coincidencia alta", Ui.Primary),
            >= 0.3 => ("Coincidencia media", Color.FromArgb("#D79A1E")),
            _ => ("Coincidencia baja: prueba con otra foto", Ui.Danger)
        };
        var row = new Grid { ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) } };
        row.Add(Ui.Muted(label, 14), 0, 0);
        row.Add(new Label { Text = $"{confidence:P0}", FontFamily = Ui.Bold, TextColor = color, FontSize = 15 }, 1, 0);

        return Ui.Card(new VerticalStackLayout
        {
            Spacing = 10,
            Children = { row, new ProgressBar { Progress = confidence, ProgressColor = color, HeightRequest = 8 } }
        }, 14);
    }

    private View NewActions(Plant plant)
    {
        Button? save = null;
        save = Ui.PrimaryButton("♡  Guardar en Mis plantas", async () =>
        {
            await _storage.SavePlantAsync(plant);
            save!.Text = "✓  Guardada en Mis plantas";
            save.BackgroundColor = Ui.PrimaryDark;
        });
        var another = Ui.SecondaryButton("📷  Identificar otra planta", () => Shell.Current.GoToAsync(".."));
        return new VerticalStackLayout { Spacing = 10, Margin = new Thickness(0, 8, 0, 0), Children = { save, another } };
    }

    private View SavedActions(Plant plant)
    {
        var delete = Ui.DangerButton("🗑  Eliminar de Mis plantas", async () =>
        {
            var confirm = await DisplayAlertAsync("Eliminar planta",
                $"¿Quieres eliminar {plant.CommonName} de tu colección?", "Eliminar", "Cancelar");
            if (!confirm) return;
            await _storage.DeletePlantAsync(plant.Id);
            await Shell.Current.GoToAsync("..");
        });
        var saved = Ui.Muted($"Guardada el {plant.IdentifiedAt:dd 'de' MMMM 'de' yyyy}");
        saved.HorizontalOptions = LayoutOptions.Center;
        return new VerticalStackLayout { Spacing = 10, Margin = new Thickness(0, 8, 0, 0), Children = { saved, delete } };
    }
}
