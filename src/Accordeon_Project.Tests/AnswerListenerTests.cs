namespace Accordeon_Project.Tests;

public class AnswerListenerTests
{
    private static float[] Reed(float hz, int rate, int detuneCents, int seed)
    {
        var random = new Random(seed);
        var output = new float[rate];
        double[] harmoniques = [0.4, 1, 0.6, 0.35, 0.2];
        // La modulation de fréquence s'intègre en phase : on accumule la phase par
        // échantillon. Multiplier hz·2^(cents/1200) par le temps absolu t ferait
        // dériver la phase de 2π·f·t·δ, ce qui détruit la cohérence NSDF (clarté)
        // d'autant plus vite que la note est haute.
        var phase = new double[harmoniques.Length];
        for (int i = 0; i < rate; i++)
        {
            double v = 0;
            for (int h = 0; h < harmoniques.Length; h++)
            {
                double cents = detuneCents * random.NextDouble() * 2 - detuneCents;
                phase[h] += 2 * Math.PI * hz * Math.Pow(2, cents / 1200) / rate;
                v += harmoniques[h] * Math.Sin(phase[h]);
            }
            output[i] = (float)(v * 0.08);
        }
        return output;
    }

    [Fact]
    public void SilenceNeDeclencheJamais()
    {
        var listener = new AnswerListener(48000, 0.005);
        for (int i = 0; i < 10; i++)
        {
            Assert.Null(listener.Push(new float[4800]));
            Assert.False(listener.Started);
        }
    }

    [Theory]
    [InlineData(47)]  // Si2
    [InlineData(60)]  // Do4
    [InlineData(69)]  // La4
    [InlineData(88)]  // Mi6
    public void SonLoudReconnuApresStabilisation(int midi)
    {
        var rate = 48000;
        var listener = new AnswerListener(rate, 0.005);
        // 0,15 s de silence d'amorçage puis une note tenue sur ~1,5 s, découpée en blocs de 0,1 s.
        var signal = new List<float>(new float[9600]);
        signal.AddRange(Reed((float)Note.Frequency(midi), rate, 8, seed: midi));
        signal.AddRange(Reed((float)Note.Frequency(midi), rate, 8, seed: midi));

        Analysis? resultat = null;
        int premierNonNull = -1;
        for (int i = 0; i < signal.Count / 4800; i++)
        {
            var bloc = signal.Skip(i * 4800).Take(4800).ToArray();
            var analyse = listener.Push(bloc);
            if (analyse is not null && premierNonNull < 0)
            {
                premierNonNull = i;
                resultat = analyse;
            }
        }

        Assert.True(premierNonNull >= 0, "aucune analyse stable retournée");
        Assert.True(listener.Started);
        Assert.Equal(midi, resultat!.Midi);
        // La stabilité exige des résultats répétés : la détection ne peut pas venir trop tôt.
        Assert.True(premierNonNull >= 3, $"résultat trop tôt (bloc {premierNonNull}) : pas de stabilisation");
    }

    [Fact]
    public void SilenceLongApresSonRemetLEcouteAZero()
    {
        var rate = 48000;
        var listener = new AnswerListener(rate, 0.005);
        var loud = Reed(440, rate, 8, seed: 7);

        // Amorcer l'écoute.
        listener.Push(new float[9600]);
        for (int i = 0; i < 6; i++)
            listener.Push(loud.Skip(i * 4800).Take(4800).ToArray());
        Assert.True(listener.Started);

        // Silence prolongé (> 0,25 s) : réinitialisation.
        Assert.Null(listener.Push(new float[rate / 2]));
        Assert.False(listener.Started);
    }
}