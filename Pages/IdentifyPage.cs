using PlantCare.Models;
using PlantCare.Services;

namespace PlantCare.Pages;

public class IdentifyPage : ContentPage
{
    private readonly PlantNetService _plantNet;
    private readonly PerenualService _perenual;
    private string? _photoPath;
    private readonly Image _preview;

    public IdentifyPage(PlantNetService plantNet, PerenualService perenual)
    {
        _plantNet = plantNet;
        _perenual = perenual;
        Title = "Identificar";
        _preview = new Image { HeightRequest = 260, Aspect = Aspect.AspectFit,
             };

        var title = PageHelpers.Heading("Identificar planta");
        var info = PageHelpers.Body("Toma una foto clara de las hojas o flores para intentar identificar la especie.");
        var camera = PageHelpers.GreenButton("📷 Tomar foto", async () => await ChoosePhoto(true));
        var gallery = new Button { Text = "🖼 Elegir imagen de galería",
            CornerRadius = 24, BackgroundColor = Colors.White, TextColor = PageHelpers.DarkGreen };
        gallery.Clicked += async (_, _) => await ChoosePhoto(false);

        var identify = PageHelpers.GreenButton("Buscar identificación", async () => await Identify());
        Content = new ScrollView { Content = PageHelpers.Layout(title, info, _preview, camera, gallery, identify) };
    }

    private async Task ChoosePhoto(bool camera)
    {
        try
        {
            var file = camera
                ? await MediaPicker.Default.CapturePhotoAsync()
                : await MediaPicker.Default.PickPhotoAsync();

            if (file is null) return;
            var destination = Path.Combine(FileSystem.AppDataDirectory,
                $"plant-{Guid.NewGuid()}{Path.GetExtension(file.FileName)}");
            await using var source = await file.OpenReadAsync();
            await using var target = File.Create(destination);
            await source.CopyToAsync(target);
            _photoPath = destination;
            _preview.Source = ImageSource.FromFile(destination);
        }
        catch (FeatureNotSupportedException)
        {
            await DisplayAlert("No disponible", "La cámara o galería no está disponible en este dispositivo.", "OK");
        }
        catch (PermissionException)
        {
            await DisplayAlert("Permiso requerido", "Permite el acceso a la cámara o a las fotos en los ajustes del teléfono.", "OK");
        }
        catch (Exception ex)
        {
            await DisplayAlert("Error", ex.Message, "OK");
        }
    }

    private async Task Identify()
    {
        if (string.IsNullOrWhiteSpace(_photoPath))
        {
            await DisplayAlert("Falta una foto", "Toma una foto o elige una imagen primero.", "OK");
            return;
        }

        try
        {
            IsBusy = true;
            Plant plant;
            try
            {
                plant = await _plantNet.IdentifyAsync(_photoPath);
            }
            catch (Exception ex)
            {
                await DisplayAlert("No se pudo identificar", ex.Message, "OK");
                return;
            }

            try
            {
                await _perenual.EnrichAsync(plant);
            }
            catch (Exception ex)
            {
                await DisplayAlert("Cuidados no disponibles",
                    $"La planta sí se identificó, pero no se pudieron consultar sus cuidados: {ex.Message}", "OK");
            }

            await Shell.Current.GoToAsync(nameof(ResultPage), new Dictionary<string, object>
            {
                ["plant"] = plant
            });
        }
        finally { IsBusy = false; }
    }
}