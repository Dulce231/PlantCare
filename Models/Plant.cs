namespace PlantCare.Models;

public class Plant
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string CommonName { get; set; } = "Planta sin identificar";
    public string ScientificName { get; set; } = "";
    public string Family { get; set; } = "";
    public double Confidence { get; set; }
    /// <summary>Género (grupo) de la planta y su seguridad sumando todas las especies de ese género.</summary>
    public string Genus { get; set; } = "";
    public double GenusConfidence { get; set; }
    public string PhotoPath { get; set; } = "";
    public string Description { get; set; } = "Información no disponible.";
    /// <summary>Descripción completa (más técnica) que se muestra con "Ver más".</summary>
    public string FullDescription { get; set; } = "";
    public string Watering { get; set; } = "Riega cuando los primeros centímetros de tierra estén secos.";
    public string Sunlight { get; set; } = "Luz indirecta brillante como punto de partida.";
    public string Temperature { get; set; } = "Entre 15 °C y 28 °C; evita temperaturas extremas.";
    public List<string> Alternatives { get; set; } = new();
    public bool IsDemo { get; set; }
    public DateTime IdentifiedAt { get; set; } = DateTime.Now;
}
