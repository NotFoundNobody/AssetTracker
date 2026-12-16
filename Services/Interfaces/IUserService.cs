using Core.DTO;
using Core.Models;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Services.Interfaces
{
    public interface IUserService
    {
        Task<List<UserDto>> GetUsersAsync(
            CancellationToken cancellationToken = default);

        Task<List<RoleDto>> GetRolesAsync(
            CancellationToken cancellationToken = default);

        Task<List<PermissionDto>> GetPermissionsAsync(
            CancellationToken cancellationToken = default);

        Task<List<Guid>> GetRolePermissionIdsAsync(
            Guid roleId,
            CancellationToken cancellationToken = default);

        Task<ServiceResult> CreateUserAsync(
            Guid personId, string username, string password, Guid roleId,
            CancellationToken cancellationToken = default);

        Task<ServiceResult> SetUserActiveAsync(
            Guid userId, bool isActive,
            CancellationToken cancellationToken = default);

        Task<ServiceResult> ResetPasswordAsync(
            Guid userId, string newPassword,
            CancellationToken cancellationToken = default);

        Task<ServiceResult> ChangeOwnPasswordAsync(
            string currentPassword, string newPassword,
            CancellationToken cancellationToken = default);

        Task<ProfileDto?> GetOwnProfileAsync(
            CancellationToken cancellationToken = default);

        Task<ServiceResult> UpdateOwnProfileAsync(
            string firstName, string lastName, string cellPhone,
            CancellationToken cancellationToken = default);

        Task<ServiceResult> AssignRoleAsync(
            Guid userId, Guid roleId,
            CancellationToken cancellationToken = default);

        Task<ServiceResult> CreateRoleAsync(
            string name, string? description,
            CancellationToken cancellationToken = default);

        Task<ServiceResult> DeleteRoleAsync(
            Guid roleId,
            CancellationToken cancellationToken = default);

        Task<ServiceResult> SetRolePermissionsAsync(
            Guid roleId, List<Guid> permissionIds,
            CancellationToken cancellationToken = default);
    }
}
