using System.Globalization;
using System.Text;

namespace PayrollWeb.Helpers;

public static class Csv
{
    public static string Cell(object? v)
    {
        switch (v)
        {
            case null: return "";
            case decimal d: return d.ToString("0.00", CultureInfo.InvariantCulture);
            case int i: return i.ToString(CultureInfo.InvariantCulture);
            default:
                var s = v.ToString() ?? "";
                if (s.Length > 0 && "=+-@".IndexOf(s[0]) >= 0) s = "'" + s;   // stop spreadsheet formula injection
                if (s.Contains(',') || s.Contains('"') || s.Contains('\n')) s = "\"" + s.Replace("\"", "\"\"") + "\"";
                return s;
        }
    }

    public static string Row(params object?[] cells) => string.Join(",", cells.Select(Cell));

    // UTF-8 with BOM so Excel opens it correctly
    public static byte[] ToBytes(IEnumerable<string> lines)
    {
        var enc = new UTF8Encoding(true);
        return enc.GetPreamble().Concat(enc.GetBytes(string.Join("\r\n", lines))).ToArray();
    }
}

public static class PkTime
{
    // Pakistan Standard Time (UTC+5)
    public static DateTime Now => DateTime.UtcNow.AddHours(5);
    public static DateOnly Today => DateOnly.FromDateTime(Now);
}
