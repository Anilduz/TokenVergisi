using TokenVergisi.Analysis;

namespace TokenVergisi.Tests;

public class AnalysisTests
{
    [Fact]
    public void Parallel_comparison_computes_ratio_and_tax()
    {
        // fake: tr = 3 words + 3 special letters = 6, en = 3 words
        var cmp = ParallelComparison.Compare(new FakeCounter(), "Şu çay sıcak", "This tea hot");
        Assert.Equal(6, cmp.Turkish.Tokens);
        Assert.Equal(3, cmp.English.Tokens);
        Assert.Equal(2.0, cmp.Ratio);
        Assert.Equal(100.0, cmp.TaxPercent);
        Assert.Equal(2.0, cmp.Turkish.TokensPerWord);
    }

    [Theory]
    [InlineData(new double[] { 3, 1, 2 }, 2)]
    [InlineData(new double[] { 4, 1, 2, 3 }, 2.5)]
    [InlineData(new double[] { }, 0)]
    public void Median_handles_odd_even_and_empty(double[] values, double expected)
    {
        Assert.Equal(expected, Ratios.Median(values));
    }

    [Fact]
    public void Percentile_interpolates()
    {
        double[] v = [1, 2, 3, 4, 5];
        Assert.Equal(1, Ratios.Percentile(v, 0));
        Assert.Equal(5, Ratios.Percentile(v, 100));
        Assert.Equal(4.6, Ratios.Percentile(v, 90), 6);
    }

    [Fact]
    public void Division_by_zero_is_safe()
    {
        Assert.Equal(0, Ratios.Safe(5, 0));
        Assert.Equal(0, Ratios.SavingPercent(0, 0));
        Assert.Equal(25, Ratios.SavingPercent(100, 75));
        Assert.Equal(-50, Ratios.SavingPercent(100, 150));
    }

    [Fact]
    public void Turkish_breakdown_attributes_tokens_to_letters()
    {
        var result = TurkishBreakdown.Analyze(new FakeCounter(), ["Çay sıcak", "Kod derlendi"]);
        Assert.Equal(4 + 2, result.OriginalTokens);
        Assert.Equal(4, result.FoldedTokens);
        Assert.Equal(2, result.WordsWithSpecialLetters);
        Assert.Equal(2, result.WordsWithoutSpecialLetters);
        Assert.Equal(2.0, result.TokensPerWordWithSpecialLetters);
        Assert.Equal(1.0, result.TokensPerWordWithoutSpecialLetters);
        var dotless = result.Letters.Single(l => l.Letter == 'ı');
        Assert.Equal(1, dotless.Words);
        Assert.Equal(1.0, dotless.ExtraTokensPerWord);
        Assert.True(result.FoldSavingPercent > 30);
    }

    [Fact]
    public void Suffix_ladder_reports_tokens_per_step()
    {
        var o200k = Tokenization.TokenizerCatalog.CreateBuiltIn("o200k_base");
        var ladder = new SuffixLadder("house", ["ev", "evler", "evlerimiz", "evlerimizden"]);
        var r = TurkishBreakdown.Analyze(o200k, ["ev"], [ladder]).Ladders.Single();
        Assert.Equal(4, r.Steps.Count);
        Assert.True(r.Steps[^1].Tokens > r.Steps[0].Tokens);
        Assert.Equal((r.Steps[^1].Tokens - r.Steps[0].Tokens) / 3.0, r.TokensPerStep);
        Assert.Equal(" evlerimizden", string.Concat(r.Steps[^1].Pieces));
    }
}
