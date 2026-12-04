using System.Text.Json;
using PlantCare.Models;

namespace PlantCare.Services;

/// <summary>Guarda la colección del usuario en un archivo JSON privado de la app.</summary>
public class PlantStorageService
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };
    private readonly string _filePath = Path.Combine(FileSystem.AppDataDirectory, "my-plants.json");
    private readonly SemaphoreSlim _lock = new(1, 1);

    public async Task<List<Plant>> GetPlantsAsync()
    {
        await _lock.WaitAsync();
        try { return await ReadAsync(); }
        finally { _lock.Release(); }
    }

    public async Task<bool> IsSavedAsync(string id) =>
        (await GetPlantsAsync()).Any(p => p.Id == id);

    public async Task SavePlantAsync(Plant plant)
    {
        await _lock.WaitAsync();
        try
        {
            var plants = await ReadAsync();
            plants.RemoveAll(p => p.Id == plant.Id);
            plants.Insert(0, plant);
            await File.WriteAllTextAsync(_filePath, JsonSerializer.Serialize(plants, Options));
        }
        finally { _lock.Release(); }
    }

    public async Task DeletePlantAsync(string id)
    {
        await _lock.WaitAsync();
        try
        {
            var plants = await ReadAsync();
            plants.RemoveAll(p => p.Id == id);
            await File.WriteAllTextAsync(_filePath, JsonSerializer.Serialize(plants, Options));
        }
        finally { _lock.Release(); }
    }

    public async Task DeleteAllPlantsAsync()
    {
        await _lock.WaitAsync();
        try
        {
            await File.WriteAllTextAsync(_filePath, JsonSerializer.Serialize(new List<Plant>(), Options));
        }
        finally { _lock.Release(); }
    }

    private async Task<List<Plant>> ReadAsync()
    {
        if (!File.Exists(_filePath)) return new List<Plant>();
        try
        {
            var json = await File.ReadAllTextAsync(_filePath);
            return JsonSerializer.Deserialize<List<Plant>>(json) ?? new List<Plant>();
        }
        catch (JsonException)
        {
            // Archivo dañado: se empieza una colección nueva en lugar de cerrar la app.
            return new List<Plant>();
        }
    }
}
