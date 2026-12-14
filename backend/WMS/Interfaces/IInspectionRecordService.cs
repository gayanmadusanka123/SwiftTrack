using WMS.DTOs;

namespace WMS.Interfaces
{
    public interface IInspectionRecordService
    {
        Task<IEnumerable<InspectionRecordResponse>> GetAllAsync();

        Task<InspectionRecordResponse?> GetByIdAsync(int id);

        Task<InspectionRecordResponse> CreateAsync(InspectionRecordRequest request);

        Task<IEnumerable<InspectionRecordResponse>>GetByEquipmentUnitIdAsync(int equipmentUnitId);
    }
}
