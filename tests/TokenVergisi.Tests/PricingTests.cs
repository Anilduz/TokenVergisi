using System.Text;
using TokenVergisi.Pricing;
using TokenVergisi.Tokenization;

namespace TokenVergisi.Tests;

public class PricingTests
{
    private static readonly ModelPrice Price = new() { Model = "m", Tokenizer = "o200k_base", InputPerMillion = 2.50m, OutputPerMillion = 10m };

    [Fact]
    public void Input_and_output_cost_scale_per_million()
    {
        Assert.Equal(2.50m, CostEstimator.InputCost(1_000_000, Price));
        Assert.Equal(0.0025m, CostEstimator.InputCost(1_000, Price));
        Assert.Equal(5m, CostEstimator.OutputCost(500_000, Price));
    }

    [Fact]
    public void Cost_per_million_words_uses_tokens_per_word()
    {
        Assert.Equal(5.00m, CostEstimator.InputCostPerMillionWords(2.0, Price));
    }

    [Fact]
    public void Surcharge_is_english_cost_times_ratio_minus_one()
    {
        Assert.Equal(1.00m, CostEstimator.TurkishSurcharge(2.00m, 1.5));
        Assert.Equal(0m, CostEstimator.TurkishSurcharge(2.00m, 1.0));
    }

    [Fact]
    public void Shipped_price_table_is_marked_as_example_and_uses_known_tokenizers()
    {
        var table = PriceTable.Load(TestData.Path("prices.example.json"));
        Assert.NotEmpty(table.Models);
        var known = TokenizerCatalog.BuiltInIds.Concat(TokenizerCatalog.OptionalIds).ToHashSet();
        Assert.All(table.Models, m =>
        {
            Assert.True(m.Example, m.Model);
            Assert.Contains(m.Tokenizer, known);
            Assert.False(string.IsNullOrWhiteSpace(m.Source));
        });
        Assert.Contains("verify", table.Note, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Negative_prices_are_rejected()
    {
        var json = """{"models":[{"model":"x","tokenizer":"o200k_base","inputPerMillion":-1}]}""";
        Assert.Throws<InvalidDataException>(() => PriceTable.Parse(new MemoryStream(Encoding.UTF8.GetBytes(json))));
    }

    [Fact]
    public void Missing_example_flag_defaults_to_true()
    {
        var json = """{"models":[{"model":"x","tokenizer":"o200k_base","inputPerMillion":1}]}""";
        var t = PriceTable.Parse(new MemoryStream(Encoding.UTF8.GetBytes(json)));
        Assert.True(t.Models[0].Example);
        Assert.Null(t.Models[0].LastChecked);
    }
}
