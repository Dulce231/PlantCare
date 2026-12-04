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
    private bool _detailLoaded;

    public TaxonDetailPage(INaturalistService api, PlantStorageService storage)
    {
        _api = api;
        _storage = storage;
        Title = "Detalle";
        BackgroundColor = Ui.Background;
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue("taxon", out var value) && value is Taxon taxon)
        {
            _summary = taxon;
            _detailLoaded = false;
            Title = taxon.DisplayName;
            _ = LoadAsync();
        }
        else
        {
            Content = Ui.EmptyState("icon_info.png", "Sin información", "No se recibió la planta seleccionada.");
        }
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        if (_summary is not null && !_detailLoaded && _cts?.IsCancellationRequested == true)
            _ = LoadAsync();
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
        var token = _cts.Token;

        Content = Ui.Loading("Cargando detalle...");
        try
        {
            var detail = await _api.GetTaxonAsync(_summary.Id, token);
            await ShowDetail(detail, token);
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
        catch (Exception ex)
        {
            if (!token.IsCancellationRequested)
                Content = Ui.ErrorState(ErrorMessages.Friendly(ex), LoadAsync);
        }
    }

    private async Task ShowDetail(Taxon t, CancellationToken token)
    {
        var id = $"inat-{t.Id}";
        var alreadySaved = await _storage.IsSavedAsync(id);
        token.ThrowIfCancellationRequested();
        var description = PlantDescription.Simplify(t.DisplayName, t.Name, t.AncestorName("family") ?? "", t.WikipediaSummary);
        var fullDescription = PlantDescription.Clean(t.WikipediaSummary);

        var children = new List<View> { Ui.Photo(Ui.PlantImage(t.PhotoUrl), 280) };
        if (!string.IsNullOrWhiteSpace(t.DefaultPhoto?.Attribution))
            children.Add(Ui.Muted($"Foto: {t.DefaultPhoto!.Attribution}", 11));

        children.Add(new VerticalStackLayout
        {
            Spacing = 2,
            Children =
            {
                Ui.Title(t.DisplayName, 28),
                new Label { Text = t.Name, FontSize = 17, FontAttributes = FontAttributes.Italic, TextColor = Ui.InkMuted }
            }
        });

        var conservation = t.ConservationStatuses?.FirstOrDefault();
        var facts = new (string Icon, string Label, string Value)[]
        {
            ("tab_leaf.png", "Familia", PlantDescription.FriendlyFamily(t.AncestorName("family")) is { } friendly
                ? $"{friendly} ({t.AncestorName("family")})" : t.AncestorName("family") ?? "—"),
            ("icon_eye.png", "Avistamientos", $"Vista {t.ObservationsCount:N0} veces por personas en la naturaleza"),
            ("icon_shield.png", "¿Está en peligro?", ConservationText(conservation?.Status ?? conservation?.StatusName)),
            ("icon_ruler.png", "Tipo", t.Rank == "species" ? "Especie" : t.Rank),
            ("icon_globe.png", "En inglés", t.EnglishCommonName ?? "—")
        };
        var grid = new Grid
        {
            ColumnSpacing = 12, RowSpacing = 12,
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Star) }
        };
        for (var i = 0; i < facts.Length; i++)
        {
            if (i % 2 == 0) grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            grid.Add(FactTile(facts[i].Icon, facts[i].Label, facts[i].Value), i % 2, i / 2);
        }
        children.Add(grid);

        children.Add(Ui.Section("Descripción"));
        children.Add(Ui.DescriptionCard(description, fullDescription));

        Button? save = null;
        save = Ui.PrimaryButton(alreadySaved ? "Guardada en Mis plantas" : "Guardar en Mis plantas", async () =>
        {
            await _storage.SavePlantAsync(new Plant
            {
                Id = id,
                CommonName = t.DisplayName,
                ScientificName = t.Name,
                Family = t.AncestorName("family") ?? "",
                Confidence = 1,
                PhotoPath = t.PhotoUrl,
                Description = description,
                FullDescription = fullDescription,
                IdentifiedAt = DateTime.Now
            });
            save!.Text = "Guardada en Mis plantas";
            save.BackgroundColor = Ui.PrimaryDark;
        }, "icon_bookmark.png");
        if (alreadySaved) save.BackgroundColor = Ui.PrimaryDark;
        children.Add(save);

        if (!string.IsNullOrWhiteSpace(t.WikipediaUrl))
            children.Add(Ui.SecondaryButton("Leer más en Wikipedia",
                () => Browser.Default.OpenAsync(t.WikipediaUrl!, BrowserLaunchMode.SystemPreferred), "icon_book.png"));

        Content = new ScrollView { Content = Ui.Stack(children.ToArray()) };
        _detailLoaded = true;
    }

    /// <summary>Traduce los códigos de la UICN (LC, VU, EN...) a frases sencillas.</summary>
    private static string ConservationText(string? status) => status?.Trim().ToUpperInvariant() switch
    {
        null or "" => "Sin datos",
        "LC" or "LEAST CONCERN" => "No, es común",
        "NT" or "NEAR THREATENED" => "Casi amenazada",
        "VU" or "VULNERABLE" => "Vulnerable",
        "EN" or "ENDANGERED" => "Sí, en peligro",
        "CR" or "CRITICALLY ENDANGERED" => "Sí, en peligro crítico",
        "EW" => "Extinta en la naturaleza",
        "EX" or "EXTINCT" => "Extinta",
        "DD" => "Sin datos suficientes",
        var other => other
    };

    private static Border FactTile(string iconSource, string label, string value) => Ui.Card(new VerticalStackLayout
    {
        Spacing = 8,
        Children =
        {
            Ui.Icon(iconSource, 22),
            Ui.Muted(label, 12),
            new Label { Text = value, FontFamily = Ui.Bold, FontSize = 14, TextColor = Ui.Ink,
                LineBreakMode = LineBreakMode.WordWrap }
        }
    }, 14, radius: 18);

    private static string StripHtml(string html) =>
        WebUtility.HtmlDecode(Regex.Replace(html, "<.*?>", string.Empty)).Trim();
}
