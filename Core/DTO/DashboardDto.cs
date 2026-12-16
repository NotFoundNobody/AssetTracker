using System;
using System.Collections.Generic;

namespace Core.DTO
{
    public class DashboardDto
    {
        public int TotalAssets { get; set; }
        public int AssignedAssets { get; set; }
        public int AvailableAssets { get; set; }
        public int TotalPeople { get; set; }

        public int AssetsAddedThisMonth { get; set; }
        public int AssignmentsThisMonth { get; set; }
        public int PeopleAddedThisMonth { get; set; }

        public List<MonthlyActivityDto> MonthlyAssignments { get; set; } = new();
        public List<StatusDistributionDto> StatusDistribution { get; set; } = new();
        public List<RecentActivityDto> RecentActivities { get; set; } = new();
    }

    public class MonthlyActivityDto
    {
        public required string Label { get; set; }
        public int Count { get; set; }
    }

    public class StatusDistributionDto
    {
        public required string StatusName { get; set; }
        public int Count { get; set; }
    }

    public class RecentActivityDto
    {
        public required string Title { get; set; }
        public required string Detail { get; set; }
        public DateTime OccurredAt { get; set; }
    }
}
