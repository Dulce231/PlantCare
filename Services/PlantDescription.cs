using System.Net;
using System.Text.RegularExpressions;

namespace PlantCare.Services;

/// <summary>
/// Convierte las descripciones de Wikipedia (muy técnicas) en un texto corto y fácil de entender.
/// </summary>
public static partial class PlantDescription
{
    // Familias frecuentes explicadas con plantas que la gente conoce.
    private static readonly Dictionary<string, string> Families = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Araceae"] = "Es pariente de la monstera, el anturio y el cuna de Moisés",
        ["Asparagaceae"] = "Es pariente del espárrago, el agave y la yuca",
        ["Cactaceae"] = "Es un cactus",
        ["Crassulaceae"] = "Es una suculenta, de las que guardan agua en sus hojas",
        ["Rosaceae"] = "Es de la familia de las rosas, como el manzano y la fresa",
        ["Asteraceae"] = "Es de la familia de las margaritas y los girasoles",
        ["Orchidaceae"] = "Es una orquídea",
        ["Lamiaceae"] = "Es de la familia de la menta, la lavanda y la albahaca",
        ["Solanaceae"] = "Es pariente del tomate, la papa y el chile",
        ["Fabaceae"] = "Es de la familia de las leguminosas, como el frijol y el chícharo",
        ["Poaceae"] = "Es un tipo de pasto, como el maíz y el trigo",
        ["Arecaceae"] = "Es una palmera",
        ["Euphorbiaceae"] = "Es de la familia de la nochebuena",
        ["Moraceae"] = "Es de la familia del ficus y la higuera",
        ["Malvaceae"] = "Es de la familia del hibisco y el algodón",
        ["Pinaceae"] = "Es una conífera, como el pino",
        ["Fagaceae"] = "Es de la familia del roble",
        ["Rutaceae"] = "Es de la familia de los cítricos, como el limón y la naranja",
        ["Cucurbitaceae"] = "Es de la familia de la calabaza y el pepino",
        ["Brassicaceae"] = "Es de la familia de la col y el brócoli",
        ["Liliaceae"] = "Es de la familia de los lirios y los tulipanes",
        ["Amaryllidaceae"] = "Es pariente de la cebolla, el ajo y el narciso",
        ["Bromeliaceae"] = "Es una bromelia, pariente de la piña",
        ["Piperaceae"] = "Es de la familia de la pimienta, como las peperomias",
        ["Marantaceae"] = "Es una maranta o \"planta que reza\", que cierra sus hojas de noche",
        ["Musaceae"] = "Es de la familia del plátano",
        ["Begoniaceae"] = "Es una begonia",
        ["Geraniaceae"] = "Es de la familia de los geranios",
        ["Apocynaceae"] = "Es de la familia de la adelfa y la flor de cera",
        ["Polypodiaceae"] = "Es un helecho",
        ["Pteridaceae"] = "Es un helecho",
        ["Aspleniaceae"] = "Es un helecho",
        ["Nephrolepidaceae"] = "Es un helecho",
        ["Lauraceae"] = "Es de la familia del aguacate y el laurel",
        ["Myrtaceae"] = "Es de la familia del eucalipto y la guayaba",
        ["Oleaceae"] = "Es de la familia del olivo y el jazmín",
        ["Commelinaceae"] = "Es de la familia del \"amor de hombre\" (tradescantia)",
        ["Gesneriaceae"] = "Es de la familia de la violeta africana",
        ["Strelitziaceae"] = "Es de la familia del ave del paraíso",
        ["Aloaceae"] = "Es pariente del aloe vera",
        ["Asphodelaceae"] = "Es pariente del aloe vera"
    };

    // Palabras técnicas → explicación sencilla.
    private static readonly (string Technical, string Simple)[] Glossary =
    {
        ("especie fanerógama", "planta con flores"), ("fanerógama", "con flores"),
        ("acaule", "sin tallo visible"), ("herbácea perenne", "de tallo blando que vive varios años"),
        ("herbácea", "de tallo blando"), ("perennifolia", "que conserva sus hojas todo el año"),
        ("caducifolia", "que pierde sus hojas en otoño"), ("perenne", "que vive varios años"),
        ("rizomatosa", "con tallos bajo tierra"), ("rizomas", "tallos bajo tierra"), ("rizoma", "tallo bajo tierra"),
        ("estolones", "tallos rastreros que dan nuevas plantas"), ("inflorescencias", "racimos de flores"),
        ("inflorescencia", "racimo de flores"), ("epífita", "que crece sobre otros árboles"),
        ("endémica de", "que solo crece de forma natural en"), ("nativa de", "originaria de"),
        ("glabras", "lisas"), ("glabra", "lisa"), ("lanceoladas", "alargadas y en punta"),
        ("pecíolo", "rabillo de la hoja"), ("cultivar", "variedad"), ("taxón", "grupo"),
        ("especie", "planta")
    };

    private static readonly string[] TechnicalHints =
    {
        "descrit", "publicad", "sinonimia", "sinónimo", "taxonom", "clasificad", "epíteto", "etimolog",
        "nombre científico", "cromosom", "species plantarum", "género", "subespecie", "basiónimo", "linneo", "filogen"
    };

    /// <summary>Devuelve una descripción corta y sencilla (2-4 frases).</summary>
    public static string Simplify(string commonName, string scientificName, string family, string? wikipedia)
    {
        var text = Clean(wikipedia);
        var parts = new List<string>();

        var genus = scientificName.Split(' ')[0];
        if (Families.TryGetValue(family ?? "", out var familyPhrase) &&
            !familyPhrase.Contains(genus, StringComparison.OrdinalIgnoreCase) &&
            !familyPhrase.Contains(commonName, StringComparison.OrdinalIgnoreCase))
            parts.Add(familyPhrase + ".");

        var kind = KindRegex().Match(text);
        if (kind.Success)
            parts.Add($"Es una planta {kind.Groups[1].Value.ToLowerInvariant()}.");

        var origin = OriginRegex().Match(text);
        if (origin.Success)
            parts.Add($"Es originaria {origin.Groups[1].Value.ToLowerInvariant()} {CutAtClause(origin.Groups[2].Value)}.");

        var nicknames = NicknameRegex().Match(text);
        if (nicknames.Success)
        {
            var names = CutAtVerb(nicknames.Groups[1].Value).Replace("\"", "").Replace("“", "").Replace("”", "").Trim();
            if (names.Length is > 2 and < 90)
                parts.Add($"También se le conoce como {names}.");
        }

        // Frases útiles de Wikipedia (sin las de clasificación científica), con palabras sencillas.
        var extra = SentenceRegex().Split(text)
            .Select(s => s.Trim())
            .Where(s => s.Length > 20)
            .Where(s => !s.StartsWith(scientificName, StringComparison.OrdinalIgnoreCase))
            .Where(s => !TechnicalHints.Any(h => s.Contains(h, StringComparison.OrdinalIgnoreCase)))
            .Where(s => !Regex.IsMatch(s, @"\w+aceae"))                       // nombres de familia en latín
            .Where(s => !(origin.Success && OriginRegex().IsMatch(s)))            // no repetir el origen
            .Where(s => !(nicknames.Success && NicknameRegex().IsMatch(s)))
            .Select(Plain)
            .Take(2);

        var result = string.Join(" ", parts);
        foreach (var sentence in extra)
        {
            if (result.Length + sentence.Length > 420) break;
            result = (result + " " + sentence).Trim();
        }

        if (string.IsNullOrWhiteSpace(result))
            return string.IsNullOrWhiteSpace(text)
                ? $"{commonName} es una planta que aún no tiene una descripción disponible."
                : Plain(SentenceRegex().Split(text)[0]);

        return result;
    }

    /// <summary>Texto completo de Wikipedia sin HTML (para "Ver más").</summary>
    public static string Clean(string? html)
    {
        if (string.IsNullOrWhiteSpace(html)) return "";
        var text = WebUtility.HtmlDecode(Regex.Replace(html, "<.*?>", ""));
        text = text.Replace("​", "");
        text = Regex.Replace(text, @"\[[^\]]*\]", "");      // citas [1]
        return Regex.Replace(text, @"\s+", " ").Trim();
    }

    private static string Plain(string sentence)
    {
        var s = Regex.Replace(sentence, @"\s*\([^)]*\)", "");  // quita paréntesis
        foreach (var (technical, simple) in Glossary)
            s = Regex.Replace(s, $@"\b{Regex.Escape(technical)}\b", simple, RegexOptions.IgnoreCase);
        s = Regex.Replace(s, @"\s+,", ",").Trim();
        if (s.Length > 0) s = char.ToUpper(s[0]) + s[1..];
        return s.EndsWith('.') ? s : s + ".";
    }

    private static string CutAtClause(string value)
    {
        var withoutParens = Regex.Replace(value, @"\s*\([^)]*\)", "");
        var cut = Regex.Split(withoutParens, @",\s|\s(?:es|y es|que|donde|aunque|pero)\s")[0];
        return cut.Trim().TrimEnd('.', ',');
    }

    /// <summary>Corta una lista de nombres donde empieza el verbo (mantiene "a, b o c").</summary>
    private static string CutAtVerb(string value)
    {
        var withoutParens = Regex.Replace(value, @"\s*\([^)]*\)", "");
        var cut = Regex.Split(withoutParens, @",?\s(?:es|y es|que|donde|aunque|pero|en|por|debido)\s")[0];
        return cut.Trim().TrimEnd('.', ',');
    }

    [GeneratedRegex(@"es un[ao]?\s+(?:especie|planta)\s+(?:de\s+)?(trepadora|enredadera|arbustiva|acuática|rastrera|suculenta|carnívora|epífita|aromática|medicinal|ornamental|de interior)", RegexOptions.IgnoreCase)]
    private static partial Regex KindRegex();

    [GeneratedRegex(@"(?:nativ[ao]s?|originari[ao]s?|endémic[ao]s?|procedente)\s+(del?|de la)\s+([^.;]+)", RegexOptions.IgnoreCase)]
    private static partial Regex OriginRegex();

    [GeneratedRegex(@"(?:conocid|llamad|denominad)[ao]s?\s+(?:popularmente\s+|comúnmente\s+|vulgarmente\s+|también\s+)?(?:como\s+)?([^.;(]+)", RegexOptions.IgnoreCase)]
    private static partial Regex NicknameRegex();

    [GeneratedRegex(@"(?<=[.!?])\s+(?=[A-ZÁÉÍÓÚÑ])")]
    private static partial Regex SentenceRegex();
}
