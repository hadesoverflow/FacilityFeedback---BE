using Facility_Feedback.Repository.Models;

namespace Facility_Feedback.Repository.Interfaces;

public interface IShiftRepository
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

