using Accordeon_Project.Core;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace Accordeon_Project.App;

public sealed class ProgressView : UserControl, IViewLifecycle
{
    public void OnEnter() => Refresh();

    public void OnLeave() { } // rien à arrêter : la page « Progrès » n'écoute rien
    static readonly Dictionary<Skill, string> SkillNames = new()
    {
        [Skill.Visuel] = "Reconnaître à l’écran",
        [Skill.Jeu] = "Jouer d’après le nom",
        [Skill.Oreille] = "Retrouver à l’oreille",
    };
    readonly StackPanel summary = new() { Spacing = 8 };
    readonly ComboBox skill = new() { Header = "Compétence", HorizontalAlignment = HorizontalAlignment.Stretch };
    readonly ComboBox hand = new() { Header = "Clavier", HorizontalAlignment = HorizontalAlignment.Stretch };
    readonly RadioButtons bellows = new() { Header = "Soufflet", MaxColumns = 2 };
    readonly TextBlock detail = new() { TextWrapping = TextWrapping.Wrap };
    readonly Canvas board = new();

    public ProgressView()
    {
        foreach (var name in SkillNames.Values) skill.Items.Add(name);
        hand.Items.Add("Main droite");
        hand.Items.Add("Main gauche");
        bellows.Items.Add("Poussé");
        bellows.Items.Add("Tiré");
        skill.SelectedIndex = hand.SelectedIndex = bellows.SelectedIndex = 0;
        skill.SelectionChanged += (_, _) => Draw();
        hand.SelectionChanged += (_, _) => Draw();
        bellows.SelectionChanged += (_, _) => Draw();

        var side = new StackPanel { Spacing = 12 };
        var legend = new TextBlock { Text = "✓ vert : maîtrisé. ~ orange : en cours. ! rouge : à revoir. Gris : jamais vu. La maîtrise monte de 0 à 5 avec des réussites à des jours différents (3 = maîtrisé) ; une erreur la remet à 0. Cliquez sur un bouton.", TextWrapping = TextWrapping.Wrap };
        foreach (UIElement e in new UIElement[] { summary, skill, hand, bellows, legend, detail }) side.Children.Add(e);
        var grid = new Grid { Padding = new Thickness(24), ColumnSpacing = 24 };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(360) });
        grid.ColumnDefinitions.Add(new ColumnDefinition());
        var view = new Viewbox { Child = board };
        Grid.SetColumn(view, 1);
        grid.Children.Add(new ScrollViewer { Content = side });
        grid.Children.Add(view);
        Content = Responsive.Wrap(grid, 760);
    }

    public void Refresh()
    {
        summary.Children.Clear();
        var right = Keyboard.RightHand;
        var left = LeftHand.All.Select(k => k.Position).ToList();
        var untouched = new List<string>();
        foreach (var s in Enum.GetValues<Skill>())
            foreach (var (title, keys) in new[] { ("droite", right), ("gauche", (IReadOnlyList<Position>)left) })
            {
                var items = keys.DistinctBy(k => s == Skill.Visuel ? $"{k.Button}{k.Bellows}" : $"{k.Midi}").ToList();
                Line($"{SkillNames[s]}, main {title}", items.Select(k => Store.Progress.Get(s, k)).OfType<Stat>().ToList(), items.Count);
            }
        for (int level = 1; level <= 3; level++)
            Line($"Accords, niveau {level}", Store.Progress.Group(ProgressKey.ChordGroup(level).Value), Chords.All.Select(c => c.Chord).Distinct().Count());
        Line("Notes et soufflet", Store.Progress.Group(ProgressKey.GeneralGroup().Value), 2 * right.Select(k => k.Midi).Distinct().Count());
        summary.Children.Add(new TextBlock
        {
            TextWrapping = TextWrapping.Wrap,
            Text = untouched.Count == 0 ? "" : $"Pas encore essayé : {string.Join(" ; ", untouched)}.",
        });
        Draw();

        void Line(string title, List<Stat> stats, int total)
        {
            if (stats.Count == 0) { untouched.Add(title); return; }
            int mastered = stats.Count(x => x.Box >= 3), learning = stats.Count(x => x.Box is 1 or 2), review = stats.Count(x => x.Box == 0);
            summary.Children.Add(new TextBlock
            {
                TextWrapping = TextWrapping.Wrap,
                Text = $"{title}\nMaîtrisés : {mastered} · en cours : {learning} · à revoir : {review} · jamais vus : {Math.Max(0, total - stats.Count)}",
            });
            summary.Children.Add(new ProgressBar { Maximum = total, Value = mastered });
        }
    }

    void Draw()
    {
        var current = (Skill)skill.SelectedIndex;
        string way = bellows.SelectedIndex == 1 ? "Tiré" : "Poussé";
        bool isLeft = hand.SelectedIndex == 1;
        var keys = isLeft
            ? LeftHand.All.Where(k => k.Position.Bellows == way).Select(k => (k.Position, Name: k.Name, At: (k.X, k.Y)))
            : Keyboard.RightHand.Where(k => k.Bellows == way).Select(k => (Position: k, Name: Note.Name(k.Midi), At: Accordeon_Project.Core.Layout.Center(k, false)));
        board.Width = isLeft ? 155 : Accordeon_Project.Core.Layout.Width;
        board.Height = isLeft ? 440 : Accordeon_Project.Core.Layout.Height;
        board.Children.Clear();
        detail.Text = "";
        foreach (var (position, name, at) in keys)
        {
            var stat = Store.Progress.Get(current, position);
            string symbol = stat is null ? "" : stat.Box >= 3 ? " ✓" : stat.Box >= 1 ? " ~" : " !";
            var button = new Button { Content = name + symbol, Width = 64, Height = 64, MinWidth = 0, Padding = new Thickness(0), CornerRadius = new CornerRadius(32) };
            if (stat is not null)
            {
                var color = stat.Box >= 3 ? Windows.UI.Color.FromArgb(255, 16, 124, 16)
                    : stat.Box >= 1 ? Windows.UI.Color.FromArgb(255, 160, 90, 0)
                    : Windows.UI.Color.FromArgb(255, 170, 40, 40);
                var fill = new SolidColorBrush(color);
                var white = new SolidColorBrush(Microsoft.UI.Colors.White);
                foreach (var state in new[] { "", "PointerOver", "Pressed" })
                {
                    button.Resources["ButtonBackground" + state] = fill;
                    button.Resources["ButtonForeground" + state] = white;
                }
                button.Background = fill;
                button.Foreground = white;
            }
            button.Click += (_, _) => detail.Text = stat is null
                ? $"{name} : jamais travaillé."
                : $"{name}\n{stat.Correct}/{stat.Attempts} justes ({100 * stat.Correct / stat.Attempts} %)\n" +
                  (stat.Correct > 0 ? $"Temps moyen : {stat.Seconds / stat.Correct:F1} s\n" : "") +
                  $"Dernière révision : {stat.Last:dd/MM/yyyy}\nMaîtrise : {stat.Box}/5" + (stat.FastDays >= 3 ? " · instinctif" : "");
            Canvas.SetLeft(button, at.X - 32);
            Canvas.SetTop(button, at.Y - 32);
            board.Children.Add(button);
        }
    }
}
