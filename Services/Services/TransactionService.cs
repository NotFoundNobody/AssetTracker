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
    public class TransactionService(
        AppDbContext context,
        ILogger<TransactionService> logger) : ITransactionService
    {
        public async Task<ServiceResult> AssignAsync(
            Guid equipmentId,
            Guid personId,
            string? description,
            CancellationToken cancellationToken = default)
        {
            try
            {
                if (!CurrentUserContext.Has("Equipment.Assign"))
                {
                    return ServiceResult.Fail(
                        "You do not have permission for this action.");
                }

                var equipment = await context.Equipments
                    .Include(e => e.Status)
                    .FirstOrDefaultAsync(
                        e => e.EquipmentID == equipmentId,
                        cancellationToken);

                if (equipment == null)
                    return ServiceResult.Fail("Equipment was not found.");

                var person = await context.Persons
                    .FirstOrDefaultAsync(
                        p => p.PersonID == personId,
                        cancellationToken);

                if (person == null)
                    return ServiceResult.Fail("Person was not found.");

                if (IsStatus(equipment.Status.Name, "maintenance", "retired"))
                {
                    return ServiceResult.Fail(
                        $"This equipment is {equipment.Status.Name} and cannot be assigned.");
                }

                var latest = await GetLatestTransactionAsync(
                    equipmentId, cancellationToken);

                if (latest != null &&
                    EquipmentService.IsAssignMode(latest.TransactionMode.Name))
                {
                    return ServiceResult.Fail(
                        "This equipment is already assigned. Return it first.");
                }

                var mode = await GetModeAsync("Assign", cancellationToken);
                var assignedStatus = await GetStatusAsync(
                    "تحویل‌شده", cancellationToken);

                if (mode == null || assignedStatus == null)
                {
                    return ServiceResult.Fail(
                        "Assign mode or Assigned status is missing. Restart the app to seed them.");
                }

                var assignTransactionId = Guid.CreateVersion7();

                await context.Transactions.AddAsync(new Transaction
                {
                    TransactionID = assignTransactionId,
                    PersonID = personId,
                    Person = null!,
                    EquipmentID = equipmentId,
                    Equipment = null!,
                    TransactionModeID = mode.TransactionModeID,
                    TransactionMode = null!,
                    EquipmentStatusID = assignedStatus.EquipmentStatusID,
                    Status = null!,
                    Description = description?.Trim()
                }, cancellationToken);

                equipment.EquipmentStatusID = assignedStatus.EquipmentStatusID;

                AddConditionHistory(
                    equipmentId, personId, assignTransactionId,
                    "Assign", description);

                await context.SaveChangesAsync(cancellationToken);

                logger.LogInformation(
                    "Equipment assigned. EquipmentId={EquipmentId} PersonId={PersonId}",
                    equipmentId, personId);

                return ServiceResult.Ok();
            }
            catch (Exception ex)
            {
                logger.LogError(
                    ex,
                    "Failed to assign equipment {EquipmentId} to {PersonId}.",
                    equipmentId, personId);

                return ServiceResult.Fail(
                    "Could not assign the equipment. Check the log for details.");
            }
        }

        public async Task<ServiceResult> ReturnAsync(
            Guid equipmentId,
            string? description,
            CancellationToken cancellationToken = default)
        {
            try
            {
                if (!CurrentUserContext.Has("Equipment.Return"))
                {
                    return ServiceResult.Fail(
                        "You do not have permission for this action.");
                }

                var equipment = await context.Equipments
                    .FirstOrDefaultAsync(
                        e => e.EquipmentID == equipmentId,
                        cancellationToken);

                if (equipment == null)
                    return ServiceResult.Fail("Equipment was not found.");

                var latest = await GetLatestTransactionAsync(
                    equipmentId, cancellationToken);

                if (latest == null ||
                    !EquipmentService.IsAssignMode(latest.TransactionMode.Name))
                {
                    return ServiceResult.Fail(
                        "This equipment is not assigned to anyone.");
                }

                var mode = await GetModeAsync("Return", cancellationToken);
                var availableStatus = await GetStatusAsync(
                    "موجود", cancellationToken);

                if (mode == null || availableStatus == null)
                {
                    return ServiceResult.Fail(
                        "Return mode or Available status is missing. Restart the app to seed them.");
                }

                var returnTransactionId = Guid.CreateVersion7();

                await context.Transactions.AddAsync(new Transaction
                {
                    TransactionID = returnTransactionId,
                    PersonID = latest.PersonID,
                    Person = null!,
                    EquipmentID = equipmentId,
                    Equipment = null!,
                    TransactionModeID = mode.TransactionModeID,
                    TransactionMode = null!,
                    EquipmentStatusID = availableStatus.EquipmentStatusID,
                    Status = null!,
                    Description = description?.Trim()
                }, cancellationToken);

                equipment.EquipmentStatusID =
                    availableStatus.EquipmentStatusID;

                AddConditionHistory(
                    equipmentId, latest.PersonID, returnTransactionId,
                    "Return", description);

                await context.SaveChangesAsync(cancellationToken);

                logger.LogInformation(
                    "Equipment returned. EquipmentId={EquipmentId}",
                    equipmentId);

                return ServiceResult.Ok();
            }
            catch (Exception ex)
            {
                logger.LogError(
                    ex, "Failed to return equipment {EquipmentId}.",
                    equipmentId);

                return ServiceResult.Fail(
                    "Could not return the equipment. Check the log for details.");
            }
        }

        // Condition history row for later reporting and export.
        private void AddConditionHistory(
            Guid equipmentId,
            Guid? personId,
            Guid transactionId,
            string direction,
            string? description)
        {
            string condition = string.Empty;

            if (!string.IsNullOrWhiteSpace(description))
            {
                int marker = description.LastIndexOf(": ",
                    StringComparison.Ordinal);

                if (marker >= 0)
                    condition = description
                        .Substring(marker + 2).Trim();
            }

            context.AssetConditionHistories.Add(
                new AssetConditionHistory
                {
                    EquipmentID = equipmentId,
                    Equipment = null!,
                    PersonID = personId,
                    TransactionID = transactionId,
                    Direction = direction,
                    Condition = condition,
                    Note = description?.Trim()
                });
        }

        public async Task<List<TransactionDto>> GetEquipmentHistoryAsync(
            Guid equipmentId,
            CancellationToken cancellationToken = default)
        {
            try
            {
                return await context.Transactions
                    .Where(t => t.EquipmentID == equipmentId)
                    .OrderByDescending(t => t.DateCreate)
                    .Select(t => new TransactionDto
                    {
                        TransactionID = t.TransactionID,
                        ModeName = t.TransactionMode.Name,
                        EquipmentName = t.Equipment.Name,
                        PersonName =
                            t.Person.FirstName + " " + t.Person.LastName,
                        Description = t.Description,
                        DateCreate = t.DateCreate
                    })
                    .ToListAsync(cancellationToken);
            }
            catch (Exception ex)
            {
                logger.LogError(
                    ex,
                    "Failed to load history for equipment {EquipmentId}.",
                    equipmentId);

                return new List<TransactionDto>();
            }
        }

        private async Task<Transaction?> GetLatestTransactionAsync(
            Guid equipmentId,
            CancellationToken cancellationToken)
        {
            return await context.Transactions
                .Include(t => t.TransactionMode)
                .Where(t => t.EquipmentID == equipmentId)
                .OrderByDescending(t => t.DateCreate)
                .FirstOrDefaultAsync(cancellationToken);
        }

        private async Task<TransactionMode?> GetModeAsync(
            string name,
            CancellationToken cancellationToken)
        {
            return await context.TransactionModes
                .FirstOrDefaultAsync(
                    m => m.Name == name, cancellationToken);
        }

        private async Task<EquipmentStatus?> GetStatusAsync(
            string name,
            CancellationToken cancellationToken)
        {
            return await context.EquipmentStatuses
                .FirstOrDefaultAsync(
                    s => s.Name == name, cancellationToken);
        }

        private static bool IsStatus(string statusName, params string[] names)
        {
            return names.Any(n => statusName.Contains(
                n, StringComparison.OrdinalIgnoreCase));
        }
    }
}
