using System.IO.Compression;
using System.Text;
using MediCare.Services.Administration;
using MediCare.Services.Finance;
using Xunit;

namespace MediCare.UnitTests;

public class FinanceAndReportTests
{
    [Theory]
    [InlineData(150.00, 0.00, "Unpaid")]
    [InlineData(150.00, 50.00, "PartiallyPaid")]
    [InlineData(150.00, 150.00, "Paid")]
    [InlineData(0.00, 0.00, "Paid")]
    public void ComputesAuthoritativePaymentStatus(decimal fee, decimal paid, string expected)
    {
        Assert.Equal(expected, FinanceService.ComputeStatus(fee, paid));
    }

    [Theory]
    [InlineData("=1+1", "'=1+1")]
    [InlineData("+SUM(A1:A2)", "'+SUM(A1:A2)")]
    [InlineData("-100", "'-100")]
    [InlineData("@cmd", "'@cmd")]
    [InlineData("  =HYPERLINK(\"x\")", "'  =HYPERLINK(\"x\")")]
    [InlineData("Cash receipt", "Cash receipt")]
    public void SanitizesSpreadsheetFormulaInjection(string raw, string expected)
    {
        Assert.Equal(expected, ReportExporter.SanitizeSpreadsheetCell(raw));
    }

    [Fact]
    public void GeneratesValidPdfAndSanitizedXlsx()
    {
        string[] headers = ["Patient", "Note", "Amount"];
        string[][] rows = [["Alice", "=1+1", "123.45"]];

        var pdf = ReportExporter.ToPdf("Payments", "Summary", headers, rows);
        var pdfText = Encoding.Latin1.GetString(pdf);
        Assert.StartsWith("%PDF-1.4", pdfText);
        Assert.Contains("xref", pdfText);
        Assert.Contains("/Root", pdfText);
        Assert.Contains("%%EOF", pdfText);
        Assert.Contains("Alice", pdfText);

        var xlsx = ReportExporter.ToXlsx("Payments", headers, rows);
        using var ms = new MemoryStream(xlsx);
        using var zip = new ZipArchive(ms, ZipArchiveMode.Read);
        var sheet = zip.GetEntry("xl/worksheets/sheet1.xml");
        Assert.NotNull(sheet);
        using var reader = new StreamReader(sheet!.Open());
        var xml = reader.ReadToEnd();
        Assert.Contains("'=1+1", xml);
        Assert.DoesNotContain("<t>=1+1</t>", xml);
    }
}
