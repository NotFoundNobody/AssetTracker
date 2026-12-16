using Core.DTO;
using Core.Models;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Core.Interfaces
{
    public interface ITransactionService
    {
        Task<ServiceResult> AssignAsync(
            Guid equipmentId,
            Guid personId,
            string? description,
            CancellationToken cancellationToken = default);

        Task<ServiceResult> ReturnAsync(
            Guid equipmentId,
            string? description,
            CancellationToken cancellationToken = default);

        Task<List<TransactionDto>> GetEquipmentHistoryAsync(
            Guid equipmentId,
            CancellationToken cancellationToken = default);
    }
}
