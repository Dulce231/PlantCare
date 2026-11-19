using System.Text.Json;
using PlantCare.Models;

namespace PlantCare.Services;

public class PlantStorageService
{
    private readonly string _filePath =
        Path.Combine(FileSystem.AppDataDirectory, "my-plants.json");

    public async Task<List<Plant>> GetPlantsAsync()
    {
        if (!File.Exists(_filePath)) return new List<Plant>();
        var json = await File.ReadAllTextAsync(_filePath);
        return JsonSerializer.Deserialize<List<Plant>>(json)
            ?? throw new InvalidDataException("El archivo de plantas no contiene una colección válida.");
    }

    public async Task SavePlantAsync(Plant plant)
    {
        var plants = await GetPlantsAsync();
        if (plants.All(p => p.Id != plant.Id))
            plants.Insert(0, plant);

        var json = JsonSerializer.Serialize(plants,
            new JsonSerializerOptions { WriteIndented = true });
        await File.WriteAllTextAsync(_filePath, json);
    }

    public async Task DeletePlantAsync(string id)
    {
        var plants = await GetPlantsAsync();
        plants.RemoveAll(p => p.Id == id);
        var json = JsonSerializer.Serialize(plants,
            new JsonSerializerOptions { WriteIndented = true });
        await File.WriteAllTextAsync(_filePath, json);
    }
}