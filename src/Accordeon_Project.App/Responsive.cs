using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Accordeon_Project.App;

/// <summary>Empile les colonnes d'une page quand la fenêtre est étroite.</summary>
static class Responsive
{
    public static ScrollViewer Wrap(Grid grid, double breakpoint)
    {
        var host = new ScrollViewer { Content = grid };
        var widths = grid.ColumnDefinitions.Select(c => c.Width).ToArray();
        var places = grid.Children.OfType<FrameworkElement>()
            .Select(e => (Element: e, Column: Grid.GetColumn(e))).ToArray();
        var boards = Viewboxes(grid).Select(v => (Box: v, v.MaxHeight)).ToArray();
        bool? wasNarrow = null;

        host.SizeChanged += (sender, size) =>
        {
            bool narrow = size.NewSize.Width < breakpoint;
            // En large, la page remplit la fenêtre ; en étroit, elle défile.
            grid.Height = narrow ? double.NaN : Math.Max(size.NewSize.Height, 360);
            if (narrow == wasNarrow) return;
            wasNarrow = narrow;

            grid.ColumnDefinitions.Clear();
            grid.RowDefinitions.Clear();
            grid.RowSpacing = 16;
            if (narrow)
            {
                grid.ColumnDefinitions.Add(new ColumnDefinition());
                foreach (var _ in widths) grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            }
            else
                foreach (var width in widths) grid.ColumnDefinitions.Add(new ColumnDefinition { Width = width });

            foreach (var (element, column) in places)
            {
                Grid.SetColumn(element, narrow ? 0 : column);
                Grid.SetRow(element, narrow ? column : 0);
            }
            foreach (var (box, height) in boards) box.MaxHeight = narrow ? Math.Min(height, 640) : height;
        };
        return host;
    }

    /// <summary>Le clavier suit la hauteur disponible, sans descendre sous une taille lisible :
    /// au-delà, il défile. La taille maximale est le MaxHeight du Viewbox.</summary>
    public static void Fit(ScrollViewer area, double minHeight)
    {
        var box = (Viewbox)area.Content;
        area.SizeChanged += (_, size) => box.Height = Math.Max(size.NewSize.Height, minHeight);
    }

    static IEnumerable<Viewbox> Viewboxes(Grid grid) => grid.Children.SelectMany(child => child switch
    {
        Viewbox box => new[] { box },
        ScrollViewer { Content: Viewbox box } => new[] { box },
        Grid inner => Viewboxes(inner),
        _ => Enumerable.Empty<Viewbox>(),
    });
}
