using Core.Models;
using Microsoft.Extensions.DependencyInjection;
using Services.Interfaces;
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using UI.Localization;

namespace UI.Forms
{
    public partial class frmLogin : Form
    {
        private readonly TextBox _usernameBox;
        private readonly TextBox _passwordBox;
        private readonly CheckBox _showPassword;
        private readonly Button _loginButton;
        private readonly Label _messageLabel;
        private readonly ProgressBar _progress;
        private bool _languagePicked;

        private static readonly Color Primary = Color.FromArgb(65, 100, 232);
        private static readonly Color Ink = Color.FromArgb(38, 49, 70);
        private static readonly Color Muted = Color.FromArgb(124, 135, 153);

        public frmLogin()
        {
            InitializeComponent();

            Text = "AssetTracker " + AppVersion.Display + " - Sign In";
            ClientSize = new Size(980, 620);
            MinimumSize = new Size(860, 560);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            BackColor = Color.FromArgb(24, 35, 57);
            Font = new Font(AppFont.Name, 10F);
            KeyPreview = true;

            // Login always starts in the default language;
            // the saved user language loads after sign-in.
            VisibleChanged += (_, _) =>
            {
                if (Visible && !_languagePicked &&
                    LanguageService.Current.Code != "en")
                {
                    LanguageService.SetLanguage(
                        "en", saveForUser: false);
                }
            };

            // Left brand panel.
            var brand = new Panel
            {
                Dock = DockStyle.Left,
                Width = 400,
                BackColor = Color.FromArgb(24, 35, 57)
            };

            brand.Paint += (_, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;

                using var brush = new LinearGradientBrush(
                    brand.ClientRectangle,
                    Color.FromArgb(38, 58, 102),
                    Color.FromArgb(17, 25, 44),
                    LinearGradientMode.ForwardDiagonal);

                e.Graphics.FillRectangle(brush, brand.ClientRectangle);

                // Soft decorative circles.
                using var circleBrush = new SolidBrush(
                    Color.FromArgb(28, 255, 255, 255));
                using var accentBrush = new SolidBrush(
                    Color.FromArgb(46, 65, 100, 232));

                e.Graphics.FillEllipse(
                    accentBrush, 250, -120, 300, 300);
                e.Graphics.FillEllipse(
                    circleBrush, -90, 430, 260, 260);
                e.Graphics.FillEllipse(
                    circleBrush, 300, 470, 150, 150);

                using var ringPen = new Pen(
                    Color.FromArgb(60, 140, 170, 255), 2);

                e.Graphics.DrawEllipse(ringPen, 280, 360, 130, 130);
                e.Graphics.DrawEllipse(ringPen, 40, 500, 70, 70);
            };

            var logo = new Label
            {
                Text = "AT",
                Size = new Size(72, 72),
                Location = new Point(56, 92),
                Font = new Font(AppFont.Name, 24F, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = Primary,
                TextAlign = ContentAlignment.MiddleCenter
            };

            var brandTitle = new Label
            {
                Text = "AssetTracker",
                Location = new Point(54, 190),
                Size = new Size(300, 44),
                Font = new Font(AppFont.Name, 26F, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = Color.Transparent
            };

            var brandText = new Label
            {
                Text = "Equipment, people, assignment,\nand returns - in one place.",
                Location = new Point(56, 246),
                Size = new Size(310, 58),
                Font = new Font(AppFont.Name, 11F),
                ForeColor = Color.FromArgb(174, 188, 214),
                BackColor = Color.Transparent
            };

            var features = new Label
            {
                Text =
                    "\u2713   Live dashboard and charts\n\n" +
                    "\u2713   Assign and return with history\n\n" +
                    "\u2713   Roles, permissions, and reports",
                Location = new Point(56, 340),
                Size = new Size(320, 120),
                Font = new Font(AppFont.Name, 10.5F),
                ForeColor = Color.FromArgb(203, 215, 238),
                BackColor = Color.Transparent
            };

            brand.Controls.AddRange(
                new Control[] { logo, brandTitle, brandText, features });

            // Right sign-in card.
            var side = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(245, 247, 251)
            };

            var card = new Panel
            {
                Size = new Size(420, 470),
                BackColor = Color.White
            };

            card.Paint += (_, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;

                using var pen = new Pen(Color.FromArgb(228, 233, 242));
                e.Graphics.DrawRectangle(
                    pen, 0, 0, card.Width - 1, card.Height - 1);

                // Accent line on top of the card.
                using var accent = new LinearGradientBrush(
                    new Rectangle(0, 0, card.Width, 6),
                    Primary,
                    Color.FromArgb(39, 181, 147),
                    LinearGradientMode.Horizontal);

                e.Graphics.FillRectangle(accent, 0, 0, card.Width, 6);
            };

            var title = new Label
            {
                Text = "Welcome back",
                Location = new Point(42, 38),
                Size = new Size(336, 38),
                Font = new Font(AppFont.Name, 21F, FontStyle.Bold),
                ForeColor = Ink
            };

            var subtitle = new Label
            {
                Text = "Sign in to your workspace",
                Location = new Point(43, 80),
                Size = new Size(336, 24),
                Font = new Font(AppFont.Name, 10.5F),
                ForeColor = Muted
            };

            var usernameLabel = FieldLabel("Username", 126);
            _usernameBox = FieldBox(152);
            _usernameBox.PlaceholderText = "Enter your username";

            var passwordLabel = FieldLabel("Password", 210);
            _passwordBox = FieldBox(236);
            _passwordBox.PlaceholderText = "Enter your password";
            _passwordBox.UseSystemPasswordChar = true;

            _showPassword = new CheckBox
            {
                Text = "Show password",
                Location = new Point(42, 282),
                Size = new Size(160, 24),
                Font = new Font(AppFont.Name, 9.5F),
                ForeColor = Muted,
                Cursor = Cursors.Hand
            };

            _showPassword.CheckedChanged += (_, _) =>
                _passwordBox.UseSystemPasswordChar = !_showPassword.Checked;

            _messageLabel = new Label
            {
                Location = new Point(42, 312),
                Size = new Size(336, 24),
                Font = new Font(AppFont.Name, 9.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(204, 62, 62)
            };

            _loginButton = new Button
            {
                Text = "Sign In",
                Location = new Point(42, 344),
                Size = new Size(336, 48),
                FlatStyle = FlatStyle.Flat,
                BackColor = Primary,
                ForeColor = Color.White,
                Font = new Font(AppFont.Name, 11F, FontStyle.Bold),
                Cursor = Cursors.Hand,
                UseVisualStyleBackColor = false
            };

            _loginButton.FlatAppearance.BorderSize = 0;
            _loginButton.FlatAppearance.MouseOverBackColor =
                Color.FromArgb(52, 84, 205);
            _loginButton.FlatAppearance.MouseDownBackColor =
                Color.FromArgb(43, 72, 180);
            _loginButton.Click += async (_, _) => await LoginAsync();

            // Rounded corners for the main button.
            _loginButton.Resize += (_, _) =>
            {
                using var path = new GraphicsPath();
                int radius = 12;
                var rect = new Rectangle(
                    0, 0, _loginButton.Width, _loginButton.Height);

                path.AddArc(rect.X, rect.Y, radius, radius, 180, 90);
                path.AddArc(rect.Right - radius, rect.Y,
                    radius, radius, 270, 90);
                path.AddArc(rect.Right - radius, rect.Bottom - radius,
                    radius, radius, 0, 90);
                path.AddArc(rect.X, rect.Bottom - radius,
                    radius, radius, 90, 90);
                path.CloseFigure();

                _loginButton.Region = new Region(path);
            };

            _progress = new ProgressBar
            {
                Location = new Point(42, 404),
                Size = new Size(336, 6),
                Style = ProgressBarStyle.Marquee,
                MarqueeAnimationSpeed = 30,
                Visible = false
            };

            var footer = new Label
            {
                Text = "AssetTracker " + AppVersion.Display,
                Location = new Point(42, 426),
                Size = new Size(336, 20),
                Font = new Font(AppFont.Name, 8.5F),
                ForeColor = Muted,
                TextAlign = ContentAlignment.MiddleCenter
            };

            card.Controls.AddRange(new Control[]
            {
                title, subtitle,
                usernameLabel, _usernameBox,
                passwordLabel, _passwordBox,
                _showPassword, _messageLabel,
                _loginButton, _progress, footer
            });

            var shadow = new Panel
            {
                Size = new Size(420, 470),
                BackColor = Color.FromArgb(214, 221, 235)
            };

            var languageBox = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Size = new Size(150, 30),
                Font = new Font(AppFont.Name, 10F),
                Anchor = AnchorStyles.Top | AnchorStyles.Right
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
                    _languagePicked = true;
                    LanguageService.SetLanguage(
                        LanguageService.Supported[languageBox.SelectedIndex].Code,
                        saveForUser: false);
                }
            };

            side.Controls.Add(languageBox);
            side.Controls.Add(card);
            side.Controls.Add(shadow);
            Controls.Add(side);
            Controls.Add(brand);

            void Place()
            {
                languageBox.Location = new Point(
                    side.ClientSize.Width - languageBox.Width - 24, 20);
                CenterCard(side, card);
                shadow.Location = new Point(
                    card.Location.X + 10, card.Location.Y + 12);
            }

            side.Resize += (_, _) => Place();
            Place();

            AcceptButton = _loginButton;

            KeyDown += (_, e) =>
            {
                if (e.KeyCode == Keys.Escape)
                    Close();
            };

            Shown += (_, _) => _usernameBox.Focus();
        }

        private static void CenterCard(Panel side, Panel card)
        {
            card.Location = new Point(
                Math.Max(24, (side.ClientSize.Width - card.Width) / 2),
                Math.Max(24, (side.ClientSize.Height - card.Height) / 2));
        }

        private Label FieldLabel(string text, int top)
        {
            return new Label
            {
                Text = text,
                Location = new Point(42, top),
                Size = new Size(336, 22),
                Font = new Font(AppFont.Name, 9.5F, FontStyle.Bold),
                ForeColor = Ink
            };
        }

        private TextBox FieldBox(int top)
        {
            return new TextBox
            {
                Location = new Point(42, top),
                Size = new Size(336, 38),
                Font = new Font(AppFont.Name, 11F),
                BorderStyle = BorderStyle.FixedSingle
            };
        }

        private async Task LoginAsync()
        {
            string username = _usernameBox.Text.Trim();
            string password = _passwordBox.Text;

            if (string.IsNullOrWhiteSpace(username) ||
                string.IsNullOrWhiteSpace(password))
            {
                _messageLabel.Text = "Enter username and password.";
                return;
            }

            SetBusy(true);

            try
            {
                var service = Program.ServiceProvider!
                    .GetRequiredService<IAuthenticationService>();

                var result = await service.Login(new LoginRequest
                {
                    Username = username,
                    Password = password
                });

                if (IsDisposed || Disposing)
                    return;

                if (result == null)
                {
                    _messageLabel.Text = "Invalid username or password.";
                    _passwordBox.Clear();
                    _passwordBox.Focus();
                    return;
                }

                Program.UserData = result;
                _messageLabel.Text = string.Empty;

                // Per-user language: an explicit pick on this
                // screen is saved for the user; otherwise the
                // user's saved language is loaded.
                if (_languagePicked)
                {
                    LanguageService.SetLanguage(
                        LanguageService.Current.Code, saveForUser: true);
                }
                else
                {
                    LanguageService.LoadForCurrentUser();
                }

                // First login with the seed password must change it.
                if (CurrentUserContext.MustChangePassword)
                {
                    using var changeForm = new UI.Views.ChangePasswordForm();
                    LanguageService.Apply(changeForm);
                    changeForm.ShowDialog(this);

                    if (!changeForm.PasswordChanged)
                    {
                        Program.UserData = null;
                        CurrentUserContext.Clear();
                        _messageLabel.Text =
                            "You must change the default password to continue.";
                        return;
                    }
                }

                Hide();

                // frmMain applies the language in its constructor.
                using (var mainForm = new frmMain())
                    mainForm.ShowDialog();

                if (Program.UserData == null && !IsDisposed && !Disposing)
                {
                    // Signed out: show the login form again.
                    _languagePicked = false;
                    _usernameBox.Clear();
                    _passwordBox.Clear();
                    _messageLabel.Text = string.Empty;

                    Show();
                    WindowState = FormWindowState.Normal;
                    Activate();
                    _usernameBox.Focus();
                    return;
                }

                Close();
            }
            catch (Exception ex)
            {
                Program.LogException(ex, "Login");
                _messageLabel.Text =
                    "Sign in failed. Check the Logs folder.";
            }
            finally
            {
                if (!IsDisposed)
                    SetBusy(false);
            }
        }

        private void SetBusy(bool isBusy)
        {
            _loginButton.Enabled = !isBusy;
            _loginButton.Text = isBusy ? "Signing in..." : "Sign In";
            _usernameBox.Enabled = !isBusy;
            _passwordBox.Enabled = !isBusy;
            _progress.Visible = isBusy;
            UseWaitCursor = isBusy;
        }
    }
}
