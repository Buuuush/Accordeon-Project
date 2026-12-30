using Accordeon_Project.Core;
using Windows.Media.Core;
using Windows.Media.Playback;

namespace Accordeon_Project.App;

/// <summary>Joue les enregistrements de l'accordéon.</summary>
sealed class SoundPlayer : IDisposable
{
    readonly MediaPlayer player = new();
    readonly string folder = Path.Combine(Path.GetTempPath(), "Accordeon_Project");

    /// <summary>Lance le son et rend sa durée.</summary>
    public TimeSpan Play(Position key)
    {
        var source = Recordings.Find(AppContext.BaseDirectory, key)
            ?? throw new FileNotFoundException("Enregistrement introuvable : vérifiez le dossier « resultats ».");
        var (samples, rate) = WavFile.Read(source);
        Directory.CreateDirectory(folder);
        string prepared = Path.Combine(folder, Path.GetFileName(source));
        player.Source = null;
        if (!File.Exists(prepared) || File.GetLastWriteTimeUtc(prepared) < File.GetLastWriteTimeUtc(source))
            WavFile.Write(prepared, Recordings.Prepare(samples, rate), rate);
        player.Source = MediaSource.CreateFromUri(new Uri(prepared));
        player.Play();
        return TimeSpan.FromSeconds((double)samples.Length / rate);
    }

    /// <summary>Joue un son de main gauche et rend sa durée.</summary>
    public TimeSpan PlayLeft(LeftKey key)
    {
        string name = $"_{key.Position.Bellows}_{key.Kind}_{key.Name}.wav";
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            var root = Path.Combine(dir.FullName, "resultats-gauche");
            if (!Directory.Exists(root)) continue;
            var source = Directory.GetDirectories(root).OrderByDescending(d => d)
                .SelectMany(d => Directory.GetFiles(d)).FirstOrDefault(f => f.EndsWith(name, StringComparison.Ordinal));
            if (source is null) break;
            var (samples, rate) = WavFile.Read(source);
            Directory.CreateDirectory(folder);
            string prepared = Path.Combine(folder, Path.GetFileName(source));
            player.Source = null;
            WavFile.Write(prepared, Recordings.Prepare(samples, rate), rate);
            player.Source = MediaSource.CreateFromUri(new Uri(prepared));
            player.Play();
            return TimeSpan.FromSeconds((double)samples.Length / rate);
        }
        throw new FileNotFoundException("Enregistrement de main gauche introuvable.");
    }

    /// <summary>Superpose les enregistrements des notes d'un accord.</summary>
    public void PlayChord(IReadOnlyList<Position> keys)
    {
        var sounds = keys.Select(k => WavFile.Read(Recordings.Find(AppContext.BaseDirectory, k)
            ?? throw new FileNotFoundException("Enregistrement introuvable."))).ToList();
        int rate = sounds[0].SampleRate;
        var mix = new float[sounds.Max(s => s.Samples.Length)];
        foreach (var sound in sounds)
            for (int i = 0; i < sound.Samples.Length; i++) mix[i] += sound.Samples[i] / sounds.Count;
        Directory.CreateDirectory(folder);
        string prepared = Path.Combine(folder, "accord.wav");
        player.Source = null;
        WavFile.Write(prepared, Recordings.Prepare(mix, rate), rate);
        player.Source = MediaSource.CreateFromUri(new Uri(prepared));
        player.Play();
    }

    public void Dispose() => player.Dispose();
}
