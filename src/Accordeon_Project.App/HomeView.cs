using Accordeon_Project.Core;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace Accordeon_Project.App;

public sealed class HomeView : UserControl
{
    readonly StackPanel panel = new() { Spacing = 16, Padding = new Thickness(24), MaxWidth = 960 };

    /// <summary>0 droite, 1 gauche, 2 accords, 3 généralités.</summary>
    public event Action<int, int, Skill, int>? Start; // catégorie, rangée, niveau, longueur
    public event Action<Skill, List<Position>>? Review;
    public event Action<string>? Open;
    public event Action<SessionPlan>? StartSession;

    bool narrow;
    SessionState dailySession = SessionState.Standard20();

    public HomeView()
    {
        Content = new ScrollViewer { Content = panel };
        SizeChanged += (_, size) =>
        {
            if (size.NewSize.Width < 700 == narrow) return;
            narrow = !narrow;
            Refresh();
        };
    }

    public void Refresh()
    {
        panel.Children.Clear();
        panel.Children.Add(Text("Que travailler aujourd’hui ?", "TitleTextBlockStyle"));

        var plan = dailySession.Plan;
        var session = new StackPanel { Spacing = 8 };
        session.Children.Add(Text($"Ta séance du jour — {plan.Name}", "SubtitleTextBlockStyle"));

        var duration = new ComboBox { Header = "Durée", HorizontalAlignment = HorizontalAlignment.Left };
        foreach (var label in new[] { "15 min", "20 min", "30 min" }) duration.Items.Add(label);
        duration.SelectedIndex = plan.DurationMinutes switch { 15 => 0, 30 => 2, _ => 1 };
        duration.SelectionChanged += (_, _) =>
        {
            dailySession = duration.SelectedIndex switch { 0 => SessionState.Quick15(), 2 => SessionState.Full30(), _ => SessionState.Standard20() };
            Refresh();
        };
        session.Children.Add(duration);

        foreach (var activity in plan.Activities)
            session.Children.Add(Text($"• {activity.Kind} ({activity.Minutes} min) — {activity.Goal}"));
        var startSession = Btn("Commencer la séance", () => StartSession?.Invoke(dailySession.Plan));
        startSession.Style = (Style)Application.Current.Resources["AccentButtonStyle"];
        session.Children.Add(startSession);
        panel.Children.Add(Card(session));

        var progress = Store.Progress;
        var advice = Coach.Today(progress, DateTime.Now);
        bool beginner = progress.Totals().Attempts == 0;

        var today = new StackPanel { Spacing = 8 };
        today.Children.Add(Text(advice.Title, "SubtitleTextBlockStyle"));
        today.Children.Add(Text(advice.Reason));
        var go = Btn(beginner ? "Commencer (3 questions)" : "Commencer", () =>
        {
            if (advice.Keys is { } keys) Review?.Invoke(advice.Skill, keys);
            else Start?.Invoke(0, advice.Row, advice.Skill, beginner ? 3 : 10);
        });
        go.Style = (Style)Application.Current.Resources["AccentButtonStyle"];
        today.Children.Add(go);
        panel.Children.Add(Card(today));

        var s = Store.Settings;
        var actions = new List<FrameworkElement>();
        if (s.LastCategory >= 0)
        {
            string name = new[] { "main droite", "main gauche", "accords", "généralités" }[Math.Min(s.LastCategory, 3)];
            actions.Add(Btn($"Reprendre : {name}", () => Start?.Invoke(s.LastCategory, s.LastRows, (Skill)s.LastLevel, s.SessionLength)));
        }
        actions.Add(Btn("Entraînement libre", () => Start?.Invoke(0, 0, Skill.Jeu, 0)));
        actions.Add(Btn("Choisir un exercice", () => Open?.Invoke("play")));
        panel.Children.Add(Row(actions.ToArray()));

        var course = new StackPanel { Spacing = 8 };
        course.Children.Add(Text("Votre parcours, main droite", "SubtitleTextBlockStyle"));
        var current = Coach.Current(progress);
        foreach (var step in Coach.Course)
        {
            var (mastered, total) = Coach.Count(progress, step);
            string mark = Coach.Done(progress, step) ? "✓ acquis" : step == current ? "▶ en cours" : "à venir";
            var line = Btn($"{step.Title}  ·  {mark}  ·  {mastered}/{total}", () => Start?.Invoke(0, step.Row, step.Skill, 10));
            line.HorizontalContentAlignment = HorizontalAlignment.Left;
            course.Children.Add(line);
        }
        course.Children.Add(Text("Une note est maîtrisée après des réussites à plusieurs jours d’écart. Une étape est acquise à 80 %.", "CaptionTextBlockStyle"));

        var recent = new StackPanel { Spacing = 8 };
        recent.Children.Add(Text("Votre pratique", "SubtitleTextBlockStyle"));
        int done = Store.Journal.Answers(DateTime.Now), goal = s.DailyGoal;
        recent.Children.Add(Text(goal > 0 ? $"Aujourd’hui : {done} réponse(s) sur un objectif de {goal}." : $"Aujourd’hui : {done} réponse(s)."));
        if (goal > 0) recent.Children.Add(new ProgressBar { Maximum = goal, Value = Math.Min(done, goal) });
        recent.Children.Add(Text($"Jours d’entraînement sur les 7 derniers : {Store.Journal.ActiveDays(DateTime.Now)}."));
        var weak = progress.Weakest(Keyboard.RightHand, 3)
            .Concat(progress.Weakest(LeftHand.All.Select(k => k.Position).ToList(), 3)).ToList();
        if (weak.Count > 0) recent.Children.Add(Text("À revoir", "BodyStrongTextBlockStyle"));
        foreach (var item in weak)
            recent.Children.Add(Btn(Describe(item), () => Train(item)));
        var allSessions = Store.Journal.Recent(int.MaxValue).ToList();
        if (allSessions.Count > 0)
        {
            recent.Children.Add(Text("Dernières séances", "BodyStrongTextBlockStyle"));
            var scored = allSessions.Where(x => x.Total > 0).ToList();
            double rate = scored.Count > 0 ? scored.Average(x => (double)x.Score / x.Total) : 0;
            recent.Children.Add(Text($"📊 {allSessions.Count} séance(s) au total · taux de réussite moyen : {rate:P0}", "CaptionTextBlockStyle"));
            foreach (var x in allSessions.Take(3))
                recent.Children.Add(Text($"{x.Date:dd/MM HH:mm} · {x.Label} · {x.Score}/{x.Total}"));
        }

        // NB : Journal n'expose pas publiquement Sessions ; Recent(int.MaxValue) renvoie toutes les séances.
        var skills = new SkillsAnalyzer().Analyze(Store.Journal.Recent(int.MaxValue));
        if (skills.Count > 0)
        {
            recent.Children.Add(Text("Points à travailler", "BodyStrongTextBlockStyle"));
            foreach (var stat in skills.Take(3))
                recent.Children.Add(Text($"{stat.Name} · {stat.AverageSuccessRate:P0} · {stat.SessionCount} séance(s)", "CaptionTextBlockStyle"));
        }

        var recos = new RecommendationEngine().Recommend(skills);
        if (recos.Count > 0)
        {
            recent.Children.Add(Text("Recommandations", "BodyStrongTextBlockStyle"));
            foreach (var r in recos)
            {
                recent.Children.Add(Text(r.Title, "BodyStrongTextBlockStyle"));
                recent.Children.Add(Text(r.Reason, "CaptionTextBlockStyle"));
            }
        }

        var program = new AdaptiveSessionBuilder().Build(skills, dailySession.Plan.DurationMinutes);
        recent.Children.Add(Text("Programme adapté", "BodyStrongTextBlockStyle"));
        foreach (var block in program)
            recent.Children.Add(Text($"{block.Activity} · {block.Minutes} min · {block.Focus}", "CaptionTextBlockStyle"));

        panel.Children.Add(Row(Card(course), Card(recent)));
    }

    void Train(Weak chosen)
    {
        var hand = chosen.Position.Button.StartsWith("MG") ? LeftHand.All.Select(k => k.Position).ToList() : Keyboard.RightHand;
        Review?.Invoke(chosen.Skill, Coach.ReviewKeys(Store.Progress, hand, chosen));
    }

    static string Describe(Weak w)
    {
        var p = w.Position;
        string what;
        if (p.Button.StartsWith("MG"))
        {
            var key = LeftHand.All.First(k => k.Position == p);
            what = $"{key.Kind} {key.Name}" + (w.Skill == Skill.Visuel ? $" · {p.Bellows.ToLower()}" : "");
        }
        else what = w.Skill == Skill.Visuel ? $"Bouton {p.Button} · {p.Bellows.ToLower()}" : Note.Name(p.Midi);
        string badge = w.Skill switch { Skill.Visuel => "à l’écran", Skill.Jeu => "à jouer", _ => "à l’oreille" };
        return $"{what}, {badge} : {w.Correct}/{w.Attempts} juste(s)";
    }

    static Button Btn(string text, Action run)
    {
        var button = new Button
        {
            Content = new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap },
            MinHeight = 40,
            HorizontalAlignment = HorizontalAlignment.Stretch,
        };
        button.Click += (_, _) => run();
        return button;
    }

    static Border Card(UIElement child) => new()
    {
        Child = child,
        Padding = new Thickness(16),
        CornerRadius = new CornerRadius(6),
        BorderThickness = new Thickness(1),
        Background = (Brush)Application.Current.Resources["CardBackgroundFillColorDefaultBrush"],
        BorderBrush = (Brush)Application.Current.Resources["CardStrokeColorDefaultBrush"],
    };

    FrameworkElement Row(params FrameworkElement[] items)
    {
        if (narrow)
        {
            var stack = new StackPanel { Spacing = 12 };
            foreach (var item in items) stack.Children.Add(item);
            return stack;
        }
        var grid = new Grid { ColumnSpacing = 16 };
        for (int i = 0; i < items.Length; i++)
        {
            grid.ColumnDefinitions.Add(new ColumnDefinition());
            Grid.SetColumn(items[i], i);
            grid.Children.Add(items[i]);
        }
        return grid;
    }

    static TextBlock Text(string text, string? style = null)
    {
        var block = new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap };
        if (style is not null) block.Style = (Style)Application.Current.Resources[style];
        return block;
    }
}
