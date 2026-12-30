using Accordeon_Project.Core;
namespace Accordeon_Project.App;

static class Store
{
    public static string Folder { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Accordeon_Project");

    public static Progress Progress { get; private set; } = null!;
    public static Selection Selection { get; private set; } = null!;
    public static Settings Settings { get; private set; } = null!;
    public static Journal Journal { get; private set; } = null!;
    public static TodoList Todo { get; private set; } = null!;

    static Store() => Reload();

    public static void Reload()
    {
        Progress = new(Path.Combine(Folder, "progression.json"));
        Journal = new(Path.Combine(Folder, "journal.json"));
        Todo = new(Path.Combine(Folder, "todo.json"));
        Selection = new(Path.Combine(Folder, "selection.json"));
        Settings = Settings.Load(Path.Combine(Folder, "reglages.json"));
    }

    public static void SaveSettings() => Settings.Save(Path.Combine(Folder, "reglages.json"));

    /// <summary>Écrit les réglages via la file asynchrone (audit #13).</summary>
    public static Task SaveSettingsAsync() => WriteQueue.Enqueue(() => SaveSettings());

    public static string ReportText()
    {
        var outer = Keyboard.RightHandRow(0);
        return string.Join("\n\n",
            "Rangée extérieure",
            "Niveau 1 · boutons reconnus à l’écran\n" + Progress.Report(Skill.Visuel, outer),
            "Niveau 2 · notes jouées d’après leur nom\n" + Progress.Report(Skill.Jeu, outer),
            "Niveau 3 · notes retrouvées à l’oreille\n" + Progress.Report(Skill.Oreille, outer),
            "Main gauche · niveau 1\n" + Progress.Report(Skill.Visuel, LeftHand.All.Select(k => k.Position).ToList()),
            "Main gauche · niveau 2\n" + Progress.Report(Skill.Jeu, LeftHand.All.Select(k => k.Position).ToList()),
            "Main gauche · niveau 3\n" + Progress.Report(Skill.Oreille, LeftHand.All.Select(k => k.Position).ToList()),
            "Fichier : %LOCALAPPDATA%\\Accordeon_Project\\progression.json");
    }
}
