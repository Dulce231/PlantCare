namespace PlantCare.Services;

/// <summary>
/// Claves de las APIs que usa la app. El usuario ya no tiene que escribirlas.
/// Los valores reales se escriben en <c>Services/ApiKeys.Local.cs</c>, que está en .gitignore
/// para que las claves no se publiquen en GitHub (ver ApiKeys.Local.cs.example).
/// Si ese archivo no existe, la app funciona en modo demostración.
/// </summary>
public static partial class ApiKeys
{
    public static string PlantNet { get; }
    public static string Perenual { get; }

    static ApiKeys()
    {
        string plantNet = "", perenual = "";
        LoadLocal(ref plantNet, ref perenual);
        PlantNet = plantNet.Trim();
        Perenual = perenual.Trim();
    }

    static partial void LoadLocal(ref string plantNet, ref string perenual);

    public static bool HasPlantNet => IsValid(PlantNet);
    public static bool HasPerenual => IsValid(Perenual);

    private static bool IsValid(string key) =>
        !string.IsNullOrWhiteSpace(key) && !key.StartsWith("PEGA_", StringComparison.Ordinal);
}
