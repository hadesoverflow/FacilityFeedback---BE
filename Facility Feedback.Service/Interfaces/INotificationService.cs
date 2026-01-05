using Facility_Feedback.Repository.Models;

namespace Facility_Feedback.Service.Interfaces;

public interface INotificationService
{
    IEnumerable<Notification> GetByUserId(string userId, bool? isRead = null);
    Notification? GetById(string id);
    Notification Create(Notification notification);
    Notification? MarkAsRead(string id);
    int GetUnreadCount(string userId);
    bool Delete(string id);
}

