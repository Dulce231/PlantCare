namespace PlantCare.Models;

public class Plant
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string CommonName { get; set; } = "Planta sin identificar";
    public string ScientificName { get; set; } = "";
    public double Confidence { get; set; }
    public string PhotoPath { get; set; } = "";
    public string Description { get; set; } = "Información no disponible.";
    public string Watering { get; set; } = "Consulta las necesidades de esta especie.";
    public string Sunlight { get; set; } = "Luz indirecta como punto de partida.";
    public string Temperature { get; set; } = "Evita temperaturas extremas.";
    public DateTime IdentifiedAt { get; set; } = DateTime.Now;
}