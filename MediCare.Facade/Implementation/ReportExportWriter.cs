using System.Globalization;
using System.Text;
using MediCare.Facade.Models;

namespace MediCare.Facade.Implementation;

/// <summary>
/// Writes a ReportTable as CSV (FR-57). UTF-8 with BOM so Excel shows Bangla names correctly.
/// </summary>
public static class ReportCsvWriter
{
    public static byte[] Write(ReportTable table)
    {
        var sb = new StringBuilder();

        sb.AppendLine(Cell(table.Title, false));
        foreach (var line in table.Subtitle)
        {
            sb.AppendLine(Cell(line, false));
        }
        sb.AppendLine();

        sb.AppendLine(string.Join(",", table.Columns.Select(c => Cell(c.Header, false))));

        foreach (var row in table.Rows)
        {
            sb.AppendLine(Line(table, row));
        }

        if (table.TotalRow is not null)
        {
            sb.AppendLine(Line(table, table.TotalRow));
        }

        if (table.Truncated)
        {
            sb.AppendLine();
            sb.AppendLine(Cell($"Only the first {table.Rows.Count} rows are included. Choose a shorter period for the rest.", false));
        }

        var bom = Encoding.UTF8.GetPreamble();
        var body = Encoding.UTF8.GetBytes(sb.ToString());
        return bom.Concat(body).ToArray();
    }

    private static string Line(ReportTable table, string[] row)
    {
        return string.Join(",", row.Select((value, i) =>
            Cell(value, i < table.Columns.Count && table.Columns[i].IsNumber)));
    }

    private static string Cell(string? value, bool isNumber)
    {
        value ??= string.Empty;

        // Stop "formula injection" in Excel: text that starts with = + - @ is shown as text.
        if (!isNumber && value.Length > 0 && "=+-@\t\r".Contains(value[0]))
        {
            value = "'" + value;
        }

        if (value.IndexOfAny(new[] { ',', '"', '\n', '\r' }) >= 0)
        {
            value = "\"" + value.Replace("\"", "\"\"") + "\"";
        }

        return value;
    }
}

/// <summary>
/// Writes a ReportTable as a simple PDF (FR-57): A4 landscape, a table that continues on the next pages,
/// header row repeated on every page, "Page x of y" at the bottom.
/// Written by hand (PDF is plain text + numbers), so no NuGet package or licence is needed.
/// It uses the built-in Helvetica font: English letters, numbers and signs only.
/// Other letters (for example Bangla) are shown as "?" in the PDF. The CSV keeps them.
/// </summary>
public static class ReportPdfWriter
{
    private const float PageWidth = 842f;    // A4 landscape, in points (1/72 inch)
    private const float PageHeight = 595f;
    private const float Margin = 28f;
    private const float FontSize = 8f;
    private const float RowHeight = 14f;
    private const float CellPadding = 3f;

    // Helvetica character widths (1/1000 of the font size) for ASCII 32..126, from the standard AFM file.
    private static readonly short[] Widths =
    {
        278, 278, 355, 556, 556, 889, 667, 191, 333, 333, 389, 584, 278, 333, 278, 278,   // space ! " # $ % & ' ( ) * + , - . /
        556, 556, 556, 556, 556, 556, 556, 556, 556, 556, 278, 278, 584, 584, 584, 556,   // 0-9 : ; < = > ?
        1015, 667, 667, 722, 722, 667, 611, 778, 722, 278, 500, 667, 556, 833, 722, 778, // @ A-O
        667, 778, 722, 667, 611, 722, 667, 944, 667, 667, 611, 278, 278, 278, 469, 556,   // P-Z [ \ ] ^ _
        333, 556, 556, 500, 556, 556, 278, 556, 556, 222, 222, 500, 222, 833, 556, 556,   // ` a-o
        556, 556, 333, 500, 278, 556, 500, 722, 500, 500, 500, 334, 260, 334, 584         // p-z { | } ~
    };

    public static byte[] Write(ReportTable table, string generatedBy)
    {
        var columns = table.Columns;
        var usable = PageWidth - 2 * Margin;
        var widthSum = columns.Sum(c => c.Width);
        var colWidths = columns.Select(c => usable * c.Width / widthSum).ToArray();

        // ---- split the rows into pages ----
        var allRows = new List<(string[] Cells, bool Bold)>();
        allRows.AddRange(table.Rows.Select(r => (r, false)));
        if (table.TotalRow is not null)
        {
            allRows.Add((table.TotalRow, true));
        }

        var headerTop = PageHeight - Margin;
        var firstTableTop = headerTop - 22 - table.Subtitle.Count * 11 - 10;   // first page has the title block
        var otherTableTop = headerTop - 16;                                    // other pages: one title line
        var bottom = Margin + 18;                                              // space for the page number

        var pages = new List<List<(string[] Cells, bool Bold)>>();
        var current = new List<(string[] Cells, bool Bold)>();
        var y = firstTableTop - RowHeight;   // under the header row

        foreach (var row in allRows)
        {
            if (y - RowHeight < bottom)
            {
                pages.Add(current);
                current = new List<(string[] Cells, bool Bold)>();
                y = otherTableTop - RowHeight;
            }

            current.Add(row);
            y -= RowHeight;
        }
        pages.Add(current);

        // ---- draw each page ----
        var contents = new List<string>();
        for (var p = 0; p < pages.Count; p++)
        {
            var sb = new StringBuilder();
            float top;

            if (p == 0)
            {
                Text(sb, Margin, headerTop - 14, 14, true, table.Title);
                var lineY = headerTop - 30;
                foreach (var line in table.Subtitle)
                {
                    Text(sb, Margin, lineY, 9, false, line);
                    lineY -= 11;
                }
                top = firstTableTop;
            }
            else
            {
                Text(sb, Margin, headerTop - 10, 10, true, table.Title + " (continued)");
                top = otherTableTop;
            }

            // Header row: grey box + bold text.
            sb.Append("0.85 0.88 0.93 rg\n");
            sb.Append(Fmt(Margin)).Append(' ').Append(Fmt(top - RowHeight)).Append(' ')
              .Append(Fmt(usable)).Append(' ').Append(Fmt(RowHeight)).Append(" re f\n");
            sb.Append("0 0 0 rg\n");
            DrawRow(sb, columns, colWidths, columns.Select(c => c.Header).ToArray(), top, true);

            var rowTop = top - RowHeight;
            var index = 0;
            foreach (var (cells, bold) in pages[p])
            {
                if (bold)
                {
                    sb.Append("0.93 0.93 0.93 rg\n");
                    sb.Append(Fmt(Margin)).Append(' ').Append(Fmt(rowTop - RowHeight)).Append(' ')
                      .Append(Fmt(usable)).Append(' ').Append(Fmt(RowHeight)).Append(" re f\n");
                    sb.Append("0 0 0 rg\n");
                }
                else if (index % 2 == 1)
                {
                    sb.Append("0.97 0.97 0.97 rg\n");
                    sb.Append(Fmt(Margin)).Append(' ').Append(Fmt(rowTop - RowHeight)).Append(' ')
                      .Append(Fmt(usable)).Append(' ').Append(Fmt(RowHeight)).Append(" re f\n");
                    sb.Append("0 0 0 rg\n");
                }

                DrawRow(sb, columns, colWidths, cells, rowTop, bold);
                rowTop -= RowHeight;
                index++;
            }

            // Thin line under the table.
            sb.Append("0.6 0.6 0.6 RG 0.5 w\n");
            sb.Append(Fmt(Margin)).Append(' ').Append(Fmt(rowTop)).Append(" m ")
              .Append(Fmt(Margin + usable)).Append(' ').Append(Fmt(rowTop)).Append(" l S\n");

            if (p == pages.Count - 1 && table.Truncated)
            {
                Text(sb, Margin, rowTop - 12, 8, false,
                    $"Only the first {table.Rows.Count} rows are included. Choose a shorter period for the rest.");
            }

            // Footer.
            var footer = $"MediCare - generated {DateTime.Now:dd MMM yyyy hh:mm tt} by {generatedBy}";
            Text(sb, Margin, Margin, 7, false, footer);
            var pageText = $"Page {p + 1} of {pages.Count}";
            Text(sb, PageWidth - Margin - TextWidth(pageText, 7, false), Margin, 7, false, pageText);

            contents.Add(sb.ToString());
        }

        return BuildFile(contents);
    }

    private static void DrawRow(StringBuilder sb, List<ReportColumn> columns, float[] colWidths, string[] cells, float rowTop, bool bold)
    {
        var x = Margin;
        var baseline = rowTop - RowHeight + 4;

        for (var i = 0; i < columns.Count; i++)
        {
            var text = i < cells.Length ? cells[i] ?? string.Empty : string.Empty;
            var max = colWidths[i] - 2 * CellPadding;
            text = Fit(text, max, bold);

            var textX = columns[i].IsNumber
                ? x + colWidths[i] - CellPadding - TextWidth(text, FontSize, bold)
                : x + CellPadding;

            Text(sb, textX, baseline, FontSize, bold, text);
            x += colWidths[i];
        }
    }

    // Cuts the text and adds "..." when it is wider than the column.
    private static string Fit(string text, float maxWidth, bool bold)
    {
        text = Clean(text);
        if (TextWidth(text, FontSize, bold) <= maxWidth)
        {
            return text;
        }

        while (text.Length > 0 && TextWidth(text + "...", FontSize, bold) > maxWidth)
        {
            text = text[..^1];
        }

        return text + "...";
    }

    private static float TextWidth(string text, float size, bool bold)
    {
        float units = 0;
        foreach (var ch in Clean(text))
        {
            units += ch >= 32 && ch <= 126 ? Widths[ch - 32] : 556;
        }

        return units * size / 1000f * (bold ? 1.06f : 1f);
    }

    // Keep only characters the built-in font has (plain ASCII). Others become "?".
    private static string Clean(string text)
    {
        var sb = new StringBuilder(text.Length);
        foreach (var ch in text)
        {
            if (ch == '\n' || ch == '\r' || ch == '\t') sb.Append(' ');
            else if (ch >= 32 && ch <= 126) sb.Append(ch);
            else if (ch == '–' || ch == '—') sb.Append('-');
            else sb.Append('?');
        }

        return sb.ToString();
    }

    private static void Text(StringBuilder sb, float x, float y, float size, bool bold, string text)
    {
        var escaped = Clean(text).Replace("\\", "\\\\").Replace("(", "\\(").Replace(")", "\\)");
        sb.Append("BT /").Append(bold ? "F2" : "F1").Append(' ').Append(Fmt(size)).Append(" Tf ")
          .Append(Fmt(x)).Append(' ').Append(Fmt(y)).Append(" Td (").Append(escaped).Append(") Tj ET\n");
    }

    private static string Fmt(float value) => value.ToString("0.##", CultureInfo.InvariantCulture);

    // Puts the objects together: catalog, page list, 2 fonts, then one page + one content stream per page.
    private static byte[] BuildFile(List<string> pageContents)
    {
        var objects = new List<string>();
        var pageCount = pageContents.Count;

        // Object numbers: 1 catalog, 2 pages, 3 font, 4 bold font, then page/content pairs from 5.
        var kids = string.Join(" ", Enumerable.Range(0, pageCount).Select(i => $"{5 + i * 2} 0 R"));

        objects.Add("<< /Type /Catalog /Pages 2 0 R >>");
        objects.Add($"<< /Type /Pages /Kids [{kids}] /Count {pageCount} >>");
        objects.Add("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding /WinAnsiEncoding >>");
        objects.Add("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Bold /Encoding /WinAnsiEncoding >>");

        for (var i = 0; i < pageCount; i++)
        {
            var contentId = 6 + i * 2;
            objects.Add($"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 {Fmt(PageWidth)} {Fmt(PageHeight)}] " +
                        $"/Resources << /Font << /F1 3 0 R /F2 4 0 R >> >> /Contents {contentId} 0 R >>");

            var stream = pageContents[i];
            objects.Add($"<< /Length {Encoding.ASCII.GetByteCount(stream)} >>\nstream\n{stream}endstream");
        }

        var output = new StringBuilder();
        output.Append("%PDF-1.4\n");

        var offsets = new List<int>();
        foreach (var (obj, index) in objects.Select((o, i) => (o, i)))
        {
            offsets.Add(output.Length);   // everything is plain ASCII, so 1 character = 1 byte
            output.Append(index + 1).Append(" 0 obj\n").Append(obj).Append("\nendobj\n");
        }

        var xrefStart = output.Length;
        output.Append("xref\n0 ").Append(objects.Count + 1).Append('\n');
        output.Append("0000000000 65535 f \n");
        foreach (var offset in offsets)
        {
            output.Append(offset.ToString("D10")).Append(" 00000 n \n");
        }

        output.Append("trailer\n<< /Size ").Append(objects.Count + 1).Append(" /Root 1 0 R >>\n");
        output.Append("startxref\n").Append(xrefStart).Append("\n%%EOF\n");

        return Encoding.ASCII.GetBytes(output.ToString());
    }
}
