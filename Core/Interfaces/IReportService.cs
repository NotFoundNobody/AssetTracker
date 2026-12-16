using Core.DTO;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Core.Interfaces
{
    public interface IReportService
    {
        Task<List<ReportRowDto>> GetStatusSummaryAsync(
            CancellationToken cancellationToken = default);

        Task<List<ReportRowDto>> GetTypeSummaryAsync(
            CancellationToken cancellationToken = default);

        Task<List<ReportRowDto>> GetHolderSummaryAsync(
            CancellationToken cancellationToken = default);

        Task<List<TransactionDto>> GetHistoryAsync(
            DateTime from, DateTime to,
            CancellationToken cancellationToken = default);
    }
}
