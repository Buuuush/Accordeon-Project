using Accordeon_Project.Core;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Windows.Media.Core;
using Windows.Media.Playback;

namespace Accordeon_Project.App;

/// <summary>
/// Vue d'enregistrement guidé des sons de l'accordéon, entièrement en C# (sans XAML).
/// Trois modes : main droite (60 positions), main gauche (24 boutons) et accords.
/// Pour chaque son : calibration du seuil de bruit, consigne affichée, capture d'une
/// note tenue via <see cref="SoundRecorderService"/>, puis réécoute du fichier WAV écrit.
/// </summary>
public sealed class SoundRecorderView : UserControl, IViewLifecycle
{
    /// <summary>Les trois séances d'enregistrement proposées.</summary>
    enum Mode
    {
        MainDroite,
        MainGauche,
        Accords,
    }

    readonly SoundRecorderService recorder = new(MicService.Shared);
    readonly MediaPlayer player = new();
    readonly DispatcherQueue dispatcher = DispatcherQueue.GetForCurrentThread();
    /// <summary>Ordre d'affichage des sons de la main gauche (mêmes clés que le prototype).</summary>
    readonly List<LeftKey> leftOrdered = LeftHand.All
        .OrderBy(k => k.Position.Bellows).ThenByDescending(k => k.Bass).ToList();

    // Champs d'état de la séance en cours.
    Mode mode;
    int index;                          // position courante dans la liste des sons
    float threshold = -1;                // seuil de déclenchement (RMS filtré), -1 = non calibré
    string? lastFile;                    // chemin du dernier WAV écrit, pour « Réécouter »
    CancellationTokenSource? cancellation;

    // Contrôles affichés.
    readonly ComboBox modes = new();
    readonly Button calibrate = new() { Content = "Calibrer le micro" };
    readonly TextBlock thresholdText = new() { Text = "Seuil : non calibré" };
    readonly TextBlock progressText = new() { Text = "Prêt à enregistrer.", TextWrapping = TextWrapping.Wrap };
    readonly TextBlock instruction = new() { TextWrapping = TextWrapping.Wrap };
    readonly Button record = new() { Content = "Enregistrer", Visibility = Visibility.Collapsed };
    readonly Button stop = new() { Content = "Arrêter", Visibility = Visibility.Collapsed };
    readonly Button replay = new() { Content = "Réécouter", Visibility = Visibility.Collapsed };
    readonly Button redo = new() { Content = "Refaire", Visibility = Visibility.Collapsed };
    readonly Button prev = new() { Content = "Précédent" };
    readonly Button next = new() { Content = "Suivant" };

    public SoundRecorderView()
    {
        // Sélecteur de mode : chaque entrée porte un Mode dans sa propriété Tag.
        modes.Items.Add(new ComboBoxItem { Content = "Main droite (60 sons)", Tag = Mode.MainDroite });
        modes.Items.Add(new ComboBoxItem { Content = "Main gauche (24 sons)", Tag = Mode.MainGauche });
        modes.Items.Add(new ComboBoxItem { Content = "Accords", Tag = Mode.Accords });
        modes.SelectedIndex = 0;
        modes.SelectionChanged += (_, _) => StartSession();

        calibrate.Click += (_, _) => _ = CalibrateAsync();
        record.Click += (_, _) => _ = RecordCurrentAsync();
        stop.Click += (_, _) => cancellation?.Cancel();
        replay.Click += (_, _) => ReplayLast();
        redo.Click += (_, _) => RedoCurrent();
        prev.Click += (_, _) => Navigate(-1);
        next.Click += (_, _) => Navigate(+1);

        var panel = new StackPanel { Spacing = 6 };
        panel.Children.Add(new TextBlock { Text = "Enregistrement guidé des sons", FontSize = 20 });
        panel.Children.Add(modes);
        panel.Children.Add(calibrate);
        panel.Children.Add(thresholdText);
        panel.Children.Add(progressText);
        panel.Children.Add(instruction);
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        foreach (var b in new[] { prev, record, stop, replay, redo, next }) buttons.Children.Add(b);
        panel.Children.Add(buttons);

        Content = new ScrollViewer { Content = panel, Padding = new Thickness(16) };
    }

    /// <summary>Liste des consignes à enregistrer pour le mode choisi.</summary>
    List<string> Consignes() => mode switch
    {
        // Main droite : bouton, sens de la souffetterie et note attendue.
        Mode.MainDroite => Keyboard.RightHand
            .Select(k => $"Bouton {k.Button}  -  {k.Bellows}  -  note {Note.Name(k.Midi)} : jouez-la seule et tenez-la au moins 3 secondes.")
            .ToList(),
        // Main gauche : bouton, type (basse/accord) et nom.
        Mode.MainGauche => leftOrdered
            .Select(k => $"Bouton {k.Position.Button}  -  {k.Position.Bellows}  -  {k.Kind} {k.Name} : jouez ce bouton SEUL et tenez-le 2 secondes.")
            .ToList(),
        // Accords : même choix du renversement le plus court que le prototype console.
        Mode.Accords => Chords.All
            .Select(c =>
            {
                int fewest = c.Voicings.Min(v => v.Buttons.Count);
                var shortOnes = c.Voicings.Where(v => v.Buttons.Count == fewest).ToList();
                var voicing = shortOnes[shortOnes.Count / 2];
                string buttons = string.Join(" ", voicing.Buttons.Select(p => p.Button));
                return $"Jouez : {voicing.Chord}  -  {voicing.Bellows}  -  boutons {buttons} : enfoncez les boutons ensemble et tenez au moins 4 secondes.";
            })
            .ToList(),
        _ => [],
    };

    /// <summary>Chemin du fichier WAV du son n° i, dans le dossier attendu par les autres vues.</summary>
    string CurrentPath(int i)
    {
        string stamp = DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss");
        return mode switch
        {
            Mode.MainDroite => Path.Combine("resultats", stamp, $"{i + 1:00}_{Keyboard.RightHand[i].Midi}.wav"),
            Mode.MainGauche => Path.Combine("resultats-gauche", stamp,
                $"{i + 1:00}_{leftOrdered[i].Position.Bellows}_{leftOrdered[i].Kind}_{leftOrdered[i].Name}.wav"),
            Mode.Accords => Path.Combine("resultats-accords", "tous", $"{i + 1:00}_accord_{i}.wav"),
            _ => throw new InvalidOperationException(),
        };
    }

    /// <summary>(Re)démarre la séance : affiche la consigne du son courant.</summary>
    void StartSession()
    {
        cancellation?.Cancel(); // interrompt une capture en cours avant de changer de mode
        mode = ((ComboBoxItem)modes.SelectedItem).Tag is Mode m ? m : Mode.MainDroite;
        index = 0;
        lastFile = null;
        replay.IsEnabled = false;
        ShowCurrent();
    }

    /// <summary>« Refaire » : revient au son précédent (le dernier enregistré) pour le
    /// réenregistrer. La séance a en effet avancé automatiquement après chaque
    /// enregistrement réussi ; mode, seuil et dernier fichier écoutable sont conservés.</summary>
    void RedoCurrent()
    {
        cancellation?.Cancel(); // interrompt une éventuelle capture en cours
        if (index > 0) index--;
        redo.Visibility = Visibility.Collapsed;
        record.Visibility = threshold >= 0 ? Visibility.Visible : Visibility.Collapsed;
        ShowCurrent();
    }

    /// <summary>Navigation manuelle « Précédent » / « Suivant » : décale la position
    /// courante sans réinitialiser la séance (mode, seuil et dernier fichier écoutable
    /// sont conservés). Une capture en cours est interrompue.</summary>
    void Navigate(int delta)
    {
        cancellation?.Cancel(); // interrompt une éventuelle capture en cours
        int total = Consignes().Count;
        index = Math.Clamp(index + delta, 0, total);
        redo.Visibility = Visibility.Collapsed;
        record.Visibility = threshold >= 0 ? Visibility.Visible : Visibility.Collapsed;
        ShowCurrent();
    }

    /// <summary>Affiche la consigne et la progression « X / N » du son courant, puis
    /// synchronise l'état des boutons de navigation.</summary>
    void ShowCurrent()
    {
        var consignes = Consignes();
        if (consignes.Count == 0) return;
        if (index >= consignes.Count)
        {
            instruction.Text = "Séance terminée : tous les sons ont été passés en revue.";
            progressText.Text = $"{consignes.Count} / {consignes.Count}";
            record.IsEnabled = false;
        }
        else
        {
            record.IsEnabled = true;
            progressText.Text = $"[{index + 1} / {consignes.Count}]";
            instruction.Text = consignes[index];
            replay.IsEnabled = lastFile is not null;
        }
        UpdateNavigation();
    }

    /// <summary>Active ou désactive « Précédent » / « Suivant » selon la position
    /// courante dans la séance.</summary>
    void UpdateNavigation()
    {
        int total = Consignes().Count;
        prev.IsEnabled = index > 0;
        next.IsEnabled = index < total - 1;
    }

    /// <summary>Calibre le seuil de bruit : mesure le silence ambiant pendant 3 secondes.</summary>
    async Task CalibrateAsync()
    {
        cancellation = new CancellationTokenSource();
        calibrate.IsEnabled = false;
        try
        {
            var progress = new Progress<string>(message => dispatcher.TryEnqueue(() => progressText.Text = message));
            double value = await recorder.CalibrateAsync(cancellation.Token, progress);
            threshold = (float)value;
            dispatcher.TryEnqueue(() =>
            {
                thresholdText.Text = $"Seuil : {value:F4} — micro prêt.";
                record.Visibility = Visibility.Visible;
            });
        }
        catch (OperationCanceledException) { /* calibration interrompue par l'utilisateur */ }
        finally
        {
            dispatcher.TryEnqueue(() => calibrate.IsEnabled = true);
        }
    }

    /// <summary>Enregistre le son courant : attente de l'attaque, capture, écriture du WAV.</summary>
    async Task RecordCurrentAsync()
    {
        if (threshold < 0)
        {
            progressText.Text = "Calibrez d'abord le micro.";
            return;
        }
        cancellation = new CancellationTokenSource();
        record.Visibility = Visibility.Collapsed;
        stop.Visibility = Visibility.Visible;
        redo.Visibility = Visibility.Collapsed;
        try
        {
            var progress = new Progress<string>(message => dispatcher.TryEnqueue(() => progressText.Text = message));
            string? path = await recorder.RecordAsync(CurrentPath(index), threshold, progress, cancellation.Token);
            if (path is null)
            {
                dispatcher.TryEnqueue(() => progressText.Text = "Aucun son tenu entendu dans les 30 secondes.");
            }
            else
            {
                lastFile = path;
                dispatcher.TryEnqueue(() =>
                {
                    index++; // passe au son suivant : la séance n'est plus bloquée sur le premier son
                    ShowCurrent();
                    progressText.Text = $"Enregistré : {path}  —  {progressText.Text}";
                });
            }
        }
        catch (OperationCanceledException)
        {
            dispatcher.TryEnqueue(() => progressText.Text = "Enregistrement annulé.");
        }
        finally
        {
            dispatcher.TryEnqueue(() =>
            {
                stop.Visibility = Visibility.Collapsed;
                record.Visibility = threshold >= 0 ? Visibility.Visible : Visibility.Collapsed;
                redo.Visibility = Visibility.Visible;
                replay.IsEnabled = lastFile is not null;
            });
        }
    }

    /// <summary>Réécoute le dernier fichier WAV écrit, en le préparant dans le dossier temporaire.</summary>
    void ReplayLast()
    {
        if (lastFile is null || !File.Exists(lastFile)) return;
        try
        {
            var (samples, rate) = WavFile.Read(lastFile);
            string folder = Path.Combine(Path.GetTempPath(), "Accordeon_Project");
            Directory.CreateDirectory(folder);
            string prepared = Path.Combine(folder, Path.GetFileName(lastFile));
            player.Source = null;
            WavFile.Write(prepared, samples, rate);
            player.Source = MediaSource.CreateFromUri(new Uri(prepared));
            player.Play();
        }
        catch (Exception e)
        {
            progressText.Text = $"Lecture impossible : {e.Message}";
        }
    }

    /// <summary>À l'entrée dans la vue : rien à faire de particulier.</summary>
    public void OnEnter() { }

    /// <summary>À la sortie de la vue : annule la calibration ou la capture en cours.</summary>
    public void OnLeave()
    {
        cancellation?.Cancel();
        player.Pause();
    }
}