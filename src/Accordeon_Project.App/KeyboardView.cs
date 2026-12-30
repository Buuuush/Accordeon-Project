using Layout = Accordeon_Project.Core.Layout;
using Accordeon_Project.Core;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace Accordeon_Project.App;

static class KeyboardView
{
    /// <summary>Dessine les boutons d'un sens du soufflet sur le Canvas.</summary>
    public static void Draw(Canvas board, IEnumerable<Position> keys, bool playerView,
        Func<Position, string> label, Func<Position, bool> highlight, Action<Position> click)
    {
        board.Width = Layout.Width;
        board.Height = Layout.Height;
        board.Children.Clear();
        foreach (var key in keys)
        {
            var content = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };
            string main = label(key);
            if (main.Length > 0)
                content.Children.Add(new TextBlock { Text = main, FontSize = 16, TextAlignment = TextAlignment.Center });
            content.Children.Add(new TextBlock { Text = key.Button, FontSize = 11, TextAlignment = TextAlignment.Center });

            var button = new Button
            {
                Content = content,
                Width = Layout.Diameter,
                Height = Layout.Diameter,
                MinWidth = 0,
                Padding = new Thickness(0),
                CornerRadius = new CornerRadius(Layout.Diameter / 2),
            };
            // Lecteurs d'écran : la note n'est dite que si elle est affichée.
            Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(button,
                $"Bouton {key.Button}, {key.Bellows.ToLower()} {main}{(highlight(key) ? ", sélectionné" : "")}");
            if (highlight(key)) Paint(button, key.Bellows);
            if (key.Button == "7") // repère à picots sur l'instrument
            {
                button.BorderThickness = new Thickness(3);
                button.BorderBrush = (Brush)Application.Current.Resources["TextFillColorPrimaryBrush"];
            }
            button.Click += (_, _) => click(key);

            var (x, y) = Layout.Center(key, playerView);
            Canvas.SetLeft(button, x - Layout.Diameter / 2);
            Canvas.SetTop(button, y - Layout.Diameter / 2);
            board.Children.Add(button);
        }
    }

    public static void Paint(Button button, string bellows)
    {
        // Bleu : poussé. Rouge : tiré. La couleur reste la même au survol.
        var fill = new SolidColorBrush(bellows == "Tiré"
            ? Windows.UI.Color.FromArgb(255, 196, 43, 28)
            : Windows.UI.Color.FromArgb(255, 0, 95, 184));
        var white = new SolidColorBrush(Microsoft.UI.Colors.White);
        foreach (var state in new[] { "", "PointerOver", "Pressed" })
        {
            button.Resources["ButtonBackground" + state] = fill;
            button.Resources["ButtonForeground" + state] = white;
        }
        button.Background = fill;
        button.Foreground = white;
    }
}
