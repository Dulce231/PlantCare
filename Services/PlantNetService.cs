using System.Net.Http.Headers;
using System.Text.Json;
using PlantCare.Models;

namespace PlantCare.Services;

/// <summary>Identifica plantas a partir de una foto usando Pl@ntNet (la clave está integrada en la app).</summary>
public class PlantNetService
{
    private readonly HttpClient _http = new() { Timeout = TimeSpan.FromSeconds(45) };

    public static bool IsConfigured => ApiKeys.HasPlantNet;

    private DateTime _lastWarmUp = DateTime.MinValue;

    /// <summary>
    /// Abre la conexión con Pl@ntNet (DNS + TLS) mientras el usuario toma la foto,
    /// para que al enviarla no haya que esperar ese saludo inicial.
    /// </summary>
    public void WarmUp()
    {
        if (!IsConfigured || DateTime.UtcNow - _lastWarmUp < TimeSpan.FromSeconds(50)) return;
        _lastWarmUp = DateTime.UtcNow;
        _ = Task.Run(async () =>
        {
            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Head, "https://my-api.plantnet.org/");
                using var _ = await _http.SendAsync(request);
            }
            catch { /* Solo es una optimización. */ }
        });
    }

    /// <param name="organ">auto, leaf, flower, fruit o bark. Indicar el órgano mejora mucho la precisión.</param>
    public async Task<Plant> IdentifyAsync(string photoPath, string organ = "auto", CancellationToken ct = default)
    {
        if (!IsConfigured)
        {
            // Modo demostración: la app sigue siendo navegable sin clave.
            await Task.Delay(1200, ct);
            return DemoPlant(photoPath);
        }

        if (Network.IsOffline()) throw new NoInternetException();

        using var form = new MultipartFormDataContent();
        await using var stream = File.OpenRead(photoPath);
        var image = new StreamContent(stream);
        image.Headers.ContentType = new MediaTypeHeaderValue(
            photoPath.EndsWith(".png", StringComparison.OrdinalIgnoreCase) ? "image/png" : "image/jpeg");
        form.Add(image, "images", Path.GetFileName(photoPath));
        form.Add(new StringContent(organ), "organs");

        var url = "https://my-api.plantnet.org/v2/identify/all?lang=es&nb-results=10" +
                  $"&api-key={Uri.EscapeDataString(ApiKeys.PlantNet)}";
        using var response = await _http.PostAsync(url, form, ct);
        var json = await response.Content.ReadAsStringAsync(ct);

        if ((int)response.StatusCode == 404)
            throw new InvalidOperationException("No reconocimos ninguna planta en la foto. Prueba acercándote a una hoja o flor.");
        if (!response.IsSuccessStatusCode)
        {
            Android.Util.Log.Warn("PlantCare", $"Pl@ntNet {(int)response.StatusCode}: {json}");
            throw new InvalidOperationException((int)response.StatusCode switch
            {
                401 or 403 => "La clave de Pl@ntNet no es válida o no tiene permiso. Revisa ApiKeys.Local.cs.",
                413 => "La foto es demasiado grande. Intenta con otra.",
                429 => "Se alcanzó el límite diario de identificaciones de Pl@ntNet. Intenta mañana.",
                400 => "Pl@ntNet no pudo leer la imagen. Prueba con otra foto (JPG o PNG).",
                _ => $"El servicio de identificación respondió con un error ({(int)response.StatusCode})."
            });
        }

        using var doc = JsonDocument.Parse(json);
        if (!doc.RootElement.TryGetProperty("results", out var results) ||
            results.ValueKind != JsonValueKind.Array || results.GetArrayLength() == 0)
            throw new InvalidOperationException("No reconocimos ninguna planta en la foto. Intenta con otra foto.");

        var candidates = results.EnumerateArray().Select(ReadCandidate).ToList();
        var best = candidates[0];
        // Pl@ntNet reparte el porcentaje entre especies parecidas del mismo género:
        // sumarlas da una idea más realista de qué tan segura es la identificación.
        var genusConfidence = candidates.Where(c => c.Genus == best.Genus).Sum(c => c.Score);

        return new Plant
        {
            CommonName = best.Common,
            ScientificName = best.Scientific,
            Family = best.Family,
            Confidence = best.Score,
            Genus = best.Genus,
            GenusConfidence = Math.Min(1, genusConfidence),
            PhotoPath = photoPath,
            Alternatives = candidates.Skip(1).Where(c => c.Score >= 0.02).Take(3)
                .Select(c => $"{c.Common} ({c.Score:P0})").ToList(),
            IdentifiedAt = DateTime.Now
        };
    }

    private static (string Common, string Scientific, string Family, string Genus, double Score) ReadCandidate(JsonElement result)
    {
        var score = result.TryGetProperty("score", out var s) && s.ValueKind == JsonValueKind.Number ? s.GetDouble() : 0;
        var species = result.GetProperty("species");
        var scientific = species.TryGetProperty("scientificNameWithoutAuthor", out var sci)
            ? sci.GetString() ?? "Especie desconocida" : "Especie desconocida";

        var common = scientific;
        if (species.TryGetProperty("commonNames", out var names) &&
            names.ValueKind == JsonValueKind.Array && names.GetArrayLength() > 0)
            common = names[0].GetString() ?? scientific;
        if (common.Length > 0) common = char.ToUpper(common[0]) + common[1..];

        var family = species.TryGetProperty("family", out var fam) &&
                     fam.TryGetProperty("scientificNameWithoutAuthor", out var famName)
            ? famName.GetString() ?? "" : "";

        var genus = species.TryGetProperty("genus", out var gen) &&
                    gen.TryGetProperty("scientificNameWithoutAuthor", out var genName)
            ? genName.GetString() ?? "" : scientific.Split(' ')[0];

        return (common, scientific, family, genus, score);
    }

    public static Plant DemoPlant(string photoPath) => new()
    {
        CommonName = "Potus",
        ScientificName = "Epipremnum aureum",
        Family = "Araceae",
        Confidence = 0.87,
        PhotoPath = photoPath,
        IsDemo = true,
        Description = "Planta trepadora de interior muy resistente, originaria del sudeste asiático. " +
                      "Sus hojas en forma de corazón purifican el aire y crece rápido con pocos cuidados.",
        Watering = "Riega cuando los primeros 2-3 cm de tierra estén secos (aprox. 1 vez por semana).",
        Sunlight = "Luz indirecta brillante; tolera rincones con poca luz.",
        Temperature = "Entre 18 °C y 29 °C; evita corrientes de aire frío.",
        Alternatives = new() { "Filodendro (6%)", "Singonio (3%)" },
        IdentifiedAt = DateTime.Now
    };
}
