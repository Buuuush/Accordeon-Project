using System.Text.Json;
namespace Accordeon_Project.Core;

public sealed record Session(DateTime Date, string Label, int Score, int Total,
    int DurationMinutes = 0, string? Bilan = null);

/// <summary>Séances terminées et nombre de réponses par jour.</summary>
public sealed class Journal
{
    sealed class Data
    {
        public List<Session> Sessions { get; set; } = [];
        public Dictionary<string, int> Days { get; set; } = [];
    }

    readonly string path;
    readonly Data data = new();

    public Journal(string path)
    {
        this.path = path;
        if (!File.Exists(path)) return;
        try { data = JsonSerializer.Deserialize<Data>(File.ReadAllText(path)) ?? new(); }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
        { File.Copy(path, $"{path}.{DateTime.Now:yyyyMMddHHmmss}.illisible"); }
    }

    public IEnumerable<Session> Recent(int count) => data.Sessions.AsEnumerable().Reverse().Take(count);
    public int Answers(DateTime day) => data.Days.GetValueOrDefault(day.ToString("yyyy-MM-dd"));

    /// <summary>Nombre de jours avec au moins une réponse, sur les derniers jours.</summary>
    public int ActiveDays(DateTime now, int days = 7) => Enumerable.Range(0, days).Count(i => Answers(now.AddDays(-i)) > 0);

    public void CountAnswer(DateTime now)
    {
        data.Days[now.ToString("yyyy-MM-dd")] = Answers(now) + 1;
        Save();
    }

    public void Add(Session session)
    {
        data.Sessions.Add(session);
        Save();
    }

    /// <summary>Compte la réponse en mémoire puis écrit le fichier via la file asynchrone.</summary>
    public void CountAnswerAsync(DateTime now)
    {
        data.Days[now.ToString("yyyy-MM-dd")] = Answers(now) + 1;
        WriteQueue.Enqueue(Save);
    }

    /// <summary>Ajoute la séance en mémoire puis écrit le fichier via la file asynchrone.</summary>
    public void AddAsync(Session session)
    {
        data.Sessions.Add(session);
        WriteQueue.Enqueue(Save);
    }

    void Save()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        File.WriteAllText(path + ".tmp", JsonSerializer.Serialize(data));
        File.Move(path + ".tmp", path, true);
    }
}
