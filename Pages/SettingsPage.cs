namespace PlantCare.Pages;

public class SettingsPage : ContentPage
{
    private readonly Entry _plantNetKey = new() { Placeholder = "Clave de Pl@ntNet", IsPassword = true };
    private readonly Entry _perenualKey = new() { Placeholder = "Clave de Perenual (opcional)", IsPassword = true };
    private readonly Label _keyStatus = PageHelpers.Body(string.Empty);

    public SettingsPage()
    {
        Title = "Ajustes";
        var reminders = new Switch { IsToggled = Preferences.Get("reminders", false) };
        reminders.Toggled += (_, e) => Preferences.Set("reminders", e.Value);

        var time = new TimePicker
        {
            Time = TimeSpan.TryParse(Preferences.Get("reminderTime", "09:00"), out var saved)
                ? saved : new TimeSpan(9, 0, 0)
        };
        time.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(TimePicker.Time))
                Preferences.Set("reminderTime", time.Time.ToString());
        };

        var favorite = new Picker { Title = "Lugar habitual de tus plantas" };
        favorite.Items.Add("Interior");
        favorite.Items.Add("Exterior");
        favorite.Items.Add("Ambos");
        var selected = Preferences.Get("plantLocation", "Interior");
        favorite.SelectedIndex = Math.Max(0, favorite.Items.IndexOf(selected));
        favorite.SelectedIndexChanged += (_, _) =>
        {
            if (favorite.SelectedItem is string value)
                Preferences.Set("plantLocation", value);
        };

        var saveKeys = PageHelpers.GreenButton("Guardar claves API", async () => await SaveApiKeys());
        Content = new ScrollView
        {
            Content = PageHelpers.Layout(
                PageHelpers.Heading("Ajustes"),
                PageHelpers.Body("Claves necesarias para identificar plantas y consultar cuidados. Se almacenan de forma segura en este dispositivo."),
                _plantNetKey,
                _perenualKey,
                saveKeys,
                _keyStatus,
                PageHelpers.Body("Recordatorios de cuidado"),
                new HorizontalStackLayout { Spacing = 12,
                    Children = { new Label { Text = "Activar recordatorios", VerticalOptions = LayoutOptions.Center },
                                 reminders } },
                PageHelpers.Body("Hora preferida"),
                time,
                PageHelpers.Body("Preferencia de ubicación"),
                favorite,
                PageHelpers.Body("Tus preferencias se guardan automáticamente en este dispositivo.")
            )
        };
        Appearing += async (_, _) => await RefreshApiKeyStatus();
    }

    private async Task SaveApiKeys()
    {
        try
        {
            var hasChanges = false;
            if (!string.IsNullOrWhiteSpace(_plantNetKey.Text))
            {
                await SecureStorage.Default.SetAsync("plantnetApiKey", _plantNetKey.Text.Trim());
                _plantNetKey.Text = string.Empty;
                hasChanges = true;
            }
            if (!string.IsNullOrWhiteSpace(_perenualKey.Text))
            {
                await SecureStorage.Default.SetAsync("perenualApiKey", _perenualKey.Text.Trim());
                _perenualKey.Text = string.Empty;
                hasChanges = true;
            }

            if (!hasChanges)
            {
                await DisplayAlertAsync("Sin cambios", "Escribe al menos una clave API para guardarla.", "Aceptar");
                return;
            }

            await RefreshApiKeyStatus();
            await DisplayAlertAsync("Guardado", "Las claves se almacenaron de forma segura.", "Aceptar");
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("No se pudieron guardar", ex.Message, "Aceptar");
        }
    }

    private async Task RefreshApiKeyStatus()
    {
        try
        {
            var plantNetConfigured = !string.IsNullOrWhiteSpace(
                await SecureStorage.Default.GetAsync("plantnetApiKey"));
            var perenualConfigured = !string.IsNullOrWhiteSpace(
                await SecureStorage.Default.GetAsync("perenualApiKey"));
            _keyStatus.Text = $"Pl@ntNet: {(plantNetConfigured ? "configurada" : "pendiente")} · Perenual: {(perenualConfigured ? "configurada" : "opcional")}";
        }
        catch (Exception ex)
        {
            _keyStatus.Text = "No se pudo consultar el almacenamiento seguro.";
            await DisplayAlertAsync("Error de almacenamiento", ex.Message, "Aceptar");
        }
    }
}
