namespace Accordeon_Project.Core;

/// <summary>Nature d’une activité dans une séance.</summary>
public enum ActivityKind { Échauffement, Oreille, Réflexes, Application, Bilan }

/// <summary>Une activité d’une séance : nature, durée en minutes, objectif affiché à l’utilisateur.</summary>
public sealed record SessionActivity(ActivityKind Kind, int Minutes, string Goal);

/// <summary>Séance structurée : nom, durée totale en minutes, activités dans l’ordre.</summary>
public sealed record SessionPlan(string Name, int DurationMinutes, IReadOnlyList<SessionActivity> Activities);

/// <summary>État d’une séance : activité courante, scores par nature, passage à l’activité suivante, bilan.</summary>
public sealed class SessionState
{
    public SessionPlan Plan { get; }
    public int Index { get; private set; }
    public Dictionary<ActivityKind, (int Correct, int Total)> Scores { get; } = new();

    public SessionState(SessionPlan plan) => Plan = plan;

    /// <summary>Activité en cours, ou null quand la séance est terminée.</summary>
    public SessionActivity? Current => Index < Plan.Activities.Count ? Plan.Activities[Index] : null;

    public bool Finished => Current is null;

    /// <summary>Enregistre le résultat d’une activité (justes sur tentatives).</summary>
    public void Record(ActivityKind kind, int correct, int total)
    {
        var (c, t) = Scores.TryGetValue(kind, out var s) ? s : (0, 0);
        Scores[kind] = (c + correct, t + total);
    }

    /// <summary>Passe à l’activité suivante ; renvoie null si la séance est terminée.</summary>
    public SessionActivity? Advance() => ++Index < Plan.Activities.Count ? Plan.Activities[Index] : null;

    /// <summary>Bilan lisible : ce qui a été fait, avec les scores par nature d’activité.</summary>
    public string Bilan() => Scores.Count == 0
        ? "Séance arrêtée. Aucune réponse donnée."
        : $"{Plan.Name} — {string.Join(" ; ", Scores.Select(kv => $"{Describe(kv.Key)} : {kv.Value.Correct}/{kv.Value.Total} juste(s)"))}.";

    static string Describe(ActivityKind kind) => kind switch
    {
        ActivityKind.Échauffement => "Échauffement",
        ActivityKind.Oreille => "À l’oreille",
        ActivityKind.Réflexes => "Réflexes",
        ActivityKind.Application => "Application",
        ActivityKind.Bilan => "Bilan",
        _ => kind.ToString(),
    };

    /// <summary>Séance rapide de 15 minutes : échauffement, réflexes, application, bilan.</summary>
    public static SessionState Quick15() => new(new SessionPlan("Séance rapide (15 min)", 15,
    new List<SessionActivity>
    {
        new(ActivityKind.Échauffement, 2, "Réveiller la mémoire sur ce que vous connaissez déjà."),
        new(ActivityKind.Réflexes, 6, "Répondre vite aux questions faciles."),
        new(ActivityKind.Application, 5, "Jouer ce que vous apprenez en ce moment."),
        new(ActivityKind.Bilan, 2, "Voir ce qui reste à retravailler."),
    }));

    /// <summary>Séance standard de 20 minutes : 3’ d’échauffement, 5’ d’oreille, 5’ de réflexes, 5’ d’application, 2’ de bilan.</summary>
    public static SessionState Standard20() => new(new SessionPlan("Séance standard (20 min)", 20,
    new List<SessionActivity>
    {
        new(ActivityKind.Échauffement, 3, "Découvrir ou rejouer la rangée du jour."),
        new(ActivityKind.Oreille, 5, "Reconnaître des notes à l’oreille."),
        new(ActivityKind.Réflexes, 5, "Répondre vite et juste aux questions faciles."),
        new(ActivityKind.Application, 5, "Jouer la rangée ou les notes travaillées."),
        new(ActivityKind.Bilan, 2, "Voir ce qui reste à retravailler."),
    }));

    /// <summary>Séance complète de 30 minutes : parcours complet, oreille et application plus longues.</summary>
    public static SessionState Full30() => new(new SessionPlan("Séance complète (30 min)", 30,
    new List<SessionActivity>
    {
        new(ActivityKind.Échauffement, 5, "Découvrir ou rejouer la rangée du jour, sans pression."),
        new(ActivityKind.Oreille, 7, "Reconnaître des notes à l’oreille, y compris les difficultés."),
        new(ActivityKind.Réflexes, 8, "Répondre vite et juste, y compris à l’envers (note entendue, bouton trouvé)."),
        new(ActivityKind.Application, 8, "Jouer la rangée ou les notes travaillées, poussé et tiré."),
        new(ActivityKind.Bilan, 2, "Voir ce qui reste à retravailler et fixer la prochaine séance."),
    }));
}