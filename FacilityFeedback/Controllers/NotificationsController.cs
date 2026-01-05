using Facility_Feedback.Repository.Models;
using Facility_Feedback.Service.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace FacilityFeedback.Controllers;

[ApiController]
[Route("api/[controller]")]
public class NotificationsController : ControllerBase
{
    private readonly INotificationService _notificationService;

    public NotificationsController(INotificationService notificationService)
    {
        _notificationService = notificationService;
    }

    [HttpGet("user/{userId}")]
    public ActionResult<IEnumerable<Notification>> GetByUserId(string userId, [FromQuery] bool? isRead = null)
    {
        var notifications = _notificationService.GetByUserId(userId, isRead);
        return Ok(notifications);
    }

    [HttpGet("user/{userId}/unread-count")]
    public ActionResult<int> GetUnreadCount(string userId)
    {
        var count = _notificationService.GetUnreadCount(userId);
        return Ok(count);
    }

    [HttpGet("{id}")]
    public ActionResult<Notification> GetById(string id)
    {
        var notification = _notificationService.GetById(id);
        return notification is null ? NotFound() : Ok(notification);
    }

    [HttpPost]
    public ActionResult<Notification> Create([FromBody] CreateNotificationRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.UserId) || string.IsNullOrWhiteSpace(request.Title) || string.IsNullOrWhiteSpace(request.Message))
        {
            return BadRequest("UserId, Title, and Message are required");
        }

        try
        {
            var notification = new Notification
            {
                UserId = request.UserId,
                TicketId = request.TicketId,
                Title = request.Title,
                Message = request.Message,
                Type = request.Type ?? "info",
                IsRead = false,
                CreatedAt = DateTime.UtcNow,
            };

            var created = _notificationService.Create(notification);
            return Ok(created);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = ex.Message });
        }
    }

    [HttpPatch("{id}/read")]
    public ActionResult<Notification> MarkAsRead(string id)
    {
        var notification = _notificationService.MarkAsRead(id);
        return notification is null ? NotFound() : Ok(notification);
    }

    [HttpDelete("{id}")]
    public ActionResult Delete(string id)
    {
        var deleted = _notificationService.Delete(id);
        return deleted ? NoContent() : NotFound();
    }
}

public class CreateNotificationRequest
{
    public string UserId { get; set; } = string.Empty;
    public string? TicketId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string? Type { get; set; }
}

