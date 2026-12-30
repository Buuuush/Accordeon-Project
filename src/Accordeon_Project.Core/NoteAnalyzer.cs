namespace Accordeon_Project.Core;

public sealed record Analysis(double Hz, int Midi, double Cents, double Clarity, int Frames);

/// <summary>Analyse une note tenue : filtre passe-haut, fenêtres successives, médiane.</summary>
public static class NoteAnalyzer
{
    public const double MinClarity = 0.6;

    public static double Rms(ReadOnlySpan<float> x)
    {
        double sum = 0;
        foreach (float v in x) sum += v * v;
        return x.Length == 0 ? 0 : Math.Sqrt(sum / x.Length);
    }

    /// <summary>Passe-haut du second ordre à 70 Hz (ronflement, chocs sur la table).</summary>
    public static float[] HighPass(ReadOnlySpan<float> x, int sampleRate, double cutoff = 70)
    {
        double w = 2 * Math.PI * cutoff / sampleRate, cos = Math.Cos(w), alpha = Math.Sin(w) / Math.Sqrt(2);
        double a0 = 1 + alpha, b0 = (1 + cos) / 2 / a0, b1 = -(1 + cos) / a0, a1 = -2 * cos / a0, a2 = (1 - alpha) / a0;
        var y = new float[x.Length];
        double x1 = 0, x2 = 0, y1 = 0, y2 = 0;
        for (int i = 0; i < x.Length; i++)
        {
            double v = b0 * x[i] + b1 * x1 + b0 * x2 - a1 * y1 - a2 * y2;
            x2 = x1; x1 = x[i]; y2 = y1; y1 = v;
            y[i] = (float)v;
        }
        return y;
    }

    public static Analysis? Analyze(float[] samples, int sampleRate, double threshold = 0.002, double a4 = 440)
    {
        var x = HighPass(samples, sampleRate);
        int hop = sampleRate / 50;
        var found = new List<Pitch>();
        
        // Deux passes : première avec fenêtre courte pour détecter la fréquence,
        // puis re-analyse avec fenêtre adaptée pour les hautes fréquences.
        int shortWindow = (int)(sampleRate * 0.085);
        int longWindow = (int)(sampleRate * 0.15);
        
        // Première passe : fenêtre courte pour identifier la zone.
        for (int start = 0; start + shortWindow <= x.Length; start += hop)
        {
            var frame = x.AsSpan(start, shortWindow);
            if (Rms(frame) < threshold) continue;
            if (PitchDetector.Detect(frame, sampleRate) is { } p && p.Clarity >= MinClarity) found.Add(p);
        }
        
        // Si peu de détections, re-tenter avec fenêtre longue.
        if (found.Count < 5)
        {
            found.Clear();
            for (int start = 0; start + longWindow <= x.Length; start += hop)
            {
                var frame = x.AsSpan(start, longWindow);
                if (Rms(frame) < threshold) continue;
                if (PitchDetector.Detect(frame, sampleRate) is { } p && p.Clarity >= MinClarity) found.Add(p);
            }
        }
        
        if (found.Count < 5) return null;

        // Il faut qu'une même note domine : sinon le résultat est jugé instable.
        var group = found.GroupBy(p => Note.Nearest(p.Hz, a4).Midi).MaxBy(g => g.Count())!;
        if (group.Count() < found.Count * 0.6) return null;

        var sorted = group.OrderBy(p => p.Hz).ToList();
        double hz = sorted[sorted.Count / 2].Hz;
        var (midi, cents) = Note.Nearest(hz, a4);
        return new Analysis(hz, midi, cents, group.Average(p => p.Clarity), group.Count());
    }
}
