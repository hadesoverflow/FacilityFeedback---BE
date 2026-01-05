using Facility_Feedback.Repository.Models;
using Facility_Feedback.Service.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace FacilityFeedback.Controllers;

[ApiController]
[Route("api/[controller]")]
public class MessagesController : ControllerBase
{
    private readonly IMessageService _messageService;
    private readonly IUserService _userService;

    public MessagesController(IMessageService messageService, IUserService userService)
    {
        _messageService = messageService;
        _userService = userService;
    }

    // Get all messages for a user (sent or received)
    [HttpGet("user/{userId}")]
    public ActionResult<IEnumerable<object>> GetByUserId(string userId)
    {
        var messages = _messageService.GetByUserId(userId).ToList();
        
        var result = messages.Select(m => new
        {
            m.Id,
            m.TicketId,
            m.SenderId,
            m.ReceiverId,
            m.Content,
            m.IsRead,
            m.CreatedAt,
            m.ReadAt,
            Sender = _userService.GetById(m.SenderId),
            Receiver = _userService.GetById(m.ReceiverId),
        });

        return Ok(result);
    }

    [HttpGet("ticket/{ticketId}")]
    public ActionResult<IEnumerable<object>> GetByTicketId(string ticketId)
    {
        var messages = _messageService.GetByTicketId(ticketId).ToList();
        
        var result = messages.Select(m => new
        {
            m.Id,
            m.TicketId,
            m.SenderId,
            m.ReceiverId,
            m.Content,
            m.IsRead,
            m.CreatedAt,
            m.ReadAt,
            Sender = _userService.GetById(m.SenderId),
            Receiver = _userService.GetById(m.ReceiverId),
        });

        return Ok(result);
    }

    [HttpGet("ticket/{ticketId}/conversation")]
    public ActionResult<IEnumerable<object>> GetConversation(string ticketId, [FromQuery] string userId1, [FromQuery] string userId2)
    {
        if (string.IsNullOrWhiteSpace(userId1) || string.IsNullOrWhiteSpace(userId2))
        {
            return BadRequest("userId1 and userId2 are required");
        }

        var messages = _messageService.GetByTicketIdAndUsers(ticketId, userId1, userId2).ToList();
        
        var result = messages.Select(m => new
        {
            m.Id,
            m.TicketId,
            m.SenderId,
            m.ReceiverId,
            m.Content,
            m.IsRead,
            m.CreatedAt,
            m.ReadAt,
            Sender = _userService.GetById(m.SenderId),
            Receiver = _userService.GetById(m.ReceiverId),
        });

        return Ok(result);
    }

    // Get conversation between two users (direct messages, no ticket required)
    [HttpGet("conversation")]
    public ActionResult<IEnumerable<object>> GetDirectConversation([FromQuery] string userId1, [FromQuery] string userId2)
    {
        if (string.IsNullOrWhiteSpace(userId1) || string.IsNullOrWhiteSpace(userId2))
        {
            return BadRequest("userId1 and userId2 are required");
        }

        var messages = _messageService.GetDirectConversation(userId1, userId2).ToList();
        
        var result = messages.Select(m => new
        {
            m.Id,
            m.TicketId,
            m.SenderId,
            m.ReceiverId,
            m.Content,
            m.IsRead,
            m.CreatedAt,
            m.ReadAt,
            Sender = _userService.GetById(m.SenderId),
            Receiver = _userService.GetById(m.ReceiverId),
        });

        return Ok(result);
    }

    [HttpPost]
    public ActionResult<object> Create([FromBody] CreateMessageRequest request)
    {
        // TicketId is now optional for direct messages
        if (string.IsNullOrWhiteSpace(request.SenderId) || 
            string.IsNullOrWhiteSpace(request.ReceiverId) || 
            string.IsNullOrWhiteSpace(request.Content))
        {
            return BadRequest("SenderId, ReceiverId, and Content are required");
        }

        try
        {
            var message = _messageService.Create(request.TicketId, request.SenderId, request.ReceiverId, request.Content);
            
            var result = new
            {
                message.Id,
                message.TicketId,
                message.SenderId,
                message.ReceiverId,
                message.Content,
                message.IsRead,
                message.CreatedAt,
                message.ReadAt,
                Sender = _userService.GetById(message.SenderId),
                Receiver = _userService.GetById(message.ReceiverId),
            };

            return Ok(result);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = ex.Message });
        }
    }

    [HttpPatch("{id}/read")]
    public ActionResult<object> MarkAsRead(string id)
    {
        var message = _messageService.MarkAsRead(id);
        if (message is null) return NotFound();

        var result = new
        {
            message.Id,
            message.TicketId,
            message.SenderId,
            message.ReceiverId,
            message.Content,
            message.IsRead,
            message.CreatedAt,
            message.ReadAt,
            Sender = _userService.GetById(message.SenderId),
            Receiver = _userService.GetById(message.ReceiverId),
        };

        return Ok(result);
    }

    [HttpGet("user/{userId}/unread-count")]
    public ActionResult<int> GetUnreadCount(string userId, [FromQuery] string? ticketId = null)
    {
        var count = _messageService.GetUnreadCount(userId, ticketId);
        return Ok(count);
    }
}

public class CreateMessageRequest
{
    public string? TicketId { get; set; }
    public string SenderId { get; set; } = string.Empty;
    public string ReceiverId { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
}

