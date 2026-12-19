using TokenVergisi.Text;

namespace TokenVergisi.Tests;

public class TextTests
{
    [Theory]
    [InlineData("API'ye istek attık.", 3)]
    [InlineData("We don't retry, ever.", 4)]
    [InlineData("  ", 0)]
    [InlineData("2026 yılında 3 sürüm", 4)]
    public void Words_are_counted_with_apostrophe_suffixes(string text, int expected)
    {
        Assert.Equal(expected, TextStats.CountWords(text));
    }

    [Fact]
    public void Characters_are_grapheme_clusters()
    {
        Assert.Equal(1, TextStats.CountCharacters("i\u0307"));
        Assert.Equal(5, TextStats.CountCharacters("çağrı"));
        Assert.Equal(8, TextStats.CountUtf8Bytes("çağrı"));
    }

    [Fact]
    public void Ascii_fold_maps_every_turkish_letter()
    {
        Assert.Equal("cgiosuCGIOSU", TurkishText.AsciiFold(TurkishText.SpecialLetters));
        Assert.Equal("Kar yagisi", TurkishText.AsciiFold("Kar yağışı"));
        Assert.Equal("Hala", TurkishText.AsciiFold("Hâlâ"));
    }

    [Fact]
    public void Special_letters_are_detected_and_counted()
    {
        Assert.True(TurkishText.ContainsSpecialLetter("şehir"));
        Assert.False(TurkishText.ContainsSpecialLetter("model"));
        Assert.Equal(7, TurkishText.CountSpecialLetters("çalıştırılış"));
    }

    [Fact]
    public void Lowercasing_follows_turkish_rules()
    {
        Assert.Equal("istanbul", TurkishText.ToLowerTurkish("İSTANBUL"));
        Assert.Equal("ışık", TurkishText.ToLowerTurkish("IŞIK"));
    }
}
