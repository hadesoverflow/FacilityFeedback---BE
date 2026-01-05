using Facility_Feedback.Repository.Models;

namespace Facility_Feedback.Repository.Interfaces;

public interface IHistoryRepository
{
    IEnumerable<TicketHistory> GetByTicketId(string ticketId);
    TicketHistory Add(TicketHistory history);
}


