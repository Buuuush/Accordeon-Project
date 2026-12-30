namespace Accordeon_Project.Core;

/// <summary>Disposition relevée sur la photo de l'instrument : tête en haut, grille à droite. Géométrie fournie par le profil de clavier.</summary>
public static class Layout
{
    static readonly KeyboardProfile Profile = KeyboardProfile.Current;

    public static double Width => Profile.Width;
    public static double Height => Profile.Height;
    public static double Diameter => Profile.Diameter;

    /// <summary>Centre du bouton. La vue joueur est le miroir gauche-droite de la vue de face.</summary>
    public static (double X, double Y) Center(Position p, bool playerView)
    {
        int row = Keyboard.RowOf(p);
        int index = int.Parse(p.Button.TrimEnd('\'')) - 1;
        double x = Profile.RowX[row];
        return (playerView ? Profile.Width - x : x, Profile.RowY[row][index]);
    }
}
