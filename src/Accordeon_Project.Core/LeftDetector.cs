using System.Numerics;
namespace Accordeon_Project.Core;

/// <summary>Son de main gauche : basse ou accord (sans tierce), et sa note de 0 (Do) à 11 (Si).</summary>
public readonly record struct LeftSound(bool Bass, int PitchClass);

public static class LeftDetector
{
    const int Size = 1 << 16;

    public static LeftSound? Detect(float[] samples, int rate, double threshold = 0.002)
    {
        var x = NoteAnalyzer.HighPass(samples, rate, 50);
        if (NoteAnalyzer.Rms(x) < threshold) return null;
        var data = new Complex[Size];
        int n = Math.Min(x.Length, Size);
        for (int i = 0; i < n; i++) data[i] = x[i] * (0.5 - 0.5 * Math.Cos(2 * Math.PI * i / n));
        Fft(data);

        double step = (double)rate / Size;
        int from = (int)(55 / step), to = (int)(1000 / step), near = (int)(4 / step);
        var mag = data.Take(to + near + 1).Select(c => c.Magnitude).ToArray();
        double max = mag[from..to].Max();
        var peaks = new List<(double Hz, double Level)>();
        for (int i = from; i < to; i++)
            if (mag[i] > 0.15 * max && mag[i] == mag[(i - near)..(i + near + 1)].Max())
                peaks.Add((i * step, mag[i] / max));
        if (peaks.Count == 0) return null;

        // Une basse a une composante grave ; le plus grave des accords est vers 185 Hz.
        if (peaks[0].Hz < 170) return new LeftSound(true, PitchClass(peaks[0].Hz));

        var chroma = new double[12];
        foreach (var (hz, level) in peaks.Where(p => p.Hz < 600))
            chroma[PitchClass(hz)] = Math.Max(chroma[PitchClass(hz)], level);
        int root = Enumerable.Range(0, 12).MaxBy(r => chroma[r] * chroma[(r + 7) % 12]);
        // Il faut les deux notes : une note seule n'est pas un accord.
        return chroma[root] * chroma[(root + 7) % 12] > 0 ? new LeftSound(false, root) : null;
    }

    static int PitchClass(double hz) => Note.Nearest(hz).Midi % 12;

    internal static void Fft(Complex[] a)
    {
        for (int i = 1, j = 0; i < a.Length; i++)
        {
            int bit = a.Length >> 1;
            for (; (j & bit) != 0; bit >>= 1) j ^= bit;
            j |= bit;
            if (i < j) (a[i], a[j]) = (a[j], a[i]);
        }
        for (int len = 2; len <= a.Length; len <<= 1)
        {
            var w = Complex.FromPolarCoordinates(1, -2 * Math.PI / len);
            for (int i = 0; i < a.Length; i += len)
            {
                var u = Complex.One;
                for (int k = 0; k < len / 2; k++, u *= w)
                {
                    var t = a[i + k + len / 2] * u;
                    a[i + k + len / 2] = a[i + k] - t;
                    a[i + k] += t;
                }
            }
        }
    }
}

/// <summary>Écoute en direct : rend le premier son entendu trois fois de suite.</summary>
public sealed class LeftListener(int rate, double threshold)
{
    readonly List<float> buffer = [];
    LeftSound? last;
    int repeats, skipped;
    public bool Started { get; private set; }

    public LeftSound? Push(float[] block)
    {
        bool loud = NoteAnalyzer.Rms(NoteAnalyzer.HighPass(block, rate, 50)) >= threshold;
        if (!loud) { Started = false; buffer.Clear(); last = null; repeats = skipped = 0; return null; }
        Started = true;
        if (skipped < rate * 0.15) { skipped += block.Length; return null; }
        buffer.AddRange(block);
        int size = (int)(rate * 0.4);
        if (buffer.Count < size) return null;
        buffer.RemoveRange(0, buffer.Count - size);
        var found = Detect();
        repeats = found is not null && found == last ? repeats + 1 : 0;
        last = found;
        return repeats >= 2 ? found : null;

        LeftSound? Detect() => LeftDetector.Detect([.. buffer], rate, threshold);
    }
}
