using WMS.DTOs;

namespace WMS.Interfaces
{
    public interface IStorageLocationService
    {
        Task<IEnumerable<StorageLocationResponse>> GetAllAsync();
        Task<StorageLocationResponse?> GetByIdAsync(int id);
        Task<StorageLocationResponse> CreateAsync(StorageLocationRequest request);
        Task<StorageLocationResponse?> UpdateAsync(int id, StorageLocationRequest request);
        Task<bool> DeleteAsync(int id);
        Task<IEnumerable<EquipmentUnitResponse>> GetEquipmentUnitsAsync(int locationId);
    }
}
