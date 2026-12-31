using Accordeon_Project.Core;
using System.Runtime.InteropServices;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Windows.Graphics;

namespace Accordeon_Project.App;

public sealed partial class MainWindow : Window
{
    SessionState? session; // séance en cours depuis l'accueil, null sinon
    IViewLifecycle? current; // vue actuellement affichée parmi celles qui ont un cycle de vie

    public MainWindow()
    {
        InitializeComponent();
        SettingsPage.SetOwner(this); // fenêtre propriétaire des sélecteurs de fichiers, fixée une fois
        HomePage.Review += async (skill, keys) =>
        {
            bool left = keys[0].Button.StartsWith("MG");
            Show("play", left ? 1 : 0);
            if (left) Left.StartReview(skill, keys);
            else await Challenge.StartReview(skill, keys.ToArray());
        };
        HomePage.Start += async (category, rows, skill, length) =>
        {
            Show("play", category);
            if (category == 0) await Challenge.Launch(rows, skill, length);
            else if (category == 1) Left.Launch(skill, length);
            else if (category == 2) Chord.Launch(skill, length);
            else General.Launch(length);
        };
        HomePage.Open += page => Show(page, Math.Max(Hand.SelectedIndex, 0));
        HomePage.StartSession += StartSession;
#if DEBUG
        TodoEntry.Visibility = Visibility.Visible; // suivi du développement, absent de la version livrée
#endif
        Title = "Accordéon Project";
        AppWindow.TitleBar.PreferredTheme = Microsoft.UI.Windowing.TitleBarTheme.UseDefaultAppMode;
        SizeAndCenter();
        ApplyMinimumSize();
        // La taille minimale est en pixels physiques : on la recalcule si l'écran ou l'échelle change.
        AppWindow.Changed += (_, change) => { if (change.DidPositionChange || change.DidSizeChange) ApplyMinimumSize(); };
        var root = (FrameworkElement)Content;
        root.Loaded += (_, _) => root.XamlRoot.Changed += (_, _) => ApplyMinimumSize();
        root.Loaded += async (_, _) => await Welcome(root);
        Hand.SelectedIndex = 0;
        Navigation.SelectedItem = Navigation.MenuItems[0];
        Closed += async (_, _) =>
        {
            Explorer.Release();
            Challenge.Release();
            Left.Release();
            Chord.Release();
            Sequence.Release();
            // Attend la fin des écritures disque en file (audit #13).
            await WriteQueue.FlushAsync();
        };
    }

    void Show(string page, int category)
    {
        Hand.SelectedIndex = category;
        Navigation.SelectedItem = Navigation.MenuItems.Concat(Navigation.FooterMenuItems)
            .Cast<NavigationViewItem>().First(i => (string)i.Tag == page);
    }

    /// <summary>Première utilisation : présentation, micro, instrument, premier exercice. Peut être ignorée.</summary>
    async Task Welcome(FrameworkElement root)
    {
        // Les utilisateurs qui ont déjà des réponses enregistrées ne sont pas interrompus.
        if (Store.Settings.Welcomed || Store.Progress.Totals().Attempts > 0) return;
        var mic = new MicCheck();
        var panel = new StackPanel { Spacing = 12 };
        panel.Children.Add(new TextBlock { TextWrapping = TextWrapping.Wrap, Text = "Accordéon Project vous aide à connaître votre accordéon diatonique : notes, boutons, poussé et tiré, accords." });
        panel.Children.Add(mic);
        panel.Children.Add(new TextBlock { TextWrapping = TextWrapping.Wrap, Text = "Instrument pris en charge : trois rangées à la main droite, main gauche à 12 boutons. Comparez avec « Mon clavier »." });
        panel.Children.Add(new TextBlock { TextWrapping = TextWrapping.Wrap, Text = "Le premier exercice (3 questions) se fait sans micro : vous pourrez le régler plus tard." });
        var dialog = new ContentDialog
        {
            XamlRoot = root.XamlRoot,
            Title = "Bienvenue dans Accordéon Project",
            Content = new ScrollViewer { Content = panel },
            PrimaryButtonText = "Premier exercice",
            CloseButtonText = "Plus tard",
            DefaultButton = ContentDialogButton.Primary,
        };
        var answer = await dialog.ShowAsync();
        mic.Stop();
        Store.Settings.Welcomed = true;
        try { await Store.SaveSettingsAsync(); }
        catch (Exception e) { Practice.Log(e); }
        if (answer != ContentDialogResult.Primary) return;
        Show("play", 0);
        await Challenge.Launch(0, Skill.Visuel, 3);
    }

    // Tailles voulues en pixels effectifs (à 100 %).
    const int StartWidth = 1200, StartHeight = 1000, MinimumSide = 500;

    [DllImport("user32.dll")]
    static extern uint GetDpiForWindow(IntPtr window);

    DisplayArea Display => DisplayArea.GetFromWindowId(AppWindow.Id, DisplayAreaFallback.Nearest);

    /// <summary>Convertit en pixels physiques, sans dépasser la zone de travail.</summary>
    int Physical(int effective, int available)
    {
        double scale = GetDpiForWindow(WinRT.Interop.WindowNative.GetWindowHandle(this)) / 96.0;
        return Math.Min((int)Math.Round(effective * scale), available);
    }

    void SizeAndCenter()
    {
        var display = Display;
        var area = display.WorkArea;
        int width = Physical(StartWidth, area.Width), height = Physical(StartHeight, area.Height);
        AppWindow.MoveAndResize(new RectInt32((area.Width - width) / 2, (area.Height - height) / 2, width, height), display);
    }

    void ApplyMinimumSize()
    {
        if (AppWindow.Presenter is not OverlappedPresenter presenter) return;
        var area = Display.WorkArea;
        int width = Physical(MinimumSide, area.Width), height = Physical(MinimumSide, area.Height);
        if (presenter.PreferredMinimumWidth != width) presenter.PreferredMinimumWidth = width;
        if (presenter.PreferredMinimumHeight != height) presenter.PreferredMinimumHeight = height;
    }

    async void OnNavigate(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
    {
        string? tag = (args.SelectedItem as NavigationViewItem)?.Tag as string;
        HomePage.Visibility = tag == "home" ? Visibility.Visible : Visibility.Collapsed;
        if (tag == "home") HomePage.Refresh();
        LearnPage.Visibility = tag == "learn" ? Visibility.Visible : Visibility.Collapsed;
        if (tag == "learn") RefreshLearn();
        Explorer.Visibility = tag == "explore" ? Visibility.Visible : Visibility.Collapsed;
        ChallengePage.Visibility = tag == "play" ? Visibility.Visible : Visibility.Collapsed;
        ProgressPage.Visibility = tag == "progress" ? Visibility.Visible : Visibility.Collapsed;
        SoundPage.Visibility = tag == "sound" ? Visibility.Visible : Visibility.Collapsed;
        TodoPage.Visibility = tag == "todo" ? Visibility.Visible : Visibility.Collapsed;
        SettingsPage.Visibility = tag == "settings" ? Visibility.Visible : Visibility.Collapsed;
        // Cycle de vie uniforme : on quitte la vue précédente, puis on entre dans la nouvelle.
        current?.OnLeave();
        current = tag switch
        {
            "progress" => ProgressPage,
            "todo" => TodoPage,
            "settings" => SettingsPage,
            "sound" => SoundPage,
            // Les quatre vues d'entraînement partagent la page « Jouer » : la sous-vue active suit le choix de main.
            "play" => Hand.SelectedIndex switch { 1 => Left, 2 => Chord, 3 => null, 4 => Sequence, _ => Challenge },
            _ => null,
        };
        current?.OnEnter();
        if (tag == "settings")
        {
            await Challenge.ResetMic();
            await Left.ResetMic();
            await Chord.ResetMic();
            await Sequence.ResetMic();
            return;
        }
        UpdateSessionBanner(); // le bandeau ne vit que sur la page « Jouer »
    }

    /// <summary>« Jouer » depuis l'accueil : lance la séance choisie et affiche son bandeau.</summary>
    void StartSession(SessionPlan plan)
    {
        session = new SessionState(plan);
        Practice.ActiveSession = session;
        Show("play", Math.Max(Hand.SelectedIndex, 0));
        UpdateSessionBanner();
    }

    /// <summary>Bandeau de séance : nature et durée de l'activité, objectif, progression et bouton « Activité suivante » ou « Terminer ».</summary>
    void UpdateSessionBanner()
    {
        SessionBanner.Children.Clear();
        if (session is null || session.Finished)
        {
            SessionBanner.Visibility = Visibility.Collapsed;
            return;
        }
        SessionBanner.Visibility = Visibility.Visible;
        SessionActivity current = session.Current!;
        var text = new TextBlock
        {
            Text = $"{session.Plan.Name} · {current.Kind} · {current.Minutes} min · " +
                   $"activité {session.Index + 1}/{session.Plan.Activities.Count} — {current.Goal}",
            TextWrapping = TextWrapping.Wrap,
            VerticalAlignment = VerticalAlignment.Center,
        };
        var button = new Button
        {
            Content = session.Index == session.Plan.Activities.Count - 1 ? "Terminer" : "Activité suivante",
            VerticalAlignment = VerticalAlignment.Center,
        };
        Grid.SetColumn(button, 1);
        button.Click += (_, _) => { if (session?.Advance() is null) FinishSession(); else UpdateSessionBanner(); };
        SessionBanner.Children.Add(text);
        SessionBanner.Children.Add(button);
    }

    /// <summary>Fin de séance : bilan dans une boîte de dialogue, puis le bandeau disparaît.</summary>
    void FinishSession()
    {
        if (session is null) return;
        string bilan = session.Bilan();
        int score = session.Scores.Values.Sum(v => v.Correct);
        int total = session.Scores.Values.Sum(v => v.Total);
        var plan = session.Plan;
        session = null;
        Practice.ActiveSession = null;
        SessionBanner.Visibility = Visibility.Collapsed;
        try { Store.Journal.AddAsync(new Session(DateTime.Now, plan.Name, score, total, plan.DurationMinutes, bilan)); }
        catch (Exception e) { Practice.Log(e); }
        var dialog = new ContentDialog
        {
            XamlRoot = ChallengePage.XamlRoot,
            Title = "Bilan de la séance",
            Content = new TextBlock { Text = bilan, TextWrapping = TextWrapping.Wrap },
            CloseButtonText = "Fermer",
        };
        _ = dialog.ShowAsync();
    }

    /// <summary>« Apprendre » : la liste du parcours, étape par étape ; un clic lance l’exercice correspondant.</summary>
    void RefreshLearn()
    {
        LearnPanel.Children.Clear();
        var progress = Store.Progress;
        var current = Coach.Current(progress);
        var title = new TextBlock { Text = "Votre parcours, main droite", TextWrapping = TextWrapping.Wrap };
        title.Style = (Style)Application.Current.Resources["TitleTextBlockStyle"];
        LearnPanel.Children.Add(title);
        foreach (var step in Coach.Course)
        {
            var (mastered, total) = Coach.Count(progress, step);
            string mark = Coach.Done(progress, step) ? "✓ acquis" : step == current ? "▶ en cours" : "à venir";
            var line = new Button
            {
                Content = new TextBlock { Text = $"{step.Title}  ·  {mark}  ·  {mastered}/{total}", TextWrapping = TextWrapping.Wrap },
                MinHeight = 40,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                HorizontalContentAlignment = HorizontalAlignment.Left,
            };
            line.Click += async (_, _) =>
            {
                Show("play", step.Row);
                await Challenge.Launch(step.Row, step.Skill, 10);
            };
            LearnPanel.Children.Add(line);
        }
        var note = new TextBlock
        {
            Text = "Une note est maîtrisée après des réussites à plusieurs jours d’écart. Une étape est acquise à 80 %.",
            TextWrapping = TextWrapping.Wrap,
        };
        note.Style = (Style)Application.Current.Resources["CaptionTextBlockStyle"];
        LearnPanel.Children.Add(note);
    }

    async void OnHand(object sender, SelectionChangedEventArgs args)
    {
        if (Challenge is null || Left is null) return;
        bool left = Hand.SelectedIndex > 0;
        Challenge.Visibility = left ? Visibility.Collapsed : Visibility.Visible;
        Left.Visibility = Hand.SelectedIndex == 1 ? Visibility.Visible : Visibility.Collapsed;
        Chord.Visibility = Hand.SelectedIndex == 2 ? Visibility.Visible : Visibility.Collapsed;
        Left.SetCategory(false);
        General.Visibility = Hand.SelectedIndex == 3 ? Visibility.Visible : Visibility.Collapsed;
        Sequence.Visibility = Hand.SelectedIndex == 4 ? Visibility.Visible : Visibility.Collapsed;
        if (Hand.SelectedIndex != 2) Chord.Stop();
        if (Hand.SelectedIndex != 1) Left.Stop();
        if (Hand.SelectedIndex != 4) await Sequence.Stop();
        if (left) await Challenge.Stop();
        else Left.Stop();
    }
}
