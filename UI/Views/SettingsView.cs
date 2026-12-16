using Core.Models;
using UI.Localization;
using Microsoft.Extensions.DependencyInjection;
using Services.Interfaces;
using System;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace UI.Views
{
    // Backup, restore, logs, and account settings.
    public class SettingsView : UserControl
    {
        private readonly Label _statusLabel;
        private readonly TextBox _logBox;

        private string DatabasePath => Path.Combine(
            AppContext.BaseDirectory, "Database", "assettracker.db");

        private string LogsFolder => Path.Combine(
            AppContext.BaseDirectory, "Logs");

        public SettingsView()
        {
            Dock = DockStyle.Fill;
            BackColor = Color.FromArgb(245, 247, 250);
            Padding = new Padding(24);

            var title = new Label
            {
                Text = "Settings",
                Font = new Font("Segoe UI", 22, FontStyle.Bold),
                ForeColor = Color.FromArgb(45, 55, 72),
                Dock = DockStyle.Top,
                Height = 52
            };

            var info = new Label
            {
                Text =
                    $"Signed in as {CurrentUserContext.DisplayName} " +
                    $"({CurrentUserContext.Username}) - " +
                    string.Join(", ", CurrentUserContext.Roles) +
                    Environment.NewLine +
                    $"Database: {DatabasePath}",
                Font = new Font("Segoe UI", 10),
                ForeColor = Color.Gray,
                Dock = DockStyle.Top,
                Height = 48
            };

            var languagePanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 86,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false
            };

            var languageLabel = new Label
            {
                Text = "Display language",
                Font = new Font("Segoe UI", 11, FontStyle.Bold),
                AutoSize = true
            };

            var languageBox = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Width = 220,
                Font = new Font("Segoe UI", 11)
            };

            foreach (var language in LanguageService.Supported)
                languageBox.Items.Add(language.DisplayName);

            languageBox.SelectedIndex =
                LanguageService.Supported
                    .ToList()
                    .FindIndex(l => l.Code == LanguageService.Current.Code);

            languageBox.SelectedIndexChanged += (_, _) =>
            {
                if (languageBox.SelectedIndex >= 0 &&
                    LanguageService.Supported[languageBox.SelectedIndex].Code
                        != LanguageService.Current.Code)
                {
                    LanguageService.SetLanguage(
                        LanguageService.Supported[languageBox.SelectedIndex].Code,
                        saveForUser: true);
                }
            };

            var languageNote = new Label
            {
                Text = "Language is saved for your user only, outside the database.",
                Font = new Font("Segoe UI", 9),
                ForeColor = Color.FromArgb(124, 135, 153),
                AutoSize = true
            };

            languagePanel.Controls.AddRange(new Control[]
            {
                languageLabel, languageBox, languageNote
            });

            var buttons = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 96,
                WrapContents = true
            };

            var backupButton = CreateButton(
                "Backup Database", Color.FromArgb(39, 174, 96));
            var restoreButton = CreateButton(
                "Restore Database", Color.FromArgb(222, 147, 56));
            var logsButton = CreateButton(
                "Open Logs Folder", Color.FromArgb(55, 100, 190));
            var passwordButton = CreateButton(
                "Change My Password", Color.FromArgb(139, 90, 210));
            var refreshLogButton = CreateButton(
                "Refresh Log View", Color.FromArgb(100, 116, 139));

            backupButton.Visible =
                CurrentUserContext.Has("System.Backup") ||
                CurrentUserContext.Has("System.Settings");
            restoreButton.Visible =
                CurrentUserContext.Has("System.Restore") ||
                CurrentUserContext.Has("System.Settings");
            logsButton.Visible =
                CurrentUserContext.Has("System.AuditLog");
            refreshLogButton.Visible =
                CurrentUserContext.Has("System.AuditLog");
            passwordButton.Visible =
                CurrentUserContext.Has("Profile.ChangePassword");

            backupButton.Click += (_, _) => Backup();
            restoreButton.Click += (_, _) => Restore();
            logsButton.Click += (_, _) => OpenLogs();
            passwordButton.Click += (_, _) => ChangePassword();
            refreshLogButton.Click += (_, _) => LoadRecentLog();

            buttons.Controls.AddRange(new Control[]
            {
                backupButton, restoreButton, logsButton,
                passwordButton, refreshLogButton
            });

            var profilePanel = BuildProfilePanel();

            var logTitle = new Label
            {
                Visible = CurrentUserContext.Has("System.AuditLog"),
            {
                Text = "Recent activity (audit log)",
                Font = new Font("Segoe UI", 13, FontStyle.Bold),
                ForeColor = Color.FromArgb(45, 55, 72),
                Dock = DockStyle.Top,
                Height = 34
            };

            _logBox = new TextBox
            {
                Visible = CurrentUserContext.Has("System.AuditLog"),
                Dock = DockStyle.Fill,
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Both,
                Font = new Font("Consolas", 9),
                BackColor = Color.White
            };

            _statusLabel = new Label
            {
                Text = "Ready",
                Font = new Font("Segoe UI", 9),
                ForeColor = Color.Gray,
                Dock = DockStyle.Bottom,
                Height = 28
            };

            Controls.Add(_logBox);
            Controls.Add(profilePanel);
            Controls.Add(_statusLabel);
            Controls.Add(logTitle);
            Controls.Add(buttons);
            Controls.Add(languagePanel);
            Controls.Add(info);
            Controls.Add(title);

            Load += (_, _) => LoadRecentLog();
        }

        private Panel BuildProfilePanel()
        {
            var panel = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 150,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                Visible = CurrentUserContext.Has("Profile.View")
            };

            var title = new Label
            {
                Text = "My profile",
                Font = new Font("Segoe UI", 11, FontStyle.Bold),
                AutoSize = true
            };

            var firstBox = new TextBox { Width = 220 };
            var lastBox = new TextBox { Width = 220 };
            var phoneBox = new TextBox { Width = 220 };
            firstBox.PlaceholderText = "First name";
            lastBox.PlaceholderText = "Last name";
            phoneBox.PlaceholderText = "Cell phone";

            bool canEdit = CurrentUserContext.Has("Profile.Edit");
            firstBox.ReadOnly = !canEdit;
            lastBox.ReadOnly = !canEdit;
            phoneBox.ReadOnly = !canEdit;

            var saveButton = CreateButton(
                "Save Profile", Color.FromArgb(55, 100, 190));
            saveButton.Visible = canEdit;

            saveButton.Click += async (_, _) =>
            {
                try
                {
                    var service = Program.ServiceProvider
                        .GetRequiredService<IUserService>();

                    var result = await service.UpdateOwnProfileAsync(
                        firstBox.Text, lastBox.Text, phoneBox.Text);

                    _statusLabel.Text = result.Success
                        ? LanguageService.T("Profile saved.")
                        : LanguageService.T(result.Error ?? "Save failed.");
                }
                catch (Exception ex)
                {
                    Program.LogException(ex, "Save profile");
                    _statusLabel.Text = LanguageService.T(
                        "Saving profile failed. Check the Logs folder.");
                }
            };

            panel.Controls.AddRange(new Control[]
            {
                title, firstBox, lastBox, phoneBox, saveButton
            });

            Load += async (_, _) =>
            {
                try
                {
                    var service = Program.ServiceProvider
                        .GetRequiredService<IUserService>();

                    var profile = await service.GetOwnProfileAsync();

                    if (profile != null)
                    {
                        firstBox.Text = profile.FirstName;
                        lastBox.Text = profile.LastName;
                        phoneBox.Text = profile.CellPhone;
                    }
                }
                catch (Exception ex)
                {
                    Program.LogException(ex, "Load profile");
                }
            };

            return panel;
        }

        private Button CreateButton(string text, Color color)
        {
            return new Button
            {
                Text = text,
                Width = 175,
                Height = 36,
                Margin = new Padding(0, 0, 10, 10),
                FlatStyle = FlatStyle.Flat,
                BackColor = color,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                Cursor = Cursors.Hand,
                UseVisualStyleBackColor = false
            };
        }

        private void Backup()
        {
            try
            {
                if (!File.Exists(DatabasePath))
                {
                    _statusLabel.Text = LanguageService.T("Database file was not found.");
                    return;
                }

                using var dialog = new SaveFileDialog
                {
                    Filter = "SQLite database (*.db)|*.db",
                    FileName =
                        $"assettracker-backup-{DateTime.Now:yyyyMMdd-HHmm}.db"
                };

                if (dialog.ShowDialog(FindForm()) != DialogResult.OK)
                    return;

                File.Copy(DatabasePath, dialog.FileName, overwrite: true);
                _statusLabel.Text = $"Backup saved to {dialog.FileName}";
            }
            catch (Exception ex)
            {
                Program.LogException(ex, "Backup database");
                _statusLabel.Text = LanguageService.T("Backup failed. Check the Logs folder.");
            }
        }

        private void Restore()
        {
            try
            {
                var answer = LocalizedMessageBox.Show(
                    "Restoring replaces the current database.\n" +
                    "The app must be restarted afterwards. Continue?",
                    "Restore Database",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning);

                if (answer != DialogResult.Yes)
                    return;

                using var dialog = new OpenFileDialog
                {
                    Filter = "SQLite database (*.db)|*.db"
                };

                if (dialog.ShowDialog(FindForm()) != DialogResult.OK)
                    return;

                // Keep a safety copy of the current database first.
                if (File.Exists(DatabasePath))
                {
                    File.Copy(
                        DatabasePath,
                        DatabasePath + ".before-restore",
                        overwrite: true);
                }

                File.Copy(dialog.FileName, DatabasePath, overwrite: true);

                _statusLabel.Text =
                    "Database restored. Please restart the app.";

                LocalizedMessageBox.Show(
                    "Database restored. Please close and reopen the app.",
                    "AssetTracker",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                Program.LogException(ex, "Restore database");
                _statusLabel.Text = LanguageService.T("Restore failed. Check the Logs folder.");
            }
        }

        private void OpenLogs()
        {
            try
            {
                Directory.CreateDirectory(LogsFolder);

                Process.Start(new ProcessStartInfo
                {
                    FileName = LogsFolder,
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                Program.LogException(ex, "Open logs folder");
                _statusLabel.Text = LanguageService.T("Could not open the Logs folder.");
            }
        }

        private void ChangePassword()
        {
            try
            {
                using var form = new ChangePasswordForm();
                LanguageService.Apply(form);
                form.ShowDialog(FindForm());
            }
            catch (Exception ex)
            {
                Program.LogException(ex, "Change password dialog");
            }
        }

        private void LoadRecentLog()
        {
            try
            {
                if (!Directory.Exists(LogsFolder))
                {
                    _logBox.Text = "No logs yet.";
                    return;
                }

                var latest = new DirectoryInfo(LogsFolder)
                    .GetFiles("app-*.log")
                    .OrderByDescending(f => f.LastWriteTime)
                    .FirstOrDefault();

                if (latest == null)
                {
                    _logBox.Text = "No logs yet.";
                    return;
                }

                // Read with sharing so the running app can keep writing.
                using var stream = new FileStream(
                    latest.FullName,
                    FileMode.Open,
                    FileAccess.Read,
                    FileShare.ReadWrite);

                using var reader = new StreamReader(stream);
                string text = reader.ReadToEnd();

                var lines = text.Split(
                    new[] { "\r\n", "\n" },
                    StringSplitOptions.None);

                _logBox.Text = string.Join(
                    Environment.NewLine,
                    lines.TakeLast(200));

                _logBox.SelectionStart = _logBox.Text.Length;
                _logBox.ScrollToCaret();
            }
            catch (Exception ex)
            {
                Program.LogException(ex, "Load log view");
                _logBox.Text = "Could not read the log file.";
            }
        }
    }

    // Small dialog used at login (forced change) and from Settings.
    public class ChangePasswordForm : Form
    {
        public bool PasswordChanged { get; private set; }

        public ChangePasswordForm()
        {
            Text = "Change Password";
            ClientSize = new Size(460, 360);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;

            var currentBox = CreatePasswordBox();
            var newBox = CreatePasswordBox();
            var confirmBox = CreatePasswordBox();

            var saveButton = new Button
            {
                Text = "Change Password",
                Dock = DockStyle.Bottom,
                Height = 42,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(55, 100, 190),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                Cursor = Cursors.Hand,
                UseVisualStyleBackColor = false
            };

            var panel = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(24)
            };

            panel.Controls.Add(saveButton);
            panel.Controls.Add(confirmBox);
            panel.Controls.Add(FieldLabel("Confirm new password"));
            panel.Controls.Add(newBox);
            panel.Controls.Add(FieldLabel("New password"));
            panel.Controls.Add(currentBox);
            panel.Controls.Add(FieldLabel("Current password"));

            Controls.Add(panel);

            saveButton.Click += async (_, _) =>
            {
                try
                {
                    if (newBox.Text != confirmBox.Text)
                    {
                        LocalizedMessageBox.Show(
                            "New password and confirmation do not match.",
                            "AssetTracker",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Warning);
                        return;
                    }

                    saveButton.Enabled = false;

                    var userService = Program.ServiceProvider!
                        .GetRequiredService<IUserService>();

                    var result = await userService.ChangeOwnPasswordAsync(
                        currentBox.Text, newBox.Text);

                    if (!result.Success)
                    {
                        LocalizedMessageBox.Show(
                            result.Error ?? "Change failed.",
                            "AssetTracker",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Warning);

                        saveButton.Enabled = true;
                        return;
                    }

                    PasswordChanged = true;
                    Close();
                }
                catch (Exception ex)
                {
                    Program.LogException(ex, "Change password");
                    saveButton.Enabled = true;
                }
            };
        }

        private TextBox CreatePasswordBox()
        {
            return new TextBox
            {
                Dock = DockStyle.Top,
                Height = 32,
                Font = new Font("Segoe UI", 11),
                UseSystemPasswordChar = true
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
    }
}
