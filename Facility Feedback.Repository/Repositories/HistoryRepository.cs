using Facility_Feedback.Repository.Data;
using Facility_Feedback.Repository.Interfaces;
using Facility_Feedback.Repository.Models;

namespace Facility_Feedback.Repository.Repositories;

public class HistoryRepository(FacilityFeedbackDbContext store) : IHistoryRepository
{
    private readonly FacilityFeedbackDbContext _store = store;

    public IEnumerable<TicketHistory> GetByTicketId(string ticketId)
        => _store.History.Where(h => h.TicketId == ticketId).OrderByDescending(h => h.CreatedAt).ToList();

    public TicketHistory Add(TicketHistory history)
    {
        _store.History.Add(history);
        return history;
    }
}


