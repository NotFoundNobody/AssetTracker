using Core.DTO;
using Core.Models;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Core.Interfaces
{
    public interface IEquipmentService
    {
        Task<List<EquipmentDto>> GetEquipmentListAsync(
            CancellationToken cancellationToken = default);

        Task<List<LookupDto>> GetTypesAsync(
            CancellationToken cancellationToken = default);

        Task<List<LookupDto>> GetStatusesAsync(
            CancellationToken cancellationToken = default);

        Task<List<PersonDto>> GetPeopleAsync(
            CancellationToken cancellationToken = default);

        Task<ServiceResult> AddEquipmentAsync(
            EquipmentDto dto,
            CancellationToken cancellationToken = default);

        Task<ServiceResult> UpdateEquipmentAsync(
            EquipmentDto dto,
            CancellationToken cancellationToken = default);

        Task<ServiceResult> DeleteEquipmentAsync(
            Guid equipmentId,
            CancellationToken cancellationToken = default);
    }
}
