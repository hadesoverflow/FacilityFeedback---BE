using Facility_Feedback.Repository.Models;

namespace Facility_Feedback.Repository.Interfaces;

public interface IUserRepository
{
    IEnumerable<User> GetAll();
    User? GetById(string id);
    User? UpdateDepartment(string id, string? departmentId);
    User Create(string email, string passwordHash, string fullName, UserRole role, string? departmentId);
    User? Update(string id, string email, string fullName, UserRole role, string? departmentId);
    bool Delete(string id);
}


