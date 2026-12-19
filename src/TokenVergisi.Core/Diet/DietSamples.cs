using System.Text.Json;

namespace TokenVergisi.Diet;

public sealed record DietVariant(string Technique, string Text);

public sealed record DietSample(string Id, string Title, string Before, IReadOnlyList<DietVariant> Variants);

public sealed record DietSampleSet(string? Note, IReadOnlyList<DietSample> Samples)
{
    private static readonly JsonSerializerOptions Options = new() { PropertyNameCaseInsensitive = true };

    public static DietSampleSet Load(string path)
    {
        using var s = File.OpenRead(path);
        return JsonSerializer.Deserialize<DietSampleSet>(s, Options) ?? throw new InvalidDataException("Empty diet sample file.");
    }
}

/// <summary>Before/after token counts for one sample variant under one tokenizer.</summary>
public sealed record DietMeasurement(string SampleId, string Technique, string TokenizerId, int Before, int After)
{
    public double SavingPercent => Analysis.Ratios.SavingPercent(Before, After);
}
