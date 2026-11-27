using PlantCare.Models;
using PlantCare.Services;

namespace PlantCare.Pages;

public class IdentifyPage : ContentPage
{
    private readonly PlantNetService _plantNet;
    private readonly PerenualService _perenual;
    private string? _photoPath;
    private readonly Image _preview;
    private readonly Label _previewHint;
    private readonly ActivityIndicator _loading;
    private readonly Label _loadingText;
    private readonly Button _identify;

    public IdentifyPage(PlantNetService plantNet, PerenualService perenual)
    {
        _plantNet = plantNet;
        _perenual = perenual;
        Title = "Identificar";
        BackgroundColor = PageHelpers.Cream;

        _preview = new Image { HeightRequest = 260, Aspect = Aspect.AspectFit, IsVisible = false };
        _previewHint = new Label
        {
            Text = "🪴\nAquí aparecerá tu foto", FontSize = 18, TextColor = Colors.DimGray,
            HorizontalTextAlignment = TextAlignment.Center, Padding = 40, BackgroundColor = Colors.White
        };

        var title = PageHelpers.Heading("Identificar planta");
        var info = PageHelpers.Body("Toma una foto clara de las hojas o flores para intentar identificar la especie.");
        var camera = PageHelpers.GreenButton("📷 Tomar foto", async () => await ChoosePhoto(true));
        var gallery = new Button { Text = "🖼 Elegir imagen de galería",
            CornerRadius = 24, BackgroundColor = Colors.White, TextColor = Colors.Black };
        gallery.Clicked += async (_, _) => await ChoosePhoto(false);

        _identify = PageHelpers.GreenButton("Buscar identificación", async () => await Identify());
        _loading = new ActivityIndicator { Color = PageHelpers.Green, IsRunning = false, IsVisible = false };
        _loadingText = new Label { Text = "Identificando planta...", IsVisible = false,
            HorizontalOptions = LayoutOptions.Center, TextColor = Colors.Black };

        Content = new ScrollView { Content = PageHelpers.Layout(title, info, _previewHint, _preview,
            camera, gallery, _identify, _loading, _loadingText) };
    }

    /// <summary>
    /// Pide el permiso de cámara en tiempo de ejecución explicando antes para qué se usa.
    /// Si el usuario lo niega, la app sigue funcionando y ofrece abrir los ajustes.
    /// </summary>
    private async Task<bool> EnsureCameraPermission()
    {
        var status = await Permissions.CheckStatusAsync<Permissions.Camera>();
        if (status == PermissionStatus.Granted) return true;

        var accept = await DisplayAlertAsync("Permiso de cámara",
            "PlantCare usa la cámara solo para tomar una foto de tu planta y poder identificarla. " +
            "La foto se guarda únicamente en tu teléfono.",
            "Continuar", "Ahora no");
        if (!accept) return false;

        status = await Permissions.RequestAsync<Permissions.Camera>();
        if (status == PermissionStatus.Granted) return true;

        var openSettings = await DisplayAlertAsync("Permiso denegado",
            "Sin acceso a la cámara no se pueden tomar fotos, pero puedes elegir una imagen de la galería. " +
            "Si cambias de opinión, puedes activar el permiso en los ajustes de la aplicación.",
            "Abrir ajustes", "Aceptar");
        if (openSettings) AppInfo.Current.ShowSettingsUI();
        return false;
    }

    private async Task ChoosePhoto(bool camera)
    {
        try
        {
            FileResult? file;
            if (camera)
            {
                if (!MediaPicker.Default.IsCaptureSupported)
                {
                    await DisplayAlertAsync("No disponible",
                        "Este dispositivo no tiene una cámara disponible. Usa la galería.", "Aceptar");
                    return;
                }
                if (!await EnsureCameraPermission()) return;
                file = await MediaPicker.Default.CapturePhotoAsync();
            }
            else
            {
                var files = await MediaPicker.Default.PickPhotosAsync(new MediaPickerOptions { SelectionLimit = 1 });
                file = files?.FirstOrDefault();
            }

            if (file is null) return;
            var extension = Path.GetExtension(file.FileName);
            if (string.IsNullOrWhiteSpace(extension)) extension = ".jpg";
            var destination = Path.Combine(FileSystem.AppDataDirectory, $"plant-{Guid.NewGuid()}{extension}");
            await using (var source = await file.OpenReadAsync())
            await using (var target = File.Create(destination))
            {
                await source.CopyToAsync(target);
            }
            _photoPath = destination;
            _preview.Source = ImageSource.FromFile(destination);
            _preview.IsVisible = true;
            _previewHint.IsVisible = false;
        }
        catch (FeatureNotSupportedException)
        {
            var message = camera
                ? "No se encontró una aplicación de cámara disponible. Comprueba que el dispositivo o emulador tenga una cámara configurada."
                : "No se encontró una aplicación disponible para elegir una imagen.";
            await DisplayAlertAsync("No disponible", message, "Aceptar");
        }
        catch (PermissionException)
        {
            await DisplayAlertAsync("Permiso requerido",
                "Permite el acceso a la cámara o a las fotos en los ajustes del teléfono.", "Aceptar");
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Error", ex.Message, "Aceptar");
        }
    }

    private void SetBusy(bool busy)
    {
        _loading.IsVisible = _loading.IsRunning = _loadingText.IsVisible = busy;
        _identify.IsEnabled = !busy;
    }

    private async Task Identify()
    {
        if (string.IsNullOrWhiteSpace(_photoPath))
        {
            await DisplayAlertAsync("Falta una foto", "Toma una foto o elige una imagen primero.", "Aceptar");
            return;
        }

        Plant plant;
        try
        {
            SetBusy(true);
            if (!await _plantNet.HasApiKeyAsync())
            {
                var demo = await DisplayAlertAsync("Falta la clave de Pl@ntNet",
                    "Para identificar plantas reales agrega tu clave en Ajustes. ¿Quieres ver un resultado de prueba?",
                    "Ver prueba", "Ir a Ajustes");
                if (!demo)
                {
                    await Shell.Current.GoToAsync("//ajustes");
                    return;
                }
                plant = PlantNetService.DemoPlant(_photoPath);
            }
            else
            {
                if (Connectivity.Current.NetworkAccess != NetworkAccess.Internet)
                {
                    await DisplayAlertAsync("Sin internet", new NoInternetException().Message, "Aceptar");
                    return;
                }
                try
                {
                    plant = await _plantNet.IdentifyAsync(_photoPath);
                }
                catch (Exception ex)
                {
                    await DisplayAlertAsync("No se pudo identificar", ex.Message, "Aceptar");
                    return;
                }

                try
                {
                    await _perenual.EnrichAsync(plant);
                }
                catch (Exception ex)
                {
                    await DisplayAlertAsync("Cuidados no disponibles",
                        $"La planta sí se identificó, pero no se pudieron consultar sus cuidados: {ex.Message}", "Aceptar");
                }
            }

            await Shell.Current.GoToAsync(nameof(ResultPage), new Dictionary<string, object>
            {
                ["plant"] = plant
            });
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Error", ex.Message, "Aceptar");
        }
        finally { SetBusy(false); }
    }
}
