using AssetTracker.Data;
using Core.DTO;
using Core.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Services
{
    public class DashboardService(
        AppDbContext context,
        ILogger<DashboardService> logger) : IDashboardService
    {
        // Status names are seeded in phase 1 (Available, Assigned, Maintenance, Retired).
        // Matching is keyword based so existing custom names still count correctly.
        private static readonly string[] AssignedKeywords =
            { "assign", "in use", "checked out", "تحویل" };

        private static readonly string[] AvailableKeywords =
            { "avail", "ready", "in stock", "موجود" };

        public async Task<DashboardDto> GetDashboardAsync(
            CancellationToken cancellationToken = default)
        {
            try
            {
            var now = DateTime.Now;
            var monthStart = new DateTime(now.Year, now.Month, 1);
            var chartStart = monthStart.AddMonths(-11);

            // Equipment status distribution drives the donut chart and the
            // assigned/available counters, so it is loaded once.
            var statusDistribution = await context.Equipments
                .GroupBy(e => e.Status.Name)
                .Select(g => new StatusDistributionDto
                {
                    StatusName = g.Key,
                    Count = g.Count()
                })
                .OrderByDescending(x => x.Count)
                .ToListAsync(cancellationToken);

            var dashboard = new DashboardDto
            {
                TotalAssets = statusDistribution.Sum(x => x.Count),
                AssignedAssets = SumByKeywords(statusDistribution, AssignedKeywords),
                AvailableAssets = SumByKeywords(statusDistribution, AvailableKeywords),
                TotalPeople = await context.Persons.CountAsync(cancellationToken),
                AssetsAddedThisMonth = await context.Equipments
                    .CountAsync(e => e.DateCreate >= monthStart, cancellationToken),
                AssignmentsThisMonth = await context.Transactions
                    .CountAsync(t => t.DateCreate >= monthStart, cancellationToken),
                PeopleAddedThisMonth = await context.Persons
                    .CountAsync(p => p.DateCreate >= monthStart, cancellationToken),
                StatusDistribution = statusDistribution
            };

            dashboard.MonthlyAssignments =
                await GetMonthlyAssignmentsAsync(chartStart, cancellationToken);

            dashboard.RecentActivities =
                await GetRecentActivitiesAsync(cancellationToken);

            return dashboard;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to load dashboard data.");
                throw;
            }
        }

        private async Task<List<MonthlyActivityDto>> GetMonthlyAssignmentsAsync(
            DateTime chartStart,
            CancellationToken cancellationToken)
        {
            var transactionDates = await context.Transactions
                .Where(t => t.DateCreate >= chartStart)
                .Select(t => t.DateCreate)
                .ToListAsync(cancellationToken);

            var months = new List<MonthlyActivityDto>();

            for (int i = 0; i < 12; i++)
            {
                var month = chartStart.AddMonths(i);

                months.Add(new MonthlyActivityDto
                {
                    Label = month.ToString("MMM", CultureInfo.InvariantCulture),
                    Count = transactionDates.Count(d =>
                        d.Year == month.Year && d.Month == month.Month)
                });
            }

            return months;
        }

        private async Task<List<RecentActivityDto>> GetRecentActivitiesAsync(
            CancellationToken cancellationToken)
        {
            var activities = await context.Transactions
                .OrderByDescending(t => t.DateCreate)
                .Take(4)
                .Select(t => new RecentActivityDto
                {
                    Title = t.TransactionMode.Name,
                    Detail = t.Equipment.Name + " - " +
                             t.Person.FirstName + " " + t.Person.LastName,
                    OccurredAt = t.DateCreate
                })
                .ToListAsync(cancellationToken);

            if (activities.Count > 0)
                return activities;

            // No transactions yet: fall back to the newest people and assets
            // so the card still reflects real data instead of sample rows.
            var people = await context.Persons
                .OrderByDescending(p => p.DateCreate)
                .Take(4)
                .Select(p => new RecentActivityDto
                {
                    Title = "Person registered",
                    Detail = p.FirstName + " " + p.LastName,
                    OccurredAt = p.DateCreate
                })
                .ToListAsync(cancellationToken);

            var assets = await context.Equipments
                .OrderByDescending(e => e.DateCreate)
                .Take(4)
                .Select(e => new RecentActivityDto
                {
                    Title = "Asset registered",
                    Detail = e.Name,
                    OccurredAt = e.DateCreate
                })
                .ToListAsync(cancellationToken);

            return people
                .Concat(assets)
                .OrderByDescending(a => a.OccurredAt)
                .Take(4)
                .ToList();
        }

        private static int SumByKeywords(
            List<StatusDistributionDto> distribution,
            string[] keywords)
        {
            return distribution
                .Where(x => keywords.Any(k =>
                    x.StatusName.Contains(k, StringComparison.OrdinalIgnoreCase)))
                .Sum(x => x.Count);
        }
    }
}
