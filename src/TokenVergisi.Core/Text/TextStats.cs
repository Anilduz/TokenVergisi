using System.Globalization;
using System.Text.RegularExpressions;

namespace TokenVergisi.Text;

/// <summary>Character and word counting that is consistent across languages.</summary>
public static partial class TextStats
{
    // A word is a run of letters/digits/marks; an apostrophe followed by letters stays in the
    // same word, so Turkish "API'ye" or English "don't" count as one word.
    [GeneratedRegex(@"[\p{L}\p{N}\p{M}]+(?:['’][\p{L}\p{M}]+)*", RegexOptions.CultureInvariant)]
    private static partial Regex WordRegex();

    public static IReadOnlyList<string> Words(string text) =>
        WordRegex().Matches(text).Select(m => m.Value).ToList();

    public static int CountWords(string text) => WordRegex().Count(text);

    /// <summary>Counts user-perceived characters (grapheme clusters), not UTF-16 code units.</summary>
    public static int CountCharacters(string text)
    {
        var count = 0;
        var e = StringInfo.GetTextElementEnumerator(text);
        while (e.MoveNext())
        {
            count++;
        }

        return count;
    }

    /// <summary>UTF-8 byte length; byte-level tokenizers fall back to bytes for rare characters.</summary>
    public static int CountUtf8Bytes(string text) => System.Text.Encoding.UTF8.GetByteCount(text);
}
