using System.IO.Compression;
using System.Text;
using System.Xml;

namespace MediCare.Services.Administration;

public static class ReportExporter
{
    public static string SanitizeSpreadsheetCell(string? raw)
    {
        if (string.IsNullOrEmpty(raw))
            return string.Empty;
        var clean = new string(
            raw.Select(c => c is '\r' or '\n' or '\t' ? ' ' : c)
                .Where(c => !char.IsControl(c))
                .ToArray()
        );
        if (clean.Length == 0)
            return string.Empty;
        var first = clean.TrimStart();
        if (
            clean[0] is '=' or '+' or '-' or '@'
            || (first.Length > 0 && first[0] is '=' or '+' or '-' or '@')
        )
            return "'" + clean;
        return clean;
    }

    public static byte[] ToXlsx(
        string sheetTitle,
        string[] headers,
        IEnumerable<string[]> rows
    )
    {
        using var ms = new MemoryStream();
        using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, leaveOpen: true))
        {
            WriteXml(
                zip,
                "[Content_Types].xml",
                w =>
                {
                    w.WriteStartElement("Types", "http://schemas.openxmlformats.org/package/2006/content-types");
                    WriteOverride(w, "Default", "Extension", "rels", "ContentType", "application/vnd.openxmlformats-package.relationships+xml");
                    WriteOverride(w, "Default", "Extension", "xml", "ContentType", "application/xml");
                    WriteOverride(w, "Override", "PartName", "/xl/workbook.xml", "ContentType", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml");
                    WriteOverride(w, "Override", "PartName", "/xl/worksheets/sheet1.xml", "ContentType", "application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml");
                    WriteOverride(w, "Override", "PartName", "/xl/styles.xml", "ContentType", "application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml");
                    w.WriteEndElement();
                }
            );

            WriteXml(
                zip,
                "_rels/.rels",
                w =>
                {
                    w.WriteStartElement("Relationships", "http://schemas.openxmlformats.org/package/2006/relationships");
                    w.WriteStartElement("Relationship");
                    w.WriteAttributeString("Id", "rId1");
                    w.WriteAttributeString("Type", "http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument");
                    w.WriteAttributeString("Target", "xl/workbook.xml");
                    w.WriteEndElement();
                    w.WriteEndElement();
                }
            );

            var safeSheet = SanitizeSpreadsheetCell(sheetTitle);
            if (safeSheet.Length > 31)
                safeSheet = safeSheet[..31];

            WriteXml(
                zip,
                "xl/workbook.xml",
                w =>
                {
                    w.WriteStartElement("workbook", "http://schemas.openxmlformats.org/spreadsheetml/2006/main");
                    w.WriteAttributeString("xmlns", "r", null, "http://schemas.openxmlformats.org/officeDocument/2006/relationships");
                    w.WriteStartElement("sheets");
                    w.WriteStartElement("sheet");
                    w.WriteAttributeString("name", string.IsNullOrWhiteSpace(safeSheet) ? "Report" : safeSheet);
                    w.WriteAttributeString("sheetId", "1");
                    w.WriteAttributeString("r", "id", null, "rId1");
                    w.WriteEndElement();
                    w.WriteEndElement();
                    w.WriteEndElement();
                }
            );

            WriteXml(
                zip,
                "xl/_rels/workbook.xml.rels",
                w =>
                {
                    w.WriteStartElement("Relationships", "http://schemas.openxmlformats.org/package/2006/relationships");
                    WriteRel(w, "rId1", "http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet", "worksheets/sheet1.xml");
                    WriteRel(w, "rId2", "http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles", "styles.xml");
                    w.WriteEndElement();
                }
            );

            WriteXml(
                zip,
                "xl/styles.xml",
                w =>
                {
                    w.WriteStartElement("styleSheet", "http://schemas.openxmlformats.org/spreadsheetml/2006/main");
                    w.WriteStartElement("fonts");
                    w.WriteAttributeString("count", "2");
                    w.WriteStartElement("font");
                    w.WriteEndElement();
                    w.WriteStartElement("font");
                    w.WriteStartElement("b");
                    w.WriteEndElement();
                    w.WriteEndElement();
                    w.WriteEndElement();
                    w.WriteStartElement("fills");
                    w.WriteAttributeString("count", "1");
                    w.WriteStartElement("fill");
                    w.WriteStartElement("patternFill");
                    w.WriteAttributeString("patternType", "none");
                    w.WriteEndElement();
                    w.WriteEndElement();
                    w.WriteEndElement();
                    w.WriteStartElement("borders");
                    w.WriteAttributeString("count", "1");
                    w.WriteStartElement("border");
                    w.WriteEndElement();
                    w.WriteEndElement();
                    w.WriteStartElement("cellXfs");
                    w.WriteAttributeString("count", "2");
                    w.WriteStartElement("xf");
                    w.WriteAttributeString("fontId", "0");
                    w.WriteEndElement();
                    w.WriteStartElement("xf");
                    w.WriteAttributeString("fontId", "1");
                    w.WriteAttributeString("applyFont", "1");
                    w.WriteEndElement();
                    w.WriteEndElement();
                    w.WriteEndElement();
                }
            );

            WriteXml(
                zip,
                "xl/worksheets/sheet1.xml",
                w =>
                {
                    w.WriteStartElement("worksheet", "http://schemas.openxmlformats.org/spreadsheetml/2006/main");
                    w.WriteStartElement("sheetData");
                    int rowIndex = 1;
                    WriteRow(w, rowIndex++, headers, bold: true);
                    foreach (var row in rows)
                        WriteRow(w, rowIndex++, row, bold: false);
                    w.WriteEndElement();
                    w.WriteEndElement();
                }
            );
        }
        return ms.ToArray();
    }

    private static void WriteXml(ZipArchive zip, string path, Action<XmlWriter> write)
    {
        var entry = zip.CreateEntry(path, CompressionLevel.Optimal);
        using var stream = entry.Open();
        using var writer = XmlWriter.Create(
            stream,
            new XmlWriterSettings { Encoding = new UTF8Encoding(false), Indent = false }
        );
        writer.WriteStartDocument();
        write(writer);
        writer.WriteEndDocument();
    }

    private static void WriteOverride(
        XmlWriter w,
        string element,
        string k1,
        string v1,
        string k2,
        string v2
    )
    {
        w.WriteStartElement(element);
        w.WriteAttributeString(k1, v1);
        w.WriteAttributeString(k2, v2);
        w.WriteEndElement();
    }

    private static void WriteRel(XmlWriter w, string id, string type, string target)
    {
        w.WriteStartElement("Relationship");
        w.WriteAttributeString("Id", id);
        w.WriteAttributeString("Type", type);
        w.WriteAttributeString("Target", target);
        w.WriteEndElement();
    }

    private static void WriteRow(XmlWriter w, int rowIdx, string[] cells, bool bold)
    {
        w.WriteStartElement("row");
        w.WriteAttributeString("r", rowIdx.ToString());
        for (int i = 0; i < cells.Length; i++)
        {
            w.WriteStartElement("c");
            w.WriteAttributeString("r", ColName(i) + rowIdx);
            w.WriteAttributeString("t", "inlineStr");
            if (bold)
                w.WriteAttributeString("s", "1");
            w.WriteStartElement("is");
            w.WriteElementString("t", SanitizeSpreadsheetCell(cells[i]));
            w.WriteEndElement();
            w.WriteEndElement();
        }
        w.WriteEndElement();
    }

    private static string ColName(int index)
    {
        var sb = new StringBuilder();
        int n = index + 1;
        while (n > 0)
        {
            int rem = (n - 1) % 26;
            sb.Insert(0, (char)('A' + rem));
            n = (n - 1) / 26;
        }
        return sb.ToString();
    }

    public static byte[] ToPdf(
        string title,
        string subtitle,
        string[] headers,
        IEnumerable<string[]> rows
    )
    {
        var rowList = rows.ToList();
        const int rowsPerPage = 32;
        var pages = new List<List<string[]>>();
        for (int i = 0; i < rowList.Count; i += rowsPerPage)
            pages.Add(rowList.Skip(i).Take(rowsPerPage).ToList());
        if (pages.Count == 0)
            pages.Add([]);

        var objects = new List<string>
        {
            "", // placeholder for 1: Catalog
            "", // placeholder for 2: Pages
            "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>",
            "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Bold >>",
        };

        var pageObjIds = new List<int>();
        for (int p = 0; p < pages.Count; p++)
        {
            var sb = new StringBuilder();
            sb.AppendLine("BT");
            sb.AppendLine("/F2 14 Tf");
            sb.AppendLine($"36 556 Td ({PdfText(title)}) Tj");
            sb.AppendLine("/F1 9 Tf");
            sb.AppendLine($"0 -16 Td ({PdfText(subtitle + $" | Page {p + 1}/{pages.Count}")}) Tj");
            sb.AppendLine("/F2 8 Tf");
            sb.AppendLine($"0 -20 Td ({PdfText(FormatLine(headers))}) Tj");
            sb.AppendLine("/F1 8 Tf");
            if (pages[p].Count == 0)
            {
                sb.AppendLine("0 -16 Td (No records in selected date range.) Tj");
            }
            else
            {
                foreach (var r in pages[p])
                    sb.AppendLine($"0 -13 Td ({PdfText(FormatLine(r))}) Tj");
            }
            sb.AppendLine("ET");

            var streamBytes = Encoding.Latin1.GetBytes(sb.ToString());
            int contentId = objects.Count + 1;
            objects.Add($"<< /Length {streamBytes.Length} >>\nstream\n{sb}endstream");
            int pageId = objects.Count + 1;
            pageObjIds.Add(pageId);
            objects.Add(
                $"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 842 595] /Resources << /Font << /F1 3 0 R /F2 4 0 R >> >> /Contents {contentId} 0 R >>"
            );
        }

        objects[0] = "<< /Type /Catalog /Pages 2 0 R >>";
        objects[1] = $"<< /Type /Pages /Kids [{string.Join(" ", pageObjIds.Select(id => $"{id} 0 R"))}] /Count {pageObjIds.Count} >>";

        using var outMs = new MemoryStream();
        void WriteAscii(string s)
        {
            var b = Encoding.Latin1.GetBytes(s);
            outMs.Write(b, 0, b.Length);
        }

        WriteAscii("%PDF-1.4\n");
        var offsets = new List<long> { 0 };
        for (int i = 0; i < objects.Count; i++)
        {
            offsets.Add(outMs.Position);
            WriteAscii($"{i + 1} 0 obj\n{objects[i]}\nendobj\n");
        }

        long xrefOffset = outMs.Position;
        WriteAscii($"xref\n0 {objects.Count + 1}\n");
        WriteAscii("0000000000 65535 f \n");
        for (int i = 1; i <= objects.Count; i++)
            WriteAscii($"{offsets[i]:D10} 00000 n \n");

        WriteAscii(
            $"trailer\n<< /Size {objects.Count + 1} /Root 1 0 R >>\nstartxref\n{xrefOffset}\n%%EOF\n"
        );
        return outMs.ToArray();
    }

    private static string FormatLine(string[] cols) =>
        string.Join(" | ", cols.Select(c => Truncate(c, 26)));

    private static string Truncate(string? s, int max)
    {
        if (string.IsNullOrWhiteSpace(s))
            return "-";
        var clean = new string(s.Select(c => c is '\r' or '\n' or '\t' ? ' ' : c).ToArray()).Trim();
        return clean.Length <= max ? clean : clean[..(max - 1)] + ".";
    }

    private static string PdfText(string input)
    {
        var sb = new StringBuilder(input.Length);
        foreach (char c in input)
        {
            char safe = c is >= ' ' and <= '~' ? c : '?';
            if (safe is '\\' or '(' or ')')
                sb.Append('\\');
            sb.Append(safe);
        }
        return sb.ToString();
    }
}
