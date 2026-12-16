using AssetTracker.Data;
using Core.DTO;
using Core.Entities;
using Core.Interfaces;
using Core.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Services
{
    public class CategoryService(
        AppDbContext context,
        ILogger<CategoryService> logger) : ICategoryService
    {
        // The assign/return flow depends on these two names.
        private static readonly string[] ProtectedStatuses =
            { "Available", "Assigned", "موجود", "تحویل‌شده" };

        public async Task<List<CategoryItemDto>> GetTypesAsync(
            CancellationToken cancellationToken = default)
        {
            try
            {
                var types = await context.EquipmentTypes
                    .OrderBy(x => x.Name)
                    .ToListAsync(cancellationToken);

                var usage = await context.Equipments
                    .GroupBy(e => e.EquipmentTypeID)
                    .Select(g => new { g.Key, Count = g.Count() })
                    .ToDictionaryAsync(
                        x => x.Key, x => x.Count, cancellationToken);

                return types.Select(t => new CategoryItemDto
                {
                    ID = t.EquipmentTypeID,
                    Name = t.Name,
                    Description = t.Description,
                    UsageCount = usage.GetValueOrDefault(t.EquipmentTypeID)
                }).ToList();
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to load equipment types.");
                return new List<CategoryItemDto>();
            }
        }

        public async Task<List<CategoryItemDto>> GetStatusesAsync(
            CancellationToken cancellationToken = default)
        {
            try
            {
                var statuses = await context.EquipmentStatuses
                    .OrderBy(x => x.Name)
                    .ToListAsync(cancellationToken);

                var usage = await context.Equipments
                    .GroupBy(e => e.EquipmentStatusID)
                    .Select(g => new { g.Key, Count = g.Count() })
                    .ToDictionaryAsync(
                        x => x.Key, x => x.Count, cancellationToken);

                return statuses.Select(s => new CategoryItemDto
                {
                    ID = s.EquipmentStatusID,
                    Name = s.Name,
                    Description = s.Description,
                    UsageCount =
                        usage.GetValueOrDefault(s.EquipmentStatusID)
                }).ToList();
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to load equipment statuses.");
                return new List<CategoryItemDto>();
            }
        }

        public async Task<ServiceResult> AddTypeAsync(
            string name, string? description,
            CancellationToken cancellationToken = default)
        {
            return await RunAsync("add type", async () =>
            {
                if (!CurrentUserContext.Has("EquipmentType.Create"))
                    return NoPermission();

                if (string.IsNullOrWhiteSpace(name))
                    return ServiceResult.Fail("Type name is required.");

                if (await context.EquipmentTypes.AnyAsync(
                        x => x.Name == name.Trim(), cancellationToken))
                {
                    return ServiceResult.Fail("This type already exists.");
                }

                await context.EquipmentTypes.AddAsync(new EquipmentType
                {
                    EquipmentTypeID = Guid.CreateVersion7(),
                    Name = name.Trim(),
                    Description = description?.Trim(),
                    DateCreate = DateTime.Now,
                    IsDeleted = false
                }, cancellationToken);

                await context.SaveChangesAsync(cancellationToken);
                logger.LogInformation("Equipment type added: {Name}", name);
                return ServiceResult.Ok();
            });
        }

        public async Task<ServiceResult> UpdateTypeAsync(
            Guid id, string name, string? description,
            CancellationToken cancellationToken = default)
        {
            return await RunAsync("update type", async () =>
            {
                if (!CurrentUserContext.Has("EquipmentType.Edit"))
                    return NoPermission();

                var type = await context.EquipmentTypes
                    .FirstOrDefaultAsync(
                        x => x.EquipmentTypeID == id, cancellationToken);

                if (type == null)
                    return ServiceResult.Fail("Type was not found.");

                if (string.IsNullOrWhiteSpace(name))
                    return ServiceResult.Fail("Type name is required.");

                if (await context.EquipmentTypes.AnyAsync(
                        x => x.Name == name.Trim() &&
                             x.EquipmentTypeID != id,
                        cancellationToken))
                {
                    return ServiceResult.Fail("This type already exists.");
                }

                type.Name = name.Trim();
                type.Description = description?.Trim();
                await context.SaveChangesAsync(cancellationToken);

                logger.LogInformation("Equipment type updated: {Name}", name);
                return ServiceResult.Ok();
            });
        }

        public async Task<ServiceResult> DeleteTypeAsync(
            Guid id,
            CancellationToken cancellationToken = default)
        {
            return await RunAsync("delete type", async () =>
            {
                if (!CurrentUserContext.Has("EquipmentType.Delete"))
                    return NoPermission();

                var type = await context.EquipmentTypes
                    .FirstOrDefaultAsync(
                        x => x.EquipmentTypeID == id, cancellationToken);

                if (type == null)
                    return ServiceResult.Fail("Type was not found.");

                if (await context.Equipments.IgnoreQueryFilters().AnyAsync(
                        e => e.EquipmentTypeID == id && !e.IsDeleted,
                        cancellationToken))
                {
                    return ServiceResult.Fail(
                        "This type is used by equipment and cannot be deleted.");
                }

                context.EquipmentTypes.Remove(type);
                await context.SaveChangesAsync(cancellationToken);

                logger.LogInformation(
                    "Equipment type deleted: {Name}", type.Name);
                return ServiceResult.Ok();
            });
        }

        public async Task<ServiceResult> AddStatusAsync(
            string name, string? description,
            CancellationToken cancellationToken = default)
        {
            return await RunAsync("add status", async () =>
            {
                if (!CurrentUserContext.Has("EquipmentStatus.Create"))
                    return NoPermission();

                if (string.IsNullOrWhiteSpace(name))
                    return ServiceResult.Fail("Status name is required.");

                if (await context.EquipmentStatuses.AnyAsync(
                        x => x.Name == name.Trim(), cancellationToken))
                {
                    return ServiceResult.Fail("This status already exists.");
                }

                await context.EquipmentStatuses.AddAsync(
                    new EquipmentStatus
                    {
                        EquipmentStatusID = Guid.CreateVersion7(),
                        Name = name.Trim(),
                        Description = description?.Trim()
                    }, cancellationToken);

                await context.SaveChangesAsync(cancellationToken);
                logger.LogInformation("Equipment status added: {Name}", name);
                return ServiceResult.Ok();
            });
        }

        public async Task<ServiceResult> UpdateStatusAsync(
            Guid id, string name, string? description,
            CancellationToken cancellationToken = default)
        {
            return await RunAsync("update status", async () =>
            {
                if (!CurrentUserContext.Has("EquipmentStatus.Edit"))
                    return NoPermission();

                var status = await context.EquipmentStatuses
                    .FirstOrDefaultAsync(
                        x => x.EquipmentStatusID == id, cancellationToken);

                if (status == null)
                    return ServiceResult.Fail("Status was not found.");

                if (ProtectedStatuses.Contains(status.Name) &&
                    !string.Equals(
                        status.Name, name?.Trim(),
                        StringComparison.OrdinalIgnoreCase))
                {
                    return ServiceResult.Fail(
                        $"'{status.Name}' is a system status and cannot be renamed.");
                }

                if (string.IsNullOrWhiteSpace(name))
                    return ServiceResult.Fail("Status name is required.");

                status.Name = name.Trim();
                status.Description = description?.Trim();
                await context.SaveChangesAsync(cancellationToken);

                logger.LogInformation(
                    "Equipment status updated: {Name}", name);
                return ServiceResult.Ok();
            });
        }

        public async Task<ServiceResult> DeleteStatusAsync(
            Guid id,
            CancellationToken cancellationToken = default)
        {
            return await RunAsync("delete status", async () =>
            {
                if (!CurrentUserContext.Has("EquipmentStatus.Delete"))
                    return NoPermission();

                var status = await context.EquipmentStatuses
                    .FirstOrDefaultAsync(
                        x => x.EquipmentStatusID == id, cancellationToken);

                if (status == null)
                    return ServiceResult.Fail("Status was not found.");

                if (ProtectedStatuses.Contains(status.Name))
                {
                    return ServiceResult.Fail(
                        $"'{status.Name}' is a system status and cannot be deleted.");
                }

                if (await context.Equipments.IgnoreQueryFilters().AnyAsync(
                        e => e.EquipmentStatusID == id && !e.IsDeleted,
                        cancellationToken) ||
                    await context.Transactions.IgnoreQueryFilters().AnyAsync(
                        t => t.EquipmentStatusID == id && !t.IsDeleted,
                        cancellationToken))
                {
                    return ServiceResult.Fail(
                        "This status is used by equipment and cannot be deleted.");
                }

                context.EquipmentStatuses.Remove(status);
                await context.SaveChangesAsync(cancellationToken);

                logger.LogInformation(
                    "Equipment status deleted: {Name}", status.Name);
                return ServiceResult.Ok();
            });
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
