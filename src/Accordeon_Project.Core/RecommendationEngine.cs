namespace Accordeon_Project.Core;

/// <summary>Recommandation actionnable affichée à l'utilisateur.</summary>
public sealed record Recommendation(string Title, string Reason);

/// <summary>Génère des recommandations d'entraînement à partir des statistiques de pratique.</summary>
public sealed class RecommendationEngine
{
    /// <summary>
    /// Retourne une ou quelques recommandations actionnables :
    /// 1. l'activité au taux de réussite le plus faible (si inférieur au seuil) ;
    /// 2. l'activité la plus ancienne non pratiquée depuis au moins <see cref="PedagogyConfig.StaleDaysThreshold"/> jours,
    ///    en excluant l'activité déjà recommandée en priorité 1 pour éviter les doublons.
    /// Retourne une liste vide si aucune statistique n'est fournie.
    /// </summary>
    public IReadOnlyList<Recommendation> Recommend(IReadOnlyList<SkillStat> stats, DateTime? now = null)
    {
        ArgumentNullException.ThrowIfNull(stats);

        if (stats.Count == 0)
        {
            return Array.Empty<Recommendation>();
        }

        var reference = now ?? DateTime.Now;
        var recommendations = new List<Recommendation>();

        // Priorité 1 : activité au taux de réussite le plus faible.
        var weakest = stats.OrderBy(s => s.AverageSuccessRate).First();
        if (weakest.AverageSuccessRate < PedagogyConfig.LowSuccessThreshold)
        {
            recommendations.Add(new Recommendation(
                Title: $"Retravaille « {weakest.Name} »",
                Reason: $"Taux de réussite de {weakest.AverageSuccessRate:P0} sur {weakest.SessionCount} séance(s) : c'est ton point le plus faible."));
        }

        // Priorité 2 : activité la plus ancienne non pratiquée depuis plusieurs jours,
        // en excluant l'activité déjà recommandée en priorité 1.
        var stalest = stats
            .Where(s => s.Name != weakest.Name
                        && (reference - s.LastPractice).TotalDays >= PedagogyConfig.StaleDaysThreshold)
            .OrderBy(s => s.LastPractice)
            .FirstOrDefault();
        if (stalest is not null)
        {
            var days = (int)(reference - stalest.LastPractice).TotalDays;
            recommendations.Add(new Recommendation(
                Title: $"Reprends « {stalest.Name} »",
                Reason: $"Non pratiqué depuis {days} jour(s) : une séance rapide pour ne pas perdre le fil."));
        }

        return recommendations;
    }
}