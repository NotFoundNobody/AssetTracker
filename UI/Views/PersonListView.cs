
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
using UI.Views;

namespace UI.Views
{
    public partial class PersonListView : UserControl
    {
        private readonly IPersonService _personService;

        private readonly DataGridView _grid;
        private readonly TextBox _searchBox;
        private readonly Label _countLabel;
        private readonly Label _statusLabel;

        private readonly Button _addButton;
        private readonly Button _editButton;
        private readonly Button _deleteButton;
        private readonly Button _refreshButton;
        private readonly Button _assetsButton;
        private Button? _handoverButton;
        private Button? _batchReturnButton;
        private int _selectionCheck;

        private List<PersonDto> _person = new();

        private readonly Color _primaryColor = Color.FromArgb(55, 100, 190);
        private readonly Color _backgroundColor = Color.FromArgb(245, 247, 250);
        private readonly Color _textColor = Color.FromArgb(45, 55, 72);

        public PersonListView()
        {
            _personService = Program.ServiceProvider
                .GetRequiredService<IPersonService>();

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
                Text = "Person Management",
                Font = new Font(AppFont.Name, 22, FontStyle.Bold),
                ForeColor = _textColor,
                AutoSize = true,
                Location = new Point(0, 0)
            };

            var descriptionLabel = new Label
            {
                Text = "Manage and maintain your person records.",
                Font = new Font(AppFont.Name, 10),
                ForeColor = Color.Gray,
                AutoSize = true,
                Location = new Point(3, 43)
            };

            _countLabel = new Label
            {
                Text = "Total person: 0",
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
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };

            _searchBox.TextChanged += (_, _) => ApplySearch();

            searchPanel.Controls.Add(_searchBox);

            searchPanel.Resize += (_, _) =>
            {
                _searchBox.Width = Math.Max(200, searchPanel.ClientSize.Width);
            };

            var actionPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 96,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = true,
                Padding = new Padding(0, 4, 0, 4)
            };

            _addButton = CreateButton(
                "Add Person",
                Color.FromArgb(39, 174, 96));

            _editButton = CreateButton(
                "Edit Selected",
                _primaryColor);

            _deleteButton = CreateButton(
                "Delete Selected",
                Color.FromArgb(220, 70, 70));

            _refreshButton = CreateButton(
                "Refresh",
                Color.FromArgb(100, 116, 139));

            actionPanel.Controls.Add(_addButton);
            actionPanel.Controls.Add(_editButton);
            actionPanel.Controls.Add(_deleteButton);
            actionPanel.Controls.Add(_refreshButton);

            _assetsButton = CreateButton(
                "Assets", Color.FromArgb(28, 165, 136));
            actionPanel.Controls.Add(_assetsButton);

            var handoverButton = CreateButton(
                "Handover Form", Color.FromArgb(37, 78, 160));
            handoverButton.Width = 150;
            handoverButton.Click += async (_, _) =>
                await PrintHandoverAsync();
            _handoverButton = handoverButton;
            actionPanel.Controls.Add(handoverButton);

            var batchReturnButton = CreateButton(
                "Batch Return", Color.FromArgb(242, 169, 70));
            batchReturnButton.Width = 150;
            batchReturnButton.Click += async (_, _) =>
                await BatchReturnAsync();
            _batchReturnButton = batchReturnButton;
            actionPanel.Controls.Add(batchReturnButton);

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

            _grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "PersonID",
                HeaderText = "Person ID",
                DataPropertyName = nameof(PersonDto.PersonID),
                Visible = false
            });

            _grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "FirstName",
                HeaderText = "First Name",
                DataPropertyName = nameof(PersonDto.FirstName)
            });

            _grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "LastName",
                HeaderText = "Last Name",
                DataPropertyName = nameof(PersonDto.LastName)
            });

            _grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "NationalCode",
                HeaderText = "National Code",
                DataPropertyName = nameof(PersonDto.NationaleCode)
            });

            _grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "CellPhone",
                HeaderText = "Phone Number",
                DataPropertyName = nameof(PersonDto.CellPhone)
            });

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

            _addButton.Click += async (_, _) => await AddPersonAsync();
            _editButton.Click += async (_, _) => await EditSelectedPersonAsync();
            _deleteButton.Click += async (_, _) => await DeleteSelectedPersonAsync();
            _refreshButton.Click += async (_, _) => await LoadDataAsync();
            _assetsButton.Click += async (_, _) => await ShowPersonAssetsAsync();

            _grid.CellDoubleClick += async (_, e) =>
            {
                if (e.RowIndex >= 0 &&
                    CurrentUserContext.Has("Person.Edit"))
                {
                    await EditSelectedPersonAsync();
                }
            };

            _grid.SelectionChanged += (_, _) => UpdateActionButtons();

            Load += async (_, _) => await LoadDataAsync();

            UpdateActionButtons();
        }

        private async Task ShowPersonAssetsAsync()
        {
            try
            {
                var person = GetSelectedPerson();

                if (person == null)
                {
                    LocalizedMessageBox.Show(
                        "Please select a person first.",
                        "AssetTracker",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                    return;
                }

                var equipmentService = Program.ServiceProvider!
                    .GetRequiredService<Core.Interfaces.IEquipmentService>();

                var equipment = await equipmentService
                    .GetEquipmentListAsync();

                var held = equipment
                    .Where(e => e.HolderPersonID == person.PersonID)
                    .ToList();

                using var form = new Form
                {
                    Text = $"Assets held by {person.FirstName} {person.LastName}",
                    ClientSize = new Size(760, 420),
                    StartPosition = FormStartPosition.CenterParent,
                    ShowInTaskbar = false
                };

                var grid = new DataGridView
                {
                    Dock = DockStyle.Fill,
                    ReadOnly = true,
                    AllowUserToAddRows = false,
                    RowHeadersVisible = false,
                    AutoSizeColumnsMode =
                        DataGridViewAutoSizeColumnsMode.Fill,
                    DataSource = held
                };

                form.Controls.Add(grid);
                LanguageService.Apply(form);
                form.ShowDialog(FindForm());
            }
            catch (Exception ex)
            {
                Program.LogException(ex, "Person assets");
            }
        }

        private async Task PrintHandoverAsync()
        {
            try
            {
                var person = GetSelectedPerson();

                if (person == null)
                {
                    _statusLabel.Text = LanguageService.T(
                        "Please select a person first.");
                    return;
                }

                var equipmentService = Program.ServiceProvider
                    .GetRequiredService<Core.Interfaces.IEquipmentService>();

                var equipment = await equipmentService
                    .GetEquipmentListAsync();

                var held = equipment
                    .Where(e => e.HolderPersonID == person.PersonID)
                    .OrderBy(e => e.EquipmentAssetNumber)
                    .ToList();

                HandoverPrinter.Print(FindForm(), person, held);
            }
            catch (Exception ex)
            {
                Program.LogException(ex, "Handover form");
                _statusLabel.Text = LanguageService.T(
                    "Could not print the handover form.");
            }
        }


        // Return many assets of one person in one go.
        private async Task BatchReturnAsync()
        {
            try
            {
                var person = GetSelectedPerson();

                if (person == null)
                {
                    _statusLabel.Text = LanguageService.T(
                        "Please select a person first.");
                    return;
                }

                var equipmentService = Program.ServiceProvider
                    .GetRequiredService<Core.Interfaces.IEquipmentService>();
                var transactionService = Program.ServiceProvider
                    .GetRequiredService<Core.Interfaces.ITransactionService>();

                var equipment = await equipmentService
                    .GetEquipmentListAsync();
                var held = equipment
                    .Where(e => e.HolderPersonID == person.PersonID)
                    .OrderBy(e => e.EquipmentAssetNumber)
                    .ToList();

                if (held.Count == 0)
                {
                    _statusLabel.Text = LanguageService.T(
                        "This person holds no assets.");
                    return;
                }

                using var form = new Form
                {
                    Text = LanguageService.T("Batch Return"),
                    Width = 760,
                    Height = 560,
                    StartPosition = FormStartPosition.CenterParent,
                    BackColor = _backgroundColor,
                    Font = new Font(AppFont.Name, 10)
                };

                var grid = new DataGridView
                {
                    Dock = DockStyle.Fill,
                    AllowUserToAddRows = false,
                    RowHeadersVisible = false,
                    AutoSizeColumnsMode =
                        DataGridViewAutoSizeColumnsMode.Fill,
                    BackgroundColor = Color.White
                };
                grid.Columns.Add(new DataGridViewCheckBoxColumn
                {
                    Name = "Pick", HeaderText = LanguageService.T("Return"), Width = 60
                });
                grid.Columns.Add("Code", LanguageService.T("Asset Code"));
                grid.Columns.Add("Name", LanguageService.T("Asset"));
                grid.Columns.Add("Type", LanguageService.T("Type"));
                var conditionColumn = new DataGridViewComboBoxColumn
                {
                    Name = "Condition", HeaderText = LanguageService.T("Condition")
                };
                conditionColumn.Items.AddRange(
                    LanguageService.T("Healthy"),
                    LanguageService.T("Damaged"),
                    LanguageService.T("Needs Repair"),
                    LanguageService.T("Worn"),
                    LanguageService.T("Incomplete"));
                grid.Columns.Add(conditionColumn);

                foreach (var asset in held)
                    grid.Rows.Add(true,
                        asset.EquipmentAssetNumber,
                        asset.Name, asset.TypeName,
                        LanguageService.T("Healthy"));

                var noteBox = new TextBox
                {
                    Dock = DockStyle.Bottom, Height = 36,
                    PlaceholderText = LanguageService.T("Note (optional)")
                };

                var buttons = new FlowLayoutPanel
                {
                    Dock = DockStyle.Bottom, Height = 52,
                    FlowDirection = FlowDirection.RightToLeft
                };
                var printButton = CreateButton(
                    "Print Return Form",
                    Color.FromArgb(37, 78, 160));
                var returnButton = CreateButton(
                    "Return Selected",
                    Color.FromArgb(242, 169, 70));
                buttons.Controls.Add(returnButton);
                buttons.Controls.Add(printButton);

                List<EquipmentDto> Picked()
                {
                    var list = new List<EquipmentDto>();
                    for (int i = 0; i < held.Count; i++)
                    {
                        if (grid.Rows[i].Cells["Pick"].Value
                                is true)
                        {
                            held[i].Condition =
                                grid.Rows[i].Cells["Condition"]
                                    .Value?.ToString() ??
                                LanguageService.T("Healthy");
                            list.Add(held[i]);
                        }
                    }
                    return list;
                }

                printButton.Click += (_, _) =>
                {
                    try
                    {
                        HandoverPrinter.Print(
                            form, person, Picked(), null, null,
                            null, noteBox.Text, returnOnly: true);
                    }
                    catch (Exception ex)
                    {
                        Program.LogException(ex, "Print batch return");
                    }
                };

                returnButton.Click += async (_, _) =>
                {
                    try
                    {
                        returnButton.Enabled = false;
                        int done = 0;

                        foreach (var asset in Picked())
                        {
                            string note = noteBox.Text + " | " +
                                LanguageService.T("Condition") +
                                ": " + asset.Condition;

                            var result = await transactionService
                                .ReturnAsync(asset.EquipmentID, note);

                            if (result.Success)
                                done++;
                        }

                        _statusLabel.Text = LanguageService.T(
                            $"Returned {done} assets.");
                        form.Close();
                    }
                    catch (Exception ex)
                    {
                        Program.LogException(ex, "Batch return");
                        returnButton.Enabled = true;
                    }
                };

                form.Controls.Add(grid);
                form.Controls.Add(noteBox);
                form.Controls.Add(buttons);
                LanguageService.Apply(form);
                form.ShowDialog(FindForm());
            }
            catch (Exception ex)
            {
                Program.LogException(ex, "Batch return");
            }
        }

        private Button CreateButton(string text, Color color)
        {
            return new Button
            {
                Text = text,
                Width = 135,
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
                SetBusy(true, "Loading person...");

                var result = await _personService.GetPersonList(
                    Program.UserData.Person!);

                _person = result ?? new List<PersonDto>();

                ApplySearch();

                _statusLabel.Text = LanguageService.T("person loaded successfully.");
            }
            catch (Exception ex)
            {
                _statusLabel.Text = LanguageService.T("Failed to load person.");

                LocalizedMessageBox.Show(
                    $"Unable to load person.\n\n{ex.Message}",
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

            IEnumerable<PersonDto> filteredPerson = _person;

            if (!string.IsNullOrWhiteSpace(keyword))
            {
                filteredPerson = _person.Where(person =>
                    (person.FirstName ?? string.Empty)
                        .Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                    (person.LastName ?? string.Empty)
                        .Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                    (person.NationaleCode ?? string.Empty)
                        .Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                    (person.CellPhone ?? string.Empty)
                        .Contains(keyword, StringComparison.OrdinalIgnoreCase));
            }

            _grid.DataSource = null;
            _grid.DataSource = filteredPerson.ToList();

            _countLabel.Text = $"Total person: {_person.Count}";

            UpdateActionButtons();
        }

        private PersonDto? GetSelectedPerson()
        {
            return _grid.CurrentRow?.DataBoundItem as PersonDto;
        }

        private async Task AddPersonAsync()
        {
            using var form = CreatePersonForm("Add Person");

            var view = new PersonView(_personService)
            {
                Dock = DockStyle.Fill
            };

            form.Controls.Add(view);
            LanguageService.Apply(form);
            form.ShowDialog(FindForm());

            await LoadDataAsync();
        }

        private async Task EditSelectedPersonAsync()
        {
            var person = GetSelectedPerson();

            if (person == null)
            {
                LocalizedMessageBox.Show(
                    "Please select a person to edit.",
                    "No Selection",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);

                return;
            }

            using var form = CreatePersonForm("Edit Person");

            var view = new PersonView(_personService, person)
            {
                Dock = DockStyle.Fill
            };

            form.Controls.Add(view);
            LanguageService.Apply(form);
            form.ShowDialog(FindForm());

            await LoadDataAsync();
        }

        private async Task DeleteSelectedPersonAsync()
        {
            var person = GetSelectedPerson();

            if (person == null)
            {
                LocalizedMessageBox.Show(
                    "Please select a person to delete.",
                    "No Selection",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);

                return;
            }

            string fullName = $"{person.FirstName} {person.LastName}".Trim();

            var confirmation = LocalizedMessageBox.Show(
                $"Are you sure you want to delete {fullName}?",
                "Confirm Deletion",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning);

            if (confirmation != DialogResult.Yes)
                return;

            try
            {
                SetBusy(true, "Deleting person...");

                bool success = await _personService.DeletePerson(person.PersonID);

                if (!success)
                {
                    LocalizedMessageBox.Show(
                        "This record has active related records and cannot be deleted.",
                        "Delete Failed",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);

                    return;
                }

                _statusLabel.Text = LanguageService.T("Person deleted successfully.");

                await LoadDataAsync();
            }
            catch (Exception ex)
            {
                LocalizedMessageBox.Show(
                    $"Unable to delete the person.\n\n{ex.Message}",
                    "Delete Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                SetBusy(false, _statusLabel.Text);
            }
        }

        private Form CreatePersonForm(string title)
        {
            return new Form
            {
                Text = title,
                ClientSize = new Size(650, 480),
                MinimumSize = new Size(600, 440),
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false,
                BackColor = _backgroundColor,
                ShowInTaskbar = false
            };
        }

        private void UpdateActionButtons()
        {
            bool hasSelection = GetSelectedPerson() != null;

            // No permission means the button is not shown at all.
            _addButton.Visible =
                CurrentUserContext.Has("Person.Create");
            _editButton.Visible =
                CurrentUserContext.Has("Person.Edit");
            _deleteButton.Visible =
                CurrentUserContext.Has("Person.Delete");

            _editButton.Enabled = hasSelection;
            _deleteButton.Enabled = hasSelection;

            if (_handoverButton != null)
                _handoverButton.Enabled = false;
            if (_batchReturnButton != null)
                _batchReturnButton.Enabled = false;

            var person = GetSelectedPerson();
            if (person == null)
                return;

            int check = ++_selectionCheck;
            _ = EnableWhenHoldingAsync(person.PersonID ?? Guid.Empty, check);
        }

        // Handover and batch return need held assets.
        private async Task EnableWhenHoldingAsync(
            Guid personId, int check)
        {
            try
            {
                var equipmentService = Program.ServiceProvider
                    .GetRequiredService<Core.Interfaces.IEquipmentService>();

                var equipment = await equipmentService
                    .GetEquipmentListAsync();

                if (check != _selectionCheck || IsDisposed)
                    return;

                bool holding = equipment.Any(
                    e => e.HolderPersonID == personId);

                if (_handoverButton != null)
                    _handoverButton.Enabled = holding;
                if (_batchReturnButton != null)
                    _batchReturnButton.Enabled = holding;
            }
            catch (Exception ex)
            {
                Program.LogException(ex, "Person holding check");
            }
        }

        private void SetBusy(bool isBusy, string status)
        {
            _addButton.Enabled = !isBusy;
            _editButton.Enabled = !isBusy && GetSelectedPerson() != null;
            _deleteButton.Enabled = !isBusy && GetSelectedPerson() != null;
            _refreshButton.Enabled = !isBusy;
            _searchBox.Enabled = !isBusy;
            _grid.Enabled = !isBusy;

            _statusLabel.Text = status;
            UseWaitCursor = isBusy;
        }
    }
}