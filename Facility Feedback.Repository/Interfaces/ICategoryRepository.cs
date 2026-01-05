using Facility_Feedback.Repository.Models;

namespace Facility_Feedback.Repository.Interfaces;

public interface ICategoryRepository
{
    IEnumerable<FeedbackCategory> GetAll();
    FeedbackCategory? GetById(string id);
    FeedbackCategory? Update(string id, string name, string code, string? description, string? departmentId, int slaResponseHours, int slaResolutionHours, string defaultPriority, bool isActive);
    FeedbackCategory Create(string name, string code, string? description, string? departmentId, int slaResponseHours, int slaResolutionHours, string defaultPriority, bool isActive);
    bool Delete(string id);
}


