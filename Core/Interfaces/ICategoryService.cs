using Core.DTO;
using Core.Models;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Core.Interfaces
{
    public interface ICategoryService
    {
        Task<List<CategoryItemDto>> GetTypesAsync(
            CancellationToken cancellationToken = default);

        Task<List<CategoryItemDto>> GetStatusesAsync(
            CancellationToken cancellationToken = default);

        Task<ServiceResult> AddTypeAsync(
            string name, string? description,
            CancellationToken cancellationToken = default);

        Task<ServiceResult> UpdateTypeAsync(
            Guid id, string name, string? description,
            CancellationToken cancellationToken = default);

        Task<ServiceResult> DeleteTypeAsync(
            Guid id,
            CancellationToken cancellationToken = default);

        Task<ServiceResult> AddStatusAsync(
            string name, string? description,
            CancellationToken cancellationToken = default);

        Task<ServiceResult> UpdateStatusAsync(
            Guid id, string name, string? description,
            CancellationToken cancellationToken = default);

        Task<ServiceResult> DeleteStatusAsync(
            Guid id,
            CancellationToken cancellationToken = default);
    }
}
