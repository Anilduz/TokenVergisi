using TokenVergisi.Corpus;
using TokenVergisi.Providers;

namespace TokenVergisi.Tests;

public class ProviderTests
{
    [Fact]
    public async Task Provider_benchmark_removes_the_fixed_message_overhead()
    {
        var calls = new List<string>();
        // Pretend the provider adds 7 tokens of message framing and counts one token per character.
        var counter = new DelegateProviderTokenCounter("fake-api", (text, _) =>
        {
            calls.Add(text);
            return Task.FromResult(text.Length + 7);
        });
        var corpus = new ParallelCorpus("x", [new SentencePair("p1", "ev", "Çay", "Tea!"), new SentencePair("p2", "ev", "Süt", "Milk")]);

        var result = await ProviderBenchmark.RunAsync(counter, corpus);

        Assert.Equal(7, result.Overhead);
        Assert.Equal(6, result.TurkishTokens);
        Assert.Equal(8, result.EnglishTokens);
        Assert.Equal(0.75, result.Ratio);
        Assert.Equal(5, calls.Count);
    }

    [Fact]
    public async Task Provider_benchmark_honours_cancellation()
    {
        var counter = new DelegateProviderTokenCounter("x", (_, ct) =>
        {
            ct.ThrowIfCancellationRequested();
            return Task.FromResult(1);
        });
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();
        await Assert.ThrowsAsync<OperationCanceledException>(() =>
            ProviderBenchmark.RunAsync(counter, new ParallelCorpus("x", [new SentencePair("a", "b", "c", "d")]), cts.Token));
    }
}
