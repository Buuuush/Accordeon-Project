namespace Accordeon_Project.Core;

/// <summary>Tests sur des sons de synthèse. Ils ne remplacent pas l'essai avec l'accordéon.</summary>
public static class SelfTest
{
    /// <summary>Deux voix désaccordées, fondamentale faible, harmoniques et bruit.</summary>
    static float[] Reed(double hz, int rate, double detuneCents, int seed)
    {
        var rng = new Random(seed);
        double[] harmonics = [0.4, 1.0, 0.6, 0.35, 0.2];
        double hz2 = hz * Math.Pow(2, detuneCents / 1200);
        var x = new float[rate];
        for (int i = 0; i < x.Length; i++)
        {
            double t = (double)i / rate, v = 0;
            for (int h = 0; h < harmonics.Length; h++)
                v += harmonics[h] * (Math.Sin(2 * Math.PI * hz * (h + 1) * t) + 0.8 * Math.Sin(2 * Math.PI * hz2 * (h + 1) * t));
            x[i] = (float)(0.08 * v + 0.02 * (rng.NextDouble() - 0.5));
        }
        return x;
    }

    public static (int Passed, int Total, List<string> Failures) Run()
    {
        var failures = new List<string>();
        int total = 0;
        void Check(bool ok, string label) { total++; if (!ok) failures.Add(label); }

        var keys = Keyboard.RightHand;
        Check(keys.Count == 60, $"60 positions attendues, {keys.Count} trouvées");
        Check(keys.Select(k => k.Midi).Distinct().Count() == 38, "38 notes différentes attendues");
        Check(Math.Abs(Note.Frequency(Note.Parse("La4")) - 440) < 1e-9, "La4 = 440 Hz");

        foreach (int rate in new[] { 44100, 48000 })
            foreach (int midi in keys.Select(k => k.Midi).Distinct().Order())
                foreach (double detune in new[] { 0.0, 8, 18 })
                {
                    var a = NoteAnalyzer.Analyze(Reed(Note.Frequency(midi), rate, detune, midi), rate);
                    Check(a?.Midi == midi, $"{Note.Name(midi)} à {rate} Hz, écart {detune} cents : {(a is null ? "rien" : Note.Name(a.Midi))}");
                }

        var random = new Random(1);
        var noise = Enumerable.Range(0, 48000).Select(_ => (float)(0.1 * (random.NextDouble() - 0.5))).ToArray();
        Check(NoteAnalyzer.Analyze(noise, 48000) is null, "Le bruit seul ne doit donner aucune note");
        Check(NoteAnalyzer.Analyze(new float[48000], 48000) is null, "Le silence ne doit donner aucune note");

        string tmp = Path.GetTempFileName();
        WavFile.Write(tmp, Reed(440, 48000, 0, 2), 48000);
        var (samples, sr) = WavFile.Read(tmp);
        File.Delete(tmp);
        Check(NoteAnalyzer.Analyze(samples, sr)?.Midi == 69, "Écriture puis relecture WAV");

        foreach (int midi in new[] { 47, 60, 69, 88 })
        {
            var listener = new AnswerListener(48000, 0.005);
            var signal = new float[9600].Concat(Reed(Note.Frequency(midi), 48000, 8, midi)).ToArray();
            var heard = signal.Chunk(4800).Select(listener.Push).FirstOrDefault(a => a is not null);
            Check(heard?.Midi == midi, $"Écoute en direct : {Note.Name(midi)}");
        }
        var deaf = new AnswerListener(48000, 0.005);
        Check(new float[96000].Chunk(4800).All(b => deaf.Push(b) is null) && !deaf.Started, "Écoute : silence ignoré");

        string file = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        var progress = new Progress(file);
        var day = new DateTime(2026, 1, 1, 10, 0, 0);
        progress.Record(Skill.Visuel, keys[0], true, 2, day);
        progress.Record(Skill.Visuel, keys[0], true, 2, day);
        Check(new Progress(file).Get(Skill.Visuel, keys[0]) is { Attempts: 2, Box: 1, FastDays: 1 }, "Progression relue, sans bachotage");
        progress.Record(Skill.Visuel, keys[0], false, 9, day);
        Check(progress.Get(Skill.Visuel, keys[0]) is { Box: 0, FastDays: 0 }, "Une erreur remet à revoir");
        var dice = new Random(3);
        Check(Enumerable.Range(0, 200).All(_ => progress.Pick(Skill.Jeu, keys, keys[0], dice, day).Midi != keys[0].Midi), "Pas deux fois la même note");
        File.Delete(file);

        string coachFile = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        var learner = new Progress(coachFile);
        Check(Coach.Today(learner, day) is { Row: 0, Keys: null, Skill: Skill.Visuel }, "Conseil : débutant");
        learner.Record(Skill.Jeu, keys[0], false, 1, day);
        Check(Coach.Today(learner, day).Keys is { } review && review.Contains(keys[0])
            && review.Select(k => k.Midi).Distinct().Count() >= 2, "Conseil : révision de l'erreur");
        foreach (var step in Coach.Course)
            foreach (var k in Coach.Row(step.Row))
                for (int d = 0; d < 20; d += 9) learner.Record(step.Skill, k, true, 1, day.AddDays(d));
        Check(Coach.Current(learner) is null, "Parcours terminé");
        Check(Coach.Today(learner, day.AddDays(18)).Keys is null, "Conseil : parcours terminé, rien à revoir");
        Check(Coach.Today(learner, day.AddDays(60)).Keys is { Count: > 1 }, "Conseil : révisions dues");
        Check(Coach.Explain(keys[0], keys[0].Midi + 12).Contains("autre octave"), "Explication d'octave");
        File.Delete(coachFile);

        return (total - failures.Count, total, failures);
    }
}
