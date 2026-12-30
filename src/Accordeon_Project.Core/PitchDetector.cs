namespace Accordeon_Project.Core;

public readonly record struct Pitch(double Hz, double Clarity);

/// <summary>Détection de la fondamentale par la méthode MPM (McLeod et Wyvill).</summary>
public static class PitchDetector
{
    public const double MinHz = 80, MaxHz = 2000;

    public static Pitch? Detect(ReadOnlySpan<float> x, int sampleRate)
    {
        int maxLag = Math.Min((int)(sampleRate / MinHz) + 2, x.Length / 2);
        var nsdf = new double[maxLag];
        for (int lag = 0; lag < maxLag; lag++)
        {
            double cross = 0, energy = 0;
            for (int i = 0; i + lag < x.Length; i++)
            {
                double a = x[i], b = x[i + lag];
                cross += a * b;
                energy += a * a + b * b;
            }
            nsdf[lag] = energy > 0 ? 2 * cross / energy : 0;
        }

        // Un maximum par lobe positif, en ignorant le lobe initial autour du décalage nul.
        var peaks = new List<int>();
        int pos = 1;
        while (pos < maxLag && nsdf[pos] > 0) pos++;
        while (pos < maxLag)
        {
            while (pos < maxLag && nsdf[pos] <= 0) pos++;
            int best = -1;
            while (pos < maxLag && nsdf[pos] > 0)
            {
                if (best < 0 || nsdf[pos] > nsdf[best]) best = pos;
                pos++;
            }
            if (best > 0 && best < maxLag - 1) peaks.Add(best);
        }
        if (peaks.Count == 0) return null;

        double highest = peaks.Max(p => nsdf[p]);
        int chosen = peaks.First(p => nsdf[p] >= 0.9 * highest);

        double l = nsdf[chosen - 1], c = nsdf[chosen], r = nsdf[chosen + 1];
        double denom = l - 2 * c + r;
        double shift = denom == 0 ? 0 : 0.5 * (l - r) / denom;
        double hz = sampleRate / (chosen + shift);
        return hz is >= MinHz and <= MaxHz ? new Pitch(hz, c) : null;
    }
}
