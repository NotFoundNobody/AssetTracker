using Core.DTO;
using UI.Localization;
using Core.Interfaces;
using Core.Models;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Linq;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace UI.Views
{
    // Manage equipment types and statuses side by side.
    public class CategoriesView : UserControl
    {
        private readonly ICategoryService _service;
        private readonly DataGridView _typesGrid;
        private readonly DataGridView _statusesGrid;
        private readonly Label _statusLabel;

        public CategoriesView()
        {
            _service = Program.ServiceProvider!
                .GetRequiredService<ICategoryService>();

            Dock = DockStyle.Fill;
            BackColor = Color.FromArgb(245, 247, 250);
            Padding = new Padding(24);

            var title = new Label
            {
                Text = "Categories",
                Font = new Font("Segoe UI", 22, FontStyle.Bold),
                ForeColor = Color.FromArgb(45, 55, 72),
                Dock = DockStyle.Top,
                Height = 52
            };

            _statusLabel = new Label
            {
                Text = "Ready",
                Font = new Font("Segoe UI", 9),
                ForeColor = Color.Gray,
                Dock = DockStyle.Bottom,
                Height = 28
            };

            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1
            };

            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));

            _typesGrid = CreateGrid();
            _statusesGrid = CreateGrid();

            layout.Controls.Add(
                CreateSection(
                    "Equipment Types", _typesGrid,
                    "EquipmentType",
                    () => EditItemAsync(isType: true, item: null),
                    () => EditItemAsync(
                        isType: true, Selected(_typesGrid)),
                    () => DeleteItemAsync(
                        isType: true, Selected(_typesGrid))),
                0, 0);

            layout.Controls.Add(
                CreateSection(
                    "Equipment Statuses", _statusesGrid,
                    "EquipmentStatus",
                    () => EditItemAsync(isType: false, item: null),
                    () => EditItemAsync(
                        isType: false, Selected(_statusesGrid)),
                    () => DeleteItemAsync(
                        isType: false, Selected(_statusesGrid))),
                1, 0);

            Controls.Add(layout);
            Controls.Add(_statusLabel);
            Controls.Add(title);

            Load += async (_, _) => await LoadDataAsync();
        }

        private Control CreateSection(
            string title,
            DataGridView grid,
            string permissionPrefix,
            Func<Task> add,
            Func<Task> edit,
            Func<Task> delete)
        {
            var panel = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(0, 0, 12, 0)
            };

            var header = new Label
            {
                Text = title,
                Font = new Font("Segoe UI", 13, FontStyle.Bold),
                ForeColor = Color.FromArgb(45, 55, 72),
                Dock = DockStyle.Top,
                Height = 34
            };

            var buttons = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 46,
                WrapContents = false
            };

            var addButton = CreateButton(
                "Add", Color.FromArgb(39, 174, 96));
            var editButton = CreateButton(
                "Edit", Color.FromArgb(55, 100, 190));
            var deleteButton = CreateButton(
                "Delete", Color.FromArgb(220, 70, 70));

            addButton.Visible =
                CurrentUserContext.Has(permissionPrefix + ".Create");
            editButton.Visible =
                CurrentUserContext.Has(permissionPrefix + ".Edit");
            deleteButton.Visible =
                CurrentUserContext.Has(permissionPrefix + ".Delete");

            addButton.Click += async (_, _) => await add();
            editButton.Click += async (_, _) => await edit();
            deleteButton.Click += async (_, _) => await delete();

            buttons.Controls.AddRange(
                new Control[] { addButton, editButton, deleteButton });

            panel.Controls.Add(grid);
            panel.Controls.Add(buttons);
            panel.Controls.Add(header);

            return panel;
        }

        private DataGridView CreateGrid()
        {
            var grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.None,
                AutoGenerateColumns = false,
                AllowUserToAddRows = false,
                ReadOnly = true,
                MultiSelect = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                RowHeadersVisible = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                Font = new Font("Segoe UI", 10)
            };

            grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "Name",
                HeaderText = "Name",
                DataPropertyName = nameof(CategoryItemDto.Name)
            });

            grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "UsageCount",
                HeaderText = "In Use",
                DataPropertyName = nameof(CategoryItemDto.UsageCount)
            });

            return grid;
        }

        private Button CreateButton(string text, Color color)
        {
            return new Button
            {
                Text = text,
                Width = 90,
                Height = 34,
                Margin = new Padding(0, 0, 8, 0),
                FlatStyle = FlatStyle.Flat,
                BackColor = color,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                Cursor = Cursors.Hand,
                UseVisualStyleBackColor = false
            };
        }

        private static CategoryItemDto? Selected(DataGridView grid) =>
            grid.CurrentRow?.DataBoundItem as CategoryItemDto;

        private async Task LoadDataAsync()
        {
            try
            {
                var types = await _service.GetTypesAsync();
                var statuses = await _service.GetStatusesAsync();

                foreach (var item in types.Concat(statuses))
                {
                    item.Name = LanguageService.T(item.Name);
                    item.Description =
                        LanguageService.T(item.Description);
                }

                _typesGrid.DataSource = types;
                _statusesGrid.DataSource = statuses;
                LanguageService.Apply(this);
                _statusLabel.Text = LanguageService.T("Categories loaded.");
            }
            catch (Exception ex)
            {
                Program.LogException(ex, "Load categories");
                _statusLabel.Text = LanguageService.T("Failed to load categories.");
            }
        }

        private async Task EditItemAsync(bool isType, CategoryItemDto? item)
        {
            try
            {
                string kind = isType ? "Type" : "Status";

                using var form = new Form
                {
                    Text = item == null ? $"Add {kind}" : $"Edit {kind}",
                    ClientSize = new Size(460, 300),
                    StartPosition = FormStartPosition.CenterParent,
                    FormBorderStyle = FormBorderStyle.FixedDialog,
                    MaximizeBox = false,
                    MinimizeBox = false,
                    ShowInTaskbar = false
                };

                var nameBox = new TextBox
                {
                    Dock = DockStyle.Top,
                    Height = 32,
                    Font = new Font("Segoe UI", 11),
                    Text = item?.Name ?? string.Empty
                };

                var descriptionBox = new TextBox
                {
                    Dock = DockStyle.Top,
                    Height = 64,
                    Multiline = true,
                    Font = new Font("Segoe UI", 11),
                    Text = item?.Description ?? string.Empty
                };

                var saveButton = CreateButton(
                    "Save", Color.FromArgb(55, 100, 190));
                saveButton.Dock = DockStyle.Bottom;
                saveButton.Height = 40;

                var panel = new Panel
                {
                    Dock = DockStyle.Fill,
                    Padding = new Padding(24)
                };

                panel.Controls.Add(saveButton);
                panel.Controls.Add(descriptionBox);
                panel.Controls.Add(new Label
                {
                    Text = "Description",
                    Dock = DockStyle.Top,
                    Height = 24,
                    Font = new Font("Segoe UI", 9, FontStyle.Bold)
                });
                panel.Controls.Add(nameBox);
                panel.Controls.Add(new Label
                {
                    Text = "Name",
                    Dock = DockStyle.Top,
                    Height = 24,
                    Font = new Font("Segoe UI", 9, FontStyle.Bold)
                });

                form.Controls.Add(panel);

                saveButton.Click += async (_, _) =>
                {
                    try
                    {
                        saveButton.Enabled = false;

                        ServiceResult result;

                        if (item == null)
                        {
                            result = isType
                                ? await _service.AddTypeAsync(
                                    nameBox.Text, descriptionBox.Text)
                                : await _service.AddStatusAsync(
                                    nameBox.Text, descriptionBox.Text);
                        }
                        else
                        {
                            result = isType
                                ? await _service.UpdateTypeAsync(
                                    item.ID, nameBox.Text,
                                    descriptionBox.Text)
                                : await _service.UpdateStatusAsync(
                                    item.ID, nameBox.Text,
                                    descriptionBox.Text);
                        }

                        if (!result.Success)
                        {
                            LocalizedMessageBox.Show(
                                result.Error ?? "Operation failed.",
                                "AssetTracker",
                                MessageBoxButtons.OK,
                                MessageBoxIcon.Warning);

                            saveButton.Enabled = true;
                            return;
                        }

                        form.Close();
                    }
                    catch (Exception ex)
                    {
                        Program.LogException(ex, "Save category");
                        saveButton.Enabled = true;
                    }
                };

                LanguageService.Apply(form);

                form.ShowDialog(FindForm());
                await LoadDataAsync();
            }
            catch (Exception ex)
            {
                Program.LogException(ex, "Category dialog");
            }
        }

        private async Task DeleteItemAsync(
            bool isType, CategoryItemDto? item)
        {
            try
            {
                if (item == null)
                {
                    LocalizedMessageBox.Show(
                        "Please select an item first.",
                        "AssetTracker",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                    return;
                }

                var answer = LocalizedMessageBox.Show(
                    $"Delete '{item.Name}'?",
                    "Confirm Deletion",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning);

                if (answer != DialogResult.Yes)
                    return;

                var result = isType
                    ? await _service.DeleteTypeAsync(item.ID)
                    : await _service.DeleteStatusAsync(item.ID);

                if (!result.Success)
                {
                    LocalizedMessageBox.Show(
                        result.Error ?? "Delete failed.",
                        "AssetTracker",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);
                }

                await LoadDataAsync();
            }
            catch (Exception ex)
            {
                Program.LogException(ex, "Delete category");
            }
        }
    }
}
