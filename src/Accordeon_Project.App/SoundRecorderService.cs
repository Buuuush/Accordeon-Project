using Accordeon_Project.Core;

namespace Accordeon_Project.App;

/// <summary>
/// Service d'enregistrement audio : calibration du seuil de bruit, capture de notes
/// tenues et écriture de fichiers WAV. Réutilise le micro partagé fourni par <see cref="IMicService"/>
/// (aucune nouvelle instance de <see cref="Microphone"/> n'est créée ici).
/// </summary>
internal sealed class SoundRecorderService
{
    private readonly IMicService _micService;

    public SoundRecorderService(IMicService micService)
    {
        _micService = micService;
    }

    /// <summary>
    /// Calibre le seuil de déclenchement : mesure le bruit de fond pendant 3 secondes de silence,
    /// puis retourne <c>max(bruit * 3, 0.002)</c> (même formule que le prototype).
    /// </summary>
    /// <param name="cancellationToken">Annule la calibration en cours.</param>
    /// <param name="progress">Messages d'avancement (début de calibration, bruit mesuré).</param>
    public async Task<double> CalibrateAsync(CancellationToken cancellationToken, IProgress<string>? progress = null)
    {
        var mic = _micService.GetOrStart();
        progress?.Report("Calibration : silence pendant 3 secondes...");

        // Laisse le micro se stabiliser avant de mesurer le silence.
        await Task.Delay(500, cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();

        mic.Flush();

        // Lecture bloquante déléguée à un thread d'arrière-plan.
        float[] silence = await Task.Run(() => mic.Read(3), cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();

        // Filtrage passe-haut puis RMS : mesure du bruit de fond filtré.
        double noise = NoteAnalyzer.Rms(NoteAnalyzer.HighPass(silence, mic.SampleRate));
        double threshold = Math.Max(noise * 3, 0.002);

        progress?.Report($"Bruit de fond {noise:F4}, seuil {threshold:F4}");
        return threshold;
    }

    /// <summary>
    /// Attend une attaque sonore au-dessus du seuil (timeout 30 s), patiente 2 secondes
    /// pour la stabilisation du son, puis capture 1 seconde. Retourne <c>null</c> si
    /// aucune attaque n'est entendue dans le délai.
    /// </summary>
    /// <param name="threshold">Seuil de déclenchement (RMS filtré), typiquement issu de <see cref="CalibrateAsync"/>.</param>
    /// <param name="progress">Messages d'avancement (attaque détectée, son trop court...).</param>
    /// <param name="cancellationToken">Annule l'attente ; aucune capture partielle n'est retournée.</param>
    public async Task<float[]?> CaptureStableAsync(float threshold, IProgress<string> progress, CancellationToken cancellationToken)
    {
        var mic = _micService.GetOrStart();

        bool Loud(float[] samples) =>
            NoteAnalyzer.Rms(NoteAnalyzer.HighPass(samples, mic.SampleRate)) >= threshold;

        mic.Flush();
        var limit = DateTime.UtcNow.AddSeconds(30);

        while (DateTime.UtcNow < limit)
        {
            cancellationToken.ThrowIfCancellationRequested();

            // Courtes fenêtres de 50 ms pour détecter l'attaque sans latence excessive.
            float[] window = await Task.Run(() => mic.Read(0.05), cancellationToken);
            if (!Loud(window)) continue;

            progress?.Report("Je vous entends, tenez...");

            // 2 secondes de stabilisation, puis capture de 1 seconde.
            await Task.Run(() => mic.Read(2), cancellationToken);
            float[] samples = await Task.Run(() => mic.Read(1), cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();

            // Vérification que le son est encore présent en fin de capture (cinquième final).
            if (Loud(samples[^(mic.SampleRate / 5)..])) return samples;

            progress?.Report("Le son s'est arrêté trop tôt, rejouez.");
        }

        return null;
    }

    /// <summary>
    /// Capture une note tenue puis l'écrit dans un fichier WAV via <see cref="WavFile.Write"/>.
    /// L'écriture passe par un fichier temporaire renommé à la fin : en cas d'annulation,
    /// aucun fichier corrompu ne reste sur le disque. Retourne le chemin écrit, ou <c>null</c>
    /// si aucune attaque n'a été entendue.
    /// </summary>
    /// <param name="path">Chemin final du fichier WAV.</param>
    /// <param name="threshold">Seuil de déclenchement (RMS filtré).</param>
    /// <param name="progress">Messages d'avancement.</param>
    /// <param name="cancellationToken">Annulation propre : capture interrompue, aucun fichier écrit.</param>
    public async Task<string?> RecordAsync(string path, float threshold, IProgress<string> progress, CancellationToken cancellationToken)
    {
        var mic = _micService.GetOrStart();

        float[]? samples = await CaptureStableAsync(threshold, progress, cancellationToken);
        if (samples is null) return null;

        // Écriture atomique : fichier temporaire puis renommage, pour ne jamais laisser
        // de fichier partiellement écrit en cas d'annulation ou d'erreur.
        string temporary = path + ".tmp";
        try
        {
            WavFile.Write(temporary, samples, mic.SampleRate);
            File.Move(temporary, path, overwrite: true);
        }
        catch
        {
            // Nettoyage du temporaire en cas d'échec d'écriture.
            if (File.Exists(temporary)) File.Delete(temporary);
            throw;
        }

        return path;
    }
}