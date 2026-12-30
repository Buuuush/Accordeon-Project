using Accordeon_Project.Core;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Accordeon_Project.App;

/// <summary>Éléments communs aux exercices : format de séance, messages, mémorisation.</summary>
static class Practice
{
    static readonly int[] Lengths = [0, 3, 10, 20];

    /// <summary>Séance structurée en cours, ou null s'il n'y en a pas. Renseignée par MainWindow.</summary>
    public static SessionState? ActiveSession;

    public static ComboBox Formats()
    {
        var box = new ComboBox { Header = "Format", HorizontalAlignment = HorizontalAlignment.Stretch };
        foreach (var label in new[] { "Libre, sans évaluation", "Mini : 3 questions", "Courte : 10 questions", "Longue : 20 questions" })
            box.Items.Add(label);
        box.SelectedIndex = Math.Max(0, Array.IndexOf(Lengths, Store.Settings.SessionLength));
        return box;
    }

    public static int Length(ComboBox box) => Lengths[Math.Max(0, box.SelectedIndex)];
    public static void Select(ComboBox box, int length) => box.SelectedIndex = Math.Max(0, Array.IndexOf(Lengths, length));

    public static string Counter(int number, int length) =>
        length == 0 ? $"Entraînement libre · note {number}" : $"Question {number}/{length}";

    public static string Summary(int score, int done) => done == 0
        ? "Séance arrêtée. Aucune réponse donnée."
        : $"Séance terminée : {score} juste(s) sur {done} réponse(s).";

    public static void Remember(int category, int level, int rows, int length)
    {
        var s = Store.Settings;
        (s.LastCategory, s.LastLevel, s.LastRows, s.SessionLength) = (category, level, rows, length);
        try { _ = Store.SaveSettingsAsync(); }
        catch (Exception e) { Log(e); }
    }

    /// <summary>Message compréhensible ; le détail technique va dans erreurs.log.</summary>
    public static string Friendly(Exception e)
    {
        Log(e);
        return e switch
        {
            FileNotFoundException => e.Message,
            UnauthorizedAccessException or System.Runtime.InteropServices.COMException or IOException or NotSupportedException =>
                "Le micro ou un fichier ne répond pas. Vérifiez que le micro est branché et autorisé (Paramètres Windows > Confidentialité > Microphone), puis réessayez.",
            _ => "Une erreur inattendue s’est produite. Réessayez ; le détail est noté dans erreurs.log.",
        };
    }

    public static void Log(Exception e)
    {
        try { File.AppendAllText(Path.Combine(AppContext.BaseDirectory, "erreurs.log"), $"{DateTime.Now:s} {e}\n"); }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }
}
