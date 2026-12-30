using System.Text.Json;
namespace Accordeon_Project.Core;

/// <summary>Boutons choisis pour les exercices personnalisés, mémorisés sur le disque.</summary>
public sealed class Selection
{
    readonly string path;
    readonly HashSet<string> keys = [];

    public Selection(string path)
    {
        this.path = path;
        if (!File.Exists(path)) return;
        try { keys = JsonSerializer.Deserialize<HashSet<string>>(File.ReadAllText(path)) ?? []; }
        catch (JsonException) { /* fichier illisible : on repart d'une sélection vide */ }
    }

    static string Key(Position p) => $"{p.Button}|{p.Bellows}";
    public bool Contains(Position p) => keys.Contains(Key(p));
    public List<Position> Filter(IEnumerable<Position> all) => all.Where(Contains).ToList();

    public void Toggle(Position p)
    {
        if (!keys.Remove(Key(p))) keys.Add(Key(p));
        Save();
    }

    /// <summary>Bascule la sélection en mémoire puis écrit le fichier via la file asynchrone.</summary>
    public void ToggleAsync(Position p)
    {
        if (!keys.Remove(Key(p))) keys.Add(Key(p));
        WriteQueue.Enqueue(Save);
    }

    void Save()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        File.WriteAllText(path, JsonSerializer.Serialize(keys));
    }
}
