using System.Text.Json;
using System.Text.Json.Serialization;

namespace TokenVergisi.Pricing;

/// <summary>One model's per-token list price. Prices change; always check <see cref="LastChecked"/>.</summary>
public sealed record ModelPrice
{
    public required string Model { get; init; }
    public required string Tokenizer { get; init; }
    /// <summary>USD per 1M input tokens.</summary>
    public required decimal InputPerMillion { get; init; }
    /// <summary>USD per 1M output tokens.</summary>
    public decimal OutputPerMillion { get; init; }
    public string? LastChecked { get; init; }
    public string? Source { get; init; }
    /// <summary>True when the value is an illustrative example that the user must verify.</summary>
    public bool Example { get; init; } = true;
}

public sealed record PriceTable
{
    public string Currency { get; init; } = "USD";
    public string? Note { get; init; }
    public IReadOnlyList<ModelPrice> Models { get; init; } = [];

    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    public static PriceTable Load(string path)
    {
        using var s = File.OpenRead(path);
        return Parse(s);
    }

    public static PriceTable Parse(Stream json)
    {
        var table = JsonSerializer.Deserialize<PriceTable>(json, Options) ?? throw new InvalidDataException("Empty price table.");
        foreach (var m in table.Models)
        {
            if (m.InputPerMillion < 0 || m.OutputPerMillion < 0)
            {
                throw new InvalidDataException($"Negative price for '{m.Model}'.");
            }
        }

        return table;
    }

    public string ToJson() => JsonSerializer.Serialize(this, Options);
}

/// <summary>Turns token counts into money.</summary>
public static class CostEstimator
{
    /// <summary>Cost in the table's currency for <paramref name="tokens"/> input tokens.</summary>
    public static decimal InputCost(long tokens, ModelPrice price) => tokens * price.InputPerMillion / 1_000_000m;

    /// <summary>Cost for <paramref name="tokens"/> output tokens.</summary>
    public static decimal OutputCost(long tokens, ModelPrice price) => tokens * price.OutputPerMillion / 1_000_000m;

    /// <summary>
    /// Input cost of one million words of text, given a measured tokens-per-word ratio.
    /// </summary>
    public static decimal InputCostPerMillionWords(double tokensPerWord, ModelPrice price) =>
        (decimal)tokensPerWord * price.InputPerMillion;

    /// <summary>
    /// Extra money spent on Turkish for the same content: what the English version would
    /// cost times (ratio - 1).
    /// </summary>
    public static decimal TurkishSurcharge(decimal englishCost, double turkishToEnglishRatio) =>
        englishCost * (decimal)(turkishToEnglishRatio - 1);
}
