using Core.DTO;
using UI.Localization;
using Core.Interfaces;
using Core.Models;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace UI.Views
{
    public class EquipmentListView : UserControl
    {
        private readonly IEquipmentService _equipmentService;
        private readonly ITransactionService _transactionService;

        private readonly DataGridView _grid;
        private readonly TextBox _searchBox;
        private readonly Label _countLabel;
        private readonly Label _statusLabel;

        private readonly Button _addButton;
        private readonly Button _editButton;
        private readonly Button _deleteButton;
        private readonly Button _assignButton;
        private readonly Button _returnButton;
        private readonly Button _historyButton;
        private readonly Button _refreshButton;

        private List<EquipmentDto> _equipment = new();

        private readonly Color _primaryColor = Color.FromArgb(55, 100, 190);
        private readonly Color _backgroundColor = Color.FromArgb(245, 247, 250);
        private readonly Color _textColor = Color.FromArgb(45, 55, 72);

        public EquipmentListView()
        {
            _equipmentService = Program.ServiceProvider!
                .GetRequiredService<IEquipmentService>();

            _transactionService = Program.ServiceProvider!
                .GetRequiredService<ITransactionService>();

            Dock = DockStyle.Fill;
            BackColor = _backgroundColor;
            Padding = new Padding(24);

            var headerPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 82
            };

            var titleLabel = new Label
            {
                Text = "Assets",
                Font = new Font(AppFont.Name, 22, FontStyle.Bold),
                ForeColor = _textColor,
                AutoSize = true,
                Location = new Point(0, 0)
            };

            var descriptionLabel = new Label
            {
                Text = "Register equipment, assign it to people, and track returns.",
                Font = new Font(AppFont.Name, 10),
                ForeColor = Color.Gray,
                AutoSize = true,
                Location = new Point(3, 43)
            };

            _countLabel = new Label
            {
                Text = "Total assets: 0",
                Font = new Font(AppFont.Name, 10, FontStyle.Bold),
                ForeColor = _primaryColor,
                AutoSize = true,
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };

            headerPanel.Controls.Add(titleLabel);
            headerPanel.Controls.Add(descriptionLabel);
            headerPanel.Controls.Add(_countLabel);

            headerPanel.Resize += (_, _) =>
            {
                _countLabel.Location = new Point(
                    headerPanel.ClientSize.Width - _countLabel.Width - 8,
                    24);
            };

            var searchPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 54
            };

            _searchBox = new TextBox
            {
                Font = new Font(AppFont.Name, 11),
                BorderStyle = BorderStyle.FixedSingle,
                Location = new Point(0, 8),
                Height = 32,
                PlaceholderText = "Search by name, asset number, type, status, or holder...",
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };

            _searchBox.TextChanged += (_, _) => ApplySearch();
            searchPanel.Controls.Add(_searchBox);

            searchPanel.Resize += (_, _) =>
            {
                _searchBox.Width =
                    Math.Max(200, searchPanel.ClientSize.Width);
            };

            var actionPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 48,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                Padding = new Padding(0, 4, 0, 4)
            };

            _addButton = CreateButton(
                "Add Asset", Color.FromArgb(39, 174, 96));
            _editButton = CreateButton("Edit", _primaryColor);
            _deleteButton = CreateButton(
                "Delete", Color.FromArgb(220, 70, 70));
            _assignButton = CreateButton(
                "Assign", Color.FromArgb(28, 165, 136));
            _returnButton = CreateButton(
                "Return", Color.FromArgb(222, 147, 56));
            _historyButton = CreateButton(
                "History", Color.FromArgb(139, 90, 210));
            _refreshButton = CreateButton(
                "Refresh", Color.FromArgb(100, 116, 139));

            actionPanel.Controls.AddRange(new Control[]
            {
                _addButton, _editButton, _deleteButton, _assignButton,
                _returnButton, _historyButton, _refreshButton
            });

            _grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.None,
                AutoGenerateColumns = false,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                ReadOnly = true,
                MultiSelect = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                RowHeadersVisible = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                EnableHeadersVisualStyles = false,
                Font = new Font(AppFont.Name, 10),
                GridColor = Color.FromArgb(230, 234, 240)
            };

            _grid.ColumnHeadersDefaultCellStyle.BackColor =
                Color.FromArgb(235, 240, 248);
            _grid.ColumnHeadersDefaultCellStyle.ForeColor = _textColor;
            _grid.ColumnHeadersDefaultCellStyle.Font =
                new Font(AppFont.Name, 10, FontStyle.Bold);
            _grid.ColumnHeadersDefaultCellStyle.Padding = new Padding(8);
            _grid.ColumnHeadersHeight = 44;
            _grid.DefaultCellStyle.Padding = new Padding(8);
            _grid.DefaultCellStyle.SelectionBackColor =
                Color.FromArgb(220, 232, 252);
            _grid.DefaultCellStyle.SelectionForeColor = _textColor;
            _grid.RowTemplate.Height = 42;

            AddColumn("EquipmentAssetNumber", "Asset Number",
                nameof(EquipmentDto.EquipmentAssetNumber));
            AddColumn("Name", "Name", nameof(EquipmentDto.Name));
            AddColumn("TypeName", "Type", nameof(EquipmentDto.TypeName));
            AddColumn("StatusName", "Status",
                nameof(EquipmentDto.StatusName));
            AddColumn("HolderName", "Current Holder",
                nameof(EquipmentDto.HolderName));
            AddColumn("Condition", "Condition",
                nameof(EquipmentDto.Condition));

            _statusLabel = new Label
            {
                Text = "Ready",
                Font = new Font(AppFont.Name, 9),
                ForeColor = Color.Gray,
                Height = 28,
                Dock = DockStyle.Bottom,
                TextAlign = ContentAlignment.MiddleLeft
            };

            var gridPanel = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(0, 8, 0, 0),
                BackColor = Color.White
            };

            gridPanel.Controls.Add(_grid);

            Controls.Add(gridPanel);
            Controls.Add(_statusLabel);
            Controls.Add(actionPanel);
            Controls.Add(searchPanel);
            Controls.Add(headerPanel);

            _addButton.Click += async (_, _) => await AddAsync();
            _editButton.Click += async (_, _) => await EditAsync();
            _deleteButton.Click += async (_, _) => await DeleteAsync();
            _assignButton.Click += async (_, _) => await AssignAsync();
            _returnButton.Click += async (_, _) => await ReturnAsync();
            _historyButton.Click += async (_, _) => await HistoryAsync();
            _refreshButton.Click += async (_, _) => await LoadDataAsync();

            _grid.CellDoubleClick += async (_, e) =>
            {
                if (e.RowIndex >= 0 &&
                    CurrentUserContext.Has("Equipment.Edit"))
                {
                    await EditAsync();
                }
            };

            _grid.SelectionChanged += (_, _) => UpdateActionButtons();

            Load += async (_, _) => await LoadDataAsync();

            UpdateActionButtons();
        }

        private void AddColumn(string name, string header, string property)
        {
            _grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = name,
                HeaderText = header,
                DataPropertyName = property
            });
        }

        private Button CreateButton(string text, Color color)
        {
            return new Button
            {
                Text = text,
                Width = 105,
                Height = 34,
                Margin = new Padding(0, 0, 10, 0),
                FlatStyle = FlatStyle.Flat,
                BackColor = color,
                ForeColor = Color.White,
                Font = new Font(AppFont.Name, 9, FontStyle.Bold),
                Cursor = Cursors.Hand,
                UseVisualStyleBackColor = false
            };
        }

        private async Task LoadDataAsync()
        {
            try
            {
                SetBusy(true, "Loading assets...");

                _equipment =
                    await _equipmentService.GetEquipmentListAsync();

                ApplySearch();
                _statusLabel.Text = LanguageService.T("Assets loaded.");
            }
            catch (Exception ex)
            {
                Program.LogException(ex, "Load assets");
                _statusLabel.Text = LanguageService.T("Failed to load assets.");

                LocalizedMessageBox.Show(
                    "Could not load assets. Check the Logs folder.",
                    "Load Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                SetBusy(false, _statusLabel.Text);
            }
        }

        private void ApplySearch()
        {
            string keyword = _searchBox.Text.Trim();

            IEnumerable<EquipmentDto> filtered = _equipment;

            if (!string.IsNullOrWhiteSpace(keyword))
            {
                filtered = _equipment.Where(e =>
                    e.Name.Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                    e.EquipmentAssetNumber.ToString().Contains(keyword) ||
                    e.TypeName.Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                    e.StatusName.Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                    e.HolderName.Contains(keyword, StringComparison.OrdinalIgnoreCase));
            }

            _grid.DataSource = null;
            _grid.DataSource = filtered.ToList();
            LanguageService.Apply(this);

            _countLabel.Text = $"Total assets: {_equipment.Count}";
            UpdateActionButtons();
        }

        private EquipmentDto? GetSelected()
        {
            return _grid.CurrentRow?.DataBoundItem as EquipmentDto;
        }

        private async Task AddAsync()
        {
            try
            {
                using var form = CreateDialog("Add Asset", 650, 620);
                form.Controls.Add(new EquipmentView(_equipmentService)
                {
                    Dock = DockStyle.Fill
                });

                LanguageService.Apply(form);

                form.ShowDialog(FindForm());
                await LoadDataAsync();
            }
            catch (Exception ex)
            {
                Program.LogException(ex, "Add asset dialog");
            }
        }

        private async Task EditAsync()
        {
            try
            {
                var equipment = GetSelected();

                if (equipment == null)
                {
                    ShowInfo("Please select an asset to edit.");
                    return;
                }

                using var form = CreateDialog("Edit Asset", 650, 620);
                form.Controls.Add(
                    new EquipmentView(_equipmentService, equipment)
                    {
                        Dock = DockStyle.Fill
                    });

                LanguageService.Apply(form);

                form.ShowDialog(FindForm());
                await LoadDataAsync();
            }
            catch (Exception ex)
            {
                Program.LogException(ex, "Edit asset dialog");
            }
        }

        private async Task DeleteAsync()
        {
            try
            {
                var equipment = GetSelected();

                if (equipment == null)
                {
                    ShowInfo("Please select an asset to delete.");
                    return;
                }

                var answer = LocalizedMessageBox.Show(
                    $"Delete {equipment.Name}?",
                    "Confirm Deletion",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning);

                if (answer != DialogResult.Yes)
                    return;

                var result = await _equipmentService
                    .DeleteEquipmentAsync(equipment.EquipmentID);

                ShowResult(result, "Asset deleted.");
                await LoadDataAsync();
            }
            catch (Exception ex)
            {
                Program.LogException(ex, "Delete asset");
                ShowError("Could not delete the asset.");
            }
        }

        private async Task AssignAsync()
        {
            try
            {
                var equipment = GetSelected();

                if (equipment == null)
                {
                    ShowInfo("Please select an asset to assign.");
                    return;
                }

                var people = await _equipmentService.GetPeopleAsync();

                if (people.Count == 0)
                {
                    ShowInfo("Add a person first, then assign equipment.");
                    return;
                }

                using var form = CreateDialog(
                    $"Assign {equipment.Name}", 520, 430);

                var personCombo = new ComboBox
                {
                    Dock = DockStyle.Top,
                    Height = 34,
                    Font = new Font(AppFont.Name, 11),
                    DropDownStyle = ComboBoxStyle.DropDownList,
                    DataSource = people
                        .Select(p => new PersonItem(p))
                        .ToList()
                };

                var conditionCombo = new ComboBox
                {
                    Dock = DockStyle.Top,
                    Height = 34,
                    Font = new Font(AppFont.Name, 11),
                    DropDownStyle = ComboBoxStyle.DropDownList
                };
                conditionCombo.Items.AddRange(new object[]
                {
                    "Healthy", "Damaged", "Needs Repair",
                    "Worn", "Incomplete"
                });
                conditionCombo.SelectedIndex = 0;

                var descriptionBox = new TextBox
                {
                    Dock = DockStyle.Top,
                    Height = 70,
                    Multiline = true,
                    Font = new Font(AppFont.Name, 11),
                    PlaceholderText = "Note (optional)"
                };

                var assignButton = CreateButton(
                    "Assign", Color.FromArgb(28, 165, 136));
                assignButton.Dock = DockStyle.Bottom;
                assignButton.Height = 40;

                var printButton = CreateButton(
                    "Print Handover Form",
                    Color.FromArgb(37, 78, 160));
                printButton.Dock = DockStyle.Bottom;
                printButton.Height = 40;

                printButton.Click += (_, _) =>
                {
                    try
                    {
                        if (personCombo.SelectedItem is not PersonItem item)
                        {
                            ShowInfo("Please select a person.");
                            return;
                        }

                        var asset = new EquipmentDto
                        {
                            EquipmentAssetNumber =
                                equipment.EquipmentAssetNumber,
                            Name = equipment.Name,
                            TypeName = equipment.TypeName,
                            StatusName = equipment.StatusName,
                            AssignedAt = DateTime.Now
                        };

                        HandoverPrinter.Print(
                            form, item.Person,
                            new List<EquipmentDto> { asset },
                            descriptionBox.Text,
                            LanguageService.T(
                                conditionCombo.Text));
                    }
                    catch (Exception ex)
                    {
                        Program.LogException(ex, "Print handover");
                        ShowError(
                            "Could not print the handover form.");
                    }
                };

                var panel = new Panel
                {
                    Dock = DockStyle.Fill,
                    Padding = new Padding(24),
                    BackColor = _backgroundColor
                };

                panel.Controls.Add(assignButton);
                panel.Controls.Add(printButton);
                panel.Controls.Add(descriptionBox);
                panel.Controls.Add(new Label
                {
                    Text = "Condition",
                    Dock = DockStyle.Top,
                    Height = 24,
                    Font = new Font(AppFont.Name, 9, FontStyle.Bold)
                });
                panel.Controls.Add(conditionCombo);
                panel.Controls.Add(new Label
                {
                    Text = "Note",
                    Dock = DockStyle.Top,
                    Height = 24,
                    Font = new Font(AppFont.Name, 9, FontStyle.Bold)
                });
                panel.Controls.Add(personCombo);
                panel.Controls.Add(new Label
                {
                    Text = "Assign to",
                    Dock = DockStyle.Top,
                    Height = 24,
                    Font = new Font(AppFont.Name, 9, FontStyle.Bold)
                });

                form.Controls.Add(panel);

                assignButton.Click += async (_, _) =>
                {
                    try
                    {
                        if (personCombo.SelectedItem is not PersonItem item ||
                            item.Person.PersonID == null)
                        {
                            ShowInfo("Please select a person.");
                            return;
                        }

                        assignButton.Enabled = false;

                        var result = await _transactionService.AssignAsync(
                            equipment.EquipmentID,
                            item.Person.PersonID.Value,
                            descriptionBox.Text +
                            " | " + LanguageService.T("Condition") +
                            ": " + LanguageService.T(
                                conditionCombo.Text));

                        if (!result.Success)
                        {
                            ShowError(result.Error ?? "Assign failed.");
                            assignButton.Enabled = true;
                            return;
                        }

                        form.Close();
                    }
                    catch (Exception ex)
                    {
                        Program.LogException(ex, "Assign asset");
                        ShowError("Could not assign the asset.");
                        assignButton.Enabled = true;
                    }
                };

                LanguageService.Apply(form);

                form.ShowDialog(FindForm());
                await LoadDataAsync();
            }
            catch (Exception ex)
            {
                Program.LogException(ex, "Assign asset dialog");
                ShowError("Could not open the assign dialog.");
            }
        }

        private async Task ReturnAsync()
        {
            try
            {
                var equipment = GetSelected();

                if (equipment == null)
                {
                    ShowInfo("Please select an asset to return.");
                    return;
                }

                using var form = CreateDialog(
                    $"Return {equipment.Name}", 520, 430);

                var conditionCombo = new ComboBox
                {
                    Dock = DockStyle.Top,
                    Height = 34,
                    Font = new Font(AppFont.Name, 11),
                    DropDownStyle = ComboBoxStyle.DropDownList
                };
                conditionCombo.Items.AddRange(new object[]
                {
                    "Healthy", "Damaged", "Needs Repair",
                    "Worn", "Incomplete"
                });
                conditionCombo.SelectedIndex = 0;

                var descriptionBox = new TextBox
                {
                    Dock = DockStyle.Top,
                    Height = 70,
                    Multiline = true,
                    Font = new Font(AppFont.Name, 11),
                    PlaceholderText = "Note (optional)"
                };

                var printReturnButton = CreateButton(
                    "Print Return Form",
                    Color.FromArgb(70, 110, 190));
                printReturnButton.Dock = DockStyle.Bottom;
                printReturnButton.Height = 40;
                printReturnButton.Click += (_, _) =>
                {
                    try
                    {
                        var holder = new PersonDto
                        {
                            FirstName = equipment.HolderName ?? string.Empty,
                            LastName = string.Empty
                        };

                        HandoverPrinter.Print(
                            form, holder,
                            new List<EquipmentDto> { equipment },
                            null,
                            LanguageService.T(conditionCombo.Text),
                            LanguageService.T(conditionCombo.Text),
                            descriptionBox.Text,
                            returnOnly: true);
                    }
                    catch (Exception ex)
                    {
                        Program.LogException(ex, "Print return form");
                    }
                };

                var returnButton = CreateButton(
                    "Return", Color.FromArgb(242, 169, 70));
                returnButton.Dock = DockStyle.Bottom;
                returnButton.Height = 40;

                var panel = new Panel
                {
                    Dock = DockStyle.Fill,
                    Padding = new Padding(24),
                    BackColor = _backgroundColor
                };

                panel.Controls.Add(returnButton);
                panel.Controls.Add(printReturnButton);
                panel.Controls.Add(descriptionBox);
                panel.Controls.Add(new Label
                {
                    Text = "Note",
                    Dock = DockStyle.Top,
                    Height = 24,
                    Font = new Font(AppFont.Name, 9, FontStyle.Bold)
                });
                panel.Controls.Add(conditionCombo);
                panel.Controls.Add(new Label
                {
                    Text = "Condition",
                    Dock = DockStyle.Top,
                    Height = 24,
                    Font = new Font(AppFont.Name, 9, FontStyle.Bold)
                });
                panel.Controls.Add(new Label
                {
                    Text = LanguageService.T(
                        $"Return from {equipment.HolderName}"),
                    Dock = DockStyle.Top,
                    Height = 28,
                    Font = new Font(AppFont.Name, 10, FontStyle.Bold)
                });

                form.Controls.Add(panel);

                returnButton.Click += async (_, _) =>
                {
                    try
                    {
                        returnButton.Enabled = false;

                        string note = descriptionBox.Text +
                            " | " + LanguageService.T("Condition") +
                            ": " + LanguageService.T(
                                conditionCombo.Text);

                        var result = await _transactionService
                            .ReturnAsync(equipment.EquipmentID, note);

                        if (!result.Success)
                        {
                            ShowError(result.Error ?? "Return failed.");
                            returnButton.Enabled = true;
                            return;
                        }

                        form.Close();
                    }
                    catch (Exception ex)
                    {
                        Program.LogException(ex, "Return asset");
                        ShowError("Could not return the asset.");
                        returnButton.Enabled = true;
                    }
                };

                LanguageService.Apply(form);
                form.ShowDialog(FindForm());
                await LoadDataAsync();
            }
            catch (Exception ex)
            {
                Program.LogException(ex, "Return asset dialog");
                ShowError("Could not return the asset.");
            }
        }

        private async Task HistoryAsync()
        {
            try
            {
                var equipment = GetSelected();

                if (equipment == null)
                {
                    ShowInfo("Please select an asset first.");
                    return;
                }

                var history = await _transactionService
                    .GetEquipmentHistoryAsync(equipment.EquipmentID);


                using var form = CreateDialog(
                    $"History - {equipment.Name}", 720, 460);

                var grid = new DataGridView
                {
                    Dock = DockStyle.Fill,
                    ReadOnly = true,
                    AllowUserToAddRows = false,
                    RowHeadersVisible = false,
                    AutoSizeColumnsMode =
                        DataGridViewAutoSizeColumnsMode.Fill,
                    DataSource = history
                };

                form.Controls.Add(grid);
                LanguageService.Apply(form);
                form.ShowDialog(FindForm());
            }
            catch (Exception ex)
            {
                Program.LogException(ex, "Asset history");
                ShowError("Could not load the history.");
            }
        }

        private Form CreateDialog(string title, int width, int height)
        {
            return new Form
            {
                Text = title,
                ClientSize = new Size(width, height),
                MinimumSize = new Size(width - 50, height - 40),
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false,
                BackColor = _backgroundColor,
                ShowInTaskbar = false
            };
        }

        private void ShowResult(Core.Models.ServiceResult result, string okText)
        {
            if (result.Success)
            {
                _statusLabel.Text = okText;
            }
            else
            {
                LocalizedMessageBox.Show(
                    result.Error ?? "Operation failed.",
                    "Operation Failed",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
            }
        }

        private static void ShowInfo(string text)
        {
            LocalizedMessageBox.Show(
                text, "AssetTracker",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }

        private static void ShowError(string text)
        {
            LocalizedMessageBox.Show(
                text + " Check the Logs folder.",
                "Error",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }

        private void UpdateActionButtons()
        {
            var selected = GetSelected();
            bool hasSelection = selected != null;
            bool isAssigned = selected?.HolderPersonID != null;

            // No permission means the button is not shown at all.
            _addButton.Visible =
                CurrentUserContext.Has("Equipment.Create");
            _editButton.Visible =
                CurrentUserContext.Has("Equipment.Edit");
            _deleteButton.Visible =
                CurrentUserContext.Has("Equipment.Delete");
            _assignButton.Visible =
                CurrentUserContext.Has("Equipment.Assign");
            _returnButton.Visible =
                CurrentUserContext.Has("Equipment.Return");

            _editButton.Enabled = hasSelection;
            _deleteButton.Enabled = hasSelection && !isAssigned;
            _assignButton.Enabled = hasSelection && !isAssigned;
            _returnButton.Enabled = hasSelection && isAssigned;
            _historyButton.Enabled = hasSelection;
        }

        private void SetBusy(bool isBusy, string status)
        {
            _addButton.Enabled = !isBusy;
            _refreshButton.Enabled = !isBusy;
            _searchBox.Enabled = !isBusy;
            _grid.Enabled = !isBusy;

            if (isBusy)
            {
                _editButton.Enabled = false;
                _deleteButton.Enabled = false;
                _assignButton.Enabled = false;
                _returnButton.Enabled = false;
                _historyButton.Enabled = false;
            }
            else
            {
                UpdateActionButtons();
            }

            _statusLabel.Text = status;
            UseWaitCursor = isBusy;
        }

        private sealed class PersonItem(PersonDto person)
        {
            public PersonDto Person { get; } = person;

            public override string ToString() =>
                $"{Person.FirstName} {Person.LastName}".Trim();
        }
    }
}
