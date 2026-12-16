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
        private static readonly HashSet<DataGridView> _hookedGrids = new();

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

            ApplyToAllOpenForms();
            LanguageChanged?.Invoke(null, EventArgs.Empty);
        }

        // Translate one string. Unknown text stays as-is, so
        // database values (names, statuses) are never altered.
        public static string T(string? text)
        {
            if (string.IsNullOrEmpty(text))
                return text ?? string.Empty;

            // Database data translates both ways: English data
            // shows Persian for a Persian user, and Persian data
            // shows English for an English user. Text already in
            // the user's language stays as-is.
            var table = Current.Code == DefaultCode
                ? ReverseTable()
                : Current.Translations;

            if (table.TryGetValue(text, out string? exact))
                return exact;

            // Dynamic texts: {0} may sit anywhere in the template.
            foreach (var pair in table)
            {
                int marker = pair.Key.IndexOf("{0}");
                if (marker < 0)
                    continue;

                string prefix = pair.Key[..marker];
                string suffix = pair.Key[(marker + 3)..];

                if (text.Length >= prefix.Length + suffix.Length &&
                    text.StartsWith(prefix) &&
                    text.EndsWith(suffix))
                {
                    string value = text.Substring(
                        prefix.Length,
                        text.Length - prefix.Length - suffix.Length);

                    return pair.Value.Replace("{0}", value);
                }
            }

            return text;
        }

        private static IReadOnlyDictionary<string, string>? _reverse;

        // Persian-to-English view of every known translation.
        private static IReadOnlyDictionary<string, string> ReverseTable()
        {
            if (_reverse != null)
                return _reverse;

            var reverse = new Dictionary<string, string>();

            foreach (var language in Languages.Values)
            {
                foreach (var pair in language.Translations)
                    reverse.TryAdd(pair.Value, pair.Key);
            }

            return _reverse = reverse;
        }

        // Database text: dictionary first, then transliteration
        // for names that have no dictionary entry.
        public static string TranslateData(string? text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return text ?? string.Empty;

            string translated = T(text);
            if (translated != text)
                return translated;

            bool hasLatin = text.Any(c =>
                c is >= 'A' and <= 'Z' or >= 'a' and <= 'z');
            bool hasPersian = text.Any(c => c >= '\u0600' && c <= '\u06FF');

            if (Current.Code == "fa" && hasLatin && !hasPersian)
                return TransliterateToPersian(text);

            if (Current.Code == DefaultCode && hasPersian && !hasLatin)
                return TransliterateToEnglish(text);

            return text;
        }

        private static string TransliterateToPersian(string text)
        {
            string result = text.ToLowerInvariant();
            (string, string)[] pairs =
            {
                ("sh", "ش"), ("ch", "چ"), ("kh", "خ"), ("gh", "غ"),
                ("zh", "ژ"), ("ph", "ف"), ("th", "ث"), ("ck", "ک"),
                ("oo", "و"), ("ee", "ی"), ("ea", "ی"), ("ou", "و"),
                ("ai", "ای"), ("ay", "ای"), ("ey", "ی"), ("ow", "و"),
                ("a", "ا"), ("b", "ب"), ("c", "ک"), ("d", "د"),
                ("e", "ه"), ("f", "ف"), ("g", "گ"), ("h", "ه"),
                ("i", "ی"), ("j", "ج"), ("k", "ک"), ("l", "ل"),
                ("m", "م"), ("n", "ن"), ("o", "و"), ("p", "پ"),
                ("q", "ق"), ("r", "ر"), ("s", "س"), ("t", "ت"),
                ("u", "و"), ("v", "و"), ("w", "و"), ("x", "کس"),
                ("y", "ی"), ("z", "ز")
            };

            foreach (var (from, to) in pairs)
                result = result.Replace(from, to);

            return result;
        }

        private static string TransliterateToEnglish(string text)
        {
            (string, string)[] pairs =
            {
                ("ش", "sh"), ("چ", "ch"), ("خ", "kh"), ("غ", "gh"),
                ("ژ", "zh"), ("ا", "a"), ("آ", "a"), ("ب", "b"),
                ("پ", "p"), ("ت", "t"), ("ث", "s"), ("ج", "j"),
                ("ح", "h"), ("د", "d"), ("ذ", "z"), ("ر", "r"),
                ("ز", "z"), ("س", "s"), ("ص", "s"), ("ض", "z"),
                ("ط", "t"), ("ظ", "z"), ("ع", "a"), ("ف", "f"),
                ("ق", "q"), ("ک", "k"), ("گ", "g"), ("ل", "l"),
                ("م", "m"), ("ن", "n"), ("و", "v"), ("ه", "h"),
                ("ی", "i"), ("ي", "i"), ("ك", "k"), ("ة", "h"),
                ("‌", " ")
            };

            string result = text;
            foreach (var (from, to) in pairs)
                result = result.Replace(from, to);

            return result;
        }

        // Jalali date in Persian, ISO date otherwise.
        public static string FormatDate(DateTime date)
        {
            if (Current.Code != "fa")
                return date.ToString("yyyy-MM-dd");

            var calendar = new PersianCalendar();
            return $"{calendar.GetYear(date)}/" +
                   $"{calendar.GetMonth(date):00}/" +
                   $"{calendar.GetDayOfMonth(date):00}";
        }

        // The loop itself: every control, grid header, and
        // combo item under the root gets translated + direction.
        public static void Apply(Control root)
        {
            if (_applying)
                return;

            _applying = true;

            try
            {
                if (root is Form form)
                {
                    form.RightToLeft = IsRightToLeft
                        ? RightToLeft.Yes
                        : RightToLeft.No;
                    // Never mirror form layout: it crashes the
                    // custom shell on ShowDialog. The shell and
                    // controls handle RTL manually.
                    form.Text = TranslateKeepingOriginal(form, form.Text);
                }

                ApplyRecursive(root);
            }
            catch (Exception ex)
            {
                Program.LogException(ex, "Apply language");
            }
            finally
            {
                _applying = false;
            }
        }

        private static void ApplyRecursive(Control control)
        {
            // The shell root is laid out manually for RTL;
            // mirroring it would flip the sidebar back.
            control.RightToLeft = control.Name == "ShellRoot"
                ? RightToLeft.No
                : IsRightToLeft
                    ? RightToLeft.Yes
                    : RightToLeft.No;

            if (!string.IsNullOrEmpty(control.Text) &&
                control is not TextBox &&
                control is not ComboBox)
            {
                control.Text =
                    TranslateKeepingOriginal(control, control.Text);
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
                // The loop also runs on table data at display
                // time: known values (seeded statuses, types,
                // modes, roles) show in the user's language,
                // while the database keeps its own values.
                if (_hookedGrids.Add(grid))
                {
                    grid.Disposed += (_, _) => _hookedGrids.Remove(grid);
                    grid.CellFormatting += (_, e) =>
                    {
                        if (e.Value is string text)
                            e.Value = TranslateData(text);
                    };
                }

                foreach (DataGridViewColumn column in grid.Columns)
                {
                    string original =
                        column.Tag as string ?? column.HeaderText;
                    column.Tag = original;
                    column.HeaderText = T(original);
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

            foreach (Control child in control.Controls)
                ApplyRecursive(child);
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
