namespace Accordeon_Project.Core;

/// <summary>
/// Exercice enchaîné : l'utilisateur joue une suite ordonnée de notes.
/// Suit l'index courant, les erreurs par étape, et la complétion globale.
/// </summary>
public sealed class SequenceExercise
{
    /// <summary>La séquence attendue, dans l'ordre de jeu.</summary>
    public IReadOnlyList<Position> Sequence { get; }

    /// <summary>Index de la note actuellement attendue (0-based).</summary>
    public int CurrentIndex { get; private set; }

    /// <summary>La note attendue à l'étape courante, ou null si terminé.</summary>
    public Position? Current => CurrentIndex < Sequence.Count ? Sequence[CurrentIndex] : null;

    /// <summary>Nombre d'erreurs commises sur l'étape courante (réinitialisé à chaque étape validée).</summary>
    public int CurrentStepErrors { get; private set; }

    /// <summary>Total d'erreurs sur toute la séquence.</summary>
    public int TotalErrors { get; private set; }

    /// <summary>Nombre d'étapes validées avec succès.</summary>
    public int CompletedSteps { get; private set; }

    /// <summary>L'exercice est-il terminé (toutes les notes jouées) ?</summary>
    public bool IsCompleted => CurrentIndex >= Sequence.Count;

    /// <summary>Progression 0.0 → 1.0 pour affichage UI.</summary>
    public double Progress => Sequence.Count == 0 ? 1.0 : (double)CompletedSteps / Sequence.Count;

    public SequenceExercise(IEnumerable<Position> sequence)
    {
        Sequence = sequence.ToList().AsReadOnly();
        if (Sequence.Count == 0)
            throw new ArgumentException("La séquence doit contenir au moins une note.", nameof(sequence));
        CurrentIndex = 0;
        CurrentStepErrors = 0;
        TotalErrors = 0;
        CompletedSteps = 0;
    }

    /// <summary>
    /// Soumet la note jouée. Retourne true si correcte.
    /// Si correct : avance à l'étape suivante.
    /// Si incorrecte : incrémente les compteurs d'erreur, reste sur la même étape.
    /// </summary>
    /// <param name="playedMidi">Hauteur MIDI détectée.</param>
    /// <param name="playedBellows">
    /// Sens du soufflet joué (« Poussé » ou « Tiré »). Optionnel : lorsque le soufflet
    /// est inconnu (détection micro seule, qui ne peut pas mesurer le sens du souffle),
    /// passer null — la validation se limite alors au MIDI, comportement historique.
    /// </param>
    public bool Submit(int playedMidi, string? playedBellows = null)
    {
        if (IsCompleted) return false;
        bool midiOk = playedMidi == Current!.Midi;
        bool bellowsOk = playedBellows is null || playedBellows == Current.Bellows;
        if (midiOk && bellowsOk)
        {
            CompletedSteps++;
            CurrentIndex++;
            CurrentStepErrors = 0;
            return true;
        }
        else
        {
            CurrentStepErrors++;
            TotalErrors++;
            return false;
        }
    }

    /// <summary>Réinitialise l'exercice au début.</summary>
    public void Reset()
    {
        CurrentIndex = 0;
        CurrentStepErrors = 0;
        TotalErrors = 0;
        CompletedSteps = 0;
    }

    /// <summary>Résumé textuel pour affichage (ex: "3/5 étapes, 2 erreurs").</summary>
    public string Summary() =>
        IsCompleted
            ? $"Séquence terminée : {CompletedSteps}/{Sequence.Count} étapes, {TotalErrors} erreur(s)."
            : $"Étape {CurrentIndex + 1}/{Sequence.Count}, {CurrentStepErrors} erreur(s) sur cette étape.";
}