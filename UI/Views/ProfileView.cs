using Core.Models;
using Microsoft.Extensions.DependencyInjection;
using Services.Interfaces;
using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using UI.Localization;

namespace UI.Views
{
    // Own profile: personal info and password. Separate from
    // Settings, which is about the app and infrastructure.
    public class ProfileView : UserControl
    {
        private readonly TextBox _firstBox;
        private readonly TextBox _lastBox;
        private readonly TextBox _phoneBox;
        private readonly Label _statusLabel;

        public ProfileView()
        {
            Dock = DockStyle.Fill;
            BackColor = Color.FromArgb(245, 247, 250);
            Padding = new Padding(24);

            var title = new Label
            {
                Text = "My profile",
                Font = new Font(AppFont.Name, 22, FontStyle.Bold),
                ForeColor = Color.FromArgb(45, 55, 72),
                Dock = DockStyle.Top,
                Height = 52
            };

            var info = new Label
            {
                Text =
                    $"{CurrentUserContext.DisplayName} " +
                    $"({CurrentUserContext.Username}) - " +
                    string.Join(", ", CurrentUserContext.Roles),
                Font = new Font(AppFont.Name, 10),
                ForeColor = Color.Gray,
                Dock = DockStyle.Top,
                Height = 32
            };

            bool canEdit = CurrentUserContext.Has("Profile.Edit");

            _firstBox = CreateBox("First name", canEdit);
            _lastBox = CreateBox("Last name", canEdit);
            _phoneBox = CreateBox("Cell phone", canEdit);

            var form = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 220,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false
            };

            var saveButton = CreateButton(
                "Save Profile", Color.FromArgb(55, 100, 190));
            saveButton.Visible = canEdit;
            saveButton.Click += async (_, _) => await SaveAsync();

            var passwordButton = CreateButton(
                "Change My Password", Color.FromArgb(139, 90, 210));
            passwordButton.Visible =
                CurrentUserContext.Has("Profile.ChangePassword");
            passwordButton.Click += (_, _) => ChangePassword();

            var languageLabel = new Label
            {
                Text = "Display language",
                Font = new Font(AppFont.Name, 11, FontStyle.Bold),
                AutoSize = true,
                Margin = new Padding(0, 14, 0, 6)
            };

            var languageBox = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Width = 220,
                Font = new Font(AppFont.Name, 11)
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
                Font = new Font(AppFont.Name, 9),
                ForeColor = Color.FromArgb(124, 135, 153),
                AutoSize = true
            };

            form.Height = 430;
            form.Controls.AddRange(new Control[]
            {
                CreateFieldLabel("First name"), _firstBox,
                CreateFieldLabel("Last name"), _lastBox,
                CreateFieldLabel("Cell phone"), _phoneBox,
                saveButton, passwordButton,
                languageLabel, languageBox, languageNote
            });

            _statusLabel = new Label
            {
                Text = "Ready",
                Font = new Font(AppFont.Name, 9),
                ForeColor = Color.Gray,
                Dock = DockStyle.Bottom,
                Height = 28
            };

            Controls.Add(form);
            Controls.Add(_statusLabel);
            Controls.Add(info);
            Controls.Add(title);

            Load += async (_, _) => await LoadAsync();
        }

        private static Label CreateFieldLabel(string text)
        {
            return new Label
            {
                Text = text,
                Font = new Font(AppFont.Name, 10, FontStyle.Bold),
                ForeColor = Color.FromArgb(45, 55, 72),
                AutoSize = true,
                Margin = new Padding(0, 6, 0, 4)
            };
        }

        private static TextBox CreateBox(string placeholder, bool canEdit)
        {
            return new TextBox
            {
                Width = 260,
                Height = 32,
                Font = new Font(AppFont.Name, 11),
                PlaceholderText = placeholder,
                ReadOnly = !canEdit,
                Margin = new Padding(0, 0, 0, 10)
            };
        }

        private static Button CreateButton(string text, Color color)
        {
            return new Button
            {
                Text = text,
                Width = 220,
                Height = 36,
                Margin = new Padding(0, 0, 0, 10),
                FlatStyle = FlatStyle.Flat,
                BackColor = color,
                ForeColor = Color.White,
                Font = new Font(AppFont.Name, 9, FontStyle.Bold),
                Cursor = Cursors.Hand,
                UseVisualStyleBackColor = false
            };
        }

        private async System.Threading.Tasks.Task LoadAsync()
        {
            try
            {
                var service = Program.ServiceProvider
                    .GetRequiredService<IUserService>();

                var profile = await service.GetOwnProfileAsync();

                if (profile != null)
                {
                    _firstBox.Text = profile.FirstName;
                    _lastBox.Text = profile.LastName;
                    _phoneBox.Text = profile.CellPhone;
                }
            }
            catch (Exception ex)
            {
                Program.LogException(ex, "Load profile");
                _statusLabel.Text = LanguageService.T(
                    "Loading profile failed. Check the Logs folder.");
            }
        }

        private async System.Threading.Tasks.Task SaveAsync()
        {
            try
            {
                var service = Program.ServiceProvider
                    .GetRequiredService<IUserService>();

                var result = await service.UpdateOwnProfileAsync(
                    _firstBox.Text, _lastBox.Text, _phoneBox.Text);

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
        }

        private void ChangePassword()
        {
            try
            {
                using var form = new ChangePasswordForm();
                LanguageService.Apply(form);
                form.ShowDialog(this);
            }
            catch (Exception ex)
            {
                Program.LogException(ex, "Change password");
            }
        }
    }
}
