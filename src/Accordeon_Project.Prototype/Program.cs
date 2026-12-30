using System.Globalization;
using System.Text;
using Accordeon_Project.Core;

Console.OutputEncoding = Encoding.UTF8;
var fr = CultureInfo.GetCultureInfo("fr-FR");

string choice = args.FirstOrDefault() ?? Menu();
try
{
    switch (choice)
    {
        case "1": Guided(); break;
        case "2": Free(); break;
        case "3": Reanalyze(); break;
        case "4": RunSelfTest(); break;
        case "5": RecordLeft(); break;
        case "6": RecordChords(); break;
    }
}
catch (Exception e)
{
    Console.WriteLine($"\nErreur : {e.Message}");
    File.AppendAllText("erreurs.log", $"{DateTime.Now:s} {e}\n");
    Console.WriteLine("Détail enregistré dans erreurs.log.");
}

static string Menu()
{
    Console.WriteLine("Accordéon Project - prototype de reconnaissance\n");
    Console.WriteLine("1. Test guidé des 60 positions de la main droite");
    Console.WriteLine("2. Écoute libre");
    Console.WriteLine("3. Réanalyser des enregistrements");
    Console.WriteLine("4. Auto-test sans micro");
    Console.WriteLine("5. Enregistrer la main gauche (24 sons)");
    Console.WriteLine("6. Enregistrer tous les accords de la main droite (reprise possible)");
    Console.Write("\nVotre choix : ");
    return Console.ReadLine()?.Trim() ?? "";
}

double Calibrate(Microphone mic)
{
    Console.WriteLine($"Micro : {mic.SampleRate} Hz, mode {(mic.Raw ? "brut" : "normal")}");
    Console.WriteLine("Calibration : silence pendant 3 secondes...");
    Thread.Sleep(500);
    mic.Flush();
    double noise = NoteAnalyzer.Rms(NoteAnalyzer.HighPass(mic.Read(3), mic.SampleRate));
    double threshold = Math.Max(noise * 3, 0.002);
    Console.WriteLine($"Bruit de fond {noise:F4}, seuil {threshold:F4}\n");
    return threshold;
}

/// Attend une attaque au-dessus du seuil, puis enregistre la note tenue.
static float[]? Capture(Microphone mic, double threshold)
{
    mic.Flush();
    var limit = DateTime.UtcNow.AddSeconds(15);
    while (DateTime.UtcNow < limit)
    {
        if (NoteAnalyzer.Rms(NoteAnalyzer.HighPass(mic.Read(0.05), mic.SampleRate)) < threshold) continue;
        mic.Read(0.15); // on écarte l'attaque
        return mic.Read(1.5);
    }
    return null;
}

void Guided()
{
    using var mic = new Microphone();
    double threshold = Calibrate(mic);
    string folder = Path.Combine("resultats", DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss"));
    Directory.CreateDirectory(folder);
    string csv = Path.Combine(folder, "rapport.csv");
    File.WriteAllText(csv, "bouton;sens;attendu;detecte;hz;cents;clarte;resultat\n", Encoding.UTF8);

    var keys = Keyboard.RightHand;
    var results = new List<(int Expected, Analysis? Found)>();
    for (int i = 0; i < keys.Count; i++)
    {
        var key = keys[i];
        Console.WriteLine($"[{i + 1}/{keys.Count}]  Bouton {key.Button}  -  {key.Bellows}  -  {Note.Name(key.Midi)}");
        Console.WriteLine("Jouez la note seule, maintenez-la bien pendant au moins 3 secondes, puis relâchez.");
        var samples = CaptureStable(mic, threshold);
        var found = samples is null ? null : NoteAnalyzer.Analyze(samples, mic.SampleRate, threshold);
        Console.WriteLine(found is null
            ? "  Aucune note stable détectée."
            : $"  Entendu {Note.Name(found.Midi)} ({found.Hz.ToString("F1", fr)} Hz, {found.Cents:+0;-0;0} cents) : {(found.Midi == key.Midi ? "OK" : "DIFFÉRENT")}");

        Console.Write("Entrée = suivant, R = refaire, Q = arrêter : ");
        string answer = Console.ReadLine()?.Trim().ToUpperInvariant() ?? "Q";
        if (answer == "R") { i--; continue; }

        results.Add((key.Midi, found));
        if (samples is not null)
            WavFile.Write(Path.Combine(folder, $"{i + 1:00}_{key.Midi}.wav"), samples, mic.SampleRate);
        File.AppendAllText(csv, string.Join(';', key.Button, key.Bellows, Note.Name(key.Midi),
            found is null ? "" : Note.Name(found.Midi), found?.Hz.ToString("F2", fr), found?.Cents.ToString("F0", fr),
            found?.Clarity.ToString("F2", fr), found?.Midi == key.Midi ? "OK" : "ECHEC") + "\n", Encoding.UTF8);
        Console.WriteLine();
        if (answer == "Q") break;
    }
    Summary(results);
    Console.WriteLine($"Rapport : {Path.GetFullPath(csv)}");
}

static void Summary(List<(int Expected, Analysis? Found)> results)
{
    if (results.Count == 0) return;
    int ok = results.Count(r => r.Found?.Midi == r.Expected);
    int octave = results.Count(r => r.Found is { } f && f.Midi != r.Expected && (f.Midi - r.Expected) % 12 == 0);
    int none = results.Count(r => r.Found is null);
    Console.WriteLine($"\n{ok}/{results.Count} correctes ({100.0 * ok / results.Count:F0} %). " +
                      $"Erreurs d'octave : {octave}. Sans détection : {none}. Autres : {results.Count - ok - octave - none}.");
    var cents = results.Where(r => r.Found?.Midi == r.Expected).Select(r => r.Found!.Cents).Order().ToList();
    if (cents.Count > 0) Console.WriteLine($"Écart médian par rapport à La4 = 440 Hz : {cents[cents.Count / 2]:+0;-0;0} cents");
}

void RecordLeft()
{
    using var mic = new Microphone();
    double threshold = Calibrate(mic);
    string folder = Path.Combine("resultats-gauche", DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss"));
    Directory.CreateDirectory(folder);
    var keys = LeftHand.All.OrderBy(k => k.Position.Bellows).ThenByDescending(k => k.Bass).ToList();
    for (int i = 0; i < keys.Count; i++)
    {
        var key = keys[i];
        Console.WriteLine($"[{i + 1}/24] {key.Position.Button}  -  {key.Position.Bellows}  -  {key.Kind} {key.Name}");
        Console.WriteLine("Jouez ce bouton SEUL et tenez-le 2 secondes...");
        var samples = Capture(mic, threshold);
        if (samples is not null)
            WavFile.Write(Path.Combine(folder, $"{i + 1:00}_{key.Position.Bellows}_{key.Kind}_{key.Name}.wav"), samples, mic.SampleRate);
        Console.Write((samples is null ? "Rien entendu. " : "Enregistré. ") + "Entrée = suivant, R = refaire, Q = arrêter : ");
        string answer = Console.ReadLine()?.Trim().ToUpperInvariant() ?? "Q";
        if (answer == "Q") break;
        if (answer == "R") i--;
    }
    Console.WriteLine($"Enregistrements : {Path.GetFullPath(folder)}");
}

void RecordChords()
{
    using var mic = new Microphone();
    double threshold = Calibrate(mic);
    string folder = Path.Combine("resultats-accords", "tous");
    Directory.CreateDirectory(folder);
    bool redo = false;
    // Tous les accords, dans une position courte du milieu du clavier.
    var chords = Chords.All;
    for (int i = 0; i < chords.Count; i++)
    {
        // Déjà enregistré lors d'une séance précédente : on passe au suivant.
        if (Directory.GetFiles("resultats-accords", $"*_{chords[i].Bellows}_{chords[i].Chord}_*.wav", SearchOption.AllDirectories).Length > 0 && !redo) continue;
        redo = false;
        int fewest = chords[i].Voicings.Min(v => v.Buttons.Count); // 4 pour les accords de septième
        var short3 = chords[i].Voicings.Where(v => v.Buttons.Count == fewest).ToList();
        var voicing = short3[short3.Count / 2];
        string buttons = string.Join(" ", voicing.Buttons.Select(p => p.Button));
        Console.WriteLine($"[{i + 1}/{chords.Count}]  Jouez : {voicing.Chord}  -  {voicing.Bellows}  -  boutons {buttons}");
        Console.WriteLine("Enfoncez les boutons ensemble et tenez l'accord au moins 4 secondes...");

        var samples = CaptureStable(mic, threshold);
        if (samples is not null)
        {
            WavFile.Write(Path.Combine(folder, $"{i + 1:00}_{voicing.Bellows}_{voicing.Chord}_{buttons.Replace(' ', '-')}.wav"), samples, mic.SampleRate);
            Console.WriteLine($"  Enregistré : {voicing.Chord} ({voicing.Bellows.ToLower()})");
        }
        else Console.WriteLine("  Pas d'accord tenu entendu.");

        Console.Write("Relâchez. Entrée = suivant, R = refaire, Q = arrêter : ");
        string answer = Console.ReadLine()?.Trim().ToUpperInvariant() ?? "Q";
        if (answer == "Q") break;
        if (answer == "R") { redo = true; i--; }
        Console.WriteLine();
    }
    int done = chords.Count(c => Directory.GetFiles("resultats-accords", $"*_{c.Bellows}_{c.Chord}_*.wav", SearchOption.AllDirectories).Length > 0);
    Console.WriteLine($"{done}/{chords.Count} accords enregistrés.");
    Console.WriteLine($"Enregistrements : {Path.GetFullPath(folder)}");
}

/// Attend le son, patiente 2 secondes pour qu'il soit stable, puis enregistre 1 seconde.
static float[]? CaptureStable(Microphone mic, double threshold)
{
    bool Loud(float[] x) => NoteAnalyzer.Rms(NoteAnalyzer.HighPass(x, mic.SampleRate)) >= threshold;
    mic.Flush();
    var limit = DateTime.UtcNow.AddSeconds(30);
    while (DateTime.UtcNow < limit)
    {
        if (!Loud(mic.Read(0.05))) continue;
        Console.WriteLine("  Je vous entends, tenez...");
        mic.Read(2);
        var samples = mic.Read(1);
        if (Loud(samples[^(mic.SampleRate / 5)..])) return samples;
        Console.WriteLine("  Le son s'est arrêté trop tôt, rejouez.");
    }
    return null;
}

void Free()
{
    using var mic = new Microphone();
    double threshold = Calibrate(mic);
    Console.WriteLine("Jouez. Appuyez sur une touche pour arrêter.");
    mic.Flush();
    var window = new List<float>();
    while (!Console.KeyAvailable)
    {
        window.AddRange(mic.Read(0.1));
        int size = (int)(mic.SampleRate * 0.3);
        if (window.Count > size) window.RemoveRange(0, window.Count - size);
        var a = NoteAnalyzer.Analyze([.. window], mic.SampleRate, threshold);
        Console.Write(a is null ? $"\r{"-",-50}" : $"\r{Note.Name(a.Midi),-6} {a.Hz,8:F1} Hz {a.Cents,4:+0;-0;0} cents      ");
    }
    Console.ReadKey(true);
    Console.WriteLine();
}

void Reanalyze()
{
    Console.Write("Dossier des enregistrements : ");
    string folder = args.ElementAtOrDefault(1) ?? Console.ReadLine()?.Trim().Trim('"') ?? "";
    var results = Directory.GetFiles(folder, "*.wav").Order().Select(path =>
    {
        var (samples, rate) = WavFile.Read(path);
        int expected = int.Parse(Path.GetFileNameWithoutExtension(path).Split('_')[1]);
        return (expected, NoteAnalyzer.Analyze(samples, rate));
    }).ToList();
    Summary(results);
}

static void RunSelfTest()
{
    var (passed, total, failures) = SelfTest.Run();
    foreach (var f in failures) Console.WriteLine($"ÉCHEC : {f}");
    Console.WriteLine($"{passed}/{total} vérifications réussies.");
    Environment.ExitCode = failures.Count == 0 ? 0 : 1;
}
