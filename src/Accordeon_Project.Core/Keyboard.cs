namespace Accordeon_Project.Core;

public sealed record Position(string Button, string Bellows, int Midi);

/// <summary>Clavier droit de référence, défini par le profil chargé depuis <c>Keyboard/default.json</c>. Rangées : 1 = extérieure, 1' = médiane, 1'' = intérieure.</summary>
public static class Keyboard
{
    static readonly KeyboardProfile Profile = KeyboardProfile.Current;

    public static IReadOnlyList<Position> RightHand { get; } = Profile.Rows
        .SelectMany(r => r.Push.Select((n, i) => new Position($"{i + 1}{r.Suffix}", "Poussé", Note.Parse(n)))
            .Concat(r.Pull.Select((n, i) => new Position($"{i + 1}{r.Suffix}", "Tiré", Note.Parse(n)))))
        .ToList();

    /// <summary>Rangée d'une position : 0 = extérieure (1–9), 1 = médiane (1'–9'), 2 = intérieure (1''–9'').</summary>
    public static int RowOf(Position p) => p.Button.Count(c => c == '\'');

    /// <summary>Toutes les positions d'une rangée donnée (0, 1 ou 2).</summary>
    public static IReadOnlyList<Position> RightHandRow(int row) =>
        RightHand.Where(k => RowOf(k) == row).ToList();
}
