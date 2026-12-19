using TokenVergisi.Analysis;
using TokenVergisi.Diet;

namespace TokenVergisi.Benchmark;

public sealed record CorpusSummary(string Name, int Pairs, int TurkishWords, int EnglishWords, int TurkishCharacters, int EnglishCharacters);

public sealed record CategoryRatio(string Category, int TurkishTokens, int EnglishTokens)
{
    public double Ratio => Ratios.Safe(TurkishTokens, EnglishTokens);
}

public sealed record TokenizerResult(
    string Id,
    string DisplayName,
    string Approximates,
    int TurkishTokens,
    int EnglishTokens,
    double MedianPairRatio,
    double P90PairRatio,
    double TurkishTokensPerWord,
    double EnglishTokensPerWord,
    double TurkishCharactersPerToken,
    double EnglishCharactersPerToken,
    IReadOnlyList<CategoryRatio> Categories,
    TurkishBreakdownResult Breakdown)
{
    /// <summary>Corpus-level Turkish/English token ratio (sum of tokens, not mean of ratios).</summary>
    public double Ratio => Ratios.Safe(TurkishTokens, EnglishTokens);
    public double TaxPercent => (Ratio - 1) * 100;
}

public sealed record CostResult(
    string Model,
    string Tokenizer,
    decimal InputPerMillion,
    string? LastChecked,
    bool Example,
    decimal TurkishCostPerMillionWords,
    decimal EnglishCostPerMillionWords,
    double SameContentRatio,
    decimal SurchargePerMillionEnglishWordsOfContent);

public sealed record PairTokens(string Id, string Category, IReadOnlyDictionary<string, int> Turkish, IReadOnlyDictionary<string, int> English);

public sealed record DietSummary(string Technique, string TokenizerId, int Samples, int Before, int After)
{
    public double SavingPercent => Ratios.SavingPercent(Before, After);
}

public sealed record BenchmarkReport(
    DateTimeOffset GeneratedAt,
    string ToolVersion,
    CorpusSummary Corpus,
    IReadOnlyList<string> CorpusIssues,
    IReadOnlyList<TokenizerResult> Tokenizers,
    IReadOnlyList<CostResult> Costs,
    IReadOnlyList<string> SkippedPriceRows,
    IReadOnlyList<PairTokens> Pairs,
    IReadOnlyList<DietMeasurement> Diet)
{
    public IReadOnlyList<DietSummary> DietSummaries() => Diet
        .GroupBy(d => (d.Technique, d.TokenizerId))
        .Select(g => new DietSummary(g.Key.Technique, g.Key.TokenizerId, g.Count(), g.Sum(x => x.Before), g.Sum(x => x.After)))
        .OrderBy(s => s.TokenizerId, StringComparer.Ordinal).ThenByDescending(s => s.SavingPercent)
        .ToList();

    /// <summary>
    /// Paired comparison of two techniques on the samples that have both, per tokenizer.
    /// Returns (tokenizer, samples, tokens with <paramref name="a"/>, tokens with <paramref name="b"/>).
    /// </summary>
    public IReadOnlyList<(string Tokenizer, int Samples, int A, int B)> CompareDietTechniques(string a, string b) => Diet
        .GroupBy(d => d.TokenizerId)
        .Select(g =>
        {
            var both = g.GroupBy(d => d.SampleId)
                .Select(s => (A: s.FirstOrDefault(x => x.Technique == a), B: s.FirstOrDefault(x => x.Technique == b)))
                .Where(x => x.A is not null && x.B is not null)
                .ToList();
            return (g.Key, both.Count, both.Sum(x => x.A!.After), both.Sum(x => x.B!.After));
        })
        .Where(x => x.Item2 > 0)
        .ToList();
}
