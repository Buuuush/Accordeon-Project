using Accordeon_Project.Core;
using Microsoft.UI.Xaml.Controls;
using NAudio.CoreAudioApi;

namespace Accordeon_Project.App;

/// <summary>Choix du micro et test avec indicateur de niveau.</summary>
public sealed class MicCheck : UserControl
{
    readonly ComboBox mics = new() { Header = "Microphone", MaxWidth = 360 };
    readonly Button test = new() { Content = "Tester le micro" };
    readonly ProgressBar level = new() { Maximum = 1, MaxWidth = 360 };
    readonly TextBlock status = new() { TextWrapping = Microsoft.UI.Xaml.TextWrapping.Wrap };
    int generation;
    bool loading;

    public MicCheck()
    {
        var panel = new StackPanel { Spacing = 8 };
        panel.Children.Add(mics);
        panel.Children.Add(test);
        panel.Children.Add(level);
        panel.Children.Add(status);
        Content = panel;
        mics.SelectionChanged += async (_, _) =>
        {
            if (loading || mics.SelectedItem is not ComboBoxItem { Tag: string id }) return;
            Stop();
            Store.Settings.MicId = id.Length == 0 ? null : id;
            try { await Store.SaveSettingsAsync(); }
            catch (Exception e) { status.Text = Practice.Friendly(e); }
        };
        test.Click += async (_, _) => await Test();
        Unloaded += (_, _) => Stop();
        Refresh();
    }

    public void Refresh()
    {
        loading = true;
        mics.Items.Clear();
        mics.Items.Add(new ComboBoxItem { Content = "Micro par défaut de Windows", Tag = "" });
        try
        {
            using var devices = new MMDeviceEnumerator();
            foreach (var device in devices.EnumerateAudioEndPoints(DataFlow.Capture, DeviceState.Active))
                mics.Items.Add(new ComboBoxItem { Content = device.FriendlyName, Tag = device.ID });
        }
        catch (Exception e) { status.Text = Practice.Friendly(e); }
        mics.SelectedItem = mics.Items.Cast<ComboBoxItem>()
            .FirstOrDefault(i => (string)i.Tag == (Store.Settings.MicId ?? "")) ?? mics.Items[0];
        loading = false;
    }

    public void Stop()
    {
        generation++;
        level.Value = 0;
        status.Text = "";
        test.IsEnabled = true;
    }

    /// <summary>Écoute 8 secondes. Le verdict porte sur le plus fort niveau reçu.</summary>
    async Task Test()
    {
        int gen = ++generation;
        test.IsEnabled = false;
        status.Text = "Jouez quelques notes…";
        var ui = DispatcherQueue;
        string? id = Store.Settings.MicId;
        try
        {
            double peak = await Task.Run(() =>
            {
                using var mic = new Microphone(id);
                double max = 0;
                for (int i = 0; i < 80 && gen == generation; i++)
                {
                    double rms = NoteAnalyzer.Rms(NoteAnalyzer.HighPass(mic.Read(0.1), mic.SampleRate));
                    max = Math.Max(max, rms);
                    ui.TryEnqueue(() => { if (gen == generation) level.Value = Math.Min(1, rms * 8); });
                }
                return max;
            });
            if (gen != generation) return;
            status.Text = peak < 0.002 ? "Aucun son exploitable. Vérifiez le micro choisi et l’autorisation Windows."
                : peak < 0.01 ? "Son faible. Rapprochez le micro (30 à 50 cm) ou montez son volume dans Windows."
                : "Son bien reçu.";
        }
        catch (Exception e) { if (gen == generation) status.Text = Practice.Friendly(e); }
        if (gen == generation) { test.IsEnabled = true; level.Value = 0; }
    }
}
