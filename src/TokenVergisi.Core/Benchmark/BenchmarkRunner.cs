using TokenVergisi.Analysis;
using TokenVergisi.Corpus;
using TokenVergisi.Diet;
using TokenVergisi.Pricing;
using TokenVergisi.Text;
using TokenVergisi.Tokenization;

namespace TokenVergisi.Benchmark;

public sealed class BenchmarkOptions
{
    public PriceTable? Prices { get; init; }
    public DietSampleSet? DietSamples { get; init; }
    public TimeProvider Clock { get; init; } = TimeProvider.System;
}

public static class BenchmarkRunner
{
    public static string ToolVersion =>
        typeof(BenchmarkRunner).Assembly.GetName().Version?.ToString(3) ?? "0.0.0";

    public static BenchmarkReport Run(ParallelCorpus corpus, IReadOnlyList<ITokenCounter> counters, BenchmarkOptions? options = null)
    {
        options ??= new BenchmarkOptions();
        if (corpus.Pairs.Count == 0)
        {
            throw new ArgumentException("Corpus is empty.", nameof(corpus));
        }

        var summary = new CorpusSummary(
            corpus.Name,
            corpus.Pairs.Count,
            corpus.Pairs.Sum(p => TextStats.CountWords(p.Turkish)),
            corpus.Pairs.Sum(p => TextStats.CountWords(p.English)),
            corpus.Pairs.Sum(p => TextStats.CountCharacters(p.Turkish)),
            corpus.Pairs.Sum(p => TextStats.CountCharacters(p.English)));

        var perPair = corpus.Pairs.Select(p => new PairTokens(
            p.Id,
            p.Category,
            counters.ToDictionary(c => c.Id, c => c.CountTokens(p.Turkish)),
            counters.ToDictionary(c => c.Id, c => c.CountTokens(p.English)))).ToList();

        var results = new List<TokenizerResult>();
        foreach (var c in counters)
        {
            var tr = perPair.Sum(p => p.Turkish[c.Id]);
            var en = perPair.Sum(p => p.English[c.Id]);
            var pairRatios = perPair.Select(p => Ratios.Safe(p.Turkish[c.Id], p.English[c.Id])).ToList();
            var categories = perPair.GroupBy(p => p.Category)
                .Select(g => new CategoryRatio(g.Key, g.Sum(p => p.Turkish[c.Id]), g.Sum(p => p.English[c.Id])))
                .OrderBy(x => x.Category, StringComparer.Ordinal)
                .ToList();

            results.Add(new TokenizerResult(
                c.Id, c.DisplayName, c.Approximates, tr, en,
                Ratios.Median(pairRatios), Ratios.Percentile(pairRatios, 90),
                Ratios.Safe(tr, summary.TurkishWords), Ratios.Safe(en, summary.EnglishWords),
                Ratios.Safe(summary.TurkishCharacters, tr), Ratios.Safe(summary.EnglishCharacters, en),
                categories,
                TurkishBreakdown.Analyze(c, corpus.Pairs.Select(p => p.Turkish))));
        }

        var costs = new List<CostResult>();
        var skipped = new List<string>();
        foreach (var price in options.Prices?.Models ?? [])
        {
            var r = results.FirstOrDefault(x => x.Id.Equals(price.Tokenizer, StringComparison.OrdinalIgnoreCase));
            if (r is null)
            {
                skipped.Add($"{price.Model} (tokenizer '{price.Tokenizer}' not loaded)");
                continue;
            }

            var enCost = CostEstimator.InputCostPerMillionWords(r.EnglishTokensPerWord, price);
            costs.Add(new CostResult(
                price.Model, price.Tokenizer, price.InputPerMillion, price.LastChecked, price.Example,
                CostEstimator.InputCostPerMillionWords(r.TurkishTokensPerWord, price),
                enCost,
                r.Ratio,
                CostEstimator.TurkishSurcharge(enCost, r.Ratio)));
        }

        var diet = options.DietSamples is null ? [] : PromptDiet.MeasureSamples(options.DietSamples, counters);

        return new BenchmarkReport(options.Clock.GetUtcNow(), ToolVersion, summary, corpus.Validate(), results, costs, skipped, perPair, diet);
    }
}
