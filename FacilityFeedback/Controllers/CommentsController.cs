using Facility_Feedback.Repository.Models;
using Facility_Feedback.Service.Interfaces;
using FacilityFeedback.Models;
using Microsoft.AspNetCore.Mvc;

namespace FacilityFeedback.Controllers
{
    [ApiController]
    [Route("api/tickets/{ticketId}/[controller]")]
    public class CommentsController : ControllerBase
    {
        private readonly ITicketService _ticketService;
        private readonly IUserService _userService;

        public CommentsController(ITicketService ticketService, IUserService userService)
        {
            _ticketService = ticketService;
            _userService = userService;
        }

        [HttpGet]
        public ActionResult<IEnumerable<TicketComment>> GetForTicket(string ticketId)
        {
            var comments = _ticketService.GetComments(ticketId).Select(DecorateComment).ToList();
            return Ok(comments);
        }

        [HttpPost]
        public ActionResult<TicketComment> AddComment(string ticketId, [FromBody] AddCommentRequest request)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var comment = _ticketService.AddComment(ticketId, request.UserId, request.Content, request.IsInternal);
            if (comment is null) return NotFound();

            return CreatedAtAction(nameof(GetForTicket), new { ticketId }, DecorateComment(comment));
        }

        private TicketComment DecorateComment(TicketComment comment)
        {
            var user = _userService.GetById(comment.UserId);
            return new TicketComment
            {
                Id = comment.Id,
                TicketId = comment.TicketId,
                UserId = comment.UserId,
                User = user,
                Content = comment.Content,
                IsInternal = comment.IsInternal,
                CreatedAt = comment.CreatedAt
            };
        }
    }
}

