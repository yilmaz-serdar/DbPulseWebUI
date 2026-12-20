using System.Globalization;
using System.IO.Compression;
using System.Security;
using System.Text;

namespace DBPulse.Services.Excel;

/// <summary>Excel çalışma sayfası tanımı: sütun başlıkları/genişlikleri ve satırlar.</summary>
public sealed class XlsxSheet
{
    public XlsxSheet(string name) => Name = name;

    /// <summary>Sayfa adı (Excel sınırı: en fazla 31 karakter).</summary>
    public string Name { get; }

    public List<XlsxColumn> Columns { get; } = new();

    /// <summary>
    /// Hücre değerleri. Desteklenen tipler: string, DateTime (tarih), TimeSpan (saat),
    /// int/long/decimal/double (sayı, binlik ayraçlı) ve null (boş hücre).
    /// </summary>
    public List<object?[]> Rows { get; } = new();
}

public sealed record XlsxColumn(string Header, double Width);

/// <summary>
/// Harici bir paket kullanmadan minimal bir .xlsx (Office Open XML) dosyası üretir.
/// Her sayfada başlık satırı sabitlenir ve otomatik filtre eklenir.
/// </summary>
public static class XlsxWriter
{
    public const string ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    // styles.xml içindeki cellXfs sırası
    private const int StyleHeader = 1;
    private const int StyleDate = 2;
    private const int StyleTime = 3;
    private const int StyleInteger = 4;
    private const int StyleDecimal = 5;

    private static readonly DateTime ExcelEpoch = new(1899, 12, 30);

    public static byte[] Write(IReadOnlyList<XlsxSheet> sheets)
    {
        if (sheets.Count == 0)
        {
            throw new ArgumentException("En az bir sayfa gereklidir.", nameof(sheets));
        }

        using var stream = new MemoryStream();
        using (var zip = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            AddEntry(zip, "[Content_Types].xml", ContentTypesXml(sheets.Count));
            AddEntry(zip, "_rels/.rels", RootRelsXml);
            AddEntry(zip, "xl/workbook.xml", WorkbookXml(sheets));
            AddEntry(zip, "xl/_rels/workbook.xml.rels", WorkbookRelsXml(sheets.Count));
            AddEntry(zip, "xl/styles.xml", StylesXml);

            for (var i = 0; i < sheets.Count; i++)
            {
                AddEntry(zip, $"xl/worksheets/sheet{i + 1}.xml", SheetXml(sheets[i]));
            }
        }

        return stream.ToArray();
    }

    private static void AddEntry(ZipArchive zip, string path, string content)
    {
        var entry = zip.CreateEntry(path, CompressionLevel.Optimal);
        using var writer = new StreamWriter(entry.Open(), new UTF8Encoding(false));
        writer.Write(content);
    }

    private static string ContentTypesXml(int sheetCount)
    {
        var sb = new StringBuilder();
        sb.Append("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>")
          .Append("<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\">")
          .Append("<Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/>")
          .Append("<Default Extension=\"xml\" ContentType=\"application/xml\"/>")
          .Append("<Override PartName=\"/xl/workbook.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml\"/>")
          .Append("<Override PartName=\"/xl/styles.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml\"/>");
        for (var i = 1; i <= sheetCount; i++)
        {
            sb.Append($"<Override PartName=\"/xl/worksheets/sheet{i}.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml\"/>");
        }
        return sb.Append("</Types>").ToString();
    }

    private const string RootRelsXml =
        "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
        "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
        "<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument\" Target=\"xl/workbook.xml\"/>" +
        "</Relationships>";

    private static string WorkbookXml(IReadOnlyList<XlsxSheet> sheets)
    {
        var sb = new StringBuilder();
        sb.Append("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>")
          .Append("<workbook xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\" ")
          .Append("xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\"><sheets>");
        for (var i = 0; i < sheets.Count; i++)
        {
            sb.Append($"<sheet name=\"{Escape(SheetName(sheets[i].Name))}\" sheetId=\"{i + 1}\" r:id=\"rId{i + 1}\"/>");
        }
        sb.Append("</sheets><definedNames>");
        // Otomatik filtre için Excel'in beklediği gizli tanım
        for (var i = 0; i < sheets.Count; i++)
        {
            var name = SheetName(sheets[i].Name).Replace("'", "''");
            var lastCol = ColumnLetter(Math.Max(sheets[i].Columns.Count, 1));
            var lastRow = sheets[i].Rows.Count + 1;
            sb.Append($"<definedName name=\"_xlnm._FilterDatabase\" localSheetId=\"{i}\" hidden=\"1\">")
              .Append(Escape($"'{name}'!$A$1:${lastCol}${lastRow}"))
              .Append("</definedName>");
        }
        return sb.Append("</definedNames></workbook>").ToString();
    }

    private static string WorkbookRelsXml(int sheetCount)
    {
        var sb = new StringBuilder();
        sb.Append("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>")
          .Append("<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">");
        for (var i = 1; i <= sheetCount; i++)
        {
            sb.Append($"<Relationship Id=\"rId{i}\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet\" Target=\"worksheets/sheet{i}.xml\"/>");
        }
        sb.Append($"<Relationship Id=\"rId{sheetCount + 1}\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles\" Target=\"styles.xml\"/>");
        return sb.Append("</Relationships>").ToString();
    }

    // 0: varsayılan, 1: başlık (kalın beyaz yazı, Akbank kırmızısı zemin), 2: tarih, 3: saat, 4: tam sayı, 5: ondalık
    private const string StylesXml =
        "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
        "<styleSheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\">" +
        "<numFmts count=\"2\">" +
        "<numFmt numFmtId=\"164\" formatCode=\"dd\\.mm\\.yyyy\"/>" +
        "<numFmt numFmtId=\"165\" formatCode=\"hh:mm\"/>" +
        "</numFmts>" +
        "<fonts count=\"2\">" +
        "<font><sz val=\"11\"/><name val=\"Calibri\"/><family val=\"2\"/></font>" +
        "<font><b/><sz val=\"11\"/><color rgb=\"FFFFFFFF\"/><name val=\"Calibri\"/><family val=\"2\"/></font>" +
        "</fonts>" +
        "<fills count=\"3\">" +
        "<fill><patternFill patternType=\"none\"/></fill>" +
        "<fill><patternFill patternType=\"gray125\"/></fill>" +
        "<fill><patternFill patternType=\"solid\"><fgColor rgb=\"FFDC0005\"/><bgColor indexed=\"64\"/></patternFill></fill>" +
        "</fills>" +
        "<borders count=\"1\"><border><left/><right/><top/><bottom/><diagonal/></border></borders>" +
        "<cellStyleXfs count=\"1\"><xf numFmtId=\"0\" fontId=\"0\" fillId=\"0\" borderId=\"0\"/></cellStyleXfs>" +
        "<cellXfs count=\"6\">" +
        "<xf numFmtId=\"0\" fontId=\"0\" fillId=\"0\" borderId=\"0\" xfId=\"0\"/>" +
        "<xf numFmtId=\"0\" fontId=\"1\" fillId=\"2\" borderId=\"0\" xfId=\"0\" applyFont=\"1\" applyFill=\"1\" applyAlignment=\"1\"><alignment horizontal=\"center\" vertical=\"center\"/></xf>" +
        "<xf numFmtId=\"164\" fontId=\"0\" fillId=\"0\" borderId=\"0\" xfId=\"0\" applyNumberFormat=\"1\" applyAlignment=\"1\"><alignment horizontal=\"center\"/></xf>" +
        "<xf numFmtId=\"165\" fontId=\"0\" fillId=\"0\" borderId=\"0\" xfId=\"0\" applyNumberFormat=\"1\" applyAlignment=\"1\"><alignment horizontal=\"center\"/></xf>" +
        "<xf numFmtId=\"3\" fontId=\"0\" fillId=\"0\" borderId=\"0\" xfId=\"0\" applyNumberFormat=\"1\"/>" +
        "<xf numFmtId=\"4\" fontId=\"0\" fillId=\"0\" borderId=\"0\" xfId=\"0\" applyNumberFormat=\"1\"/>" +
        "</cellXfs>" +
        "<cellStyles count=\"1\"><cellStyle name=\"Normal\" xfId=\"0\" builtinId=\"0\"/></cellStyles>" +
        "</styleSheet>";

    private static string SheetXml(XlsxSheet sheet)
    {
        var columnCount = Math.Max(sheet.Columns.Count, 1);
        var lastRow = sheet.Rows.Count + 1;
        var sb = new StringBuilder();

        sb.Append("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>")
          .Append("<worksheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\" ")
          .Append("xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\">")
          .Append($"<dimension ref=\"A1:{ColumnLetter(columnCount)}{lastRow}\"/>")
          // Başlık satırı sabit (kaydırırken görünür kalır)
          .Append("<sheetViews><sheetView workbookViewId=\"0\">")
          .Append("<pane ySplit=\"1\" topLeftCell=\"A2\" activePane=\"bottomLeft\" state=\"frozen\"/>")
          .Append("<selection pane=\"bottomLeft\" activeCell=\"A2\" sqref=\"A2\"/>")
          .Append("</sheetView></sheetViews>")
          .Append("<sheetFormatPr defaultRowHeight=\"15\"/>");

        if (sheet.Columns.Count > 0)
        {
            sb.Append("<cols>");
            for (var c = 0; c < sheet.Columns.Count; c++)
            {
                var width = sheet.Columns[c].Width.ToString(CultureInfo.InvariantCulture);
                sb.Append($"<col min=\"{c + 1}\" max=\"{c + 1}\" width=\"{width}\" customWidth=\"1\"/>");
            }
            sb.Append("</cols>");
        }

        sb.Append("<sheetData>");

        sb.Append("<row r=\"1\" ht=\"20\" customHeight=\"1\">");
        for (var c = 0; c < sheet.Columns.Count; c++)
        {
            AppendString(sb, $"{ColumnLetter(c + 1)}1", sheet.Columns[c].Header, StyleHeader);
        }
        sb.Append("</row>");

        for (var r = 0; r < sheet.Rows.Count; r++)
        {
            var rowNumber = r + 2;
            var values = sheet.Rows[r];
            sb.Append($"<row r=\"{rowNumber}\">");
            for (var c = 0; c < values.Length; c++)
            {
                AppendCell(sb, $"{ColumnLetter(c + 1)}{rowNumber}", values[c]);
            }
            sb.Append("</row>");
        }

        sb.Append("</sheetData>")
          .Append($"<autoFilter ref=\"A1:{ColumnLetter(columnCount)}{lastRow}\"/>")
          .Append("<pageMargins left=\"0.7\" right=\"0.7\" top=\"0.75\" bottom=\"0.75\" header=\"0.3\" footer=\"0.3\"/>")
          .Append("</worksheet>");

        return sb.ToString();
    }

    private static void AppendCell(StringBuilder sb, string cellRef, object? value)
    {
        switch (value)
        {
            case null:
                return;
            case string text:
                AppendString(sb, cellRef, text, 0);
                return;
            case DateTime date:
                AppendNumber(sb, cellRef, (date.Date - ExcelEpoch).TotalDays, StyleDate);
                return;
            case TimeSpan time:
                AppendNumber(sb, cellRef, time.TotalDays, StyleTime);
                return;
            case int or long or short or byte:
                AppendNumber(sb, cellRef, Convert.ToDouble(value, CultureInfo.InvariantCulture), StyleInteger);
                return;
            case decimal or double or float:
                AppendNumber(sb, cellRef, Convert.ToDouble(value, CultureInfo.InvariantCulture), StyleDecimal);
                return;
            default:
                AppendString(sb, cellRef, Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty, 0);
                return;
        }
    }

    private static void AppendString(StringBuilder sb, string cellRef, string text, int style)
    {
        sb.Append($"<c r=\"{cellRef}\" t=\"inlineStr\"");
        if (style != 0)
        {
            sb.Append($" s=\"{style}\"");
        }
        sb.Append("><is><t xml:space=\"preserve\">").Append(Escape(text)).Append("</t></is></c>");
    }

    private static void AppendNumber(StringBuilder sb, string cellRef, double number, int style) =>
        sb.Append($"<c r=\"{cellRef}\" s=\"{style}\"><v>")
          .Append(number.ToString("R", CultureInfo.InvariantCulture))
          .Append("</v></c>");

    private static string ColumnLetter(int columnNumber)
    {
        var letters = string.Empty;
        while (columnNumber > 0)
        {
            var mod = (columnNumber - 1) % 26;
            letters = (char)('A' + mod) + letters;
            columnNumber = (columnNumber - 1) / 26;
        }
        return letters;
    }

    private static string SheetName(string name)
    {
        var cleaned = new string(name.Where(ch => "[]:*?/\\".IndexOf(ch) < 0).ToArray()).Trim();
        if (cleaned.Length == 0)
        {
            cleaned = "Sheet";
        }
        return cleaned.Length > 31 ? cleaned[..31] : cleaned;
    }

    private static string Escape(string text) => SecurityElement.Escape(text) ?? string.Empty;
}
