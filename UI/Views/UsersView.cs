using Core.DTO;
using UI.Localization;
using Core.Interfaces;
using Core.Models;
using Microsoft.Extensions.DependencyInjection;
using Services.Interfaces;
using System;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace UI.Views
{
    // Users, roles, and role permissions.
    public class UsersView : UserControl
    {
        private readonly IUserService _userService;
        private readonly IEquipmentService _equipmentService;
        private readonly DataGridView _usersGrid;
        private readonly DataGridView _rolesGrid;
        private readonly Label _statusLabel;

        public UsersView()
        {
            _userService = Program.ServiceProvider!
                .GetRequiredService<IUserService>();

            _equipmentService = Program.ServiceProvider!
                .GetRequiredService<IEquipmentService>();

            Dock = DockStyle.Fill;
            BackColor = Color.FromArgb(245, 247, 250);
            Padding = new Padding(24);

            var title = new Label
            {
                Text = "Users & Roles",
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

            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42));

            _usersGrid = CreateGrid(
                ("Username", nameof(UserDto.Username)),
                ("Person", nameof(UserDto.PersonName)),
                ("Group / Role", nameof(UserDto.RoleName)),
                ("Permissions", nameof(UserDto.PermissionCount)),
                ("Active", nameof(UserDto.IsActive)));

            _rolesGrid = CreateGrid(
                ("Role", nameof(RoleDto.Name)),
                ("Users", nameof(RoleDto.UserCount)),
                ("Permissions", nameof(RoleDto.PermissionCount)));

            layout.Controls.Add(CreateUsersSection(), 0, 0);
            layout.Controls.Add(CreateRolesSection(), 1, 0);

            Controls.Add(layout);
            Controls.Add(_statusLabel);
            Controls.Add(title);

            Load += async (_, _) => await LoadDataAsync();
        }

        private Control CreateUsersSection()
        {
            var panel = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(0, 0, 12, 0)
            };

            var buttons = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 88,
                WrapContents = true
            };

            var createButton = CreateButton(
                "Create User", Color.FromArgb(39, 174, 96));
            var toggleButton = CreateButton(
                "Activate / Deactivate", Color.FromArgb(222, 147, 56));
            var resetButton = CreateButton(
                "Reset Password", Color.FromArgb(139, 90, 210));
            var roleButton = CreateButton(
                "Assign Role", Color.FromArgb(55, 100, 190));
            var accessButton = CreateButton(
                "View Access", Color.FromArgb(28, 165, 136));
            var languageButton = CreateButton(
                "Set Language", Color.FromArgb(0, 150, 170));

            createButton.Visible =
                CurrentUserContext.Has("User.Create");
            toggleButton.Visible =
                CurrentUserContext.Has("User.Edit");
            resetButton.Visible =
                CurrentUserContext.Has("User.ChangePassword");
            roleButton.Visible =
                CurrentUserContext.Has("User.Edit");

            createButton.Click += async (_, _) => await CreateUserAsync();
            toggleButton.Click += async (_, _) => await ToggleActiveAsync();
            resetButton.Click += async (_, _) => await ResetPasswordAsync();
            roleButton.Click += async (_, _) => await AssignRoleAsync();
            accessButton.Click += (_, _) => ShowAccess();
            languageButton.Click += (_, _) => SetUserLanguage();
            languageButton.Visible =
                CurrentUserContext.Has("User.Edit");

            buttons.Controls.AddRange(new Control[]
            {
                createButton, toggleButton, resetButton, roleButton,
                accessButton, languageButton
            });

            panel.Controls.Add(_usersGrid);
            panel.Controls.Add(buttons);
            panel.Controls.Add(SectionTitle("Users"));

            return panel;
        }

        private Control CreateRolesSection()
        {
            var panel = new Panel { Dock = DockStyle.Fill };

            var buttons = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 88,
                WrapContents = true
            };

            var createButton = CreateButton(
                "Create Role", Color.FromArgb(39, 174, 96));
            var deleteButton = CreateButton(
                "Delete Role", Color.FromArgb(220, 70, 70));
            var permissionsButton = CreateButton(
                "Permissions", Color.FromArgb(55, 100, 190));

            createButton.Visible =
                CurrentUserContext.Has("Role.Create");
            deleteButton.Visible =
                CurrentUserContext.Has("Role.Delete");
            permissionsButton.Visible =
                CurrentUserContext.Has("Role.AssignPermissions");

            createButton.Click += async (_, _) => await CreateRoleAsync();
            deleteButton.Click += async (_, _) => await DeleteRoleAsync();
            permissionsButton.Click += async (_, _) =>
                await EditPermissionsAsync();

            buttons.Controls.AddRange(new Control[]
            {
                createButton, deleteButton, permissionsButton
            });

            panel.Controls.Add(_rolesGrid);
            panel.Controls.Add(buttons);
            panel.Controls.Add(SectionTitle("Roles"));

            return panel;
        }

        private Label SectionTitle(string text)
        {
            return new Label
            {
                Text = text,
                Font = new Font("Segoe UI", 13, FontStyle.Bold),
                ForeColor = Color.FromArgb(45, 55, 72),
                Dock = DockStyle.Top,
                Height = 34
            };
        }

        private DataGridView CreateGrid(
            params (string Header, string Property)[] columns)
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

            foreach (var column in columns)
            {
                grid.Columns.Add(new DataGridViewTextBoxColumn
                {
                    Name = column.Property,
                    HeaderText = column.Header,
                    DataPropertyName = column.Property
                });
            }

            return grid;
        }

        private Button CreateButton(string text, Color color)
        {
            return new Button
            {
                Text = text,
                Width = 150,
                Height = 34,
                Margin = new Padding(0, 0, 8, 8),
                FlatStyle = FlatStyle.Flat,
                BackColor = color,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                Cursor = Cursors.Hand,
                UseVisualStyleBackColor = false
            };
        }

        private UserDto? SelectedUser() =>
            _usersGrid.CurrentRow?.DataBoundItem as UserDto;

        private RoleDto? SelectedRole() =>
            _rolesGrid.CurrentRow?.DataBoundItem as RoleDto;

        private async Task LoadDataAsync()
        {
            try
            {
                var users = await _userService.GetUsersAsync();
                var roles = await _userService.GetRolesAsync();

                foreach (var user in users)
                    user.RoleName = LanguageService.T(user.RoleName);

                foreach (var role in roles)
                {
                    role.Name = LanguageService.T(role.Name);
                    role.Description =
                        LanguageService.T(role.Description);
                }

                _usersGrid.DataSource = users;
                _rolesGrid.DataSource = roles;
                LanguageService.Apply(this);
                _statusLabel.Text = LanguageService.T("Users and roles loaded.");
            }
            catch (Exception ex)
            {
                Program.LogException(ex, "Load users");
                _statusLabel.Text = LanguageService.T("Failed to load users.");
            }
        }

        private async Task CreateUserAsync()
        {
            try
            {
                var people = await _equipmentService.GetPeopleAsync();
                var roles = await _userService.GetRolesAsync();

                using var form = CreateDialog("Create User", 520, 470);

                var personCombo = new ComboBox
                {
                    Dock = DockStyle.Top,
                    Height = 34,
                    Font = new Font("Segoe UI", 11),
                    DropDownStyle = ComboBoxStyle.DropDownList,
                    DataSource = people
                        .Select(p => new PersonItem(p))
                        .ToList()
                };

                var usernameBox = CreateTextBox();
                var passwordBox = CreateTextBox();
                passwordBox.UseSystemPasswordChar = true;

                var roleCombo = new ComboBox
                {
                    Dock = DockStyle.Top,
                    Height = 34,
                    Font = new Font("Segoe UI", 11),
                    DropDownStyle = ComboBoxStyle.DropDownList,
                    DataSource = roles
                };

                var languageCombo = new ComboBox
                {
                    Dock = DockStyle.Top,
                    Height = 34,
                    Font = new Font("Segoe UI", 11),
                    DropDownStyle = ComboBoxStyle.DropDownList
                };
                languageCombo.Items.AddRange(LanguageService.Supported
                    .Select(l => l.DisplayName).ToArray());
                languageCombo.SelectedIndex = 0;

                var saveButton = CreateButton(
                    "Create", Color.FromArgb(39, 174, 96));
                saveButton.Dock = DockStyle.Bottom;
                saveButton.Height = 40;

                var panel = new Panel
                {
                    Dock = DockStyle.Fill,
                    Padding = new Padding(24)
                };

                panel.Controls.Add(saveButton);
                panel.Controls.Add(languageCombo);
                panel.Controls.Add(FieldLabel("Language"));
                panel.Controls.Add(roleCombo);
                panel.Controls.Add(FieldLabel("Role"));
                panel.Controls.Add(passwordBox);
                panel.Controls.Add(FieldLabel("Password"));
                panel.Controls.Add(usernameBox);
                panel.Controls.Add(FieldLabel("Username"));
                panel.Controls.Add(personCombo);
                panel.Controls.Add(FieldLabel("Person"));

                form.Controls.Add(panel);

                saveButton.Click += async (_, _) =>
                {
                    try
                    {
                        if (personCombo.SelectedItem is not PersonItem item ||
                            item.Person.PersonID == null ||
                            roleCombo.SelectedItem is not RoleDto role)
                        {
                            ShowInfo("Please select person and role.");
                            return;
                        }

                        saveButton.Enabled = false;

                        var result = await _userService.CreateUserAsync(
                            item.Person.PersonID.Value,
                            usernameBox.Text,
                            passwordBox.Text,
                            role.RoleID);

                        if (result.Success)
                        {
                            LanguageService.SaveForUsername(
                                usernameBox.Text.Trim(),
                                LanguageService.Supported[
                                    languageCombo.SelectedIndex].Code);
                        }

                        if (!result.Success)
                        {
                            ShowInfo(result.Error ?? "Create failed.");
                            saveButton.Enabled = true;
                            return;
                        }

                        form.Close();
                    }
                    catch (Exception ex)
                    {
                        Program.LogException(ex, "Create user");
                        saveButton.Enabled = true;
                    }
                };

                LanguageService.Apply(form);

                form.ShowDialog(FindForm());
                await LoadDataAsync();
            }
            catch (Exception ex)
            {
                Program.LogException(ex, "Create user dialog");
            }
        }

        private void SetUserLanguage()
        {
            try
            {
                var user = SelectedUser();
                if (user == null)
                {
                    ShowInfo("Please select a user first.");
                    return;
                }

                using var form = CreateDialog(
                    $"Set Language - {user.Username}", 420, 260);

                var languageCombo = new ComboBox
                {
                    Dock = DockStyle.Top,
                    Height = 34,
                    Font = new Font("Segoe UI", 11),
                    DropDownStyle = ComboBoxStyle.DropDownList
                };
                languageCombo.Items.AddRange(LanguageService.Supported
                    .Select(l => l.DisplayName).ToArray());

                string current =
                    LanguageService.GetForUsername(user.Username);
                languageCombo.SelectedIndex = Math.Max(0,
                    LanguageService.Supported
                        .Select((l, i) => (l, i))
                        .FirstOrDefault(x => x.l.Code == current).i);

                var saveButton = CreateButton(
                    "Save", Color.FromArgb(39, 174, 96));
                saveButton.Dock = DockStyle.Bottom;
                saveButton.Height = 40;
                saveButton.Click += (_, _) =>
                {
                    LanguageService.SaveForUsername(
                        user.Username,
                        LanguageService.Supported[
                            languageCombo.SelectedIndex].Code);
                    form.Close();
                };

                var panel = new Panel
                {
                    Dock = DockStyle.Fill,
                    Padding = new Padding(24)
                };
                panel.Controls.Add(saveButton);
                panel.Controls.Add(languageCombo);
                panel.Controls.Add(FieldLabel("Language"));
                form.Controls.Add(panel);

                LanguageService.Apply(form);
                form.ShowDialog(FindForm());
            }
            catch (Exception ex)
            {
                Program.LogException(ex, "Set user language");
            }
        }

        private void ShowAccess()
        {
            try
            {
                var user = SelectedUser();
                if (user == null)
                {
                    ShowInfo("Please select a user first.");
                    return;
                }

                using var form = CreateDialog(
                    $"Access - {user.Username}", 560, 560);

                var text = new TextBox
                {
                    Dock = DockStyle.Fill,
                    Multiline = true,
                    ReadOnly = true,
                    ScrollBars = ScrollBars.Vertical,
                    Font = new Font("Segoe UI", 11),
                    Text =
                        LanguageService.T($"User: {user.Username}") + Environment.NewLine +
                        LanguageService.T($"Person: {user.PersonName}") + Environment.NewLine +
                        LanguageService.T($"Group / Role: {user.RoleName}") +
                        Environment.NewLine +
                        LanguageService.T($"Active: {user.IsActive}") + Environment.NewLine +
                        Environment.NewLine +
                        LanguageService.T($"Permissions ({user.PermissionCount}):") +
                        Environment.NewLine +
                        user.AccessSummary.Replace(
                            ", ", Environment.NewLine)
                };

                var panel = new Panel
                {
                    Dock = DockStyle.Fill,
                    Padding = new Padding(24)
                };

                panel.Controls.Add(text);
                form.Controls.Add(panel);
                LanguageService.Apply(form);
                form.ShowDialog(FindForm());
            }
            catch (Exception ex)
            {
                Program.LogException(ex, "View user access");
            }
        }

        private async Task ToggleActiveAsync()
        {
            try
            {
                var user = SelectedUser();
                if (user == null)
                {
                    ShowInfo("Please select a user first.");
                    return;
                }

                var result = await _userService.SetUserActiveAsync(
                    user.UserID, !user.IsActive);

                ShowResult(result);
                await LoadDataAsync();
            }
            catch (Exception ex)
            {
                Program.LogException(ex, "Toggle user active");
            }
        }

        private async Task ResetPasswordAsync()
        {
            try
            {
                var user = SelectedUser();
                if (user == null)
                {
                    ShowInfo("Please select a user first.");
                    return;
                }

                string? password = PromptPassword(
                    $"New password for {user.Username}");

                if (password == null)
                    return;

                var result = await _userService.ResetPasswordAsync(
                    user.UserID, password);

                ShowResult(result);
            }
            catch (Exception ex)
            {
                Program.LogException(ex, "Reset password");
            }
        }

        private async Task AssignRoleAsync()
        {
            try
            {
                var user = SelectedUser();
                if (user == null)
                {
                    ShowInfo("Please select a user first.");
                    return;
                }

                var roles = await _userService.GetRolesAsync();

                using var form = CreateDialog(
                    $"Assign role to {user.Username}", 460, 260);

                var roleCombo = new ComboBox
                {
                    Dock = DockStyle.Top,
                    Height = 34,
                    Font = new Font("Segoe UI", 11),
                    DropDownStyle = ComboBoxStyle.DropDownList,
                    DataSource = roles
                };

                var saveButton = CreateButton(
                    "Assign", Color.FromArgb(55, 100, 190));
                saveButton.Dock = DockStyle.Bottom;
                saveButton.Height = 40;

                var panel = new Panel
                {
                    Dock = DockStyle.Fill,
                    Padding = new Padding(24)
                };

                panel.Controls.Add(saveButton);
                panel.Controls.Add(roleCombo);
                panel.Controls.Add(FieldLabel("Role"));
                form.Controls.Add(panel);

                saveButton.Click += async (_, _) =>
                {
                    if (roleCombo.SelectedItem is not RoleDto role)
                        return;

                    var result = await _userService.AssignRoleAsync(
                        user.UserID, role.RoleID);

                    if (!result.Success)
                    {
                        ShowInfo(result.Error ?? "Assign failed.");
                        return;
                    }

                    form.Close();
                };

                LanguageService.Apply(form);

                form.ShowDialog(FindForm());
                await LoadDataAsync();
            }
            catch (Exception ex)
            {
                Program.LogException(ex, "Assign role");
            }
        }

        private async Task CreateRoleAsync()
        {
            try
            {
                string? name = PromptText("Create Role", "Role name");
                if (string.IsNullOrWhiteSpace(name))
                    return;

                var result = await _userService.CreateRoleAsync(name, null);
                ShowResult(result);
                await LoadDataAsync();
            }
            catch (Exception ex)
            {
                Program.LogException(ex, "Create role");
            }
        }

        private async Task DeleteRoleAsync()
        {
            try
            {
                var role = SelectedRole();
                if (role == null)
                {
                    ShowInfo("Please select a role first.");
                    return;
                }

                var answer = LocalizedMessageBox.Show(
                    $"Delete role '{role.Name}'?",
                    "Confirm Deletion",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning);

                if (answer != DialogResult.Yes)
                    return;

                var result = await _userService.DeleteRoleAsync(role.RoleID);
                ShowResult(result);
                await LoadDataAsync();
            }
            catch (Exception ex)
            {
                Program.LogException(ex, "Delete role");
            }
        }

        private async Task EditPermissionsAsync()
        {
            try
            {
                var role = SelectedRole();
                if (role == null)
                {
                    ShowInfo("Please select a role first.");
                    return;
                }

                var permissions = await _userService.GetPermissionsAsync();
                var selectedIds = await _userService
                    .GetRolePermissionIdsAsync(role.RoleID);

                using var form = CreateDialog(
                    $"Permissions - {role.Name}", 520, 620);

                var list = new CheckedListBox
                {
                    Dock = DockStyle.Fill,
                    Font = new Font("Segoe UI", 11),
                    CheckOnClick = true
                };

                foreach (var permission in permissions)
                {
                    list.Items.Add(
                        new PermissionItem(permission),
                        selectedIds.Contains(permission.PermissionID));
                }

                var saveButton = CreateButton(
                    "Save Permissions", Color.FromArgb(55, 100, 190));
                saveButton.Dock = DockStyle.Bottom;
                saveButton.Height = 40;
                saveButton.Width = 180;

                var panel = new Panel
                {
                    Dock = DockStyle.Fill,
                    Padding = new Padding(24)
                };

                panel.Controls.Add(list);
                panel.Controls.Add(saveButton);
                form.Controls.Add(panel);

                saveButton.Click += async (_, _) =>
                {
                    var ids = list.CheckedItems
                        .Cast<PermissionItem>()
                        .Select(x => x.Permission.PermissionID)
                        .ToList();

                    var result = await _userService
                        .SetRolePermissionsAsync(role.RoleID, ids);

                    if (!result.Success)
                    {
                        ShowInfo(result.Error ?? "Save failed.");
                        return;
                    }

                    form.Close();
                };

                LanguageService.Apply(form);

                form.ShowDialog(FindForm());
                await LoadDataAsync();
            }
            catch (Exception ex)
            {
                Program.LogException(ex, "Edit role permissions");
            }
        }

        private Form CreateDialog(string title, int width, int height)
        {
            return new Form
            {
                Text = title,
                ClientSize = new Size(width, height),
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false,
                ShowInTaskbar = false
            };
        }

        private TextBox CreateTextBox()
        {
            return new TextBox
            {
                Dock = DockStyle.Top,
                Height = 32,
                Font = new Font("Segoe UI", 11)
            };
        }

        private Label FieldLabel(string text)
        {
            return new Label
            {
                Text = text,
                Dock = DockStyle.Top,
                Height = 24,
                Font = new Font("Segoe UI", 9, FontStyle.Bold)
            };
        }

        private string? PromptText(string title, string label)
        {
            using var form = CreateDialog(title, 460, 240);

            var box = CreateTextBox();

            var okButton = CreateButton(
                "OK", Color.FromArgb(55, 100, 190));
            okButton.Dock = DockStyle.Bottom;
            okButton.Height = 38;
            okButton.DialogResult = DialogResult.OK;

            var panel = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(24)
            };

            panel.Controls.Add(okButton);
            panel.Controls.Add(box);
            panel.Controls.Add(FieldLabel(label));
            form.Controls.Add(panel);
            form.AcceptButton = okButton;

            LanguageService.Apply(form);

            return form.ShowDialog(FindForm()) == DialogResult.OK
                ? box.Text
                : null;
        }

        private string? PromptPassword(string title)
        {
            using var form = CreateDialog(title, 460, 240);

            var box = CreateTextBox();
            box.UseSystemPasswordChar = true;

            var okButton = CreateButton(
                "Set Password", Color.FromArgb(139, 90, 210));
            okButton.Dock = DockStyle.Bottom;
            okButton.Height = 38;
            okButton.DialogResult = DialogResult.OK;

            var panel = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(24)
            };

            panel.Controls.Add(okButton);
            panel.Controls.Add(box);
            panel.Controls.Add(FieldLabel("New password"));
            form.Controls.Add(panel);
            form.AcceptButton = okButton;

            LanguageService.Apply(form);

            return form.ShowDialog(FindForm()) == DialogResult.OK
                ? box.Text
                : null;
        }

        private void ShowResult(Core.Models.ServiceResult result)
        {
            _statusLabel.Text = result.Success
                ? "Done."
                : result.Error ?? "Operation failed.";

            if (!result.Success)
                ShowInfo(result.Error ?? "Operation failed.");
        }

        private static void ShowInfo(string text)
        {
            LocalizedMessageBox.Show(
                text, "AssetTracker",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }

        private sealed class PersonItem(PersonDto person)
        {
            public PersonDto Person { get; } = person;

            public override string ToString() =>
                $"{Person.FirstName} {Person.LastName}".Trim();
        }

        private sealed class PermissionItem(PermissionDto permission)
        {
            public PermissionDto Permission { get; } = permission;

            public override string ToString() => Permission.Name;
        }
    }
}
