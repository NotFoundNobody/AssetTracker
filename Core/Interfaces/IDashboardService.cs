using Core.DTO;
using System.Threading;
using System.Threading.Tasks;

namespace Core.Interfaces
{
    public interface IDashboardService
    {
        Task<DashboardDto> GetDashboardAsync(CancellationToken cancellationToken = default);
    }
}
