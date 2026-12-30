using System.Text.Json;

namespace Accordeon_Project.Core;

/// <summary>
/// Une note d'une mélodie : la position du clavier à jouer, sa durée en temps
/// (1.0 = une noire), et la mesure à laquelle elle appartient (optionnelle).
/// </summary>
public sealed record MelodyNote(Position Position, double Duration, int? Measure = null);

/// <summary>
/// Mélodie du répertoire bal-folk / fest-noz : titre, tempo et suite de notes.
/// Les partitions sont adaptées à l'accordéon diatonique en accord Sol/Do :
/// uniquement les rangées extérieure (1) et médiane (1'), jamais la 3ᵉ rangée.
/// </summary>
public sealed class Melody
{
    /// <summary>Titre de la mélodie.</summary>
    public string Title { get; }

    /// <summary>Tempo en battements par minute.</summary>
    public int TempoBpm { get; }

    /// <summary>La suite complète des notes, dans l'ordre de jeu.</summary>
    public IReadOnlyList<MelodyNote> Notes { get; }

    public Melody(string title, int tempoBpm, IEnumerable<MelodyNote> notes)
    {
        Title = title;
        TempoBpm = tempoBpm;
        Notes = notes.ToList().AsReadOnly();
        if (Notes.Count == 0)
            throw new ArgumentException("La mélodie doit contenir au moins une note.", nameof(notes));
    }

    /// <summary>Toutes les positions à jouer, dans l'ordre.</summary>
    public IReadOnlyList<Position> AllPositions() => Notes.Select(n => n.Position).ToList();

    /// <summary>Les positions d'une mesure donnée, dans l'ordre de jeu.</summary>
    public IReadOnlyList<Position> PositionsOfMeasure(int measure) =>
        Notes.Where(n => n.Measure == measure).Select(n => n.Position).ToList();

    /// <summary>Numéros des mesures présentes, dans l'ordre d'apparition.</summary>
    public IReadOnlyList<int> MeasureNumbers =>
        Notes.Select(n => n.Measure).Where(m => m.HasValue).Select(m => m!.Value).Distinct().ToList();

    /// <summary>Nombre de mesures distinctes.</summary>
    public int MeasureCount => MeasureNumbers.Count;

    // --- Fabriques de partitions ---------------------------------------------
    //
    // Les partitions sont chargées depuis des fichiers JSON embarqués
    // (dossier Repertoire/, ressource de type EmbeddedResource). Notes issues
    // des relevés ABC du répertoire bal-folk / fest-noz, transposées pour
    // l'accordéon diatonique Sol/Do (rangées 1 et 1' uniquement).

    /// <summary>
    /// Charge une mélodie depuis un fichier JSON embarqué du répertoire
    /// (ex: "hanter-dro-languidic-theme-a.json"). Chaque note du fichier est
    /// résolue via <see cref="N(string,string,double,int)"/> (rangée non-primée
    /// privilégiée) ; une note inconnue lève une <see cref="FormatException"/>.
    /// </summary>
    public static Melody FromResource(string fileName)
    {
        var assembly = typeof(Melody).Assembly;
        var suffix = $"Repertoire.{fileName}";
        var resourceName = assembly.GetManifestResourceNames()
            .FirstOrDefault(n => n.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
            ?? throw new FileNotFoundException(
                $"Ressource embarquée introuvable : {fileName}.", fileName);

        using var stream = assembly.GetManifestResourceStream(resourceName)
            ?? throw new FileNotFoundException(
                $"Flux de ressource introuvable : {fileName}.", fileName);
        using var document = JsonDocument.Parse(stream);
        var root = document.RootElement;

        var title = root.GetProperty("title").GetString()!;
        var tempoBpm = root.GetProperty("tempoBpm").GetInt32();
        var notes = root.GetProperty("notes")
            .EnumerateArray()
            .Select(n => N(
                n.GetProperty("note").GetString()!,
                n.GetProperty("bellows").GetString()!,
                n.GetProperty("duration").GetDouble(),
                n.GetProperty("measure").GetInt32()))
            .ToList();

        return new Melody(title, tempoBpm, notes);
    }

    /// <summary>
    /// Résout une note nommée (ex: "Fa#5") en <see cref="Position"/> du clavier droit.
    /// Quand la même note existe sur plusieurs rangées (ex: Sol4 Poussé en 1 et 1'),
    /// la rangée extérieure est privilégiée.
    /// </summary>
    static MelodyNote N(string note, string bellows, double duration, int measure)
    {
        var candidates = Keyboard.RightHand
            .Where(k => k.Bellows == bellows && Note.Name(k.Midi) == note)
            .ToList();
        if (candidates.Count == 0)
            throw new FormatException($"Note inconnue : {note} ({bellows}).");
        var position = candidates.FirstOrDefault(k => !k.Button.Contains('\'')) ?? candidates[0];
        return new MelodyNote(position, duration, measure);
    }

    /// <summary>
    /// Variante automatique : résout une note nommée en choisissant le premier
    /// sens de soufflet disponible sur les rangées Sol/Do (ordre de
    /// <see cref="Keyboard.RightHand"/>, rangées non-primées privilégiées).
    /// </summary>
    static MelodyNote N(string note, double duration, int measure)
    {
        var position = Keyboard.RightHand.FirstOrDefault(k => Note.Name(k.Midi) == note)
            ?? throw new FormatException($"Note inconnue : {note}.");
        return new MelodyNote(position, duration, measure);
    }

    /// <summary>
    /// Hanter-dro da Languidic — thème A : 12 mesures, 2/4, 160 BPM.
    /// Extrait de la voix supérieure du relevé ABC (fichier 2).
    /// </summary>
    public static Melody HanterDroLanguidicThemeA() =>
        FromResource("hanter-dro-languidic-theme-a.json");

    /// <summary>
    /// Hanter-dro da Languidic — complet : thème A + thème B, 24 mesures, 2/4, 160 BPM.
    /// Thème B (mesures 13-24) issu du relevé ABC, avec la montée en Fa5/Sol5.
    /// </summary>
    public static Melody HanterDroLanguidicComplet() =>
        FromResource("hanter-dro-languidic-complet.json");

    /// <summary>
    /// Valse à Ollu — thème A : 8 mesures, 3/4, 100 BPM.
    /// Voix supérieure (V:1) du relevé ABC (fichier 3).
    /// </summary>
    public static Melody ValseAOlluThemeA() =>
        FromResource("valse-a-ollu-theme-a.json");

    /// <summary>
    /// Valse à Ollu — complet : thème A + thème B, 16 mesures, 3/4, 100 BPM.
    /// Thème B (mesures 9-16) issu du relevé ABC : oscillations La-Si-Do et cadence sur Sol4.
    /// </summary>
    public static Melody ValseAOlluComplet() =>
        FromResource("valse-a-ollu-complet.json");
}