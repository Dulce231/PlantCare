using PlantCare.Services;

namespace PlantCare.Pages;

/// <summary>
/// Identificar en un solo paso: el usuario toma o elige una foto y la app la analiza automáticamente.
/// </summary>
public class IdentifyPage : ContentPage
{
    private readonly PlantNetService _plantNet;
    private readonly Grid _overlay;
    private readonly Border _photoFrame;
    private bool _busy;
    private Label? _overlayText;
    private string _organ = "auto";
    private readonly List<(Border Chip, string Organ)> _organChips = new();

    private static readonly (string Label, string Organ)[] Organs =
    {
        ("✨ Automático", "auto"), ("🍃 Hoja", "leaf"), ("🌸 Flor", "flower"), ("🍎 Fruto", "fruit"), ("🪵 Tronco", "bark")
    };

    public IdentifyPage(PlantNetService plantNet)
    {
        _plantNet = plantNet;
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

        _photoFrame = new Border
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
        };
        _photoFrame.OnTap(() => Pick(camera: true));

        // Indicar qué parte de la planta se fotografía mejora la precisión de Pl@ntNet.
        var organRow = new HorizontalStackLayout { Spacing = 8 };
        foreach (var (label, organ) in Organs)
        {
            var chip = Ui.Chip(label, Ui.Surface, Ui.Ink);
            chip.OnTap(() => { SelectOrgan(organ); return Task.CompletedTask; });
            _organChips.Add((chip, organ));
            organRow.Children.Add(chip);
        }
        var organPicker = new VerticalStackLayout
        {
            Spacing = 8,
            Children =
            {
                Ui.Muted("¿Qué vas a fotografiar? (mejora la precisión)", 14),
                new ScrollView { Orientation = ScrollOrientation.Horizontal,
                    HorizontalScrollBarVisibility = ScrollBarVisibility.Never, Content = organRow }
            }
        };
        SelectOrgan("auto");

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
                Ui.Body("🎯  Acércate y evita fondos con otras plantas."),
                Ui.Body("📸  Usa fotos reales: dibujos o imágenes de tienda dan resultados bajos.")
            }
        });

        var page = new ScrollView { Content = Ui.Stack(header, organPicker, _photoFrame, camera, gallery, tips) };

        _overlay = new Grid
        {
            IsVisible = false,
            BackgroundColor = Color.FromArgb("#99F5F8F3"),
            Children =
            {
                Ui.Card(Ui.Loading("Analizando tu planta...\nEsto toma unos segundos."), 28)
                    .Also(c => { c.HorizontalOptions = LayoutOptions.Center; c.VerticalOptions = LayoutOptions.Center; })
            }
        };

        _overlayText = _overlay.Children.OfType<Border>().First().Content is Layout l
            ? l.Children.OfType<Label>().FirstOrDefault() : null;
        Content = new Grid { Children = { page, _overlay } };
    }

    private async Task Pick(bool camera)
    {
        if (_busy) return;
        _plantNet.WarmUp();
        var photoPath = await PhotoPicker.PickAsync(this, camera);
        if (photoPath is null) return;

        ShowPhoto(photoPath);
        await Identify(photoPath);
    }

    private void SetOverlayText(string text)
    {
        if (_overlayText is not null) _overlayText.Text = text;
    }

    private void SelectOrgan(string organ)
    {
        _organ = organ;
        foreach (var (chip, value) in _organChips)
        {
            var selected = value == organ;
            chip.BackgroundColor = selected ? Ui.Primary : Ui.Surface;
            if (chip.Content is Label label) label.TextColor = selected ? Colors.White : Ui.Ink;
        }
    }

    /// <summary>Muestra la foto tomada en el recuadro para que el usuario vea qué se va a analizar.</summary>
    private void ShowPhoto(string photoPath)
    {
        _photoFrame.HeightRequest = 300;
        _photoFrame.StrokeDashArray = null;
        _photoFrame.StrokeThickness = 0;
        _photoFrame.Content = new Grid
        {
            Children =
            {
                new Image { Source = ImageSource.FromFile(photoPath), Aspect = Aspect.AspectFill },
                Ui.Chip("📷 Toca para tomar otra", Color.FromArgb("#CC1C2B22"), Colors.White)
                    .Also(c => { c.VerticalOptions = LayoutOptions.End; c.Margin = 12; })
            }
        };
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        // Al volver a esta pantalla (desde el resultado o la cámara) nunca debe quedar el aviso de carga.
        if (!_busy) _overlay.IsVisible = false;
        _plantNet.WarmUp();
    }

    private async Task Identify(string photoPath)
    {
        Models.Plant plant;
        _busy = true;
        _overlay.IsVisible = true;
        SetOverlayText("Analizando tu planta..." + Environment.NewLine + "Esto toma unos segundos.");
        // Si el servidor de Pl@ntNet está ocupado, se avisa para que no parezca que la app se trabó.
        using var slow = new CancellationTokenSource();
        _ = Task.Delay(TimeSpan.FromSeconds(10), slow.Token).ContinueWith(t =>
        {
            if (!t.IsCanceled) MainThread.BeginInvokeOnMainThread(() =>
                SetOverlayText("El servidor de identificación está ocupado..." + Environment.NewLine +
                               "Seguimos intentando, espera un momento."));
        }, TaskScheduler.Default);
        try
        {
            // Solo se espera a Pl@ntNet: la descripción y los cuidados se cargan ya en la pantalla del resultado.
            plant = await _plantNet.IdentifyAsync(photoPath, _organ);
            slow.Cancel();
        }
        catch (Exception ex)
        {
            slow.Cancel();
            _busy = false;
            _overlay.IsVisible = false;
            var retry = await DisplayAlertAsync("No se pudo identificar", ErrorMessages.Friendly(ex),
                "Reintentar", "Cancelar");
            if (retry) await Identify(photoPath);
            return;
        }

        // Se oculta el aviso ANTES de navegar: en Android, GoToAsync puede no terminar
        // si se llama justo al volver de la cámara/galería, y el aviso se quedaba pegado.
        _busy = false;
        _overlay.IsVisible = false;
        await Ui.Run(() => Shell.Current.GoToAsync(nameof(ResultPage), new Dictionary<string, object>
        {
            ["plant"] = plant, ["saved"] = false
        }));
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
