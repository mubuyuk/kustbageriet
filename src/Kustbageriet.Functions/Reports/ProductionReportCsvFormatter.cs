using System.Globalization;
using System.Text;
using Kustbageriet.Functions.Repositories;

namespace Kustbageriet.Functions.Reports;

public static class ProductionReportCsvFormatter
{
    private const char Separator = ';';
    private const string LineEnding = "\r\n";
    private const string Header = "ProductId;ProductName;Quantity";

    private static readonly char[] CharactersRequiringQuotes = [';', '"', '\r', '\n'];

    public static byte[] Format(IEnumerable<ProductionReportLine> lines)
    {
        ArgumentNullException.ThrowIfNull(lines);

        var csv = new StringBuilder();
        csv.Append(Header).Append(LineEnding);

        foreach (var line in lines.OrderBy(l => l.ProductId, StringComparer.Ordinal))
        {
            csv.Append(Escape(line.ProductId))
               .Append(Separator)
               .Append(Escape(line.ProductName))
               .Append(Separator)
               .Append(line.TotalQuantity.ToString(CultureInfo.InvariantCulture))
               .Append(LineEnding);
        }

        // GetBytes skriver aldrig BOM, därför läggs preamble till uttryckligen.
        byte[] bom = Encoding.UTF8.GetPreamble();
        byte[] body = Encoding.UTF8.GetBytes(csv.ToString());

        return [.. bom, .. body];
    }

    private static string Escape(string value)
    {
        if (value.IndexOfAny(CharactersRequiringQuotes) < 0)
        {
            return value;
        }

        return "\"" + value.Replace("\"", "\"\"") + "\"";
    }
}

