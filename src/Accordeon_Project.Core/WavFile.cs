namespace Accordeon_Project.Core;

/// <summary>WAV mono 16 bits, format utilisé pour les enregistrements du prototype.</summary>
public static class WavFile
{
    public static void Write(string path, float[] samples, int sampleRate)
    {
        using var w = new BinaryWriter(File.Create(path));
        w.Write("RIFF"u8); w.Write(36 + samples.Length * 2); w.Write("WAVE"u8);
        w.Write("fmt "u8); w.Write(16); w.Write((short)1); w.Write((short)1);
        w.Write(sampleRate); w.Write(sampleRate * 2); w.Write((short)2); w.Write((short)16);
        w.Write("data"u8); w.Write(samples.Length * 2);
        foreach (float v in samples) w.Write((short)(Math.Clamp(v, -1f, 1f) * short.MaxValue));
    }

    public static (float[] Samples, int SampleRate) Read(string path)
    {
        using var r = new BinaryReader(File.OpenRead(path));
        r.ReadBytes(24);
        int rate = r.ReadInt32();
        r.ReadBytes(12);
        int bytes = r.ReadInt32();
        var samples = new float[bytes / 2];
        for (int i = 0; i < samples.Length; i++) samples[i] = r.ReadInt16() / (float)short.MaxValue;
        return (samples, rate);
    }
}
