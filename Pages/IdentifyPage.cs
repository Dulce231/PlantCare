using PlantCare.Services;

namespace PlantCare.Pages;

/// <summary>
/// Identificar en un solo paso: el usuario toma o elige una foto y la app la analiza automáticamente.
/// </summary>
public class IdentifyPage : ContentPage
{
    private readonly PlantNetService _plantNet;
    private readonly PerenualService _perenual;
    private readonly Grid _overlay;
    private bool _busy;

    public IdentifyPage(PlantNetService plantNet, PerenualService perenual)
    {
        _plantNet = plantNet;
        _perenual = perenual;
        Title = "Identificar";
        this.AsTabRoot();

        var header = new VerticalStackLayout
        {
            Spacing = 4,
            Children =
            {
                Ui.Title("Identificar planta"),
                Ui.Muted("Toma una foto de una hoja o flor y la analizamos al instante.", 15)
            }
        };

        var placeholder = new Border
        {
            HeightRequest = 230,
            BackgroundColor = Ui.PrimarySoft,
            Stroke = Ui.Primary,
            StrokeThickness = 2,
            StrokeDashArray = new DoubleCollection { 6, 4 },
            StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 24 },
            Content = new VerticalStackLayout
            {
                Spacing = 8, VerticalOptions = LayoutOptions.Center, HorizontalOptions = LayoutOptions.Center,
                Children =
                {
                    new Label { Text = "📷", FontSize = 52, HorizontalOptions = LayoutOptions.Center },
                    new Label { Text = "Toca para tomar una foto", FontFamily = Ui.Bold, FontSize = 16,
                        TextColor = Ui.PrimaryDark, HorizontalOptions = LayoutOptions.Center }
                }
            }
        }.OnTap(() => Pick(camera: true));

        var camera = Ui.PrimaryButton("📷  Tomar foto", () => Pick(camera: true));
        var gallery = Ui.SecondaryButton("🖼  Elegir de la galería", () => Pick(camera: false));

        var tips = Ui.Card(new VerticalStackLayout
        {
            Spacing = 8,
            Children =
            {
                Ui.Title("Para una mejor identificación", 16),
                Ui.Body("🍃  Enfoca una sola hoja, flor o fruto."),
                Ui.Body("☀️  Usa buena luz natural, sin flash."),
                Ui.Body("🎯  Acércate y evita fondos con otras plantas.")
            }
        });

        var page = new ScrollView { Content = Ui.Stack(header, placeholder, camera, gallery, tips) };

        _overlay = new Grid
        {
            IsVisible = false,
            BackgroundColor = Color.FromArgb("#CCF5F8F3"),
            Children =
            {
                Ui.Card(Ui.Loading("Analizando tu planta...\nEsto toma unos segundos."), 28)
                    .Also(c => { c.HorizontalOptions = LayoutOptions.Center; c.VerticalOptions = LayoutOptions.Center; })
            }
        };

        Content = new Grid { Children = { page, _overlay } };
    }

    private async Task Pick(bool camera)
    {
        if (_busy) return;
        var photoPath = await PhotoPicker.PickAsync(this, camera);
        if (photoPath is not null)
            await Identify(photoPath);
    }

    private async Task Identify(string photoPath)
    {
        _busy = true;
        _overlay.IsVisible = true;
        try
        {
            var plant = await _plantNet.IdentifyAsync(photoPath);
            try { await _perenual.EnrichAsync(plant); }
            catch { /* Los cuidados son opcionales: se muestran los generales. */ }

            await Shell.Current.GoToAsync(nameof(ResultPage), new Dictionary<string, object>
            {
                ["plant"] = plant, ["saved"] = false
            });
        }
        catch (Exception ex)
        {
            _overlay.IsVisible = false;
            var retry = await DisplayAlertAsync("No se pudo identificar", ErrorMessages.Friendly(ex),
                "Reintentar", "Cancelar");
            if (retry)
            {
                _busy = false;
                await Identify(photoPath);
                return;
            }
        }
        finally
        {
            _overlay.IsVisible = false;
            _busy = false;
        }
    }
}

internal static class ViewExtensions
{
    public static T Also<T>(this T value, Action<T> configure)
    {
        configure(value);
        return value;
    }
}
