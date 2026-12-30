namespace Accordeon_Project.Core;

/// <summary>Un bloc planifié dans une séance adaptée.</summary>
public sealed record PlannedBlock(string Activity, int Minutes, string Focus);

/// <summary>
/// Compose une séance adaptée aux points faibles de l'utilisateur :
/// court échauffement, puis temps priorisé sur les activités les plus faibles,
/// avec bonus pour les activités non pratiquées récemment.
/// </summary>
public sealed class AdaptiveSessionBuilder
{
    /// <summary>
    /// Construit la séance pour la durée demandée.
    /// </summary>
    /// <param name="stats">Statistiques par activité (idéalement issues de <see cref="SkillsAnalyzer.Analyze"/>).</param>
    /// <param name="totalMinutes">Durée totale souhaitée (ex. 15, 20, 30).</param>
    /// <param name="now">Référence temporelle pour détecter les activités inactives (défaut : maintenant).</param>
    public IReadOnlyList<PlannedBlock> Build(IReadOnlyList<SkillStat> stats, int totalMinutes, DateTime? now = null)
    {
        ArgumentNullException.ThrowIfNull(stats);
        if (totalMinutes <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(totalMinutes), "La durée doit être positive.");
        }

        var reference = now ?? DateTime.Today;

        // Séance découverte par défaut si aucune donnée de pratique.
        if (stats.Count == 0)
        {
            return BuildDiscoverySession(totalMinutes);
        }

        var warmUp = new PlannedBlock("Échauffement", Math.Min(PedagogyConfig.WarmUpMinutes, totalMinutes), "Préparation");
        var remaining = totalMinutes - warmUp.Minutes;
        if (remaining <= 0)
        {
            return [warmUp];
        }

        // Cibles : activités triées du taux le plus faible au plus élevé,
        // puis éventuellement celles non pratiquées récemment.
        var targets = SelectTargets(stats, reference);
        return [warmUp, .. Distribute(remaining, targets)];
    }

    private static IReadOnlyList<PlannedBlock> BuildDiscoverySession(int totalMinutes)
    {
        var warmUp = new PlannedBlock("Échauffement", Math.Min(PedagogyConfig.WarmUpMinutes, totalMinutes), "Préparation");
        var remaining = totalMinutes - warmUp.Minutes;
        if (remaining <= 0)
        {
            return [warmUp];
        }

        return [warmUp, new PlannedBlock("Pratique libre", remaining, "Découverte")];
    }

    /// <summary>
    /// Sélectionne les activités à travailler : d'abord les plus faibles,
    /// puis éventuellement l'activité non pratiquée depuis le plus longtemps
    /// (inactif depuis plus de <see cref="PedagogyConfig.StaleDaysThreshold"/> jours).
    /// </summary>
    private static IReadOnlyList<SkillStat> SelectTargets(IReadOnlyList<SkillStat> stats, DateTime reference)
    {
        var weakest = stats
            .OrderBy(s => s.AverageSuccessRate)
            .Take(PedagogyConfig.WeakestTargetCount)
            .ToList();

        var stale = stats
            .Where(s => !weakest.Contains(s) && s.LastPractice < reference.AddDays(-PedagogyConfig.StaleDaysThreshold))
            .OrderBy(s => s.LastPractice)
            .Take(1);

        return weakest.Concat(stale).ToList();
    }

    /// <summary>Répartit le temps restant entre les cibles, le reste allant à la première (la plus faible).</summary>
    private static IReadOnlyList<PlannedBlock> Distribute(int remaining, IReadOnlyList<SkillStat> targets)
    {
        var blocks = new List<PlannedBlock>(targets.Count);
        var perTarget = remaining / targets.Count;
        var remainder = remaining % targets.Count;

        for (var i = 0; i < targets.Count; i++)
        {
            var minutes = perTarget + (i == 0 ? remainder : 0);
            blocks.Add(new PlannedBlock(
                Activity: targets[i].Name,
                Minutes: minutes,
                Focus: DescribeFocus(targets[i])));
        }

        return blocks;
    }

    private static string DescribeFocus(SkillStat stat) => stat.AverageSuccessRate switch
    {
        < PedagogyConfig.TargetedWorkThreshold => "Travail ciblé des difficultés",
        < PedagogyConfig.LowSuccessThreshold => "Consolidation",
        _ => "Entretien et progression",
    };
}