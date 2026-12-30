using Accordeon_Project.Core;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Accordeon_Project.App;

public sealed class ChordView : UserControl, IViewLifecycle
{
    readonly ComboBox level = new() { Header = "Niveau" };
    readonly ComboBox range = new() { Header = "Accords travaillés (par sens)" };
    readonly RadioButtons bellows = new() { Header = "Soufflet", MaxColumns = 2 };
    readonly TextBlock status = new() { TextWrapping = TextWrapping.Wrap };
    readonly StackPanel choices = new() { Spacing = 6 };
    readonly Button replay = new() { Content = "Réécouter", Visibility = Visibility.Collapsed };
    readonly Button reveal = new() { Content = "Voir la réponse", Visibility = Visibility.Collapsed };
    ChordRecognizer? recognizer;
    double threshold;
    int generation;
    DateTime asked;
    Task listening = Task.CompletedTask;
    readonly Canvas board = new();
    readonly Random random = new();
    readonly SoundPlayer player = new();
    (string Chord, string Bellows, List<Voicing> Voicings) target;
    Voicing? shown;
    int number, score, done;
    bool asking;
    readonly ComboBox format = Practice.Formats();
    readonly Button end = new() { Content = "Terminer", IsEnabled = false };
    int Count => Practice.Length(format);

    public ChordView()
    {
        level.Items.Add("1 · Nommer l’accord montré (sans micro)");
        level.Items.Add("2 · Jouer l’accord demandé");
        level.Items.Add("3 · Reproduire l’accord entendu");
        foreach (var item in new[] { "Les 4 plus courants", "Les 10 plus courants", "Les 20 plus courants", "Tous" }) range.Items.Add(item);
        bellows.Items.Add("Poussé");
        bellows.Items.Add("Tiré");
        level.SelectedIndex = range.SelectedIndex = bellows.SelectedIndex = 0;
        level.SelectionChanged += (_, _) => Reset();
        range.SelectionChanged += (_, _) => Reset();
        bellows.SelectionChanged += (_, _) => Draw();
        var start = new Button { Content = "Commencer" };
        start.Click += (_, _) => Begin();
        format.SelectionChanged += (_, _) => Reset();
        end.Click += (_, _) => EndSession();
        var next = new Button { Content = "Suivant" };
        next.Click += (_, _) => { if (number > 0) Ask(); };
        replay.Click += async (_, _) => { if (asking) await Listen(); };
        reveal.Click += (_, _) => { if (asking) { Stop(); Finish(false, null, "Réponse affichée."); } };

        var side = new StackPanel { Spacing = 12 };
        foreach (UIElement e in new UIElement[] { level, range, format, bellows, start, end, status, choices, replay, reveal, next }) side.Children.Add(e);
        var grid = new Grid { Padding = new Thickness(24), ColumnSpacing = 24 };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(320) });
        grid.ColumnDefinitions.Add(new ColumnDefinition());
        var view = new Viewbox { Child = board };
        Grid.SetColumn(view, 1);
        grid.Children.Add(new ScrollViewer { Content = side });
        grid.Children.Add(view);
        Content = Responsive.Wrap(grid, 700);
        Draw();
    }

    IEnumerable<(string Chord, string Bellows, List<Voicing> Voicings)> Pool()
    {
        int count = new[] { 4, 10, 20, 999 }[range.SelectedIndex];
        return Chords.All.GroupBy(a => a.Bellows).SelectMany(g => g.Take(count));
    }

    void Begin()
    {
        number = score = done = 0;
        end.IsEnabled = true;
        Practice.Remember(2, level.SelectedIndex, 0, Count);
        Ask();
    }

    public void Launch(Skill skill, int length)
    {
        level.SelectedIndex = (int)skill;
        Practice.Select(format, length);
        Begin();
    }

    void EndSession()
    {
        if (!end.IsEnabled) return;
        string summary = Practice.Summary(score, done);
        if (Count > 0 && done > 0)
            try { Store.Journal.AddAsync(new Session(DateTime.Now, $"Accords, niveau {level.SelectedIndex + 1}", score, done)); }
            catch (Exception e) { summary += $"\n{Practice.Friendly(e)}"; }
        Reset();
        status.Text = summary;
    }

    void Reset()
    {
        Stop();
        end.IsEnabled = false;
        number = 0;
        asking = false;
        shown = null;
        choices.Children.Clear();
        replay.Visibility = reveal.Visibility = Visibility.Collapsed;
        status.Text = "";
        Draw();
    }

    async void Ask()
    {
        Stop();
        if (!end.IsEnabled) return;
        if (Count > 0 && number >= Count)
        {
            EndSession();
            return;
        }
        var pool = Pool().Where(a => a.Chord != target.Chord).ToList();
        target = pool[random.Next(pool.Count)];
        number++;
        asking = true;
        asked = DateTime.Now;
        choices.Children.Clear();
        shown = null;
        if (level.SelectedIndex == 0)
        {
            shown = target.Voicings[random.Next(target.Voicings.Count)];
            bellows.SelectedIndex = target.Bellows == "Tiré" ? 1 : 0;
            status.Text = $"{Practice.Counter(number, Count)} · quel est cet accord ({target.Bellows.ToLower()}) ?";
            var keys = shown.Buttons.ToHashSet();
            // Les réponses proposées excluent les autres noms valables pour ces mêmes boutons.
            var names = Pool().Where(a => a.Bellows == target.Bellows && !a.Voicings.Any(v => keys.SetEquals(v.Buttons)))
                .Select(a => a.Chord).OrderBy(_ => random.Next()).Take(3).Append(target.Chord).OrderBy(_ => random.Next());
            foreach (var name in names)
            {
                var button = new Button { Content = name, HorizontalAlignment = HorizontalAlignment.Stretch };
                button.Click += (_, _) => { if (asking) Finish(name == target.Chord, shown); };
                choices.Children.Add(button);
            }
        }
        replay.Visibility = level.SelectedIndex == 2 ? Visibility.Visible : Visibility.Collapsed;
        reveal.Visibility = level.SelectedIndex > 0 ? Visibility.Visible : Visibility.Collapsed;
        Draw();
        if (level.SelectedIndex > 0) await Listen();
    }

    /// <summary>Niveaux 2 et 3 : attend l'accord au micro.</summary>
    async Task Listen()
    {
        Stop();
        int gen = generation, question = number;
        try
        {
            await listening;
            if (gen != generation) return;
            if (question == 1)
            {
                status.Text = "Silence un instant : préparation de l’écoute.";
                recognizer ??= new ChordRecognizer(Keyboard.RightHand.Select(k =>
                {
                    var (samples, rate) = WavFile.Read(Recordings.Find(AppContext.BaseDirectory, k)
                        ?? throw new FileNotFoundException("Enregistrements des notes seules introuvables."));
                    return (k.Midi, samples, rate);
                }).ToList());
                var device = MicService.Shared.GetOrStart();
                var calibration = Task.Run(() =>
                {
                    device.Flush();
                    double noise = NoteAnalyzer.Rms(NoteAnalyzer.HighPass(device.Read(2), device.SampleRate));
                    threshold = Math.Max(noise * Store.Settings.Sensitivity, 0.002);
                });
                listening = calibration;
                await calibration;
                if (gen != generation) return;
            }
            if (level.SelectedIndex == 2)
            {
                status.Text = $"{Practice.Counter(number, Count)} · écoutez.";
                player.PlayChord(target.Voicings[0].Buttons);
                await Task.Delay(1500);
                if (gen != generation) return;
                status.Text = $"{Practice.Counter(number, Count)} · à vous : jouez le même accord et tenez-le.";
            }
            else status.Text = $"{Practice.Counter(number, Count)} · jouez : {target.Chord}\nTenez l’accord environ 2 secondes.";

            var microphone = MicService.Shared.GetOrStart();
            var search = recognizer!;
            var expected = target.Chord;
            var task = Task.Run(() =>
            {
                microphone.Flush();
                while (gen == generation)
                {
                    if (NoteAnalyzer.Rms(NoteAnalyzer.HighPass(microphone.Read(0.05), microphone.SampleRate)) < threshold) continue;
                    microphone.Read(0.5); // le temps que tous les boutons soient enfoncés
                    var samples = microphone.Read(0.9);
                    if (NoteAnalyzer.Rms(samples[^(microphone.SampleRate / 5)..]) < threshold) continue;
                    return search.Check(samples, microphone.SampleRate, expected);
                }
                return null;
            });
            listening = task;
            var result = await task;
            if (gen != generation || result is null) return;
            Finish(result.Accepted, null, result.Accepted ? "Accord reconnu." : $"Entendu plutôt : {result.Heard}.");
        }
        catch (Exception e)
        {
            status.Text = Practice.Friendly(e);
            await MicService.Shared.ResetAsync();
        }
    }

    void Finish(bool correct, Voicing? voicing, string message = "")
    {
        asking = false;
        done++;
        if (correct) score++;
        try
        {
            Store.Journal.CountAnswerAsync(DateTime.Now);
            if (Count > 0) Store.Progress.RecordKeyAsync(ProgressKey.Chord(level.SelectedIndex + 1, target.Chord).Value, correct, (DateTime.Now - asked).TotalSeconds, DateTime.Now);
        }
        catch (Exception e) { System.Diagnostics.Debug.WriteLine(e); }
        shown = voicing ?? target.Voicings[0];
        bellows.SelectedIndex = shown.Bellows == "Tiré" ? 1 : 0;
        status.Text = $"{message}\n{(correct ? "Juste" : "Non")} : {target.Chord}, {shown.Bellows.ToLower()}, par exemple {string.Join(" · ", shown.Buttons.Select(p => p.Button))} ({score}/{done})".Trim();
        choices.Children.Clear();
        replay.Visibility = reveal.Visibility = Visibility.Collapsed;
        Draw();
        try { player.PlayChord(shown.Buttons); }
        catch (Exception e) { status.Text += $"\nSon indisponible : {e.Message}"; }
    }

    public void Stop() => generation++;

    /// <summary>Cycle de vie : rien à préparer à l'entrée ; à la sortie, on interrompt l'exercice en cours.</summary>
    public void OnEnter() { }
    public void OnLeave() => Stop();

    public async Task ResetMic()
    {
        Reset();
        try { await listening; } catch (Exception) { /* déjà signalé */ }
        await MicService.Shared.ResetAsync();
    }

    public void Release()
    {
        Stop();
        try { listening.Wait(1000); } catch (AggregateException) { }
        player.Dispose();
    }

    void Draw()
    {
        string way = bellows.SelectedIndex == 1 ? "Tiré" : "Poussé";
        KeyboardView.Draw(board, Keyboard.RightHand.Where(k => k.Bellows == way), false,
            k => asking ? "" : Note.Name(k.Midi),
            k => shown?.Buttons.Contains(k) == true,
            _ => { });
    }
}
