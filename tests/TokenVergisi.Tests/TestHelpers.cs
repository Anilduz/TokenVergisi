using TokenVergisi.Text;
using TokenVergisi.Tokenization;

namespace TokenVergisi.Tests;

/// <summary>Deterministic tokenizer for math tests: one token per word plus one per Turkish letter.</summary>
internal sealed class FakeCounter(string id = "fake") : ITokenCounter
{
    public string Id { get; } = id;
    public string DisplayName => "Fake";
    public string Approximates => "nothing";

    public int CountTokens(string text) => TextStats.CountWords(text) + TurkishText.CountSpecialLetters(text);

    public IReadOnlyList<string> Split(string text) => TextStats.Words(text);
}

internal static class TestData
{
    public static string Path(params string[] parts) => System.IO.Path.Combine([AppContext.BaseDirectory, "data", .. parts]);

    public static string EmptyDir()
    {
        var dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "tokenvergisi-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        return dir;
    }
}
