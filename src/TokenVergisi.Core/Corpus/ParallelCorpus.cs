using TokenVergisi.Text;

namespace TokenVergisi.Corpus;

public sealed record SentencePair(string Id, string Category, string Turkish, string English);

/// <summary>A Turkish–English parallel corpus stored as a 4-column TSV: id, category, tr, en.</summary>
public sealed class ParallelCorpus
{
    public static readonly string[] Header = ["id", "category", "tr", "en"];

    public ParallelCorpus(string name, IReadOnlyList<SentencePair> pairs)
    {
        Name = name;
        Pairs = pairs;
    }

    public string Name { get; }
    public IReadOnlyList<SentencePair> Pairs { get; }

    public IEnumerable<string> Categories => Pairs.Select(p => p.Category).Distinct();

    public static ParallelCorpus Load(string path)
    {
        using var reader = new StreamReader(path);
        return Parse(Path.GetFileNameWithoutExtension(path), reader);
    }

    public static ParallelCorpus Parse(string name, TextReader reader)
    {
        var pairs = new List<SentencePair>();
        var lineNo = 0;
        string? line;
        while ((line = reader.ReadLine()) is not null)
        {
            lineNo++;
            if (string.IsNullOrWhiteSpace(line) || line.StartsWith('#'))
            {
                continue;
            }

            var cols = line.Split('\t');
            if (lineNo == 1 && cols.SequenceEqual(Header, StringComparer.OrdinalIgnoreCase))
            {
                continue;
            }

            if (cols.Length != 4)
            {
                throw new FormatException($"Line {lineNo}: expected 4 tab-separated columns, found {cols.Length}.");
            }

            pairs.Add(new SentencePair(cols[0].Trim(), cols[1].Trim(), cols[2].Trim(), cols[3].Trim()));
        }

        return new ParallelCorpus(name, pairs);
    }

    /// <summary>Checks the corpus for problems that would distort a benchmark.</summary>
    public IReadOnlyList<string> Validate()
    {
        var issues = new List<string>();
        foreach (var dup in Pairs.GroupBy(p => p.Id).Where(g => g.Count() > 1))
        {
            issues.Add($"Duplicate id '{dup.Key}'.");
        }

        foreach (var dup in Pairs.GroupBy(p => p.Turkish).Where(g => g.Count() > 1))
        {
            issues.Add($"Duplicate Turkish sentence in {string.Join(", ", dup.Select(p => p.Id))}.");
        }

        foreach (var p in Pairs)
        {
            if (string.IsNullOrWhiteSpace(p.Turkish) || string.IsNullOrWhiteSpace(p.English))
            {
                issues.Add($"{p.Id}: empty side.");
                continue;
            }

            if (string.IsNullOrWhiteSpace(p.Category))
            {
                issues.Add($"{p.Id}: missing category.");
            }

            if (p.Turkish == p.English)
            {
                issues.Add($"{p.Id}: Turkish and English are identical.");
            }

            // Parallel sentences should have roughly comparable length.
            var ratio = (double)TextStats.CountCharacters(p.Turkish) / TextStats.CountCharacters(p.English);
            if (ratio is < 0.4 or > 2.5)
            {
                issues.Add($"{p.Id}: length ratio {ratio:0.00} looks like a misalignment.");
            }
        }

        return issues;
    }
}
