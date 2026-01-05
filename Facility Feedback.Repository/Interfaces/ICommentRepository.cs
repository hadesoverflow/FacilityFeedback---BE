using Facility_Feedback.Repository.Models;

namespace Facility_Feedback.Repository.Interfaces;

public interface ICommentRepository
{
    IEnumerable<TicketComment> GetByTicketId(string ticketId);
    TicketComment? Add(TicketComment comment);
}


