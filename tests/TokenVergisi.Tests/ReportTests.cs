using System.Xml.Linq;
using Microsoft.Extensions.Time.Testing;
using TokenVergisi.Benchmark;
using TokenVergisi.Corpus;
using TokenVergisi.Diet;
using TokenVergisi.Pricing;
using TokenVergisi.Reports;
using TokenVergisi.Tokenization;

namespace TokenVergisi.Tests;

public class ReportTests
{
    private static readonly ParallelCorpus Small = new("small",
    [
        new SentencePair("a1", "ai", "Model çıktıyı JSON olarak döndürüyor.", "The model returns the output as JSON."),
        new SentencePair("e1", "everyday", "Çay demlenirken masayı hazırla.", "Set the table while the tea brews."),
    ]);

    private static BenchmarkReport Run()
    {
        var prices = new PriceTable
        {
            Models =
            [
                new ModelPrice { Model = "fake-model", Tokenizer = "fake", InputPerMillion = 1m, LastChecked = "2026-12-01" },
                new ModelPrice { Model = "missing", Tokenizer = "mistral_tekken_v3", InputPerMillion = 1m },
            ],
        };
        var diet = new DietSampleSet(null, [new DietSample("s", "t", "Lütfen kısa yaz.", [new DietVariant("concise-tr", "Kısa yaz.")])]);
        var clock = new FakeTimeProvider(new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.Zero));
        return BenchmarkRunner.Run(Small, [new FakeCounter(), TokenizerCatalog.CreateBuiltIn("o200k_base")],
            new BenchmarkOptions { Prices = prices, DietSamples = diet, Clock = clock });
    }

    [Fact]
    public void Benchmark_aggregates_tokens_ratios_and_costs()
    {
        var r = Run();
        var fake = r.Tokenizers.Single(t => t.Id == "fake");
        var counter = new FakeCounter();
        var tr = Small.Pairs.Sum(p => counter.CountTokens(p.Turkish));
        Assert.Equal(tr, fake.TurkishTokens);
        Assert.Equal(14, fake.EnglishTokens); // 7 + 7 English words, no Turkish letters
        Assert.True(tr > 14);
        Assert.Equal(tr / 14.0, fake.Ratio, 6);
        Assert.Equal(2, fake.Categories.Count);
        Assert.Equal(new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.Zero), r.GeneratedAt);

        var cost = Assert.Single(r.Costs);
        Assert.Equal("fake-model", cost.Model);
        Assert.Equal((decimal)fake.TurkishTokensPerWord, cost.TurkishCostPerMillionWords);
        Assert.Contains(r.SkippedPriceRows, s => s.StartsWith("missing"));
        Assert.Equal(2, r.Pairs.Count);
        Assert.Equal(4, r.Diet.Count); // 2 tokenizers × (1 variant + auto-filler)
    }

    [Fact]
    public void Empty_corpus_is_rejected()
    {
        Assert.Throws<ArgumentException>(() => BenchmarkRunner.Run(new ParallelCorpus("e", []), [new FakeCounter()]));
    }

    [Fact]
    public void Markdown_report_contains_every_section()
    {
        var md = MarkdownReport.Write(Run());
        Assert.Contains("## Token tax per tokenizer", md);
        Assert.Contains("| `o200k_base` |", md);
        Assert.Contains("## Turkish-specific breakdown", md);
        Assert.Contains("EXAMPLE prices", md);
        Assert.Contains("fake-model *(example)*", md);
        Assert.Contains("## Prompt diet", md);
        Assert.Contains("Skipped price rows: missing", md);
    }

    [Fact]
    public void Csv_has_one_row_per_pair_and_tokenizer()
    {
        var lines = CsvReport.Write(Run()).TrimEnd('\n').Split('\n');
        Assert.Equal("pair_id,category,tokenizer,tr_tokens,en_tokens,ratio", lines[0]);
        Assert.Equal(1 + 2 * 2, lines.Length);
        Assert.Equal("\"a,b\"", CsvReport.Escape("a,b"));
        Assert.Equal("\"say \"\"hi\"\"\"", CsvReport.Escape("say \"hi\""));
    }

    [Fact]
    public void Json_report_round_trips()
    {
        var r = Run();
        var back = JsonReport.Read(JsonReport.Write(r))!;
        Assert.Equal(r.Tokenizers.Select(t => t.TurkishTokens), back.Tokenizers.Select(t => t.TurkishTokens));
        Assert.Equal(r.Pairs[0].Turkish["o200k_base"], back.Pairs[0].Turkish["o200k_base"]);
        Assert.Equal(r.Costs[0].SurchargePerMillionEnglishWordsOfContent, back.Costs[0].SurchargePerMillionEnglishWordsOfContent);
        Assert.Contains("\"o200k_base\"", JsonReport.Write(r));
    }

    [Fact]
    public void Svg_chart_is_valid_xml_with_one_bar_per_tokenizer()
    {
        var svg = XDocument.Parse(SvgChart.Write(Run()));
        XNamespace ns = "http://www.w3.org/2000/svg";
        Assert.Equal(ns + "svg", svg.Root!.Name);
        Assert.Equal(2, svg.Descendants(ns + "rect").Count(e => (string?)e.Attribute("fill") == "#c8102e"));
        Assert.Contains("o200k_base", svg.Root.Value);
    }

    [Fact]
    public void Shipped_corpus_shows_a_turkish_token_tax_on_every_built_in()
    {
        var corpus = ParallelCorpus.Load(TestData.Path("corpus", "tr-en.tsv"));
        var r = BenchmarkRunner.Run(corpus, TokenizerCatalog.BuiltInIds.Select(TokenizerCatalog.CreateBuiltIn).ToList());
        Assert.All(r.Tokenizers, t => Assert.True(t.Ratio > 1.2, $"{t.Id}: {t.Ratio}"));
        var o200k = r.Tokenizers.Single(t => t.Id == "o200k_base");
        Assert.True(r.Tokenizers.All(t => t.Ratio >= o200k.Ratio), "o200k_base should have the lowest tax of the built-ins");
    }
}
