using Facility_Feedback.Repository.Models;
using Facility_Feedback.Service.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace FacilityFeedback.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class UsersController : ControllerBase
    {
        private readonly IUserService _userService;

        public UsersController(IUserService userService)
        {
            _userService = userService;
        }

        [HttpGet]
        public ActionResult<IEnumerable<User>> GetAll()
        {
            var users = _userService.GetAll().ToList();
            // Log for debugging
            System.Diagnostics.Debug.WriteLine($"UsersController.GetAll: Returning {users.Count} users");
            foreach (var user in users)
            {
                System.Diagnostics.Debug.WriteLine($"  - User: {user.Email}, Role: {user.Role} (enum value: {(int)user.Role})");
            }
            return Ok(users);
        }

        [HttpGet("{id}")]
        public ActionResult<User> GetById(string id)
        {
            var user = _userService.GetById(id);
            return user is null ? NotFound() : Ok(user);
        }

        [HttpPost]
        public ActionResult<User> CreateUser([FromBody] CreateUserRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.FullName))
            {
                return BadRequest("Email and FullName are required");
            }

            try
            {
                var user = _userService.Create(
                    request.Email,
                    request.Password ?? "123@", // Default password
                    request.FullName,
                    request.Role,
                    request.DepartmentId
                );
                return Ok(user);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = ex.Message });
            }
        }

        [HttpPut("{id}")]
        public ActionResult<User> UpdateUser(string id, [FromBody] UpdateUserRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.FullName))
            {
                return BadRequest("Email and FullName are required");
            }

            var updated = _userService.Update(
                id,
                request.Email,
                request.FullName,
                request.Role,
                request.DepartmentId
            );

            if (updated is null)
            {
                return BadRequest("User not found, email already exists, or invalid department");
            }

            return Ok(updated);
        }

        [HttpPatch("{id}")]
        public ActionResult<User> UpdateUserDepartment(string id, [FromBody] UpdateUserDepartmentRequest request)
        {
            if (request.DepartmentId != null)
            {
                var updated = _userService.UpdateDepartment(id, request.DepartmentId);
                if (updated is null)
                {
                    return BadRequest("User not found or invalid department");
                }
                return Ok(updated);
            }
            return BadRequest("No valid fields to update");
        }

        [HttpDelete("{id}")]
        public ActionResult DeleteUser(string id)
        {
            var deleted = _userService.Delete(id);
            if (!deleted)
            {
                return NotFound("User not found");
            }
            return NoContent();
        }
    }

    public class CreateUserRequest
    {
        public string Email { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public UserRole Role { get; set; }
        public string? DepartmentId { get; set; }
        public string? Password { get; set; }
    }

    public class UpdateUserRequest
    {
        public string Email { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public UserRole Role { get; set; }
        public string? DepartmentId { get; set; }
    }

    public class UpdateUserDepartmentRequest
    {
        public string? DepartmentId { get; set; }
    }
}

