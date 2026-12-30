namespace Accordeon_Project.Core;

public sealed record Voicing(string Chord, string Bellows, List<Position> Buttons);

/// <summary>Accords de main droite, déduits du clavier.</summary>
public static class Chords
{
    // Ordre de la liste fournie : du plus au moins courant.
    const string Push = "Sol Do Lam Mim Lam7 Mi7 Mi Sol# Dom Sol#m Mim7 Solsus4 Résus4 Lasus4 Misus4 Solsus2 Dosus2 Résus2 Lasus2 Domaj7 Mimaj7 Sol#maj7 Ladim Sol#dim Lam7b5 Solaug Doaug Miaug Siaug Mibaug Sol#aug";
    const string Pull = "Sol Do Ré Lam Mim Rém Fa Ré7 Sol7 La Lam7 Mi7 La7 Mi Sim Sib Do7 Fa# Do# Solm Fam Sibm Fa#m Do#m Sib7 Fa#7 Do#7 Solm7 Rém7 Mim7 Sim7 Sibm7 Fa#m7 Do#m7 Solsus4 Dosus4 Résus4 Lasus4 Misus4 Fasus4 Sisus4 Fa#sus4 Do#sus4 Solsus2 Dosus2 Résus2 Lasus2 Misus2 Fasus2 Sisus2 Sibsus2 Fa#sus2 Solmaj7 Domaj7 Rémaj7 Lamaj7 Famaj7 Sibmaj7 Fa#maj7 Do#maj7 Soldim Rédim Midim Fadim Sidim Sibdim Fa#dim Do#dim Sol#dim Solm7b5 Rém7b5 Mim7b5 Sim7b5 Sibm7b5 Fa#m7b5 Do#m7b5 Sol#m7b5 Rédim7 Midim7 Fadim7 Sidim7 Sibdim7 Do#dim7 Sol#dim7 Doaug Réaug Laaug Miaug Faaug Fa#aug Do#aug";

    static readonly Dictionary<string, int[]> Types = new()
    {
        [""] = [0, 4, 7], ["m"] = [0, 3, 7], ["7"] = [0, 4, 7, 10], ["m7"] = [0, 3, 7, 10], ["maj7"] = [0, 4, 7, 11],
        ["sus4"] = [0, 5, 7], ["sus2"] = [0, 2, 7], ["dim"] = [0, 3, 6], ["aug"] = [0, 4, 8], ["m7b5"] = [0, 3, 6, 10], ["dim7"] = [0, 3, 6, 9],
    };
    static readonly (string Name, int Pc)[] Roots =
        [("Do#", 1), ("Do", 0), ("Ré", 2), ("Mib", 3), ("Mi", 4), ("Fa#", 6), ("Fa", 5), ("Sol#", 8), ("Sol", 7), ("La", 9), ("Sib", 10), ("Si", 11)];

    /// <summary>Accords dans l'ordre de courance, avec toutes leurs positions.</summary>
    public static IReadOnlyList<(string Chord, string Bellows, List<Voicing> Voicings)> All { get; } =
        new[] { ("Poussé", Push), ("Tiré", Pull) }
            .SelectMany(d => d.Item2.Split(' ').Select(name => (name, d.Item1, Build(name, d.Item1))))
            .ToList();

    static List<Voicing> Build(string chord, string bellows)
    {
        var (rootName, root) = Roots.First(r => chord.StartsWith(r.Name, StringComparison.Ordinal));
        string type = chord[rootName.Length..];
        var classes = Types[type].Select(i => (root + i) % 12).ToHashSet();
        var keys = Keyboard.RightHand.Where(k => k.Bellows == bellows && classes.Contains(k.Midi % 12)).ToList();
        var pitches = keys.Select(k => k.Midi).Distinct().Order().ToList();
        var result = new List<Voicing>();
        for (int size = classes.Count; size <= 4; size++)
            for (int start = 0; start + size <= pitches.Count; start++)
            {
                // Les accords symétriques (aug, dim7) sont nommés par leur note la plus grave.
                if (type is "aug" or "dim7" && pitches[start] % 12 != root) continue;
                if (pitches.Skip(start).Take(size).Select(m => m % 12).Distinct().Count() < classes.Count) continue;
                // Deux notes voisines ne sont pas écartées de plus d'une quinte.
                if (pitches.Skip(start + 1).Take(size - 1).Where((m, i) => m - pitches[start + i] > 7).Any()) continue;
                IEnumerable<List<Position>> sets = [[]];
                foreach (int midi in pitches.Skip(start).Take(size))
                    sets = sets.SelectMany(s => keys.Where(k => k.Midi == midi).Select(k => s.Append(k).ToList()));
                foreach (var set in sets)
                {
                    var numbers = set.Select(p => int.Parse(p.Button.TrimEnd('\''))).ToList();
                    if (numbers.Max() - numbers.Min() <= 4) result.Add(new Voicing(chord, bellows, set));
                }
            }
        return result;
    }
}
