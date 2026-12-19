using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.ML.Tokenizers;

namespace TokenVergisi.Tokenization;

/// <summary>Builds the tokenizers TokenVergisi knows about.</summary>
public static class TokenizerCatalog
{
    public const string O200k = "o200k_base";
    public const string Cl100k = "cl100k_base";
    public const string R50k = "r50k_base";
    public const string MistralTekken = "mistral_tekken_v3";
    public const string MistralSentencePiece = "mistral_sp_v1";

    /// <summary>Tokenizers that ship inside NuGet packages and always work offline.</summary>
    public static IReadOnlyList<string> BuiltInIds { get; } = [O200k, Cl100k, R50k];

    /// <summary>Tokenizers whose vocab files are downloaded on demand (see <see cref="OptionalVocabFiles"/>).</summary>
    public static IReadOnlyList<string> OptionalIds { get; } = [MistralTekken, MistralSentencePiece];

    private static readonly Dictionary<string, (string Name, string Approximates)> Descriptions = new(StringComparer.OrdinalIgnoreCase)
    {
        [O200k] = ("OpenAI o200k_base", "GPT-4o, GPT-4o mini, GPT-4.1, o1/o3/o4-mini family (exact for these, per tiktoken's model map)"),
        [Cl100k] = ("OpenAI cl100k_base", "GPT-4, GPT-3.5-turbo, text-embedding-3-* (exact)"),
        [R50k] = ("OpenAI r50k_base (GPT-2 style)", "GPT-3 era / GPT-2 vocabulary; included as a legacy baseline"),
        [MistralTekken] = ("Mistral Tekken v3 (tekken_240911)", "Mistral NeMo / Pixtral era models; newer Mistral releases may use later Tekken revisions"),
        [MistralSentencePiece] = ("Mistral SentencePiece v1 (32k)", "Mistral 7B v0.1 / Mixtral 8x7B v0.1; also a rough stand-in for 32k SentencePiece vocabularies such as Llama 2"),
    };

    public static string Describe(string id) => Descriptions.TryGetValue(id, out var d) ? d.Approximates : "";

    /// <summary>Creates one of the built-in OpenAI encodings.</summary>
    public static ITokenCounter CreateBuiltIn(string id)
    {
        if (!BuiltInIds.Contains(id, StringComparer.OrdinalIgnoreCase))
        {
            throw new ArgumentException($"'{id}' is not a built-in tokenizer. Built-ins: {string.Join(", ", BuiltInIds)}", nameof(id));
        }

        var canonical = BuiltInIds.First(x => x.Equals(id, StringComparison.OrdinalIgnoreCase));
        var (name, approximates) = Descriptions[canonical];
        return new MlTokenCounter(canonical, name, approximates, TiktokenTokenizer.CreateForEncoding(canonical));
    }

    /// <summary>
    /// Creates every tokenizer that is available: all built-ins plus the optional ones whose
    /// vocab files exist in <paramref name="vocabDirectory"/>.
    /// </summary>
    public static IReadOnlyList<ITokenCounter> CreateAvailable(string? vocabDirectory = null)
    {
        var list = BuiltInIds.Select(CreateBuiltIn).ToList();
        var dir = vocabDirectory ?? OptionalVocabFiles.DefaultDirectory();
        foreach (var id in OptionalIds)
        {
            var counter = TryCreateOptional(id, dir);
            if (counter is not null)
            {
                list.Add(counter);
            }
        }

        return list;
    }

    /// <summary>Creates a selection of tokenizers by id. Unknown or unavailable ids throw.</summary>
    public static IReadOnlyList<ITokenCounter> Create(IEnumerable<string> ids, string? vocabDirectory = null)
    {
        var dir = vocabDirectory ?? OptionalVocabFiles.DefaultDirectory();
        var result = new List<ITokenCounter>();
        foreach (var id in ids)
        {
            if (BuiltInIds.Contains(id, StringComparer.OrdinalIgnoreCase))
            {
                result.Add(CreateBuiltIn(id));
            }
            else if (OptionalIds.Contains(id, StringComparer.OrdinalIgnoreCase))
            {
                result.Add(TryCreateOptional(id, dir)
                    ?? throw new FileNotFoundException($"Vocab for '{id}' not found in '{dir}'. Run 'tokenvergisi fetch-vocab' first."));
            }
            else
            {
                throw new ArgumentException($"Unknown tokenizer '{id}'. Known: {string.Join(", ", BuiltInIds.Concat(OptionalIds))}");
            }
        }

        return result;
    }

    /// <summary>Returns the optional tokenizer if its vocab file is present, otherwise null.</summary>
    public static ITokenCounter? TryCreateOptional(string id, string vocabDirectory)
    {
        var file = OptionalVocabFiles.All.FirstOrDefault(f => f.TokenizerId.Equals(id, StringComparison.OrdinalIgnoreCase));
        if (file is null)
        {
            return null;
        }

        var path = Path.Combine(vocabDirectory, file.FileName);
        if (!File.Exists(path))
        {
            return null;
        }

        var (name, approximates) = Descriptions[file.TokenizerId];
        using var stream = File.OpenRead(path);
        Tokenizer tokenizer = file.TokenizerId switch
        {
            MistralTekken => LoadTekken(stream),
            MistralSentencePiece => LlamaTokenizer.Create(stream, addBeginOfSentence: false, addEndOfSentence: false),
            _ => throw new InvalidOperationException(file.TokenizerId),
        };
        return new MlTokenCounter(file.TokenizerId, name, approximates, tokenizer);
    }

    /// <summary>
    /// Loads a Mistral "tekken" JSON file. Tekken is tiktoken-compatible: a list of byte
    /// sequences with ranks and a pre-tokenization regex. The first
    /// <c>default_num_special_tokens</c> ids are reserved for control tokens, so only
    /// <c>default_vocab_size - default_num_special_tokens</c> byte tokens are active.
    /// </summary>
    public static Tokenizer LoadTekken(Stream json)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        var config = root.GetProperty("config");
        var pattern = config.GetProperty("pattern").GetString()!;
        var vocabSize = config.TryGetProperty("default_vocab_size", out var vs) ? vs.GetInt32() : int.MaxValue;
        var specials = config.TryGetProperty("default_num_special_tokens", out var ns) ? ns.GetInt32() : 0;
        var active = vocabSize - specials;

        var builder = new StringBuilder();
        foreach (var entry in root.GetProperty("vocab").EnumerateArray())
        {
            var rank = entry.GetProperty("rank").GetInt32();
            if (rank >= active)
            {
                continue;
            }

            builder.Append(entry.GetProperty("token_bytes").GetString()).Append(' ').Append(rank).Append('\n');
        }

        using var ranks = new MemoryStream(Encoding.UTF8.GetBytes(builder.ToString()));
        var preTokenizer = new RegexPreTokenizer(new Regex(pattern, RegexOptions.Compiled), null);
        return TiktokenTokenizer.Create(ranks, preTokenizer, normalizer: null);
    }
}
