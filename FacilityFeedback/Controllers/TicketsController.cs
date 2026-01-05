using Facility_Feedback.Repository.Models;
using Facility_Feedback.Service.Interfaces;
using FacilityFeedback.Models;
using Microsoft.AspNetCore.Mvc;
using System;

namespace FacilityFeedback.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class TicketsController : ControllerBase
    {
        private readonly ITicketService _ticketService;
        private readonly IUserService _userService;
        private readonly ICategoryService _categoryService;
        private readonly IDepartmentService _departmentService;
        private readonly INotificationService _notificationService;

        public TicketsController(ITicketService ticketService, IUserService userService, ICategoryService categoryService, IDepartmentService departmentService, INotificationService notificationService)
        {
            _ticketService = ticketService;
            _userService = userService;
            _categoryService = categoryService;
            _departmentService = departmentService;
            _notificationService = notificationService;
        }

        [HttpGet]
        public ActionResult<IEnumerable<Ticket>> GetAll(
            [FromQuery] string? status = null,
            [FromQuery] string? departmentId = null,
            [FromQuery] string? reporterId = null,
            [FromQuery] string? assigneeId = null)
        {
            System.Diagnostics.Debug.WriteLine("=== TicketsController.GetAll ===");
            System.Diagnostics.Debug.WriteLine($"Query params - Status: {status}, DepartmentId: {departmentId}, ReporterId: {reporterId}, AssigneeId: {assigneeId}");
            
            try
            {
                var tickets = _ticketService
                    .GetAll(status, departmentId, reporterId, assigneeId)
                    .Select(DecorateTicket)
                    .ToList();
                
                System.Diagnostics.Debug.WriteLine($"Returning {tickets.Count} tickets");
                return Ok(tickets);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"ERROR in GetAll: {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"Stack trace: {ex.StackTrace}");
                return StatusCode(500, new { message = "Lỗi khi lấy danh sách tickets", error = ex.Message });
            }
        }

        [HttpGet("{id}")]
        public ActionResult<Ticket> GetById(string id)
        {
            var ticket = _ticketService.GetById(id);
            return ticket is null ? NotFound() : Ok(DecorateTicket(ticket));
        }

        [HttpPost]
        public ActionResult<Ticket> Create([FromBody] CreateTicketRequest request)
        {
            System.Diagnostics.Debug.WriteLine("=== CREATE TICKET REQUEST ===");
            System.Diagnostics.Debug.WriteLine($"Title: {request?.Title}");
            System.Diagnostics.Debug.WriteLine($"Description: {request?.Description}");
            System.Diagnostics.Debug.WriteLine($"CategoryId: {request?.CategoryId} (type: {request?.CategoryId?.GetType()})");
            System.Diagnostics.Debug.WriteLine($"DepartmentId: {request?.DepartmentId} (type: {request?.DepartmentId?.GetType()})");
            System.Diagnostics.Debug.WriteLine($"ReporterId: {request?.ReporterId} (type: {request?.ReporterId?.GetType()})");
            System.Diagnostics.Debug.WriteLine($"Priority: {request?.Priority}");
            System.Diagnostics.Debug.WriteLine($"Location: {request?.Location}");

            if (!ModelState.IsValid)
            {
                System.Diagnostics.Debug.WriteLine("ModelState is invalid:");
                foreach (var error in ModelState)
                {
                    System.Diagnostics.Debug.WriteLine($"  {error.Key}: {string.Join(", ", error.Value.Errors.Select(e => e.ErrorMessage))}");
                }
                return BadRequest(new { message = "Invalid request data", errors = ModelState });
            }

            try
            {
                System.Diagnostics.Debug.WriteLine("Calling _ticketService.Create...");
                
                // Get priority from category's DefaultPriority if not specified
                TicketPriority priority = TicketPriority.Medium;
                Console.WriteLine($"=== Request.Priority: '{request.Priority}', CategoryId: '{request.CategoryId}' ===");
                
                // Always get priority from category first
                Console.WriteLine($"=== Looking for CategoryId: '{request.CategoryId}' ===");
                var category = _categoryService.GetById(request.CategoryId);
                Console.WriteLine($"=== Category found: {category != null}, Name: {category?.Name}, Code: {category?.Code}, PriorityDefault: {category?.PriorityDefault} ===");
                
                if (category != null)
                {
                    priority = category.PriorityDefault;
                    Console.WriteLine($"=== Using category default priority: {priority} ===");
                }
                              
                var ticket = _ticketService.Create(
                    request.Title,
                    request.Description,
                    request.CategoryId,
                    request.DepartmentId,
                    request.ReporterId,
                    priority,
                    request.AssigneeId,
                    request.Location,
                    request.AttachmentUrls
                );
                System.Diagnostics.Debug.WriteLine($"Ticket created with ID: {ticket.Id}, TicketNumber: {ticket.TicketNumber}");
                
                // Create notification for admins when Student creates a ticket
                try
                {
                    var reporter = _userService.GetById(ticket.ReporterId);
                    if (reporter != null && reporter.Role == UserRole.Student)
                    {
                        // Get all admin users
                        var allUsers = _userService.GetAll();
                        var adminUsers = allUsers.Where(u => u.Role == UserRole.DepartmentAdmin).ToList();
                        
                        System.Diagnostics.Debug.WriteLine($"Found {adminUsers.Count} admin users to notify");
                        
                        // Create notification for each admin
                        foreach (var admin in adminUsers)
                        {
                            try
                            {
                                var notification = new Notification
                                {
                                    UserId = admin.Id,
                                    TicketId = ticket.Id,
                                    Title = "Phản ánh mới từ sinh viên",
                                    Message = $"Sinh viên {reporter.FullName} đã tạo phản ánh mới: {ticket.Title}",
                                    Type = "info",
                                    IsRead = false,
                                    CreatedAt = DateTime.UtcNow,
                                };
                                
                                _notificationService.Create(notification);
                                System.Diagnostics.Debug.WriteLine($"Notification created for admin {admin.Email}");
                            }
                            catch (Exception notifEx)
                            {
                                // Log but don't fail ticket creation
                                System.Diagnostics.Debug.WriteLine($"WARNING: Failed to create notification for admin {admin.Email}: {notifEx.Message}");
                            }
                        }
                    }
                }
                catch (Exception notifEx)
                {
                    // Log but don't fail ticket creation
                    System.Diagnostics.Debug.WriteLine($"WARNING: Failed to create notifications: {notifEx.Message}");
                }
                
                var decoratedTicket = DecorateTicket(ticket);
                System.Diagnostics.Debug.WriteLine("Returning CreatedAtAction...");
                return CreatedAtAction(nameof(GetById), new { id = ticket.Id }, decoratedTicket);
            }
            catch (Exception ex)
            {
                // Log the exception
                System.Diagnostics.Debug.WriteLine($"ERROR creating ticket: {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"Stack trace: {ex.StackTrace}");
                if (ex.InnerException != null)
                {
                    System.Diagnostics.Debug.WriteLine($"Inner exception: {ex.InnerException.Message}");
                }
                
                // Provide user-friendly error messages
                string userMessage = "Lỗi khi tạo ticket";
                if (ex is ArgumentException argEx)
                {
                    userMessage = argEx.Message;
                }
                else if (ex.Message.Contains("FOREIGN KEY"))
                {
                    if (ex.Message.Contains("FK_Tickets_Reporter"))
                    {
                        userMessage = "ReporterId không tồn tại trong hệ thống. Vui lòng đăng nhập lại.";
                    }
                    else if (ex.Message.Contains("FK_Tickets_Category"))
                    {
                        userMessage = "CategoryId không hợp lệ.";
                    }
                    else if (ex.Message.Contains("FK_Tickets_Department"))
                    {
                        userMessage = "DepartmentId không hợp lệ.";
                    }
                    else
                    {
                        userMessage = "Dữ liệu không hợp lệ. Vui lòng kiểm tra lại thông tin.";
                    }
                }
                
                return StatusCode(500, new { 
                    message = userMessage, 
                    error = ex.Message,
                    details = ex.InnerException?.Message
                });
            }
        }

        [HttpPatch("{id}/status")]
        public ActionResult<Ticket> UpdateStatus(string id, [FromBody] UpdateTicketStatusRequest request)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            System.Diagnostics.Debug.WriteLine($"=== UpdateStatus called with id: {id}, status: {request?.Status} ===");
            
            // Get the ticket before update to check if assignee changed
            var oldTicket = _ticketService.GetById(id);
            if (oldTicket == null)
            {
                System.Diagnostics.Debug.WriteLine($"Ticket with id {id} not found");
                return NotFound(new { message = $"Ticket with id {id} not found" });
            }

            var statusParsed = Enum.TryParse<TicketStatus>(request.Status, true, out var s) ? s : TicketStatus.Open;
            System.Diagnostics.Debug.WriteLine($"Parsed status: {statusParsed}");
            
            var ticket = _ticketService.UpdateStatus(id, statusParsed, request.AssigneeId);
            
            if (ticket is null)
            {
                System.Diagnostics.Debug.WriteLine($"UpdateStatus returned null for id {id}");
                return NotFound(new { message = $"Failed to update ticket with id {id}" });
            }
            
            System.Diagnostics.Debug.WriteLine($"Ticket updated successfully: {ticket.Id}, new status: {ticket.Status}");

            // Create notifications for status changes and assignments
            try
            {
                var reporter = _userService.GetById(ticket.ReporterId);
                
                // Check if status changed
                if (oldTicket.Status != ticket.Status && reporter != null && reporter.Role == UserRole.Student)
                {
                    if (oldTicket.Status == TicketStatus.Open && ticket.Status == TicketStatus.InProgress)
                    {
                        // Status changed from Open to InProgress (Bắt đầu xử lý)
                        var inProgressNotification = new Notification
                        {
                            UserId = ticket.ReporterId,
                            TicketId = ticket.Id,
                            Title = "Ticket đang được xử lý",
                            Message = $"Yêu cầu của bạn đang được xử lý: {ticket.Title}",
                            Type = "info",
                            IsRead = false,
                            CreatedAt = DateTime.UtcNow,
                        };
                        _notificationService.Create(inProgressNotification);
                    }
                    else if (oldTicket.Status == TicketStatus.InProgress && ticket.Status == TicketStatus.Resolved)
                    {
                        // Status changed from InProgress to Resolved (Hoàn thành)
                        // Notification for Student (Reporter)
                        var resolvedNotification = new Notification
                        {
                            UserId = ticket.ReporterId,
                            TicketId = ticket.Id,
                            Title = "Phản ánh đã được xử lý",
                            Message = $"Phản ánh của bạn đã được xử lý thành công: {ticket.Title}",
                            Type = "success",
                            IsRead = false,
                            CreatedAt = DateTime.UtcNow,
                        };
                        _notificationService.Create(resolvedNotification);

                        // Notification for Admin(s)
                        var allUsers = _userService.GetAll();
                        var adminUsers = allUsers.Where(u => u.Role == UserRole.DepartmentAdmin).ToList();
                        foreach (var admin in adminUsers)
                        {
                            var adminNotification = new Notification
                            {
                                UserId = admin.Id,
                                TicketId = ticket.Id,
                                Title = "Ticket đã hoàn thành",
                                Message = $"Ticket #{ticket.TicketNumber} - {ticket.Title} đã được xử lý hoàn thành.",
                                Type = "success",
                                IsRead = false,
                                CreatedAt = DateTime.UtcNow,
                            };
                            _notificationService.Create(adminNotification);
                        }
                    }
                }

                // Check if assignee was changed (new assignment)
                var oldAssigneeId = oldTicket.AssigneeId;
                var newAssigneeId = request.AssigneeId ?? ticket.AssigneeId;
                
                if (!string.IsNullOrWhiteSpace(newAssigneeId) && oldAssigneeId != newAssigneeId)
                {
                    var assignee = _userService.GetById(newAssigneeId);
                    
                    if (assignee != null && reporter != null)
                    {
                        // Notification for Student (Reporter) - Assignment
                        var studentNotification = new Notification
                        {
                            UserId = ticket.ReporterId,
                            TicketId = ticket.Id,
                            Title = "Ticket đã được phân công",
                            Message = $"{assignee.FullName} sẽ xử lý yêu cầu của bạn: {ticket.Title}",
                            Type = "info",
                            IsRead = false,
                            CreatedAt = DateTime.UtcNow,
                        };
                        _notificationService.Create(studentNotification);

                        // Notification for Staff (Assignee)
                        var staffNotification = new Notification
                        {
                            UserId = newAssigneeId,
                            TicketId = ticket.Id,
                            Title = "Bạn đã được phân công ticket mới",
                            Message = $"Bạn đã được phân công xử lý ticket: {ticket.Title}",
                            Type = "info",
                            IsRead = false,
                            CreatedAt = DateTime.UtcNow,
                        };
                        _notificationService.Create(staffNotification);
                    }
                }
            }
            catch (Exception notifEx)
            {
                // Log but don't fail the update
                System.Diagnostics.Debug.WriteLine($"WARNING: Failed to create notifications: {notifEx.Message}");
            }

            return Ok(DecorateTicket(ticket));
        }

        [HttpPatch("{id}/assign")]
        public ActionResult<Ticket> AssignTicket(string id, [FromBody] AssignTicketRequest request)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var oldTicket = _ticketService.GetById(id);
            if (oldTicket == null) return NotFound();

            var ticket = _ticketService.Assign(id, request.AssigneeId);
            if (ticket is null) return NotFound();

            try
            {
                // Check if assignee changed (new assignment)
                var oldAssigneeId = oldTicket.AssigneeId;
                var newAssigneeId = request.AssigneeId;

                if (!string.IsNullOrWhiteSpace(newAssigneeId) && oldAssigneeId != newAssigneeId)
                {
                    var assignee = _userService.GetById(newAssigneeId);
                    var reporter = _userService.GetById(ticket.ReporterId);

                    // Notification for Student (Reporter)
                    if (reporter != null && reporter.Role == UserRole.Student)
                    {
                        var studentNotification = new Notification
                        {
                            UserId = ticket.ReporterId,
                            TicketId = ticket.Id,
                            Title = "Ticket đã được phân công",
                            Message = $"{assignee?.FullName ?? "Một nhân viên"} sẽ xử lý yêu cầu của bạn: {ticket.Title}",
                            Type = "info",
                            IsRead = false,
                            CreatedAt = DateTime.UtcNow,
                        };
                        _notificationService.Create(studentNotification);
                    }

                    // Notification for Staff (Assignee)
                    if (assignee != null && (assignee.Role == UserRole.Staff || assignee.Role == UserRole.DepartmentAdmin))
                    {
                        var staffNotification = new Notification
                        {
                            UserId = newAssigneeId,
                            TicketId = ticket.Id,
                            Title = "Bạn đã được phân công ticket mới",
                            Message = $"Bạn đã được phân công xử lý ticket: {ticket.Title}",
                            Type = "info",
                            IsRead = false,
                            CreatedAt = DateTime.UtcNow,
                        };
                        _notificationService.Create(staffNotification);
                    }
                }
            }
            catch (Exception notifEx)
            {
                System.Diagnostics.Debug.WriteLine($"WARNING: Failed to create assignment notifications: {notifEx.Message}");
            }

            return Ok(DecorateTicket(ticket));
        }

        [HttpGet("{id}/history")]
        public ActionResult<IEnumerable<TicketHistory>> GetHistory(string id)
        {
            var history = _ticketService.GetHistory(id)
                .Select(h => new TicketHistory
                {
                    Id = h.Id,
                    TicketId = h.TicketId,
                    UserId = h.UserId,
                    Action = h.Action,
                    OldValue = h.OldValue,
                    NewValue = h.NewValue,
                    CreatedAt = h.CreatedAt
                })
                .ToList();

            // enrich with user info in controller for DTO if needed by FE
            var result = history.Select(h => new
            {
                h.Id,
                h.TicketId,
                h.UserId,
                User = _userService.GetById(h.UserId),
                h.Action,
                h.OldValue,
                h.NewValue,
                h.CreatedAt
            });

            return Ok(result);
        }

        private Ticket DecorateTicket(Ticket ticket)
        {
            var category = _categoryService.GetById(ticket.CategoryId);
            var department = _departmentService.GetById(ticket.DepartmentId);
            var reporter = _userService.GetById(ticket.ReporterId);
            var assignee = ticket.AssigneeId != null ? _userService.GetById(ticket.AssigneeId) : null;

            return new Ticket
            {
                Id = ticket.Id,
                TicketNumber = ticket.TicketNumber,
                Title = ticket.Title,
                Description = ticket.Description,
                CategoryId = ticket.CategoryId,
                DepartmentId = ticket.DepartmentId,
                Status = ticket.Status,
                Priority = ticket.Priority,
                ReporterId = ticket.ReporterId,
                AssigneeId = ticket.AssigneeId,
                Location = ticket.Location,
                AttachmentUrls = ticket.AttachmentUrls,
                SlaResponseDue = ticket.SlaResponseDue,
                SlaResolutionDue = ticket.SlaResolutionDue,
                FirstResponseAt = ticket.FirstResponseAt,
                ResolvedAt = ticket.ResolvedAt,
                ClosedAt = ticket.ClosedAt,
                IsSlaResponseBreached = ticket.IsSlaResponseBreached,
                IsSlaResolutionBreached = ticket.IsSlaResolutionBreached,
                CreatedAt = ticket.CreatedAt,
                UpdatedAt = ticket.UpdatedAt,
                Category = category,
                Department = department,
                Reporter = reporter,
                Assignee = assignee
            };
        }

        // API lấy các ticket trùng lặp (cùng category + location + đang mở)
        [HttpGet("duplicates")]
        public ActionResult<IEnumerable<object>> GetDuplicates()
        {
            try
            {
                var allTickets = _ticketService.GetAll(null, null, null, null).ToList();
                
                // Chỉ lấy ticket đang mở (open hoặc in_progress)
                var openTickets = allTickets.Where(t => 
                    t.Status == TicketStatus.Open || t.Status == TicketStatus.InProgress).ToList();

                // Nhóm theo CategoryId + Location
                var duplicateGroups = openTickets
                    .GroupBy(t => new { t.CategoryId, Location = t.Location ?? "" })
                    .Where(g => g.Count() > 1) // Chỉ lấy nhóm có > 1 ticket
                    .Select(g => new
                    {
                        CategoryId = g.Key.CategoryId,
                        Location = g.Key.Location,
                        Count = g.Count(),
                        Tickets = g.Select(DecorateTicket).OrderByDescending(t => t.CreatedAt).ToList()
                    })
                    .OrderByDescending(g => g.Count)
                    .ToList();

                return Ok(duplicateGroups);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Lỗi khi lấy danh sách ticket trùng lặp", error = ex.Message });
            }
        }
    }
}

