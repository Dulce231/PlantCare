using System.Net;
using System.Text.RegularExpressions;
using PlantCare.Models;
using PlantCare.Services;

namespace PlantCare.Pages;

/// <summary>Detalle de una especie consultada en iNaturalist.</summary>
public class TaxonDetailPage : ContentPage, IQueryAttributable
{
    private readonly INaturalistService _api;
    private readonly PlantStorageService _storage;
    private Taxon? _summary;
    private CancellationTokenSource? _cts;

    public TaxonDetailPage(INaturalistService api, PlantStorageService storage)
    {
        _api = api;
        _storage = storage;
        Title = "Detalle";
        BackgroundColor = PageHelpers.Cream;
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue("taxon", out var value) && value is Taxon taxon)
        {
            _summary = taxon;
            Title = taxon.DisplayName;
            _ = LoadAsync();
        }
        else
        {
            ShowError("No se recibió la planta seleccionada.");
        }
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _cts?.Cancel();
    }

    private async Task LoadAsync()
    {
        if (_summary is null) return;
        _cts?.Cancel();
        _cts = new CancellationTokenSource();

        Content = new VerticalStackLayout
        {
            Spacing = 12, VerticalOptions = LayoutOptions.Center, HorizontalOptions = LayoutOptions.Center,
            Children =
            {
                new ActivityIndicator { IsRunning = true, Color = PageHelpers.Green, WidthRequest = 50, HeightRequest = 50 },
                PageHelpers.Body("Cargando detalle...")
            }
        };

        try
        {
            var detail = await _api.GetTaxonAsync(_summary.Id, _cts.Token);
            ShowDetail(detail);
        }
        catch (OperationCanceledException) when (_cts.IsCancellationRequested) { }
        catch (Exception ex)
        {
            ShowError(ErrorMessages.Friendly(ex));
        }
    }

    private void ShowDetail(Taxon t)
    {
        var photo = new Image { Source = t.PhotoUrl, HeightRequest = 260, Aspect = Aspect.AspectFill };
        var name = PageHelpers.Heading(t.DisplayName, 25);
        var scientific = new Label { Text = t.Name, FontAttributes = FontAttributes.Italic, FontSize = 17,
            HorizontalOptions = LayoutOptions.Center, TextColor = PageHelpers.DarkGreen };

        var conservation = t.ConservationStatuses?.FirstOrDefault();
        var conservationText = conservation is null
            ? "Sin evaluación registrada"
            : $"{conservation.StatusName ?? conservation.Status} ({conservation.Authority})";

        var facts = new Grid
        {
            ColumnDefinitions = { new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star) },
            ColumnSpacing = 12, RowSpacing = 8, Padding = 14, BackgroundColor = Colors.White
        };
        AddFact(facts, "🌿 Familia", t.AncestorName("family") ?? "—");
        AddFact(facts, "🧬 Género", t.AncestorName("genus") ?? "—");
        AddFact(facts, "📚 Orden", t.AncestorName("order") ?? "—");
        AddFact(facts, "🔖 Rango", Translate(t.Rank));
        AddFact(facts, "👀 Observaciones", t.ObservationsCount.ToString("N0"));
        AddFact(facts, "🛡️ Conservación", conservationText);
        AddFact(facts, "🇬🇧 Nombre en inglés", t.EnglishCommonName ?? "—");
        AddFact(facts, "⏳ Extinta", t.Extinct ? "Sí" : "No");

        var summary = PageHelpers.Body(string.IsNullOrWhiteSpace(t.WikipediaSummary)
            ? "No hay resumen disponible para esta especie."
            : StripHtml(t.WikipediaSummary!));

        var children = new List<View>
        {
            photo, name, scientific, facts,
            PageHelpers.Heading("Descripción", 20), summary
        };

        if (!string.IsNullOrWhiteSpace(t.DefaultPhoto?.Attribution))
            children.Insert(1, new Label { Text = $"Foto: {t.DefaultPhoto!.Attribution}", FontSize = 11,
                TextColor = Colors.DimGray, HorizontalOptions = LayoutOptions.Center });

        if (!string.IsNullOrWhiteSpace(t.WikipediaUrl))
        {
            var wiki = new Button { Text = "Ver en Wikipedia", CornerRadius = 24,
                BackgroundColor = Colors.White, TextColor = Colors.Black };
            wiki.Clicked += async (_, _) =>
            {
                try { await Browser.Default.OpenAsync(t.WikipediaUrl!, BrowserLaunchMode.SystemPreferred); }
                catch (Exception ex) { await DisplayAlertAsync("No se pudo abrir", ex.Message, "Aceptar"); }
            };
            children.Add(wiki);
        }

        children.Add(PageHelpers.GreenButton("♡ Guardar en Mis plantas", async () =>
        {
            try
            {
                await _storage.SavePlantAsync(new Plant
                {
                    Id = $"inat-{t.Id}",
                    CommonName = t.DisplayName,
                    ScientificName = t.Name,
                    Confidence = 1,
                    PhotoPath = t.PhotoUrl,
                    Description = string.IsNullOrWhiteSpace(t.WikipediaSummary)
                        ? new Plant().Description : StripHtml(t.WikipediaSummary!),
                    IdentifiedAt = DateTime.Now
                });
                await DisplayAlertAsync("Guardada", "La planta se agregó a Mis plantas.", "Aceptar");
            }
            catch (Exception ex)
            {
                await DisplayAlertAsync("No se pudo guardar", ex.Message, "Aceptar");
            }
        }));

        Content = new ScrollView { Content = PageHelpers.Layout(children.ToArray()) };
    }

    private void ShowError(string message)
    {
        Content = new VerticalStackLayout
        {
            Spacing = 16, Padding = 24, VerticalOptions = LayoutOptions.Center,
            Children =
            {
                new Label { Text = "📡", FontSize = 48, HorizontalOptions = LayoutOptions.Center },
                new Label { Text = message, FontSize = 16, TextColor = Colors.Black,
                    HorizontalTextAlignment = TextAlignment.Center },
                PageHelpers.GreenButton("🔄 Reintentar", async () => await LoadAsync())
            }
        };
    }

    private static void AddFact(Grid grid, string label, string value)
    {
        var row = grid.RowDefinitions.Count;
        grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        grid.Add(new Label { Text = label, FontAttributes = FontAttributes.Bold, TextColor = Colors.Black }, 0, row);
        grid.Add(new Label { Text = value, TextColor = Colors.Black }, 1, row);
    }

    private static string StripHtml(string html) =>
        WebUtility.HtmlDecode(Regex.Replace(html, "<.*?>", string.Empty)).Trim();

    private static string Translate(string rank) => rank switch
    {
        "species" => "Especie",
        "subspecies" => "Subespecie",
        "variety" => "Variedad",
        "genus" => "Género",
        _ => rank
    };
}
