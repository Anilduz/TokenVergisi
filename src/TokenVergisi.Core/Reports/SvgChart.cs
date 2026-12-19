using System.Globalization;
using System.Text;
using TokenVergisi.Benchmark;

namespace TokenVergisi.Reports;

/// <summary>Horizontal bar chart of the Turkish/English token ratio per tokenizer.</summary>
public static class SvgChart
{
    public static string Write(BenchmarkReport report, string title = "Türkçe / İngilizce token oranı")
    {
        var inv = CultureInfo.InvariantCulture;
        var rows = report.Tokenizers.OrderByDescending(t => t.Ratio).ToList();
        const int left = 190, right = 70, barH = 26, gap = 12, top = 56;
        const int width = 760;
        var plot = width - left - right;
        var height = top + rows.Count * (barH + gap) + 40;
        var max = Math.Max(2.0, Math.Ceiling(rows.Select(r => r.Ratio).DefaultIfEmpty(1).Max() * 2) / 2);
        double X(double v) => left + v / max * plot;

        var sb = new StringBuilder();
        sb.Append(inv, $"<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 {width} {height}\" width=\"{width}\" height=\"{height}\" role=\"img\" aria-labelledby=\"t d\" font-family=\"system-ui, -apple-system, Segoe UI, sans-serif\">\n");
        sb.Append($"<title id=\"t\">{Esc(title)}</title>\n");
        sb.Append($"<desc id=\"d\">{Esc(string.Join("; ", rows.Select(r => $"{r.Id}: {r.Ratio.ToString("0.00", inv)}")))}</desc>\n");
        sb.Append($"<rect width=\"{width}\" height=\"{height}\" fill=\"#ffffff\"/>\n");
        sb.Append($"<text x=\"20\" y=\"30\" font-size=\"18\" font-weight=\"600\" fill=\"#1a1a1a\">{Esc(title)}</text>\n");
        sb.Append(inv, $"<text x=\"20\" y=\"48\" font-size=\"12\" fill=\"#666\">{report.Corpus.Pairs} paralel cümle · 1.00 = vergi yok · TokenVergisi {report.ToolVersion}</text>\n");

        for (var g = 0.0; g <= max + 1e-9; g += 0.5)
        {
            var x = X(g);
            sb.Append(inv, $"<line x1=\"{x:0.#}\" y1=\"{top - 4}\" x2=\"{x:0.#}\" y2=\"{height - 30}\" stroke=\"{(Math.Abs(g - 1) < 1e-9 ? "#999" : "#eee")}\" stroke-width=\"1\"{(Math.Abs(g - 1) < 1e-9 ? " stroke-dasharray=\"4 3\"" : "")}/>\n");
            sb.Append(inv, $"<text x=\"{x:0.#}\" y=\"{height - 14}\" font-size=\"11\" fill=\"#666\" text-anchor=\"middle\">{g:0.0}</text>\n");
        }

        for (var i = 0; i < rows.Count; i++)
        {
            var r = rows[i];
            var y = top + i * (barH + gap);
            var w = Math.Max(1, X(r.Ratio) - left);
            sb.Append(inv, $"<text x=\"{left - 10}\" y=\"{y + barH / 2 + 4}\" font-size=\"13\" fill=\"#1a1a1a\" text-anchor=\"end\">{Esc(r.Id)}</text>\n");
            sb.Append(inv, $"<rect x=\"{left}\" y=\"{y}\" width=\"{w:0.#}\" height=\"{barH}\" rx=\"3\" fill=\"#c8102e\"/>\n");
            sb.Append(inv, $"<text x=\"{left + w + 6:0.#}\" y=\"{y + barH / 2 + 4}\" font-size=\"13\" font-weight=\"600\" fill=\"#1a1a1a\">{r.Ratio:0.00}×</text>\n");
        }

        sb.Append("</svg>\n");
        return sb.ToString();
    }

    private static string Esc(string s) =>
        s.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;");
}
