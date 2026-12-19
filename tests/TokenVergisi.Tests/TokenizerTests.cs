using System.Text;
using TokenVergisi.Tokenization;

namespace TokenVergisi.Tests;

public class TokenizerTests
{
    private static readonly ITokenCounter O200k = TokenizerCatalog.CreateBuiltIn(TokenizerCatalog.O200k);

    [Fact]
    public void O200k_counts_simple_english()
    {
        Assert.Equal(2, O200k.CountTokens("Hello world"));
    }

    [Fact]
    public void Empty_text_has_zero_tokens()
    {
        Assert.Equal(0, O200k.CountTokens(""));
        Assert.Empty(O200k.Split(""));
    }

    [Theory]
    [InlineData("o200k_base")]
    [InlineData("CL100K_BASE")]
    [InlineData("r50k_base")]
    public void Built_ins_are_created_case_insensitively(string id)
    {
        var c = TokenizerCatalog.CreateBuiltIn(id);
        Assert.Equal(id.ToLowerInvariant(), c.Id);
        Assert.False(string.IsNullOrWhiteSpace(c.Approximates));
    }

    [Fact]
    public void Unknown_tokenizer_throws()
    {
        Assert.Throws<ArgumentException>(() => TokenizerCatalog.CreateBuiltIn("gpt-99"));
        Assert.Throws<ArgumentException>(() => TokenizerCatalog.Create(["nope"], TestData.EmptyDir()));
    }

    [Fact]
    public void Split_pieces_rebuild_the_input_and_match_the_count()
    {
        const string text = "Yazılımcılarımızdan biri çalıştırılabilirlik testini değiştiremedi.";
        foreach (var c in TokenizerCatalog.BuiltInIds.Select(TokenizerCatalog.CreateBuiltIn))
        {
            var pieces = c.Split(text);
            Assert.Equal(c.CountTokens(text), pieces.Count);
            Assert.Equal(text, string.Concat(pieces));
        }
    }

    [Fact]
    public void Newer_vocabularies_need_fewer_tokens_for_turkish()
    {
        const string text = "Veritabanı bağlantı dizesini ortam değişkenlerinden okuyoruz.";
        var o200k = O200k.CountTokens(text);
        var cl100k = TokenizerCatalog.CreateBuiltIn("cl100k_base").CountTokens(text);
        var r50k = TokenizerCatalog.CreateBuiltIn("r50k_base").CountTokens(text);
        Assert.True(o200k < cl100k && cl100k < r50k, $"{o200k} {cl100k} {r50k}");
    }

    [Fact]
    public void CreateAvailable_without_vocab_returns_only_built_ins()
    {
        var all = TokenizerCatalog.CreateAvailable(TestData.EmptyDir());
        Assert.Equal(TokenizerCatalog.BuiltInIds, all.Select(c => c.Id));
    }

    [Fact]
    public void Optional_tokenizer_without_file_is_null_or_throws_on_explicit_request()
    {
        var dir = TestData.EmptyDir();
        Assert.Null(TokenizerCatalog.TryCreateOptional(TokenizerCatalog.MistralTekken, dir));
        Assert.Throws<FileNotFoundException>(() => TokenizerCatalog.Create([TokenizerCatalog.MistralSentencePiece], dir));
    }

    private static MemoryStream TekkenJson(int vocabSize, int specials)
    {
        var sb = new StringBuilder();
        sb.Append("{\"config\":{\"pattern\":\"[^\\\\s]+|\\\\s+\",\"default_vocab_size\":").Append(vocabSize)
          .Append(",\"default_num_special_tokens\":").Append(specials).Append(",\"version\":\"v3\"},\"vocab\":[");
        for (var i = 0; i < 256; i++)
        {
            sb.Append("{\"rank\":").Append(i).Append(",\"token_bytes\":\"").Append(Convert.ToBase64String([(byte)i])).Append("\"},");
        }

        sb.Append("{\"rank\":256,\"token_bytes\":\"").Append(Convert.ToBase64String("ab"u8.ToArray())).Append("\"}]}");
        return new MemoryStream(Encoding.UTF8.GetBytes(sb.ToString()));
    }

    [Fact]
    public void Tekken_loader_uses_merged_tokens()
    {
        var t = TokenizerCatalog.LoadTekken(TekkenJson(vocabSize: 1257, specials: 1000));
        Assert.Equal(1, t.CountTokens("ab"));
        Assert.Equal(2, t.CountTokens("ac"));
    }

    [Fact]
    public void Tekken_loader_ignores_ranks_beyond_the_active_vocab()
    {
        var t = TokenizerCatalog.LoadTekken(TekkenJson(vocabSize: 1256, specials: 1000));
        Assert.Equal(2, t.CountTokens("ab"));
    }

    [Fact]
    public void Vocab_files_are_verified_by_sha256()
    {
        using var abc = new MemoryStream("abc"u8.ToArray());
        Assert.Equal("ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad", OptionalVocabFiles.ComputeSha256(abc));

        var dir = TestData.EmptyDir();
        var file = OptionalVocabFiles.All[0];
        var path = Path.Combine(dir, file.FileName);
        File.WriteAllText(path, "not the real file");
        Assert.False(OptionalVocabFiles.Verify(path, file));
        Assert.All(OptionalVocabFiles.All, f => Assert.StartsWith("https://raw.githubusercontent.com/mistralai/", f.Url));
    }
}
