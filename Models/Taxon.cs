using System.Text.Json.Serialization;

namespace PlantCare.Models;

// Modelos que reflejan el JSON de la API pública de iNaturalist (https://api.inaturalist.org/v1/).
// System.Text.Json convierte la respuesta directamente en estos objetos.

public class TaxaResponse
{
    [JsonPropertyName("total_results")] public int TotalResults { get; set; }
    [JsonPropertyName("page")] public int Page { get; set; }
    [JsonPropertyName("per_page")] public int PerPage { get; set; }
    [JsonRequired, JsonPropertyName("results")] public List<Taxon> Results { get; set; } = new();
}

public class Taxon
{
    [JsonPropertyName("id")] public int Id { get; set; }
    [JsonPropertyName("name")] public string Name { get; set; } = "";
    [JsonPropertyName("rank")] public string Rank { get; set; } = "";
    [JsonPropertyName("preferred_common_name")] public string? PreferredCommonName { get; set; }
    [JsonPropertyName("english_common_name")] public string? EnglishCommonName { get; set; }
    [JsonPropertyName("observations_count")] public int ObservationsCount { get; set; }
    [JsonPropertyName("extinct")] public bool Extinct { get; set; }
    [JsonPropertyName("wikipedia_url")] public string? WikipediaUrl { get; set; }
    [JsonPropertyName("wikipedia_summary")] public string? WikipediaSummary { get; set; }
    [JsonPropertyName("default_photo")] public TaxonPhoto? DefaultPhoto { get; set; }
    [JsonPropertyName("ancestors")] public List<Taxon>? Ancestors { get; set; }
    [JsonPropertyName("conservation_statuses")] public List<ConservationStatus>? ConservationStatuses { get; set; }

    // Propiedades calculadas para mostrar en pantalla.
    [JsonIgnore]
    public string DisplayName => !string.IsNullOrWhiteSpace(PreferredCommonName)
        ? Capitalize(PreferredCommonName!)
        : Name;

    [JsonIgnore] public string ThumbnailUrl => DefaultPhoto?.SquareUrl ?? "";
    [JsonIgnore] public string PhotoUrl => DefaultPhoto?.MediumUrl ?? DefaultPhoto?.SquareUrl ?? "";
    [JsonIgnore] public string ObservationsText => $"{ObservationsCount:N0} observaciones";

    public string? AncestorName(string rank) =>
        Ancestors?.FirstOrDefault(a => a.Rank == rank)?.Name;

    private static string Capitalize(string text) =>
        text.Length == 0 ? text : char.ToUpper(text[0]) + text[1..];
}

public class TaxonPhoto
{
    [JsonPropertyName("square_url")] public string? SquareUrl { get; set; }
    [JsonPropertyName("medium_url")] public string? MediumUrl { get; set; }
    [JsonPropertyName("attribution")] public string? Attribution { get; set; }
}

public class ConservationStatus
{
    [JsonPropertyName("status")] public string? Status { get; set; }
    [JsonPropertyName("status_name")] public string? StatusName { get; set; }
    [JsonPropertyName("authority")] public string? Authority { get; set; }
}

/// <summary>Serializador generado en compilación: funciona igual en Debug y en Release (con recorte/AOT).</summary>
[JsonSerializable(typeof(TaxaResponse))]
internal partial class INaturalistJsonContext : JsonSerializerContext { }
