using WMS.DTOs;

namespace WMS.Interfaces
{
    public interface IMaintenanceRecordService
    {
        Task<IEnumerable<MaintenanceRecordResponse>> GetAllAsync();
        Task<MaintenanceRecordResponse?> GetByIdAsync(int id);
        Task<MaintenanceRecordResponse> CreateAsync(MaintenanceRecordRequest request);
        Task<MaintenanceRecordResponse?> UpdateAsync(int id, MaintenanceRecordRequest request);
        Task<bool> DeleteAsync(int id);
        Task<IEnumerable<MaintenanceRecordResponse>> GetByEquipmentUnitIdAsync(
            int equipmentUnitId);
    }
}
