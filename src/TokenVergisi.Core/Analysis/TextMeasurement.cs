using TokenVergisi.Text;
using TokenVergisi.Tokenization;

namespace TokenVergisi.Analysis;

/// <summary>Token, character and word counts for one text under one tokenizer.</summary>
public sealed record TextMeasurement(string TokenizerId, int Tokens, int Characters, int Words, int Utf8Bytes)
{
    public double TokensPerWord => Words == 0 ? 0 : (double)Tokens / Words;
    public double CharactersPerToken => Tokens == 0 ? 0 : (double)Characters / Tokens;

    public static TextMeasurement Measure(ITokenCounter counter, string text) =>
        new(counter.Id, counter.CountTokens(text), TextStats.CountCharacters(text), TextStats.CountWords(text), TextStats.CountUtf8Bytes(text));
}

/// <summary>Turkish vs English measurement of the same content.</summary>
public sealed record ParallelComparison(TextMeasurement Turkish, TextMeasurement English)
{
    /// <summary>Turkish tokens divided by English tokens. 1.0 means no tax.</summary>
    public double Ratio => Ratios.Safe(Turkish.Tokens, English.Tokens);

    /// <summary>Extra tokens Turkish pays, as a percentage of the English count.</summary>
    public double TaxPercent => (Ratio - 1) * 100;

    public static ParallelComparison Compare(ITokenCounter counter, string turkish, string english) =>
        new(TextMeasurement.Measure(counter, turkish), TextMeasurement.Measure(counter, english));
}

public static class Ratios
{
    public static double Safe(double numerator, double denominator) => denominator == 0 ? 0 : numerator / denominator;

    public static double Median(IEnumerable<double> values)
    {
        var sorted = values.OrderBy(v => v).ToArray();
        if (sorted.Length == 0)
        {
            return 0;
        }

        var mid = sorted.Length / 2;
        return sorted.Length % 2 == 1 ? sorted[mid] : (sorted[mid - 1] + sorted[mid]) / 2;
    }

    /// <summary>Percentile with linear interpolation, p in [0, 100].</summary>
    public static double Percentile(IEnumerable<double> values, double p)
    {
        var sorted = values.OrderBy(v => v).ToArray();
        if (sorted.Length == 0)
        {
            return 0;
        }

        var rank = p / 100 * (sorted.Length - 1);
        var lo = (int)Math.Floor(rank);
        var hi = (int)Math.Ceiling(rank);
        return sorted[lo] + (sorted[hi] - sorted[lo]) * (rank - lo);
    }

    public static double SavingPercent(int before, int after) => before == 0 ? 0 : (before - after) * 100.0 / before;
}
