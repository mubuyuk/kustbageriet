using System.Text;
using Kustbageriet.Functions.Reports;
using Kustbageriet.Functions.Repositories;

namespace Kustbageriet.Functions.Tests;

public class ProductionReportCsvFormatterTests
{
    private const string Header = "ProductId;ProductName;Quantity\r\n";
    private static readonly byte[] Utf8Bom = [0xEF, 0xBB, 0xBF];

    private static string FormatWithoutBom(params ProductionReportLine[] lines)
    {
        var bytes = ProductionReportCsvFormatter.Format(lines);
        return Encoding.UTF8.GetString(bytes, Utf8Bom.Length, bytes.Length - Utf8Bom.Length);
    }

    [Fact]
    public void Format_EmptyReport_ReturnsBomAndHeaderOnly()
    {
        byte[] expected = [.. Utf8Bom, .. Encoding.UTF8.GetBytes(Header)];

        var bytes = ProductionReportCsvFormatter.Format([]);

        Assert.Equal(expected, bytes);
    }

    [Fact]
    public void Format_Lines_AreSortedByProductIdWithSemicolonAndCrlf()
    {
        var csv = FormatWithoutBom(
            new ProductionReportLine("2", "Kanelbulle", 5),
            new ProductionReportLine("1", "Surdegsbröd", 2));

        Assert.Equal(
            Header +
            "1;Surdegsbröd;2\r\n" +
            "2;Kanelbulle;5\r\n",
            csv);
    }

    [Theory]
    [InlineData("Kanelbulle", "Kanelbulle")]
    [InlineData("Bröd; special", "\"Bröd; special\"")]
    [InlineData("Bagarens \"favorit\"", "\"Bagarens \"\"favorit\"\"\"")]
    [InlineData("Rad1\nRad2", "\"Rad1\nRad2\"")]
    public void Format_ProductName_IsEscapedOnlyWhenNeeded(string name, string expectedField)
    {
        var csv = FormatWithoutBom(new ProductionReportLine("1", name, 3));

        Assert.Equal($"{Header}1;{expectedField};3\r\n", csv);
    }
}

