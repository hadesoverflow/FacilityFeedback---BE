using System.ComponentModel.DataAnnotations;

namespace FacilityFeedback.Models
{
    public class CreateTicketRequest
    {
        [Required]
        public string Title { get; set; } = string.Empty;

        [Required]
        public string Description { get; set; } = string.Empty;

        [Required]
        public string CategoryId { get; set; } = string.Empty;

        [Required]
        public string DepartmentId { get; set; } = string.Empty;

        [Required]
        public string ReporterId { get; set; } = string.Empty;

        [Required]
        public string Priority { get; set; } = "medium";

        public string? AssigneeId { get; set; }
        public string? Location { get; set; }
        public List<string>? AttachmentUrls { get; set; }
    }

    public class UpdateTicketStatusRequest
    {
        [Required]
        public string Status { get; set; } = "open";

        public string? AssigneeId { get; set; }
    }

    public class AssignTicketRequest
    {
        [Required]
        public string AssigneeId { get; set; } = string.Empty;
    }

    public class AddCommentRequest
    {
        [Required]
        public string UserId { get; set; } = string.Empty;

        [Required]
        public string Content { get; set; } = string.Empty;

        public bool IsInternal { get; set; }
    }
}

