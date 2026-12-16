using AssetTracker.Data;
using Core.DTO;
using Core.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Services
{
    public class ReportService(
        AppDbContext context,
        ILogger<ReportService> logger) : IReportService
    {
        public async Task<List<ReportRowDto>> GetStatusSummaryAsync(
            CancellationToken cancellationToken = default)
        {
            try
            {
                return await context.Equipments
                    .GroupBy(e => e.Status.Name)
                    .Select(g => new ReportRowDto
                    {
                        Name = g.Key,
                        Detail = "Equipment by status",
                        Count = g.Count()
                    })
                    .OrderByDescending(r => r.Count)
                    .ToListAsync(cancellationToken);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to build status report.");
                return new List<ReportRowDto>();
            }
        }

        public async Task<List<ReportRowDto>> GetTypeSummaryAsync(
            CancellationToken cancellationToken = default)
        {
            try
            {
                return await context.Equipments
                    .GroupBy(e => e.Type.Name)
                    .Select(g => new ReportRowDto
                    {
                        Name = g.Key,
                        Detail = "Equipment by type",
                        Count = g.Count()
                    })
                    .OrderByDescending(r => r.Count)
                    .ToListAsync(cancellationToken);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to build type report.");
                return new List<ReportRowDto>();
            }
        }

        public async Task<List<ReportRowDto>> GetHolderSummaryAsync(
            CancellationToken cancellationToken = default)
        {
            try
            {
                // Latest transaction per asset decides the current holder.
                var latest = await context.Transactions
                    .Include(t => t.TransactionMode)
                    .Include(t => t.Person)
                    .OrderByDescending(t => t.DateCreate)
                    .ToListAsync(cancellationToken);

                return latest
                    .GroupBy(t => t.EquipmentID)
                    .Select(g => g.First())
                    .Where(t => EquipmentService.IsAssignMode(
                        t.TransactionMode.Name))
                    .GroupBy(t =>
                        t.Person.FirstName + " " + t.Person.LastName)
                    .Select(g => new ReportRowDto
                    {
                        Name = g.Key,
                        Detail = "Assets currently held",
                        Count = g.Count()
                    })
                    .OrderByDescending(r => r.Count)
                    .ToList();
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to build holder report.");
                return new List<ReportRowDto>();
            }
        }

        public async Task<List<TransactionDto>> GetHistoryAsync(
            DateTime from, DateTime to,
            CancellationToken cancellationToken = default)
        {
            try
            {
                DateTime toExclusive = to.Date.AddDays(1);

                return await context.Transactions
                    .Where(t =>
                        t.DateCreate >= from.Date &&
                        t.DateCreate < toExclusive)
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
                logger.LogError(ex, "Failed to load transaction history.");
                return new List<TransactionDto>();
            }
        }
    }
}
