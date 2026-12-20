using Core.DTO;
using UI.Localization;
using Core.Interfaces;
using System;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace UI.Views
{
    public class EquipmentView : UserControl
    {
        private readonly IEquipmentService _equipmentService;
        private readonly EquipmentDto? _equipment;
        private readonly bool _isEditMode;

        private TextBox _nameTextBox = null!;
        private TextBox _assetNumberTextBox = null!;
        private ComboBox _typeComboBox = null!;
        private ComboBox _statusComboBox = null!;
        private TextBox _descriptionTextBox = null!;
        private Button _saveButton = null!;
        private Button _cancelButton = null!;

        private readonly Color _backgroundColor = Color.FromArgb(245, 247, 250);
        private readonly Color _primaryColor = Color.FromArgb(55, 100, 190);
        private readonly Color _textColor = Color.FromArgb(45, 55, 72);

        public EquipmentView(
            IEquipmentService equipmentService,
            EquipmentDto? equipment = null)
        {
            _equipmentService = equipmentService
                ?? throw new ArgumentNullException(nameof(equipmentService));

            _equipment = equipment;
            _isEditMode = equipment != null;

            BuildInterface();

            Load += async (_, _) => await LoadLookupsAsync();
        }

        private void BuildInterface()
        {
            Dock = DockStyle.Fill;
            BackColor = _backgroundColor;
            Padding = new Padding(24);

            var mainPanel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3,
                BackColor = _backgroundColor
            };

            mainPanel.ColumnStyles.Add(
                new ColumnStyle(SizeType.Percent, 100));
            mainPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 55));
            mainPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            mainPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 50));

            var headerLabel = new Label
            {
                Text = _isEditMode ? "Edit Equipment" : "Add Equipment",
                Dock = DockStyle.Fill,
                Font = new Font(AppFont.Name, 19, FontStyle.Bold),
                ForeColor = _textColor,
                TextAlign = ContentAlignment.MiddleLeft
            };

            var fieldsPanel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 5,
                BackColor = Color.White,
                Padding = new Padding(18, 14, 18, 14)
            };

            fieldsPanel.ColumnStyles.Add(
                new ColumnStyle(SizeType.Percent, 100));

            for (int i = 0; i < 5; i++)
                fieldsPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 20));

            _nameTextBox = CreateTextBox();
            _assetNumberTextBox = CreateTextBox();
            _assetNumberTextBox.PlaceholderText =
                "Leave empty to generate automatically";

            _typeComboBox = CreateComboBox();
            _statusComboBox = CreateComboBox();

            _descriptionTextBox = CreateTextBox();
            _descriptionTextBox.Multiline = true;
            _descriptionTextBox.Height = 56;

            fieldsPanel.Controls.Add(CreateField("Name", _nameTextBox), 0, 0);
            fieldsPanel.Controls.Add(
                CreateField("Asset Number", _assetNumberTextBox), 0, 1);
            fieldsPanel.Controls.Add(CreateField("Type", _typeComboBox), 0, 2);
            fieldsPanel.Controls.Add(
                CreateField("Status", _statusComboBox), 0, 3);
            fieldsPanel.Controls.Add(
                CreateField("Description", _descriptionTextBox), 0, 4);

            var buttonPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.RightToLeft,
                WrapContents = false,
                BackColor = _backgroundColor,
                Padding = new Padding(0, 6, 0, 0)
            };

            _saveButton = CreateButton(
                _isEditMode ? "Save Changes" : "Add Equipment",
                _primaryColor);

            _cancelButton = CreateButton(
                "Cancel", Color.FromArgb(100, 116, 139));

            buttonPanel.Controls.Add(_saveButton);
            buttonPanel.Controls.Add(_cancelButton);

            mainPanel.Controls.Add(headerLabel, 0, 0);
            mainPanel.Controls.Add(fieldsPanel, 0, 1);
            mainPanel.Controls.Add(buttonPanel, 0, 2);

            Controls.Add(mainPanel);

            _saveButton.Click += async (_, _) => await SaveAsync();
            _cancelButton.Click += (_, _) => FindForm()?.Close();

            if (_isEditMode && _equipment != null)
            {
                _nameTextBox.Text = _equipment.Name;
                _assetNumberTextBox.Text =
                    _equipment.EquipmentAssetNumber.ToString();
                _descriptionTextBox.Text = _equipment.Description ?? string.Empty;
            }
        }

        private async Task LoadLookupsAsync()
        {
            try
            {
                var types = await _equipmentService.GetTypesAsync();
                var statuses = await _equipmentService.GetStatusesAsync();

                _typeComboBox.DataSource = types;
                _typeComboBox.DisplayMember = nameof(LookupDto.Name);
                _typeComboBox.ValueMember = nameof(LookupDto.ID);

                _statusComboBox.DataSource = statuses;
                _statusComboBox.DisplayMember = nameof(LookupDto.Name);
                _statusComboBox.ValueMember = nameof(LookupDto.ID);

                if (_isEditMode && _equipment != null)
                {
                    _typeComboBox.SelectedValue = _equipment.EquipmentTypeID;
                    _statusComboBox.SelectedValue =
                        _equipment.EquipmentStatusID;
                }
                else
                {
                    // New assets start as Available when that status exists.
                    var available = statuses.FirstOrDefault(
                        s => s.Name == "موجود");

                    if (available != null)
                        _statusComboBox.SelectedValue = available.ID;
                }
            }
            catch (Exception ex)
            {
                Program.LogException(ex, "Equipment form lookups");

                LocalizedMessageBox.Show(
                    "Could not load types and statuses.",
                    "Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private async Task SaveAsync()
        {
            try
            {
                string name = _nameTextBox.Text.Trim();

                if (string.IsNullOrWhiteSpace(name))
                {
                    LocalizedMessageBox.Show(
                        "Please enter the equipment name.",
                        "Validation",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);

                    _nameTextBox.Focus();
                    return;
                }

                long assetNumber = 0;
                string assetNumberText = _assetNumberTextBox.Text.Trim();

                if (!string.IsNullOrWhiteSpace(assetNumberText) &&
                    !long.TryParse(assetNumberText, out assetNumber))
                {
                    LocalizedMessageBox.Show(
                        "Asset number must be a number.",
                        "Validation",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);

                    _assetNumberTextBox.Focus();
                    return;
                }

                if (_typeComboBox.SelectedValue is not Guid typeId ||
                    _statusComboBox.SelectedValue is not Guid statusId)
                {
                    LocalizedMessageBox.Show(
                        "Please select type and status.",
                        "Validation",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);
                    return;
                }

                _saveButton.Enabled = false;
                _cancelButton.Enabled = false;

                var dto = new EquipmentDto
                {
                    EquipmentID = _equipment?.EquipmentID ?? Guid.Empty,
                    EquipmentAssetNumber = assetNumber,
                    Name = name,
                    Description = _descriptionTextBox.Text.Trim(),
                    EquipmentTypeID = typeId,
                    EquipmentStatusID = statusId
                };

                var result = _isEditMode
                    ? await _equipmentService.UpdateEquipmentAsync(dto)
                    : await _equipmentService.AddEquipmentAsync(dto);

                if (!result.Success)
                {
                    LocalizedMessageBox.Show(
                        result.Error ?? "Operation failed.",
                        "Operation Failed",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);
                    return;
                }

                FindForm()?.Close();
            }
            catch (Exception ex)
            {
                Program.LogException(ex, "Save equipment");

                LocalizedMessageBox.Show(
                    "Could not save the equipment. Check the Logs folder.",
                    "Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                if (!IsDisposed)
                {
                    _saveButton.Enabled = true;
                    _cancelButton.Enabled = true;
                }
            }
        }

        private TextBox CreateTextBox()
        {
            return new TextBox
            {
                Dock = DockStyle.Top,
                Height = 32,
                Font = new Font(AppFont.Name, 11),
                BorderStyle = BorderStyle.FixedSingle,
                Margin = new Padding(0, 6, 0, 0)
            };
        }

        private ComboBox CreateComboBox()
        {
            return new ComboBox
            {
                Dock = DockStyle.Top,
                Height = 32,
                Font = new Font(AppFont.Name, 11),
                DropDownStyle = ComboBoxStyle.DropDownList,
                Margin = new Padding(0, 6, 0, 0)
            };
        }

        private Control CreateField(string labelText, Control input)
        {
            var panel = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                Padding = new Padding(0, 2, 0, 6)
            };

            var label = new Label
            {
                Text = labelText,
                Dock = DockStyle.Top,
                Height = 24,
                Font = new Font(AppFont.Name, 9, FontStyle.Bold),
                ForeColor = _textColor
            };

            panel.Controls.Add(input);
            panel.Controls.Add(label);

            return panel;
        }

        private Button CreateButton(string text, Color color)
        {
            return new Button
            {
                Text = text,
                Width = 145,
                Height = 36,
                Margin = new Padding(8, 0, 0, 0),
                FlatStyle = FlatStyle.Flat,
                BackColor = color,
                ForeColor = Color.White,
                Font = new Font(AppFont.Name, 9, FontStyle.Bold),
                Cursor = Cursors.Hand,
                UseVisualStyleBackColor = false
            };
        }
    }
}
