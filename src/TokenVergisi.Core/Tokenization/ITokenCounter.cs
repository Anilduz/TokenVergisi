namespace TokenVergisi.Tokenization;

/// <summary>Counts tokens for a piece of text with one specific tokenizer.</summary>
public interface ITokenCounter
{
    /// <summary>Stable id used in reports and on the command line, e.g. <c>o200k_base</c>.</summary>
    string Id { get; }

    /// <summary>Human readable name.</summary>
    string DisplayName { get; }

    /// <summary>Which model families this tokenizer is used by (or only approximates).</summary>
    string Approximates { get; }

    /// <summary>Number of tokens, without BOS/EOS or chat-format overhead.</summary>
    int CountTokens(string text);

    /// <summary>
    /// Splits the text into the pieces the tokenizer produced. Pieces are slices of the input,
    /// so a character that is split across several byte-level tokens appears as one piece
    /// followed by empty pieces.
    /// </summary>
    IReadOnlyList<string> Split(string text);
}
