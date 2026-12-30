namespace Accordeon_Project.Tests;

public class ProgressAndCoachTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), $"accordeon_progress_{Guid.NewGuid():N}");

    public ProgressAndCoachTests() => Directory.CreateDirectory(_directory);

    public void Dispose()
    {
        if (Directory.Exists(_directory)) Directory.Delete(_directory, recursive: true);
    }

    private string Fichier => Path.Combine(_directory, "progress.json");

    // --- Progress ---

    [Fact]
    public void RecordPuisRechargement_RestaurerLesStatistiques()
    {
        var note = new Position("La'", "Poussé", 69);
        var maintenant = new DateTime(2026, 5, 1, 10, 0, 0);

        var progress = new Progress(Fichier);
        progress.Record(Skill.Visuel, note, correct: true, seconds: 2.5, now: maintenant);

        var rechargé = new Progress(Fichier);
        var stat = rechargé.Get(Skill.Visuel, note);
        Assert.NotNull(stat);
        Assert.Equal(1, stat!.Attempts);
        Assert.Equal(1, stat.Correct);
        Assert.Equal(2.5, stat.Seconds, precision: 6);
    }

    [Fact]
    public void ReponseCorrecte_FaitAvancerLaBoiteSelonLePlanning()
    {
        var note = new Position("La'", "Poussé", 69);
        var maintenant = new DateTime(2026, 5, 1, 10, 0, 0);
        var progress = new Progress(Fichier);

        // Boîte 0 → 1 : Due = jour + Days[1] = 1 jour.
        progress.Record(Skill.Visuel, note, correct: true, seconds: 2, now: maintenant);
        Assert.Equal(1, progress.Get(Skill.Visuel, note)!.Box);
        Assert.Equal(maintenant.Date.AddDays(1), progress.Get(Skill.Visuel, note)!.Due);

        // Réponse trop tôt (avant Due) : la boîte ne bouge pas.
        progress.Record(Skill.Visuel, note, correct: true, seconds: 2, now: maintenant.AddHours(1));
        Assert.Equal(1, progress.Get(Skill.Visuel, note)!.Box);

        // Réponse à temps : boîte 1 → 2, Due = jour + Days[2] = 2 jours.
        var jour2 = maintenant.Date.AddDays(1).AddHours(9);
        progress.Record(Skill.Visuel, note, correct: true, seconds: 2, now: jour2);
        Assert.Equal(2, progress.Get(Skill.Visuel, note)!.Box);
        Assert.Equal(jour2.Date.AddDays(2), progress.Get(Skill.Visuel, note)!.Due);
    }

    [Fact]
    public void ReponseFausse_ReinitialiseLaBoiteEtDefinitDue()
    {
        var note = new Position("La'", "Poussé", 69);
        var maintenant = new DateTime(2026, 5, 1, 10, 0, 0);
        var progress = new Progress(Fichier);

        progress.Record(Skill.Visuel, note, correct: true, seconds: 2, now: maintenant);
        Assert.Equal(1, progress.Get(Skill.Visuel, note)!.Box);

        var plusTard = maintenant.AddDays(5);
        progress.Record(Skill.Visuel, note, correct: false, seconds: 0, now: plusTard);

        var stat = progress.Get(Skill.Visuel, note)!;
        Assert.Equal(0, stat.Box);
        Assert.Equal(0, stat.FastDays);
        Assert.Equal(plusTard, stat.Due);
        Assert.Equal(2, stat.Attempts); // une bonne + une fausse
        Assert.Equal(1, stat.Correct);
    }

    [Fact]
    public void ReponseRapide_CompteAuPlusUneFoisParJour()
    {
        var note = new Position("La'", "Poussé", 69);
        var jour = new DateTime(2026, 5, 1, 10, 0, 0);
        var progress = new Progress(Fichier);

        progress.Record(Skill.Visuel, note, correct: true, seconds: 2, now: jour);
        progress.Record(Skill.Visuel, note, correct: true, seconds: 1, now: jour.AddHours(1));
        Assert.Equal(1, progress.Get(Skill.Visuel, note)!.FastDays);

        progress.Record(Skill.Visuel, note, correct: true, seconds: 1, now: jour.AddDays(1));
        Assert.Equal(2, progress.Get(Skill.Visuel, note)!.FastDays);
    }

    [Fact]
    public void FichierCorrompu_CreeBackupIllisibleSansLever()
    {
        File.WriteAllText(Fichier, "{ ceci n'est pas du json");

        var progress = new Progress(Fichier); // ne doit pas lever

        Assert.Null(progress.Get(Skill.Visuel, new Position("La'", "Poussé", 69)));
        Assert.NotEmpty(Directory.GetFiles(_directory, "*.illisible"));
    }

    [Fact]
    public void Totals_ApresEnregistrements_SommeLesStatistiques()
    {
        var la = new Position("La'", "Poussé", 69);
        var si = new Position("Si'", "Poussé", 71);
        var maintenant = new DateTime(2026, 5, 1, 10, 0, 0);
        var progress = new Progress(Fichier);

        progress.Record(Skill.Visuel, la, correct: true, seconds: 2, now: maintenant);
        progress.Record(Skill.Visuel, si, correct: false, seconds: 0, now: maintenant);

        var (attempts, correct, mastered, seen) = progress.Totals();
        Assert.Equal(2, attempts);
        Assert.Equal(1, correct);
        Assert.Equal(0, mastered);
        Assert.Equal(2, seen);
    }

    [Fact]
    public void Pick_EviteLaNotePrecedente()
    {
        var boutons = new[]
        {
            new Position("La'", "Poussé", 69),
            new Position("Si'", "Poussé", 71),
            new Position("Do'", "Poussé", 72),
        };
        var progress = new Progress(Fichier);
        var random = new Random(42);
        var maintenant = new DateTime(2026, 5, 1, 10, 0, 0);

        for (int i = 0; i < 50; i++)
        {
            var choisi = progress.Pick(Skill.Visuel, boutons, previous: boutons[0], random, maintenant);
            Assert.NotEqual(69, choisi.Midi);
        }
    }

    [Fact]
    public void Pick_ToucheUnique_RetourneCetteMemeToucheMemeSiPrecedente()
    {
        var seule = new Position("La'", "Poussé", 69);
        var progress = new Progress(Fichier);

        var choisi = progress.Pick(Skill.Visuel, [seule], previous: seule, new Random(42), new DateTime(2026, 5, 1));
        Assert.Equal(69, choisi.Midi);
    }

    [Fact]
    public void Pick_PoolVide_AvecPrecedent_RetourneLePrecedent()
    {
        var seule = new Position("La'", "Poussé", 69);
        var progress = new Progress(Fichier);

        var choisi = progress.Pick(Skill.Visuel, [], previous: seule, new Random(42), new DateTime(2026, 5, 1));
        Assert.Equal(69, choisi.Midi);
    }

    [Fact]
    public void Pick_PoolVide_SansPrecedent_LeveArgumentException()
    {
        var progress = new Progress(Fichier);

        Assert.Throws<ArgumentException>(() =>
            progress.Pick(Skill.Visuel, [], previous: null, new Random(42), new DateTime(2026, 5, 1)));
    }

    // --- Coach ---

    [Fact]
    public void Course_ComporteNeufEtapesCouvrantTroisRangéesEtTroisNiveaux()
    {
        Assert.Equal(9, Coach.Course.Count);
        Assert.Equal([0, 0, 1, 1, 2, 2, 0, 1, 2], Coach.Course.Select(s => s.Row));
        Assert.Equal(3, Coach.Course.Select(s => s.Skill).Distinct().Count());
    }

    [Fact]
    public void Row_DecoupeLeClavierParNombreDApostrophes()
    {
        var rangée0 = Coach.Row(0);
        var rangée1 = Coach.Row(1);
        var rangée2 = Coach.Row(2);

        Assert.Equal(22, rangée0.Count);
        Assert.Equal(20, rangée1.Count);
        Assert.Equal(18, rangée2.Count);
        Assert.Equal(60, rangée0.Count + rangée1.Count + rangée2.Count);
        Assert.All(rangée0, k => Assert.Equal(0, k.Button.Count(c => c == '\'')));
        Assert.All(rangée1, k => Assert.Equal(1, k.Button.Count(c => c == '\'')));
        Assert.All(rangée2, k => Assert.Equal(2, k.Button.Count(c => c == '\'')));
    }

    [Fact]
    public void Count_NouveauProgress_RienNestMaitrise()
    {
        var progress = new Progress(Fichier);
        var étape = Coach.Course[0]; // Visuel, rangée 0

        var (mastered, total) = Coach.Count(progress, étape);
        Assert.Equal(0, mastered);
        Assert.True(total > 0);
        Assert.False(Coach.Done(progress, étape));
    }

    [Fact]
    public void Done_ApresMaitriseComplete_DeveloppeLetape()
    {
        var progress = new Progress(Fichier);
        var maintenant = new DateTime(2026, 5, 1, 10, 0, 0);

        // Maîtrise (boîte ≥ 3) de tous les boutons de la rangée 0 en mode Visuel.
        foreach (var bouton in Coach.Row(0))
        {
            for (int jour = 0; jour < 3; jour++)
                progress.Record(Skill.Visuel, bouton, correct: true, seconds: 2,
                    now: maintenant.AddDays(jour * 3));
        }

        var étape = Coach.Course[0];
        var (mastered, total) = Coach.Count(progress, étape);
        Assert.Equal(total, mastered);
        Assert.True(Coach.Done(progress, étape));
    }

    [Fact]
    public void Today_SansHistorique_ProposeLaPremiereEtape()
    {
        var progress = new Progress(Fichier);
        var conseil = Coach.Today(progress, new DateTime(2026, 5, 1, 10, 0, 0));

        Assert.Equal("Découvrir la rangée extérieure", conseil.Title);
        Assert.Equal(Skill.Visuel, conseil.Skill);
        Assert.False(conseil.Left);
        Assert.Null(conseil.Keys);
    }

    [Fact]
    public void Explain_OctaveDifferent_LeSignale()
    {
        var attendu = new Position("La'", "Poussé", 69);
        var explanation = Coach.Explain(attendu, heard: 81); // La, une octave au-dessus

        Assert.Contains("octave", explanation);
        Assert.Contains("Il fallait", explanation);
    }

    [Fact]
    public void ReviewKeys_InclutLaToucheChoisie_EtAjouteUneVoisineDeMemereSoufflet()
    {
        var la = new Position("La'", "Poussé", 69);
        var si = new Position("Si'", "Poussé", 71);
        var choisi = new Position("Do'", "Poussé", 72); // absent de la main : cas du garde-fou
        var progress = new Progress(Fichier);

        var cles = Coach.ReviewKeys(progress, [la, si], new Weak(Skill.Visuel, choisi, 0, 1));

        Assert.Contains(choisi, cles);
        Assert.Equal(2, cles.Select(k => k.Midi).Distinct().Count());
        Assert.Contains(la, cles); // voisine même souffle ajoutée car moins de 2 notes distinctes
    }

    [Fact]
    public void ReviewKeys_InclutLesNotesFaiblesNonMaitrisees()
    {
        var la = new Position("La'", "Poussé", 69);
        var si = new Position("Si'", "Poussé", 71);
        var progress = new Progress(Fichier);
        var maintenant = new DateTime(2026, 5, 1, 10, 0, 0);

        // La' ratée (boîte 0, aucune bonne réponse) ; Si' jamais travaillée.
        progress.Record(Skill.Visuel, la, correct: false, seconds: 0, now: maintenant);

        var faibles = progress.Weakest([la, si], 20);
        Assert.Single(faibles);
        Assert.Equal(69, faibles[0].Position.Midi);

        var cles = Coach.ReviewKeys(progress, [la, si], faibles[0]);
        Assert.Contains(la, cles);
        Assert.Contains(si, cles); // voisine ajoutée par le garde-fou
    }
}