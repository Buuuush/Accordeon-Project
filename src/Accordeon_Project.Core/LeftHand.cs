namespace Accordeon_Project.Core;

/// <summary>Bouton de main gauche dans un sens. Les accords n'ont pas de tierce.</summary>
public sealed record LeftKey(Position Position, string Name, bool Bass, double X, double Y)
{
    public string Kind => Bass ? "Basse" : "Accord";
}

public static class LeftHand
{
    // Relevé sur la photo (haut de la photo = côté tête, confirmé sur l’instrument) : tiré puis poussé.
    static readonly (string Label, double X, double Y, string Pull, string Push, int PullBass, int PushBass)[] Buttons =
    [
        ("b♭/e♭", 40, 35,  "b♭", "e♭", 34, 39), ("b/g♯", 115, 35,  "b", "g♯", 35, 44),
        ("B♭/E♭", 40, 108, "B♭", "E♭", 34, 39), ("B/G♯", 115, 108, "B", "G♯", 35, 44),
        ("am/e",  40, 181, "am", "e",  45, 40), ("d/g",  115, 181, "d", "g",  38, 43),
        ("A/E",   40, 254, "A",  "E",  45, 40), ("D/G",  115, 254, "D", "G",  38, 43),
        ("f/f",   40, 331, "f",  "f",  41, 41), ("g/c",  115, 331, "g", "c",  43, 36),
        ("F/F",   40, 408, "F",  "F",  41, 41), ("G/C",  115, 408, "G", "C",  43, 36),
    ];

    public static IReadOnlyList<LeftKey> All { get; } = Buttons.SelectMany(b =>
    {
        bool bass = char.IsUpper(b.Label[0]);
        int extra = bass ? 0 : 100; // distingue l'accord de sa basse
        return new[]
        {
            new LeftKey(new Position($"MG {b.Label}", "Poussé", b.PushBass + extra), b.Push, bass, b.X, b.Y),
            new LeftKey(new Position($"MG {b.Label}", "Tiré", b.PullBass + extra), b.Pull, bass, b.X, b.Y),
        };
    }).ToList();
}
