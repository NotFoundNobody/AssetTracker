using System;
using System.Globalization;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Windows.Forms;

namespace UI.Localization
{
    // One supported UI language. Add a language by registering
    // another definition with its translation table.
    public sealed record LanguageDefinition(
        string Code,
        string DisplayName,
        bool IsRightToLeft,
        IReadOnlyDictionary<string, string> Translations);

    // Translation loop: walks the control tree and swaps every
    // visible text through the active language table. Display
    // only; nothing here touches the database.
    public static class LanguageService
    {
        public const string DefaultCode = "en";

        private static readonly Dictionary<string, LanguageDefinition>
            Languages = new(StringComparer.OrdinalIgnoreCase)
            {
                ["en"] = new("en", "English", false,
                    new Dictionary<string, string>()),
                ["fa"] = new("fa", "فارسی", true,
                    PersianTranslations.Table)
            };

        private static bool _applying;

        public static LanguageDefinition Current { get; private set; } =
            Languages[DefaultCode];

        public static bool IsRightToLeft => Current.IsRightToLeft;

        public static IReadOnlyList<LanguageDefinition> Supported =>
            Languages.Values.ToList();

        public static event EventHandler? LanguageChanged;

        // Only whitelisted codes are accepted, from anywhere.
        public static bool IsSupported(string? code) =>
            code != null && Languages.ContainsKey(code.Trim());

        public static void SetLanguage(string? code, bool saveForUser)
        {
            if (!IsSupported(code) || _applying)
                return;

            Current = Languages[code!.Trim()];

            if (saveForUser)
                SaveForCurrentUser(Current.Code);

            ApplyToAllOpenForms();
            LanguageChanged?.Invoke(null, EventArgs.Empty);
        }


        // Load the signed-in user's saved language, if any.
        public static void LoadForCurrentUser()
        {
            string? code = ReadForCurrentUser();

            Current = IsSupported(code)
                ? Languages[code!.Trim()]
                : Languages[DefaultCode];

            // No apply here: this runs right before the main
            // form is created, and applying to the hidden login
            // form crashed ShowDialog. frmMain applies itself.
            LanguageChanged?.Invoke(null, EventArgs.Empty);
        }

        // Translate one string. Unknown text stays as-is, so
        // database values (names, statuses) are never altered.
        public static string T(string? text)
        {
            if (string.IsNullOrEmpty(text))
                return text ?? string.Empty;

            // Only fixed app texts translate; database data
            // is shown exactly as stored.
            if (Current.Code == DefaultCode)
                return text;

            var table = Current.Translations;

            if (table.TryGetValue(text, out string? exact))
                return exact;

            // Dynamic texts: {0} may sit anywhere. The most
            // specific template wins, so a short suffix never
            // swallows words that belong to a longer template.
            string? best = null;
            int bestScore = -1;

            foreach (var pair in table)
            {
                int marker = pair.Key.IndexOf("{0}");
                if (marker < 0)
                    continue;

                string prefix = pair.Key[..marker];
                string suffix = pair.Key[(marker + 3)..];
                int score = prefix.Length + suffix.Length;

                if (score <= bestScore ||
                    text.Length < score ||
                    !text.StartsWith(prefix) ||
                    !text.EndsWith(suffix))
                {
                    continue;
                }

                string value = text.Substring(
                    prefix.Length, text.Length - score);

                best = pair.Value.Replace("{0}", value);
                bestScore = score;
            }

            return best ?? text;
        }

        // Date with 24-hour time; Jalali in Persian.
        public static string FormatDate(DateTime date)
        {
            string time = date.ToString("HH:mm:ss");

            if (Current.Code != "fa")
                return date.ToString("yyyy-MM-dd") + " " + time;

            var calendar = new PersianCalendar();
            return $"{calendar.GetYear(date)}/" +
                   $"{calendar.GetMonth(date):00}/" +
                   $"{calendar.GetDayOfMonth(date):00} {time}";
        }

        // The loop itself: every control, grid header, and
        // combo item under the root gets translated + direction.
        public static void Apply(Control root)
        {
            if (_applying)
                return;

            _applying = true;
            root.SuspendLayout();

            try
            {
                ApplyRecursive(root);
            }
            catch (Exception ex)
            {
                Program.LogException(ex, "Apply language");
            }
            finally
            {
                root.ResumeLayout(false);
                _applying = false;
            }
        }

        private static void ApplyRecursive(Control control)
        {
            // The shell root is laid out manually for RTL;
            // mirroring it would flip the sidebar back.
            // Never mirror form layout: it crashes the custom
            // shell on ShowDialog. RTL is handled manually.
            // Flow panels get direction from FlowDirection;
            // RightToLeft on them too would flip them back.
            var direction = control.Name == "ShellRoot" ||
                            control is FlowLayoutPanel ||
                            control is Label
                ? RightToLeft.No
                : IsRightToLeft
                    ? RightToLeft.Yes
                    : RightToLeft.No;

            if (control.RightToLeft != direction)
                control.RightToLeft = direction;

            if (!string.IsNullOrEmpty(control.Text) &&
                control is not TextBox &&
                control is not ComboBox)
            {
                string translated =
                    TranslateKeepingOriginal(control, control.Text);

                if (translated != control.Text)
                    control.Text = translated;
            }

            if (control is TextBox textBox &&
                !string.IsNullOrEmpty(textBox.PlaceholderText))
            {
                textBox.PlaceholderText =
                    TranslateKeepingOriginal(
                        textBox, textBox.PlaceholderText, "placeholder");
            }

            if (control is DataGridView grid)
            {
                // Every date cell follows the user language,
                // always with 24-hour time.
                if (grid.Tag as string != "date-format")
                {
                    grid.Tag = "date-format";
                    grid.CellFormatting += (_, e) =>
                    {
                        if (e.Value is DateTime date)
                        {
                            e.Value = FormatDate(date);
                            e.FormattingApplied = true;
                        }
                        else if (e.Value is string text &&
                                 (text == "Assign" ||
                                  text == "Assignment" ||
                                  text == "Return" ||
                                  text == "Transfer"))
                        {
                            e.Value = T(text);
                            e.FormattingApplied = true;
                        }
                    };
                }

                foreach (DataGridViewColumn column in grid.Columns)
                {
                    // Raw IDs never belong on screen.
                    if (column.Name.EndsWith("ID") &&
                        column.Name != "EquipmentAssetNumber")
                        column.Visible = false;

                    string original =
                        column.Tag as string ?? column.HeaderText;
                    column.Tag = original;
                    string header = T(original);

                    if (header != column.HeaderText)
                        column.HeaderText = header;
                }
            }

            if (control is ComboBox combo)
            {
                for (int i = 0; i < combo.Items.Count; i++)
                {
                    if (combo.Items[i] is string item)
                    {
                        string translated = T(OriginalOf(item));

                        // Replacing items fires selection events;
                        // only touch the item when it changes.
                        if (translated != item)
                            combo.Items[i] = translated;
                    }
                }
            }

            ApplyLayout(control);

            foreach (Control child in control.Controls)
                ApplyRecursive(child);
        }

        // Principled layout per language: flow panels run
        // right-to-left in Persian, labels and inputs align
        // to the reading side, grids mirror their columns.
        private static void ApplyLayout(Control control)
        {
            bool rtl = IsRightToLeft;

            if (control is FlowLayoutPanel flow &&
                flow.FlowDirection is FlowDirection.LeftToRight
                    or FlowDirection.RightToLeft)
            {
                flow.FlowDirection = rtl
                    ? FlowDirection.RightToLeft
                    : FlowDirection.LeftToRight;
            }

            if (control is Label label &&
                label.TextAlign is ContentAlignment.MiddleLeft
                    or ContentAlignment.MiddleRight
                    or ContentAlignment.TopLeft
                    or ContentAlignment.TopRight)
            {
                bool top = label.TextAlign is ContentAlignment.TopLeft
                    or ContentAlignment.TopRight;

                label.TextAlign = rtl
                    ? top ? ContentAlignment.TopRight
                          : ContentAlignment.MiddleRight
                    : top ? ContentAlignment.TopLeft
                          : ContentAlignment.MiddleLeft;
            }

            if (control is TextBox textBox)
            {
                textBox.TextAlign = rtl
                    ? HorizontalAlignment.Right
                    : HorizontalAlignment.Left;
            }

            if (control is DataGridView grid)
            {
                grid.RightToLeft = rtl ? RightToLeft.Yes : RightToLeft.No;
                grid.DefaultCellStyle.Alignment = rtl
                    ? DataGridViewContentAlignment.MiddleRight
                    : DataGridViewContentAlignment.MiddleLeft;
                grid.ColumnHeadersDefaultCellStyle.Alignment = rtl
                    ? DataGridViewContentAlignment.MiddleRight
                    : DataGridViewContentAlignment.MiddleLeft;

                foreach (DataGridViewColumn column in grid.Columns)
                {
                    column.DefaultCellStyle.Alignment = rtl
                        ? DataGridViewContentAlignment.MiddleRight
                        : DataGridViewContentAlignment.MiddleLeft;
                    column.HeaderCell.Style.Alignment = rtl
                        ? DataGridViewContentAlignment.MiddleRight
                        : DataGridViewContentAlignment.MiddleLeft;
                }
            }
        }

        // Remember the English source so switching back works.
        private static string TranslateKeepingOriginal(
            Control control, string current, string slot = "text")
        {
            string key = "i18n:" + slot;

            if (control.Tag is Dictionary<string, string> tags &&
                tags.TryGetValue(key, out string? original))
            {
                return T(original);
            }

            var store = control.Tag as Dictionary<string, string>
                ?? new Dictionary<string, string>();

            // Do not clobber a Tag another feature already uses.
            if (control.Tag != null &&
                control.Tag is not Dictionary<string, string>)
            {
                return T(current);
            }

            store[key] = current;
            control.Tag = store;
            return T(current);
        }

        private static string OriginalOf(string item)
        {
            // Combo items were replaced in place; find the source
            // text by reverse lookup when switching back.
            if (Current.Code != DefaultCode)
                return item;

            foreach (var language in Languages.Values)
            {
                foreach (var pair in language.Translations)
                {
                    if (pair.Value == item)
                        return pair.Key;
                }
            }

            return item;
        }

        public static void ApplyToAllOpenForms()
        {
            foreach (Form form in Application.OpenForms)
                Apply(form);
        }

        // ---- Per-user preference, outside the database ----

        private static string? PreferencePath(string? username = null)
        {
            username ??= Core.Models.CurrentUserContext.Username;

            if (string.IsNullOrWhiteSpace(username))
                return null;

            // Hash the username: no user input ever becomes a path.
            string hash = Convert.ToHexString(
                SHA256.HashData(Encoding.UTF8.GetBytes(
                    username.Trim().ToLowerInvariant())));

            string folder = Path.Combine(
                Environment.GetFolderPath(
                    Environment.SpecialFolder.LocalApplicationData),
                "AssetTracker", "preferences");

            return Path.Combine(folder, hash + ".json");
        }

        // Admins can set another user's language at creation/edit.
        public static void SaveForUsername(string username, string? code)
        {
            if (IsSupported(code))
                SavePreference(username, code!.Trim());
        }

        public static string GetForUsername(string username)
        {
            string? code = ReadPreference(username);
            return IsSupported(code) ? code!.Trim() : DefaultCode;
        }

        private static void SaveForCurrentUser(string code) =>
            SavePreference(null, code);

        private static void SavePreference(string? username, string code)
        {
            try
            {
                string? path = PreferencePath(username);
                if (path == null)
                    return;

                Directory.CreateDirectory(Path.GetDirectoryName(path)!);

                // Atomic write: temp file, then replace.
                string temp = path + ".tmp";
                File.WriteAllText(
                    temp, "{\"language\":\"" + code + "\"}",
                    Encoding.UTF8);
                File.Move(temp, path, true);
            }
            catch (Exception ex)
            {
                Program.LogException(ex, "Save language preference");
            }
        }

        private static string? ReadForCurrentUser() =>
            ReadPreference(null);

        private static string? ReadPreference(string? username)
        {
            try
            {
                string? path = PreferencePath(username);

                if (path == null || !File.Exists(path))
                    return null;

                var info = new FileInfo(path);
                if (info.Length > 4096)
                    return null;

                string json = File.ReadAllText(path, Encoding.UTF8);

                // Accept only a whitelisted code from the file.
                foreach (string code in Languages.Keys)
                {
                    if (json.Contains(
                            "\"language\":\"" + code + "\"",
                            StringComparison.OrdinalIgnoreCase))
                    {
                        return code;
                    }
                }

                return null;
            }
            catch (Exception ex)
            {
                Program.LogException(ex, "Read language preference");
                return null;
            }
        }
    }

    // MessageBox that speaks the active language.
    public static class LocalizedMessageBox
    {
        public static DialogResult Show(
            string text,
            string caption = "",
            MessageBoxButtons buttons = MessageBoxButtons.OK,
            MessageBoxIcon icon = MessageBoxIcon.None)
        {
            return MessageBox.Show(
                LanguageService.T(text),
                LanguageService.T(caption),
                buttons, icon);
        }

        public static DialogResult Show(
            IWin32Window owner,
            string text,
            string caption = "",
            MessageBoxButtons buttons = MessageBoxButtons.OK,
            MessageBoxIcon icon = MessageBoxIcon.None)
        {
            return MessageBox.Show(
                owner,
                LanguageService.T(text),
                LanguageService.T(caption),
                buttons, icon);
        }
    }
}
