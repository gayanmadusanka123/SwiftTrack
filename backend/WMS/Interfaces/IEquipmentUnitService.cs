using WMS.DTOs;

namespace WMS.Interfaces
{
    public interface IEquipmentUnitService
    {
        Task<List<EquipmentUnitResponse>> GetAllAsync();
        Task<EquipmentUnitResponse?> GetByIdAsync(int id);
        Task<EquipmentUnitResponse> CreateAsync(EquipmentUnitRequest request);
        Task<EquipmentUnitResponse?> UpdateAsync(int id, EquipmentUnitRequest request);
        Task<bool> DeleteAsync(int id);
        Task<List<EquipmentUnitResponse>> GetAvailableAsync();
    }
}
