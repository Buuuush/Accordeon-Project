namespace Accordeon_Project.Core;

public sealed record Position(string Button, string Bellows, int Midi);

/// <summary>Clavier droit de référence. Rangées : 1 = extérieure, 1' = médiane, 1'' = intérieure.</summary>
public static class Keyboard
{
    static readonly (string Suffix, string Bellows, string Notes)[] Rows =
    [
        ("",   "Poussé", "Si2 Ré3 Sol3 Si3 Ré4 Sol4 Si4 Ré5 Sol5 Si5 Ré6"),
        ("",   "Tiré",   "Mi3 Fa#3 La3 Do4 Mi4 Fa#4 La4 Do5 Mi5 Fa#5 La5"),
        ("'",  "Poussé", "Mi3 Sol3 Do4 Mi4 Sol4 Do5 Mi5 Sol5 Do6 Mi6"),
        ("'",  "Tiré",   "Fa3 Si3 Ré4 Fa4 La4 Si4 Ré5 Fa5 La5 Si5"),
        ("''", "Poussé", "Sol#3 La3 Mib4 Sol#4 La4 Mib5 Sol#5 La5 Mib6"),
        ("''", "Tiré",   "Sib3 Do#4 Sol4 Sol#4 Sib4 Do#5 Sol5 Sol#5 Sib5"),
    ];

    public static IReadOnlyList<Position> RightHand { get; } = Rows
        .SelectMany(r => r.Notes.Split(' ')
            .Select((n, i) => new Position($"{i + 1}{r.Suffix}", r.Bellows, Note.Parse(n))))
        .ToList();

    /// <summary>Rangée d'une position : 0 = extérieure (1–9), 1 = médiane (1'–9'), 2 = intérieure (1''–9'').</summary>
    public static int RowOf(Position p) => p.Button.Count(c => c == '\'');

    /// <summary>Toutes les positions d'une rangée donnée (0, 1 ou 2).</summary>
    public static IReadOnlyList<Position> RightHandRow(int row) =>
        RightHand.Where(k => RowOf(k) == row).ToList();
}
