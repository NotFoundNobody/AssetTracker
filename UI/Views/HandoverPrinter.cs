using Core.DTO;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Printing;
using System.Windows.Forms;
using UI.Localization;

namespace UI.Views
{
    // Commitment and handover form, ready to print and sign.
    public static class HandoverPrinter
    {
        public static void Print(
            IWin32Window owner,
            PersonDto person,
            List<EquipmentDto> assets,
            string? note = null,
            string? condition = null,
            string? returnCondition = null,
            string? returnNote = null,
            bool returnOnly = false)
        {
            try
            {
                bool fa = LanguageService.IsRightToLeft;
                int nextRow = 0;
                int page = 0;

                using var document = new PrintDocument
                {
                    DocumentName = fa
                        ? "تعهدنامه تحویل اموال"
                        : "Asset Handover Commitment"
                };

                document.DefaultPageSettings.Margins =
                    new Margins(50, 50, 50, 50);

                document.PrintPage += (_, e) =>
                {
                    page++;
                    var g = e.Graphics!;
                    var area = e.MarginBounds;
                    float y = area.Top;

                    using var titleFont = new Font(
                        AppFont.Name, 16F, FontStyle.Bold);
                    using var headFont = new Font(
                        AppFont.Name, 10F, FontStyle.Bold);
                    using var bodyFont = new Font(AppFont.Name, 10F);
                    using var smallFont = new Font(AppFont.Name, 9F);
                    using var ink = new SolidBrush(
                        Color.Black);
                    using var band = new SolidBrush(
                        Color.Black);
                    using var white = new SolidBrush(Color.White);
                    using var linePen = new Pen(
                        Color.Black);

                    var center = new StringFormat
                    {
                        Alignment = StringAlignment.Center,
                        FormatFlags = fa
                            ? StringFormatFlags.DirectionRightToLeft
                            : 0
                    };
                    var side = new StringFormat
                    {
                        // With DirectionRightToLeft, Near is
                        // the right edge in Persian.
                        Alignment = StringAlignment.Near,
                        FormatFlags = fa
                            ? StringFormatFlags.DirectionRightToLeft
                            : 0
                    };

                    if (page == 1 && !returnOnly)
                    {
                        g.FillRectangle(band, area.Left, y,
                            area.Width, 46);
                        g.DrawString(
                            fa ? "تعهدنامه تحویل اموال سازمانی"
                               : "Asset Handover Commitment",
                            titleFont, white,
                            new RectangleF(area.Left, y + 8,
                                area.Width, 32), center);
                        y += 60;

                        string date = LanguageService.FormatDate(
                            DateTime.Now);
                        string name =
                            $"{person.FirstName} {person.LastName}";

                        string intro = fa
                            ? $"اینجانب {name} با کد ملی {person.NationaleCode} " +
                              $"و شماره تماس {person.CellPhone}، اقرار می‌نمایم " +
                              $"اموال زیر را در تاریخ {date} با وضعیت درج‌شده " +
                              "تحویل گرفته‌ام و متعهد می‌شوم در حفظ و نگهداری " +
                              "آن‌ها کوشا بوده، بدون مجوز سازمان آن‌ها را به " +
                              "شخص دیگری واگذار نکنم و در صورت خسارت، مفقودی " +
                              "یا پایان همکاری، آن‌ها را عیناً مسترد نمایم."
                            : $"I, {name} (national code {person.NationaleCode}, " +
                              $"phone {person.CellPhone}), confirm that on {date} " +
                              "I received the assets below in the stated " +
                              "condition. I commit to safeguard them, not to " +
                              "hand them to anyone else without authorization, " +
                              "and to return them intact on request, on damage " +
                              "or loss reporting, or when my cooperation ends.";

                        var introRect = new RectangleF(
                            area.Left, y, area.Width, 78);
                        g.DrawString(intro, bodyFont, ink,
                            introRect, side);
                        y += 86;

                        if (!string.IsNullOrWhiteSpace(note))
                        {
                            g.DrawString(
                                (fa ? "توضیحات: " : "Note: ") + note,
                                bodyFont, ink,
                                new RectangleF(area.Left, y,
                                    area.Width, 40), side);
                            y += 44;
                        }
                    }

                    if (returnOnly)
                    {
                        g.FillRectangle(band, area.Left, y,
                            area.Width, 46);
                        g.DrawString(
                            fa ? "فرم برگشت اموال"
                               : "Asset Return Form",
                            titleFont, white,
                            new RectangleF(area.Left, y + 10,
                                area.Width, 28), center);
                        y += 62;
                    }

                    string[] headers = returnOnly
                        ? (fa
                            ? new[] { "ردیف", "کد اموال", "نام مال",
                                      "نوع", "وضعیت هنگام برگشت",
                                      "تاریخ برگشت" }
                            : new[] { "Row", "Asset Code", "Asset",
                                      "Type", "Return Condition",
                                      "Return Date" })
                        : (fa
                            ? new[] { "ردیف", "کد اموال", "نام مال",
                                      "نوع", "وضعیت هنگام تحویل",
                                      "تاریخ تحویل" }
                            : new[] { "Row", "Asset Code", "Asset",
                                      "Type", "Condition",
                                      "Handover Date" });

                    float[] widths = { 45, 95, 150, 100, 130, 140 };
                    float scale = area.Width / 660F;

                    float x = area.Left;
                    g.FillRectangle(band, area.Left, y,
                        area.Width, 28);

                    for (int i = 0; i < headers.Length; i++)
                    {
                        int col = fa ? headers.Length - 1 - i : i;
                        float w = widths[col] * scale;
                        g.DrawString(headers[col], headFont, white,
                            new RectangleF(x, y + 5, w, 20), center);
                        x += w;
                    }

                    y += 28;

                    while (nextRow < assets.Count)
                    {
                        if (y + 30 > area.Bottom - 150)
                            break;

                        var asset = assets[nextRow];
                        string[] cells =
                        {
                            (nextRow + 1).ToString(),
                            asset.EquipmentAssetNumber.ToString(),
                            asset.Name,
                            asset.TypeName,
                            condition ??
                            (string.IsNullOrWhiteSpace((returnOnly && !string.IsNullOrWhiteSpace(asset.Condition) ? asset.Condition : asset.Condition))
                                ? LanguageService.T("Healthy")
                                : (returnOnly && !string.IsNullOrWhiteSpace(asset.Condition) ? asset.Condition : asset.Condition)),
                            returnOnly
                                ? LanguageService.FormatDate(DateTime.Now)
                                : asset.AssignedAt == null
                                ? string.Empty
                                : LanguageService.FormatDate(
                                    asset.AssignedAt.Value)
                        };

                        x = area.Left;

                        for (int i = 0; i < cells.Length; i++)
                        {
                            int col = fa ? cells.Length - 1 - i : i;
                            float w = widths[col] * scale;
                            g.DrawRectangle(linePen, x, y, w, 28);
                            g.DrawString(cells[col], smallFont, ink,
                                new RectangleF(x + 3, y + 6, w - 6, 18),
                                center);
                            x += w;
                        }

                        y += 28;
                        nextRow++;
                    }

                    if (nextRow < assets.Count)
                    {
                        e.HasMorePages = true;
                        return;
                    }

                    if (!returnOnly) y += 26;
                    float boxW = (area.Width - 30) / 2F;

                    string[] signTitles = fa
                        ? new[] { "تحویل‌گیرنده", "تحویل‌دهنده" }
                        : new[] { "Receiver", "Deliverer" };

                    for (int i = 0; !returnOnly && i < 2; i++)
                    {
                        float boxX = fa
                            ? area.Right - boxW - i * (boxW + 30)
                            : area.Left + i * (boxW + 30);

                        g.DrawRectangle(linePen, boxX, y, boxW, 130);
                        g.DrawString(signTitles[i], headFont, ink,
                            new RectangleF(boxX, y + 8, boxW, 20),
                            center);
                        g.DrawString(
                            fa ? "نام و نام خانوادگی: ............"
                               : "Full name: ............",
                            bodyFont, ink,
                            new RectangleF(boxX + 10, y + 38,
                                boxW - 20, 20), side);
                        g.DrawString(
                            fa ? "امضا و اثر انگشت:"
                               : "Signature and fingerprint:",
                            bodyFont, ink,
                            new RectangleF(boxX + 10, y + 66,
                                boxW - 20, 20), side);
                        g.DrawString(
                            fa ? "تاریخ: ............"
                               : "Date: ............",
                            bodyFont, ink,
                            new RectangleF(boxX + 10, y + 102,
                                boxW - 20, 20), side);
                    }

                    // Return prints alone, lower on the sheet,
                    // so it can go on the handover sheet itself.
                    if (returnOnly)
                        y = area.Top;
                    else
                        return;
                    using var cutPen = new Pen(Color.Black)
                    {
                        DashStyle =
                            System.Drawing.Drawing2D.DashStyle.Dash
                    };
                    g.DrawLine(cutPen, area.Left, y, area.Right, y);
                    y += 14;

                    string returnText = fa
                        ? $"اینجانب {person.FirstName} {person.LastName} اموال جدول فوق را در تاریخ {LanguageService.FormatDate(DateTime.Now)} با وضعیت سلامت «{returnCondition ?? "............"}» به سازمان برگشت دادم."
                        : $"I, {person.FirstName} {person.LastName}, returned the assets above on {LanguageService.FormatDate(DateTime.Now)} in condition \"{returnCondition ?? "............"}\".";

                    var returnSize = g.MeasureString(
                        returnText, bodyFont, area.Width, side);
                    g.DrawString(returnText, bodyFont, ink,
                        new RectangleF(area.Left, y,
                            area.Width, returnSize.Height), side);
                    y += returnSize.Height + 8;

                    if (!string.IsNullOrWhiteSpace(returnNote))
                    {
                        string noteLine = (fa ? "توضیحات: " : "Note: ")
                            + returnNote;
                        var noteSize = g.MeasureString(
                            noteLine, bodyFont, area.Width, side);
                        g.DrawString(noteLine, bodyFont, ink,
                            new RectangleF(area.Left, y,
                                area.Width, noteSize.Height), side);
                        y += noteSize.Height + 8;
                    }

                    string[] returnTitles = fa
                        ? new[] { "برگشت‌دهنده", "برگشت‌گیرنده" }
                        : new[] { "Returned by", "Received by" };

                    for (int i = 0; i < 2; i++)
                    {
                        float boxX = fa
                            ? area.Right - boxW - i * (boxW + 30)
                            : area.Left + i * (boxW + 30);

                        g.DrawRectangle(linePen, boxX, y, boxW, 110);
                        g.DrawString(returnTitles[i], headFont, ink,
                            new RectangleF(boxX, y + 8, boxW, 20),
                            center);
                        g.DrawString(
                            fa ? "نام و نام خانوادگی: ............"
                               : "Full name: ............",
                            bodyFont, ink,
                            new RectangleF(boxX + 10, y + 36,
                                boxW - 20, 20), side);
                        g.DrawString(
                            fa ? "امضا و اثر انگشت:"
                               : "Signature and fingerprint:",
                            bodyFont, ink,
                            new RectangleF(boxX + 10, y + 62,
                                boxW - 20, 20), side);
                        g.DrawString(
                            fa ? "تاریخ: ............"
                               : "Date: ............",
                            bodyFont, ink,
                            new RectangleF(boxX + 10, y + 86,
                                boxW - 20, 20), side);
                    }

                    g.DrawString(
                        $"{(fa ? "صفحه" : "Page")} {page}",
                        smallFont, ink,
                        new RectangleF(area.Left, area.Bottom - 18,
                            area.Width, 18), center);

                    e.HasMorePages = false;
                };

                using var preview = new PrintPreviewDialog
                {
                    Document = document,
                    Width = 900,
                    Height = 700,
                    StartPosition = FormStartPosition.CenterParent
                };

                preview.ShowDialog(owner);
            }
            catch (Exception ex)
            {
                Program.LogException(ex, "Print handover form");
                LocalizedMessageBox.Show(
                    "Could not print the handover form.",
                    "AssetTracker",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }
    }
}
