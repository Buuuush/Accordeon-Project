namespace Accordeon_Project.Core;

/// <summary>Notes en notation scientifique : La4 = 440 Hz, Do4 = MIDI 60.</summary>
public static class Note
{
    static readonly string[] Names = ["Do", "Do#", "Ré", "Mib", "Mi", "Fa", "Fa#", "Sol", "Sol#", "La", "Sib", "Si"];

    public static int Parse(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            throw new FormatException("Note vide ou invalide.");
        int octave = text[^1] - '0';
        int pitchClass = Array.IndexOf(Names, text[..^1]);
        if (pitchClass < 0) throw new FormatException($"Note inconnue : {text}");
        return 12 * (octave + 1) + pitchClass;
    }

    public static string Name(int midi) => $"{Names[midi % 12]}{midi / 12 - 1}";

    public static double Frequency(int midi, double a4 = 440) => a4 * Math.Pow(2, (midi - 69) / 12.0);

    public static (int Midi, double Cents) Nearest(double hz, double a4 = 440)
    {
        double exact = 69 + 12 * Math.Log2(hz / a4);
        int midi = (int)Math.Round(exact);
        return (midi, (exact - midi) * 100);
    }
}
