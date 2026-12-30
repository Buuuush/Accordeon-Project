namespace Accordeon_Project.Core;

/// <summary>
/// Clés de progression typées. <see cref="Value"/> et <see cref="ToString"/> produisent
/// exactement les chaînes historiquement écrites dans le JSON de <see cref="Progress"/>,
/// donc les fichiers de progression existants restent 100 % lisibles.
/// </summary>
public readonly record struct ProgressKey(string Value)
{
    /// <summary>Clé d'un accord d'un niveau : « Accord{level}|{name} ».</summary>
    public static ProgressKey Chord(int level, string name) => new($"Accord{level}|{name}");

    /// <summary>Préfixe des statistiques d'un niveau d'accord : « Accord{level}| ».</summary>
    public static ProgressKey ChordGroup(int level) => new($"Accord{level}|");

    /// <summary>Clé générale d'une note (catégorie « boutons » ou « sens ») : « General|{category}|{midi} ».</summary>
    public static ProgressKey General(string category, int midi) => new($"General|{category}|{midi}");

    /// <summary>Préfixe de toutes les statistiques générales : « General| ».</summary>
    public static ProgressKey GeneralGroup() => new("General|");

    public override string ToString() => Value;
}