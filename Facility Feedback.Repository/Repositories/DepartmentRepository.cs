using Facility_Feedback.Repository.Data;
using Facility_Feedback.Repository.Interfaces;
using Facility_Feedback.Repository.Models;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace Facility_Feedback.Repository.Repositories;

public class DepartmentRepository : IDepartmentRepository
{
    private readonly FacilityFeedbackDbContext _store;
    private readonly IConfiguration _configuration;

    public DepartmentRepository(FacilityFeedbackDbContext store, IConfiguration configuration)
    {
        _store = store;
        _configuration = configuration;
    }

    public IEnumerable<Department> GetAll()
    {
        var connectionString = _configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return _store.Departments;
        }

        var departments = new List<Department>();
        using var connection = new SqlConnection(connectionString);
        connection.Open();

        const string sql = @"
            SELECT Id, Name, Code, Description, ManagerId, CreatedAt, UpdatedAt
            FROM Departments
            ORDER BY CreatedAt";

        using var command = new SqlCommand(sql, connection);
        using var reader = command.ExecuteReader();
        
        while (reader.Read())
        {
            departments.Add(new Department
            {
                Id = reader["Id"].ToString() ?? "",
                Name = reader["Name"]?.ToString() ?? "",
                Code = reader["Code"]?.ToString() ?? "",
                Description = reader["Description"]?.ToString(),
                ManagerId = reader["ManagerId"]?.ToString(),
                CreatedAt = reader["CreatedAt"] is DateTime c ? c : DateTime.UtcNow,
                UpdatedAt = reader["UpdatedAt"] is DateTime u ? u : DateTime.UtcNow,
            });
        }

        return departments;
    }

    public Department? GetById(string id)
    {
        var connectionString = _configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return _store.Departments.FirstOrDefault(d => d.Id == id);
        }

        if (!int.TryParse(id, out var deptId))
        {
            return null;
        }

        using var connection = new SqlConnection(connectionString);
        connection.Open();

        const string sql = @"
            SELECT Id, Name, Code, Description, ManagerId, CreatedAt, UpdatedAt
            FROM Departments
            WHERE Id = @Id";

        using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@Id", deptId);

        using var reader = command.ExecuteReader();
        if (reader.Read())
        {
            return new Department
            {
                Id = reader["Id"].ToString() ?? "",
                Name = reader["Name"]?.ToString() ?? "",
                Code = reader["Code"]?.ToString() ?? "",
                Description = reader["Description"]?.ToString(),
                ManagerId = reader["ManagerId"]?.ToString(),
                CreatedAt = reader["CreatedAt"] is DateTime c ? c : DateTime.UtcNow,
                UpdatedAt = reader["UpdatedAt"] is DateTime u ? u : DateTime.UtcNow,
            };
        }

        return null;
    }

    public Department Create(string name, string code, string? description, string? managerId)
    {
        var connectionString = _configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            var newDept = new Department
            {
                Id = Guid.NewGuid().ToString(),
                Name = name,
                Code = code,
                Description = description,
                ManagerId = managerId,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow,
            };
            _store.Departments.Add(newDept);
            return newDept;
        }

        using var connection = new SqlConnection(connectionString);
        connection.Open();

        // Validate managerId if provided - only allow staff/admin (RoleId = 2 or 3)
        if (!string.IsNullOrWhiteSpace(managerId))
        {
            if (!int.TryParse(managerId, out var mgrId))
            {
                throw new ArgumentException($"Invalid ManagerId: {managerId}");
            }

            const string checkManagerSql = @"
                SELECT RoleId FROM Users WHERE Id = @ManagerId AND IsActive = 1";
            using var checkCmd = new SqlCommand(checkManagerSql, connection);
            checkCmd.Parameters.AddWithValue("@ManagerId", mgrId);
            var roleIdObj = checkCmd.ExecuteScalar();
            
            if (roleIdObj == null)
            {
                throw new ArgumentException($"Manager with Id {managerId} not found or inactive");
            }
            
            var roleId = Convert.ToInt32(roleIdObj);
            if (roleId != 2 && roleId != 3) // 2 = Staff, 3 = DepartmentAdmin
            {
                throw new ArgumentException($"User with Id {managerId} is not a staff or admin (RoleId: {roleId})");
            }
        }

        const string sql = @"
            INSERT INTO Departments (Name, Code, Description, ManagerId, CreatedAt, UpdatedAt)
            OUTPUT INSERTED.Id
            VALUES (@Name, @Code, @Description, @ManagerId, SYSUTCDATETIME(), SYSUTCDATETIME())";

        using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@Name", name);
        command.Parameters.AddWithValue("@Code", code);
        command.Parameters.AddWithValue("@Description", description ?? (object)DBNull.Value);
        command.Parameters.AddWithValue("@ManagerId", string.IsNullOrWhiteSpace(managerId) ? DBNull.Value : managerId);

        var newId = command.ExecuteScalar()?.ToString() ?? "";
        
        return GetById(newId) ?? throw new Exception("Failed to create department");
    }

    public Department? Update(string id, string name, string code, string? description, string? managerId)
    {
        var connectionString = _configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            var dept = _store.Departments.FirstOrDefault(d => d.Id == id);
            if (dept == null) return null;
            
            dept.Name = name;
            dept.Code = code;
            dept.Description = description;
            dept.ManagerId = managerId;
            dept.UpdatedAt = DateTime.UtcNow;
            return dept;
        }

        if (!int.TryParse(id, out var deptId))
        {
            return null;
        }

        using var connection = new SqlConnection(connectionString);
        connection.Open();

        // Validate managerId if provided - only allow staff/admin (RoleId = 2 or 3)
        if (!string.IsNullOrWhiteSpace(managerId))
        {
            if (!int.TryParse(managerId, out var mgrId))
            {
                throw new ArgumentException($"Invalid ManagerId: {managerId}");
            }

            const string checkManagerSql = @"
                SELECT RoleId FROM Users WHERE Id = @ManagerId AND IsActive = 1";
            using var checkCmd = new SqlCommand(checkManagerSql, connection);
            checkCmd.Parameters.AddWithValue("@ManagerId", mgrId);
            var roleIdObj = checkCmd.ExecuteScalar();
            
            if (roleIdObj == null)
            {
                throw new ArgumentException($"Manager with Id {managerId} not found or inactive");
            }
            
            var roleId = Convert.ToInt32(roleIdObj);
            if (roleId != 2 && roleId != 3) // 2 = Staff, 3 = DepartmentAdmin
            {
                throw new ArgumentException($"User with Id {managerId} is not a staff or admin (RoleId: {roleId})");
            }
        }

        const string sql = @"
            UPDATE Departments 
            SET Name = @Name, 
                Code = @Code, 
                Description = @Description, 
                ManagerId = @ManagerId,
                UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id";

        using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@Id", deptId);
        command.Parameters.AddWithValue("@Name", name);
        command.Parameters.AddWithValue("@Code", code);
        command.Parameters.AddWithValue("@Description", description ?? (object)DBNull.Value);
        command.Parameters.AddWithValue("@ManagerId", string.IsNullOrWhiteSpace(managerId) ? DBNull.Value : managerId);

        var rowsAffected = command.ExecuteNonQuery();
        if (rowsAffected == 0)
        {
            return null;
        }

        return GetById(id);
    }

    public bool Delete(string id)
    {
        var connectionString = _configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            var dept = _store.Departments.FirstOrDefault(d => d.Id == id);
            if (dept == null) return false;
            _store.Departments.Remove(dept);
            return true;
        }

        if (!int.TryParse(id, out var deptId))
        {
            return false;
        }

        using var connection = new SqlConnection(connectionString);
        connection.Open();

        const string sql = "DELETE FROM Departments WHERE Id = @Id";

        using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@Id", deptId);

        var rowsAffected = command.ExecuteNonQuery();
        return rowsAffected > 0;
    }
}


