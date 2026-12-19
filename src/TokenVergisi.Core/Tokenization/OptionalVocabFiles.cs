using System.Security.Cryptography;

namespace TokenVergisi.Tokenization;

/// <summary>A vocab file that is not bundled but can be fetched from a public source.</summary>
public sealed record OptionalVocabFile(string TokenizerId, string FileName, string Url, string Sha256, string License);

/// <summary>
/// Vocab files for the optional tokenizers. They are published by Mistral AI in the
/// Apache-2.0 licensed mistral-common repository on GitHub. TokenVergisi does not
/// redistribute them; <c>tokenvergisi fetch-vocab</c> downloads and verifies them.
/// </summary>
public static class OptionalVocabFiles
{
    public const string EnvironmentVariable = "TOKENVERGISI_VOCAB_DIR";

    public static IReadOnlyList<OptionalVocabFile> All { get; } =
    [
        new(TokenizerCatalog.MistralTekken, "tekken_240911.json",
            "https://raw.githubusercontent.com/mistralai/mistral-common/main/src/mistral_common/data/tekken_240911.json",
            "1948e2d48b0e7377f1bb5f1210f1ae5f984934e75713fc07e2452729b8365316", "Apache-2.0 (mistralai/mistral-common)"),
        new(TokenizerCatalog.MistralSentencePiece, "tokenizer.model.v1",
            "https://raw.githubusercontent.com/mistralai/mistral-common/main/src/mistral_common/data/tokenizer.model.v1",
            "dadfd56d766715c61d2ef780a525ab43b8e6da4de6865bda3d95fdef5e134055", "Apache-2.0 (mistralai/mistral-common)"),
    ];

    /// <summary><c>$TOKENVERGISI_VOCAB_DIR</c>, or <c>~/.cache/tokenvergisi/vocab</c>.</summary>
    public static string DefaultDirectory()
    {
        var fromEnv = Environment.GetEnvironmentVariable(EnvironmentVariable);
        if (!string.IsNullOrWhiteSpace(fromEnv))
        {
            return fromEnv;
        }

        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        return Path.Combine(home, ".cache", "tokenvergisi", "vocab");
    }

    public static string ComputeSha256(Stream stream) => Convert.ToHexStringLower(SHA256.HashData(stream));

    /// <summary>Downloads a file (if missing) and checks its SHA-256. Returns the local path.</summary>
    public static async Task<string> FetchAsync(OptionalVocabFile file, string directory, HttpClient http, CancellationToken ct = default)
    {
        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, file.FileName);
        if (File.Exists(path) && Verify(path, file))
        {
            return path;
        }

        var temp = path + ".download";
        await using (var response = await http.GetStreamAsync(file.Url, ct).ConfigureAwait(false))
        await using (var output = File.Create(temp))
        {
            await response.CopyToAsync(output, ct).ConfigureAwait(false);
        }

        if (!Verify(temp, file))
        {
            File.Delete(temp);
            throw new InvalidDataException($"SHA-256 mismatch for {file.FileName}; the upstream file changed. Not using it.");
        }

        File.Move(temp, path, overwrite: true);
        return path;
    }

    public static bool Verify(string path, OptionalVocabFile file)
    {
        using var s = File.OpenRead(path);
        return ComputeSha256(s).Equals(file.Sha256, StringComparison.OrdinalIgnoreCase);
    }
}
