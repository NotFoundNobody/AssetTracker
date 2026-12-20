using Core.DTO;
using UI.Localization;
using Core.Interfaces;
using Core.Models;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace UI.Views
{
    // Summary reports, transaction history, and CSV export.
    public class ReportsView : UserControl
    {
        private readonly IReportService _reportService;
        private readonly IEquipmentService _equipmentService;
        private readonly DataGridView _grid;
        private readonly ComboBox _reportCombo;
        private readonly DateTimePicker _fromPicker;
        private readonly DateTimePicker _toPicker;
        private readonly Label _statusLabel;
        private readonly Panel _chartPanel;
        private List<ReportRowDto> _chartData = new();

        public ReportsView()
        {
            _reportService = Program.ServiceProvider!
                .GetRequiredService<IReportService>();

            _equipmentService = Program.ServiceProvider!
                .GetRequiredService<IEquipmentService>();

            Dock = DockStyle.Fill;
            BackColor = Color.FromArgb(245, 247, 250);
            Padding = new Padding(24);

            var title = new Label
            {
                Text = "Reports",
                Font = new Font(AppFont.Name, 22, FontStyle.Bold),
                ForeColor = Color.FromArgb(45, 55, 72),
                Dock = DockStyle.Top,
                Height = 52
            };

            var toolbar = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 104,
                WrapContents = true
            };

            _reportCombo = new ComboBox
            {
                Width = 230,
                Height = 34,
                Font = new Font(AppFont.Name, 11),
                DropDownStyle = ComboBoxStyle.DropDownList
            };

            _reportCombo.Items.AddRange(new object[]
            {
                "Equipment by Status",
                "Equipment by Type",
                "Assets by Holder",
                "Open Assignments",
                "Transaction History",
                "Person Assets",
                "Equipment History",
                "Full Inventory",
                "Warehouse Assets",
                "Assets Without Holder",
                "Deliveries In Range",
                "Returns In Range",
                "Transfers In Range",
                "Broken Assets",
                "Awaiting Repair",
                "Out Of Service",
                "Missing Assets",
                "Scrapped Assets",
                "Awaiting Scrap",
                "Incomplete Info"
            });

            _reportCombo.SelectedIndex = 0;

            _fromPicker = new DateTimePicker
            {
                Width = 140,
                Font = new Font(AppFont.Name, 11),
                Value = DateTime.Today.AddMonths(-1)
            };

            _toPicker = new DateTimePicker
            {
                Width = 140,
                Font = new Font(AppFont.Name, 11),
                Value = DateTime.Today
            };

            var runButton = CreateButton(
                "Run Report", Color.FromArgb(55, 100, 190));
            var exportButton = CreateButton(
                "Export CSV", Color.FromArgb(39, 174, 96));
            var excelButton = CreateButton(
                "Export Excel", Color.FromArgb(28, 130, 76));
            var printButton = CreateButton(
                "Print", Color.FromArgb(37, 99, 235));

            runButton.Visible =
                CurrentUserContext.Has("Report.View");
            exportButton.Visible =
                CurrentUserContext.Has("Report.Export");
            excelButton.Visible =
                CurrentUserContext.Has("Report.Export");
            printButton.Visible =
                CurrentUserContext.Has("Report.View");

            runButton.Click += async (_, _) => await RunReportAsync();
            exportButton.Click += (_, _) => ExportCsv();
            excelButton.Click += (_, _) => ExportExcel();
            printButton.Click += (_, _) => ReportPrinter.Print(
                FindForm()!, _reportCombo.Text, _grid);

            var searchBox = new TextBox
            {
                Width = 180,
                Height = 34,
                Font = new Font(AppFont.Name, 11),
                PlaceholderText = "Search in report...",
                Margin = new Padding(12, 0, 0, 0)
            };

            // Live filter: print and export use what stays visible.
            searchBox.TextChanged += (_, _) =>
            {
                string term = searchBox.Text.Trim();

                // The current row cannot be hidden; release it first.
                _grid.CurrentCell = null;

                foreach (DataGridViewRow row in _grid.Rows)
                {
                    if (row.IsNewRow)
                        continue;

                    bool match = term.Length == 0;
                    foreach (DataGridViewCell cell in row.Cells)
                    {
                        if ((cell.Value?.ToString() ?? string.Empty)
                            .Contains(
                                term,
                                StringComparison.OrdinalIgnoreCase))
                        {
                            match = true;
                            break;
                        }
                    }

                    row.Visible = match;
                }
            };

            toolbar.Controls.AddRange(new Control[]
            {
                _reportCombo,
                searchBox,
                new Label
                {
                    Text = "From",
                    AutoSize = true,
                    Font = new Font(AppFont.Name, 10),
                    Margin = new Padding(12, 8, 4, 0)
                },
                _fromPicker,
                new Label
                {
                    Text = "To",
                    AutoSize = true,
                    Font = new Font(AppFont.Name, 10),
                    Margin = new Padding(12, 8, 4, 0)
                },
                _toPicker,
                runButton,
                exportButton,
                excelButton,
                printButton
            });

            _chartPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 230,
                BackColor = Color.White,
                Margin = new Padding(0, 0, 0, 12)
            };

            _chartPanel.Paint += (_, e) => DrawChart(e.Graphics);
            _chartPanel.Resize += (_, _) => _chartPanel.Invalidate();

            _grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.None,
                AllowUserToAddRows = false,
                ReadOnly = true,
                RowHeadersVisible = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                Font = new Font(AppFont.Name, 10)
            };

            _statusLabel = new Label
            {
                Text = "Pick a report and run it.",
                Font = new Font(AppFont.Name, 9),
                ForeColor = Color.Gray,
                Dock = DockStyle.Bottom,
                Height = 28
            };

            Controls.Add(_grid);
            Controls.Add(_chartPanel);
            Controls.Add(_statusLabel);
            Controls.Add(toolbar);
            Controls.Add(title);

            Load += async (_, _) => await RunReportAsync();
        }

        private Button CreateButton(string text, Color color)
        {
            return new Button
            {
                Text = text,
                Width = 120,
                Height = 34,
                Margin = new Padding(12, 0, 0, 0),
                FlatStyle = FlatStyle.Flat,
                BackColor = color,
                ForeColor = Color.White,
                Font = new Font(AppFont.Name, 9, FontStyle.Bold),
                Cursor = Cursors.Hand,
                UseVisualStyleBackColor = false
            };
        }

        private async Task RunReportAsync()
        {
            try
            {
                _statusLabel.Text = LanguageService.T("Running report...");
                _grid.DataSource = null;

                switch (_reportCombo.SelectedIndex)
                {
                    case 0:
                        _chartData = await _reportService
                            .GetStatusSummaryAsync();
                        _grid.DataSource = _chartData;
                        break;

                    case 1:
                        _chartData = await _reportService
                            .GetTypeSummaryAsync();
                        _grid.DataSource = _chartData;
                        break;

                    case 2:
                        _chartData = await _reportService
                            .GetHolderSummaryAsync();
                        _grid.DataSource = _chartData;
                        break;

                    case 3:
                        var equipment = await _equipmentService
                            .GetEquipmentListAsync();

                        _chartData = equipment
                            .Where(e => e.HolderPersonID != null)
                            .GroupBy(e => e.HolderName)
                            .Select(g => new ReportRowDto
                            {
                                Name = g.Key,
                                Detail = "Open assignments",
                                Count = g.Count()
                            })
                            .OrderByDescending(r => r.Count)
                            .ToList();

                        _grid.DataSource = equipment
                            .Where(e => e.HolderPersonID != null)
                            .Select(e => new
                            {
                                e.EquipmentAssetNumber,
                                e.Name,
                                e.TypeName,
                                e.HolderName,
                                AssignedAt = e.AssignedAt == null
                                    ? string.Empty
                                    : LanguageService.FormatDate(
                                        e.AssignedAt.Value)
                            })
                            .ToList();
                        break;

                    case 5:
                        var personAssets = await _equipmentService
                            .GetEquipmentListAsync();

                        _chartData = personAssets
                            .Where(e => e.HolderPersonID != null)
                            .GroupBy(e => e.HolderName)
                            .Select(g => new ReportRowDto
                            {
                                Name = g.Key,
                                Detail = "Person Assets",
                                Count = g.Count()
                            })
                            .OrderByDescending(r => r.Count)
                            .ToList();

                        _grid.DataSource = personAssets
                            .Where(e => e.HolderPersonID != null)
                            .OrderBy(e => e.HolderName)
                            .Select(e => new
                            {
                                Holder = e.HolderName,
                                e.EquipmentAssetNumber,
                                Equipment = e.Name,
                                Type = e.TypeName,
                                Status = e.StatusName,
                                AssignedAt = e.AssignedAt == null
                                    ? string.Empty
                                    : LanguageService.FormatDate(
                                        e.AssignedAt.Value)
                            })
                            .ToList();
                        break;

                    case 6:
                        var equipmentHistory = await _reportService
                            .GetHistoryAsync(
                                _fromPicker.Value, _toPicker.Value);

                        _chartData = equipmentHistory
                            .GroupBy(t => t.EquipmentName)
                            .Select(g => new ReportRowDto
                            {
                                Name = g.Key,
                                Detail = "Equipment History",
                                Count = g.Count()
                            })
                            .OrderByDescending(r => r.Count)
                            .ToList();

                        _grid.DataSource = equipmentHistory
                            .OrderBy(t => t.EquipmentName)
                            .ThenBy(t => t.DateCreate)
                            .Select(t => new
                            {
                                Equipment = t.EquipmentName,
                                Person = t.PersonName,
                                Mode = LanguageService.T(t.ModeName),
                                Date = LanguageService.FormatDate(
                                    t.DateCreate),
                                t.Description
                            })
                            .ToList();
                        break;

                    case 7:
                        var inventory = await _equipmentService
                            .GetEquipmentListAsync();

                        _chartData = inventory
                            .GroupBy(e => e.StatusName)
                            .Select(g => new ReportRowDto
                            {
                                Name = g.Key,
                                Detail = "Full Inventory",
                                Count = g.Count()
                            })
                            .OrderByDescending(r => r.Count)
                            .ToList();

                        _grid.DataSource = inventory
                            .OrderBy(e => e.EquipmentAssetNumber)
                            .Select(e => new
                            {
                                e.EquipmentAssetNumber,
                                Equipment = e.Name,
                                Type = e.TypeName,
                                Status = e.StatusName,
                                Holder = e.HolderName,
                                AssignedAt = e.AssignedAt == null
                                    ? string.Empty
                                    : LanguageService.FormatDate(
                                        e.AssignedAt.Value)
                            })
                            .ToList();
                        break;

                    case 8:
                    case 9:
                    case 13:
                    case 14:
                    case 15:
                    case 16:
                    case 17:
                    case 18:
                        var filteredAssets = await _equipmentService
                            .GetEquipmentListAsync();

                        var selected = _reportCombo.SelectedIndex switch
                        {
                            8 => filteredAssets.Where(e =>
                                e.HolderPersonID == null),
                            9 => filteredAssets.Where(e =>
                                e.HolderPersonID == null),
                            13 => filteredAssets.Where(e =>
                                e.StatusName.Contains("آسیب") ||
                                e.StatusName.Contains("خراب")),
                            14 => filteredAssets.Where(e =>
                                e.StatusName.Contains("تعمیر")),
                            15 => filteredAssets.Where(e =>
                                e.StatusName.Contains("رده خارج")),
                            16 => filteredAssets.Where(e =>
                                e.StatusName.Contains("گم") ||
                                e.StatusName.Contains("مفقود")),
                            17 => filteredAssets.Where(e =>
                                e.StatusName.Contains("امحا شده")),
                            _ => filteredAssets.Where(e =>
                                e.StatusName.Contains("انتظار امحا"))
                        };

                        var selectedList = selected.ToList();

                        _chartData = selectedList
                            .GroupBy(e => e.StatusName)
                            .Select(g => new ReportRowDto
                            {
                                Name = g.Key,
                                Detail = _reportCombo.Text,
                                Count = g.Count()
                            })
                            .ToList();

                        _grid.DataSource = selectedList
                            .OrderBy(e => e.EquipmentAssetNumber)
                            .Select(e => new
                            {
                                e.EquipmentAssetNumber,
                                Equipment = e.Name,
                                Type = e.TypeName,
                                Status = e.StatusName,
                                Holder = e.HolderName,
                                AssignedAt = e.AssignedAt == null
                                    ? string.Empty
                                    : LanguageService.FormatDate(
                                        e.AssignedAt.Value)
                            })
                            .ToList();
                        break;

                    case 10:
                    case 11:
                    case 12:
                        var ranged = await _reportService.GetHistoryAsync(
                            _fromPicker.Value, _toPicker.Value);

                        string modeName = _reportCombo.SelectedIndex switch
                        {
                            10 => "Assign",
                            11 => "Return",
                            _ => "Transfer"
                        };

                        var rangedList = ranged
                            .Where(t => t.ModeName == modeName ||
                                        t.ModeName.Contains(modeName))
                            .ToList();

                        _chartData = rangedList
                            .GroupBy(t => t.PersonName)
                            .Select(g => new ReportRowDto
                            {
                                Name = g.Key,
                                Detail = _reportCombo.Text,
                                Count = g.Count()
                            })
                            .OrderByDescending(r => r.Count)
                            .ToList();

                        _grid.DataSource = rangedList
                            .OrderBy(t => t.DateCreate)
                            .Select(t => new
                            {
                                Equipment = t.EquipmentName,
                                Person = t.PersonName,
                                Mode = LanguageService.T(t.ModeName),
                                Date = LanguageService.FormatDate(
                                    t.DateCreate),
                                t.Description
                            })
                            .ToList();
                        break;

                    case 19:
                        var incomplete = await _equipmentService
                            .GetEquipmentListAsync();

                        var incompleteList = incomplete
                            .Where(e =>
                                string.IsNullOrWhiteSpace(e.Description) ||
                                string.IsNullOrWhiteSpace(e.TypeName) ||
                                string.IsNullOrWhiteSpace(e.StatusName))
                            .ToList();

                        _chartData = incompleteList
                            .GroupBy(e => e.TypeName)
                            .Select(g => new ReportRowDto
                            {
                                Name = g.Key,
                                Detail = "Incomplete Info",
                                Count = g.Count()
                            })
                            .ToList();

                        _grid.DataSource = incompleteList
                            .Select(e => new
                            {
                                e.EquipmentAssetNumber,
                                Equipment = e.Name,
                                Type = e.TypeName,
                                Status = e.StatusName,
                                e.Description
                            })
                            .ToList();
                        break;

                    default:
                        var history = await _reportService
                            .GetHistoryAsync(
                                _fromPicker.Value, _toPicker.Value);

                        _chartData = history
                            .GroupBy(t => t.ModeName)
                            .Select(g => new ReportRowDto
                            {
                                Name = g.Key,
                                Detail = "Transactions",
                                Count = g.Count()
                            })
                            .OrderByDescending(r => r.Count)
                            .ToList();

                        _grid.DataSource = history
                            .Select(t => new
                            {
                                ModeName = LanguageService.T(t.ModeName),
                                t.EquipmentName,
                                t.PersonName,
                                t.Description,
                                Date = LanguageService.FormatDate(
                                    t.DateCreate)
                            })
                            .ToList();
                        break;
                }

                // Detail is a fixed app text, not database data.
                foreach (var row in _chartData)
                    row.Detail = LanguageService.T(row.Detail);

                // Row number first, always.
                if (!_grid.Columns.Contains("Row"))
                {
                    _grid.Columns.Insert(0,
                        new DataGridViewTextBoxColumn
                        {
                            Name = "Row",
                            HeaderText = "Row",
                            Width = 55,
                            ReadOnly = true
                        });
                }

                int rowNumber = 1;

                foreach (DataGridViewRow gridRow in _grid.Rows)
                    gridRow.Cells["Row"].Value = rowNumber++;

                LanguageService.Apply(this);
                _chartPanel.Invalidate();

                _statusLabel.Text =
                    LanguageService.T($"Report ready. Rows: {_grid.Rows.Count}");
            }
            catch (Exception ex)
            {
                Program.LogException(ex, "Run report");
                _statusLabel.Text = LanguageService.T("Report failed. Check the Logs folder.");
            }
        }

        private void DrawChart(Graphics graphics)
        {
            try
            {
                graphics.SmoothingMode = SmoothingMode.AntiAlias;

                using var titleFont =
                    new Font(AppFont.Name, 11F, FontStyle.Bold);
                using var labelFont = new Font(AppFont.Name, 9F);
                using var valueFont =
                    new Font(AppFont.Name, 9F, FontStyle.Bold);
                using var inkBrush =
                    new SolidBrush(Color.FromArgb(45, 55, 72));
                using var mutedBrush =
                    new SolidBrush(Color.FromArgb(124, 135, 153));

                bool rtl = LanguageService.IsRightToLeft;
                string chartTitle = LanguageService.T("Chart");
                float titleX = rtl
                    ? _chartPanel.Width - 16 -
                      graphics.MeasureString(chartTitle, titleFont).Width
                    : 16;

                graphics.DrawString(
                    chartTitle, titleFont, inkBrush, titleX, 10);

                var data = _chartData.Take(8).ToList();

                if (data.Count == 0)
                {
                    graphics.DrawString(
                        LanguageService.T("No data to chart yet."),
                        labelFont, mutedBrush, 16, 48);
                    return;
                }

                Color[] colors =
                {
                    Color.FromArgb(65, 100, 232),
                    Color.FromArgb(39, 181, 147),
                    Color.FromArgb(242, 169, 70),
                    Color.FromArgb(139, 90, 210),
                    Color.FromArgb(220, 90, 90),
                    Color.FromArgb(70, 160, 220),
                    Color.FromArgb(120, 190, 90),
                    Color.FromArgb(240, 120, 170)
                };

                int max = Math.Max(1, data.Max(d => d.Count));
                float left = 16;
                float top = 46;
                float chartWidth =
                    Math.Max(100, _chartPanel.Width - 32);
                float chartHeight = _chartPanel.Height - top - 44;
                float slot = chartWidth / data.Count;
                float barWidth = Math.Min(72, slot * 0.58F);

                using var axisPen =
                    new Pen(Color.FromArgb(220, 227, 240));

                graphics.DrawLine(
                    axisPen, left, top + chartHeight,
                    left + chartWidth, top + chartHeight);

                for (int i = 0; i < data.Count; i++)
                {
                    float barHeight =
                        chartHeight * data[i].Count / max;
                    int slotIndex = rtl ? data.Count - 1 - i : i;
                    float x = left + slot * slotIndex +
                              (slot - barWidth) / 2;
                    float y = top + chartHeight - barHeight;

                    using var brush =
                        new SolidBrush(colors[i % colors.Length]);

                    graphics.FillRectangle(
                        brush, x, y, barWidth, barHeight);

                    string value = data[i].Count.ToString();
                    var valueSize = graphics.MeasureString(
                        value, valueFont);

                    graphics.DrawString(
                        value, valueFont, inkBrush,
                        x + (barWidth - valueSize.Width) / 2,
                        y - 20);

                    string name = LanguageService.T(data[i].Name);
                    string label = name.Length > 14
                        ? name.Substring(0, 13) + "..."
                        : name;

                    var labelSize = graphics.MeasureString(
                        label, labelFont);

                    graphics.DrawString(
                        label, labelFont, mutedBrush,
                        left + slot * i + (slot - labelSize.Width) / 2,
                        top + chartHeight + 6);
                }
            }
            catch (Exception ex)
            {
                Program.LogException(ex, "Draw report chart");
            }
        }

        private void ExportExcel()
        {
            try
            {
                if (_grid.Rows.Count == 0)
                {
                    LocalizedMessageBox.Show(
                        "Run a report first.",
                        "AssetTracker",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                    return;
                }

                using var dialog = new SaveFileDialog
                {
                    Filter = "Excel file (*.xlsx)|*.xlsx",
                    FileName =
                        $"report-{DateTime.Now:yyyyMMdd-HHmm}.xlsx"
                };

                if (dialog.ShowDialog(FindForm()) != DialogResult.OK)
                    return;

                ExcelExporter.ExportGrid(_grid, dialog.FileName);
                _statusLabel.Text = $"Exported to {dialog.FileName}";
            }
            catch (Exception ex)
            {
                Program.LogException(ex, "Export Excel report");
                _statusLabel.Text =
                    "Excel export failed. Check the Logs folder.";
            }
        }

        private void ExportCsv()
        {
            try
            {
                if (_grid.Rows.Count == 0)
                {
                    LocalizedMessageBox.Show(
                        "Run a report first.",
                        "AssetTracker",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                    return;
                }

                using var dialog = new SaveFileDialog
                {
                    Filter = "CSV file (*.csv)|*.csv",
                    FileName =
                        $"report-{DateTime.Now:yyyyMMdd-HHmm}.csv"
                };

                if (dialog.ShowDialog(FindForm()) != DialogResult.OK)
                    return;

                var builder = new StringBuilder();

                var columns = _grid.Columns
                    .Cast<DataGridViewColumn>()
                    .Where(c => c.Visible)
                    .OrderBy(c => c.DisplayIndex)
                    .ToList();

                builder.AppendLine(string.Join(",",
                    columns.Select(c => Escape(c.HeaderText))));

                int rowNumber = 1;

                foreach (DataGridViewRow row in _grid.Rows)
                {
                    if (!row.Visible)
                        continue;

                    builder.AppendLine(string.Join(",",
                        columns.Select(c => Escape(
                            c.Name == "Row"
                                ? (rowNumber++).ToString()
                                : row.Cells[c.Index]
                                      .FormattedValue?.ToString()
                                  ?? string.Empty))));
                }

                // UTF-8 BOM so Excel opens Persian text correctly.
                File.WriteAllText(
                    dialog.FileName,
                    builder.ToString(),
                    new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));

                _statusLabel.Text = $"Exported to {dialog.FileName}";
            }
            catch (Exception ex)
            {
                Program.LogException(ex, "Export report");
                _statusLabel.Text = LanguageService.T("Export failed. Check the Logs folder.");
            }
        }

        private static string Escape(string value)
        {
            return value.Contains(',') || value.Contains('"')
                ? "\"" + value.Replace("\"", "\"\"") + "\""
                : value;
        }
    }
}
