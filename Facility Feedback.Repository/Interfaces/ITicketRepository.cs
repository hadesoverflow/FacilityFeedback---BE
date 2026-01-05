using Facility_Feedback.Repository.Models;

namespace Facility_Feedback.Repository.Interfaces;

public interface ITicketRepository
{
    IEnumerable<Ticket> GetAll(string? status, string? departmentId, string? reporterId = null, string? assigneeId = null);
    Ticket? GetById(string id);
    Ticket Add(Ticket ticket);
    Ticket? Update(Ticket ticket);
    Ticket? UpdateStatus(string id, TicketStatus status, string? assigneeId);
    Ticket? Assign(string ticketId, string assigneeId);
    IEnumerable<TicketHistory> GetHistory(string ticketId);
    IEnumerable<TicketComment> GetComments(string ticketId);
    TicketComment? AddComment(string ticketId, string userId, string content, bool isInternal);
}


