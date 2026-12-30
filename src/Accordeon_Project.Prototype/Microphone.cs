using System.Collections.Concurrent;
using System.Runtime.InteropServices;
using NAudio.CoreAudioApi;
using NAudio.Wave;

/// <summary>Capture du micro par défaut, en mode brut si le matériel l'accepte.</summary>
sealed class Microphone : IDisposable
{
    static readonly Guid FloatSubFormat = new("00000003-0000-0010-8000-00aa00389b71");
    readonly ConcurrentQueue<float[]> queue = new();
    WasapiRecorder recorder = null!;

    public int SampleRate { get; private set; }
    public bool Raw { get; private set; }

    public Microphone()
    {
        try { Start(raw: true); }
        catch (Exception e)
        {
            Console.WriteLine($"Mode brut indisponible ({e.Message}). Capture normale.");
            recorder?.Dispose();
            Start(raw: false);
        }
    }

    void Start(bool raw)
    {
        var builder = new WasapiRecorderBuilder().WithBufferLength(30);
        if (raw) builder.WithRawMode();
        recorder = builder.Build();

        var format = recorder.WaveFormat;
        bool isFloat = format.BitsPerSample == 32 &&
            (format.Encoding == WaveFormatEncoding.IeeeFloat ||
             format is WaveFormatExtensible ext && ext.SubFormat == FloatSubFormat);
        bool isShort = format.BitsPerSample == 16;
        if (!isFloat && !isShort) throw new NotSupportedException($"Format du micro non géré : {format}");
        SampleRate = format.SampleRate;
        int channels = format.Channels;

        recorder.DataAvailable += (buffer, flags, _, _) =>
        {
            float[] all = isFloat
                ? MemoryMarshal.Cast<byte, float>(buffer).ToArray()
                : MemoryMarshal.Cast<byte, short>(buffer).ToArray().Select(s => s / 32768f).ToArray();
            var mono = new float[all.Length / channels];
            for (int i = 0; i < mono.Length; i++) mono[i] = all[i * channels];
            if (flags.HasFlag(AudioClientBufferFlags.Silent)) Array.Clear(mono);
            queue.Enqueue(mono);
        };
        recorder.StartRecording();
        Raw = raw;
    }

    public void Flush() => queue.Clear();

    public float[] Read(double seconds)
    {
        var result = new List<float>();
        int wanted = (int)(seconds * SampleRate);
        var limit = DateTime.UtcNow.AddSeconds(seconds + 3);
        while (result.Count < wanted)
        {
            if (queue.TryDequeue(out var block)) result.AddRange(block);
            else if (DateTime.UtcNow > limit) throw new IOException("Le micro n'envoie plus de son.");
            else Thread.Sleep(5);
        }
        return [.. result];
    }

    public void Dispose() => recorder.Dispose();
}
