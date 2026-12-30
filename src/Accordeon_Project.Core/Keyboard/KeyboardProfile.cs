using System.Text.Json;

namespace Accordeon_Project.Core;

/// <summary>Profil de clavier droit : géométrie, rangées et parcours, chargés depuis une ressource JSON embarquée.</summary>
public sealed record KeyboardProfile(
    string Name,
    RowProfile[] Rows,
    double Width,
    double Height,
    double Diameter,
    double[] RowX,
    double[][] RowY,
    string[] RowNames,
    CourseStep[] Course,
    string ReferenceNote)
{
    /// <summary>Profil courant, chargé depuis la ressource embarquée <c>Keyboard/default.json</c>.</summary>
    public static KeyboardProfile Current { get; } = Load();

    static KeyboardProfile Load()
    {
        var assembly = typeof(KeyboardProfile).Assembly;
        var resourceName = assembly.GetManifestResourceNames()
            .FirstOrDefault(n => n.EndsWith("Keyboard.default.json", StringComparison.OrdinalIgnoreCase))
            ?? throw new FileNotFoundException(
                "Ressource embarquée introuvable : Keyboard/default.json.", "default.json");

        using var stream = assembly.GetManifestResourceStream(resourceName)
            ?? throw new FileNotFoundException(
                "Flux de ressource introuvable : Keyboard/default.json.", "default.json");
        // Options créées en local : un champ statique déclaré après Current serait encore null ici.
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        return JsonSerializer.Deserialize<KeyboardProfile>(stream, options)
            ?? throw new InvalidDataException("Profil de clavier illisible : Keyboard/default.json.");
    }
}

/// <summary>Une rangée du clavier droit : suffixe des boutons et notes Poussé/Tiré.</summary>
public sealed record RowProfile(string Suffix, string[] Push, string[] Pull);

/// <summary>Une étape du parcours d'apprentissage : titre, rangée visée et compétence.</summary>
public sealed record CourseStep(string Title, int Row, string Skill);