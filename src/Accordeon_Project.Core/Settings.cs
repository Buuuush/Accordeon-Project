using System.IO.Compression;
using System.Text.Json;
namespace Accordeon_Project.Core;

public sealed class Settings
{
    public string? MicId { get; set; }
    public double Sensitivity { get; set; } = 3; // seuil = bruit de fond × cette valeur
    public double A4 { get; set; } = 440;
    public double Tolerance { get; set; } = 50; // écart accepté en cents ; 50 = toute la note
    public int DailyGoal { get; set; } // 0 : pas d’objectif

    public int SessionLength { get; set; } = 10; // 0 : entraînement libre
    public bool Welcomed { get; set; }
    public int LastCategory { get; set; } = -1; // 0 droite, 1 gauche, 2 accords, 3 généralités
    public int LastLevel { get; set; }
    public int LastRows { get; set; }

    /// <summary>Dossier de sortie des enregistrements audio de l'utilisateur (null si non choisi).</summary>
    public string? RecordingsFolder { get; set; }

    public static Settings Load(string path)
    {
        try { return File.Exists(path) ? JsonSerializer.Deserialize<Settings>(File.ReadAllText(path)) ?? new() : new(); }
        catch (JsonException) { return new(); }
    }

    public void Save(string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        File.WriteAllText(path, JsonSerializer.Serialize(this));
    }
}

/// <summary>Sauvegarde et restauration des données dans une archive zip.</summary>
public static class Backup
{
    static readonly string[] Names = ["progression.json", "selection.json", "reglages.json", "journal.json", "todo.json"];

    public static void Export(string folder, string zipPath)
    {
        var files = Names.Where(n => File.Exists(Path.Combine(folder, n))).ToList();
        if (files.Count == 0) throw new InvalidOperationException("Aucune donnée à exporter.");
        File.Delete(zipPath);
        using var zip = ZipFile.Open(zipPath, ZipArchiveMode.Create);
        foreach (var name in files) zip.CreateEntryFromFile(Path.Combine(folder, name), name);
    }

    /// <summary>Vérifie toute l'archive avant de remplacer quoi que ce soit.</summary>
    public static void Import(string zipPath, string folder)
    {
        var contents = new Dictionary<string, string>();
        using (var zip = ZipFile.OpenRead(zipPath))
            foreach (var name in Names)
                if (zip.GetEntry(name) is { } entry)
                {
                    using var reader = new StreamReader(entry.Open());
                    string text = reader.ReadToEnd();
                    JsonDocument.Parse(text).Dispose();
                    contents[name] = text;
                }
        if (contents.Count == 0) throw new InvalidDataException("Ce fichier n'est pas une sauvegarde de l'application.");
        Directory.CreateDirectory(folder);
        foreach (var (name, text) in contents)
        {
            var target = Path.Combine(folder, name);
            if (File.Exists(target)) File.Copy(target, target + ".avant-import", true);
            File.WriteAllText(target, text);
        }
    }
}
