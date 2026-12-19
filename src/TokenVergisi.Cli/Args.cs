namespace TokenVergisi.Cli;

/// <summary>Minimal argument parser: positional values plus --key value / --flag options.</summary>
internal sealed class Args
{
    private readonly Dictionary<string, string?> _options = new(StringComparer.OrdinalIgnoreCase);

    public Args(IEnumerable<string> args, IReadOnlySet<string> flags)
    {
        var list = args.ToList();
        for (var i = 0; i < list.Count; i++)
        {
            var a = list[i];
            if (a.StartsWith("--", StringComparison.Ordinal) && a.Length > 2)
            {
                var key = a[2..];
                var eq = key.IndexOf('=');
                if (eq > 0)
                {
                    _options[key[..eq]] = key[(eq + 1)..];
                }
                else if (flags.Contains(key) || i + 1 >= list.Count)
                {
                    _options[key] = null;
                }
                else
                {
                    _options[key] = list[++i];
                }
            }
            else
            {
                Positional.Add(a);
            }
        }
    }

    public List<string> Positional { get; } = [];

    public bool Has(string key) => _options.ContainsKey(key);

    public string? Get(string key) => _options.TryGetValue(key, out var v) ? v : null;

    public IReadOnlyList<string>? GetList(string key) =>
        Get(key)?.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
}
