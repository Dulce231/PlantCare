using System.Text.Json;
using PlantCare.Models;

namespace PlantCare.Services;

public class PerenualService
{
    private readonly HttpClient _http = new() { Timeout = TimeSpan.FromSeconds(10) };
    private static bool _keyRejected;

    /// <summary>Agrega cuidados de Perenual si hay clave integrada; si no, se quedan los cuidados generales.</summary>
    public async Task EnrichAsync(Plant plant)
    {
        if (!ApiKeys.HasPerenual || plant.IsDemo || _keyRejected) return;
        var apiKey = ApiKeys.Perenual;

        var query = Uri.EscapeDataString(plant.ScientificName);
        var encodedKey = Uri.EscapeDataString(apiKey);
        var listUrl = $"https://perenual.com/api/v2/species-list?key={encodedKey}&q={query}";
        using var listResponse = await _http.GetAsync(listUrl);
        if (!listResponse.IsSuccessStatusCode)
        {
            // Clave inválida: no se vuelve a consultar en esta sesión (ahorra tiempo en cada análisis).
            if ((int)listResponse.StatusCode is 400 or 401 or 403 or 404) _keyRejected = true;
            throw new HttpRequestException($"Perenual respondió {(int)listResponse.StatusCode} al buscar la especie.");
        }

        using var listDoc = JsonDocument.Parse(await listResponse.Content.ReadAsStringAsync());
        if (!listDoc.RootElement.TryGetProperty("data", out var data) ||
            data.ValueKind != JsonValueKind.Array || data.GetArrayLength() == 0) return;

        var id = data[0].GetProperty("id").GetInt32();
        var detailUrl = $"https://perenual.com/api/v2/species/details/{id}?key={encodedKey}";
        using var detailResponse = await _http.GetAsync(detailUrl);
        if (!detailResponse.IsSuccessStatusCode)
            throw new HttpRequestException($"Perenual respondió {(int)detailResponse.StatusCode} al consultar los cuidados.");

        using var detailDoc = JsonDocument.Parse(await detailResponse.Content.ReadAsStringAsync());
        var root = detailDoc.RootElement;

        // La descripción en español de iNaturalist tiene prioridad; la de Perenual (en inglés) solo si no hay otra.
        if (plant.Description == new Plant().Description)
            plant.Description = ReadString(root, "description") ?? plant.Description;
        plant.Watering = TranslateWatering(ReadString(root, "watering")) ?? plant.Watering;
        plant.Sunlight = ReadArray(root, "sunlight") ?? plant.Sunlight;
    }

    private static string? TranslateWatering(string? value) => value?.ToLowerInvariant() switch
    {
        null or "" => null,
        "frequent" => "Frecuente: mantén la tierra ligeramente húmeda.",
        "average" => "Moderado: riega cuando la capa superior de tierra esté seca.",
        "minimum" => "Poco: deja secar la tierra por completo entre riegos.",
        "none" => "Casi nada: solo riegos muy ocasionales.",
        _ => value
    };

    private static string? ReadString(JsonElement element, string key)
    {
        return element.TryGetProperty(key, out var value) &&
               value.ValueKind == JsonValueKind.String ? value.GetString() : null;
    }

    private static string? ReadArray(JsonElement element, string key)
    {
        if (!element.TryGetProperty(key, out var value) ||
            value.ValueKind != JsonValueKind.Array) return null;
        return string.Join(", ", value.EnumerateArray()
            .Where(item => item.ValueKind == JsonValueKind.String)
            .Select(item => item.GetString())
            .Where(text => !string.IsNullOrWhiteSpace(text)));
    }
}
