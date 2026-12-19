using System.Globalization;
using System.Text;
using TokenVergisi.Analysis;
using TokenVergisi.Benchmark;
using TokenVergisi.Corpus;
using TokenVergisi.Diet;
using TokenVergisi.Pricing;
using TokenVergisi.Reports;
using TokenVergisi.Text;
using TokenVergisi.Tokenization;

namespace TokenVergisi.Cli;

internal static class App
{
    private static readonly HashSet<string> Flags = ["pieces", "json", "samples", "fold", "help"];
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
    private static readonly UTF8Encoding Utf8NoBom = new(encoderShouldEmitUTF8Identifier: false);

    public const string Usage = """
        tokenvergisi — Türkçe metnin LLM tokenizer'larında ödediği "token vergisi"

        Kullanım / Usage:
          tokenvergisi count [metin | -f dosya] [--tokenizers a,b] [--pieces] [--fold]
          tokenvergisi compare <türkçe> <english>      (use @path to read a file)
          tokenvergisi bench [--corpus tsv] [--prices json] [--samples json] [--out dir] [--tokenizers a,b]
          tokenvergisi report <report.json> [--format md|csv|svg|json]
          tokenvergisi diet [metin | -f dosya] [--tokenizers a,b]
          tokenvergisi diet --samples [--samples-file json]
          tokenvergisi tokenizers
          tokenvergisi fetch-vocab [--dir path]

        Text can also come from stdin. Optional Mistral tokenizers need 'fetch-vocab' once;
        their files go to $TOKENVERGISI_VOCAB_DIR or ~/.cache/tokenvergisi/vocab.
        """;

    public static async Task<int> RunAsync(string[] argv, TextWriter stdout, TextWriter stderr, TextReader stdin)
    {
        if (argv.Length == 0 || argv[0] is "-h" or "--help" or "help")
        {
            stdout.WriteLine(Usage);
            return argv.Length == 0 ? 1 : 0;
        }

        var args = new Args(argv.Skip(1), Flags);
        try
        {
            return argv[0] switch
            {
                "count" => Count(args, stdout, stdin),
                "compare" => Compare(args, stdout),
                "bench" => Bench(args, stdout),
                "report" => Report(args, stdout),
                "diet" => Diet(args, stdout, stdin),
                "tokenizers" => ListTokenizers(stdout),
                "fetch-vocab" => await FetchVocabAsync(args, stdout).ConfigureAwait(false),
                "--version" or "version" => Version(stdout),
                _ => Unknown(argv[0], stderr),
            };
        }
        catch (Exception ex) when (ex is ArgumentException or FileNotFoundException or FormatException or InvalidDataException or HttpRequestException or DirectoryNotFoundException)
        {
            stderr.WriteLine($"error: {ex.Message}");
            return 2;
        }
    }

    private static int Version(TextWriter o)
    {
        o.WriteLine(BenchmarkRunner.ToolVersion);
        return 0;
    }

    private static int Unknown(string cmd, TextWriter err)
    {
        err.WriteLine($"Unknown command '{cmd}'.");
        err.WriteLine(Usage);
        return 2;
    }

    internal static string DataPath(params string[] parts) =>
        Path.Combine([AppContext.BaseDirectory, "data", .. parts]);

    private static IReadOnlyList<ITokenCounter> Counters(Args args)
    {
        var ids = args.GetList("tokenizers");
        return ids is null ? TokenizerCatalog.CreateAvailable() : TokenizerCatalog.Create(ids);
    }

    private static string ReadInput(Args args, TextReader stdin)
    {
        var file = args.Get("f") ?? args.Get("file");
        if (file is not null)
        {
            return File.ReadAllText(file);
        }

        if (args.Positional.Count > 0)
        {
            return string.Join(' ', args.Positional);
        }

        var text = stdin.ReadToEnd();
        if (string.IsNullOrEmpty(text))
        {
            throw new ArgumentException("No input text. Pass text, -f <file>, or pipe text on stdin.");
        }

        return text;
    }

    private static string ReadArg(string value) => value.StartsWith('@') ? File.ReadAllText(value[1..]) : value;

    private static int Count(Args args, TextWriter o, TextReader stdin)
    {
        var text = ReadInput(args, stdin);
        var counters = Counters(args);
        o.WriteLine($"characters: {TextStats.CountCharacters(text)}  words: {TextStats.CountWords(text)}  utf8 bytes: {TextStats.CountUtf8Bytes(text)}");
        o.WriteLine();
        var folded = TurkishText.AsciiFold(text);
        var showFold = args.Has("fold");
        o.WriteLine(showFold
            ? $"{"tokenizer",-20} {"tokens",8} {"tok/word",9} {"ascii-folded",13}"
            : $"{"tokenizer",-20} {"tokens",8} {"tok/word",9}");
        foreach (var c in counters)
        {
            var m = TextMeasurement.Measure(c, text);
            var line = $"{c.Id,-20} {m.Tokens,8} {m.TokensPerWord.ToString("0.00", Inv),9}";
            if (showFold)
            {
                line += $" {c.CountTokens(folded),13}";
            }

            o.WriteLine(line);
            if (args.Has("pieces"))
            {
                o.WriteLine("  " + string.Join("|", c.Split(text).Select(p => p.Length == 0 ? "·" : p.Replace("\n", "\\n"))));
            }
        }

        return 0;
    }

    private static int Compare(Args args, TextWriter o)
    {
        if (args.Positional.Count != 2)
        {
            throw new ArgumentException("compare needs exactly two arguments: <turkish> <english> (or @file paths).");
        }

        var tr = ReadArg(args.Positional[0]);
        var en = ReadArg(args.Positional[1]);
        o.WriteLine($"{"tokenizer",-20} {"TR",6} {"EN",6} {"ratio",7} {"tax",7}");
        foreach (var c in Counters(args))
        {
            var cmp = ParallelComparison.Compare(c, tr, en);
            o.WriteLine($"{c.Id,-20} {cmp.Turkish.Tokens,6} {cmp.English.Tokens,6} {cmp.Ratio.ToString("0.00", Inv),7} {(cmp.TaxPercent >= 0 ? "+" : "") + cmp.TaxPercent.ToString("0", Inv) + "%",7}");
        }

        return 0;
    }

    private static int Bench(Args args, TextWriter o)
    {
        var corpusPath = args.Get("corpus") ?? DataPath("corpus", "tr-en.tsv");
        var pricesPath = args.Get("prices") ?? DataPath("prices.example.json");
        var samplesPath = args.Get("samples-file") ?? DataPath("prompts", "diet-samples.json");
        var outDir = args.Get("out") ?? "tokenvergisi-report";

        var corpus = ParallelCorpus.Load(corpusPath);
        var counters = Counters(args);
        var report = BenchmarkRunner.Run(corpus, counters, new BenchmarkOptions
        {
            Prices = File.Exists(pricesPath) ? PriceTable.Load(pricesPath) : null,
            DietSamples = File.Exists(samplesPath) ? DietSampleSet.Load(samplesPath) : null,
        });

        Directory.CreateDirectory(outDir);
        File.WriteAllText(Path.Combine(outDir, "report.md"), MarkdownReport.Write(report), Utf8NoBom);
        File.WriteAllText(Path.Combine(outDir, "report.json"), JsonReport.Write(report), Utf8NoBom);
        File.WriteAllText(Path.Combine(outDir, "pairs.csv"), CsvReport.Write(report), Utf8NoBom);
        File.WriteAllText(Path.Combine(outDir, "ratio.svg"), SvgChart.Write(report), Utf8NoBom);

        o.WriteLine($"{corpus.Pairs.Count} pairs, {counters.Count} tokenizers ({string.Join(", ", counters.Select(c => c.Id))})");
        foreach (var t in report.Tokenizers)
        {
            o.WriteLine($"  {t.Id,-20} TR/EN {t.Ratio.ToString("0.00", Inv)}  (+{t.TaxPercent.ToString("0", Inv)}%)");
        }

        foreach (var issue in report.CorpusIssues)
        {
            o.WriteLine($"  corpus issue: {issue}");
        }

        o.WriteLine($"Wrote report.md, report.json, pairs.csv, ratio.svg to {Path.GetFullPath(outDir)}");
        return 0;
    }

    private static int Report(Args args, TextWriter o)
    {
        if (args.Positional.Count != 1)
        {
            throw new ArgumentException("report needs the path of a report.json written by 'bench'.");
        }

        var report = JsonReport.Read(File.ReadAllText(args.Positional[0])) ?? throw new InvalidDataException("Could not read report.");
        var format = args.Get("format") ?? "md";
        o.Write(format switch
        {
            "md" or "markdown" => MarkdownReport.Write(report),
            "csv" => CsvReport.Write(report),
            "svg" => SvgChart.Write(report),
            "json" => JsonReport.Write(report),
            _ => throw new ArgumentException($"Unknown format '{format}'. Use md, csv, svg or json."),
        });
        return 0;
    }

    private static int Diet(Args args, TextWriter o, TextReader stdin)
    {
        if (args.Has("samples"))
        {
            var set = DietSampleSet.Load(args.Get("samples-file") ?? DataPath("prompts", "diet-samples.json"));
            var measurements = PromptDiet.MeasureSamples(set, Counters(args));
            o.WriteLine($"{"tokenizer",-20} {"technique",-18} {"before",7} {"after",7} {"saving",7}");
            foreach (var g in measurements.GroupBy(m => (m.TokenizerId, m.Technique)))
            {
                var before = g.Sum(x => x.Before);
                var after = g.Sum(x => x.After);
                o.WriteLine($"{g.Key.TokenizerId,-20} {g.Key.Technique,-18} {before,7} {after,7} {Ratios.SavingPercent(before, after).ToString("0.0", Inv) + "%",7}");
            }

            return 0;
        }

        var text = ReadInput(args, stdin);
        var counters = Counters(args);
        var first = PromptDiet.Analyze(text, counters[0]);
        foreach (var s in first.Suggestions)
        {
            var saved = s.TokensSaved is int n ? $" (−{n} token, {counters[0].Id})" : "";
            o.WriteLine($"- [{s.Kind}] {s.Message}{saved}");
        }

        if (first.Suggestions.Count == 0)
        {
            o.WriteLine("No suggestions; the prompt already looks lean.");
        }

        o.WriteLine();
        o.WriteLine("Automatic rewrite (filler, repetition, whitespace):");
        o.WriteLine(first.AutoRewrite);
        o.WriteLine();
        foreach (var c in counters)
        {
            var a = c == counters[0] ? first : PromptDiet.Analyze(text, c);
            o.WriteLine($"{c.Id,-20} {a.Tokens,6} → {a.AutoRewriteTokens,6}  (−{a.AutoSavingPercent.ToString("0.0", Inv)}%)");
        }

        return 0;
    }

    private static int ListTokenizers(TextWriter o)
    {
        var dir = OptionalVocabFiles.DefaultDirectory();
        foreach (var id in TokenizerCatalog.BuiltInIds)
        {
            o.WriteLine($"{id,-20} built-in   {TokenizerCatalog.Describe(id)}");
        }

        foreach (var f in OptionalVocabFiles.All)
        {
            var status = File.Exists(Path.Combine(dir, f.FileName)) ? "available" : "not fetched";
            o.WriteLine($"{f.TokenizerId,-20} {status,-10} {TokenizerCatalog.Describe(f.TokenizerId)}");
        }

        o.WriteLine();
        o.WriteLine("Claude and Gemini tokenizers are not public. Use IProviderTokenCounter with the provider's count-tokens API.");
        return 0;
    }

    private static async Task<int> FetchVocabAsync(Args args, TextWriter o)
    {
        var dir = args.Get("dir") ?? OptionalVocabFiles.DefaultDirectory();
        using var http = new HttpClient { Timeout = TimeSpan.FromMinutes(5) };
        http.DefaultRequestHeaders.UserAgent.ParseAdd("tokenvergisi/" + BenchmarkRunner.ToolVersion);
        foreach (var f in OptionalVocabFiles.All)
        {
            o.WriteLine($"{f.FileName} ({f.License})");
            var path = await OptionalVocabFiles.FetchAsync(f, dir, http).ConfigureAwait(false);
            o.WriteLine($"  ok, sha256 verified: {path}");
        }

        return 0;
    }
}
