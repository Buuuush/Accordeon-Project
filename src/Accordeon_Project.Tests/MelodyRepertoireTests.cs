namespace Accordeon_Project.Tests;

public class MelodyRepertoireTests
{
    public static TheoryData<string, string, int, int> Partitions => new()
    {
        { "hanter-dro-languidic-theme-a.json", "Hanter-dro da Languidic (thème A)", 160, 12 },
        { "hanter-dro-languidic-complet.json", "Hanter-dro da Languidic (complet)", 160, 24 },
        { "valse-a-ollu-theme-a.json", "Valse à Ollu (thème A)", 100, 8 },
        { "valse-a-ollu-complet.json", "Valse à Ollu (complet)", 100, 16 },
    };

    [Theory]
    [MemberData(nameof(Partitions))]
    public void FromResource_ChargeUnePartitionEmbarquee(string fichier, string titreAttendu, int tempoAttendu, int mesuresAttendues)
    {
        var melodie = Melody.FromResource(fichier);

        Assert.Equal(titreAttendu, melodie.Title);
        Assert.Equal(tempoAttendu, melodie.TempoBpm);
        Assert.NotEmpty(melodie.Notes);
        Assert.Equal(mesuresAttendues, melodie.MeasureCount);
    }

    [Fact]
    public void HanterDroLanguidicThemeA_ChargeDepuisRessource()
    {
        var melodie = Melody.HanterDroLanguidicThemeA();

        Assert.Equal("Hanter-dro da Languidic (thème A)", melodie.Title);
        Assert.Equal(12, melodie.MeasureCount);
        Assert.All(melodie.Notes, n => Assert.NotNull(n.Position));
    }

    [Fact]
    public void HanterDroLanguidicComplet_ContientLeThemeB()
    {
        var melodie = Melody.HanterDroLanguidicComplet();

        Assert.Equal(24, melodie.MeasureCount);
        Assert.Contains(13, melodie.MeasureNumbers);
        Assert.Contains(24, melodie.MeasureNumbers);
    }

    [Fact]
    public void ValseAOlluThemeA_ChargeDepuisRessource()
    {
        var melodie = Melody.ValseAOlluThemeA();

        Assert.Equal("Valse à Ollu (thème A)", melodie.Title);
        Assert.Equal(100, melodie.TempoBpm);
        Assert.Equal(8, melodie.MeasureCount);
    }

    [Fact]
    public void ValseAOlluComplet_ContientLeThemeB()
    {
        var melodie = Melody.ValseAOlluComplet();

        Assert.Equal(16, melodie.MeasureCount);
        Assert.Contains(9, melodie.MeasureNumbers);
        Assert.Contains(16, melodie.MeasureNumbers);
    }

    [Fact]
    public void FromResource_RessourceInconnue_LeveFileNotFoundException() =>
        Assert.Throws<FileNotFoundException>(() => Melody.FromResource("partition-inexistante.json"));
}