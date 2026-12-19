using System.Text;

namespace TokenVergisi.Text;

/// <summary>Turkish-specific text helpers.</summary>
public static class TurkishText
{
    /// <summary>The letters Turkish has but English does not.</summary>
    public const string SpecialLetters = "çğıöşüÇĞİÖŞÜ";

    private static readonly Dictionary<char, char> Fold = new()
    {
        ['ç'] = 'c', ['Ç'] = 'C',
        ['ğ'] = 'g', ['Ğ'] = 'G',
        ['ı'] = 'i', ['İ'] = 'I',
        ['ö'] = 'o', ['Ö'] = 'O',
        ['ş'] = 's', ['Ş'] = 'S',
        ['ü'] = 'u', ['Ü'] = 'U',
        ['â'] = 'a', ['Â'] = 'A',
        ['î'] = 'i', ['Î'] = 'I',
        ['û'] = 'u', ['Û'] = 'U',
    };

    /// <summary>
    /// Replaces Turkish letters with their closest ASCII letter ("ASCII-folded", the way
    /// Turkish is often typed on keyboards without a Turkish layout). This loses meaning
    /// (e.g. "sık" vs "sik"), so it is only a measurement tool, not a recommendation.
    /// </summary>
    public static string AsciiFold(string text)
    {
        var sb = new StringBuilder(text.Length);
        foreach (var c in text)
        {
            sb.Append(Fold.TryGetValue(c, out var r) ? r : c);
        }

        return sb.ToString();
    }

    public static bool IsSpecialLetter(char c) => SpecialLetters.Contains(c);

    public static bool ContainsSpecialLetter(string text) => text.AsSpan().IndexOfAny(SpecialLetters) >= 0;

    public static int CountSpecialLetters(string text)
    {
        var n = 0;
        foreach (var c in text)
        {
            if (IsSpecialLetter(c))
            {
                n++;
            }
        }

        return n;
    }

    /// <summary>Lowercases with Turkish rules (I → ı, İ → i).</summary>
    public static string ToLowerTurkish(string text) => text.ToLower(new System.Globalization.CultureInfo("tr-TR"));
}
