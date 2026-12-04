namespace PlantCare.Pages;

/// <summary>
/// Toma o elige una foto. Solicita los permisos de cámara y galería cuando se usan esas funciones.
/// </summary>
public static class PhotoPicker
{
    public static async Task<string?> PickAsync(Page page, bool camera)
    {
        try
        {
            FileResult? file;
            if (camera)
            {
                if (!MediaPicker.Default.IsCaptureSupported)
                {
                    await page.DisplayAlertAsync("Cámara no disponible",
                        "Este dispositivo no tiene cámara. Puedes elegir una foto de la galería.", "Aceptar");
                    return null;
                }
                if (!await EnsureCameraPermission(page)) return null;
                file = await MediaPicker.Default.CapturePhotoAsync(Options(1));
            }
            else
            {
                if (!await EnsureGalleryPermission(page)) return null;
                var files = await MediaPicker.Default.PickPhotosAsync(Options(1));
                file = files?.FirstOrDefault();
            }

            if (file is null) return null;

            var extension = Path.GetExtension(file.FileName);
            if (string.IsNullOrWhiteSpace(extension)) extension = ".jpg";
            var destination = Path.Combine(FileSystem.AppDataDirectory, $"plant-{Guid.NewGuid():N}{extension}");
            await using (var source = await file.OpenReadAsync())
            await using (var target = File.Create(destination))
            {
                await source.CopyToAsync(target);
            }
            return destination;
        }
        catch (FeatureNotSupportedException)
        {
            await page.DisplayAlertAsync("No disponible",
                "No se encontró una aplicación de cámara o galería en este dispositivo.", "Aceptar");
        }
        catch (PermissionException)
        {
            await page.DisplayAlertAsync("Permiso requerido",
                "Activa el acceso a la cámara o a las fotos en los ajustes del teléfono.", "Aceptar");
        }
        catch (Exception ex)
        {
            await page.DisplayAlertAsync("No se pudo obtener la foto", ex.Message, "Aceptar");
        }
        return null;
    }

    /// <summary>
    /// Reduce la foto a 1280 px, la endereza según la orientación de la cámara y la comprime.
    /// Así se envía rápido (unos cientos de KB en vez de varios MB) y Pl@ntNet la lee correctamente.
    /// </summary>
    private static MediaPickerOptions Options(int limit) => new()
    {
        SelectionLimit = limit,
        MaximumWidth = 1280,
        MaximumHeight = 1280,
        CompressionQuality = 80,
        RotateImage = true,
        Title = "Foto de tu planta"
    };

    private static async Task<bool> EnsureGalleryPermission(Page page)
    {
        var accept = await page.DisplayAlertAsync("Acceso a la galería",
            "PlantCare necesita permiso para leer la foto que elijas de tu galería.",
            "Continuar", "Ahora no");
        if (!accept) return false;

        var status = await Permissions.CheckStatusAsync<Permissions.Photos>();
        if (status == PermissionStatus.Granted) return true;

        status = await Permissions.RequestAsync<Permissions.Photos>();
        if (status == PermissionStatus.Granted) return true;

        var openSettings = await page.DisplayAlertAsync("Permiso denegado",
            "Sin acceso a las fotos no podemos usar una imagen de tu galería. Puedes cambiar el permiso en los ajustes de la app.",
            "Abrir ajustes", "Entendido");
        if (openSettings) AppInfo.Current.ShowSettingsUI();
        return false;
    }

    private static async Task<bool> EnsureCameraPermission(Page page)
    {
        var status = await Permissions.CheckStatusAsync<Permissions.Camera>();
        if (status == PermissionStatus.Granted) return true;

        var accept = await page.DisplayAlertAsync("Permiso de cámara",
            "PlantCare usa la cámara para fotografiar tu planta e identificarla. " +
            "La foto se guarda en tu teléfono y, si usas Pl@ntNet, se envía a ese servicio para identificarla.",
            "Continuar", "Ahora no");
        if (!accept) return false;

        status = await Permissions.RequestAsync<Permissions.Camera>();
        if (status == PermissionStatus.Granted) return true;

        var openSettings = await page.DisplayAlertAsync("Permiso denegado",
            "Sin la cámara no podemos tomar fotos, pero puedes elegir una de tu galería. " +
            "Si cambias de opinión, activa el permiso en los ajustes de la app.",
            "Abrir ajustes", "Entendido");
        if (openSettings) AppInfo.Current.ShowSettingsUI();
        return false;
    }
}
