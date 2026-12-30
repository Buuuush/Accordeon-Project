namespace Accordeon_Project.Core;

/// <summary>Statistiques de pratique pour une activité ou un morceau (regroupé par <see cref="Session.Label"/>).</summary>
public sealed record SkillStat(string Name, int SessionCount, double AverageSuccessRate, DateTime LastPractice);

/// <summary>Analyse les séances du journal pour dégager les points faibles.</summary>
public sealed class SkillsAnalyzer
{
    /// <summary>
    /// Regroupe les séances par libellé et calcule, pour chacun :
    /// le nombre de séances, le taux de réussite moyen (Score/Total pondéré par séance)
    /// et la date de dernière pratique. Trié du taux le plus faible au plus élevé,
    /// afin d'identifier facilement les points faibles.
    /// </summary>
    public IReadOnlyList<SkillStat> Analyze(IEnumerable<Session> sessions)
    {
        ArgumentNullException.ThrowIfNull(sessions);

        return sessions
            .GroupBy(s => s.Label)
            .Select(g => new SkillStat(
                Name: g.Key,
                SessionCount: g.Count(),
                AverageSuccessRate: g.Average(s => s.Total > 0 ? (double)s.Score / s.Total : 0),
                LastPractice: g.Max(s => s.Date)))
            .OrderBy(stat => stat.AverageSuccessRate)
            .ToList();
    }

    /// <summary>Point faible principal : l'activité au taux de réussite le plus bas (ou null si aucune séance).</summary>
    public static SkillStat? Weakest(IEnumerable<Session> sessions) =>
        new SkillsAnalyzer().Analyze(sessions).FirstOrDefault();
}