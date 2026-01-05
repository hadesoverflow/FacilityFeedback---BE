using Facility_Feedback.Repository.Models;

namespace Facility_Feedback.Service.Interfaces;

public interface ITicketService
{
    IEnumerable<Ticket> GetAll(string? status, string? departmentId, string? reporterId, string? assigneeId);
    Ticket? GetById(string id);
    Ticket Create(string title, string description, string categoryId, string departmentId, string reporterId, TicketPriority priority, string? assigneeId, string? location, List<string>? attachments);
    Ticket? UpdateStatus(string id, TicketStatus status, string? assigneeId);
    Ticket? Assign(string id, string assigneeId);
    IEnumerable<TicketHistory> GetHistory(string id);
    IEnumerable<TicketComment> GetComments(string ticketId);
    TicketComment? AddComment(string ticketId, string userId, string content, bool isInternal);
}


