using Accordeon_Project.Core;

namespace Accordeon_Project.Tests;

public class SessionStateTests
{
    [Fact]
    public void Nouveau_Statut_DebuteALaPremiereActivite()
    {
        var session = SessionState.Standard20();

        Assert.Equal(0, session.Index);
        Assert.False(session.Finished);
        Assert.Empty(session.Scores);
        Assert.Equal(ActivityKind.Échauffement, session.Current!.Kind);
    }

    [Fact]
    public void Advance_ProgresseEtRenvoieLActiviteSuivante()
    {
        var session = SessionState.Standard20();

        var suivante = session.Advance();

        Assert.Equal(1, session.Index);
        Assert.Equal(ActivityKind.Oreille, suivante!.Kind);
        Assert.Equal(ActivityKind.Oreille, session.Current!.Kind);
    }

    [Fact]
    public void Advance_AuDelaDeLaDerniereActivite_FinEtNull()
    {
        var session = SessionState.Quick15();

        for (var i = 0; i < 3; i++)
            Assert.NotNull(session.Advance());

        Assert.Null(session.Advance());
        Assert.True(session.Finished);
        Assert.Null(session.Current);
    }

    [Fact]
    public void Record_CumuleLesScoresParNature()
    {
        var session = SessionState.Quick15();

        session.Record(ActivityKind.Réflexes, 3, 5);
        session.Record(ActivityKind.Réflexes, 2, 5);

        Assert.Equal((5, 10), session.Scores[ActivityKind.Réflexes]);
        Assert.Single(session.Scores);
    }

    [Fact]
    public void Bilan_SansScore_DecritUneSeanceArreee() =>
        Assert.Equal("Séance arrêtée. Aucune réponse donnée.", SessionState.Quick15().Bilan());

    [Fact]
    public void Bilan_AvecScores_ListeLesNaturesDecrites()
    {
        var session = SessionState.Standard20();
        session.Record(ActivityKind.Échauffement, 2, 3);
        session.Record(ActivityKind.Oreille, 4, 5);

        Assert.Equal("Séance standard (20 min) — Échauffement : 2/3 juste(s) ; À l’oreille : 4/5 juste(s).",
            session.Bilan());
    }

    [Theory]
    [InlineData(15, 4)]
    [InlineData(20, 5)]
    [InlineData(30, 5)]
    public void Fabriques_RespectentLaDureeEtLeNombreDActivites(int minutes, int nbActivites)
    {
        var session = minutes switch
        {
            15 => SessionState.Quick15(),
            20 => SessionState.Standard20(),
            _ => SessionState.Full30(),
        };

        Assert.Equal(minutes, session.Plan.DurationMinutes);
        Assert.Equal(nbActivites, session.Plan.Activities.Count);
        Assert.Equal(minutes, session.Plan.Activities.Sum(a => a.Minutes));
        Assert.All(session.Plan.Activities, a => Assert.False(string.IsNullOrWhiteSpace(a.Goal)));
    }

    [Fact]
    public void Fabriques_TerminentToujoursParLeBilan()
    {
        Assert.Equal(ActivityKind.Bilan, SessionState.Quick15().Plan.Activities[^1].Kind);
        Assert.Equal(ActivityKind.Bilan, SessionState.Standard20().Plan.Activities[^1].Kind);
        Assert.Equal(ActivityKind.Bilan, SessionState.Full30().Plan.Activities[^1].Kind);
    }
}