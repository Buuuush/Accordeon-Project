namespace Accordeon_Project.Tests;

public class WavFileTests : IDisposable
{
    private readonly string _path = Path.Combine(Path.GetTempPath(), $"accordeon_wav_{Guid.NewGuid():N}.wav");

    public void Dispose()
    {
        if (File.Exists(_path)) File.Delete(_path);
    }

    [Fact]
    public void WritePuisRead_RestaurerEchantillonsEtTaux()
    {
        const int rate = 44100;
        var original = new float[rate]; // 1 seconde
        for (int i = 0; i < original.Length; i++)
            original[i] = (float)Math.Sin(2 * Math.PI * 440 * i / rate) * 0.5f;

        WavFile.Write(_path, original, rate);
        var (samples, sampleRate) = WavFile.Read(_path);

        Assert.Equal(rate, sampleRate);
        Assert.Equal(original.Length, samples.Length);
        // Quantification 16 bits : tolérance d'un demi-Lsb.
        for (int i = 0; i < original.Length; i++)
            Assert.InRange(samples[i], original[i] - 1f / 32768, original[i] + 1f / 32768);
    }

    [Fact]
    public void Write_EcraseEnDehorsDeLintervalle()
    {
        var samples = new float[] { 2.5f, -3f, 0.5f };
        WavFile.Write(_path, samples, 48000);
        var (read, rate) = WavFile.Read(_path);

        Assert.Equal(48000, rate);
        Assert.Equal(3, read.Length);
        Assert.Equal(1f, read[0], 3);   // écrêtée à +1
        Assert.Equal(-1f, read[1], 3);  // écrêtée à -1
        Assert.Equal(0.5f, read[2], 3);
    }

    [Fact]
    public void Read_FichierAbsentLeveException() =>
        Assert.ThrowsAny<Exception>(() => WavFile.Read(_path));
}