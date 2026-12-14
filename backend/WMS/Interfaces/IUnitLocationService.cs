using WMS.DTOs;

namespace WMS.Interfaces
{
    public interface IUnitLocationService
    {
        Task<bool> AssignLocationAsync(
            int equipmentUnitId,
            AssignUnitLocationRequest request);

        Task<IEnumerable<UnitLocationHistoryResponse>> GetHistoryAsync(
            int equipmentUnitId);
    }
}
