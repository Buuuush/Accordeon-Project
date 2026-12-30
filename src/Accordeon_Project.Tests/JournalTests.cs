namespace Accordeon_Project.Tests;

public class JournalTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), $"accordeon_journal_{Guid.NewGuid():N}");

    public JournalTests() => Directory.CreateDirectory(_directory);

    public void Dispose()
    {
        if (Directory.Exists(_directory)) Directory.Delete(_directory, recursive: true);
    }

    private string Fichier => Path.Combine(_directory, "journal.json");

    [Fact]
    public void AddPuisRechargement_RestaurerLaMemoire()
    {
        var session = new Session(new DateTime(2026, 5, 1, 10, 0, 0), "Séance test", 3, 5);
        var journal = new Journal(Fichier);
        journal.Add(session);

        var rechargé = new Journal(Fichier);
        var récent = rechargé.Recent(10).ToList();
        Assert.Contains(récent, s => s.Label == "Séance test");
        Assert.Equal(3, récent[0].Score);
    }

    [Fact]
    public void CountAnswer_CompteLesReponsesParJour()
    {
        var journal = new Journal(Fichier);
        var jour = new DateTime(2026, 5, 1, 10, 0, 0);
        journal.CountAnswer(jour);
        journal.CountAnswer(jour);

        var rechargé = new Journal(Fichier);
        Assert.Equal(2, rechargé.Answers(jour));
        Assert.Equal(0, rechargé.Answers(jour.AddDays(1)));
    }

    [Fact]
    public void ActiveDays_CompteLesJoursAvecAuMoinsUneReponse()
    {
        var journal = new Journal(Fichier);
        var maintenant = new DateTime(2026, 5, 10, 12, 0, 0);
        journal.CountAnswer(maintenant);
        journal.CountAnswer(maintenant.AddDays(-1));
        journal.CountAnswer(maintenant.AddDays(-3));

        var rechargé = new Journal(Fichier);
        Assert.Equal(3, rechargé.ActiveDays(maintenant));
        Assert.Equal(2, rechargé.ActiveDays(maintenant, days: 2));
    }

    [Fact]
    public void Recent_RetourneLesNCinqDernieresEnOrdreInverse()
    {
        var journal = new Journal(Fichier);
        for (int i = 1; i <= 5; i++)
            journal.Add(new Session(new DateTime(2026, 5, i, 10, 0, 0), $"S{i}", 1, 1));

        var rechargé = new Journal(Fichier);
        var récent = rechargé.Recent(3).ToList();
        Assert.Equal(3, récent.Count);
        Assert.Equal("S5", récent[0].Label);
        Assert.Equal("S4", récent[1].Label);
        Assert.Equal("S3", récent[2].Label);
    }

    [Fact]
    public void FichierCorrompu_SauvegardeBackupIllisibleSansLever()
    {
        File.WriteAllText(Fichier, "{ ceci n'est pas du json");

        var journal = new Journal(Fichier); // ne doit pas lever

        Assert.Empty(journal.Recent(10));
        var backups = Directory.GetFiles(_directory, "*.illisible");
        Assert.NotEmpty(backups);
        // Vérifier que le nom du backup contient un horodatage de 14 chiffres (yyyyMMddHHmmss)
        var backupName = Path.GetFileName(backups[0]);
        Assert.Matches(@"\.\d{14}\.illisible$", backupName);
    }

    [Fact]
    public void Save_AucunFichierTmpResiduelEtJsonIntact()
    {
        var journal = new Journal(Fichier);
        journal.Add(new Session(new DateTime(2026, 5, 1, 10, 0, 0), "Test atomicité", 5, 5));

        // Aucun fichier .tmp résiduel après Save()
        Assert.Empty(Directory.GetFiles(_directory, "*.tmp"));

        // Le JSON relu est intact
        var rechargé = new Journal(Fichier);
        var récent = rechargé.Recent(10).ToList();
        Assert.Contains(récent, s => s.Label == "Test atomicité");
    }
}