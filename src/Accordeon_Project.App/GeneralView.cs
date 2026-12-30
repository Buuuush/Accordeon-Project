using Accordeon_Project.Core;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Accordeon_Project.App;

/// <summary>« Sur quels boutons ? » et « Poussé ou tiré ? », à la main droite.</summary>
public sealed class GeneralView : UserControl
{
    readonly TextBlock status = new() { TextWrapping = TextWrapping.Wrap };
    readonly RadioButtons bellows = new() { Header = "Soufflet", MaxColumns = 2 };
    readonly StackPanel answers = new() { Spacing = 8 };
    readonly Canvas board = new();
    readonly Random random = new();
    readonly HashSet<Position> picked = [];
    int midi, number, score, done;
    readonly ComboBox format = Practice.Formats();
    readonly Button end = new() { Content = "Terminer", IsEnabled = false };
    int Count => Practice.Length(format);
    bool where, asking;
    DateTime asked;

    public GeneralView()
    {
        bellows.Items.Add("Poussé");
        bellows.Items.Add("Tiré");
        bellows.SelectedIndex = 0;
        bellows.SelectionChanged += (_, _) => Draw();
        var start = new Button { Content = "Commencer" };
        start.Click += (_, _) => Begin();
        end.Click += (_, _) => EndSession();
        format.SelectionChanged += (_, _) => { end.IsEnabled = asking = false; number = 0; answers.Children.Clear(); status.Text = ""; Draw(); };
        var next = new Button { Content = "Suivant" };
        next.Click += (_, _) => { if (number > 0) Ask(); };
        var side = new StackPanel { Spacing = 12 };
        foreach (UIElement e in new UIElement[] { format, start, end, status, bellows, answers, next }) side.Children.Add(e);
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

    ProgressKey Key => ProgressKey.General(where ? "boutons" : "sens", midi);

    void Begin()
    {
        number = score = done = 0;
        end.IsEnabled = true;
        Practice.Remember(3, 0, 0, Count);
        Ask();
    }

    public void Launch(int length)
    {
        Practice.Select(format, length);
        Begin();
    }

    void EndSession()
    {
        if (!end.IsEnabled) return;
        end.IsEnabled = asking = false;
        status.Text = Practice.Summary(score, done);
        if (Count > 0 && done > 0)
            try { Store.Journal.AddAsync(new Session(DateTime.Now, "Généralités", score, done)); }
            catch (Exception e) { status.Text += $"\n{Practice.Friendly(e)}"; }
        number = 0;
        answers.Children.Clear();
        Draw();
    }

    void Ask()
    {
        answers.Children.Clear();
        picked.Clear();
        if (!end.IsEnabled) return;
        if (Count > 0 && number >= Count)
        {
            EndSession();
            return;
        }
        int previous = midi;
        where = random.Next(2) == 0;
        // Les notes nouvelles ou mal maîtrisées sortent plus souvent.
        var pool = Keyboard.RightHand.Select(k => k.Midi).Distinct().Where(m => m != previous)
            .SelectMany(m => Enumerable.Repeat(m, 6 - (Store.Progress.GetKey(ProgressKey.General(where ? "boutons" : "sens", m).Value)?.Box ?? 0))).ToList();
        midi = pool[random.Next(pool.Count)];
        number++;
        asking = true;
        asked = DateTime.Now;
        status.Text = $"{Practice.Counter(number, Count)}\n" + (where
            ? $"Sur quels boutons trouve-t-on {Note.Name(midi)} ?\nCochez-les tous, en poussé et en tiré, puis validez."
            : $"{Note.Name(midi)} : poussé ou tiré ?");
        foreach (var text in where ? new[] { "Valider" } : new[] { "Poussé", "Tiré", "Les deux" })
        {
            var button = new Button { Content = text, HorizontalAlignment = HorizontalAlignment.Stretch };
            button.Click += (_, _) => Answer(text);
            answers.Children.Add(button);
        }
        Draw();
    }

    void Answer(string text)
    {
        if (!asking) return;
        asking = false;
        var good = Keyboard.RightHand.Where(k => k.Midi == midi).ToList();
        var ways = good.Select(k => k.Bellows).Distinct().ToList();
        bool correct = where ? picked.SetEquals(good) : text == (ways.Count == 2 ? "Les deux" : ways[0]);
        done++;
        if (correct) score++;
        status.Text = $"{(correct ? "Juste" : "Non")} : {Note.Name(midi)} se trouve en " +
                      $"{string.Join(", ", good.Select(k => $"{k.Button} {k.Bellows.ToLower()}"))} ({score}/{done})";
        answers.Children.Clear();
        try
        {
            Store.Journal.CountAnswerAsync(DateTime.Now);
            if (Count > 0) Store.Progress.RecordKeyAsync(Key.Value, correct, (DateTime.Now - asked).TotalSeconds, DateTime.Now);
        }
        catch (Exception e) { status.Text += $"\nNon enregistré : {e.Message}"; }
        Draw();
    }

    void Draw()
    {
        string way = bellows.SelectedIndex == 1 ? "Tiré" : "Poussé";
        bool hidden = asking;
        KeyboardView.Draw(board, Keyboard.RightHand.Where(k => k.Bellows == way), false,
            k => hidden ? "" : Note.Name(k.Midi),
            k => asking && where ? picked.Contains(k) : !asking && number > 0 && k.Midi == midi,
            k =>
            {
                if (!asking || !where) return;
                if (!picked.Remove(k)) picked.Add(k);
                Draw();
            });
    }
}
