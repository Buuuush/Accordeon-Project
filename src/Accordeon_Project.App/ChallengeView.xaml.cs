using Accordeon_Project.Core;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Accordeon_Project.App;

public sealed partial class ChallengeView : UserControl, IViewLifecycle
{
    readonly ComboBox format = Practice.Formats();
    int Count => Practice.Length(format); // 0 : entraînement libre
    int done;
    bool retrying;
    readonly List<string> missed = [];
    // 0 à 2 : rangée du clavier droit ; 3 : clavier droit complet ; 4 : ma sélection.
    Position[]? review;
    bool configuring;

    Position[] Keys => review ?? (Rows.SelectedIndex switch
        {
            4 => Store.Selection.Filter(Keyboard.RightHand),
            3 => Keyboard.RightHand,
            _ => Keyboard.RightHandRow(Rows.SelectedIndex),
        })
        .Where(k => Way.SelectedIndex <= 0 || k.Bellows == (Way.SelectedIndex == 2 ? "Tiré" : "Poussé")).ToArray();

    readonly SoundPlayer player = new();
    readonly Random random = new();
    double threshold;

    Position? target;
    int number, score, generation;
    bool answered, waitingButton, revealed, active;
    DateTime asked;
    DateTime? responded;
    Skill Current => (Skill)Level.SelectedIndex;
    CancellationTokenSource cancel = new();
    Task listening = Task.CompletedTask;

    public ChallengeView()
    {
        InitializeComponent();
        var page = (Grid)Content;
        Content = null;
        Content = Responsive.Wrap(page, 760);
        Responsive.Fit(BoardArea, 550); // boutons d'au moins 44 px
        FormatHost.Children.Add(format);
        format.SelectionChanged += async (_, _) => { if (!configuring) await Guard(ResetSession); };
        Way.SelectedIndex = 0;
        Way.SelectionChanged += async (_, _) => { if (!configuring) await Guard(ResetSession); };
        Rows.SelectedIndex = 0;
        Rows.SelectionChanged += async (_, _) =>
        {
            SelectButtons.IsChecked = false;
            SelectButtons.Visibility = Rows.SelectedIndex == 4 ? Visibility.Visible : Visibility.Collapsed;
            if (!configuring) await Guard(ResetSession);
        };
        Level.SelectedIndex = 0;
        Bellows.SelectedIndex = 0;
        Bellows.SelectionChanged += (_, _) => DrawBoard();
        for (int i = 0; i < 12; i++)
        {
            int pitchClass = i;
            var choice = new Button { Content = Note.Name(60 + i)[..^1], Width = 72 };
            choice.Click += async (_, _) => await Guard(() => Choose(pitchClass));
            Choices.Children.Add(choice);
        }
        Level.SelectionChanged += async (_, _) => { if (!configuring) await Guard(ResetSession); };
        ShowOptions();
        DrawBoard();
    }

    /// <summary>Changer de niveau abandonne la série en cours.</summary>
    async Task ResetSession()
    {
        review = null;
        int gen = await Stop();
        if (gen != generation) return;
        active = waitingButton = answered = revealed = false;
        End.IsEnabled = false;
        Retry.Visibility = Visibility.Collapsed;
        target = null;
        Question.Text = Score.Text = "";
        Feedback.IsOpen = false;
        Bellows.Visibility = Choices.Visibility = Visibility.Collapsed;
        ShowOptions();
        DrawBoard();
    }

    void ShowOptions()
    {
        Reference.Visibility = Level.SelectedIndex == 2 ? Visibility.Visible : Visibility.Collapsed;
        Confirm.Visibility = Level.SelectedIndex == 0 ? Visibility.Collapsed : Visibility.Visible;
        Replay.Visibility = Level.SelectedIndex == 2 ? Visibility.Visible : Visibility.Collapsed;
    }

    /// <summary>Niveau 1 : réponse à l'écran, l'octave n'est pas demandée.</summary>
    async Task Choose(int pitchClass)
    {
        if (target is null || !active || answered) return;
        var key = target;
        int gen = await Stop();
        if (gen != generation) return;
        bool correct = key.Midi % 12 == pitchClass;
        Finish(correct, correct ? $"Juste : {Note.Name(key.Midi)}." : $"Non, c’était {Note.Name(key.Midi)}.");
        player.Play(key); // pour associer le bouton à son son
    }

    Task Countdown(double seconds, int gen, CancellationToken token)
    {
        var ui = DispatcherQueue;
        var end = DateTime.UtcNow.AddSeconds(seconds);
        return Task.Run(async () =>
        {
            while (!token.IsCancellationRequested)
            {
                double left = (end - DateTime.UtcNow).TotalSeconds;
                ui.TryEnqueue(() =>
                {
                    if (gen != generation || answered) return;
                    Remaining.Value = Math.Max(0, left / seconds);
                    if (left <= 0) Finish(false, "Temps écoulé.");
                });
                if (left <= 0) return;
                await Task.Delay(100);
            }
        });
    }

    async void OnSelect(object sender, RoutedEventArgs e) => await Guard(async () =>
    {
        await ResetSession();
        if (SelectButtons.IsChecked != true) return;
        Bellows.Visibility = Visibility.Visible;
        Show("Cliquez sur les boutons à travailler, en poussé et en tiré.", InfoBarSeverity.Informational);
    });

    async void OnStart(object sender, RoutedEventArgs e)
    {
        review = null;
        await Guard(Begin);
    }

    async void OnEnd(object sender, RoutedEventArgs e) => await Guard(EndSession);

    async void OnRetry(object sender, RoutedEventArgs e) => await Guard(async () =>
    {
        if (target is null || !active) return;
        retrying = true;
        answered = waitingButton = revealed = false;
        await Attempt();
    });

    /// <summary>Arrête la séance, à tout moment, et dit ce qui a été travaillé.</summary>
    async Task EndSession()
    {
        int gen = await Stop();
        if (gen != generation || !active) return;
        active = false;
        answered = true;
        End.IsEnabled = false;
        Bellows.Visibility = Choices.Visibility = Retry.Visibility = Visibility.Collapsed;
        Question.Text = Practice.Summary(score, done);
        Score.Text = missed.Count == 0 ? "" : $"À revoir : {string.Join(", ", missed.Distinct())}";
        Feedback.IsOpen = false;
        if (Count == 0 || done == 0) return;
        try { Store.Journal.AddAsync(new Session(DateTime.Now, $"{(review is null ? "Main droite" : "Révision main droite")}, niveau {Level.SelectedIndex + 1}", score, done)); }
        catch (Exception e) { Practice.Log(e); }
    }

    /// <summary>Prépare les réglages puis lance la séance (accueil, reprise).</summary>
    public async Task Launch(int rows, Skill skill, int length) => await Guard(async () =>
    {
        configuring = true;
        Rows.SelectedIndex = rows;
        Level.SelectedIndex = (int)skill;
        Way.SelectedIndex = 0;
        Practice.Select(format, length);
        configuring = false;
        await ResetSession();
        await Begin();
    });

    /// <summary>Lance une série limitée aux éléments à retravailler.</summary>
    public async Task StartReview(Skill skill, Position[] keys) => await Guard(async () =>
    {
        configuring = true;
        Rows.SelectedIndex = 3;
        Level.SelectedIndex = (int)skill;
        Way.SelectedIndex = 0;
        if (Count == 0) Practice.Select(format, 10); // une révision doit compter
        configuring = false;
        await ResetSession();
        review = keys;
        await Begin();
    });

    async Task Begin()
    {
        int gen = await Stop();
        if (gen != generation) return;
        SelectButtons.IsChecked = false;
        Bellows.Visibility = Visibility.Collapsed;
        if (Keys.Select(k => k.Midi).Distinct().Count() < 2)
        {
            Show("Choisissez au moins deux boutons de notes différentes.", InfoBarSeverity.Warning);
            DrawBoard();
            return;
        }
        number = score = done = 0;
        missed.Clear();
        Retry.Visibility = Visibility.Collapsed;
        if (review is null) Practice.Remember(0, Level.SelectedIndex, Rows.SelectedIndex, Count);
        active = false;
        target = null;
        if (Level.SelectedIndex != 0)
        {
            Show("Silence un instant : j’écoute le bruit de la pièce (2 secondes).", InfoBarSeverity.Informational);
            var microphone = MicService.Shared.GetOrStart();
            listening = Task.Run(() =>
            {
                microphone.Flush();
                double noise = NoteAnalyzer.Rms(NoteAnalyzer.HighPass(microphone.Read(2), microphone.SampleRate));
                threshold = Math.Max(noise * Store.Settings.Sensitivity, 0.002);
            });
            await listening;
            if (gen != generation) return;
        }
        active = true;
        End.IsEnabled = true;
        await NewQuestion();
    }

    async Task NewQuestion()
    {
        if (!active) return;
        if (Count > 0 && number >= Count)
        {
            await EndSession();
            return;
        }
        retrying = false;
        Retry.Visibility = Visibility.Collapsed;
        var previous = target;
        target = Store.Progress.Pick(Current, Keys, previous, random, DateTime.Now);
        number++;
        answered = waitingButton = revealed = false;
        await Attempt();
    }

    /// <summary>Joue la question puis écoute la réponse.</summary>
    async Task Attempt()
    {
        int gen = await Stop();
        if (gen != generation || target is null) return;
        var key = target;

        Score.Text = Count == 0 ? Practice.Counter(number, 0) : $"{Practice.Counter(number, Count)} · {score} juste(s)";
        Question.Text = Level.SelectedIndex switch
        {
            0 => $"Bouton {key.Button} · {key.Bellows}",
            1 => $"Jouez {Note.Name(key.Midi)}",
            _ => "Écoutez et jouez",
        };
        DrawBoard();
        Feedback.IsOpen = false;
        // La question et les réponses remontent en haut du panneau, sous les réglages sinon.
        Question.StartBringIntoView(new BringIntoViewOptions { VerticalAlignmentRatio = 0 });

        ShowOptions();
        asked = DateTime.Now;
        responded = null;
        if (Level.SelectedIndex == 0)
        {
            Choices.Visibility = Visibility.Visible;
            Show("Quelle note donne ce bouton ?", InfoBarSeverity.Informational);
            Remaining.Visibility = UseTimer.IsOn ? Visibility.Visible : Visibility.Collapsed;
            Remaining.Value = 1;
            if (UseTimer.IsOn) listening = Countdown(Duration.Value, gen, cancel.Token);
            return;
        }
        if (Level.SelectedIndex == 2)
        {
            if (Reference.IsChecked == true)
            {
                Show("Référence : Sol", InfoBarSeverity.Informational);
                var length = player.Play(Keyboard.RightHand.First(k => Note.Name(k.Midi) == "Sol4"));
                await Task.Delay(length + TimeSpan.FromMilliseconds(400));
                if (gen != generation) return;
            }
            var duration = player.Play(key);
            Show("Écoutez la note.", InfoBarSeverity.Informational);
            await Task.Delay(duration + TimeSpan.FromMilliseconds(300));
            if (gen != generation) return;
        }
        Show(Confirm.IsChecked == true ? "Jouez la note et tenez-la." : "Jouez la note et tenez-la. Tous les boutons qui la donnent sont acceptés.", InfoBarSeverity.Informational);

        bool timed = UseTimer.IsOn;
        double seconds = Duration.Value;
        var microphone = MicService.Shared.GetOrStart();
        var listener = new AnswerListener(microphone.SampleRate, threshold, Store.Settings.A4);
        var token = cancel.Token;
        var ui = DispatcherQueue;
        var end = DateTime.UtcNow.AddSeconds(seconds);
        asked = DateTime.Now;
        Remaining.Visibility = timed ? Visibility.Visible : Visibility.Collapsed;
        Remaining.Value = 1;

        InputLevel.Visibility = Hearing.Visibility = Visibility.Visible;
        Hearing.Text = "En attente d’un son…";
        var floor = threshold;
        var task = Task.Run(() =>
        {
            microphone.Flush();
            while (!token.IsCancellationRequested)
            {
                var block = microphone.Read(0.1);
                double rms = NoteAnalyzer.Rms(NoteAnalyzer.HighPass(block, microphone.SampleRate));
                var heard = listener.Push(block);
                string hint = listener.Started ? "Son détecté, identification en cours…"
                    : rms > floor * 0.5 ? "Son trop faible : jouez plus fort ou rapprochez le micro." : "En attente d’un son…";
                ui.TryEnqueue(() => { if (gen == generation && !answered) { InputLevel.Value = Math.Min(1, rms * 8); Hearing.Text = hint; } });
                if (!listener.Started) responded = null;
                else responded ??= DateTime.Now;
                if (heard is not null) return heard;
                double left = (end - DateTime.UtcNow).TotalSeconds;
                if (timed)
                {
                    ui.TryEnqueue(() => { if (gen == generation) Remaining.Value = Math.Max(0, left / seconds); });
                    // Une note commencée à temps a 2 secondes de plus pour être reconnue.
                    if (left <= (listener.Started ? -2 : 0)) return null;
                }
            }
            return null;
        });
        listening = task;
        var result = await task;
        if (gen != generation) return;
        InputLevel.Visibility = Hearing.Visibility = Visibility.Collapsed;

        if (result is null) Finish(false, "Temps écoulé.");
        else if (result.Midi != key.Midi) Finish(false, Coach.Explain(key, result.Midi));
        else if (Math.Abs(result.Cents) > Store.Settings.Tolerance)
            // Un écart de justesse n'est pas une erreur de mémoire : la progression n'est pas touchée.
            Finish(false, $"Bonne note, mais {(result.Cents > 0 ? "trop haute" : "trop basse")} de {Math.Abs(result.Cents):F0} cents.", record: false);
        else if (Confirm.IsChecked == true)
        {
            waitingButton = true;
            Bellows.Visibility = Visibility.Visible;
            DrawBoard();
            Show("Note juste. Indiquez le sens, puis cliquez sur le bouton joué.", InfoBarSeverity.Informational);
        }
        else Finish(true, $"Juste : {Note.Name(result.Midi)} ({result.Hz:F1} Hz).");
    }

    void Finish(bool correct, string message, bool record = true)
    {
        if (target is null || answered) return;
        answered = true;
        waitingButton = false;
        revealed = true;
        // Un nouvel essai aide à apprendre mais ne change ni le score ni la progression.
        if (!retrying)
        {
            done++;
            if (correct) score++;
            else missed.Add($"{Note.Name(target.Midi)} ({target.Button} {target.Bellows.ToLower()})");
            // Alimente le bilan de la séance structurée, s'il y en a une.
            var s = Practice.ActiveSession;
            if (s is { Finished: false } && s.Current is { } activity)
                s.Record(activity.Kind, correct ? 1 : 0, 1);
        }
        try
        {
            if (!retrying) Store.Journal.CountAnswerAsync(DateTime.Now);
            if (record && !retrying && Count > 0) Store.Progress.RecordAsync(Current, target, correct, ((responded ?? DateTime.Now) - asked).TotalSeconds, DateTime.Now);
        }
        catch (Exception e) { Log(e); message += " (progression non enregistrée)"; }
        Bellows.Visibility = Choices.Visibility = Visibility.Collapsed;
        Replay.Visibility = Visibility.Visible;
        Retry.Visibility = correct ? Visibility.Collapsed : Visibility.Visible;
        Remaining.Visibility = Visibility.Collapsed;
        Score.Text = Count == 0 ? Practice.Counter(number, 0) : $"{Practice.Counter(number, Count)} · {score} juste(s)";
        Question.Text = $"{Note.Name(target.Midi)} · bouton {target.Button} · {target.Bellows}";
        Show(message, correct ? InfoBarSeverity.Success : InfoBarSeverity.Error);
        DrawBoard();
    }

    void DrawBoard()
    {
        if (SelectButtons?.IsChecked == true)
        {
            string way = Bellows.SelectedIndex == 1 ? "Tiré" : "Poussé";
            KeyboardView.Draw(Board, Keyboard.RightHand.Where(k => k.Bellows == way), false,
                k => Note.Name(k.Midi), Store.Selection.Contains,
                k => { Store.Selection.ToggleAsync(k); DrawBoard(); });
            return;
        }
        int level = Level.SelectedIndex;
        bool show = target is not null && (revealed || level == 0);
        string bellows = waitingButton ? (Bellows.SelectedIndex == 1 ? "Tiré" : "Poussé")
            : show ? target!.Bellows : Way.SelectedIndex == 2 ? "Tiré" : "Poussé";
        KeyboardView.Draw(Board, (waitingButton || Rows.SelectedIndex == 4 || review is not null ? Keyboard.RightHand : Keys).Where(k => k.Bellows == bellows), false,
            k => show && !waitingButton && k == target ? (revealed ? Note.Name(k.Midi) : "?") : "",
            k => show && !waitingButton && k == target,
            k =>
            {
                if (waitingButton && target is not null)
                    Finish(k.Midi == target.Midi, k.Midi == target.Midi ? "Note et bouton justes." : $"Le bouton {k.Button} {k.Bellows.ToLower()} donne {Note.Name(k.Midi)}.");
            });

        // Petit écran : le clavier défile, on amène le bouton désigné au milieu.
        if (show && !waitingButton)
        {
            double y = Accordeon_Project.Core.Layout.Center(target!, false).Y / Accordeon_Project.Core.Layout.Height;
            BoardArea.ChangeView(null, y * BoardArea.ExtentHeight - BoardArea.ViewportHeight / 2, null);
        }
    }

    async void OnReplay(object sender, RoutedEventArgs e) => await Guard(async () =>
    {
        if (target is null || !active) return;
        if (answered || waitingButton) player.Play(target);
        else if (Level.SelectedIndex != 2) return; // le son donnerait la réponse
        else await Attempt(); // le chronomètre repart
    });

    async void OnReveal(object sender, RoutedEventArgs e) => await Guard(async () =>
    {
        if (target is null || !active || answered) return;
        await Stop();
        Finish(false, "Réponse affichée.");
    });

    async void OnNext(object sender, RoutedEventArgs e) => await Guard(async () =>
    {
        if (target is null || !active) return;
        Bellows.Visibility = Visibility.Collapsed;
        await NewQuestion();
    });

    /// <summary>Arrête l'écoute en cours. Rend le numéro de la nouvelle étape.</summary>
    public async Task<int> Stop()
    {
        int gen = ++generation;
        cancel.Cancel();
        try { await listening; }
        catch (Exception e) { Log(e); }
        if (gen == generation) cancel = new CancellationTokenSource();
        Remaining.Visibility = InputLevel.Visibility = Hearing.Visibility = Visibility.Collapsed;
        return gen;
    }

    /// <summary>Cycle de vie : rien à préparer à l'entrée ; à la sortie, on interrompt l'exercice et le micro.</summary>
    public void OnEnter() { }
    public void OnLeave() => _ = Stop();

    /// <summary>Oublie le micro : le prochain défi utilisera les nouveaux réglages.</summary>
    public async Task ResetMic()
    {
        await ResetSession();
        await MicService.Shared.ResetAsync();
    }

    public void Release()
    {
        generation++;
        cancel.Cancel();
        try { listening.Wait(1000); }
        catch (Exception e) { Log(e); }
        player.Dispose();
    }

    async Task Guard(Func<Task> action)
    {
        try { await action(); }
        catch (Exception e)
        {
            Show(Practice.Friendly(e), InfoBarSeverity.Error);
            End.IsEnabled = false;
            await MicService.Shared.ResetAsync();
            active = false;
        }
    }

    void Show(string message, InfoBarSeverity severity)
    {
        Feedback.Severity = severity;
        Feedback.Message = message;
        Feedback.IsOpen = true;
    }

    static void Log(Exception e) => Practice.Log(e);
}
