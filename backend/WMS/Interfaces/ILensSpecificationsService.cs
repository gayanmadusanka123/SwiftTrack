using WMS.DTOs;

namespace WMS.Interfaces
{
    public interface ILensSpecificationsService
    {
        Task<IEnumerable<LensSpecificationsResponse>> GetAllAsync();

        Task<LensSpecificationsResponse?> GetByEquipmentModelIdAsync(int equipmentModelId);

        Task<LensSpecificationsResponse> CreateAsync(
            int equipmentModelId,
            LensSpecificationsRequest request);

        Task<LensSpecificationsResponse?> UpdateAsync(
            int equipmentModelId,
            LensSpecificationsRequest request);

        Task<bool> DeleteAsync(int equipmentModelId);
    }
}
