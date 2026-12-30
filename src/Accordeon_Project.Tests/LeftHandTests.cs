namespace Accordeon_Project.Tests;

public class LeftHandTests
{
    [Fact]
    public void All_Comporte24Touches_12BoutonsFois2Sens()
    {
        Assert.Equal(24, LeftHand.All.Count);
        Assert.Equal(12, LeftHand.All.Select(k => k.Position.Button).Distinct().Count());
        Assert.Equal(2, LeftHand.All.Select(k => k.Position.Bellows).Distinct().Count());
    }

    [Fact]
    public void All_SepareBassesEtAccords()
    {
        Assert.Equal(12, LeftHand.All.Count(k => k.Bass));
        Assert.Equal(12, LeftHand.All.Count(k => !k.Bass));
    }

    [Theory]
    [InlineData(true, "Basse")]
    [InlineData(false, "Accord")]
    public void Kind_DecritLeType(bool bass, string attendu) =>
        Assert.All(LeftHand.All.Where(k => k.Bass == bass), k => Assert.Equal(attendu, k.Kind));

    [Fact]
    public void Accords_SontDistinguésDesBassesParLeMidi()
    {
        // Les accords reçoivent +100 au MIDI pour ne jamais confondre avec leur basse.
        Assert.All(LeftHand.All.Where(k => k.Bass), k => Assert.InRange(k.Position.Midi, 0, 99));
        Assert.All(LeftHand.All.Where(k => !k.Bass), k => Assert.InRange(k.Position.Midi, 100, 199));
    }

    [Fact]
    public void Positions_SontUniques() =>
        Assert.Equal(24, LeftHand.All.Select(k => (k.Position.Button, k.Position.Bellows)).Distinct().Count());

    [Fact]
    public void Noms_SontCohérentsAvecLeSens()
    {
        // Exemple relevé sur l'instrument : b♭/e♭ → Poussé = e♭, Tiré = b♭.
        var key = LeftHand.All.First(k => k.Position.Button == "MG b♭/e♭" && k.Position.Bellows == "Poussé");
        Assert.Equal("e♭", key.Name);
        Assert.False(key.Bass);

        // Même convention pour la paire basse : Tiré = B♭, Poussé = E♭.
        var basse = LeftHand.All.First(k => k.Position.Button == "MG B♭/E♭" && k.Position.Bellows == "Poussé");
        Assert.Equal("E♭", basse.Name);
        Assert.True(basse.Bass);

        var basseTiree = LeftHand.All.First(k => k.Position.Button == "MG B♭/E♭" && k.Position.Bellows == "Tiré");
        Assert.Equal("B♭", basseTiree.Name);
        Assert.True(basseTiree.Bass);
    }
}