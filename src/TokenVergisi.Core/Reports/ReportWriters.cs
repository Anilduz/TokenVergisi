using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using TokenVergisi.Benchmark;

namespace TokenVergisi.Reports;

public static class JsonReport
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter() },
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        NumberHandling = JsonNumberHandling.AllowNamedFloatingPointLiterals,
    };

    public static string Write(BenchmarkReport report) => JsonSerializer.Serialize(report, Options);

    public static BenchmarkReport? Read(string json) => JsonSerializer.Deserialize<BenchmarkReport>(json, Options);
}

public static class CsvReport
{
    /// <summary>One row per sentence pair and tokenizer.</summary>
    public static string Write(BenchmarkReport report)
    {
        var inv = CultureInfo.InvariantCulture;
        var sb = new StringBuilder("pair_id,category,tokenizer,tr_tokens,en_tokens,ratio\n");
        foreach (var p in report.Pairs)
        {
            foreach (var t in report.Tokenizers)
            {
                var tr = p.Turkish[t.Id];
                var en = p.English[t.Id];
                sb.Append(Escape(p.Id)).Append(',').Append(Escape(p.Category)).Append(',').Append(Escape(t.Id)).Append(',')
                  .Append(tr).Append(',').Append(en).Append(',')
                  .Append((en == 0 ? 0 : (double)tr / en).ToString("0.000", inv)).Append('\n');
            }
        }

        return sb.ToString();
    }

    public static string Escape(string value) =>
        value.IndexOfAny([',', '"', '\n', '\r']) >= 0 ? "\"" + value.Replace("\"", "\"\"") + "\"" : value;
}

public static class MarkdownReport
{
    public static string Write(BenchmarkReport r)
    {
        var inv = CultureInfo.InvariantCulture;
        string F(double v, string fmt = "0.00") => v.ToString(fmt, inv);
        string M(decimal v) => v.ToString("0.00", inv);
        string S(double v, string fmt = "0.00") => (v > 0 ? "+" : "") + v.ToString(fmt, inv);

        var sb = new StringBuilder();
        sb.AppendLine("# TokenVergisi report");
        sb.AppendLine();
        sb.AppendLine($"Generated {r.GeneratedAt:yyyy-MM-dd HH:mm} UTC with TokenVergisi {r.ToolVersion}. Corpus `{r.Corpus.Name}`: {r.Corpus.Pairs} pairs, {r.Corpus.TurkishWords} Turkish words / {r.Corpus.EnglishWords} English words.");
        sb.AppendLine();
        if (r.CorpusIssues.Count > 0)
        {
            sb.AppendLine("> Corpus issues: " + string.Join("; ", r.CorpusIssues));
            sb.AppendLine();
        }

        sb.AppendLine("## Token tax per tokenizer");
        sb.AppendLine();
        sb.AppendLine("| Tokenizer | TR tokens | EN tokens | TR/EN ratio | Token tax | Median pair ratio | P90 pair ratio | TR tokens/word | EN tokens/word | TR chars/token | EN chars/token |");
        sb.AppendLine("|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|");
        foreach (var t in r.Tokenizers)
        {
            sb.AppendLine($"| `{t.Id}` | {t.TurkishTokens} | {t.EnglishTokens} | {F(t.Ratio)} | +{F(t.TaxPercent, "0")}% | {F(t.MedianPairRatio)} | {F(t.P90PairRatio)} | {F(t.TurkishTokensPerWord)} | {F(t.EnglishTokensPerWord)} | {F(t.TurkishCharactersPerToken)} | {F(t.EnglishCharactersPerToken)} |");
        }

        sb.AppendLine();
        sb.AppendLine("What each tokenizer stands for:");
        sb.AppendLine();
        foreach (var t in r.Tokenizers)
        {
            sb.AppendLine($"- `{t.Id}`: {t.Approximates}");
        }

        sb.AppendLine();
        sb.AppendLine("## Ratio by category");
        sb.AppendLine();
        var cats = r.Tokenizers.SelectMany(t => t.Categories.Select(c => c.Category)).Distinct().ToList();
        sb.AppendLine("| Tokenizer | " + string.Join(" | ", cats) + " |");
        sb.AppendLine("|---|" + string.Concat(cats.Select(_ => "---:|")));
        foreach (var t in r.Tokenizers)
        {
            sb.AppendLine($"| `{t.Id}` | " + string.Join(" | ", cats.Select(c => F(t.Categories.FirstOrDefault(x => x.Category == c)?.Ratio ?? 0))) + " |");
        }

        sb.AppendLine();
        sb.AppendLine("## Turkish-specific breakdown");
        sb.AppendLine();
        sb.AppendLine("| Tokenizer | Tokens | ASCII-folded tokens | Change | Tokens/word (words with ç ğ ı ö ş ü) | Tokens/word (other words) |");
        sb.AppendLine("|---|---:|---:|---:|---:|---:|");
        foreach (var t in r.Tokenizers)
        {
            var b = t.Breakdown;
            sb.AppendLine($"| `{t.Id}` | {b.OriginalTokens} | {b.FoldedTokens} | {S(-b.FoldSavingPercent, "0.0")}% | {F(b.TokensPerWordWithSpecialLetters)} | {F(b.TokensPerWordWithoutSpecialLetters)} |");
        }

        sb.AppendLine();
        sb.AppendLine("Extra tokens per word caused by each letter (word measured as-is vs ASCII-folded):");
        sb.AppendLine();
        var letters = r.Tokenizers.FirstOrDefault()?.Breakdown.Letters.Select(l => l.Letter).ToList() ?? [];
        sb.AppendLine("| Tokenizer | " + string.Join(" | ", letters) + " |");
        sb.AppendLine("|---|" + string.Concat(letters.Select(_ => "---:|")));
        foreach (var t in r.Tokenizers)
        {
            sb.AppendLine($"| `{t.Id}` | " + string.Join(" | ", t.Breakdown.Letters.Select(l => l.Words == 0 ? "n/a" : S(l.ExtraTokensPerWord))) + " |");
        }

        sb.AppendLine();
        sb.AppendLine("Suffix ladders (tokens for each form, measured with a leading space):");
        sb.AppendLine();
        foreach (var t in r.Tokenizers)
        {
            sb.AppendLine($"**`{t.Id}`**");
            sb.AppendLine();
            foreach (var l in t.Breakdown.Ladders)
            {
                sb.AppendLine($"- {l.Gloss}: " + string.Join(" → ", l.Steps.Select(s => $"{s.Form} ({s.Tokens})")) + $"; +{F(l.TokensPerStep)} tokens per step");
            }

            sb.AppendLine();
        }

        if (r.Costs.Count > 0)
        {
            sb.AppendLine("## Estimated input cost (EXAMPLE prices, verify before use)");
            sb.AppendLine();
            sb.AppendLine("| Model | Tokenizer | $/1M input tokens | Price last checked | $ per 1M TR words | $ per 1M EN words | Surcharge for TR version of 1M EN words of content |");
            sb.AppendLine("|---|---|---:|---|---:|---:|---:|");
            foreach (var c in r.Costs)
            {
                sb.AppendLine($"| {c.Model}{(c.Example ? " *(example)*" : "")} | `{c.Tokenizer}` | {M(c.InputPerMillion)} | {c.LastChecked ?? "never"} | {M(c.TurkishCostPerMillionWords)} | {M(c.EnglishCostPerMillionWords)} | {M(c.SurchargePerMillionEnglishWordsOfContent)} |");
            }

            sb.AppendLine();
        }

        if (r.SkippedPriceRows.Count > 0)
        {
            sb.AppendLine("Skipped price rows: " + string.Join("; ", r.SkippedPriceRows));
            sb.AppendLine();
        }

        var diet = r.DietSummaries();
        if (diet.Count > 0)
        {
            sb.AppendLine("## Prompt diet (measured on the sample prompts)");
            sb.AppendLine();
            sb.AppendLine("| Tokenizer | Technique | Samples | Tokens before | Tokens after | Saving |");
            sb.AppendLine("|---|---|---:|---:|---:|---:|");
            foreach (var d in diet)
            {
                sb.AppendLine($"| `{d.TokenizerId}` | {d.Technique} | {d.Samples} | {d.Before} | {d.After} | {F(d.SavingPercent, "0.0")}% |");
            }

            sb.AppendLine();
            foreach (var (tokenizer, samples, en, tr) in r.CompareDietTechniques("en-instructions", "concise-tr"))
            {
                sb.AppendLine($"- `{tokenizer}`: on the {samples} samples that have both variants, English instructions used {en} tokens vs {tr} for concise Turkish ({F(Analysis.Ratios.SavingPercent(tr, en), "0.0")}% fewer).");
            }

            sb.AppendLine();
        }

        return sb.ToString();
    }
}
