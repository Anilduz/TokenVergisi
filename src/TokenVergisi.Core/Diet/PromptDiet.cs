using System.Text.RegularExpressions;
using TokenVergisi.Analysis;
using TokenVergisi.Text;
using TokenVergisi.Tokenization;

namespace TokenVergisi.Diet;

public enum SuggestionKind
{
    Filler,
    MixedTerminology,
    Repetition,
    Whitespace,
    InstructionLanguage,
}

/// <summary>
/// One suggestion. <see cref="TokensSaved"/> is measured by actually applying the change
/// and recounting; it is null when the change cannot be applied automatically.
/// </summary>
public sealed record DietSuggestion(SuggestionKind Kind, string Message, int? TokensSaved, string? Rewritten = null);

public sealed record DietAnalysis(string TokenizerId, int Tokens, IReadOnlyList<DietSuggestion> Suggestions, string AutoRewrite, int AutoRewriteTokens)
{
    public double AutoSavingPercent => Ratios.SavingPercent(Tokens, AutoRewriteTokens);
}

/// <summary>Rule-based "prompt diet" for Turkish prompts.</summary>
public static partial class PromptDiet
{
    /// <summary>Politeness and hedging phrases that rarely change what the model does.</summary>
    public static IReadOnlyList<string> FillerPhrases { get; } =
    [
        "şimdiden çok teşekkür ederim", "şimdiden teşekkür ederim", "şimdiden teşekkürler", "çok teşekkür ederim", "teşekkür ederim",
        "senden bir ricam olacak", "rica ediyorum", "rica etsem",
        "eğer mümkünse", "mümkünse", "mümkün olduğunca",
        "yazarsan çok sevinirim", "çok sevinirim",
        "lütfen", "acaba", "aslında", "gerçekten", "bir şekilde", "kesinlikle", "mutlaka",
        "sadece ve sadece", "dikkatlice",
        "merhaba,", "merhaba",
    ];

    /// <summary>Groups of words used for the same concept in Turkish AI/dev prompts.</summary>
    public static IReadOnlyList<IReadOnlyList<string>> SynonymGroups { get; } =
    [
        ["token", "belirteç", "jeton"],
        ["prompt", "istem"],
        ["yapay zeka", "yapay zekâ", "AI"],
        ["fonksiyon", "işlev"],
        ["veritabanı", "database"],
        ["dağıtım", "deploy"],
    ];

    private static readonly string[] TurkishInstructionVerbs =
    [
        "yaz", "oluştur", "özetle", "çevir", "listele", "açıkla", "döndür", "çıkar", "incele", "sınıflandır", "istiyorum", "yapmanı", "vermelisin",
    ];

    [GeneratedRegex(@"[ \t]{2,}")]
    private static partial Regex MultiSpace();

    [GeneratedRegex(@"\n{3,}")]
    private static partial Regex MultiNewline();

    [GeneratedRegex(@"(?<=[.!?])\s+")]
    private static partial Regex SentenceSplit();

    public static DietAnalysis Analyze(string prompt, ITokenCounter counter)
    {
        ArgumentNullException.ThrowIfNull(prompt);
        var baseline = counter.CountTokens(prompt);
        var suggestions = new List<DietSuggestion>();

        var noFiller = RemoveFiller(prompt, out var found);
        if (found.Count > 0)
        {
            suggestions.Add(new DietSuggestion(SuggestionKind.Filler,
                $"Dolgu ifadeleri: {string.Join(", ", found.Select(f => $"\"{f}\""))}. Model için anlam taşımıyorlar.",
                baseline - counter.CountTokens(noFiller), noFiller));
        }

        var deduped = RemoveRepeatedSentences(prompt, out var repeated);
        if (repeated > 0)
        {
            suggestions.Add(new DietSuggestion(SuggestionKind.Repetition,
                $"{repeated} cümle birebir tekrar ediyor.", baseline - counter.CountTokens(deduped), deduped));
        }

        var squeezed = NormalizeWhitespace(prompt);
        if (squeezed != prompt)
        {
            suggestions.Add(new DietSuggestion(SuggestionKind.Whitespace,
                "Fazla boşluk ve boş satırlar var.", baseline - counter.CountTokens(squeezed), squeezed));
        }

        foreach (var group in SynonymGroups)
        {
            var used = group.Where(term => ContainsTerm(prompt, term)).ToList();
            if (used.Count < 2)
            {
                continue;
            }

            var cheapest = group.OrderBy(t => counter.CountTokens(" " + t)).ThenBy(t => t.Length).First();
            var costs = string.Join(", ", used.Select(t => $"\"{t}\"={counter.CountTokens(" " + t)}"));
            suggestions.Add(new DietSuggestion(SuggestionKind.MixedTerminology,
                $"Aynı kavram için {used.Count} farklı terim ({costs} token). Tek terim seçin; bu tokenizer'da en ucuzu \"{cheapest}\".",
                null));
        }

        if (LooksLikeTurkishInstructions(prompt))
        {
            suggestions.Add(new DietSuggestion(SuggestionKind.InstructionLanguage,
                "Talimatları İngilizce, içeriği Türkçe yazmayı deneyin ve yanıt dilini açıkça belirtin (\"Answer in Turkish.\"). Örnek promptlardaki ölçüm için 'tokenvergisi diet --samples' çalıştırın.",
                null));
        }

        var auto = NormalizeWhitespace(RemoveRepeatedSentences(RemoveFiller(prompt, out _), out _));
        return new DietAnalysis(counter.Id, baseline, suggestions, auto, counter.CountTokens(auto));
    }

    public static string RemoveFiller(string prompt, out IReadOnlyList<string> found)
    {
        var hits = new List<string>();
        var text = prompt;
        foreach (var phrase in FillerPhrases.OrderByDescending(p => p.Length))
        {
            var pattern = $@"(?<![\p{{L}}]){Regex.Escape(phrase)}(?![\p{{L}}])[,!]?\s?";
            var regex = new Regex(pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
            if (regex.IsMatch(text))
            {
                hits.Add(phrase);
                text = regex.Replace(text, "");
            }
        }

        found = hits;
        text = MultiSpace().Replace(text, " ");
        // Fix sentence starts that became lowercase after removing a leading phrase.
        text = Regex.Replace(text, @"(^|[.!?]\s+)(\p{Ll})", m => m.Groups[1].Value + TurkishUpper(m.Groups[2].Value));
        text = Regex.Replace(text, @"[ \t]+([.,!?])", "$1");
        text = Regex.Replace(text, @"([.!?])(?:[ \t]*[.,])+", "$1");
        text = Regex.Replace(text, @"(^|\n)[ .,]+", "$1");
        return text.Trim();
    }

    public static string RemoveRepeatedSentences(string prompt, out int removed)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var kept = new List<string>();
        removed = 0;
        foreach (var sentence in SentenceSplit().Split(prompt))
        {
            var key = sentence.Trim();
            if (key.Length > 0 && TextStats.CountWords(key) >= 3 && !seen.Add(key))
            {
                removed++;
                continue;
            }

            kept.Add(sentence);
        }

        return removed == 0 ? prompt : string.Join(" ", kept);
    }

    public static string NormalizeWhitespace(string prompt)
    {
        var lines = prompt.Replace("\r\n", "\n").Split('\n').Select(l => MultiSpace().Replace(l, " ").TrimEnd());
        return MultiNewline().Replace(string.Join("\n", lines), "\n\n").Trim();
    }

    public static bool LooksLikeTurkishInstructions(string prompt)
    {
        var words = TextStats.Words(TurkishText.ToLowerTurkish(prompt));
        return words.Count >= 12 && words.Any(w => TurkishInstructionVerbs.Any(v => w.StartsWith(v, StringComparison.Ordinal)))
               && TurkishText.ContainsSpecialLetter(prompt);
    }

    private static bool ContainsTerm(string text, string term) =>
        Regex.IsMatch(text, $@"(?<![\p{{L}}]){Regex.Escape(term)}", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private static string TurkishUpper(string s) => s.ToUpper(new System.Globalization.CultureInfo("tr-TR"));

    /// <summary>Measures every variant of every sample against its "before" prompt.</summary>
    public static IReadOnlyList<DietMeasurement> MeasureSamples(DietSampleSet samples, IEnumerable<ITokenCounter> counters)
    {
        var result = new List<DietMeasurement>();
        foreach (var counter in counters)
        {
            foreach (var sample in samples.Samples)
            {
                var before = counter.CountTokens(sample.Before);
                foreach (var v in sample.Variants)
                {
                    result.Add(new DietMeasurement(sample.Id, v.Technique, counter.Id, before, counter.CountTokens(v.Text)));
                }

                result.Add(new DietMeasurement(sample.Id, "auto-filler", counter.Id, before,
                    counter.CountTokens(NormalizeWhitespace(RemoveFiller(sample.Before, out _)))));
            }
        }

        return result;
    }
}
