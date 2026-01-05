using Facility_Feedback.Repository.Data;
using Facility_Feedback.Repository.Interfaces;
using Facility_Feedback.Repository.Models;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace Facility_Feedback.Repository.Repositories;

public class UserRepository : IUserRepository
{
    private readonly FacilityFeedbackDbContext _store;
    private readonly IConfiguration _configuration;

    public UserRepository(FacilityFeedbackDbContext store, IConfiguration configuration)
    {
        _store = store;
        _configuration = configuration;
    }

    public IEnumerable<User> GetAll()
    {
        var connectionString = _configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            // Fallback to in-memory if no connection string
            return _store.Users;
        }

        var users = new List<User>();
        using var connection = new SqlConnection(connectionString);
        connection.Open();

        const string sql = @"
            SELECT Id, Email, FullName, RoleId, DepartmentId, CreatedAt, UpdatedAt
            FROM Users
            ORDER BY CreatedAt";

        using var command = new SqlCommand(sql, connection);
        using var reader = command.ExecuteReader();
        
        while (reader.Read())
        {
            // Map RoleId from database (1=Student, 2=Staff, 3=DepartmentAdmin) to UserRole enum (0=Student, 1=Staff, 2=DepartmentAdmin)
            var roleId = reader["RoleId"] is int r ? r : Convert.ToInt32(reader["RoleId"]);
            var role = roleId switch
            {
                1 => UserRole.Student,
                2 => UserRole.Staff,
                3 => UserRole.DepartmentAdmin,
                _ => UserRole.Student
            };
            
            users.Add(new User
            {
                Id = reader["Id"].ToString() ?? "",
                Email = reader["Email"]?.ToString() ?? "",
                FullName = reader["FullName"]?.ToString() ?? "",
                Role = role,
                DepartmentId = reader["DepartmentId"]?.ToString(),
                CreatedAt = reader["CreatedAt"] is DateTime c ? c : DateTime.UtcNow,
                UpdatedAt = reader["UpdatedAt"] is DateTime u ? u : DateTime.UtcNow,
            });
        }

        return users;
    }

    public User? GetById(string id)
    {
        var connectionString = _configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            // Fallback to in-memory if no connection string
            return _store.Users.FirstOrDefault(u => u.Id == id);
        }

        if (!int.TryParse(id, out var userId))
        {
            return null;
        }

        using var connection = new SqlConnection(connectionString);
        connection.Open();

        const string sql = @"
            SELECT Id, Email, FullName, RoleId, DepartmentId, CreatedAt, UpdatedAt
            FROM Users
            WHERE Id = @Id";

        using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@Id", userId);

        using var reader = command.ExecuteReader();
        if (reader.Read())
        {
            // Map RoleId from database (1=Student, 2=Staff, 3=DepartmentAdmin) to UserRole enum (0=Student, 1=Staff, 2=DepartmentAdmin)
            var roleId = reader["RoleId"] is int r ? r : Convert.ToInt32(reader["RoleId"]);
            var role = roleId switch
            {
                1 => UserRole.Student,
                2 => UserRole.Staff,
                3 => UserRole.DepartmentAdmin,
                _ => UserRole.Student
            };
            
            return new User
            {
                Id = reader["Id"].ToString() ?? "",
                Email = reader["Email"]?.ToString() ?? "",
                FullName = reader["FullName"]?.ToString() ?? "",
                Role = role,
                DepartmentId = reader["DepartmentId"]?.ToString(),
                CreatedAt = reader["CreatedAt"] is DateTime c ? c : DateTime.UtcNow,
                UpdatedAt = reader["UpdatedAt"] is DateTime u ? u : DateTime.UtcNow,
            };
        }

        return null;
    }

    public User? UpdateDepartment(string id, string? departmentId)
    {
        var connectionString = _configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return null;
        }

        using var connection = new SqlConnection(connectionString);
        connection.Open();

        // Validate department if provided
        if (!string.IsNullOrWhiteSpace(departmentId))
        {
            if (!int.TryParse(departmentId, out var deptId))
            {
                return null;
            }

            const string checkDeptSql = "SELECT COUNT(*) FROM Departments WHERE Id = @DeptId";
            using var checkCmd = new SqlCommand(checkDeptSql, connection);
            checkCmd.Parameters.AddWithValue("@DeptId", deptId);
            var deptExists = (int)checkCmd.ExecuteScalar() > 0;
            if (!deptExists)
            {
                return null;
            }
        }

        // Update user's department
        const string updateSql = @"
            UPDATE Users 
            SET DepartmentId = @DepartmentId, 
                UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id;
            
            SELECT Id, Email, FullName, RoleId, DepartmentId, CreatedAt, UpdatedAt
            FROM Users
            WHERE Id = @Id;";

        using var command = new SqlCommand(updateSql, connection);
        command.Parameters.AddWithValue("@Id", id);
        command.Parameters.AddWithValue("@DepartmentId", string.IsNullOrWhiteSpace(departmentId) ? DBNull.Value : departmentId);

        using var reader = command.ExecuteReader();
        if (reader.Read())
        {
            // Map RoleId from database (1=Student, 2=Staff, 3=DepartmentAdmin) to UserRole enum (0=Student, 1=Staff, 2=DepartmentAdmin)
            var roleId = reader["RoleId"] is int r ? r : Convert.ToInt32(reader["RoleId"]);
            var role = roleId switch
            {
                1 => UserRole.Student,
                2 => UserRole.Staff,
                3 => UserRole.DepartmentAdmin,
                _ => UserRole.Student
            };
            
            return new User
            {
                Id = reader["Id"].ToString() ?? "",
                Email = reader["Email"]?.ToString() ?? "",
                FullName = reader["FullName"]?.ToString() ?? "",
                Role = role,
                DepartmentId = reader["DepartmentId"]?.ToString(),
                CreatedAt = reader["CreatedAt"] is DateTime c ? c : DateTime.UtcNow,
                UpdatedAt = reader["UpdatedAt"] is DateTime u ? u : DateTime.UtcNow,
            };
        }

        return null;
    }

    public User Create(string email, string passwordHash, string fullName, UserRole role, string? departmentId)
    {
        var connectionString = _configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            // Fallback to in-memory if no connection string
            var newUser = new User
            {
                Id = Guid.NewGuid().ToString(),
                Email = email,
                FullName = fullName,
                Role = role,
                DepartmentId = departmentId,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow,
            };
            _store.Users.Add(newUser);
            return newUser;
        }

        using var connection = new SqlConnection(connectionString);
        connection.Open();

        // Map UserRole enum to RoleId (0=Student -> 1, 1=Staff -> 2, 2=DepartmentAdmin -> 3)
        var roleId = role switch
        {
            UserRole.Student => 1,
            UserRole.Staff => 2,
            UserRole.DepartmentAdmin => 3,
            _ => 1
        };

        // Validate department if provided
        if (!string.IsNullOrWhiteSpace(departmentId))
        {
            if (!int.TryParse(departmentId, out var deptId))
            {
                throw new ArgumentException("Invalid department ID");
            }

            const string checkDeptSql = "SELECT COUNT(*) FROM Departments WHERE Id = @DeptId";
            using var checkCmd = new SqlCommand(checkDeptSql, connection);
            checkCmd.Parameters.AddWithValue("@DeptId", deptId);
            var deptExists = (int)checkCmd.ExecuteScalar() > 0;
            if (!deptExists)
            {
                throw new ArgumentException("Department does not exist");
            }
        }

        // Check if email already exists
        const string checkEmailSql = "SELECT COUNT(*) FROM Users WHERE Email = @Email";
        using var checkEmailCmd = new SqlCommand(checkEmailSql, connection);
        checkEmailCmd.Parameters.AddWithValue("@Email", email);
        var emailExists = (int)checkEmailCmd.ExecuteScalar() > 0;
        if (emailExists)
        {
            throw new ArgumentException("Email already exists");
        }

        // Insert new user
        const string insertSql = @"
            INSERT INTO Users (Email, PasswordHash, FullName, RoleId, DepartmentId, IsActive, CreatedAt, UpdatedAt)
            OUTPUT INSERTED.Id, INSERTED.Email, INSERTED.FullName, INSERTED.RoleId, INSERTED.DepartmentId, INSERTED.CreatedAt, INSERTED.UpdatedAt
            VALUES (@Email, @PasswordHash, @FullName, @RoleId, @DepartmentId, 1, SYSUTCDATETIME(), SYSUTCDATETIME());";

        using var command = new SqlCommand(insertSql, connection);
        command.Parameters.AddWithValue("@Email", email);
        command.Parameters.AddWithValue("@PasswordHash", passwordHash);
        command.Parameters.AddWithValue("@FullName", fullName);
        command.Parameters.AddWithValue("@RoleId", roleId);
        command.Parameters.AddWithValue("@DepartmentId", string.IsNullOrWhiteSpace(departmentId) ? DBNull.Value : departmentId);

        using var reader = command.ExecuteReader();
        if (reader.Read())
        {
            var insertedRoleId = reader["RoleId"] is int r ? r : Convert.ToInt32(reader["RoleId"]);
            var insertedRole = insertedRoleId switch
            {
                1 => UserRole.Student,
                2 => UserRole.Staff,
                3 => UserRole.DepartmentAdmin,
                _ => UserRole.Student
            };

            return new User
            {
                Id = reader["Id"].ToString() ?? "",
                Email = reader["Email"]?.ToString() ?? "",
                FullName = reader["FullName"]?.ToString() ?? "",
                Role = insertedRole,
                DepartmentId = reader["DepartmentId"]?.ToString(),
                CreatedAt = reader["CreatedAt"] is DateTime c ? c : DateTime.UtcNow,
                UpdatedAt = reader["UpdatedAt"] is DateTime u ? u : DateTime.UtcNow,
            };
        }

        throw new Exception("Failed to create user");
    }

    public User? Update(string id, string email, string fullName, UserRole role, string? departmentId)
    {
        var connectionString = _configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return null;
        }

        if (!int.TryParse(id, out var userId))
        {
            return null;
        }

        using var connection = new SqlConnection(connectionString);
        connection.Open();

        // Map UserRole enum to RoleId
        var roleId = role switch
        {
            UserRole.Student => 1,
            UserRole.Staff => 2,
            UserRole.DepartmentAdmin => 3,
            _ => 1
        };

        // Validate department if provided
        if (!string.IsNullOrWhiteSpace(departmentId))
        {
            if (!int.TryParse(departmentId, out var deptId))
            {
                return null;
            }

            const string checkDeptSql = "SELECT COUNT(*) FROM Departments WHERE Id = @DeptId";
            using var checkCmd = new SqlCommand(checkDeptSql, connection);
            checkCmd.Parameters.AddWithValue("@DeptId", deptId);
            var deptExists = (int)checkCmd.ExecuteScalar() > 0;
            if (!deptExists)
            {
                return null;
            }
        }

        // Check if email already exists (excluding current user)
        const string checkEmailSql = "SELECT COUNT(*) FROM Users WHERE Email = @Email AND Id != @Id";
        using var checkEmailCmd = new SqlCommand(checkEmailSql, connection);
        checkEmailCmd.Parameters.AddWithValue("@Email", email);
        checkEmailCmd.Parameters.AddWithValue("@Id", userId);
        var emailExists = (int)checkEmailCmd.ExecuteScalar() > 0;
        if (emailExists)
        {
            return null; // Email already exists for another user
        }

        // Update user
        const string updateSql = @"
            UPDATE Users 
            SET Email = @Email,
                FullName = @FullName,
                RoleId = @RoleId,
                DepartmentId = @DepartmentId,
                UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id;
            
            SELECT Id, Email, FullName, RoleId, DepartmentId, CreatedAt, UpdatedAt
            FROM Users
            WHERE Id = @Id;";

        using var command = new SqlCommand(updateSql, connection);
        command.Parameters.AddWithValue("@Id", userId);
        command.Parameters.AddWithValue("@Email", email);
        command.Parameters.AddWithValue("@FullName", fullName);
        command.Parameters.AddWithValue("@RoleId", roleId);
        command.Parameters.AddWithValue("@DepartmentId", string.IsNullOrWhiteSpace(departmentId) ? DBNull.Value : departmentId);

        using var reader = command.ExecuteReader();
        if (reader.Read())
        {
            var updatedRoleId = reader["RoleId"] is int r ? r : Convert.ToInt32(reader["RoleId"]);
            var updatedRole = updatedRoleId switch
            {
                1 => UserRole.Student,
                2 => UserRole.Staff,
                3 => UserRole.DepartmentAdmin,
                _ => UserRole.Student
            };

            return new User
            {
                Id = reader["Id"].ToString() ?? "",
                Email = reader["Email"]?.ToString() ?? "",
                FullName = reader["FullName"]?.ToString() ?? "",
                Role = updatedRole,
                DepartmentId = reader["DepartmentId"]?.ToString(),
                CreatedAt = reader["CreatedAt"] is DateTime c ? c : DateTime.UtcNow,
                UpdatedAt = reader["UpdatedAt"] is DateTime u ? u : DateTime.UtcNow,
            };
        }

        return null;
    }

    public bool Delete(string id)
    {
        var connectionString = _configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            var user = _store.Users.FirstOrDefault(u => u.Id == id);
            if (user != null)
            {
                _store.Users.Remove(user);
                return true;
            }
            return false;
        }

        if (!int.TryParse(id, out var userId))
        {
            return false;
        }

        using var connection = new SqlConnection(connectionString);
        connection.Open();

        // Delete related records first to avoid FK constraint errors
        try
        {
            // Delete messages
            const string deleteMessagesSql = "DELETE FROM Messages WHERE SenderId = @Id OR ReceiverId = @Id";
            using (var deleteMessagesCmd = new SqlCommand(deleteMessagesSql, connection))
            {
                deleteMessagesCmd.Parameters.AddWithValue("@Id", userId);
                deleteMessagesCmd.ExecuteNonQuery();
            }

            // Delete notifications
            const string deleteNotificationsSql = "DELETE FROM Notifications WHERE UserId = @Id";
            using (var deleteNotificationsCmd = new SqlCommand(deleteNotificationsSql, connection))
            {
                deleteNotificationsCmd.Parameters.AddWithValue("@Id", userId);
                deleteNotificationsCmd.ExecuteNonQuery();
            }

            // Update tickets - set CurrentAssigneeId to NULL instead of deleting
            const string updateTicketsSql = "UPDATE Tickets SET CurrentAssigneeId = NULL WHERE CurrentAssigneeId = @Id";
            using (var updateTicketsCmd = new SqlCommand(updateTicketsSql, connection))
            {
                updateTicketsCmd.Parameters.AddWithValue("@Id", userId);
                updateTicketsCmd.ExecuteNonQuery();
            }

            // Delete tickets where user is reporter
            const string deleteReporterTicketsSql = "DELETE FROM Tickets WHERE ReporterId = @Id";
            using (var deleteReporterTicketsCmd = new SqlCommand(deleteReporterTicketsSql, connection))
            {
                deleteReporterTicketsCmd.Parameters.AddWithValue("@Id", userId);
                deleteReporterTicketsCmd.ExecuteNonQuery();
            }

            // Update department manager if this user is a manager
            const string updateDeptSql = "UPDATE Departments SET ManagerId = NULL WHERE ManagerId = @Id";
            using (var updateDeptCmd = new SqlCommand(updateDeptSql, connection))
            {
                updateDeptCmd.Parameters.AddWithValue("@Id", userId);
                updateDeptCmd.ExecuteNonQuery();
            }

            // Delete shifts
            const string deleteShiftsSql = "DELETE FROM Shifts WHERE StaffId = @Id";
            using (var deleteShiftsCmd = new SqlCommand(deleteShiftsSql, connection))
            {
                deleteShiftsCmd.Parameters.AddWithValue("@Id", userId);
                deleteShiftsCmd.ExecuteNonQuery();
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Warning while cleaning up user data: {ex.Message}");
        }

        // Delete user
        const string deleteSql = "DELETE FROM Users WHERE Id = @Id";
        using var command = new SqlCommand(deleteSql, connection);
        command.Parameters.AddWithValue("@Id", userId);
        var rowsAffected = command.ExecuteNonQuery();

        return rowsAffected > 0;
    }
}


