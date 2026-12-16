using AssetTracker.Data;
using Core.Entities;
using Core.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Collections.Generic;
using System.Linq;
using Services.Interfaces;
using System;
using System.Threading.Tasks;

public class AuthenticationService(
    AppDbContext context,
    ILogger<AuthenticationService> logger) : IAuthenticationService
{
    // Brute-force guard: lock a username after repeated failures.
    private static readonly Dictionary<string, (int Count, DateTime Until)>
        Failures = new();
    private static readonly object FailuresLock = new();

    public async Task<User?> Login(LoginRequest login)
    {
        try
        {
            if (login == null ||
                string.IsNullOrWhiteSpace(login.Username) ||
                string.IsNullOrEmpty(login.Password))
            {
                return null;
            }

            string key = login.Username.Trim().ToLowerInvariant();

            lock (FailuresLock)
            {
                if (Failures.TryGetValue(key, out var state) &&
                    state.Until > DateTime.UtcNow)
                {
                    logger.LogWarning(
                        "Locked account tried to sign in: {Username}.",
                        login.Username);
                    return null;
                }
            }

            var user = await context.Users
                .FirstOrDefaultAsync(x => x.Username == login.Username);

            if (user is null ||
                !BCrypt.Net.BCrypt.Verify(login.Password, user.PasswordHash))
            {
                lock (FailuresLock)
                {
                    int count = Failures.TryGetValue(key, out var state)
                        ? state.Count + 1
                        : 1;

                    Failures[key] = count >= 5
                        ? (0, DateTime.UtcNow.AddMinutes(5))
                        : (count, DateTime.MinValue);
                }

                logger.LogWarning(
                    "Failed login attempt for {Username}.", login.Username);
                return null;
            }

            if (!user.IsActive)
            {
                logger.LogWarning(
                    "Inactive user tried to sign in: {Username}.",
                    login.Username);
                return null;
            }

            await context.Entry(user)
                .Reference(x => x.Person)
                .LoadAsync();

            var roles = await context.UserRoles
                .Where(ur => ur.UserID == user.UserID)
                .Select(ur => ur.Role)
                .ToListAsync();

            var roleIds = roles.Select(r => r.RoleID).ToList();

            var permissions = await context.RolePermissions
                .Where(rp => roleIds.Contains(rp.RoleID))
                .Select(rp => rp.Permission.Name)
                .Distinct()
                .ToListAsync();

            CurrentUserContext.UserID = user.UserID;
            CurrentUserContext.Username = user.Username;
            CurrentUserContext.DisplayName =
                user.Person.FirstName + " " + user.Person.LastName;
            CurrentUserContext.Roles = roles.Select(r => r.Name).ToList();
            CurrentUserContext.Permissions =
                new HashSet<string>(permissions);

            // Force a password change while the seed password is in use.
            CurrentUserContext.MustChangePassword =
                login.Password == Data.Seed.SeedData.DefaultAdminPassword;

            lock (FailuresLock)
                Failures.Remove(key);

            logger.LogInformation(
                "User signed in: {Username}.", login.Username);

            return user;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Login failed with an error.");
            return null;
        }
    }
}
