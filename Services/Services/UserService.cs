using AssetTracker.Data;
using Core.DTO;
using Core.Entities;
using Core.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Services.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Services
{
    public class UserService(
        AppDbContext context,
        ILogger<UserService> logger) : IUserService
    {
        public async Task<List<UserDto>> GetUsersAsync(
            CancellationToken cancellationToken = default)
        {
            try
            {
                var users = await context.Users
                    .Include(u => u.Person)
                    .Include(u => u.UserRoles)
                        .ThenInclude(ur => ur.Role)
                            .ThenInclude(r => r.RolePermissions)
                                .ThenInclude(rp => rp.Permission)
                    .OrderBy(u => u.Username)
                    .ToListAsync(cancellationToken);

                // Hide the super admin from others, and hide
                // your own account from yourself.
                users = users
                    .Where(u =>
                        u.UserID != CurrentUserContext.UserID &&
                        (CurrentUserContext.Username == "admin" ||
                         u.Username != "admin"))
                    .ToList();

                return users.Select(u =>
                {
                    var role = u.UserRoles.FirstOrDefault()?.Role;

                    var permissions = role?.RolePermissions
                        .Select(rp => rp.Permission.Name)
                        .OrderBy(n => n)
                        .ToList() ?? new List<string>();

                    return new UserDto
                    {
                        UserID = u.UserID,
                        Username = u.Username,
                        PersonID = u.PersonID,
                        PersonName =
                            u.Person.FirstName + " " + u.Person.LastName,
                        IsActive = u.IsActive,
                        RoleID = role?.RoleID,
                        RoleName = role?.Name ?? "-",
                        PermissionCount = permissions.Count,
                        AccessSummary = permissions.Count == 0
                            ? "No access"
                            : string.Join(", ", permissions)
                    };
                }).ToList();
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to load users.");
                return new List<UserDto>();
            }
        }

        public async Task<List<RoleDto>> GetRolesAsync(
            CancellationToken cancellationToken = default)
        {
            try
            {
                var roles = await context.Roles
                    .Include(r => r.UserRoles)
                    .Include(r => r.RolePermissions)
                    .OrderBy(r => r.Name)
                    .ToListAsync(cancellationToken);

                return roles.Select(r => new RoleDto
                {
                    RoleID = r.RoleID,
                    Name = r.Name,
                    Description = r.Description,
                    UserCount = r.UserRoles.Count,
                    PermissionCount = r.RolePermissions.Count
                }).ToList();
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to load roles.");
                return new List<RoleDto>();
            }
        }

        public async Task<List<PermissionDto>> GetPermissionsAsync(
            CancellationToken cancellationToken = default)
        {
            try
            {
                return await context.Permissions
                    .OrderBy(p => p.Name)
                    .Select(p => new PermissionDto
                    {
                        PermissionID = p.PermissionID,
                        Name = p.Name
                    })
                    .ToListAsync(cancellationToken);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to load permissions.");
                return new List<PermissionDto>();
            }
        }

        public async Task<List<Guid>> GetRolePermissionIdsAsync(
            Guid roleId,
            CancellationToken cancellationToken = default)
        {
            try
            {
                return await context.RolePermissions
                    .Where(rp => rp.RoleID == roleId)
                    .Select(rp => rp.PermissionID)
                    .ToListAsync(cancellationToken);
            }
            catch (Exception ex)
            {
                logger.LogError(
                    ex, "Failed to load permissions for role {RoleId}.",
                    roleId);
                return new List<Guid>();
            }
        }

        public async Task<ServiceResult> CreateUserAsync(
            Guid personId, string username, string password, Guid roleId,
            CancellationToken cancellationToken = default)
        {
            return await RunAsync("create user", async () =>
            {
                if (!CurrentUserContext.Has("User.Create"))
                    return NoPermission();

                if (string.IsNullOrWhiteSpace(username))
                    return ServiceResult.Fail("Username is required.");

                if (string.IsNullOrWhiteSpace(password) ||
                    password.Length < 8 ||
                    IsCommonPassword(password))
                {
                    return ServiceResult.Fail(
                        "Password must be at least 8 characters and not a common password.");
                }

                if (await context.Users.AnyAsync(
                        u => u.Username == username.Trim(),
                        cancellationToken))
                {
                    return ServiceResult.Fail(
                        "This username is already taken.");
                }

                if (await context.Users.AnyAsync(
                        u => u.PersonID == personId, cancellationToken))
                {
                    return ServiceResult.Fail(
                        "This person already has a user account.");
                }

                var user = new User
                {
                    UserID = Guid.CreateVersion7(),
                    Username = username.Trim(),
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword(password, 12),
                    IsActive = true,
                    PersonID = personId,
                    Person = null!
                };

                await context.Users.AddAsync(user, cancellationToken);

                await context.UserRoles.AddAsync(new UserRole
                {
                    UserID = user.UserID,
                    User = null!,
                    RoleID = roleId,
                    Role = null!
                }, cancellationToken);

                await context.SaveChangesAsync(cancellationToken);

                logger.LogInformation(
                    "User created: {Username} by {Actor}",
                    username, CurrentUserContext.Username);

                return ServiceResult.Ok();
            });
        }

        public async Task<ServiceResult> SetUserActiveAsync(
            Guid userId, bool isActive,
            CancellationToken cancellationToken = default)
        {
            return await RunAsync("change user state", async () =>
            {
                if (!CurrentUserContext.Has("User.Edit"))
                    return NoPermission();

                if (await IsSuperAdminAsync(userId, cancellationToken) &&
                    CurrentUserContext.Username != "admin")
                {
                    return ServiceResult.Fail(
                        "The super admin account cannot be changed.");
                }

                if (userId == CurrentUserContext.UserID)
                {
                    return ServiceResult.Fail(
                        "You cannot activate or deactivate your own account.");
                }

                var user = await context.Users.FirstOrDefaultAsync(
                    u => u.UserID == userId, cancellationToken);

                if (user == null)
                    return ServiceResult.Fail("User was not found.");

                user.IsActive = isActive;
                await context.SaveChangesAsync(cancellationToken);

                logger.LogInformation(
                    "User {Username} set active={IsActive} by {Actor}",
                    user.Username, isActive, CurrentUserContext.Username);

                return ServiceResult.Ok();
            });
        }

        public async Task<ServiceResult> ResetPasswordAsync(
            Guid userId, string newPassword,
            CancellationToken cancellationToken = default)
        {
            return await RunAsync("reset password", async () =>
            {
                if (!CurrentUserContext.Has("User.ChangePassword"))
                    return NoPermission();

                if (await IsSuperAdminAsync(userId, cancellationToken) &&
                    CurrentUserContext.Username != "admin")
                {
                    return ServiceResult.Fail(
                        "The super admin account cannot be changed.");
                }

                if (string.IsNullOrWhiteSpace(newPassword) ||
                    newPassword.Length < 8 ||
                    IsCommonPassword(newPassword))
                {
                    return ServiceResult.Fail(
                        "Password must be at least 8 characters and not a common password.");
                }

                var user = await context.Users.FirstOrDefaultAsync(
                    u => u.UserID == userId, cancellationToken);

                if (user == null)
                    return ServiceResult.Fail("User was not found.");

                user.PasswordHash =
                    BCrypt.Net.BCrypt.HashPassword(newPassword, 12);

                await context.SaveChangesAsync(cancellationToken);

                logger.LogInformation(
                    "Password reset for {Username} by {Actor}",
                    user.Username, CurrentUserContext.Username);

                return ServiceResult.Ok();
            });
        }

        public async Task<ServiceResult> ChangeOwnPasswordAsync(
            string currentPassword, string newPassword,
            CancellationToken cancellationToken = default)
        {
            return await RunAsync("change own password", async () =>
            {
                if (CurrentUserContext.UserID == null)
                    return ServiceResult.Fail("You are not signed in.");

                if (string.IsNullOrWhiteSpace(newPassword) ||
                    newPassword.Length < 8 ||
                    IsCommonPassword(newPassword))
                {
                    return ServiceResult.Fail(
                        "Password must be at least 8 characters and not a common password.");
                }

                var user = await context.Users.FirstOrDefaultAsync(
                    u => u.UserID == CurrentUserContext.UserID,
                    cancellationToken);

                if (user == null)
                    return ServiceResult.Fail("User was not found.");

                if (!BCrypt.Net.BCrypt.Verify(
                        currentPassword, user.PasswordHash))
                {
                    return ServiceResult.Fail(
                        "Current password is not correct.");
                }

                user.PasswordHash =
                    BCrypt.Net.BCrypt.HashPassword(newPassword, 12);

                await context.SaveChangesAsync(cancellationToken);
                CurrentUserContext.MustChangePassword = false;

                logger.LogInformation(
                    "Password changed by {Username}", user.Username);

                return ServiceResult.Ok();
            });
        }

        public async Task<ProfileDto?> GetOwnProfileAsync(
            CancellationToken cancellationToken = default)
        {
            try
            {
                if (CurrentUserContext.UserID == null)
                    return null;

                var user = await context.Users
                    .Include(u => u.Person)
                    .FirstOrDefaultAsync(
                        u => u.UserID == CurrentUserContext.UserID,
                        cancellationToken);

                if (user == null)
                    return null;

                return new ProfileDto
                {
                    Username = user.Username,
                    FirstName = user.Person.FirstName,
                    LastName = user.Person.LastName,
                    CellPhone = user.Person.CellPhone
                };
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to load own profile.");
                return null;
            }
        }

        public async Task<ServiceResult> UpdateOwnProfileAsync(
            string firstName, string lastName, string cellPhone,
            CancellationToken cancellationToken = default)
        {
            return await RunAsync("update own profile", async () =>
            {
                if (CurrentUserContext.UserID == null)
                    return ServiceResult.Fail("You are not signed in.");

                if (!CurrentUserContext.Has("Profile.Edit"))
                    return ServiceResult.Fail("You do not have permission.");

                if (string.IsNullOrWhiteSpace(firstName) ||
                    string.IsNullOrWhiteSpace(lastName))
                {
                    return ServiceResult.Fail(
                        "First and last name are required.");
                }

                string phone = (cellPhone ?? string.Empty).Trim();

                if (phone.Length != 11 || !phone.StartsWith("09") ||
                    !phone.All(char.IsDigit))
                {
                    return ServiceResult.Fail(
                        "Cell phone must be 11 digits starting with 09.");
                }

                var user = await context.Users
                    .Include(u => u.Person)
                    .FirstOrDefaultAsync(
                        u => u.UserID == CurrentUserContext.UserID,
                        cancellationToken);

                if (user == null)
                    return ServiceResult.Fail("User was not found.");

                bool phoneTaken = await context.Persons.AnyAsync(
                    x => x.CellPhone == phone &&
                         x.PersonID != user.PersonID,
                    cancellationToken);

                if (phoneTaken)
                    return ServiceResult.Fail("Cell phone is already used.");

                user.Person.FirstName = firstName.Trim();
                user.Person.LastName = lastName.Trim();
                user.Person.CellPhone = phone;

                await context.SaveChangesAsync(cancellationToken);

                CurrentUserContext.DisplayName =
                    user.Person.FirstName + " " + user.Person.LastName;

                logger.LogInformation(
                    "Profile updated by {Username}", user.Username);

                return ServiceResult.Ok();
            });
        }

        private static bool IsCommonPassword(string? password)
        {
            string[] common =
            {
                "password", "12345678", "123456789", "qwerty123",
                "admin123", "letmein123", "11111111", "password123"
            };

            return password != null &&
                   common.Contains(password.ToLowerInvariant());
        }

        public async Task<ServiceResult> AssignRoleAsync(
            Guid userId, Guid roleId,
            CancellationToken cancellationToken = default)
        {
            return await RunAsync("assign role", async () =>
            {
                if (!CurrentUserContext.Has("User.Edit"))
                    return NoPermission();

                if (await IsSuperAdminAsync(userId, cancellationToken) &&
                    CurrentUserContext.Username != "admin")
                {
                    return ServiceResult.Fail(
                        "The super admin account cannot be changed.");
                }

                var existing = await context.UserRoles
                    .Where(ur => ur.UserID == userId)
                    .ToListAsync(cancellationToken);

                context.UserRoles.RemoveRange(existing);

                await context.UserRoles.AddAsync(new UserRole
                {
                    UserID = userId,
                    User = null!,
                    RoleID = roleId,
                    Role = null!
                }, cancellationToken);

                await context.SaveChangesAsync(cancellationToken);

                logger.LogInformation(
                    "Role assigned. UserId={UserId} RoleId={RoleId} by {Actor}",
                    userId, roleId, CurrentUserContext.Username);

                return ServiceResult.Ok();
            });
        }

        public async Task<ServiceResult> CreateRoleAsync(
            string name, string? description,
            CancellationToken cancellationToken = default)
        {
            return await RunAsync("create role", async () =>
            {
                if (!CurrentUserContext.Has("Role.Create"))
                    return NoPermission();

                if (string.IsNullOrWhiteSpace(name))
                    return ServiceResult.Fail("Role name is required.");

                if (await context.Roles.AnyAsync(
                        r => r.Name == name.Trim(), cancellationToken))
                {
                    return ServiceResult.Fail("This role already exists.");
                }

                await context.Roles.AddAsync(new Role
                {
                    RoleID = Guid.CreateVersion7(),
                    Name = name.Trim(),
                    Description = description?.Trim()
                }, cancellationToken);

                await context.SaveChangesAsync(cancellationToken);
                logger.LogInformation("Role created: {Name}", name);
                return ServiceResult.Ok();
            });
        }

        public async Task<ServiceResult> DeleteRoleAsync(
            Guid roleId,
            CancellationToken cancellationToken = default)
        {
            return await RunAsync("delete role", async () =>
            {
                if (!CurrentUserContext.Has("Role.Delete"))
                    return NoPermission();

                var role = await context.Roles.FirstOrDefaultAsync(
                    r => r.RoleID == roleId, cancellationToken);

                if (role == null)
                    return ServiceResult.Fail("Role was not found.");

                if (role.Name == "Admin")
                {
                    return ServiceResult.Fail(
                        "The Admin role cannot be deleted.");
                }

                if (await context.UserRoles.AnyAsync(
                        ur => ur.RoleID == roleId &&
                              context.Users.IgnoreQueryFilters().Any(
                                  u => u.UserID == ur.UserID && !u.IsDeleted),
                        cancellationToken))
                {
                    return ServiceResult.Fail(
                        "This role is assigned to users and cannot be deleted.");
                }

                var links = await context.RolePermissions
                    .Where(rp => rp.RoleID == roleId)
                    .ToListAsync(cancellationToken);

                context.RolePermissions.RemoveRange(links);
                context.Roles.Remove(role);
                await context.SaveChangesAsync(cancellationToken);

                logger.LogInformation("Role deleted: {Name}", role.Name);
                return ServiceResult.Ok();
            });
        }

        public async Task<ServiceResult> SetRolePermissionsAsync(
            Guid roleId, List<Guid> permissionIds,
            CancellationToken cancellationToken = default)
        {
            return await RunAsync("set role permissions", async () =>
            {
                if (!CurrentUserContext.Has("Role.AssignPermissions"))
                    return NoPermission();

                var existing = await context.RolePermissions
                    .Where(rp => rp.RoleID == roleId)
                    .ToListAsync(cancellationToken);

                context.RolePermissions.RemoveRange(existing);

                foreach (Guid permissionId in permissionIds.Distinct())
                {
                    await context.RolePermissions.AddAsync(
                        new RolePermission
                        {
                            RoleID = roleId,
                            Role = null!,
                            PermissionID = permissionId,
                            Permission = null!
                        }, cancellationToken);
                }

                await context.SaveChangesAsync(cancellationToken);

                logger.LogInformation(
                    "Permissions updated for role {RoleId} by {Actor}",
                    roleId, CurrentUserContext.Username);

                return ServiceResult.Ok();
            });
        }

        private async Task<bool> IsSuperAdminAsync(
            Guid userId, CancellationToken cancellationToken)
        {
            return await context.Users.AnyAsync(
                u => u.UserID == userId && u.Username == "admin",
                cancellationToken);
        }

        private static ServiceResult NoPermission() =>
            ServiceResult.Fail("You do not have permission for this action.");

        private async Task<ServiceResult> RunAsync(
            string action, Func<Task<ServiceResult>> work)
        {
            try
            {
                return await work();
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to {Action}.", action);
                return ServiceResult.Fail(
                    "Operation failed. Check the log for details.");
            }
        }
    }
}
