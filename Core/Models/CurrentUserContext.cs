using System;
using System.Collections.Generic;

namespace Core.Models
{
    // Who is signed in right now. Set once at login, read by UI and services.
    public static class CurrentUserContext
    {
        public static Guid? UserID { get; set; }
        public static string Username { get; set; } = string.Empty;
        public static string DisplayName { get; set; } = string.Empty;
        public static List<string> Roles { get; set; } = new();
        public static HashSet<string> Permissions { get; set; } = new();
        public static bool MustChangePassword { get; set; }

        public static bool IsAdmin =>
            Roles.Contains("Admin");

        public static bool Has(string permission)
        {
            return IsAdmin || Permissions.Contains(permission);
        }

        public static void Clear()
        {
            UserID = null;
            Username = string.Empty;
            DisplayName = string.Empty;
            Roles = new List<string>();
            Permissions = new HashSet<string>();
            MustChangePassword = false;
        }
    }
}
