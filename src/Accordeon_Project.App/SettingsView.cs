using Accordeon_Project.Core;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Windows.Storage.Pickers;

namespace Accordeon_Project.App;

public sealed class SettingsView : UserControl, IViewLifecycle
{
    readonly MicCheck mic = new();
    readonly Slider sensitivity = new() { Header = "Sensibilité du micro : vers la droite, il faut jouer plus fort", Minimum = 1.5, Maximum = 8, StepFrequency = 0.5, MaxWidth = 360, HorizontalAlignment = HorizontalAlignment.Left };
    readonly NumberBox reference = new() { Header = "Accord de votre instrument (La4, en Hz)", Minimum = 430, Maximum = 450, MaxWidth = 360, HorizontalAlignment = HorizontalAlignment.Left };
    readonly NumberBox goal = new() { Header = "Objectif par jour, en réponses (0 = aucun)", Minimum = 0, Maximum = 500, MaxWidth = 360, HorizontalAlignment = HorizontalAlignment.Left };
    readonly Slider tolerance = new() { Header = "Précision demandée : écart accepté en cents", Minimum = 10, Maximum = 50, StepFrequency = 5, Width = 360, HorizontalAlignment = HorizontalAlignment.Left };
    readonly TextBlock status = new() { TextWrapping = TextWrapping.Wrap };
    /// <summary>Affiche le dossier d'enregistrement choisi, ou « Par défaut » s'il n'y en a pas.</summary>
    readonly TextBlock recordingsFolder = new() { TextWrapping = TextWrapping.Wrap };
    Window? owner;
    bool loading;
    readonly DispatcherQueueTimer saveTimer;
    bool savePending;

    public SettingsView()
    {
        saveTimer = DispatcherQueue.GetForCurrentThread().CreateTimer();
        saveTimer.Interval = TimeSpan.FromMilliseconds(500);
        saveTimer.Tick += (_, _) => { saveTimer.Stop(); savePending = false; Save(); };
        var export = new Button { Content = "Exporter mes données" };
        var import = new Button { Content = "Importer une sauvegarde" };
        export.Click += async (_, _) => await Run(async () =>
        {
            var picker = new FileSavePicker { SuggestedFileName = $"accordeon-{DateTime.Now:yyyy-MM-dd}" };
            picker.FileTypeChoices.Add("Sauvegarde", new List<string> { ".zip" });
            WinRT.Interop.InitializeWithWindow.Initialize(picker, WinRT.Interop.WindowNative.GetWindowHandle(owner));
            if (await picker.PickSaveFileAsync() is not { } file) return;
            Backup.Export(Store.Folder, file.Path);
            status.Text = $"Sauvegarde créée : {file.Path}";
        });
        import.Click += async (_, _) => await Run(async () =>
        {
            var picker = new FileOpenPicker();
            picker.FileTypeFilter.Add(".zip");
            WinRT.Interop.InitializeWithWindow.Initialize(picker, WinRT.Interop.WindowNative.GetWindowHandle(owner));
            if (await picker.PickSingleFileAsync() is not { } file) return;
            Backup.Import(file.Path, Store.Folder);
            Store.Reload();
            Show();
            status.Text = "Sauvegarde importée. Les anciens fichiers sont gardés avec l’extension « .avant-import ».";
        });

        // Section « Mes enregistrements » : choix du dossier et lancement de la vue d'enregistrement.
        var chooseFolder = new Button { Content = "Choisir le dossier d'enregistrement…" };
        var recordSounds = new Button { Content = "Enregistrer mes sons" };
        chooseFolder.Click += async (_, _) => await Run(async () =>
        {
            var picker = new FolderPicker();
            WinRT.Interop.InitializeWithWindow.Initialize(picker, WinRT.Interop.WindowNative.GetWindowHandle(owner));
            if (await picker.PickSingleFolderAsync() is not { } folder) return;
            // Le chemin est écrit directement dans les réglages puis sauvegardé immédiatement,
            // indépendamment de la sauvegarde débouncée des autres paramètres.
            Store.Settings.RecordingsFolder = folder.Path;
            try { _ = Store.SaveSettingsAsync(); }
            catch (Exception e) { status.Text = $"Dossier non enregistré. {Practice.Friendly(e)}"; }
            UpdateRecordingsFolderText();
            status.Text = $"Dossier d'enregistrement : {folder.Path}";
        });
        recordSounds.Click += async (_, _) => await Run(async () =>
        {
            // Ouvre la vue d'enregistrement dans une boîte de dialogue ;
            // à la fermeture, le micro partagé est remis à zéro pour les autres vues.
            var dialog = new ContentDialog
            {
                Title = "Enregistrer mes sons",
                Content = new SoundRecorderView(),
                CloseButtonText = "Fermer",
                DefaultButton = ContentDialogButton.Close,
                XamlRoot = XamlRoot,
            };
            await dialog.ShowAsync();
            await MicService.Shared.ResetAsync();
        });

        sensitivity.ValueChanged += (_, _) => ScheduleSave();
        reference.ValueChanged += (_, _) => ScheduleSave();
        goal.ValueChanged += (_, _) => ScheduleSave();
        tolerance.ValueChanged += (_, _) => ScheduleSave();

        static TextBlock Help(string text, string style = "CaptionTextBlockStyle") =>
            new() { Text = text, TextWrapping = TextWrapping.Wrap, Style = (Style)Application.Current.Resources[style] };
        var advanced = new StackPanel { Spacing = 8 };
        foreach (UIElement element in new UIElement[]
        {
            sensitivity, Help("Augmentez si des bruits déclenchent l’écoute, diminuez si vos notes ne sont pas entendues. Valeur habituelle : 3."),
            reference, Help("440 Hz est la référence courante ; certains accordéons sont accordés à 441 Hz ou plus."),
            tolerance, Help("Main droite, notes seules. À 50, toute la note est acceptée ; plus bas, la justesse est exigée."),
        }) advanced.Children.Add(element);

        var panel = new StackPanel { Spacing = 16, Padding = new Thickness(24), MaxWidth = 720 };
        foreach (UIElement element in new UIElement[]
        {
            Help("Paramètres", "TitleTextBlockStyle"), mic, goal,
            new Expander { Header = "Réglages avancés", Content = advanced, HorizontalAlignment = HorizontalAlignment.Stretch },
            Help("Vos données", "SubtitleTextBlockStyle"), export, import, status,
            Help("Mes enregistrements", "SubtitleTextBlockStyle"), chooseFolder, recordingsFolder, recordSounds,
        }) panel.Children.Add(element);
        Content = new ScrollViewer { Content = panel };
    }

    public void Leave()
    {
        mic.Stop();
        if (savePending) { saveTimer.Stop(); savePending = false; Save(); }
    }

    /// <summary>Fenêtre propriétaire, fixée une fois au démarrage pour les sélecteurs de fichiers.</summary>
    public void SetOwner(Window window) => owner = window;

    public void OnEnter() => Show();

    public void OnLeave() => Leave();

    /// <summary>Relit la liste des micros et les réglages.</summary>
    public void Show(Window? window = null)
    {
        owner = window ?? owner;
        loading = true;
        mic.Refresh();
        sensitivity.Value = Store.Settings.Sensitivity;
        reference.Value = Store.Settings.A4;
        goal.Value = Store.Settings.DailyGoal;
        tolerance.Value = Store.Settings.Tolerance;
        UpdateRecordingsFolderText();
        loading = false;
    }

    /// <summary>Affiche le chemin du dossier d'enregistrement, ou « Par défaut » s'il n'est pas défini.</summary>
    void UpdateRecordingsFolderText() =>
        recordingsFolder.Text = string.IsNullOrWhiteSpace(Store.Settings.RecordingsFolder)
            ? "Dossier d'enregistrement : Par défaut"
            : $"Dossier d'enregistrement : {Store.Settings.RecordingsFolder}";

    void ScheduleSave()
    {
        if (loading) return;
        saveTimer.Stop();
        savePending = true;
        saveTimer.Start();
    }

    void Save()
    {
        if (loading || double.IsNaN(reference.Value) || double.IsNaN(goal.Value)) return;
        Store.Settings.DailyGoal = (int)goal.Value;
        Store.Settings.Tolerance = tolerance.Value;
        Store.Settings.Sensitivity = sensitivity.Value;
        Store.Settings.A4 = reference.Value;
        try { _ = Store.SaveSettingsAsync(); }
        catch (Exception e) { status.Text = $"Réglages non enregistrés. {Practice.Friendly(e)}"; }
    }

    async Task Run(Func<Task> action)
    {
        try { await action(); }
        catch (Exception e) { status.Text = e is InvalidDataException or InvalidOperationException ? e.Message : Practice.Friendly(e); }
    }
}
