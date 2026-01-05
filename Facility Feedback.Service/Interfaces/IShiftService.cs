using Facility_Feedback.Repository.Models;

namespace Facility_Feedback.Service.Interfaces;

public interface IShiftService
{
    IEnumerable<Shift> GetAll();
    IEnumerable<Shift> GetByDate(DateTime date);
    IEnumerable<Shift> GetByStaffUserId(string staffUserId);
    IEnumerable<Shift> GetByDepartmentId(string departmentId);
    Shift? GetById(string id);
    Shift? Create(Shift shift);
    Shift? Update(string id, Shift shift);
    bool Delete(string id);
}

