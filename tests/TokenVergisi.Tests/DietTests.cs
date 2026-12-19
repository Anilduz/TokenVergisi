using TokenVergisi.Diet;
using TokenVergisi.Tokenization;

namespace TokenVergisi.Tests;

public class DietTests
{
    private static readonly ITokenCounter O200k = TokenizerCatalog.CreateBuiltIn("o200k_base");

    [Fact]
    public void Filler_is_removed_and_sentence_start_is_capitalized()
    {
        var result = PromptDiet.RemoveFiller("Lütfen bu metni özetle. Şimdiden teşekkürler.", out var found);
        Assert.Equal("Bu metni özetle.", result);
        Assert.Contains("lütfen", found);
        Assert.Contains("şimdiden teşekkürler", found);
    }

    [Fact]
    public void Filler_inside_a_longer_word_is_kept()
    {
        var result = PromptDiet.RemoveFiller("Gerçekteki durum farklı.", out var found);
        Assert.Equal("Gerçekteki durum farklı.", result);
        Assert.Empty(found);
    }

    [Fact]
    public void Repeated_sentences_are_removed_once()
    {
        var result = PromptDiet.RemoveRepeatedSentences("Yanıtı JSON olarak ver. Kısa yaz. Yanıtı JSON olarak ver.", out var removed);
        Assert.Equal(1, removed);
        Assert.Equal("Yanıtı JSON olarak ver. Kısa yaz.", result);
    }

    [Fact]
    public void Whitespace_is_normalized()
    {
        Assert.Equal("a b\n\nc", PromptDiet.NormalizeWhitespace("a   b  \n\n\n\nc  "));
    }

    [Fact]
    public void Analyze_measures_savings_and_flags_mixed_terms()
    {
        const string prompt = "Lütfen bu metindeki token sayısını azalt, belirteç sayısı önemli. Eğer mümkünse kısa yaz.";
        var a = PromptDiet.Analyze(prompt, O200k);
        var filler = Assert.Single(a.Suggestions, s => s.Kind == SuggestionKind.Filler);
        Assert.True(filler.TokensSaved > 0);
        Assert.Equal(a.Tokens - O200k.CountTokens(filler.Rewritten!), filler.TokensSaved);
        var terms = Assert.Single(a.Suggestions, s => s.Kind == SuggestionKind.MixedTerminology);
        Assert.Null(terms.TokensSaved);
        Assert.Contains("\"token\"", terms.Message);
        Assert.True(a.AutoRewriteTokens < a.Tokens);
    }

    [Fact]
    public void Lean_english_prompt_gets_no_suggestions()
    {
        var a = PromptDiet.Analyze("Summarize the review in two sentences. Answer in Turkish.", O200k);
        Assert.Empty(a.Suggestions);
        Assert.Equal(0, a.AutoSavingPercent);
    }

    [Fact]
    public void Every_shipped_diet_variant_is_cheaper_than_its_before_prompt()
    {
        var set = DietSampleSet.Load(TestData.Path("prompts", "diet-samples.json"));
        Assert.True(set.Samples.Count >= 6);
        var m = PromptDiet.MeasureSamples(set, [O200k]);
        Assert.All(m.Where(x => x.Technique != "auto-filler"), x => Assert.True(x.After < x.Before, $"{x.SampleId}/{x.Technique}"));
        Assert.Equal(set.Samples.Count, m.Count(x => x.Technique == "auto-filler"));
    }

    [Fact]
    public void English_instruction_variants_still_ask_for_a_turkish_answer_or_keep_turkish_content()
    {
        var set = DietSampleSet.Load(TestData.Path("prompts", "diet-samples.json"));
        foreach (var v in set.Samples.SelectMany(s => s.Variants).Where(v => v.Technique == "en-instructions"))
        {
            Assert.True(v.Text.Contains("Turkish") || Text.TurkishText.ContainsSpecialLetter(v.Text), v.Text);
        }
    }
}
