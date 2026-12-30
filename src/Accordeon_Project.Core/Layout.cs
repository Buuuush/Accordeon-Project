namespace Accordeon_Project.Core;

/// <summary>Disposition relevée sur la photo de l'instrument : tête en haut, grille à droite.</summary>
public static class Layout
{
    public const double Width = 300, Height = 845, Diameter = 68;

    static readonly double[][] Y =
    [
        [40, 115, 193, 265, 340, 419, 490, 568, 647, 726, 803],
        [65, 141, 220, 295, 372, 450, 527, 608, 688, 772],
        [95, 177, 255, 332, 412, 491, 570, 652, 734],
    ];
    static readonly double[] X = [78, 150, 222];

    /// <summary>Centre du bouton. La vue joueur est le miroir gauche-droite de la vue de face.</summary>
    public static (double X, double Y) Center(Position p, bool playerView)
    {
        int row = Keyboard.RowOf(p);
        int index = int.Parse(p.Button.TrimEnd('\'')) - 1;
        double x = X[row];
        return (playerView ? Width - x : x, Y[row][index]);
    }
}
