using System.Text.Json;
namespace Accordeon_Project.Core;

public enum Skill { Visuel, Jeu, Oreille }

public sealed class Stat
{
    public int Attempts { get; set; }
    public int Correct { get; set; }
    public double Seconds { get; set; } // cumul des réponses justes
    public int Box { get; set; }        // maîtrise de 0 à 5
    public int FastDays { get; set; }
    public DateTime Last { get; set; }
    public DateTime Due { get; set; }
    public DateTime FastDay { get; set; }
}

public sealed record Weak(Skill Skill, Position Position, int Correct, int Attempts);

/// <summary>Progression locale avec répétition espacée.</summary>
public sealed class Progress
{
    readonly string path;
    Dictionary<string, Stat> stats = [];

    public Progress(string path)
    {
        this.path = path;
        if (!File.Exists(path)) return;
        try { stats = JsonSerializer.Deserialize<Dictionary<string, Stat>>(File.ReadAllText(path)) ?? []; }
        catch (JsonException) { File.Copy(path, $"{path}.{DateTime.Now:yyyyMMddHHmmss}.illisible"); }
    }

    // Niveau 1 : on apprend un bouton. Niveaux 2 et 3 : on apprend une note.
    static string Key(Skill s, Position p) => s == Skill.Visuel ? $"{s}|{p.Button}|{p.Bellows}" : $"{s}|{p.Midi}";

    public Stat? Get(Skill s, Position p) => stats.GetValueOrDefault(Key(s, p));

    public void Record(Skill skill, Position p, bool correct, double seconds, DateTime now) =>
        RecordKey(Key(skill, p), correct, seconds, now);

    public Stat? GetKey(string key) => stats.GetValueOrDefault(key);

    /// <summary>Toutes les statistiques dont la clé commence par ce préfixe.</summary>
    public List<Stat> Group(string prefix) => stats.Where(s => s.Key.StartsWith(prefix, StringComparison.Ordinal)).Select(s => s.Value).ToList();

    public void RecordKey(string key, bool correct, double seconds, DateTime now)
    {
        Mutate(key, correct, seconds, now);
        Save();
    }

    /// <summary>Met à jour la statistique en mémoire puis écrit le fichier via la file asynchrone.</summary>
    public void RecordKeyAsync(string key, bool correct, double seconds, DateTime now)
    {
        Mutate(key, correct, seconds, now);
        WriteQueue.Enqueue(Save);
    }

    /// <summary>Enregistre une réponse puis écrit le fichier via la file asynchrone.</summary>
    public void RecordAsync(Skill skill, Position p, bool correct, double seconds, DateTime now) =>
        RecordKeyAsync(Key(skill, p), correct, seconds, now);

    void Mutate(string key, bool correct, double seconds, DateTime now)
    {
        if (!stats.TryGetValue(key, out var s)) stats[key] = s = new Stat();
        s.Attempts++;
        s.Last = now;
        if (!correct) { s.Box = s.FastDays = 0; s.Due = now; }
        else
        {
            s.Correct++;
            s.Seconds += seconds;
            if (now >= s.Due) { s.Box = Math.Min(s.Box + 1, PedagogyConfig.MaxBox); s.Due = now.Date.AddDays(PedagogyConfig.SpacedRepetitionDays[s.Box]); }
            if (seconds <= PedagogyConfig.FastAnswerSeconds && s.FastDay != now.Date) { s.FastDays++; s.FastDay = now.Date; }
        }
    }

    void Save()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        File.WriteAllText(path + ".tmp", JsonSerializer.Serialize(stats));
        File.Move(path + ".tmp", path, true);
    }

    /// <summary>Tirage qui favorise les nouveautés, les points faibles et les révisions dues.</summary>
    public Position Pick(Skill skill, IReadOnlyList<Position> keys, Position? previous, Random random, DateTime now)
    {
        var pool = keys.Where(k => k.Midi != previous?.Midi).ToList();
        if (pool.Count == 0)
        {
            if (previous is not null) return previous;
            return keys.Count > 0 ? keys[0] : throw new ArgumentException("Aucune touche fournie pour le tirage.", nameof(keys));
        }
        var weights = pool.Select(k => Get(skill, k) is { } s ? 1 + (PedagogyConfig.MaxBox - s.Box) + (now >= s.Due ? PedagogyConfig.DueRevisionBonus : 0) : PedagogyConfig.UnknownActivityWeight).ToList();
        int r = random.Next(weights.Sum()), i = 0;
        while (r >= weights[i]) r -= weights[i++];
        return pool[i];
    }

    public (int Attempts, int Correct, int Mastered, int Seen) Totals() => (
        stats.Values.Sum(s => s.Attempts), stats.Values.Sum(s => s.Correct),
        stats.Values.Count(s => s.Box >= PedagogyConfig.MasteryBox), stats.Count);

    /// <summary>Éléments ratés et pas encore maîtrisés, les moins réussis d'abord.</summary>
    public List<Weak> Weakest(IReadOnlyList<Position> keys, int count) => Enum.GetValues<Skill>()
        .SelectMany(skill => keys.DistinctBy(k => Key(skill, k)).Select(k => (skill, k, s: Get(skill, k))))
        .Where(x => x.s is not null && x.s.Box < PedagogyConfig.MasteryBox && x.s.Correct < x.s.Attempts)
        .OrderBy(x => (double)x.s!.Correct / x.s.Attempts).ThenByDescending(x => x.s!.Attempts)
        .Take(count)
        .Select(x => new Weak(x.skill, x.k, x.s!.Correct, x.s.Attempts))
        .ToList();

    public string Report(Skill skill, IReadOnlyList<Position> keys)
    {
        var items = keys.DistinctBy(k => Key(skill, k)).ToList();
        var seen = items.Where(k => Get(skill, k) is not null).ToList();
        if (seen.Count == 0) return "Pas encore travaillé.";
        int attempts = seen.Sum(k => Get(skill, k)!.Attempts), correct = seen.Sum(k => Get(skill, k)!.Correct);
        var weak = seen.Where(k => Get(skill, k)!.Box < PedagogyConfig.MasteryBox)
            .OrderBy(k => (double)Get(skill, k)!.Correct / Get(skill, k)!.Attempts).Take(PedagogyConfig.MaxWeakReport)
            .Select(k =>
            {
                var s = Get(skill, k)!;
                string name = skill == Skill.Visuel ? $"{k.Button} {k.Bellows.ToLower()}" : Note.Name(k.Midi);
                string time = s.Correct > 0 ? $", {s.Seconds / s.Correct:F1} s" : "";
                return $"  {name} : {s.Correct}/{s.Attempts}{time}, revu le {s.Last:dd/MM}";
            });
        return $"Travaillés : {seen.Count}/{items.Count} · Réussite : {100 * correct / attempts} % · " +
               $"Instinctifs : {seen.Count(k => Get(skill, k)!.FastDays >= PedagogyConfig.FastDaysThreshold)}\n" + string.Join("\n", weak);
    }
}
