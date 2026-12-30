using Accordeon_Project.Core;
using Microsoft.UI;
using Windows.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace Accordeon_Project.App;

/// <summary>« Séquences » : joue une suite ordonnée de notes, étape par étape, au micro.</summary>
public sealed class SequenceView : UserControl, IViewLifecycle
{
    /// <summary>Un préréglage : un nom lisible et la suite de notes attendues.</summary>
    sealed record Preset(string Name, string[] Notes, Melody? Melody = null);

    /// <summary>Convertit une mélodie du répertoire en préréglage (noms de notes).</summary>
    static Preset FromMelody(string name, Melody melody) =>
        new(name, melody.AllPositions().Select(p => Note.Name(p.Midi)).ToArray(), melody);

    static readonly Preset[] Presets =
    [
        new("Rangée de Sol", ["Sol4", "Si4", "Ré5", "Sol5"]),
        new("Do – Mi – Sol", ["Do4", "Mi4", "Sol4"]),
        new("Gamme montante Do", ["Do4", "Ré4", "Mi4", "Fa4", "Sol4"]),
        FromMelody("Hanter dro de Languidic (Thème A)", Melody.HanterDroLanguidicThemeA()),
        FromMelody("Hanter dro de Languidic (Complet)", Melody.HanterDroLanguidicComplet()),
        FromMelody("La Valse à Ollu (Thème A)", Melody.ValseAOlluThemeA()),
        FromMelody("La Valse à Ollu (Complet)", Melody.ValseAOlluComplet()),
    ];

    readonly ComboBox presets = new();
    readonly ComboBox measures = new();
    bool suppressMeasureEvent;
    readonly StackPanel chips = new() { Orientation = Orientation.Horizontal, Spacing = 8 };
    readonly ScrollViewer chipsScroller = new();
    readonly ProgressBar progress = new() { Minimum = 0, Maximum = 1, Height = 8 };
    readonly TextBlock status = new() { TextWrapping = TextWrapping.Wrap };
    readonly InfoBar feedback = new() { IsClosable = true };
    readonly Button start = new() { Content = "Commencer" };
    readonly Button reset = new() { Content = "Réinitialiser", IsEnabled = false };
    readonly Button listen = new() { Content = "Écouter" };
    readonly ComboBox listenSpeed = new();   // vitesse de lecture « Écouter »
    CancellationTokenSource? listenCancel;

    readonly SoundPlayer player = new();
    SequenceExercise? exercise;
    double threshold;
    bool active;
    int correctSteps;   // réussites du premier coup, pour le score en fin de séquence
    int generation;
    CancellationTokenSource cancel = new();
    Task listening = Task.CompletedTask;

    public SequenceView()
    {
        foreach (var preset in Presets) presets.Items.Add(preset.Name);
        presets.SelectedIndex = 0;
        presets.SelectionChanged += async (_, _) => await Guard(async () => { UpdateMeasures(); await Rebuild(); });
        measures.SelectionChanged += async (_, _) => await Guard(async () =>
        {
            if (suppressMeasureEvent || measures.SelectedIndex < 0) return;
            await Rebuild();
        });
        start.Click += async (_, _) => await Guard(Begin);
        reset.Click += async (_, _) => await Guard(async () => await Rebuild());
        listen.Click += async (_, _) => await Guard(ToggleListen);

        // Vitesse de lecture pour le bouton « Écouter » : 50 %, 75 %, 100 % (défaut).
        foreach (var item in new[] { "50 %", "75 %", "100 %" }) listenSpeed.Items.Add(item);
        listenSpeed.SelectedIndex = 2;
        listenSpeed.MinWidth = 90;
        listenSpeed.VerticalAlignment = VerticalAlignment.Center;

        // Empilement vertical unique : chaque élément occupe sa propre ligne,
        // ce qui évite toute superposition (puces/ComboBox, ProgressBar/bouton).
        chipsScroller.Content = chips;
        chipsScroller.HorizontalScrollMode = ScrollMode.Auto;
        chipsScroller.HorizontalScrollBarVisibility = ScrollBarVisibility.Auto;
        var layout = new StackPanel { Spacing = 12, VerticalAlignment = VerticalAlignment.Top };
        var listenRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        listenRow.Children.Add(listen);
        listenRow.Children.Add(listenSpeed);
        foreach (UIElement e in new UIElement[] { presets, measures, chipsScroller, progress, start, listenRow, reset, status, feedback })
            layout.Children.Add(e);
        Content = Responsive.Wrap(new Grid
        {
            Padding = new Thickness(24),
            Children = { layout },
        }, 700);
        UpdateMeasures();
        exercise = Build();
        Draw();
    }

    /// <summary>Construit l'exercice pour le préréglage choisi.</summary>
    async Task Rebuild()
    {
        await Stop();
        exercise = Build();
        active = false;
        start.IsEnabled = true;
        reset.IsEnabled = false;
        feedback.IsOpen = false;
        Draw();
    }

    /// <summary>Active et remplit le ComboBox « Mesure » uniquement si le préréglage vient d'une mélodie.</summary>
    void UpdateMeasures()
    {
        suppressMeasureEvent = true;
        try
        {
            measures.Items.Clear();
            if (Presets[Math.Max(0, presets.SelectedIndex)].Melody is not { } melody)
            {
                measures.Visibility = Visibility.Collapsed;
                measures.IsEnabled = false;
                return;
            }
            measures.Visibility = Visibility.Visible;
            measures.IsEnabled = true;
            measures.Items.Add("Toutes les mesures");
            foreach (var m in melody.MeasureNumbers)
                measures.Items.Add($"Mesure {m}");
            measures.SelectedIndex = 0;
        }
        finally
        {
            suppressMeasureEvent = false;
        }
    }

    /// <summary>Fait défiler horizontalement pour garder la puce courante visible.</summary>
    void ScrollChipIntoView(FrameworkElement chip)
    {
        chipsScroller.UpdateLayout();
        var p = chip.TransformToVisual(chipsScroller).TransformPoint(new Windows.Foundation.Point(0, 0));
        double viewport = chipsScroller.ViewportWidth;
        if (viewport <= 0) return;
        double target = Math.Max(0, p.X - (viewport - chip.ActualWidth) / 2);
        if (Math.Abs(target - chipsScroller.HorizontalOffset) > 1)
            chipsScroller.ChangeView(target, null, null);
    }

    /// <summary>Surbrille (ou restaure) la puce d'index donné pendant la lecture « Écouter ».</summary>
    void SetChipHighlight(int index, bool highlighted)
    {
        if (index < 0 || index >= chips.Children.Count) return;
        if (chips.Children[index] is not Border chip) return;
        chip.Background = highlighted
            ? new SolidColorBrush(Windows.UI.Color.FromArgb(255, 0, 95, 184))
            : new SolidColorBrush(Windows.UI.Color.FromArgb(40, 128, 128, 128));
        chip.BorderThickness = new Thickness(highlighted ? 2 : 1);
        if (chip.Child is TextBlock t)
        {
            t.Foreground = highlighted
                ? new SolidColorBrush(Colors.White)
                : (Brush)Application.Current.Resources["TextFillColorPrimaryBrush"];
            t.FontWeight = highlighted ? new FontWeight(600) : new FontWeight(400);
        }
        if (highlighted) ScrollChipIntoView(chip);
    }

    SequenceExercise Build()
    {
        var preset = Presets[Math.Max(0, presets.SelectedIndex)];
        if (preset.Melody is { } melody && measures.SelectedIndex > 0)
        {
            var m = melody.MeasureNumbers[measures.SelectedIndex - 1];
            return new SequenceExercise(melody.PositionsOfMeasure(m));
        }
        return new SequenceExercise(preset.Notes
            .Select(name => Keyboard.RightHand.First(k => Note.Name(k.Midi) == name)));
    }

    async Task Begin()
    {
        await Stop();
        exercise = Build();
        exercise.Reset();
        correctSteps = 0;
        active = true;
        start.IsEnabled = false;
        reset.IsEnabled = true;
        feedback.IsOpen = false;
        var microphone = MicService.Shared.GetOrStart();
        Show("Silence un instant : j'écoute le bruit de la pièce (2 secondes).", InfoBarSeverity.Informational);
        await Task.Run(() =>
        {
            microphone.Flush();
            double noise = NoteAnalyzer.Rms(NoteAnalyzer.HighPass(microphone.Read(2), microphone.SampleRate));
            threshold = Math.Max(noise * Store.Settings.Sensitivity, 0.002);
        });
        if (!active) return;
        Show($"Jouez la séquence : {string.Join(" → ", exercise.Sequence.Select(k => Note.Name(k.Midi)))}.", InfoBarSeverity.Informational);
        Draw();
        Listen();
    }

    /// <summary>Joue la séquence affichée note par note ; un second clic arrête la lecture.</summary>
    async Task ToggleListen()
    {
        // Déjà en cours de lecture : on arrête.
        if (listenCancel is not null)
        {
            listenCancel.Cancel();
            return;
        }
        // Désactive l'écoute micro pendant la lecture (pas d'auto-déclenchement sur les haut-parleurs).
        await Stop();
        var preset = Presets[Math.Max(0, presets.SelectedIndex)];
        // Facteur de vitesse issu du sélecteur (50 % → ×2, 75 % → ÷0,75).
        double speed = listenSpeed.SelectedIndex switch { 0 => 0.5, 1 => 0.75, _ => 1.0 };
        // Durée de chaque note : tempo + durée relative pour une mélodie, 500 ms sinon.
        var delays = new List<int>();
        if (preset.Melody is { } melody)
        {
            var notes = measures.SelectedIndex > 0
                ? melody.Notes.Where(n => n.Measure == melody.MeasureNumbers[measures.SelectedIndex - 1]).ToList()
                : melody.Notes;
            double beatMs = 60000.0 / melody.TempoBpm;
            foreach (var n in notes) delays.Add((int)(n.Duration * beatMs));
        }
        else
        {
            foreach (var _ in preset.Notes) delays.Add(500);
        }
        var sequence = Build().Sequence;   // séquence affichée (mesure filtrée incluse)
        listen.Content = "Stop";
        start.IsEnabled = false;
        reset.IsEnabled = false;
        listenCancel = new CancellationTokenSource();
        var token = listenCancel.Token;
        int highlighted = -1;   // index de la puce actuellement surbrillée
        try
        {
            for (int i = 0; i < sequence.Count; i++)
            {
                token.ThrowIfCancellationRequested();
                SetChipHighlight(highlighted, false);   // retire la surbrillance précédente
                highlighted = i;
                SetChipHighlight(i, true);
                player.Play(sequence[i]);
                await Task.Delay((int)((i < delays.Count ? delays[i] : 500) / speed), token);
            }
        }
        catch (OperationCanceledException) { }
        finally
        {
            SetChipHighlight(highlighted, false);
            listen.Content = "Écouter";
            listenCancel = null;
            start.IsEnabled = true;
        }
    }

    /// <summary>Boucle d'écoute : détecte chaque note puis la compare à l'étape courante.</summary>
    void Listen()
    {
        var microphone = MicService.Shared.GetOrStart();
        var token = cancel.Token;
        var ui = DispatcherQueue;
        listening = Task.Run(async () =>
        {
            try
            {
                while (!token.IsCancellationRequested && active)
                {
                    var listener = new AnswerListener(microphone.SampleRate, threshold, Store.Settings.A4);
                    microphone.Flush();
                    Analysis? heard = null;
                    while (!token.IsCancellationRequested && heard is null)
                    {
                        var block = microphone.Read(0.1);
                        heard = listener.Push(block);
                    }
                    if (heard is null) break;
                    var result = heard;
                    ui.TryEnqueue(() => Submit(result));
                    // laisse la note s'éteindre avant la détection suivante
                    for (int i = 0; i < 6 && !token.IsCancellationRequested && active; i++)
                        await Task.Delay(100);
                }
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception e)
            {
                ui.TryEnqueue(async () =>
                {
                    Practice.Log(e);
                    Show(Practice.Friendly(e), InfoBarSeverity.Error);
                    active = false;
                    start.IsEnabled = true;
                    await MicService.Shared.ResetAsync();
                });
            }
        });
    }

    /// <summary>Traite une détection sur le fil d'interface.</summary>
    void Submit(Analysis result)
    {
        if (!active || exercise is null || exercise.Current is not { } expected) return;
        bool correct = result.Midi == expected.Midi;
        if (correct && Math.Abs(result.Cents) > Store.Settings.Tolerance)
        {
            Show($"Bonne note, mais {(result.Cents > 0 ? "trop haute" : "trop basse")} de {Math.Abs(result.Cents):F0} cents.",
                InfoBarSeverity.Warning);
            Draw();
            return;
        }
        // Testé AVANT Submit : Submit remet CurrentStepErrors à 0 en avançant d'étape.
        var firstTry = exercise.CurrentStepErrors == 0;
        exercise.Submit(result.Midi);
        if (correct)
        {
            if (firstTry) correctSteps++;
            player.Play(expected);
            if (exercise.IsCompleted)
            {
                active = false;
                start.IsEnabled = true;
                Show(exercise.Summary(), InfoBarSeverity.Success);
                try
                {
                    var preset = Presets[Math.Max(0, presets.SelectedIndex)];
                    var name = preset.Name;
                    if (preset.Melody is { } melody && measures.SelectedIndex > 0)
                        name += $" — Mesure {melody.MeasureNumbers[measures.SelectedIndex - 1]}";
                    Store.Journal.AddAsync(new Session(DateTime.Now, name, correctSteps, exercise.Sequence.Count));
                    Practice.ActiveSession?.Record(ActivityKind.Application, correctSteps, exercise.Sequence.Count);
                }
                catch (Exception e) { Practice.Log(e); }
            }
            else Show($"Juste : {Note.Name(result.Midi)}.", InfoBarSeverity.Success);
        }
        else Show($"Non, la note attendue est {Note.Name(expected.Midi)}.", InfoBarSeverity.Error);
        Draw();
    }

    /// <summary>Redessine les puces de notes, la progression et le statut.</summary>
    void Draw()
    {
        chips.Children.Clear();
        if (exercise is null) return;
        for (int i = 0; i < exercise.Sequence.Count; i++)
        {
            bool current = active && i == exercise.CurrentIndex;
            bool done = i < exercise.CompletedSteps;
            var chip = new Border
            {
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(12, 6, 12, 6),
                Background = current
                    ? new SolidColorBrush(Windows.UI.Color.FromArgb(255, 0, 95, 184))
                    : done
                        ? new SolidColorBrush(Windows.UI.Color.FromArgb(255, 60, 160, 90))
                        : new SolidColorBrush(Windows.UI.Color.FromArgb(40, 128, 128, 128)),
                BorderBrush = (Brush)Application.Current.Resources["TextFillColorPrimaryBrush"],
                BorderThickness = new Thickness(current ? 2 : 1),
            };
            var position = exercise.Sequence[i];
            chip.Child = new TextBlock
            {
                // Deux lignes compactes : nom de la note, puis bouton et sens du soufflet.
                Text = $"{Note.Name(position.Midi)}\n{position.Button} · {(position.Bellows == "Poussé" ? "P" : "T")}",
                Foreground = current || done
                    ? new SolidColorBrush(Colors.White)
                    : (Brush)Application.Current.Resources["TextFillColorPrimaryBrush"],
                FontWeight = current ? new FontWeight(600) : new FontWeight(400),
            };
            chips.Children.Add(chip);
            if (current) ScrollChipIntoView(chip);
        }
        progress.Value = exercise.Progress;
        status.Text = active || exercise.IsCompleted
            ? exercise.Summary()
            : "Choisissez une séquence puis cliquez sur « Commencer ».";
    }

    /// <summary>Arrête l'écoute en cours sans libérer les ressources.</summary>
    public async Task Stop()
    {
        active = false;
        generation++;
        cancel.Cancel();
        try { await listening; }
        catch (Exception e) { Practice.Log(e); }
        cancel = new CancellationTokenSource();
    }

    /// <summary>Cycle de vie : rien à préparer à l'entrée ; à la sortie, on interrompt l'écoute en cours.</summary>
    public void OnEnter() { }
    public void OnLeave() => _ = Stop();

    /// <summary>Libère les ressources (micro, écoute, lecteur).</summary>
    public void Release()
    {
        generation++;
        cancel.Cancel();
        try { listening.Wait(1000); }
        catch (Exception e) { Practice.Log(e); }
        player.Dispose();
    }

    /// <summary>Relâche le micro partagé après un changement de réglage dans Paramètres.</summary>
    public async Task ResetMic() => await MicService.Shared.ResetAsync();

    async Task Guard(Func<Task> action)
    {
        try { await action(); }
        catch (Exception e) { Practice.Log(e); Show(Practice.Friendly(e), InfoBarSeverity.Error); }
    }

    void Show(string message, InfoBarSeverity severity)
    {
        feedback.Title = "";
        feedback.Message = message;
        feedback.Severity = severity;
        feedback.IsOpen = true;
    }
}