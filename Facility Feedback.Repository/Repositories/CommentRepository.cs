using Facility_Feedback.Repository.Data;
using Facility_Feedback.Repository.Interfaces;
using Facility_Feedback.Repository.Models;

namespace Facility_Feedback.Repository.Repositories;

public class CommentRepository(FacilityFeedbackDbContext store) : ICommentRepository
{
    private readonly FacilityFeedbackDbContext _store = store;

    public IEnumerable<TicketComment> GetByTicketId(string ticketId)
        => _store.Comments.Where(c => c.TicketId == ticketId).OrderByDescending(c => c.CreatedAt).ToList();

    public TicketComment? Add(TicketComment comment)
    {
        _store.Comments.Add(comment);
        return comment;
    }
}


