using Facility_Feedback.Repository.Models;

namespace Facility_Feedback.Service.Interfaces;

public interface IMessageService
{
    IEnumerable<Message> GetByTicketId(string ticketId);
    IEnumerable<Message> GetByTicketIdAndUsers(string ticketId, string userId1, string userId2);
    IEnumerable<Message> GetByUserId(string userId);
    IEnumerable<Message> GetDirectConversation(string userId1, string userId2);
    Message Create(string? ticketId, string senderId, string receiverId, string content);
    Message? MarkAsRead(string id);
    int GetUnreadCount(string userId, string? ticketId = null);
}

