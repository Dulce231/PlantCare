using System.Net.Http.Json;
using PlantCare.Models;

namespace PlantCare.Services;

/// <summary>
/// Consulta la API pública y gratuita de iNaturalist (no requiere llave).
/// Todas las llamadas son asíncronas para no bloquear la interfaz.
/// </summary>
public class INaturalistService
{
    private const string BaseUrl = "https://api.inaturalist.org/v1/";
    private const int PlantaeTaxonId = 47126; // Reino Plantae
    public const int PageSize = 30;

    private readonly HttpClient _http = new()
    {
        BaseAddress = new Uri(BaseUrl),
        Timeout = TimeSpan.FromSeconds(20)
    };

    public INaturalistService()
    {
        _http.DefaultRequestHeaders.UserAgent.ParseAdd("PlantCare/1.0 (app educativa .NET MAUI)");
    }

    /// <summary>Obtiene una página de especies de plantas, opcionalmente filtrada por texto.</summary>
    public async Task<TaxaResponse> GetPlantsAsync(int page, string? search, CancellationToken ct = default)
    {
        EnsureInternet();
        var url = $"taxa?taxon_id={PlantaeTaxonId}&rank=species&locale=es&per_page={PageSize}&page={page}" +
                  "&order_by=observations_count&order=desc&is_active=true";
        if (!string.IsNullOrWhiteSpace(search))
            url += $"&q={Uri.EscapeDataString(search.Trim())}";

        var response = await _http.GetFromJsonAsync(url, INaturalistJsonContext.Default.TaxaResponse, ct);
        if (response?.Results is null)
            throw new System.Text.Json.JsonException("La respuesta no contiene una lista de especies.");
        return response;
    }

    /// <summary>Obtiene el detalle completo de una especie (resumen, familia, estado de conservación...).</summary>
    public async Task<Taxon> GetTaxonAsync(int id, CancellationToken ct = default)
    {
        EnsureInternet();
        var response = await _http.GetFromJsonAsync($"taxa/{id}?locale=es", INaturalistJsonContext.Default.TaxaResponse, ct);
        return response?.Results?.FirstOrDefault()
            ?? throw new InvalidOperationException("No se encontró información de esta especie.");
    }

    /// <summary>
    /// Completa una planta identificada con la descripción (Wikipedia en español) y el nombre común
    /// de iNaturalist. No requiere clave. Si falla, la planta se queda como estaba.
    /// </summary>
    public async Task EnrichAsync(Plant plant, CancellationToken ct = default)
    {
        if (plant.IsDemo || string.IsNullOrWhiteSpace(plant.ScientificName)) return;
        try
        {
            var search = await _http.GetFromJsonAsync(
                $"taxa?q={Uri.EscapeDataString(plant.ScientificName)}&taxon_id={PlantaeTaxonId}&locale=es&per_page=5",
                INaturalistJsonContext.Default.TaxaResponse, ct);
            var match = search?.Results.FirstOrDefault(t =>
                            string.Equals(t.Name, plant.ScientificName, StringComparison.OrdinalIgnoreCase))
                        ?? search?.Results.FirstOrDefault();
            if (match is null) return;
            if (string.Equals(plant.CommonName, plant.ScientificName, StringComparison.OrdinalIgnoreCase) &&
                !string.IsNullOrWhiteSpace(match.PreferredCommonName))
                plant.CommonName = PlantDescription.TidyName(match.PreferredCommonName!);

            var detail = await GetTaxonAsync(match.Id, ct);
            if (string.IsNullOrWhiteSpace(plant.Family))
                plant.Family = detail.AncestorName("family") ?? "";
            plant.FullDescription = PlantDescription.Clean(detail.WikipediaSummary);
            plant.Description = PlantDescription.Simplify(plant.CommonName, plant.ScientificName,
                plant.Family, detail.WikipediaSummary);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"iNaturalist no pudo completar la planta: {ex.Message}");
        }
    }

    private static void EnsureInternet()
    {
        if (Network.IsOffline()) throw new NoInternetException();
    }
}

public static class Network
{
    /// <summary>
    /// True solo cuando el teléfono no tiene ninguna red (p. ej. modo avión).
    /// Si la comprobación falla o la red es "limitada" (común en emuladores), se intenta la petición igualmente.
    /// </summary>
    public static bool IsOffline()
    {
        try { return Connectivity.Current.NetworkAccess == NetworkAccess.None; }
        catch { return false; }
    }
}

public class NoInternetException : Exception
{
    public NoInternetException()
        : base("No hay conexión a internet. Revisa tu Wi-Fi o datos móviles (o desactiva el modo avión).") { }
}

public static class ErrorMessages
{
    /// <summary>Convierte cualquier excepción de red en un mensaje entendible para el usuario.</summary>
    public static string Friendly(Exception ex) => ex switch
    {
        NoInternetException => ex.Message,
        HttpRequestException when Network.IsOffline() => new NoInternetException().Message,
        HttpRequestException => "No se pudo conectar con el servidor. Comprueba tu conexión e inténtalo de nuevo.",
        TaskCanceledException => "La solicitud tardó demasiado. Inténtalo de nuevo.",
        System.Text.Json.JsonException => "El servidor respondió con datos inesperados.",
        InvalidOperationException => ex.Message,
        _ => $"Ocurrió un error: {ex.Message}"
    };
}
