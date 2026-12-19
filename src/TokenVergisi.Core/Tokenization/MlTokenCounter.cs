using Microsoft.ML.Tokenizers;

namespace TokenVergisi.Tokenization;

/// <summary><see cref="ITokenCounter"/> backed by a Microsoft.ML.Tokenizers <see cref="Tokenizer"/>.</summary>
public sealed class MlTokenCounter : ITokenCounter
{
    private readonly Tokenizer _tokenizer;

    public MlTokenCounter(string id, string displayName, string approximates, Tokenizer tokenizer)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        Id = id;
        DisplayName = displayName;
        Approximates = approximates;
        _tokenizer = tokenizer ?? throw new ArgumentNullException(nameof(tokenizer));
    }

    public string Id { get; }
    public string DisplayName { get; }
    public string Approximates { get; }

    public int CountTokens(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return text.Length == 0 ? 0 : _tokenizer.CountTokens(text);
    }

    public IReadOnlyList<string> Split(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (text.Length == 0)
        {
            return [];
        }

        var tokens = _tokenizer.EncodeToTokens(text, out var normalized);
        var source = normalized ?? text;
        var pieces = new List<string>(tokens.Count);
        var lastEnd = 0;
        foreach (var token in tokens)
        {
            var (start, length) = token.Offset.GetOffsetAndLength(source.Length);
            if (start < lastEnd)
            {
                // Byte-level BPE can emit several tokens for one character; they share the offset.
                pieces.Add(string.Empty);
                continue;
            }

            pieces.Add(source.Substring(start, length));
            lastEnd = start + length;
        }

        return pieces;
    }

    public override string ToString() => Id;
}
