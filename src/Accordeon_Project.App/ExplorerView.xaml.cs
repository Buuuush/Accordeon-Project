using Accordeon_Project.Core;
using Microsoft.UI.Xaml.Controls;

namespace Accordeon_Project.App;

public sealed partial class ExplorerView : UserControl
{
    readonly SoundPlayer player = new();
    int? selected;

    public ExplorerView()
    {
        InitializeComponent();
        var page = (Grid)Content;
        Content = null;
        // 780 : sous le seuil, le menu latéral déplié ne rebascule plus la page en colonne.
        Content = Responsive.Wrap(page, 780);
        Responsive.Fit(LeftArea, 320);
        Responsive.Fit(RightArea, 550);
        BellowsChoice.SelectedIndex = 0;
        BellowsChoice.SelectionChanged += (_, _) => Draw();
        PlayerView.Toggled += (_, _) => Draw();
        Draw();
    }

    public void Release() => player.Dispose();

    void Draw()
    {
        string bellows = BellowsChoice.SelectedIndex == 1 ? "Tiré" : "Poussé";
        KeyboardView.Draw(Board, Keyboard.RightHand.Where(k => k.Bellows == bellows), PlayerView.IsOn,
            k => Note.Name(k.Midi), k => k.Midi == selected, Play);
        DrawLeft(bellows);
    }

    void DrawLeft(string bellows)
    {
        LeftBoard.Children.Clear();
        foreach (var key in LeftHand.All.Where(k => k.Position.Bellows == bellows))
        {
            var button = new Button
            {
                Content = key.Name, Width = 62, Height = 62, MinWidth = 0,
                Padding = new Microsoft.UI.Xaml.Thickness(0),
                CornerRadius = new Microsoft.UI.Xaml.CornerRadius(31),
            };
            button.Click += (_, _) =>
            {
                try { player.PlayLeft(key); Status.Text = $"{key.Kind} {key.Name} · {bellows}"; }
                catch (Exception e) { Status.Text = $"Lecture impossible : {e.Message}"; }
            };
            Canvas.SetLeft(button, (PlayerView.IsOn ? 155 - key.X : key.X) - 31);
            Canvas.SetTop(button, key.Y - 31);
            LeftBoard.Children.Add(button);
        }
    }

    void Play(Position key)
    {
        selected = key.Midi;
        Draw();
        var others = Keyboard.RightHand.Where(k => k.Midi == key.Midi && k != key)
            .Select(k => $"{k.Button} {k.Bellows.ToLower()}").ToList();
        string text = $"{Note.Name(key.Midi)} : bouton {key.Button}, en {key.Bellows.ToLower()}";
        if (others.Count > 0) text += $"\nAussi disponible : {string.Join(", ", others)}. Changez de soufflet pour voir ces boutons en couleur.";
        try
        {
            player.Play(key);
            Status.Text = text;
        }
        catch (Exception e)
        {
            Status.Text = $"{text}\n\nLecture impossible : {e.Message}";
        }
    }
}
