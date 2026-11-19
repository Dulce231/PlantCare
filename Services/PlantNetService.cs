using System.Net.Http.Headers;
using System.Text.Json;
using PlantCare.Models;

namespace PlantCare.Services;

public class PlantNetService
{
    private readonly HttpClient _http = new();

    public async Task<Plant> IdentifyAsync(string photoPath)
    {
        var apiKey = await SecureStorage.Default.GetAsync("plantnetApiKey");
        if (string.IsNullOrWhiteSpace(apiKey))
            throw new InvalidOperationException(
                "Agrega tu clave de Pl@ntNet en Ajustes antes de identificar plantas.");

        using var form = new MultipartFormDataContent();
        await using var stream = File.OpenRead(photoPath);
        var image = new StreamContent(stream);
        image.Headers.ContentType = new MediaTypeHeaderValue("image/jpeg");
        form.Add(image, "images", Path.GetFileName(photoPath));

        var url = $"https://my-api.plantnet.org/v2/identify/all?api-key={Uri.EscapeDataString(apiKey)}";
        using var response = await _http.PostAsync(url, form);
        var json = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
            throw new HttpRequestException($"Pl@ntNet respondió {(int)response.StatusCode}: {json}");

        using var doc = JsonDocument.Parse(json);
        if (!doc.RootElement.TryGetProperty("results", out var results) ||
            results.ValueKind != JsonValueKind.Array || results.GetArrayLength() == 0)
            throw new InvalidOperationException("No se encontró una identificación. Intenta con otra foto.");

        var first = results[0];
        var score = first.TryGetProperty("score", out var scoreElement)
            ? scoreElement.GetDouble() : 0;

        var species = first.GetProperty("species");
        var scientific = species.TryGetProperty("scientificNameWithoutAuthor", out var sci)
            ? sci.GetString() ?? "Especie desconocida" : "Especie desconocida";

        var common = scientific;
        if (species.TryGetProperty("commonNames", out var names) &&
            names.ValueKind == JsonValueKind.Array && names.GetArrayLength() > 0)
            common = names[0].GetString() ?? scientific;

        return new Plant
        {
            CommonName = common,
            ScientificName = scientific,
            Confidence = score,
            PhotoPath = photoPath,
            IdentifiedAt = DateTime.Now
        };
    }
}
