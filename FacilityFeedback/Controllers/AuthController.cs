using Microsoft.Data.SqlClient;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;

namespace FacilityFeedback.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly IConfiguration _configuration;

        public AuthController(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public class LoginRequest
        {
            public string Email { get; set; } = string.Empty;
            public string Password { get; set; } = string.Empty;
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginRequest request)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var connectionString = _configuration.GetConnectionString("DefaultConnection");
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                return StatusCode(500, new { message = "Connection string is not configured." });
            }

            using var connection = new SqlConnection(connectionString);
            await connection.OpenAsync();

            const string sql = @"
SELECT TOP 1 Id, Email, PasswordHash, FullName, RoleId, DepartmentId, CreatedAt, UpdatedAt, IsActive
FROM Users
WHERE Email = @Email";

            using var command = new SqlCommand(sql, connection);
            command.Parameters.AddWithValue("@Email", request.Email);

            using var reader = await command.ExecuteReaderAsync();
            if (!await reader.ReadAsync())
            {
                return Unauthorized(new { message = "Invalid email or password" });
            }

            var isActive = reader["IsActive"] is bool active && active;
            if (!isActive)
            {
                return Unauthorized(new { message = "Account is inactive" });
            }

            var passwordHash = reader["PasswordHash"]?.ToString()?.Trim() ?? string.Empty;
            var providedPassword = request.Password?.Trim() ?? string.Empty;
            
            if (string.IsNullOrEmpty(passwordHash) || !string.Equals(passwordHash, providedPassword, StringComparison.Ordinal))
            {
                return Unauthorized(new { message = "Invalid email or password" });
            }

            var id = reader["Id"].ToString() ?? string.Empty;
            var email = reader["Email"].ToString() ?? string.Empty;
            var fullName = reader["FullName"].ToString() ?? string.Empty;
            var roleId = reader["RoleId"] is int r ? r : Convert.ToInt32(reader["RoleId"]);
            var departmentId = reader["DepartmentId"]?.ToString();
            var createdAt = reader["CreatedAt"] is DateTime c ? c : DateTime.UtcNow;
            var updatedAt = reader["UpdatedAt"] is DateTime u ? u : createdAt;

            var roleString = roleId switch
            {
                1 => "student",
                2 => "staff",
                3 => "department_admin",
                _ => "student"
            };

            var result = new
            {
                id,
                email,
                full_name = fullName,
                role = roleString,
                department_id = departmentId,
                created_at = createdAt,
                updated_at = updatedAt
            };

            return Ok(result);
        }
    }
}

