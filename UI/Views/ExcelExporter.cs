using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace UI.Views
{
    // Writes a real .xlsx file without any external package.
    public static class ExcelExporter
    {
        public static void ExportGrid(DataGridView grid, string filePath)
        {
            var rows = new List<List<string>>();

            var columns = grid.Columns
                .Cast<DataGridViewColumn>()
                .Where(c => c.Visible)
                .OrderBy(c => c.DisplayIndex)
                .ToList();

            rows.Add(columns.Select(c => c.HeaderText).ToList());

            int rowNumber = 1;

            foreach (DataGridViewRow row in grid.Rows)
            {
                if (!row.Visible)
                    continue;

                rows.Add(columns.Select(c =>
                    c.Name == "Row"
                        ? (rowNumber++).ToString()
                        : row.Cells[c.Index].FormattedValue?.ToString()
                          ?? string.Empty).ToList());
            }

            ExportRows(rows, filePath);
        }

        public static void ExportRows(
            List<List<string>> rows, string filePath)
        {
            using var stream = new FileStream(
                filePath, FileMode.Create, FileAccess.Write);

            using var zip = new ZipArchive(
                stream, ZipArchiveMode.Create);

            WriteEntry(zip, "[Content_Types].xml",
                """
                <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
                <Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types"><Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/><Default Extension="xml" ContentType="application/xml"/><Override PartName="/xl/workbook.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml"/><Override PartName="/xl/worksheets/sheet1.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"/><Override PartName="/xl/styles.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml"/></Types>
                """);

            WriteEntry(zip, "_rels/.rels",
                """
                <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
                <Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="xl/workbook.xml"/></Relationships>
                """);

            WriteEntry(zip, "xl/workbook.xml",
                """
                <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
                <workbook xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main" xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships"><sheets><sheet name="Report" sheetId="1" r:id="rId1"/></sheets></workbook>
                """);

            WriteEntry(zip, "xl/_rels/workbook.xml.rels",
                """
                <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
                <Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet" Target="worksheets/sheet1.xml"/><Relationship Id="rId2" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles" Target="styles.xml"/></Relationships>
                """);

            // Style 1 is the bold header row.
            WriteEntry(zip, "xl/styles.xml",
                """
                <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
                <styleSheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main"><fonts count="2"><font><sz val="11"/><name val="Calibri"/></font><font><b/><sz val="11"/><name val="Calibri"/></font></fonts><fills count="2"><fill><patternFill patternType="none"/></fill><fill><patternFill patternType="gray125"/></fill></fills><borders count="1"><border/></borders><cellXfs count="2"><xf numFmtId="0" fontId="0" fillId="0" borderId="0"/><xf numFmtId="0" fontId="1" fillId="0" borderId="0" applyFont="1"/></cellXfs></styleSheet>
                """);

            WriteEntry(zip, "xl/worksheets/sheet1.xml",
                BuildSheet(rows));
        }

        private static string BuildSheet(List<List<string>> rows)
        {
            var builder = new StringBuilder();

            builder.Append(
                """<?xml version="1.0" encoding="UTF-8" standalone="yes"?>""");
            builder.Append(
                """<worksheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main">""");

            int columnCount = rows.Count == 0 ? 0 : rows.Max(r => r.Count);

            if (columnCount > 0)
            {
                builder.Append("<cols>");

                for (int i = 1; i <= columnCount; i++)
                {
                    builder.Append(
                        $"""<col min="{i}" max="{i}" width="24" customWidth="1"/>""");
                }

                builder.Append("</cols>");
            }

            builder.Append("<sheetData>");

            for (int r = 0; r < rows.Count; r++)
            {
                builder.Append($"""<row r="{r + 1}">""");

                for (int c = 0; c < rows[r].Count; c++)
                {
                    string cellRef = ColumnName(c) + (r + 1);
                    string value = rows[r][c] ?? string.Empty;
                    string style = r == 0 ? """ s="1" """ : " ";

                    if (r > 0 && double.TryParse(
                            value,
                            NumberStyles.Any,
                            CultureInfo.InvariantCulture,
                            out double number))
                    {
                        builder.Append(
                            $"""<c r="{cellRef}"><v>{number.ToString(CultureInfo.InvariantCulture)}</v></c>""");
                    }
                    else
                    {
                        builder.Append(
                            $"""<c r="{cellRef}"{style}t="inlineStr"><is><t xml:space="preserve">{Escape(value)}</t></is></c>""");
                    }
                }

                builder.Append("</row>");
            }

            builder.Append("</sheetData></worksheet>");
            return builder.ToString();
        }

        private static string ColumnName(int index)
        {
            string name = string.Empty;
            int value = index + 1;

            while (value > 0)
            {
                int remainder = (value - 1) % 26;
                name = (char)('A' + remainder) + name;
                value = (value - 1) / 26;
            }

            return name;
        }

        private static string Escape(string value)
        {
            return value
                .Replace("&", "&amp;")
                .Replace("<", "&lt;")
                .Replace(">", "&gt;")
                .Replace("\"", "&quot;");
        }

        private static void WriteEntry(
            ZipArchive zip, string name, string content)
        {
            var entry = zip.CreateEntry(name);

            using var writer = new StreamWriter(
                entry.Open(), new UTF8Encoding(false));

            writer.Write(content.Trim());
        }
    }
}
