using TokenVergisi.Text;
using TokenVergisi.Tokenization;

namespace TokenVergisi.Analysis;

/// <summary>A root word and the forms it takes as suffixes are added.</summary>
public sealed record SuffixLadder(string Gloss, IReadOnlyList<string> Forms);

public sealed record SuffixStep(string Form, int Tokens, IReadOnlyList<string> Pieces);

public sealed record SuffixLadderResult(string Gloss, IReadOnlyList<SuffixStep> Steps)
{
    /// <summary>Average tokens added per suffix step, from the root to the last form.</summary>
    public double TokensPerStep => Steps.Count < 2 ? 0 : (double)(Steps[^1].Tokens - Steps[0].Tokens) / (Steps.Count - 1);
}

public sealed record LetterImpact(char Letter, int Words, int TokensOriginal, int TokensFolded)
{
    /// <summary>Extra tokens per word that the letter costs compared with its ASCII fold.</summary>
    public double ExtraTokensPerWord => Words == 0 ? 0 : (double)(TokensOriginal - TokensFolded) / Words;
}

public sealed record TurkishBreakdownResult(
    string TokenizerId,
    int OriginalTokens,
    int FoldedTokens,
    double TokensPerWordWithSpecialLetters,
    double TokensPerWordWithoutSpecialLetters,
    int WordsWithSpecialLetters,
    int WordsWithoutSpecialLetters,
    IReadOnlyList<LetterImpact> Letters,
    IReadOnlyList<SuffixLadderResult> Ladders)
{
    /// <summary>How much smaller the token count gets when Turkish letters are ASCII-folded.</summary>
    public double FoldSavingPercent => Ratios.SavingPercent(OriginalTokens, FoldedTokens);
}

/// <summary>Explains where Turkish tokens come from: suffix chains and Turkish-specific letters.</summary>
public static class TurkishBreakdown
{
    public static IReadOnlyList<SuffixLadder> DefaultLadders { get; } =
    [
        new("house → from our houses", ["ev", "evler", "evlerimiz", "evlerimizden", "evlerimizdekiler"]),
        new("software → from our developers", ["yazılım", "yazılımcı", "yazılımcılar", "yazılımcılarımız", "yazılımcılarımızdan"]),
        new("model → from our models", ["model", "modeller", "modellerimiz", "modellerimizden", "modellerimizdeki"]),
        new("run → runnability", ["çalıştır", "çalıştırıl", "çalıştırılabil", "çalıştırılabilir", "çalıştırılabilirlik"]),
        new("change → the ones we could not change", ["değiştir", "değiştirdik", "değiştiremedik", "değiştiremediklerimiz", "değiştiremediklerimizden"]),
        new("test → was it not tested?", ["test", "testler", "test edil", "test edilmedi", "test edilmedi mi"]),
    ];

    /// <summary>Words are measured with a leading space, the way they appear mid-sentence.</summary>
    public static int CountWord(ITokenCounter counter, string word) => counter.CountTokens(" " + word);

    public static TurkishBreakdownResult Analyze(ITokenCounter counter, IEnumerable<string> turkishTexts, IEnumerable<SuffixLadder>? ladders = null)
    {
        var texts = turkishTexts.ToList();
        var original = texts.Sum(counter.CountTokens);
        var folded = texts.Sum(t => counter.CountTokens(TurkishText.AsciiFold(t)));

        var words = texts.SelectMany(TextStats.Words).ToList();
        var special = words.Where(TurkishText.ContainsSpecialLetter).ToList();
        var plain = words.Where(w => !TurkishText.ContainsSpecialLetter(w)).ToList();

        var letters = new List<LetterImpact>();
        foreach (var letter in "çğıöşüİ")
        {
            var withLetter = words.Where(w => w.Contains(letter)).ToList();
            letters.Add(new LetterImpact(
                letter,
                withLetter.Count,
                withLetter.Sum(w => CountWord(counter, w)),
                withLetter.Sum(w => CountWord(counter, TurkishText.AsciiFold(w)))));
        }

        var ladderResults = (ladders ?? DefaultLadders)
            .Select(l => new SuffixLadderResult(l.Gloss, l.Forms
                .Select(f => new SuffixStep(f, CountWord(counter, f), counter.Split(" " + f)))
                .ToList()))
            .ToList();

        return new TurkishBreakdownResult(
            counter.Id,
            original,
            folded,
            special.Count == 0 ? 0 : special.Average(w => (double)CountWord(counter, w)),
            plain.Count == 0 ? 0 : plain.Average(w => (double)CountWord(counter, w)),
            special.Count,
            plain.Count,
            letters,
            ladderResults);
    }
}
