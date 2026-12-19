namespace TokenVergisi.Providers;

/// <summary>
/// Counts tokens by asking a provider's API. Use this for models whose tokenizer is not
/// public (Claude, Gemini). Counts may include a small fixed overhead for the message
/// wrapper; <see cref="ProviderBenchmark"/> subtracts the count of an empty-ish baseline.
/// </summary>
public interface IProviderTokenCounter
{
    string Id { get; }
    Task<int> CountTokensAsync(string text, CancellationToken cancellationToken = default);
}

/// <summary>Adapter that wraps any delegate, e.g. a call through the provider's official SDK.</summary>
public sealed class DelegateProviderTokenCounter(string id, Func<string, CancellationToken, Task<int>> count) : IProviderTokenCounter
{
    public string Id { get; } = id;

    public Task<int> CountTokensAsync(string text, CancellationToken cancellationToken = default) => count(text, cancellationToken);
}

public sealed record ProviderPairResult(string PairId, int Turkish, int English);

public sealed record ProviderBenchmarkResult(string ProviderId, int Overhead, IReadOnlyList<ProviderPairResult> Pairs)
{
    public int TurkishTokens => Pairs.Sum(p => p.Turkish);
    public int EnglishTokens => Pairs.Sum(p => p.English);
    public double Ratio => Analysis.Ratios.Safe(TurkishTokens, EnglishTokens);
}

/// <summary>Runs a parallel corpus through a provider counter, sequentially, with overhead removed.</summary>
public static class ProviderBenchmark
{
    public static async Task<ProviderBenchmarkResult> RunAsync(IProviderTokenCounter counter, Corpus.ParallelCorpus corpus, CancellationToken ct = default)
    {
        // A one-character message measures the fixed wrapper cost (role markers etc.).
        var overhead = Math.Max(0, await counter.CountTokensAsync(".", ct).ConfigureAwait(false) - 1);
        var pairs = new List<ProviderPairResult>();
        foreach (var p in corpus.Pairs)
        {
            var tr = await counter.CountTokensAsync(p.Turkish, ct).ConfigureAwait(false) - overhead;
            var en = await counter.CountTokensAsync(p.English, ct).ConfigureAwait(false) - overhead;
            pairs.Add(new ProviderPairResult(p.Id, Math.Max(0, tr), Math.Max(0, en)));
        }

        return new ProviderBenchmarkResult(counter.Id, overhead, pairs);
    }
}
