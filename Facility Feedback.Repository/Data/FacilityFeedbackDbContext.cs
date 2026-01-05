using Facility_Feedback.Repository.Models;

namespace Facility_Feedback.Repository.Data;

// In-memory DbContext replacement for demo/testing
public class FacilityFeedbackDbContext
{
    public List<User> Users { get; } = [];
    public List<Department> Departments { get; } = [];
    public List<FeedbackCategory> Categories { get; } = [];
    public List<Ticket> Tickets { get; } = [];
    public List<TicketComment> Comments { get; } = [];
    public List<TicketHistory> History { get; } = [];

    private int _ticketSequence = 0;
    private int _commentSequence = 0;
    private int _historySequence = 0;

    public FacilityFeedbackDbContext()
    {
        // No seed data - only use real data from SQL Server Database
    }

    public Ticket AddTicket(string title, string description, string categoryId, string departmentId, string reporterId, TicketPriority priority, string? assigneeId, string? location, List<string>? attachments)
    {
        _ticketSequence += 1;
        var category = Categories.FirstOrDefault(c => c.Id == categoryId);
        var now = DateTime.UtcNow;

        var ticket = new Ticket
        {
            Id = _ticketSequence.ToString(),
            TicketNumber = $"TKT-{now.Year}-{_ticketSequence:D4}",
            Title = title,
            Description = description,
            CategoryId = categoryId,
            DepartmentId = departmentId,
            Status = TicketStatus.Open,
            Priority = priority,
            ReporterId = reporterId,
            AssigneeId = assigneeId,
            Location = location,
            AttachmentUrls = attachments,
            SlaResponseDue = category != null ? now.AddHours(category.SlaResponseHours) : now.AddHours(4),
            SlaResolutionDue = category != null ? now.AddHours(category.SlaResolutionHours) : now.AddHours(24),
            IsSlaResponseBreached = false,
            IsSlaResolutionBreached = false,
            CreatedAt = now,
            UpdatedAt = now,
        };

        Tickets.Insert(0, ticket);

        History.Add(new TicketHistory
        {
            Id = (++_historySequence).ToString(),
            TicketId = ticket.Id,
            UserId = reporterId,
            Action = "created",
            NewValue = ticket.Status.ToString(),
            CreatedAt = now,
        });

        return ticket;
    }

    public Ticket? UpdateTicketStatus(string ticketId, TicketStatus status, string? assigneeId)
    {
        var ticket = Tickets.FirstOrDefault(t => t.Id == ticketId);
        if (ticket == null) return null;

        var now = DateTime.UtcNow;
        var oldStatus = ticket.Status;
        ticket.Status = status;
        ticket.AssigneeId = assigneeId ?? ticket.AssigneeId;
        ticket.UpdatedAt = now;

        if (status == TicketStatus.Resolved)
        {
            ticket.ResolvedAt = now;
        }
        if (status == TicketStatus.Closed)
        {
            ticket.ClosedAt = now;
        }

        History.Add(new TicketHistory
        {
            Id = (++_historySequence).ToString(),
            TicketId = ticket.Id,
            UserId = assigneeId ?? ticket.AssigneeId ?? ticket.ReporterId,
            Action = "status_changed",
            OldValue = oldStatus.ToString(),
            NewValue = status.ToString(),
            CreatedAt = now
        });

        return ticket;
    }

    public TicketComment? AddComment(string ticketId, string userId, string content, bool isInternal)
    {
        if (!Tickets.Any(t => t.Id == ticketId))
        {
            return null;
        }

        var comment = new TicketComment
        {
            Id = (++_commentSequence).ToString(),
            TicketId = ticketId,
            UserId = userId,
            Content = content,
            IsInternal = isInternal,
            CreatedAt = DateTime.UtcNow
        };

        Comments.Add(comment);
        return comment;
    }
}

