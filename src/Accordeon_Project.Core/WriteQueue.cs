namespace Accordeon_Project.Core;

/// <summary>
/// File d'écriture sérialisée (audit #13) : toutes les écritures disque asynchrones
/// s'exécutent une par une, dans l'ordre, hors du fil d'interface.
/// Les méthodes synchrones existantes (Journal, Progress, Settings) restent inchangées.
/// </summary>
public static class WriteQueue
{
    static readonly SemaphoreSlim Gate = new(1, 1);
    static readonly object Sync = new();
    static Task Pending = Task.CompletedTask;

    /// <summary>Met une écriture en file sans jamais bloquer l'appelant. Ne pas lever d'exception dans <paramref name="write"/>.</summary>
    public static Task Enqueue(Action write)
    {
        ArgumentNullException.ThrowIfNull(write);
        lock (Sync)
        {
            Pending = Pending.ContinueWith(
                _ => Task.Run(() => WriteCore(write)), TaskScheduler.Default).Unwrap();
            return Pending;
        }
    }

    static async Task WriteCore(Action write)
    {
        await Gate.WaitAsync().ConfigureAwait(false);
        try { write(); }
        finally { Gate.Release(); }
    }

    /// <summary>Attend la fin de toutes les écritures en file (arrêt de l'application).</summary>
    public static Task FlushAsync()
    {
        lock (Sync) return Pending;
    }
}