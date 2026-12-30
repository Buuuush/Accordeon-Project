using System.Numerics;
namespace Accordeon_Project.Core;

public sealed record ChordResult(bool Accepted, string Heard);

/// <summary>Cherche dans un accord les notes seules de votre accordéon (moindres carrés non négatifs).</summary>
public sealed class ChordRecognizer
{
    const int Size = 1 << 16;
    const double Step = 48000.0 / Size;
    readonly double[][] atoms;
    readonly int[] midis;
    readonly double[,] gram;
    readonly List<(string Name, int[] Notes)> candidates;

    public ChordRecognizer(IEnumerable<(int Midi, float[] Samples, int Rate)> notes)
    {
        var list = notes.ToList();
        midis = list.Select(n => n.Midi).ToArray();
        atoms = list.Select(n => Features(n.Samples, n.Rate)).ToArray();
        gram = new double[atoms.Length, atoms.Length];
        for (int i = 0; i < atoms.Length; i++)
            for (int j = 0; j < atoms.Length; j++) gram[i, j] = Dot(atoms[i], atoms[j]);
        candidates = Chords.All.SelectMany(c => c.Voicings)
            .Select(v => (v.Chord, Notes: v.Buttons.Select(b => b.Midi).Order().ToArray()))
            .DistinctBy(c => (c.Chord, string.Join(',', c.Notes))).ToList();
    }

    /// <summary>L'accord attendu est accepté s'il explique le son presque aussi bien que le meilleur.</summary>
    public ChordResult Check(float[] samples, int rate, string expected)
    {
        var x = Features(samples, rate);
        var projection = atoms.Select(a => Dot(a, x)).ToArray();
        var fits = candidates.Select(c => (c.Name, Fit: Solve(c.Notes, projection))).ToList();
        var best = fits.MinBy(f => f.Fit.Error);
        var mine = fits.Where(f => f.Name == expected && f.Fit.Complete).Select(f => f.Fit.Error).DefaultIfEmpty(double.MaxValue).Min();
        bool accepted = mine - best.Fit.Error < 0.01;
        return new ChordResult(accepted, accepted ? expected : best.Name);
    }

    /// <summary>Complete : chaque note du candidat est réellement entendue.</summary>
    (double Error, bool Complete) Solve(int[] notes, double[] projection)
    {
        var index = Enumerable.Range(0, midis.Length).Where(i => Array.IndexOf(notes, midis[i]) >= 0).ToArray();
        var w = Enumerable.Repeat(0.2, index.Length).ToArray();
        for (int iteration = 0; iteration < 60; iteration++)
            for (int i = 0; i < index.Length; i++)
            {
                double model = 1e-12;
                for (int j = 0; j < index.Length; j++) model += gram[index[i], index[j]] * w[j];
                w[i] *= projection[index[i]] / model;
            }
        double error = 1;
        for (int i = 0; i < index.Length; i++)
        {
            error -= 2 * w[i] * projection[index[i]];
            for (int j = 0; j < index.Length; j++) error += w[i] * w[j] * gram[index[i], index[j]];
        }
        var perNote = notes.Select(n => Enumerable.Range(0, index.Length).Where(i => midis[index[i]] == n).Sum(i => w[i])).ToList();
        return (error, perNote.Count > 0 && perNote.Min() > 0.06 * perNote.Max());
    }

    static double Dot(double[] a, double[] b)
    {
        double sum = 0;
        for (int i = 0; i < a.Length; i++) sum += a[i] * b[i];
        return sum;
    }

    /// <summary>Spectre de 90 à 4000 Hz, légèrement compressé, indépendant de la fréquence d'échantillonnage.</summary>
    static double[] Features(float[] samples, int rate)
    {
        var data = new Complex[Size];
        int n = Math.Min(samples.Length, (int)(rate * 0.9));
        for (int i = 0; i < n; i++) data[i] = samples[i] * (0.5 - 0.5 * Math.Cos(2 * Math.PI * i / (n - 1)));
        LeftDetector.Fft(data);
        int from = (int)(90 / Step), to = (int)(4000 / Step);
        var v = new double[to - from];
        for (int k = 0; k < v.Length; k++)
        {
            double bin = (from + k) * Step * Size / rate;
            int i = (int)bin;
            double magnitude = data[i].Magnitude + (bin - i) * (data[i + 1].Magnitude - data[i].Magnitude);
            v[k] = Math.Pow(magnitude, 0.7);
        }
        double norm = Math.Sqrt(Dot(v, v));
        if (norm > 0) for (int k = 0; k < v.Length; k++) v[k] /= norm;
        return v;
    }
}
