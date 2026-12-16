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
    public async Task<User?> Login(LoginRequest login)
    {
        try
        {
            if (login == null)
                return null;

            var user = await context.Users
                .FirstOrDefaultAsync(x => x.Username == login.Username);

            if (user is null ||
                !BCrypt.Net.BCrypt.Verify(login.Password, user.PasswordHash))
            {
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
