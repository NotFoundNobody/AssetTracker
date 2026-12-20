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
    public class EquipmentService(
        AppDbContext context,
        ILogger<EquipmentService> logger) : IEquipmentService
    {
        public async Task<List<EquipmentDto>> GetEquipmentListAsync(
            CancellationToken cancellationToken = default)
        {
            try
            {
                var equipment = await context.Equipments
                    .Include(e => e.Type)
                    .Include(e => e.Status)
                    .OrderBy(e => e.Name)
                    .ToListAsync(cancellationToken);

                // Latest transaction per asset tells us the current holder.
                var latestTransactions = await context.Transactions
                    .Include(t => t.TransactionMode)
                    .Include(t => t.Person)
                    .OrderByDescending(t => t.DateCreate)
                    .ToListAsync(cancellationToken);

                var holderByEquipment = latestTransactions
                    .GroupBy(t => t.EquipmentID)
                    .Select(g => g.First())
                    .Where(t => IsAssignMode(t.TransactionMode.Name))
                    .ToDictionary(t => t.EquipmentID);

                return equipment.Select(e =>
                {
                    holderByEquipment.TryGetValue(e.EquipmentID, out var holder);

                    return new EquipmentDto
                    {
                        EquipmentID = e.EquipmentID,
                        EquipmentAssetNumber = e.EquipmentAssetNumber,
                        Name = e.Name,
                        Description = e.Description,
                        EquipmentTypeID = e.EquipmentTypeID,
                        TypeName = e.Type.Name,
                        EquipmentStatusID = e.EquipmentStatusID,
                        StatusName = e.Status.Name,
                        HolderPersonID = holder?.PersonID,
                        HolderName = holder == null
                            ? string.Empty
                            : holder.Person.FirstName + " " + holder.Person.LastName,
                        AssignedAt = holder?.DateCreate,
                        Condition = ParseCondition(holder?.Description)
                    };
                }).ToList();
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to load equipment list.");
                return new List<EquipmentDto>();
            }
        }

        // Condition is stored at the end of the assign note.
        private static string ParseCondition(string? description)
        {
            if (string.IsNullOrWhiteSpace(description))
                return string.Empty;

            int marker = description.LastIndexOf(": ",
                StringComparison.Ordinal);

            return marker < 0
                ? string.Empty
                : description.Substring(marker + 2).Trim();
        }

        public async Task<List<LookupDto>> GetTypesAsync(
            CancellationToken cancellationToken = default)
        {
            try
            {
                // EquipmentType.IsDeleted is an unmapped field, so no filter here.
                return await context.EquipmentTypes
                    .OrderBy(x => x.Name)
                    .Select(x => new LookupDto { ID = x.EquipmentTypeID, Name = x.Name })
                    .ToListAsync(cancellationToken);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to load equipment types.");
                return new List<LookupDto>();
            }
        }

        public async Task<List<LookupDto>> GetStatusesAsync(
            CancellationToken cancellationToken = default)
        {
            try
            {
                return await context.EquipmentStatuses
                    .OrderBy(x => x.Name)
                    .Select(x => new LookupDto { ID = x.EquipmentStatusID, Name = x.Name })
                    .ToListAsync(cancellationToken);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to load equipment statuses.");
                return new List<LookupDto>();
            }
        }

        public async Task<List<PersonDto>> GetPeopleAsync(
            CancellationToken cancellationToken = default)
        {
            try
            {
                // The super admin never receives equipment.
                var adminPersonIds = await context.Users
                    .Where(u => u.Username == "admin")
                    .Select(u => u.PersonID)
                    .ToListAsync(cancellationToken);

                return await context.Persons
                    .Where(p => !adminPersonIds.Contains(p.PersonID))
                    .OrderBy(p => p.FirstName)
                    .ThenBy(p => p.LastName)
                    .Select(p => new PersonDto
                    {
                        PersonID = p.PersonID,
                        FirstName = p.FirstName,
                        LastName = p.LastName,
                        NationaleCode = p.NationaleCode,
                        CellPhone = p.CellPhone
                    })
                    .ToListAsync(cancellationToken);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to load people for assignment.");
                return new List<PersonDto>();
            }
        }

        public async Task<ServiceResult> AddEquipmentAsync(
            EquipmentDto dto,
            CancellationToken cancellationToken = default)
        {
            try
            {
                if (!CurrentUserContext.Has("Equipment.Create"))
                    return NoPermission();

                var validation = Validate(dto);
                if (validation != null)
                    return validation;

                long assetNumber = dto.EquipmentAssetNumber;

                if (assetNumber > 0 && await AssetNumberExistsAsync(
                        assetNumber, null, cancellationToken))
                {
                    return ServiceResult.Fail(
                        "This asset number is already in use.");
                }

                if (assetNumber <= 0)
                    assetNumber = await GenerateAssetNumberAsync(cancellationToken);

                var equipment = new Equipment
                {
                    EquipmentID = Guid.CreateVersion7(),
                    EquipmentAssetNumber = assetNumber,
                    Name = dto.Name.Trim(),
                    Description = dto.Description?.Trim(),
                    EquipmentTypeID = dto.EquipmentTypeID,
                    Type = null!,
                    EquipmentStatusID = dto.EquipmentStatusID,
                    Status = null!
                };

                await context.Equipments.AddAsync(equipment, cancellationToken);
                await context.SaveChangesAsync(cancellationToken);

                logger.LogInformation(
                    "Equipment added. AssetNumber={AssetNumber} Name={Name}",
                    assetNumber, equipment.Name);

                return ServiceResult.Ok();
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to add equipment {Name}.", dto?.Name);
                return ServiceResult.Fail(
                    "Could not add the equipment. Check the log for details.");
            }
        }

        public async Task<ServiceResult> UpdateEquipmentAsync(
            EquipmentDto dto,
            CancellationToken cancellationToken = default)
        {
            try
            {
                if (!CurrentUserContext.Has("Equipment.Edit"))
                    return NoPermission();

                var validation = Validate(dto);
                if (validation != null)
                    return validation;

                var equipment = await context.Equipments
                    .FirstOrDefaultAsync(
                        e => e.EquipmentID == dto.EquipmentID,
                        cancellationToken);

                if (equipment == null)
                    return ServiceResult.Fail("Equipment was not found.");

                if (dto.EquipmentAssetNumber > 0 &&
                    dto.EquipmentAssetNumber != equipment.EquipmentAssetNumber &&
                    await AssetNumberExistsAsync(
                        dto.EquipmentAssetNumber,
                        dto.EquipmentID,
                        cancellationToken))
                {
                    return ServiceResult.Fail(
                        "This asset number is already in use.");
                }

                equipment.Name = dto.Name.Trim();
                equipment.Description = dto.Description?.Trim();
                equipment.EquipmentTypeID = dto.EquipmentTypeID;
                equipment.EquipmentStatusID = dto.EquipmentStatusID;

                if (dto.EquipmentAssetNumber > 0)
                    equipment.EquipmentAssetNumber = dto.EquipmentAssetNumber;

                await context.SaveChangesAsync(cancellationToken);

                logger.LogInformation(
                    "Equipment updated. Id={EquipmentId}", dto.EquipmentID);

                return ServiceResult.Ok();
            }
            catch (Exception ex)
            {
                logger.LogError(
                    ex, "Failed to update equipment {EquipmentId}.",
                    dto?.EquipmentID);

                return ServiceResult.Fail(
                    "Could not update the equipment. Check the log for details.");
            }
        }

        public async Task<ServiceResult> DeleteEquipmentAsync(
            Guid equipmentId,
            CancellationToken cancellationToken = default)
        {
            try
            {
                if (!CurrentUserContext.Has("Equipment.Delete"))
                    return NoPermission();

                var equipment = await context.Equipments
                    .Include(e => e.Status)
                    .FirstOrDefaultAsync(
                        e => e.EquipmentID == equipmentId,
                        cancellationToken);

                if (equipment == null)
                    return ServiceResult.Fail("Equipment was not found.");

                // Delete only when every related record is deleted.
                bool hasActiveTransaction = await context.Transactions
                    .IgnoreQueryFilters()
                    .AnyAsync(
                        t => t.EquipmentID == equipmentId && !t.IsDeleted,
                        cancellationToken);

                if (hasActiveTransaction)
                {
                    return ServiceResult.Fail(
                        "This record has active related records and cannot be deleted.");
                }

                equipment.IsDeleted = true;
                await context.SaveChangesAsync(cancellationToken);

                logger.LogInformation(
                    "Equipment deleted. Id={EquipmentId}", equipmentId);

                return ServiceResult.Ok();
            }
            catch (Exception ex)
            {
                logger.LogError(
                    ex, "Failed to delete equipment {EquipmentId}.", equipmentId);

                return ServiceResult.Fail(
                    "Could not delete the equipment. Check the log for details.");
            }
        }

        private static ServiceResult NoPermission() =>
            ServiceResult.Fail("You do not have permission for this action.");

        private static ServiceResult? Validate(EquipmentDto dto)
        {
            if (dto == null || string.IsNullOrWhiteSpace(dto.Name))
                return ServiceResult.Fail("Equipment name is required.");

            if (dto.EquipmentTypeID == Guid.Empty)
                return ServiceResult.Fail("Please select an equipment type.");

            if (dto.EquipmentStatusID == Guid.Empty)
                return ServiceResult.Fail("Please select an equipment status.");

            return null;
        }

        private async Task<bool> AssetNumberExistsAsync(
            long assetNumber,
            Guid? exceptEquipmentId,
            CancellationToken cancellationToken)
        {
            // IgnoreQueryFilters so deleted assets keep their number reserved.
            return await context.Equipments
                .IgnoreQueryFilters()
                .AnyAsync(e =>
                    e.EquipmentAssetNumber == assetNumber &&
                    (exceptEquipmentId == null ||
                     e.EquipmentID != exceptEquipmentId),
                    cancellationToken);
        }

        private async Task<long> GenerateAssetNumberAsync(
            CancellationToken cancellationToken)
        {
            // Keep trying until we find a free 8-digit number.
            for (int attempt = 0; attempt < 20; attempt++)
            {
                long candidate = Random.Shared.NextInt64(10_000_000, 99_999_999);

                if (!await AssetNumberExistsAsync(
                        candidate, null, cancellationToken))
                {
                    return candidate;
                }
            }

            throw new InvalidOperationException(
                "Could not generate a unique asset number.");
        }

        internal static bool IsAssignMode(string modeName)
        {
            return modeName.Contains("assign", StringComparison.OrdinalIgnoreCase)
                || modeName.Contains("checkout", StringComparison.OrdinalIgnoreCase);
        }
    }
}
