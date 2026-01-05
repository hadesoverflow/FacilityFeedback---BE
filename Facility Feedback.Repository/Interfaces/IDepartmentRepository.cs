using Facility_Feedback.Repository.Models;

namespace Facility_Feedback.Repository.Interfaces;

public interface IDepartmentRepository
{
    IEnumerable<Department> GetAll();
    Department? GetById(string id);
    Department Create(string name, string code, string? description, string? managerId);
    Department? Update(string id, string name, string code, string? description, string? managerId);
    bool Delete(string id);
}


