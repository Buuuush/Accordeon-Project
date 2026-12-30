namespace Accordeon_Project.Core;

/// <summary>Retrouve les enregistrements du test guidé (fichiers « numéro_midi.wav »).</summary>
public static class Recordings
{
    public static string? Find(string startFolder, Position position)
    {
        int index = 0;
        while (index < Keyboard.RightHand.Count && Keyboard.RightHand[index] != position) index++;
        string name = $"{index + 1:00}_{position.Midi}.wav";

        for (var dir = new DirectoryInfo(startFolder); dir is not null; dir = dir.Parent)
        {
            var root = Path.Combine(dir.FullName, "resultats");
            if (!Directory.Exists(root)) continue;
            return Directory.GetDirectories(root)
                .OrderByDescending(d => d)
                .Select(d => Path.Combine(d, name))
                .FirstOrDefault(File.Exists);
        }
        return null;
    }

    /// <summary>Ajoute des fondus (l'attaque a été coupée à l'enregistrement) et harmonise le volume.</summary>
    public static float[] Prepare(float[] samples, int sampleRate)
    {
        float peak = samples.Length == 0 ? 0 : samples.Max(Math.Abs);
        float gain = peak > 0 ? Math.Min(0.8f / peak, 20f) : 1;
        int fade = Math.Min(sampleRate / 25, samples.Length / 2);
        var result = samples.Select(v => v * gain).ToArray();
        for (int i = 0; i < fade; i++)
        {
            float k = (float)i / fade;
            result[i] *= k;
            result[^(i + 1)] *= k;
        }
        return result;
    }
}
