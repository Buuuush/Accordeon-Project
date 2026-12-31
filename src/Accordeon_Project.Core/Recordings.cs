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

    /// <summary>Nom du dossier de séance : « yyyy-MM-dd_HH-mm-ss ».</summary>
    public static string Session(DateTime? when = null) =>
        (when ?? DateTime.Now).ToString("yyyy-MM-dd_HH-mm-ss");

    /// <summary>Enregistrement main droite : « resultats\{séance}\{i+1:00}_{Midi}.wav ».</summary>
    public static string RightHandPath(string root, int index, Position position, DateTime? when = null) =>
        Path.Combine(root, "resultats", Session(when), $"{index + 1:00}_{position.Midi}.wav");

    /// <summary>Enregistrement main gauche : « resultats-gauche\{séance}\{i+1:00}_{Soufflet}_{Kind}_{Name}.wav ».</summary>
    public static string LeftHandPath(string root, int index, LeftKey key, DateTime? when = null) =>
        Path.Combine(root, "resultats-gauche", Session(when), $"{index + 1:00}_{key.Position.Bellows}_{key.Kind}_{key.Name}.wav");

    /// <summary>Boutons d'un renvoi joints par des tirets, ex. « 1-4-7 ».</summary>
    public static string ButtonsDash(Voicing voicing) =>
        string.Join("-", voicing.Buttons.Select(p => p.Button));

    /// <summary>Enregistrement d'accord : « resultats-accords\tous\{i+1:00}_{Soufflet}_{Accord}_{boutons-avec-tirets}.wav ».</summary>
    public static string ChordPath(string root, int index, Voicing voicing) =>
        Path.Combine(root, "resultats-accords", "tous",
            $"{index + 1:00}_{voicing.Bellows}_{voicing.Chord}_{ButtonsDash(voicing)}.wav");

    /// <summary>Vrai si l'enregistrement existe déjà sur le disque.</summary>
    public static bool Exists(string path) => File.Exists(path);

    /// <summary>Vrai si un enregistrement « *_{Soufflet}_{Accord}_*.wav » existe sous « resultats-accords ».</summary>
    public static bool ChordExists(string root, string bellows, string chord)
    {
        var folder = Path.Combine(root, "resultats-accords");
        return Directory.Exists(folder)
            && Directory.GetFiles(folder, $"*_{bellows}_{chord}_*.wav", SearchOption.AllDirectories).Length > 0;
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
