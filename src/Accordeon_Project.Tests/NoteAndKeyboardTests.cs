namespace Accordeon_Project.Tests;

public class NoteAndKeyboardTests
{
    [Theory]
    [InlineData("Do4", 60)]
    [InlineData("La4", 69)]
    [InlineData("Si2", 47)]
    [InlineData("Do#4", 61)]
    [InlineData("Mib4", 63)]
    [InlineData("Ré3", 50)]
    public void Parse_ConvertitUneNoteEnMidi(string note, int attendu) =>
        Assert.Equal(attendu, Note.Parse(note));

    [Theory]
    [InlineData(60, "Do4")]
    [InlineData(69, "La4")]
    [InlineData(47, "Si2")]
    public void Name_ReconstruitLeNomDepuisLeMidi(int midi, string attendu) =>
        Assert.Equal(attendu, Note.Name(midi));

    [Fact]
    public void Parse_PuisName_FaitAllerRetour()
    {
        foreach (string nom in new[] { "Do4", "Si2", "Fa#3", "Sib5", "Sol#4" })
            Assert.Equal(nom, Note.Name(Note.Parse(nom)));
    }

    [Fact]
    public void Frequency_La4Est440Hz() =>
        Assert.Equal(440, Note.Frequency(Note.Parse("La4")), 9);

    [Theory]
    [InlineData(60, -9)]  // Do4 : 9 demi-tons sous La4 → 440 / 2^(9/12) ≈ 261,63 Hz
    [InlineData(81, 12)]  // La5 : une octave au-dessus → 440 × 2 = 880 Hz
    public void Frequency_DoublesEtDemiOctaves(int midi, int demiTons) =>
        Assert.Equal(Note.Frequency(69) * Math.Pow(2, demiTons / 12.0), Note.Frequency(midi), 9);

    [Fact]
    public void Frequency_RespecteUnAutreDiapason() =>
        Assert.Equal(442, Note.Frequency(69, 442), 9);

    [Fact]
    public void Nearest_TrouveLaNoteEtLesCents()
    {
        var (midi, cents) = Note.Nearest(440);
        Assert.Equal(69, midi);
        Assert.Equal(0, cents, 6);

        // Un quart de ton au-dessus de La4.
        var (midi2, cents2) = Note.Nearest(440 * Math.Pow(2, 0.25 / 12));
        Assert.Equal(69, midi2);
        Assert.Equal(25, cents2, 0);
    }

    [Fact]
    public void Nearest_AllerRetourAvecFrequency()
    {
        foreach (int midi in new[] { 40, 60, 69, 84, 96 })
        {
            var (retour, cents) = Note.Nearest(Note.Frequency(midi));
            Assert.Equal(midi, retour);
            Assert.Equal(0, cents, 6);
        }
    }

    [Theory]
    [InlineData("Xy4")]
    [InlineData("La")]
    [InlineData("")]
    public void Parse_TexteInconnuLeveFormatException(string texte) =>
        Assert.Throws<FormatException>(() => Note.Parse(texte));

    [Fact]
    public void RightHand_Comporte60Positions() =>
        Assert.Equal(60, Keyboard.RightHand.Count);

    [Fact]
    public void RightHand_Comporte38NotesDistinctes() =>
        Assert.Equal(38, Keyboard.RightHand.Select(k => k.Midi).Distinct().Count());

    [Theory]
    [InlineData(0, 22)] // rangée sans apostrophe : Poussé + Tiré
    [InlineData(1, 20)] // rangée '
    [InlineData(2, 18)] // rangée ''
    public void RightHand_RepartitParRangtee(int rangée, int attendu) =>
        Assert.Equal(attendu, Keyboard.RightHand.Count(k => k.Button.Count(c => c == '\'') == rangée));

    [Fact]
    public void RightHand_ChaquePositionADeuxSensDeSoufflet() =>
        Assert.Equal(2, Keyboard.RightHand.Select(k => k.Bellows).Distinct().Count());

    [Fact]
    public void RightHand_BoutonsUniquesParRangéeEtSoufflet()
    {
        var groupes = Keyboard.RightHand
            .GroupBy(k => (k.Button, k.Bellows))
            .ToList();
        Assert.All(groupes, g => Assert.Single(g)); // chaque bouton ne joue qu'une note par sens
    }

    [Theory]
    [InlineData("1", 0)]
    [InlineData("5", 0)]
    [InlineData("1'", 1)]
    [InlineData("9'", 1)]
    [InlineData("1''", 2)]
    [InlineData("9''", 2)]
    public void RowOf_DetecteLaRangéeDepuisLeBouton(string bouton, int attendu) =>
        Assert.Equal(attendu, Keyboard.RowOf(new Position(bouton, "Poussé", 60)));

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void RightHandRow_FiltreCorrectementParRangée(int rangée)
    {
        var positions = Keyboard.RightHandRow(rangée);
        Assert.NotEmpty(positions);
        Assert.All(positions, p => Assert.Equal(rangée, Keyboard.RowOf(p)));
    }

    [Fact]
    public void RightHandRow_RangéeExtérieureContient1À11()
    {
        var rangée = Keyboard.RightHandRow(0);
        var boutons = rangée.Select(p => p.Button).Distinct().OrderBy(b => int.Parse(b)).ToList();
        Assert.Equal(11, boutons.Count);
        Assert.Equal("1", boutons.First());
        Assert.Equal("11", boutons.Last());
    }

    [Fact]
    public void RightHandRow_RangéeIntérieureContient1À9AvecDeuxApostrophes()
    {
        var rangée = Keyboard.RightHandRow(2);
        var boutons = rangée.Select(p => p.Button).Distinct().OrderBy(b => int.Parse(b.TrimEnd('\''))).ToList();
        Assert.Equal(9, boutons.Count);
        Assert.All(boutons, b => Assert.EndsWith("''", b));
        Assert.Equal("1''", boutons.First());
        Assert.Equal("9''", boutons.Last());
    }

    [Fact]
    public void RightHandRow_RangéeExtérieurePousséNotesExactes()
    {
        var positions = Keyboard.RightHandRow(0).Where(p => p.Bellows == "Poussé").ToList();
        var notes = positions.Select(p => Note.Name(p.Midi)).ToList();
        Assert.Equal(
            new[] { "Si2", "Ré3", "Sol3", "Si3", "Ré4", "Sol4", "Si4", "Ré5", "Sol5", "Si5", "Ré6" },
            notes);
    }

    [Fact]
    public void RightHandRow_RangéeExtérieureTiréNotesExactes()
    {
        var positions = Keyboard.RightHandRow(0).Where(p => p.Bellows == "Tiré").ToList();
        var notes = positions.Select(p => Note.Name(p.Midi)).ToList();
        Assert.Equal(
            new[] { "Mi3", "Fa#3", "La3", "Do4", "Mi4", "Fa#4", "La4", "Do5", "Mi5", "Fa#5", "La5" },
            notes);
    }

    [Fact]
    public void RightHandRow_RangéeIntérieurePousséNotesExactes()
    {
        var positions = Keyboard.RightHandRow(2).Where(p => p.Bellows == "Poussé").ToList();
        var notes = positions.Select(p => Note.Name(p.Midi)).ToList();
        Assert.Equal(
            new[] { "Sol#3", "La3", "Mib4", "Sol#4", "La4", "Mib5", "Sol#5", "La5", "Mib6" },
            notes);
    }

    [Fact]
    public void RightHandRow_RangéeIntérieureTiréNotesExactes()
    {
        var positions = Keyboard.RightHandRow(2).Where(p => p.Bellows == "Tiré").ToList();
        var notes = positions.Select(p => Note.Name(p.Midi)).ToList();
        Assert.Equal(
            new[] { "Sib3", "Do#4", "Sol4", "Sol#4", "Sib4", "Do#5", "Sol5", "Sol#5", "Sib5" },
            notes);
    }
}