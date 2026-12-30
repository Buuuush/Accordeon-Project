namespace Accordeon_Project.Core;

/// <summary>Étape du parcours de la main droite : une rangée (0 à 2) et un niveau.</summary>
public sealed record Step(string Title, int Row, Skill Skill);

/// <summary>Conseil du jour. Keys non nul : révision de ces boutons ; sinon étape du parcours.</summary>
public sealed record Advice(string Title, string Reason, Skill Skill, int Row, bool Left, List<Position>? Keys);

public static class Coach
{
    public static IReadOnlyList<Step> Course { get; } =
    [
        new("Découvrir la rangée extérieure", 0, Skill.Visuel),
        new("Jouer la rangée extérieure", 0, Skill.Jeu),
        new("Découvrir la rangée médiane", 1, Skill.Visuel),
        new("Jouer la rangée médiane", 1, Skill.Jeu),
        new("Découvrir la rangée intérieure", 2, Skill.Visuel),
        new("Jouer la rangée intérieure", 2, Skill.Jeu),
        new("Reconnaître la rangée extérieure à l’oreille", 0, Skill.Oreille),
        new("Reconnaître la rangée médiane à l’oreille", 1, Skill.Oreille),
        new("Reconnaître la rangée intérieure à l’oreille", 2, Skill.Oreille),
    ];

    public static List<Position> Row(int row) => Keyboard.RightHandRow(row).ToList();

    /// <summary>Éléments maîtrisés (3 sur 5 ou plus). Aux niveaux 2 et 3 on compte des notes, pas des boutons.</summary>
    public static (int Mastered, int Total) Count(Progress progress, Step step)
    {
        var items = Row(step.Row).DistinctBy(k => step.Skill == Skill.Visuel ? $"{k.Button}|{k.Bellows}" : $"{k.Midi}").ToList();
        return (items.Count(k => progress.Get(step.Skill, k) is { Box: >= 3 }), items.Count);
    }

    /// <summary>Une étape est acquise à 80 % de maîtrise.</summary>
    public static bool Done(Progress progress, Step step)
    {
        var (mastered, total) = Count(progress, step);
        return mastered * 5 >= total * 4;
    }

    public static Step? Current(Progress progress) => Course.FirstOrDefault(s => !Done(progress, s));

    /// <summary>Boutons à revoir avec celui-ci : même main et même niveau, au moins deux sons différents.</summary>
    public static List<Position> ReviewKeys(Progress progress, IReadOnlyList<Position> hand, Weak chosen)
    {
        var keys = progress.Weakest(hand, 20).Where(w => w.Skill == chosen.Skill).Select(w => w.Position).ToList();
        if (!keys.Contains(chosen.Position)) keys.Add(chosen.Position);
        if (keys.Select(k => k.Midi).Distinct().Count() < 2)
        {
            var extra = hand.FirstOrDefault(k => k.Midi != chosen.Position.Midi && k.Bellows == chosen.Position.Bellows);
            if (extra is not null) keys.Add(extra);
        }
        return keys;
    }

    public static Advice Today(Progress progress, DateTime now)
    {
        if (progress.Totals().Attempts == 0)
            return new("Découvrir la rangée extérieure", "Pour commencer : retrouvez le nom des notes, sans micro.", Skill.Visuel, 0, false, null);

        var left = LeftHand.All.Select(k => k.Position).ToList();
        var worst = new[] { Keyboard.RightHand, left }
            .SelectMany(hand => progress.Weakest(hand, 1).Select(w => (Hand: hand, Weak: w)))
            .OrderBy(x => (double)x.Weak.Correct / x.Weak.Attempts).FirstOrDefault();
        if (worst.Weak is { } weak)
        {
            bool isLeft = weak.Position.Button.StartsWith("MG");
            return new($"Revoir vos difficultés, main {(isLeft ? "gauche" : "droite")}",
                $"Certaines réponses ne sont pas encore sûres (la plus difficile : {weak.Correct} juste(s) sur {weak.Attempts}).",
                weak.Skill, 0, isLeft, ReviewKeys(progress, worst.Hand, weak));
        }

        foreach (var skill in Enum.GetValues<Skill>())
        {
            var due = Keyboard.RightHand.Where(k => progress.Get(skill, k) is { } s && s.Due <= now).ToList();
            if (due.Select(k => k.Midi).Distinct().Count() >= 2)
                return new("Entretenir ce que vous savez", "Des notes déjà réussies sont prêtes à être révisées.", skill, 0, false, due);
        }

        return Current(progress) is { } step
            ? new(step.Title, "La suite de votre parcours.", step.Skill, step.Row, false, null)
            : new("Varier avec le clavier complet", "Toutes les étapes du parcours sont acquises.", Skill.Oreille, 3, false, null);
    }

    /// <summary>Explique une mauvaise note : ce qui a été entendu et où se trouve la bonne.</summary>
    public static string Explain(Position expected, int heard)
    {
        static string Where(int midi) => string.Join(" ou ", Keyboard.RightHand.Where(k => k.Midi == midi)
            .Select(k => $"{k.Button} {k.Bellows.ToLower()}"));
        string where = Where(heard);
        string text = $"Entendu : {Note.Name(heard)}{(where.Length > 0 ? $" ({where})" : "")}. ";
        if (heard % 12 == expected.Midi % 12) text += "C’est la bonne note, mais à une autre octave. ";
        return text + $"Il fallait {Note.Name(expected.Midi)} : {Where(expected.Midi)}.";
    }
}
