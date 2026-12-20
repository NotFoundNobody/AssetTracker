
using Core.DTO;
using UI.Localization;
using Core.Interfaces;
using Core.Models;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using UI.Views;

namespace UI.Forms
{
    public partial class frmMain : Form
    {
        private static readonly Color CanvasColor =
            Color.FromArgb(245, 247, 251);

        private static readonly Color SidebarColor =
            Color.FromArgb(24, 35, 57);

        private static readonly Color PrimaryColor =
            Color.FromArgb(65, 100, 232);

        private static readonly Color TextColor =
            Color.FromArgb(38, 49, 70);

        private static readonly Color MutedColor =
            Color.FromArgb(124, 135, 153);

        private Panel _contentHost = null!;
        private TableLayoutPanel _root = null!;
        private Label _pageTitle = null!;
        private Label _pageSubtitle = null!;

        private Panel _userAvatar = null!;
        private Label _userNameLabel = null!;
        private Label _userRoleLabel = null!;

        private readonly Dictionary<string, SidebarButton> _navButtons = new();

        private bool _isDragging;
        private Point _dragStart;
        private Point _formStart;

        public frmMain()
        {
            InitializeComponent();
            Controls.Clear();

            BuildShell();
            LanguageService.Apply(this);

            // The shell columns are already swapped for Persian;
            // mirroring the root again would flip it back to LTR.
            _root.RightToLeft = RightToLeft.No;

            ShowDashboard();
            StartIdleWatch();
        }

        private System.Windows.Forms.Timer? _idleTimer;
        private DateTime _lastActivity = DateTime.Now;

        // Lock the session after 15 idle minutes.
        private void StartIdleWatch()
        {
            try
            {
                _idleTimer = new System.Windows.Forms.Timer
                {
                    Interval = 30000
                };

                _idleTimer.Tick += (_, _) =>
                {
                    if ((DateTime.Now - _lastActivity).TotalMinutes < 15)
                        return;

                    _idleTimer?.Stop();
                    Program.UserData = null;
                    CurrentUserContext.Clear();
                    Close();
                };

                MouseMove += (_, _) => _lastActivity = DateTime.Now;
                KeyDown += (_, _) => _lastActivity = DateTime.Now;
                _idleTimer.Start();
            }
            catch (Exception ex)
            {
                Program.LogException(ex, "Start idle watch");
            }
        }

        private void BuildShell()
        {
            Text = "AssetTracker " + AppVersion.Display;
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.None;
            MinimumSize = new Size(1050, 700);
            Size = new Size(1440, 900);
            BackColor = CanvasColor;
            Font = new Font(AppFont.Name, 9.5F);
            DoubleBuffered = true;
            KeyPreview = true;

            var root = _root = new TableLayoutPanel
            {
                Name = "ShellRoot",
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                BackColor = CanvasColor
            };

            // Persian shell: sidebar sits on the right.
            if (LanguageService.IsRightToLeft)
            {
                root.ColumnStyles.Add(
                    new ColumnStyle(SizeType.Percent, 100));
                root.ColumnStyles.Add(
                    new ColumnStyle(SizeType.Absolute, 252));
            }
            else
            {
                root.ColumnStyles.Add(
                    new ColumnStyle(SizeType.Absolute, 252));
                root.ColumnStyles.Add(
                    new ColumnStyle(SizeType.Percent, 100));
            }

            root.RowStyles.Add(
                new RowStyle(SizeType.Percent, 100));

            var sidebar = BuildSidebar();

            var mainLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                BackColor = CanvasColor
            };

            mainLayout.RowStyles.Add(
                new RowStyle(SizeType.Absolute, 82));

            mainLayout.RowStyles.Add(
                new RowStyle(SizeType.Percent, 100));

            mainLayout.Controls.Add(BuildTopBar(), 0, 0);

            _contentHost = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = CanvasColor
            };

            mainLayout.Controls.Add(_contentHost, 0, 1);

            if (LanguageService.IsRightToLeft)
            {
                root.Controls.Add(mainLayout, 0, 0);
                root.Controls.Add(sidebar, 1, 0);
            }
            else
            {
                root.Controls.Add(sidebar, 0, 0);
                root.Controls.Add(mainLayout, 1, 0);
            }

            Controls.Add(root);

            KeyDown += (_, e) =>
            {
                if (e.KeyCode == Keys.Escape && WindowState != FormWindowState.Minimized)
                {
                    // Escape is intentionally not used for sign-out.
                }
            };
        }

        private Control BuildSidebar()
        {
            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3,
                BackColor = SidebarColor,
                Margin = Padding.Empty,
                Padding = Padding.Empty
            };

            layout.RowStyles.Add(
                new RowStyle(SizeType.Absolute, 108));

            layout.RowStyles.Add(
                new RowStyle(SizeType.Percent, 100));

            layout.RowStyles.Add(
                new RowStyle(SizeType.Absolute, 124));

            var brandPanel = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = SidebarColor
            };

            var logo = new Panel
            {
                Location = new Point(21, 28),
                Size = new Size(43, 43),
                BackColor = PrimaryColor
            };

            logo.Paint += (_, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;

                using var path = CreateRoundedPath(
                    new Rectangle(0, 0, logo.Width - 1, logo.Height - 1),
                    10);

                using var brush = new LinearGradientBrush(
                    logo.ClientRectangle,
                    Color.FromArgb(89, 126, 255),
                    Color.FromArgb(49, 80, 203),
                    LinearGradientMode.ForwardDiagonal);

                e.Graphics.FillPath(brush, path);

                TextRenderer.DrawText(
                    e.Graphics,
                    "AT",
                    new Font(AppFont.Name, 11F, FontStyle.Bold),
                    logo.ClientRectangle,
                    Color.White,
                    TextFormatFlags.HorizontalCenter |
                    TextFormatFlags.VerticalCenter);
            };

            var brandTitle = new Label
            {
                Text = "AssetTracker",
                Location = new Point(76, 29),
                Size = new Size(155, 24),
                Font = new Font(AppFont.Name, 12F, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = SidebarColor
            };

            var brandSubtitle = new Label
            {
                Text = "MANAGEMENT CONSOLE  " + AppVersion.Display,
                Location = new Point(77, 54),
                Size = new Size(155, 17),
                Font = new Font(AppFont.Name, 7F, FontStyle.Bold),
                ForeColor = Color.FromArgb(155, 169, 195),
                BackColor = SidebarColor
            };

            brandPanel.Controls.AddRange(new Control[]
            {
                logo, brandTitle, brandSubtitle
            });

            var navPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoScroll = true,
                BackColor = SidebarColor,
                Padding = new Padding(12),
                Margin = Padding.Empty
            };

            navPanel.Controls.Add(new Label
            {
                Text = "WORKSPACE",
                Size = new Size(215, 26),
                Font = new Font(AppFont.Name, 8F, FontStyle.Bold),
                ForeColor = Color.FromArgb(135, 150, 178),
                TextAlign = ContentAlignment.MiddleLeft,
                BackColor = SidebarColor,
                Margin = new Padding(7, 0, 0, 8)
            });

            AddNavigation(navPanel, "dashboard", "Overview", "▦",
                ShowDashboard);

            AddNavigation(navPanel, "people", "People", "♙",
                ShowPeople);

            AddNavigation(navPanel, "assets", "Assets", "▣",
                ShowAssets);

            AddNavigation(navPanel, "categories", "Categories", "▤",
                ShowCategories);

            AddNavigation(navPanel, "users", "Users & Roles", "⚿",
                ShowUsers);

            AddNavigation(navPanel, "reports", "Reports", "◷",
                ShowReports);

            AddNavigation(navPanel, "profile", "My profile", "☺",
                ShowProfile);

            AddNavigation(navPanel, "settings", "Settings", "⚙",
                ShowSettings);

            // Hide pages the signed-in user has no permission for.
            _navButtons["people"].Visible =
                CurrentUserContext.Has("Person.View");
            _navButtons["assets"].Visible =
                CurrentUserContext.Has("Equipment.View");
            _navButtons["categories"].Visible =
                CurrentUserContext.Has("EquipmentType.View");
            _navButtons["users"].Visible =
                CurrentUserContext.Has("User.View");
            _navButtons["reports"].Visible =
                CurrentUserContext.Has("Report.View");
            _navButtons["profile"].Visible =
                CurrentUserContext.Has("Profile.View");

            // Settings is infrastructure only.
            _navButtons["settings"].Visible =
                CurrentUserContext.Has("System.Settings") ||
                CurrentUserContext.Has("System.Backup") ||
                CurrentUserContext.Has("System.Restore") ||
                CurrentUserContext.Has("System.AuditLog");

            var footerPanel = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = SidebarColor
            };

            var separator = new Panel
            {
                Dock = DockStyle.Top,
                Height = 1,
                BackColor = Color.FromArgb(54, 67, 91)
            };

            var statusLabel = new Label
            {
                Text = "●  LIVE WORKSPACE",
                Location = new Point(20, 10),
                Size = new Size(210, 20),
                Font = new Font(AppFont.Name, 8F, FontStyle.Bold),
                ForeColor = Color.FromArgb(135, 205, 177),
                BackColor = SidebarColor
            };

            var statusSubtitle = new Label
            {
                Text = "Connected to local database",
                Location = new Point(20, 30),
                Size = new Size(210, 18),
                Font = new Font(AppFont.Name, 8F),
                ForeColor = Color.FromArgb(153, 165, 188),
                BackColor = SidebarColor
            };

            var logoutButton = new Button
            {
                Name = "LogoutButton",
                Text = "↪   Sign out",
                Location = new Point(15, 62),
                Size = new Size(218, 39),
                Font = new Font(AppFont.Name, 9F, FontStyle.Bold),
                ForeColor = Color.FromArgb(255, 190, 195),
                BackColor = Color.FromArgb(37, 49, 74),
                FlatStyle = FlatStyle.Flat,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(12, 0, 0, 0),
                Cursor = Cursors.Hand,
                UseVisualStyleBackColor = false
            };

            logoutButton.FlatAppearance.BorderSize = 0;
            logoutButton.FlatAppearance.MouseOverBackColor =
                Color.FromArgb(75, 43, 58);

            logoutButton.Click += (_, _) => Logout();

            footerPanel.Controls.AddRange(new Control[]
            {
                separator,
                statusLabel,
                statusSubtitle,
                logoutButton
            });

            layout.Controls.Add(brandPanel, 0, 0);
            layout.Controls.Add(navPanel, 0, 1);
            layout.Controls.Add(footerPanel, 0, 2);

            return layout;
        }

        private void AddNavigation(
            FlowLayoutPanel host,
            string key,
            string title,
            string icon,
            Action action)
        {
            var button = new SidebarButton(title, icon)
            {
                Width = 218,
                Height = 46,
                Margin = new Padding(0, 3, 0, 3)
            };

            button.Click += (_, _) => action();

            _navButtons[key] = button;
            host.Controls.Add(button);
        }

        private void SetActiveNavigation(string key)
        {
            foreach (var item in _navButtons)
                item.Value.IsActive = item.Key == key;
        }

        private Panel BuildTopBar()
        {
            var panel = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White
            };

            panel.Paint += (_, e) =>
            {
                using var pen = new Pen(
                    Color.FromArgb(231, 235, 243));

                e.Graphics.DrawLine(
                    pen,
                    0,
                    panel.Height - 1,
                    panel.Width,
                    panel.Height - 1);
            };

            _pageTitle = new Label
            {
                Text = "Overview",
                Location = new Point(27, 12),
                Size = new Size(400, 29),
                Font = new Font(AppFont.Name, 16F, FontStyle.Bold),
                ForeColor = TextColor,
                BackColor = Color.White
            };

            _pageSubtitle = new Label
            {
                Text = "Your asset operations at a glance",
                Location = new Point(29, 44),
                Size = new Size(450, 20),
                Font = new Font(AppFont.Name, 9F),
                ForeColor = MutedColor,
                BackColor = Color.White
            };

            _userAvatar = new Panel
            {
                Size = new Size(36, 36),
                BackColor = Color.FromArgb(235, 241, 255)
            };

            _userAvatar.Paint += (_, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;

                using var brush = new SolidBrush(
                    Color.FromArgb(235, 241, 255));

                e.Graphics.FillEllipse(
                    brush, 0, 0,
                    _userAvatar.Width - 1,
                    _userAvatar.Height - 1);

                TextRenderer.DrawText(
                    e.Graphics,
                    GetUserInitials(),
                    new Font(AppFont.Name, 10F, FontStyle.Bold),
                    _userAvatar.ClientRectangle,
                    PrimaryColor,
                    TextFormatFlags.HorizontalCenter |
                    TextFormatFlags.VerticalCenter);
            };

            _userNameLabel = new Label
            {
                AutoEllipsis = true,
                Size = new Size(130, 22),
                Font = new Font(AppFont.Name, 9F, FontStyle.Bold),
                ForeColor = TextColor,
                BackColor = Color.White,
                Text = GetUserDisplayName()
            };

            _userRoleLabel = new Label
            {
                Size = new Size(130, 18),
                Font = new Font(AppFont.Name, 8F),
                ForeColor = MutedColor,
                BackColor = Color.White,
                Text = GetUserRole()
            };

            var demoBadge = new Label
            {
                Text = "LIVE DATA",
                Size = new Size(92, 29),
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font(AppFont.Name, 8F, FontStyle.Bold),
                ForeColor = PrimaryColor,
                BackColor = Color.FromArgb(235, 241, 255)
            };

            var minimizeButton = CreateWindowButton("−");
            var maximizeButton = CreateWindowButton("□");
            var closeButton = CreateWindowButton("×");

            minimizeButton.Click += (_, _) =>
                WindowState = FormWindowState.Minimized;

            maximizeButton.Click += (_, _) =>
            {
                WindowState = WindowState == FormWindowState.Maximized
                    ? FormWindowState.Normal
                    : FormWindowState.Maximized;

                maximizeButton.Text =
                    WindowState == FormWindowState.Maximized ? "❐" : "□";
            };

            closeButton.Click += (_, _) => Close();

            panel.Controls.AddRange(new Control[]
            {
                _pageTitle,
                _pageSubtitle,
                _userAvatar,
                _userNameLabel,
                _userRoleLabel,
                demoBadge,
                minimizeButton,
                maximizeButton,
                closeButton
            });

            panel.Resize += (_, _) =>
            {
                bool showProfile = panel.ClientSize.Width >= 760;

                _userAvatar.Visible = showProfile;
                _userNameLabel.Visible = showProfile;
                _userRoleLabel.Visible = showProfile;

                _userAvatar.Location = new Point(
                    panel.ClientSize.Width - 460, 22);

                _userNameLabel.Location = new Point(
                    panel.ClientSize.Width - 414, 18);

                _userRoleLabel.Location = new Point(
                    panel.ClientSize.Width - 414, 41);

                demoBadge.Location = new Point(
                    panel.ClientSize.Width - 273, 27);

                minimizeButton.Location = new Point(
                    panel.ClientSize.Width - 162, 25);

                maximizeButton.Location = new Point(
                    panel.ClientSize.Width - 120, 25);

                closeButton.Location = new Point(
                    panel.ClientSize.Width - 78, 25);
            };

            panel.MouseDown += Window_MouseDown;
            panel.MouseMove += Window_MouseMove;
            panel.MouseUp += Window_MouseUp;

            _pageTitle.MouseDown += Window_MouseDown;
            _pageTitle.MouseMove += Window_MouseMove;
            _pageTitle.MouseUp += Window_MouseUp;

            _pageSubtitle.MouseDown += Window_MouseDown;
            _pageSubtitle.MouseMove += Window_MouseMove;
            _pageSubtitle.MouseUp += Window_MouseUp;

            return panel;
        }

        private Button CreateWindowButton(string text)
        {
            var button = new Button
            {
                Text = text,
                Size = new Size(34, 31),
                Location = new Point(0, 25),
                Font = new Font(AppFont.Name, 12F),
                ForeColor = TextColor,
                BackColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                UseVisualStyleBackColor = false,
                Cursor = Cursors.Hand,
                TabStop = false
            };

            button.FlatAppearance.BorderSize = 0;
            button.FlatAppearance.MouseOverBackColor =
                Color.FromArgb(239, 242, 248);

            return button;
        }

        // ------------------------------------------------------------
        // User information
        // ------------------------------------------------------------

        private static string GetUserDisplayName()
        {
            return string.IsNullOrWhiteSpace(
                    CurrentUserContext.DisplayName)
                ? CurrentUserContext.Username
                : CurrentUserContext.DisplayName;
        }

        private static string GetUserRole()
        {
            return CurrentUserContext.Roles.Count == 0
                ? "Signed in"
                : string.Join(", ", CurrentUserContext.Roles);
        }

        private static string GetUserInitials()
        {
            string name = GetUserDisplayName();

            string[] parts = name.Split(
                ' ',
                StringSplitOptions.RemoveEmptyEntries);

            if (parts.Length >= 2)
            {
                return string.Concat(
                    parts[0][0],
                    parts[^1][0]).ToUpperInvariant();
            }

            return name.Length >= 2
                ? name.Substring(0, 2).ToUpperInvariant()
                : name.ToUpperInvariant();
        }

        // ------------------------------------------------------------
        // Navigation and logout
        // ------------------------------------------------------------

        private void SetPage(string title, string subtitle)
        {
            _pageTitle.Text = LanguageService.T(title);
            _pageSubtitle.Text = LanguageService.T(subtitle);
        }

        private void ShowDashboard()
        {
            SetPage("Overview", $"Welcome back, {GetUserDisplayName()}");
            SetActiveNavigation("dashboard");

            ShowView(new DashboardView(
                ShowPeople,
                ShowAssets,
                ShowReports));
        }

        private void ShowAssets()
        {
            SetPage("Assets", "Equipment, assignment, and returns");
            SetActiveNavigation("assets");

            ShowView(new EquipmentListView());
        }

        private void ShowPeople()
        {
            SetPage("People", "Manage people and access records");
            SetActiveNavigation("people");

            ShowView(new PersonListView());
        }

        private void ShowCategories()
        {
            SetPage("Categories", "Equipment types and statuses");
            SetActiveNavigation("categories");

            ShowView(new CategoriesView());
        }

        private void ShowUsers()
        {
            SetPage("Users & Roles", "Accounts, roles, and permissions");
            SetActiveNavigation("users");

            ShowView(new UsersView());
        }

        private void ShowReports()
        {
            SetPage("Reports", "Summaries, history, and export");
            SetActiveNavigation("reports");

            ShowView(new ReportsView());
        }

        private void ShowProfile()
        {
            SetPage("My profile", "Your info and password");
            SetActiveNavigation("profile");

            ShowView(new ProfileView());
        }

        private void ShowSettings()
        {
            SetPage("Settings", "Backup, logs, and infrastructure");
            SetActiveNavigation("settings");

            ShowView(new SettingsView());
        }

        private void ShowView(UserControl view)
        {
            LanguageService.Apply(view);
            try
            {
            _contentHost.SuspendLayout();

            try
            {
                while (_contentHost.Controls.Count > 0)
                {
                    Control oldControl = _contentHost.Controls[0];

                    _contentHost.Controls.RemoveAt(0);
                    oldControl.Dispose();
                }

                view.Dock = DockStyle.Fill;
                _contentHost.Controls.Add(view);
                view.BringToFront();
            }
            finally
            {
                _contentHost.ResumeLayout(true);
            }
            }
            catch (Exception ex)
            {
                Program.LogException(ex, "Navigation");

                LocalizedMessageBox.Show(
                    "This page could not be opened. Check the Logs folder.",
                    "AssetTracker",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
            }
        }

        private void Logout()
        {
            DialogResult answer = LocalizedMessageBox.Show(
                this,
                "Are you sure you want to sign out?",
                "Confirm Sign Out",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (answer != DialogResult.Yes)
                return;

            // Clear the in-memory user session.
            Program.UserData = null;
            CurrentUserContext.Clear();

            Close();
        }

        // ------------------------------------------------------------
        // Window dragging
        // ------------------------------------------------------------

        private void Window_MouseDown(object? sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left ||
                WindowState == FormWindowState.Maximized)
            {
                return;
            }

            _isDragging = true;
            _dragStart = Cursor.Position;
            _formStart = Location;
        }

        private void Window_MouseMove(object? sender, MouseEventArgs e)
        {
            if (!_isDragging)
                return;

            Point current = Cursor.Position;

            Location = new Point(
                _formStart.X + current.X - _dragStart.X,
                _formStart.Y + current.Y - _dragStart.Y);
        }

        private void Window_MouseUp(object? sender, MouseEventArgs e)
        {
            _isDragging = false;
        }

        private static GraphicsPath CreateRoundedPath(
            Rectangle bounds, int radius)
        {
            var path = new GraphicsPath();

            if (bounds.Width <= 0 || bounds.Height <= 0)
                return path;

            radius = Math.Max(
                1, Math.Min(radius,
                Math.Min(bounds.Width, bounds.Height) / 2));

            int diameter = radius * 2;

            path.AddArc(
                bounds.X, bounds.Y, diameter, diameter, 180, 90);

            path.AddArc(
                bounds.Right - diameter, bounds.Y,
                diameter, diameter, 270, 90);

            path.AddArc(
                bounds.Right - diameter, bounds.Bottom - diameter,
                diameter, diameter, 0, 90);

            path.AddArc(
                bounds.X, bounds.Bottom - diameter,
                diameter, diameter, 90, 90);

            path.CloseFigure();

            return path;
        }

        // ------------------------------------------------------------
        // Dashboard view
        // ------------------------------------------------------------

        private sealed class DashboardView : UserControl
        {
            private readonly Panel _scrollPanel;
            private readonly Panel _canvas;

            private readonly MetricCard[] _metrics;
            private readonly BarChartPanel _barChart;
            private readonly ComboBox _chartRangeCombo;
            private readonly Label _chartDetailLabel;
            private string[] _monthlyLabels = Array.Empty<string>();
            private int[] _monthlyValues = Array.Empty<int>();
            private readonly DonutChartPanel _donutChart;
            private readonly Label _rangeLabel;
            private readonly List<ActivityRow> _activityRows = new();
            private readonly DashboardCard _trendCard;
            private readonly DashboardCard _statusCard;
            private readonly DashboardCard _activityCard;
            private readonly DashboardCard _quickActionsCard;

            private readonly Action _onManagePeople;
            private readonly Action _onShowAssets;
            private readonly Action _onShowReports;
            private readonly Button _refreshButton;
            private readonly ToolTip _toolTip = new();

            public DashboardView(
                Action onManagePeople,
                Action onShowAssets,
                Action onShowReports)
            {
                _onManagePeople = onManagePeople;
                _onShowAssets = onShowAssets;
                _onShowReports = onShowReports;

                Dock = DockStyle.Fill;
                BackColor = CanvasColor;

                _scrollPanel = new Panel
                {
                    Dock = DockStyle.Fill,
                    AutoScroll = true,
                    BackColor = CanvasColor
                };

                _canvas = new Panel
                {
                    BackColor = CanvasColor
                };

                var introTitle = new Label
                {
                    Text = "Workspace overview",
                    Location = new Point(0, 0),
                    Size = new Size(420, 26),
                    Font = new Font(AppFont.Name, 12F, FontStyle.Bold),
                    ForeColor = TextColor,
                    BackColor = CanvasColor
                };

                var introSubtitle = new Label
                {
                    Text = "Key metrics and recent activity",
                    Location = new Point(1, 27),
                    Size = new Size(420, 20),
                    Font = new Font(AppFont.Name, 9F),
                    ForeColor = MutedColor,
                    BackColor = CanvasColor
                };

                _rangeLabel = new Label
                {
                    Text = "LIVE DATA  •  LAST 6 MONTHS",
                    Size = new Size(225, 23),
                    TextAlign = ContentAlignment.MiddleRight,
                    Font = new Font(AppFont.Name, 8F, FontStyle.Bold),
                    ForeColor = MutedColor,
                    BackColor = CanvasColor
                };

                _metrics = new[]
                {
                    new MetricCard(
                        "Total assets", "0",
                        "Loading...", "▣",
                        Color.FromArgb(75, 105, 232),
                        Color.FromArgb(237, 241, 255)),

                    new MetricCard(
                        "Assigned assets", "0",
                        "Loading...", "↗",
                        Color.FromArgb(28, 165, 136),
                        Color.FromArgb(230, 248, 242)),

                    new MetricCard(
                        "Available assets", "0",
                        "Loading...", "✓",
                        Color.FromArgb(222, 147, 56),
                        Color.FromArgb(255, 245, 231)),

                    new MetricCard(
                        "People", "0",
                        "Loading...", "♙",
                        Color.FromArgb(139, 90, 210),
                        Color.FromArgb(245, 237, 255))
                };

                _barChart = new BarChartPanel();
                _donutChart = new DonutChartPanel();

                _trendCard = CreateChartCard(
                    "Asset assignments",
                    "Transactions per month",
                    _barChart);

                _chartRangeCombo = new ComboBox
                {
                    DropDownStyle = ComboBoxStyle.DropDownList,
                    Size = new Size(110, 26),
                    Font = new Font(AppFont.Name, 8.5F)
                };
                _chartRangeCombo.Items.AddRange(new object[]
                {
                    "Last 3 months", "Last 6 months", "Last 12 months"
                });
                _chartRangeCombo.SelectedIndex = 1;
                _chartRangeCombo.SelectedIndexChanged +=
                    (_, _) => ApplyChartRange();

                _chartDetailLabel = new Label
                {
                    Text = "Select a bar to see its value",
                    Font = new Font(AppFont.Name, 8.5F, FontStyle.Bold),
                    ForeColor = PrimaryColor,
                    BackColor = Color.White,
                    Size = new Size(260, 20)
                };

                _barChart.BarSelected += (_, _) =>
                {
                    _chartDetailLabel.Text =
                        $"{_barChart.SelectedLabel}: " +
                        LanguageService.T(
                            $"{_barChart.SelectedValue} transactions");
                };

                _trendCard.Controls.Add(_chartRangeCombo);
                _trendCard.Controls.Add(_chartDetailLabel);
                _chartRangeCombo.BringToFront();
                _chartDetailLabel.BringToFront();
                _trendCard.Resize += (_, _) =>
                {
                    // Opposite side from the card title.
                    _chartRangeCombo.Location = new Point(
                        LanguageService.IsRightToLeft
                            ? 17
                            : Math.Max(20,
                                _trendCard.ClientSize.Width - 135),
                        14);
                    _chartDetailLabel.Location = new Point(20,
                        Math.Max(70, _trendCard.ClientSize.Height - 24));
                };

                _statusCard = CreateChartCard(
                    "Asset status",
                    "Distribution by current status",
                    _donutChart);

                _activityCard = BuildActivityCard();
                _quickActionsCard = BuildQuickActionsCard();

                _refreshButton = new Button
                {
                    Text = "↻  Refresh",
                    Size = new Size(105, 30),
                    Font = new Font(AppFont.Name, 9F, FontStyle.Bold),
                    ForeColor = PrimaryColor,
                    BackColor = Color.White,
                    FlatStyle = FlatStyle.Flat,
                    Cursor = Cursors.Hand,
                    UseVisualStyleBackColor = false
                };

                _refreshButton.FlatAppearance.BorderColor =
                    Color.FromArgb(220, 227, 240);

                _refreshButton.Click += async (_, _) =>
                    await LoadDashboardAsync();

                _toolTip.SetToolTip(
                    _refreshButton, "Reload live data from the database");

                _canvas.Controls.AddRange(new Control[]
                {
                    introTitle,
                    introSubtitle,
                    _rangeLabel,
                    _refreshButton,
                    _trendCard,
                    _statusCard,
                    _activityCard,
                    _quickActionsCard
                });

                foreach (MetricCard metric in _metrics)
                    _canvas.Controls.Add(metric);

                _scrollPanel.Controls.Add(_canvas);
                Controls.Add(_scrollPanel);

                _scrollPanel.Resize += (_, _) => LayoutDashboard();

                LayoutDashboard();

                _ = LoadDashboardAsync();

                void UpdateRangePosition()
                {
                    _refreshButton.Location = new Point(
                        _canvas.Width - _refreshButton.Width, 0);

                    _rangeLabel.Location = new Point(
                        _canvas.Width - _refreshButton.Width
                            - _rangeLabel.Width - 10, 4);
                }

                WireClicks();
                UpdateRangePosition();

                _scrollPanel.Resize += (_, _) => UpdateRangePosition();
            }

            // Cards and charts act like shortcuts to their pages.
            // Child controls get the handler too, so every pixel clicks.
            private void WireClicks()
            {
                WireClick(_metrics[0], _onShowAssets);
                WireClick(_metrics[1], _onShowAssets);
                WireClick(_metrics[2], _onShowAssets);
                WireClick(_metrics[3], _onManagePeople);

                WireClick(_statusCard, _onShowAssets);
                WireClick(_activityCard, _onShowAssets);

                foreach (MetricCard metric in _metrics)
                    metric.Cursor = Cursors.Hand;

                _statusCard.Cursor = Cursors.Hand;
                _activityCard.Cursor = Cursors.Hand;

                _toolTip.SetToolTip(_metrics[0], "Open assets");
                _toolTip.SetToolTip(_metrics[1], "Open assets");
                _toolTip.SetToolTip(_metrics[2], "Open assets");
                _toolTip.SetToolTip(_metrics[3], "Open people");
                _toolTip.SetToolTip(_statusCard, "Open assets");
                _toolTip.SetToolTip(_activityCard, "Open assets");
            }

            private static void WireClick(Control control, Action action)
            {
                if (control is ComboBox or Button or TextBox or
                    DataGridView or BarChartPanel)
                {
                    return;
                }

                control.Cursor = Cursors.Hand;
                control.Click += (_, _) => action();

                foreach (Control child in control.Controls)
                    WireClick(child, action);
            }

            private void ApplyChartRange()
            {
                int months = _chartRangeCombo.SelectedIndex switch
                {
                    0 => 3,
                    2 => 12,
                    _ => 6
                };

                _barChart.SetData(
                    _monthlyLabels.TakeLast(months).ToArray(),
                    _monthlyValues.TakeLast(months).ToArray());
            }

            private async Task LoadDashboardAsync()
            {
                _refreshButton.Enabled = false;
                _refreshButton.Text = LanguageService.T("Loading...");

                try
                {
                    var service = Program.ServiceProvider
                        .GetRequiredService<IDashboardService>();

                    DashboardDto data = await service.GetDashboardAsync();

                    if (IsDisposed)
                        return;

                    _metrics[0].SetValue(
                        data.TotalAssets.ToString("N0"),
                        data.AssetsAddedThisMonth > 0
                            ? $"↑  +{data.AssetsAddedThisMonth} this month"
                            : "No new assets this month");

                    _metrics[1].SetValue(
                        data.AssignedAssets.ToString("N0"),
                        data.AssignmentsThisMonth > 0
                            ? $"↑  +{data.AssignmentsThisMonth} transactions this month"
                            : "No transactions this month");

                    _metrics[2].SetValue(
                        data.AvailableAssets.ToString("N0"),
                        data.AvailableAssets > 0
                            ? "Ready to assign"
                            : "None available");

                    _metrics[3].SetValue(
                        data.TotalPeople.ToString("N0"),
                        data.PeopleAddedThisMonth > 0
                            ? $"↑  +{data.PeopleAddedThisMonth} this month"
                            : "No new people this month");

                    _monthlyLabels = data.MonthlyAssignments
                        .Select(x => x.Label).ToArray();
                    _monthlyValues = data.MonthlyAssignments
                        .Select(x => x.Count).ToArray();
                    ApplyChartRange();

                    var topStatuses = data.StatusDistribution.Take(3).ToList();
                    int otherCount = data.StatusDistribution
                        .Skip(3)
                        .Sum(x => x.Count);

                    if (otherCount > 0)
                    {
                        topStatuses.Add(new StatusDistributionDto
                        {
                            StatusName = "Other",
                            Count = otherCount
                        });
                    }

                    _donutChart.SetData(
                        topStatuses.Select(x => x.StatusName).ToArray(),
                        topStatuses.Select(x => x.Count).ToArray());

                    SetRecentActivities(data.RecentActivities);
                }
                catch (Exception ex)
                {
                    Program.LogException(ex, "Dashboard load");

                    if (IsDisposed)
                        return;

                    _rangeLabel.Text = LanguageService.T("COULD NOT LOAD LIVE DATA");

                    SetRecentActivities(new List<RecentActivityDto>
                    {
                        new()
                        {
                            Title = "Dashboard data unavailable",
                            Detail = "Check the database connection",
                            OccurredAt = DateTime.Now
                        }
                    });
                }
                finally
                {
                    if (!IsDisposed)
                    {
                        _refreshButton.Enabled = true;
                        _refreshButton.Text = LanguageService.T("↻  Refresh");
                    }
                }
            }

            private void SetRecentActivities(List<RecentActivityDto> activities)
            {
                foreach (ActivityRow row in _activityRows)
                {
                    _activityCard.Controls.Remove(row);
                    row.Dispose();
                }

                _activityRows.Clear();

                Color[] accents =
                {
                    Color.FromArgb(75, 105, 232),
                    Color.FromArgb(28, 165, 136),
                    Color.FromArgb(139, 90, 210),
                    Color.FromArgb(222, 147, 56)
                };

                if (activities.Count == 0)
                {
                    activities = new List<RecentActivityDto>
                    {
                        new()
                        {
                            Title = "No activity yet",
                            Detail = "Register people and assets to get started",
                            OccurredAt = DateTime.Now
                        }
                    };
                }

                for (int i = 0; i < activities.Count; i++)
                {
                    var row = new ActivityRow(
                        activities[i].Title,
                        activities[i].Detail,
                        FormatRelativeTime(activities[i].OccurredAt),
                        accents[i % accents.Length]);

                    WireClick(row, _onShowAssets);

                    _activityRows.Add(row);
                    _activityCard.Controls.Add(row);
                }

                LayoutActivityRows();
            }

            private void LayoutActivityRows()
            {
                if (_activityCard == null)
                    return;

                for (int i = 0; i < _activityRows.Count; i++)
                {
                    _activityRows[i].Location = new Point(18, 69 + i * 40);

                    _activityRows[i].Size = new Size(
                        Math.Max(100, _activityCard.ClientSize.Width - 36),
                        38);
                }
            }

            private static string FormatRelativeTime(DateTime occurredAt)
            {
                TimeSpan elapsed = DateTime.Now - occurredAt;

                if (elapsed.TotalMinutes < 1)
                    return "Just now";

                if (elapsed.TotalMinutes < 60)
                    return $"{(int)elapsed.TotalMinutes} min ago";

                if (elapsed.TotalHours < 24)
                    return $"{(int)elapsed.TotalHours} hour(s) ago";

                if (elapsed.TotalDays < 2)
                    return "Yesterday";

                if (elapsed.TotalDays < 30)
                    return $"{(int)elapsed.TotalDays} days ago";

                return LanguageService.FormatDate(occurredAt);
            }

            private void LayoutDashboard()
            {
                int width = Math.Max(
                    650, _scrollPanel.ClientSize.Width - 48);

                _canvas.Location = new Point(24, 18);
                _canvas.Size = new Size(width, 770);

                int gap = 12;
                int metricWidth = (width - gap * 3) / 4;

                for (int i = 0; i < _metrics.Length; i++)
                {
                    _metrics[i].Location = new Point(
                        i * (metricWidth + gap), 58);

                    _metrics[i].Size = new Size(metricWidth, 124);
                }

                int chartGap = 14;
                int trendWidth = (int)((width - chartGap) * 0.59);
                int statusWidth = width - chartGap - trendWidth;

                _trendCard.Location = new Point(0, 196);
                _trendCard.Size = new Size(trendWidth, 294);

                _statusCard.Location = new Point(
                    trendWidth + chartGap, 196);

                _statusCard.Size = new Size(statusWidth, 294);

                int activityWidth = (int)((width - chartGap) * 0.59);
                int quickWidth = width - chartGap - activityWidth;

                _activityCard.Location = new Point(0, 506);
                _activityCard.Size = new Size(activityWidth, 246);

                _quickActionsCard.Location = new Point(
                    activityWidth + chartGap, 506);

                _quickActionsCard.Size = new Size(quickWidth, 246);

                _scrollPanel.AutoScrollMinSize = new Size(0, 810);
            }

            private DashboardCard CreateChartCard(
                string title,
                string subtitle,
                Control chart)
            {
                var card = new DashboardCard();

                var titleLabel = new Label
                {
                    Text = title,
                    Location = new Point(19, 16),
                    Size = new Size(320, 25),
                    Font = new Font(AppFont.Name, 11F, FontStyle.Bold),
                    ForeColor = TextColor,
                    BackColor = Color.White
                };

                var subtitleLabel = new Label
                {
                    Text = subtitle,
                    Location = new Point(20, 42),
                    Size = new Size(340, 19),
                    Font = new Font(AppFont.Name, 8.5F),
                    ForeColor = MutedColor,
                    BackColor = Color.White
                };

                var chartHost = new Panel
                {
                    Location = new Point(17, 67),
                    Size = new Size(300, 200),
                    BackColor = Color.White
                };

                chart.Dock = DockStyle.Fill;
                chartHost.Controls.Add(chart);

                card.Controls.AddRange(new Control[]
                {
                    titleLabel, subtitleLabel, chartHost
                });

                card.Resize += (_, _) =>
                {
                    titleLabel.Width = Math.Max(
                        180, card.ClientSize.Width - 38);

                    subtitleLabel.Width = Math.Max(
                        180, card.ClientSize.Width - 38);

                    chartHost.Location = new Point(17, 68);

                    chartHost.Size = new Size(
                        Math.Max(80, card.ClientSize.Width - 34),
                        Math.Max(100, card.ClientSize.Height - 83));
                };

                return card;
            }

            private DashboardCard BuildActivityCard()
            {
                var card = new DashboardCard();

                card.Controls.Add(new Label
                {
                    Text = "Recent activity",
                    Location = new Point(19, 15),
                    Size = new Size(300, 25),
                    Font = new Font(AppFont.Name, 11F, FontStyle.Bold),
                    ForeColor = TextColor,
                    BackColor = Color.White
                });

                card.Controls.Add(new Label
                {
                    Text = "Latest records from your workspace",
                    Location = new Point(20, 41),
                    Size = new Size(340, 19),
                    Font = new Font(AppFont.Name, 8.5F),
                    ForeColor = MutedColor,
                    BackColor = Color.White
                });

                var loadingRow = new ActivityRow(
                    "Loading activity...",
                    "Reading the latest records",
                    "",
                    Color.FromArgb(75, 105, 232));

                _activityRows.Add(loadingRow);
                card.Controls.Add(loadingRow);

                card.Resize += (_, _) => LayoutActivityRows();

                return card;
            }

            private DashboardCard BuildQuickActionsCard()
            {
                var card = new DashboardCard();

                card.Controls.Add(new Label
                {
                    Text = "Quick actions",
                    Location = new Point(19, 15),
                    Size = new Size(250, 25),
                    Font = new Font(AppFont.Name, 11F, FontStyle.Bold),
                    ForeColor = TextColor,
                    BackColor = Color.White
                });

                card.Controls.Add(new Label
                {
                    Text = "Jump straight into a task",
                    Location = new Point(20, 41),
                    Size = new Size(280, 19),
                    Font = new Font(AppFont.Name, 8.5F),
                    ForeColor = MutedColor,
                    BackColor = Color.White
                });

                var peopleButton = CreateActionButton("♙   Manage people   →");
                var assetsButton = CreateActionButton("▣   Browse assets   →");
                var reportsButton = CreateActionButton("▤   View reports   →");

                peopleButton.Click += (_, _) => _onManagePeople();
                assetsButton.Click += (_, _) => _onShowAssets();
                reportsButton.Click += (_, _) => _onShowReports();

                card.Controls.AddRange(new Control[]
                {
                    peopleButton, assetsButton, reportsButton
                });

                card.Resize += (_, _) =>
                {
                    int buttonWidth = Math.Max(
                        150, card.ClientSize.Width - 36);

                    peopleButton.Location = new Point(18, 72);
                    peopleButton.Size = new Size(buttonWidth, 42);

                    assetsButton.Location = new Point(18, 121);
                    assetsButton.Size = new Size(buttonWidth, 42);

                    reportsButton.Location = new Point(18, 170);
                    reportsButton.Size = new Size(buttonWidth, 42);
                };

                return card;
            }

            private static Button CreateActionButton(string title)
            {
                var button = new Button
                {
                    Text = title,
                    Size = new Size(250, 42),
                    BackColor = Color.FromArgb(248, 250, 254),
                    ForeColor = TextColor,
                    Font = new Font(AppFont.Name, 9F, FontStyle.Bold),
                    TextAlign = ContentAlignment.MiddleLeft,
                    Padding = new Padding(10, 0, 0, 0),
                    FlatStyle = FlatStyle.Flat,
                    Cursor = Cursors.Hand,
                    UseVisualStyleBackColor = false
                };

                button.FlatAppearance.BorderSize = 1;
                button.FlatAppearance.BorderColor =
                    Color.FromArgb(228, 233, 242);

                button.FlatAppearance.MouseOverBackColor =
                    Color.FromArgb(238, 243, 255);

                return button;
            }
        }

        // ------------------------------------------------------------
        // Sidebar button
        // ------------------------------------------------------------

        private sealed class SidebarButton : Button
        {
            private readonly string _caption;
            private readonly string _icon;
            private bool _isHovered;
            private bool _isActive;

            [DefaultValue(false)]
            public bool IsActive
            {
                get => _isActive;
                set
                {
                    if (_isActive == value)
                        return;

                    _isActive = value;
                    Invalidate();
                }
            }

            public SidebarButton(string caption, string icon)
            {
                _caption = caption;
                _icon = icon;

                FlatStyle = FlatStyle.Flat;
                FlatAppearance.BorderSize = 0;
                BackColor = SidebarColor;
                ForeColor = Color.White;
                Font = new Font(AppFont.Name, 9.5F);
                Cursor = Cursors.Hand;
                Text = string.Empty;
                UseVisualStyleBackColor = false;

                SetStyle(
                    ControlStyles.UserPaint |
                    ControlStyles.AllPaintingInWmPaint |
                    ControlStyles.OptimizedDoubleBuffer |
                    ControlStyles.ResizeRedraw,
                    true);
            }

            protected override void OnMouseEnter(EventArgs e)
            {
                base.OnMouseEnter(e);
                _isHovered = true;
                Invalidate();
            }

            protected override void OnMouseLeave(EventArgs e)
            {
                base.OnMouseLeave(e);
                _isHovered = false;
                Invalidate();
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                e.Graphics.Clear(SidebarColor);

                if (_isActive || _isHovered)
                {
                    using var path = CreateRoundedPath(
                        new Rectangle(1, 1, Width - 3, Height - 3), 9);

                    using var brush = new SolidBrush(
                        _isActive
                            ? Color.FromArgb(46, 64, 98)
                            : Color.FromArgb(34, 49, 76));

                    e.Graphics.FillPath(brush, path);
                }

                if (_isActive)
                {
                    using var accentBrush = new SolidBrush(PrimaryColor);

                    e.Graphics.FillRectangle(
                        accentBrush, 1, 10, 3, Height - 20);
                }

                TextRenderer.DrawText(
                    e.Graphics,
                    _icon,
                    new Font("Segoe UI Symbol", 15F),
                    new Rectangle(13, 0, 35, Height),
                    _isActive
                        ? Color.FromArgb(145, 172, 255)
                        : Color.FromArgb(171, 184, 207),
                    TextFormatFlags.HorizontalCenter |
                    TextFormatFlags.VerticalCenter);

                TextRenderer.DrawText(
                    e.Graphics,
                    LanguageService.T(_caption),
                    new Font(
                        AppFont.Name, 9.5F,
                        _isActive ? FontStyle.Bold : FontStyle.Regular),
                    new Rectangle(57, 0, Width - 70, Height),
                    _isActive ? Color.White : Color.FromArgb(205, 214, 231),
                    TextFormatFlags.Left |
                    TextFormatFlags.VerticalCenter |
                    TextFormatFlags.SingleLine);
            }
        }

        // ------------------------------------------------------------
        // Dashboard cards
        // ------------------------------------------------------------

        private sealed class DashboardCard : Panel
        {
            public DashboardCard()
            {
                BackColor = Color.White;

                SetStyle(
                    ControlStyles.UserPaint |
                    ControlStyles.AllPaintingInWmPaint |
                    ControlStyles.OptimizedDoubleBuffer |
                    ControlStyles.ResizeRedraw,
                    true);
            }

            protected override void OnPaintBackground(PaintEventArgs e)
            {
                using var brush = new SolidBrush(
                    Parent?.BackColor ?? CanvasColor);

                e.Graphics.FillRectangle(brush, ClientRectangle);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                base.OnPaint(e);

                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;

                using var path = CreateRoundedPath(
                    new Rectangle(0, 0, Width - 1, Height - 1), 13);

                using var brush = new SolidBrush(Color.White);

                using var pen = new Pen(
                    Color.FromArgb(230, 234, 242));

                e.Graphics.FillPath(brush, path);
                e.Graphics.DrawPath(pen, path);
            }
        }

        private sealed class MetricCard : Panel
        {
            private readonly string _title;
            private string _value;
            private string _change;
            private readonly string _icon;
            private readonly Color _accent;
            private readonly Color _iconBackground;
            private bool _isHovered;

            public MetricCard(
                string title,
                string value,
                string change,
                string icon,
                Color accent,
                Color iconBackground)
            {
                _title = title;
                _value = value;
                _change = change;
                _icon = icon;
                _accent = accent;
                _iconBackground = iconBackground;

                BackColor = Color.White;

                SetStyle(
                    ControlStyles.UserPaint |
                    ControlStyles.AllPaintingInWmPaint |
                    ControlStyles.OptimizedDoubleBuffer |
                    ControlStyles.ResizeRedraw,
                    true);
            }

            public void SetValue(string value, string change)
            {
                _value = value;
                _change = change;
                Invalidate();
            }

            protected override void OnMouseEnter(EventArgs e)
            {
                base.OnMouseEnter(e);
                _isHovered = true;
                Invalidate();
            }

            protected override void OnMouseLeave(EventArgs e)
            {
                base.OnMouseLeave(e);
                _isHovered = false;
                Invalidate();
            }

            protected override void OnPaintBackground(PaintEventArgs e)
            {
                using var brush = new SolidBrush(
                    Parent?.BackColor ?? CanvasColor);

                e.Graphics.FillRectangle(brush, ClientRectangle);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                base.OnPaint(e);

                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;

                using var path = CreateRoundedPath(
                    new Rectangle(0, 0, Width - 1, Height - 1), 12);

                using var brush = new SolidBrush(Color.White);
                using var borderPen = new Pen(
                    _isHovered
                        ? _accent
                        : Color.FromArgb(230, 234, 242),
                    _isHovered ? 1.8F : 1F);

                e.Graphics.FillPath(brush, path);
                e.Graphics.DrawPath(borderPen, path);

                var iconBounds = new Rectangle(
                    Math.Max(Width - 57, 8), 15, 39, 39);

                using var iconPath = CreateRoundedPath(iconBounds, 10);
                using var iconBrush = new SolidBrush(_iconBackground);

                e.Graphics.FillPath(iconBrush, iconPath);

                TextRenderer.DrawText(
                    e.Graphics,
                    _icon,
                    new Font("Segoe UI Symbol", 15F),
                    iconBounds,
                    _accent,
                    TextFormatFlags.HorizontalCenter |
                    TextFormatFlags.VerticalCenter);

                TextRenderer.DrawText(
                    e.Graphics,
                    LanguageService.T(_title),
                    new Font(AppFont.Name, 9F),
                    new Rectangle(17, 15, Math.Max(75, Width - 82), 27),
                    MutedColor,
                    TextFormatFlags.Left |
                    TextFormatFlags.VerticalCenter |
                    TextFormatFlags.SingleLine);

                TextRenderer.DrawText(
                    e.Graphics,
                    _value,
                    new Font(AppFont.Name, 23F, FontStyle.Bold),
                    new Rectangle(17, 43, Width - 30, 38),
                    TextColor,
                    TextFormatFlags.Left |
                    TextFormatFlags.VerticalCenter |
                    TextFormatFlags.SingleLine);

                TextRenderer.DrawText(
                    e.Graphics,
                    LanguageService.T(_change),
                    new Font(AppFont.Name, 8F, FontStyle.Bold),
                    new Rectangle(17, 88, Width - 25, 23),
                    _change.StartsWith("↑")
                        ? Color.FromArgb(30, 155, 111)
                        : _accent,
                    TextFormatFlags.Left |
                    TextFormatFlags.VerticalCenter |
                    TextFormatFlags.SingleLine |
                    TextFormatFlags.EndEllipsis);
            }
        }

        // ------------------------------------------------------------
        // Bar chart
        // ------------------------------------------------------------

        private sealed class BarChartPanel : Panel
        {
            private string[] _labels = Array.Empty<string>();
            private int[] _values = Array.Empty<int>();
            private int _selectedIndex = -1;
            private int _hoverIndex = -1;

            public event EventHandler? BarSelected;
            public string SelectedLabel =>
                _selectedIndex >= 0 ? _labels[_selectedIndex] : string.Empty;
            public int SelectedValue =>
                _selectedIndex >= 0 ? _values[_selectedIndex] : 0;

            public void SetData(string[] labels, int[] values)
            {
                _labels = labels;
                _values = values;
                _selectedIndex = -1;
                Invalidate();
            }

            protected override void OnMouseMove(MouseEventArgs e)
            {
                base.OnMouseMove(e);

                if (_values.Length == 0)
                    return;

                float step = (Width - 50) / (float)_values.Length;
                int index = (int)((e.X - 38) / step);
                index = index < 0 || index >= _values.Length ? -1 : index;

                if (index != _hoverIndex)
                {
                    _hoverIndex = index;
                    Cursor = index >= 0 ? Cursors.Hand : Cursors.Default;
                    Invalidate();
                }
            }

            protected override void OnMouseLeave(EventArgs e)
            {
                base.OnMouseLeave(e);
                _hoverIndex = -1;
                Invalidate();
            }

            protected override void OnMouseClick(MouseEventArgs e)
            {
                base.OnMouseClick(e);

                if (_values.Length == 0)
                    return;

                float step = (Width - 50) / (float)_values.Length;
                int index = (int)((e.X - 38) / step);

                if (index < 0 || index >= _values.Length)
                    return;

                _selectedIndex = index;
                Invalidate();
                BarSelected?.Invoke(this, EventArgs.Empty);
            }

            public BarChartPanel()
            {
                BackColor = Color.White;
                DoubleBuffered = true;

                SetStyle(
                    ControlStyles.UserPaint |
                    ControlStyles.AllPaintingInWmPaint |
                    ControlStyles.OptimizedDoubleBuffer |
                    ControlStyles.ResizeRedraw,
                    true);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                base.OnPaint(e);

                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                e.Graphics.Clear(Color.White);

                int left = 38;
                int right = 12;
                int top = 17;
                int bottom = 31;

                int chartWidth = Width - left - right;
                int chartHeight = Height - top - bottom;

                if (chartWidth <= 0 || chartHeight <= 0)
                    return;

                using var gridPen = new Pen(
                    Color.FromArgb(233, 237, 244));

                using var axisFont = new Font(AppFont.Name, 7.5F);
                using var valueFont = new Font(
                    AppFont.Name, 7.5F, FontStyle.Bold);

                int maxValue = _values.Length == 0
                    ? 1
                    : Math.Max(1, _values.Max());

                for (int stepIndex = 0; stepIndex <= 4; stepIndex++)
                {
                    int tick = (int)Math.Round(maxValue * stepIndex / 4F);

                    float y = top + chartHeight -
                        (chartHeight * tick / (float)maxValue);

                    e.Graphics.DrawLine(
                        gridPen, left, y, Width - right, y);

                    TextRenderer.DrawText(
                        e.Graphics,
                        tick.ToString(),
                        axisFont,
                        new Rectangle(0, (int)y - 8, left - 7, 17),
                        MutedColor,
                        TextFormatFlags.Right |
                        TextFormatFlags.VerticalCenter);
                }

                if (_values.Length == 0)
                    return;

                float step = chartWidth / (float)_values.Length;

                int barWidth = Math.Max(
                    12, Math.Min(32, (int)(step * 0.44F)));

                for (int i = 0; i < _values.Length; i++)
                {
                    float barHeight =
                        chartHeight * _values[i] / (float)maxValue;

                    int x = left +
                        (int)(i * step) +
                        ((int)step - barWidth) / 2;

                    int y = top + chartHeight - (int)barHeight;

                    var barBounds = new Rectangle(
                        x, y, barWidth, Math.Max(2, (int)barHeight));

                    using var barPath = CreateRoundedPath(
                        barBounds, Math.Min(7, barWidth / 2));

                    bool selected = i == _selectedIndex;
                    bool hovered = i == _hoverIndex;

                    using var gradient = new LinearGradientBrush(
                        barBounds,
                        selected
                            ? Color.FromArgb(245, 158, 11)
                            : hovered
                                ? Color.FromArgb(129, 154, 252)
                                : Color.FromArgb(103, 131, 250),
                        selected
                            ? Color.FromArgb(217, 119, 6)
                            : hovered
                                ? Color.FromArgb(79, 112, 235)
                                : Color.FromArgb(65, 96, 225),
                        LinearGradientMode.Vertical);

                    e.Graphics.FillPath(gradient, barPath);

                    TextRenderer.DrawText(
                        e.Graphics,
                        _values[i].ToString(),
                        valueFont,
                        new Rectangle(x - 5, y - 19, barWidth + 10, 17),
                        Color.FromArgb(82, 94, 119),
                        TextFormatFlags.HorizontalCenter |
                        TextFormatFlags.VerticalCenter);

                    TextRenderer.DrawText(
                        e.Graphics,
                        _labels[i],
                        axisFont,
                        new Rectangle(
                            left + (int)(i * step),
                            top + chartHeight + 7,
                            (int)step, 20),
                        MutedColor,
                        TextFormatFlags.HorizontalCenter |
                        TextFormatFlags.VerticalCenter);
                }
            }
        }

        // ------------------------------------------------------------
        // Donut chart
        // ------------------------------------------------------------

        private sealed class DonutChartPanel : Panel
        {
            private string[] _labels = { "No assets yet" };
            private int[] _values = { 0 };

            private readonly Color[] _colors =
            {
                Color.FromArgb(69, 101, 231),
                Color.FromArgb(39, 181, 147),
                Color.FromArgb(242, 169, 70),
                Color.FromArgb(148, 163, 184)
            };

            private int Total => _values.Sum();

            public void SetData(string[] labels, int[] values)
            {
                if (labels.Length == 0 || values.Sum() == 0)
                {
                    _labels = new[] { "No assets yet" };
                    _values = new[] { 0 };
                }
                else
                {
                    _labels = labels;
                    _values = values;
                }

                Invalidate();
            }

            public DonutChartPanel()
            {
                BackColor = Color.White;
                DoubleBuffered = true;

                SetStyle(
                    ControlStyles.UserPaint |
                    ControlStyles.AllPaintingInWmPaint |
                    ControlStyles.OptimizedDoubleBuffer |
                    ControlStyles.ResizeRedraw,
                    true);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                base.OnPaint(e);

                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                e.Graphics.Clear(Color.White);

                int diameter = Math.Min(
                    140, Math.Max(90, Height - 20));

                int x = 3;
                int y = Math.Max(3, (Height - diameter) / 2);

                var bounds = new Rectangle(
                    x, y, diameter, diameter);

                float startAngle = -90F;

                if (Total == 0)
                {
                    using var emptyBrush = new SolidBrush(
                        Color.FromArgb(226, 232, 240));

                    e.Graphics.FillEllipse(emptyBrush, bounds);
                }
                else
                {
                    for (int i = 0; i < _values.Length; i++)
                    {
                        float sweep = 360F * _values[i] / Total;

                        using var brush = new SolidBrush(
                            _colors[i % _colors.Length]);

                        e.Graphics.FillPie(
                            brush, bounds, startAngle, sweep);

                        startAngle += sweep;
                    }
                }

                int inset = (int)(diameter * 0.23F);

                using (var innerBrush = new SolidBrush(Color.White))
                {
                    e.Graphics.FillEllipse(
                        innerBrush,
                        bounds.X + inset,
                        bounds.Y + inset,
                        bounds.Width - inset * 2,
                        bounds.Height - inset * 2);
                }

                var center = new Rectangle(
                    bounds.X + inset,
                    bounds.Y + inset,
                    bounds.Width - inset * 2,
                    bounds.Height - inset * 2);

                TextRenderer.DrawText(
                    e.Graphics,
                    Total.ToString("N0"),
                    new Font(AppFont.Name, 12F, FontStyle.Bold),
                    new Rectangle(
                        center.X, center.Y + 4,
                        center.Width, center.Height / 2),
                    TextColor,
                    TextFormatFlags.HorizontalCenter |
                    TextFormatFlags.VerticalCenter);

                TextRenderer.DrawText(
                    e.Graphics,
                    LanguageService.T("TOTAL"),
                    new Font(AppFont.Name, 7F, FontStyle.Bold),
                    new Rectangle(
                        center.X, center.Y + center.Height / 2 - 1,
                        center.Width, 18),
                    MutedColor,
                    TextFormatFlags.HorizontalCenter |
                    TextFormatFlags.VerticalCenter);

                int legendX = diameter + 16;
                int rowHeight = Math.Min(
                    54, Math.Max(30,
                        (Height - 5) / Math.Max(1, _values.Length)));

                using var nameFont = new Font(AppFont.Name, 8F, FontStyle.Bold);
                using var valueFont = new Font(AppFont.Name, 10F, FontStyle.Bold);

                for (int i = 0; i < _values.Length; i++)
                {
                    int rowY = 16 + i * rowHeight;

                    using var swatch = new SolidBrush(
                        _colors[i % _colors.Length]);

                    e.Graphics.FillEllipse(
                        swatch, legendX, rowY + 4, 9, 9);

                    TextRenderer.DrawText(
                        e.Graphics,
                        LanguageService.T(_labels[i]),
                        nameFont,
                        new Rectangle(
                            legendX + 15, rowY,
                            Math.Max(55, Width - legendX - 20), 20),
                        MutedColor,
                        TextFormatFlags.Left |
                        TextFormatFlags.VerticalCenter |
                        TextFormatFlags.EndEllipsis);

                    TextRenderer.DrawText(
                        e.Graphics,
                        _values[i].ToString("N0"),
                        valueFont,
                        new Rectangle(
                            legendX + 15, rowY + 19,
                            Math.Max(55, Width - legendX - 20), 23),
                        TextColor,
                        TextFormatFlags.Left |
                        TextFormatFlags.VerticalCenter);
                }
            }
        }

        // ------------------------------------------------------------
        // Recent activity
        // ------------------------------------------------------------

        private sealed class ActivityRow : Panel
        {
            private readonly string _title;
            private readonly string _detail;
            private readonly string _time;
            private readonly Color _accent;

            public ActivityRow(
                string title,
                string detail,
                string time,
                Color accent)
            {
                _title = title;
                _detail = detail;
                _time = time;
                _accent = accent;

                BackColor = Color.White;
                DoubleBuffered = true;
            }

            protected override void OnPaintBackground(PaintEventArgs e)
            {
                using var brush = new SolidBrush(Color.White);
                e.Graphics.FillRectangle(brush, ClientRectangle);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                base.OnPaint(e);

                using var dotBrush = new SolidBrush(_accent);

                e.Graphics.FillEllipse(dotBrush, 2, 8, 9, 9);

                int timeWidth = 80;
                int textWidth = Math.Max(
                    60, Width - timeWidth - 32);

                TextRenderer.DrawText(
                    e.Graphics,
                    LanguageService.T(_title),
                    new Font(AppFont.Name, 8.5F, FontStyle.Bold),
                    new Rectangle(18, 0, textWidth, 19),
                    TextColor,
                    TextFormatFlags.Left |
                    TextFormatFlags.VerticalCenter |
                    TextFormatFlags.EndEllipsis);

                TextRenderer.DrawText(
                    e.Graphics,
                    LanguageService.T(_detail),
                    new Font(AppFont.Name, 7.5F),
                    new Rectangle(18, 18, textWidth, 17),
                    MutedColor,
                    TextFormatFlags.Left |
                    TextFormatFlags.VerticalCenter |
                    TextFormatFlags.EndEllipsis);

                TextRenderer.DrawText(
                    e.Graphics,
                    LanguageService.T(_time),
                    new Font(AppFont.Name, 7F),
                    new Rectangle(
                        Width - timeWidth, 3,
                        timeWidth - 2, 17),
                    MutedColor,
                    TextFormatFlags.Right |
                    TextFormatFlags.VerticalCenter |
                    TextFormatFlags.EndEllipsis);
            }
        }

    }
}