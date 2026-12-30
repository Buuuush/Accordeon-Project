namespace Accordeon_Project.App;

/// <summary>
/// Une seule instance de <see cref="Microphone"/> à la fois, recréée après un changement
/// d'appareil. Remplace le champ « Microphone? mic » dupliqué dans chaque vue.
/// </summary>
sealed class MicService : IMicService
{
    /// <summary>Instance partagée par les vues d'entraînement.</summary>
    public static IMicService Shared { get; } = new MicService();

    readonly object gate = new();
    Microphone? mic;

    public Microphone GetOrStart()
    {
        lock (gate) return mic ??= new Microphone(Store.Settings.MicId);
    }

    public Task ResetAsync()
    {
        Microphone? old;
        lock (gate) { old = mic; mic = null; }
        old?.Dispose();
        return Task.CompletedTask;
    }

    public void Release()
    {
        lock (gate) { mic?.Dispose(); mic = null; }
    }
}