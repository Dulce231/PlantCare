namespace PlantCare.Pages;

/// <summary>
/// Toma o elige una foto. Pide el permiso de cámara en tiempo de ejecución explicando para qué se usa;
/// si el usuario lo niega, la app sigue funcionando y ofrece la galería o abrir los ajustes.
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
                file = await MediaPicker.Default.CapturePhotoAsync();
            }
            else
            {
                var files = await MediaPicker.Default.PickPhotosAsync(new MediaPickerOptions { SelectionLimit = 1 });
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

    private static async Task<bool> EnsureCameraPermission(Page page)
    {
        var status = await Permissions.CheckStatusAsync<Permissions.Camera>();
        if (status == PermissionStatus.Granted) return true;

        var accept = await page.DisplayAlertAsync("📷 Permiso de cámara",
            "PlantCare usa la cámara solo para fotografiar tu planta e identificarla. " +
            "La foto se guarda únicamente en tu teléfono.",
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
