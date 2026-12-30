namespace Accordeon_Project.Core;

/// <summary>
/// Constantes pédagogiques partagées par les moteurs du Core
/// (<see cref="RecommendationEngine"/>, <see cref="AdaptiveSessionBuilder"/>, <see cref="Progress"/>).
/// Centralise les seuils et pondérations afin qu'ils ne soient plus dupliqués entre services.
/// </summary>
public static class PedagogyConfig
{
    /// <summary>Sous ce taux de réussite, une compétence est jugée fragile (recommandation prioritaire).</summary>
    public const double LowSuccessThreshold = 0.7;

    /// <summary>Une activité non pratiquée depuis au moins ce nombre de jours est considérée « oubliée ».</summary>
    public const int StaleDaysThreshold = 3;

    /// <summary>Durée (en minutes) de l'échauffement proposé en début de séance.</summary>
    public const int WarmUpMinutes = 3;

    /// <summary>Sous ce taux de réussite, le focus de séance est un travail ciblé des difficultés.</summary>
    public const double TargetedWorkThreshold = 0.4;

    /// <summary>Intervalles (en jours) de la répétition espacée, indexés par la box de maîtrise (0 à 5).</summary>
    public static readonly int[] SpacedRepetitionDays = [0, 1, 2, 4, 8, 16];

    /// <summary>Maîtrise maximale (nombre de boxes - 1).</summary>
    public const int MaxBox = 5;

    /// <summary>À partir de cette box, la compétence est considérée maîtrisée.</summary>
    public const int MasteryBox = 3;

    /// <summary>Une réponse donnée en moins de ce nombre de secondes compte comme « instinctive ».</summary>
    public const int FastAnswerSeconds = 3;

    /// <summary>Après ce nombre de jours consécutifs de réponses rapides, la compétence est jugée automatisée.</summary>
    public const int FastDaysThreshold = 3;

    /// <summary>Poids de base d'une clé inconnue dans le tirage pondéré (<see cref="Progress.Pick"/>).</summary>
    public const int UnknownActivityWeight = 7;

    /// <summary>Bonus de poids appliqué à une clé dont la révision est échue.</summary>
    public const int DueRevisionBonus = 3;

    /// <summary>Nombre de compétences les plus faibles retenues comme cibles de séance.</summary>
    public const int WeakestTargetCount = 2;

    /// <summary>Nombre maximal d'éléments faibles listés dans le rapport de progression.</summary>
    public const int MaxWeakReport = 5;
}