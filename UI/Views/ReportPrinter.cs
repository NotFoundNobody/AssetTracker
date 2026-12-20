using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Printing;
using System.Windows.Forms;
using UI.Localization;

namespace UI.Views
{
    // Designed printout for the current report grid:
    // branded header, styled table, alternating rows, footer.
    public static class ReportPrinter
    {
        public static void Print(
            IWin32Window owner, string title, DataGridView grid)
        {
            try
            {
                var headers = new List<string>();
                foreach (DataGridViewColumn column in grid.Columns)
                    if (column.Visible)
                        headers.Add(column.HeaderText);

                var rows = new List<string[]>();
                foreach (DataGridViewRow row in grid.Rows)
                {
                    if (row.IsNewRow || !row.Visible)
                        continue;

                    var cells = new List<string>();
                    foreach (DataGridViewColumn column in grid.Columns)
                        if (column.Visible)
                            cells.Add(column.Name == "Row"
                                ? (rows.Count + 1).ToString()
                                : row.Cells[column.Index]
                                      .FormattedValue?.ToString()
                                  ?? string.Empty);

                    rows.Add(cells.ToArray());
                }

                if (LanguageService.IsRightToLeft)
                {
                    headers.Reverse();
                    foreach (var row in rows)
                        Array.Reverse(row);
                }

                int nextRow = 0;
                int page = 0;

                using var document = new PrintDocument
                {
                    DocumentName = title
                };

                document.DefaultPageSettings.Landscape =
                    headers.Count > 4;
                document.DefaultPageSettings.Margins =
                    new Margins(40, 40, 40, 40);

                document.PrintPage += (_, e) =>
                {
                    page++;
                    var g = e.Graphics!;
                    var area = e.MarginBounds;
                    bool rtl = LanguageService.IsRightToLeft;

                    using var titleFont =
                        new Font(AppFont.Name, 16, FontStyle.Bold);
                    using var headFont =
                        new Font(AppFont.Name, 10, FontStyle.Bold);
                    using var cellFont = new Font(AppFont.Name, 10);
                    using var smallFont = new Font(AppFont.Name, 8);
                    using var ink =
                        new SolidBrush(Color.FromArgb(45, 55, 72));
                    using var muted =
                        new SolidBrush(Color.FromArgb(124, 135, 153));
                    using var brand =
                        new SolidBrush(Color.FromArgb(37, 99, 235));
                    using var white = new SolidBrush(Color.White);
                    using var stripe =
                        new SolidBrush(Color.FromArgb(241, 245, 249));
                    using var linePen =
                        new Pen(Color.FromArgb(226, 232, 240));

                    var right = new StringFormat
                    {
                        Alignment = StringAlignment.Far,
                        LineAlignment = StringAlignment.Center
                    };
                    var left = new StringFormat
                    {
                        Alignment = StringAlignment.Near,
                        LineAlignment = StringAlignment.Center
                    };
                    var center = new StringFormat
                    {
                        Alignment = StringAlignment.Center,
                        LineAlignment = StringAlignment.Center
                    };

                    // Header band.
                    g.FillRectangle(
                        brand, area.Left, area.Top, area.Width, 54);
                    g.DrawString(
                        "AssetTracker", titleFont, white,
                        new RectangleF(
                            area.Left + 14, area.Top,
                            area.Width - 28, 54),
                        rtl ? right : left);
                    g.DrawString(
                        LanguageService.T(title), headFont, white,
                        new RectangleF(
                            area.Left + 14, area.Top,
                            area.Width - 28, 54),
                        rtl ? left : right);

                    float y = area.Top + 66;
                    string date = LanguageService.FormatDate(
                        DateTime.Today);
                    g.DrawString(
                        $"{LanguageService.T("Date")}: {date}   " +
                        $"{LanguageService.T("Rows")}: {rows.Count}",
                        smallFont, muted,
                        new RectangleF(area.Left, y, area.Width, 18),
                        rtl ? right : left);
                    y += 26;

                    float colWidth =
                        (float)area.Width / Math.Max(1, headers.Count);
                    float rowHeight = 26;

                    // Table header.
                    g.FillRectangle(
                        new SolidBrush(Color.FromArgb(30, 41, 59)),
                        area.Left, y, area.Width, rowHeight);

                    for (int c = 0; c < headers.Count; c++)
                    {
                        g.DrawString(
                            headers[c], headFont, white,
                            new RectangleF(
                                area.Left + c * colWidth + 6, y,
                                colWidth - 12, rowHeight),
                            rtl ? right : left);
                    }

                    y += rowHeight;

                    // Rows until the page fills.
                    while (nextRow < rows.Count &&
                           y + rowHeight <= area.Bottom - 30)
                    {
                        if (nextRow % 2 == 1)
                            g.FillRectangle(
                                stripe, area.Left, y,
                                area.Width, rowHeight);

                        for (int c = 0; c < headers.Count; c++)
                        {
                            g.DrawString(
                                rows[nextRow][c], cellFont, ink,
                                new RectangleF(
                                    area.Left + c * colWidth + 6, y,
                                    colWidth - 12, rowHeight),
                                rtl ? right : left);
                        }

                        g.DrawLine(
                            linePen, area.Left, y + rowHeight,
                            area.Right, y + rowHeight);
                        y += rowHeight;
                        nextRow++;
                    }

                    // Footer with page number.
                    g.DrawString(
                        $"{LanguageService.T("Page")} {page}",
                        smallFont, muted,
                        new RectangleF(
                            area.Left, area.Bottom - 22,
                            area.Width, 18),
                        center);

                    e.HasMorePages = nextRow < rows.Count;
                };

                using var preview = new PrintPreviewDialog
                {
                    Document = document,
                    Width = 1000,
                    Height = 750,
                    StartPosition = FormStartPosition.CenterParent
                };

                LanguageService.Apply(preview);
                preview.ShowDialog(owner);
            }
            catch (Exception ex)
            {
                Program.LogException(ex, "Print report");
                LocalizedMessageBox.Show(
                    "Printing failed. Check the Logs folder.",
                    "AssetTracker",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
            }
        }
    }
}
