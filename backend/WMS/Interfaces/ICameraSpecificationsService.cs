using WMS.DTOs;

namespace WMS.Interfaces
{
    public interface ICameraSpecificationsService
    {
        Task<IEnumerable<CameraSpecificationsResponse>> GetAllAsync();
        Task<CameraSpecificationsResponse?> GetByEquipmentModelIdAsync(int equipmentModelId);

        Task<CameraSpecificationsResponse> CreateAsync(
            int equipmentModelId,
            CameraSpecificationsRequest request);

        Task<CameraSpecificationsResponse?> UpdateAsync(
            int equimentModelId,
            CameraSpecificationsRequest request);

        Task<bool> DeleteAsync(int equipmentModelId);
    }
}
