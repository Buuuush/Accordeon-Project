using Accordeon_Project.Core;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;

namespace Accordeon_Project.App;

/// <summary>Main gauche : exploration et niveau 1 (réponse à l'écran).</summary>
public sealed class LeftView : UserControl, IViewLifecycle
{
    readonly Canvas board = new() { Width = 155, Height = 440 };
    readonly TextBlock status = new() { TextWrapping = TextWrapping.Wrap };
    readonly RadioButtons bellows = new() { Header = "Soufflet (bleu : poussé, rouge : tiré)" };
    readonly VariableSizedWrapGrid choices = new() { Orientation = Orientation.Horizontal, MaximumRowsOrColumns = 2, ItemWidth = 150, ItemHeight = 38 };
    readonly Random random = new();
    LeftKey? target;
    readonly CheckBox mine = new() { Content = "Ma sélection seulement" };
    readonly ToggleButton select = new() { Content = "Choisir les boutons" };
    readonly ToggleSwitch useTimer = new() { Header = "Chronomètre", OffContent = "Désactivé", OnContent = "Activé" };
    readonly Slider duration = new() { Header = "Temps de réponse (secondes)", Minimum = 4, Maximum = 60, Value = 15 };
    readonly ProgressBar remaining = new() { Maximum = 1, Visibility = Visibility.Collapsed };
    LeftListener? current;
    List<Position>? review;
    bool configuring;
    readonly ComboBox level = new() { Header = "Niveau", HorizontalAlignment = HorizontalAlignment.Stretch };
    readonly Button replay = new() { Content = "Réécouter", Visibility = Visibility.Collapsed };
    readonly SoundPlayer player = new();
    double threshold;
    int generation;
    Task listening = Task.CompletedTask;
    DateTime asked;
    int number, score, done;
    bool answered, active;
    readonly ComboBox format = Practice.Formats();
    readonly Button end = new() { Content = "Terminer", IsEnabled = false };
    int Count => Practice.Length(format);

    public LeftView()
    {
        foreach (var item in new[] { "1 · Nommer le son d’un bouton (sans micro)", "2 · Jouer le son demandé", "3 · Retrouver le son à l’oreille" })
            level.Items.Add(item);
        level.SelectedIndex = 0;
        level.SelectionChanged += (_, _) => { if (configuring) return; Abandon(); review = null; Stop(); target = null; choices.Visibility = replay.Visibility = Visibility.Collapsed; status.Text = ""; Draw(); };
        format.SelectionChanged += (_, _) => { if (configuring) return; Abandon(); Stop(); target = null; choices.Visibility = replay.Visibility = Visibility.Collapsed; status.Text = ""; Draw(); };
        end.Click += (_, _) => { Stop(); EndSession(); };
        var start = new Button { Content = "Commencer" };
        start.Click += (_, _) =>
        {
            review = null;
            select.IsChecked = false;
            if (Pool().Select(k => k.Midi).Distinct().Count() < 2)
            {
                status.Text = "Choisissez au moins deux boutons qui sonnent différemment.";
                Draw();
                return;
            }
            Begin();
        };
        select.Click += (_, _) =>
        {
            review = null;
            Abandon();
            Stop();
            target = null;
            choices.Visibility = replay.Visibility = Visibility.Collapsed;
            mine.IsChecked = true;
            status.Text = select.IsChecked == true ? "Cliquez sur les boutons à travailler, en poussé et en tiré." : "";
            Draw();
        };
        replay.Click += async (_, _) =>
        {
            if (target is null) return;
            if (answered) Play(target);
            else await Listen(target);
        };
        var next = new Button { Content = "Suivant" };
        next.Click += (_, _) => { if (target is not null) Ask(); };

        BuildChoices();
        choices.Visibility = Visibility.Collapsed;

        bellows.Items.Add("Poussé");
        bellows.Items.Add("Tiré");
        bellows.SelectedIndex = 0;
        bellows.SelectionChanged += (_, _) => { if (select.IsChecked != true) status.Text = ""; Stop(); replay.Visibility = Visibility.Collapsed; target = null; choices.Visibility = Visibility.Collapsed; Draw(); };

        var side = new StackPanel { Spacing = 12 };
        foreach (UIElement element in new UIElement[] { level, bellows, mine, select, format, useTimer, duration, start, end, remaining, status, choices, replay, next })
            side.Children.Add(element);

        var grid = new Grid { Padding = new Thickness(24), ColumnSpacing = 24 };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(320) });
        grid.ColumnDefinitions.Add(new ColumnDefinition());
        var view = new ScrollViewer { Content = new Viewbox { Child = board, MaxHeight = 660 } };
        Responsive.Fit(view, 320);
        Grid.SetColumn(view, 1);
        grid.Children.Add(new ScrollViewer { Content = side });
        grid.Children.Add(view);
        Content = Responsive.Wrap(grid, 700);
        Draw();
    }

    public void StartReview(Skill skill, List<Position> keys)
    {
        Stop();
        configuring = true;
        level.SelectedIndex = (int)skill;
        configuring = false;
        select.IsChecked = false;
        review = keys;
        if (Count == 0) Practice.Select(format, 10);
        Begin();
    }

    bool chordsOnly;

    void Begin()
    {
        number = score = done = 0;
        active = true;
        end.IsEnabled = true;
        if (review is null) Practice.Remember(1, level.SelectedIndex, 0, Count);
        Ask();
    }

    void Abandon()
    {
        active = false;
        end.IsEnabled = false;
    }

    void EndSession()
    {
        if (!active) return;
        Abandon();
        status.Text = Practice.Summary(score, done);
        if (Count > 0 && done > 0)
            try { Store.Journal.AddAsync(new Session(DateTime.Now, $"{(review is not null ? "Révision main gauche" : "Main gauche")}, niveau {level.SelectedIndex + 1}", score, done)); }
            catch (Exception e) { status.Text += $"\n{Practice.Friendly(e)}"; }
        target = null;
        choices.Visibility = replay.Visibility = Visibility.Collapsed;
        Draw();
    }

    public void Launch(Skill skill, int length)
    {
        Stop();
        configuring = true;
        level.SelectedIndex = (int)skill;
        Practice.Select(format, length);
        configuring = false;
        review = null;
        select.IsChecked = false;
        mine.IsChecked = false;
        Begin();
    }

    IEnumerable<LeftKey> Category => LeftHand.All.Where(k => !chordsOnly || !k.Bass);

    void BuildChoices()
    {
        choices.Children.Clear();
        // Mêmes noms que dans le tableau : majuscules pour les basses, minuscules pour les accords.
        foreach (var (name, kind) in Category.Select(k => (k.Name, k.Kind)).Distinct()
                     .OrderBy(c => c.Name.ToUpperInvariant()).ThenByDescending(c => c.Kind))
        {
            var choice = new Button { Content = $"{kind} {name}", Width = 140 };
            choice.Click += (_, _) => Answer(name, kind);
            choices.Children.Add(choice);
        }
    }

    /// <summary>Passe de « main gauche » à « accords » et abandonne la série en cours.</summary>
    public void SetCategory(bool chords)
    {
        if (chords == chordsOnly) return;
        chordsOnly = chords;
        Abandon();
        Stop();
        review = null;
        target = null;
        select.IsChecked = false;
        choices.Visibility = replay.Visibility = Visibility.Collapsed;
        status.Text = "";
        BuildChoices();
        Draw();
    }

    List<Position> Pool()
    {
        if (review is not null) return review;
        var all = Category.Select(k => k.Position);
        return mine.IsChecked == true ? Store.Selection.Filter(all) : all.ToList();
    }

    /// <summary>Décompte du temps de réponse ; une note commencée a 2 secondes de plus.</summary>
    async void RunClock()
    {
        if (!useTimer.IsOn) return;
        int gen = generation, question = number;
        double seconds = duration.Value;
        var end = DateTime.Now.AddSeconds(seconds);
        remaining.Visibility = Visibility.Visible;
        while (gen == generation && question == number && !answered)
        {
            double left = (end - DateTime.Now).TotalSeconds;
            remaining.Value = Math.Max(0, left / seconds);
            if (left <= (current?.Started == true ? -2 : 0))
            {
                Stop();
                Finish(false, "Temps écoulé.");
                return;
            }
            await Task.Delay(100);
        }
    }

    async void Ask()
    {
        Stop();
        replay.Visibility = Visibility.Collapsed;
        if (!active) return;
        if (Count > 0 && number >= Count)
        {
            EndSession();
            return;
        }
        var keys = Pool();
        var position = Store.Progress.Pick((Skill)level.SelectedIndex, keys, target?.Position, random, DateTime.Now);
        target = LeftHand.All.First(k => k.Position == position);
        number++;
        answered = false;
        asked = DateTime.Now;
        Draw();
        status.StartBringIntoView(new BringIntoViewOptions { VerticalAlignmentRatio = 0 });
        if (level.SelectedIndex == 0)
        {
            status.Text = $"{Practice.Counter(number, Count)} · {position.Bellows}\nQue donne ce bouton ?";
            choices.Visibility = Visibility.Visible;
            RunClock();
        }
        else await Listen(target);
    }

    /// <summary>Niveaux 2 et 3 : propose le son puis écoute la réponse.</summary>
    async Task Listen(LeftKey key)
    {
        Stop();
        int gen = generation;
        try
        {
            await listening;
            if (gen != generation) return;
            if (number == 1)
            {
                status.Text = "Silence un instant : j’écoute le bruit de la pièce (2 secondes).";
                var device = MicService.Shared.GetOrStart();
                var calibration = Task.Run(() =>
                {
                    device.Flush();
                    threshold = Math.Max(Store.Settings.Sensitivity * NoteAnalyzer.Rms(NoteAnalyzer.HighPass(device.Read(2), device.SampleRate, 50)), 0.002);
                });
                listening = calibration;
                await calibration;
                if (gen != generation) return;
            }
            if (level.SelectedIndex == 2)
            {
                status.Text = $"{Practice.Counter(number, Count)} · écoutez.";
                replay.Visibility = Visibility.Visible;
                await Task.Delay(Play(key) + TimeSpan.FromMilliseconds(300));
                if (gen != generation) return;
                status.Text = $"{Practice.Counter(number, Count)} · à vous : jouez le même son.";
            }
            else status.Text = $"{Practice.Counter(number, Count)} · jouez : {key.Kind} {key.Name}";
            asked = DateTime.Now;

            var microphone = MicService.Shared.GetOrStart();
            var listener = new LeftListener(microphone.SampleRate, threshold);
            current = listener;
            RunClock();
            var task = Task.Run(() =>
            {
                microphone.Flush();
                while (gen == generation)
                    if (listener.Push(microphone.Read(0.1)) is { } sound) return (LeftSound?)sound;
                return null;
            });
            listening = task;
            var heard = await task;
            if (gen != generation || heard is not { } found) return;
            string name = "Do Do♯ Ré Mi♭ Mi Fa Fa♯ Sol Sol♯ La Si♭ Si".Split(' ')[found.PitchClass];
            int midi = key.Position.Midi >= 100 ? key.Position.Midi - 100 : key.Position.Midi;
            Finish(found.Bass == key.Bass && found.PitchClass == midi % 12,
                $"Entendu : {(found.Bass ? "basse" : "accord de")} {name}.");
        }
        catch (Exception e)
        {
            status.Text = Practice.Friendly(e);
            await MicService.Shared.ResetAsync();
        }
    }

    TimeSpan Play(LeftKey key) => player.PlayLeft(key);

    public void Stop()
    {
        generation++;
        current = null;
        remaining.Visibility = Visibility.Collapsed;
    }

    /// <summary>Cycle de vie : rien à préparer à l'entrée ; à la sortie, on interrompt l'exercice en cours.</summary>
    public void OnEnter() { }
    public void OnLeave() => Stop();

    public async Task ResetMic()
    {
        Stop();
        try { await listening; } catch (Exception) { /* déjà signalé */ }
        await MicService.Shared.ResetAsync();
        target = null;
        choices.Visibility = replay.Visibility = Visibility.Collapsed;
        status.Text = "";
        Draw();
    }

    public void Release()
    {
        Stop();
        try { listening.Wait(1000); } catch (AggregateException) { }
        player.Dispose();
    }

    void Answer(string name, string kind)
    {
        if (target is null || answered) return;
        Finish(name == target.Name && kind == target.Kind, "");
    }

    void Finish(bool correct, string heard)
    {
        if (target is null || answered) return;
        answered = true;
        remaining.Visibility = Visibility.Collapsed;
        done++;
        if (correct) score++;
        status.Text = $"{heard}\n{(correct ? "Juste : " : "Non, c’était : ")}{target.Kind} {target.Name} · {target.Position.Bellows} ({score}/{done})".Trim();
        choices.Visibility = Visibility.Collapsed;
        try { Store.Journal.CountAnswerAsync(DateTime.Now); if (Count > 0) Store.Progress.RecordAsync((Skill)level.SelectedIndex, target.Position, correct, (DateTime.Now - asked).TotalSeconds, DateTime.Now); }
        catch (Exception e) { status.Text += $"\nProgression non enregistrée : {e.Message}"; }
        Draw();
    }

    void Draw()
    {
        string way = target is not null && (answered || level.SelectedIndex == 0) ? target.Position.Bellows : (bellows.SelectedIndex == 1 ? "Tiré" : "Poussé");
        board.Children.Clear();
        foreach (var key in LeftHand.All.Where(k => k.Position.Bellows == way))
        {
            bool asking = target is not null && !answered && level.SelectedIndex == 0;
            bool hidden = target is not null && !answered && level.SelectedIndex > 0;
            var button = new Button
            {
                Content = asking ? (key == target ? "?" : "") : hidden ? "" : key.Name,
                Width = 62, Height = 62, MinWidth = 0, Padding = new Thickness(0),
                CornerRadius = new CornerRadius(31),
            };
            bool choosing = select.IsChecked == true;
            if (choosing) button.Content = key.Name;
            if (choosing ? Store.Selection.Contains(key.Position) && !(chordsOnly && key.Bass) : key == target && !hidden) KeyboardView.Paint(button, way);
            button.Click += (_, _) =>
            {
                if (select.IsChecked == true)
                {
                    if (chordsOnly && key.Bass) return;
                    Store.Selection.ToggleAsync(key.Position); Draw(); return;
                }
                if (target is not null && !answered) return; // pas d'indice pendant une question
                try { Play(key); status.Text = $"{key.Kind} {key.Name} · {way}"; }
                catch (Exception e) { status.Text = $"Lecture impossible : {e.Message}"; }
            };
            Canvas.SetLeft(button, key.X - 31);
            Canvas.SetTop(button, key.Y - 31);
            board.Children.Add(button);
        }
    }
}
