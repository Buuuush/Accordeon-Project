namespace Accordeon_Project.Core;

/// <summary>Reçoit le son par petits blocs et rend la première note stable jouée.</summary>
public sealed class AnswerListener(int sampleRate, double threshold, double a4 = 440)
{
    readonly List<float> buffer = [];
    int skipped, silent, repeats, lastMidi = -1;
    double previousLevel;

    /// <summary>Vrai dès qu'une attaque a été entendue.</summary>
    public bool Started { get; private set; }

    public Analysis? Push(float[] block)
    {
        double level = NoteAnalyzer.Rms(NoteAnalyzer.HighPass(block, sampleRate));
        bool loud = level >= threshold;
        // Chute brutale du niveau : la note précédente est finie, on repart de zéro.
        if (level < previousLevel * 0.25) { buffer.Clear(); lastMidi = -1; repeats = 0; }
        previousLevel = level;
        if (!Started)
        {
            if (!loud) return null;
            Started = true;
        }

        silent = loud ? 0 : silent + block.Length;
        if (silent > sampleRate / 4) { Reset(); return null; } // simple bruit bref

        if (skipped < sampleRate * 0.15) { skipped += block.Length; return null; }
        buffer.AddRange(block);
        int size = (int)(sampleRate * 0.3);
        if (buffer.Count < size) return null;
        buffer.RemoveRange(0, buffer.Count - size);

        var found = NoteAnalyzer.Analyze([.. buffer], sampleRate, threshold, a4);
        // Trois résultats identiques : une note effleurée avant la bonne n'est pas retenue.
        repeats = found is not null && found.Midi == lastMidi ? repeats + 1 : 0;
        bool stable = repeats >= 2;
        lastMidi = found?.Midi ?? -1;
        return stable ? found : null;
    }

    void Reset()
    {
        Started = false;
        skipped = silent = repeats = 0;
        lastMidi = -1;
        buffer.Clear();
    }
}
