using WMS.DTOs;
using WMS.Model;

namespace WMS.Interfaces
{
    public interface IEquipmentModelService
    {
        Task<List<EquipmentModelResponse>> GetAllAsync();
        Task<EquipmentModelResponse?> GetByIdAsync(int id);
        Task<EquipmentModelResponse> CreateAsync(EquipmentModelRequest request);
        Task<EquipmentModelResponse?> UpdateAsync(int id, EquipmentModelRequest request);
        Task<bool> DeleteAsync(int id);

    }
}
