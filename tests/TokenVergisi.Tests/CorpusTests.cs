using System.Text.RegularExpressions;
using TokenVergisi.Corpus;
using TokenVergisi.Text;

namespace TokenVergisi.Tests;

public class CorpusTests
{
    private static readonly ParallelCorpus Shipped = ParallelCorpus.Load(TestData.Path("corpus", "tr-en.tsv"));

    [Fact]
    public void Shipped_corpus_has_100_valid_pairs()
    {
        Assert.Equal(100, Shipped.Pairs.Count);
        Assert.Empty(Shipped.Validate());
    }

    [Fact]
    public void Shipped_corpus_ids_match_their_category()
    {
        var prefix = new Dictionary<string, string> { ["software"] = "sw-", ["ai"] = "ai-", ["everyday"] = "ev-" };
        Assert.Equal(prefix.Keys.Order(), Shipped.Categories.Order());
        Assert.All(Shipped.Pairs, p => Assert.StartsWith(prefix[p.Category], p.Id));
    }

    [Fact]
    public void Shipped_corpus_contains_no_contact_data()
    {
        var email = new Regex(@"\S+@\S+\.\S+");
        var phone = new Regex(@"\+?\d[\d\s-]{8,}\d");
        var url = new Regex(@"https?://|www\.");
        Assert.All(Shipped.Pairs, p =>
        {
            foreach (var side in new[] { p.Turkish, p.English })
            {
                Assert.DoesNotMatch(email, side);
                Assert.DoesNotMatch(phone, side);
                Assert.DoesNotMatch(url, side);
            }
        });
    }

    [Fact]
    public void Turkish_side_is_actually_turkish()
    {
        var withTurkishLetters = Shipped.Pairs.Count(p => TurkishText.ContainsSpecialLetter(p.Turkish));
        Assert.True(withTurkishLetters >= 95, $"{withTurkishLetters}");
        Assert.All(Shipped.Pairs, p => Assert.False(TurkishText.ContainsSpecialLetter(p.English), p.Id));
    }

    [Fact]
    public void Parse_rejects_wrong_column_count()
    {
        var ex = Assert.Throws<FormatException>(() => ParallelCorpus.Parse("x", new StringReader("id\tcategory\ttr\ten\na\tb\tc\n")));
        Assert.Contains("Line 2", ex.Message);
    }

    [Fact]
    public void Parse_skips_header_comments_and_blank_lines()
    {
        var c = ParallelCorpus.Parse("x", new StringReader("id\tcategory\ttr\ten\n# comment\n\nx1\tev\tMerhaba dünya\tHello world\n"));
        Assert.Single(c.Pairs);
        Assert.Equal("Hello world", c.Pairs[0].English);
    }

    [Fact]
    public void Validate_finds_duplicates_and_misalignment()
    {
        var c = new ParallelCorpus("x",
        [
            new SentencePair("a", "ev", "Bugün hava çok güzel.", "The weather is very nice today."),
            new SentencePair("a", "ev", "Bugün hava çok güzel.", "Hi."),
            new SentencePair("b", "", "Aynı", "Aynı"),
        ]);
        var issues = c.Validate();
        Assert.Contains(issues, i => i.Contains("Duplicate id"));
        Assert.Contains(issues, i => i.Contains("Duplicate Turkish"));
        Assert.Contains(issues, i => i.Contains("misalignment"));
        Assert.Contains(issues, i => i.Contains("identical"));
        Assert.Contains(issues, i => i.Contains("missing category"));
    }
}
