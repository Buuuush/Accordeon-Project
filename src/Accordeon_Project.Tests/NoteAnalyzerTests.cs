namespace Accordeon_Project.Tests;

public class NoteAnalyzerTests
{
    private static float[] Reed(float hz, int rate, int detuneCents, int seed)
    {
        var random = new Random(seed);
        var output = new float[rate];
        double[] harmoniques = [0.4, 1, 0.6, 0.35, 0.2];
        for (int i = 0; i < rate; i++)
        {
            double t = (double)i / rate;
            double v = 0;
            foreach (double a in harmoniques)
            {
                double cents = detuneCents * random.NextDouble() * 2 - detuneCents;
                v += a * Math.Sin(2 * Math.PI * hz * Math.Pow(2, cents / 1200) * t);
            }
            output[i] = (float)(v * 0.08);
        }
        return output;
    }

    [Fact]
    public void Rms_SilenceDonneZero() =>
        Assert.Equal(0, NoteAnalyzer.Rms(new float[100]));

    [Fact]
    public void Rms_SignalConstantDonneAmplitude()
    {
        Assert.Equal(1f, NoteAnalyzer.Rms(Enumerable.Repeat(1f, 100).ToArray()), 5);
        Assert.Equal(0.5f, NoteAnalyzer.Rms(Enumerable.Repeat(0.5f, 100).ToArray()), 5);
    }

    [Fact]
    public void HighPass_ConservaLaLongueur()
    {
        var x = Enumerable.Range(0, 4800).Select(i => (float)Math.Sin(2 * Math.PI * 440 * i / 48000)).ToArray();
        var y = NoteAnalyzer.HighPass(x, 48000, 70);
        Assert.Equal(x.Length, y.Length);
    }

    [Fact]
    public void Analyze_ReconnaitUnLa4Synthetise()
    {
        var reed = Reed(440, 48000, 8, seed: 1);
        var analyse = NoteAnalyzer.Analyze(reed, 48000);

        Assert.NotNull(analyse);
        Assert.Equal(69, analyse!.Midi);
        Assert.True(analyse.Clarity >= NoteAnalyzer.MinClarity, $"clarté {analyse.Clarity} < {NoteAnalyzer.MinClarity}");
        Assert.InRange(analyse.Hz, 435, 445);
        Assert.True(analyse.Frames > 0);
    }

    [Fact]
    public void Analyze_SilenceRetourneNull() =>
        Assert.Null(NoteAnalyzer.Analyze(new float[48000], 48000));

    [Fact]
    public void Analyze_BruitRetourneNull()
    {
        var random = new Random(42);
        var bruit = new float[48000];
        for (int i = 0; i < bruit.Length; i++)
            bruit[i] = (float)(random.NextDouble() * 2 - 1) * 0.2f;
        Assert.Null(NoteAnalyzer.Analyze(bruit, 48000, threshold: 0.002));
    }

    [Theory]
    [InlineData(44100)]
    [InlineData(48000)]
    public void Analyze_FonctionneAuxDeuxTauxCourants(int rate)
    {
        var reed = Reed(440, rate, 8, seed: 2);
        var analyse = NoteAnalyzer.Analyze(reed, rate);
        Assert.NotNull(analyse);
        Assert.Equal(69, analyse!.Midi);
    }
}