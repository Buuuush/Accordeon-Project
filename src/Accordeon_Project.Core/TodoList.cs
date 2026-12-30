using System.Text.Json;
namespace Accordeon_Project.Core;

public sealed class SubTask
{
    public string Title { get; set; } = "";
    public bool Done { get; set; }
}

public sealed class TodoItem
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public string Feature { get; set; } = "";
    public string Status { get; set; } = TodoList.Statuses[0];
    public string Priority { get; set; } = TodoList.Priorities[1];
    public List<SubTask> SubTasks { get; set; } = [];
    public bool Edited { get; set; } // modifiée par l'utilisateur : les versions suivantes n'y touchent plus
}

public sealed class TodoList
{
    public static readonly string[] Statuses = ["À faire", "En cours", "En attente de validation", "Bloqué", "Problème identifié", "Terminé"];
    public static readonly string[] Priorities = ["Haute", "Normale", "Basse"];

    sealed class Data
    {
        public List<TodoItem> Items { get; set; } = [];
        public HashSet<string> Seeded { get; set; } = [];
    }

    readonly string path;
    readonly Data data = new();
    public IReadOnlyList<TodoItem> Items => data.Items;

    public TodoList(string path)
    {
        this.path = path;
        if (File.Exists(path))
        {
            try { data = JsonSerializer.Deserialize<Data>(File.ReadAllText(path)) ?? new(); }
            catch (JsonException) { File.Copy(path, path + ".illisible", true); }
        }
        // Ajoute les nouvelles tâches du projet sans faire revenir celles que vous avez supprimées.
        foreach (var seed in Seed())
        {
            if (data.Seeded.Add(seed.Id)) data.Items.Add(seed);
            else if (data.Items.FirstOrDefault(i => i.Id == seed.Id) is { Edited: false } old) old.Status = seed.Status;
        }
    }

    public int Percent => data.Items.Count == 0 ? 0 : 100 * data.Items.Count(i => i.Status == "Terminé") / data.Items.Count;

    public void Upsert(TodoItem item)
    {
        item.Edited = true;
        if (!data.Items.Contains(item)) data.Items.Add(item);
        Save();
    }

    public void Delete(TodoItem item)
    {
        data.Items.Remove(item);
        Save();
    }

    /// <summary>Met à jour la tâche en mémoire puis écrit le fichier via la file asynchrone.</summary>
    public void UpsertAsync(TodoItem item)
    {
        item.Edited = true;
        if (!data.Items.Contains(item)) data.Items.Add(item);
        WriteQueue.Enqueue(Save);
    }

    /// <summary>Retire la tâche en mémoire puis écrit le fichier via la file asynchrone.</summary>
    public void DeleteAsync(TodoItem item)
    {
        data.Items.Remove(item);
        WriteQueue.Enqueue(Save);
    }

    void Save()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        File.WriteAllText(path + ".tmp", JsonSerializer.Serialize(data));
        File.Move(path + ".tmp", path, true);
    }

    static IEnumerable<TodoItem> Seed()
    {
        static TodoItem T(string id, string feature, string title, int status, string note = "", int priority = 1) => new()
        {
            Id = id, Feature = feature, Title = title, Status = Statuses[status], Description = note, Priority = Priorities[priority],
        };
        return
        [
            T("audio", "Audio", "Reconnaissance de la main droite", 5),
            T("clavier", "Clavier", "Claviers main droite et main gauche avec sons", 5),
            T("defis", "Défis", "Trois niveaux et chronomètre pour les deux mains", 5),
            T("selection", "Défis", "Exercices personnalisés par boutons", 5),
            T("parametres", "Paramètres", "Micro, seuil, accord, export et import", 5),
            T("accueil", "Accueil", "Nouvel accueil et révision des erreurs", 5),
            T("responsive", "Interface", "Adaptation à la largeur de la fenêtre", 5),
            T("todo", "Todo", "Todo intégré", 5),
            T("micg", "Audio", "Essayer la reconnaissance de la main gauche en jouant", 5),
            T("si2", "Audio", "Refaire l’enregistrement court du Si2 (bouton 1 poussé)", 5),
            T("accords", "Défis", "Catégorie « Accords » (main droite)", 2, "Trois niveaux avec reconnaissance au micro, à essayer."),
            T("general", "Défis", "Catégorie « Généralités »", 2),
            T("progression", "Progression", "Nouvelle progression avec carte de maîtrise", 2),
            T("justesse", "Paramètres", "Tolérance de justesse réglable", 2),
            T("config", "Clavier", "Clavier modifiable par l’utilisateur", 0),
            T("installateur", "Livraison", "Installateur Windows", 2, "Lancer creer-installateur.ps1 puis essayer le programme installé.", 0),
            T("doc", "Livraison", "Documentation utilisateur et technique", 2, "Voir le dossier docs."),
        ];
    }
}
