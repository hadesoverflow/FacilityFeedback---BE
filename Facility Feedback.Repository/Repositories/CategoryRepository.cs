using Facility_Feedback.Repository.Data;
using Facility_Feedback.Repository.Interfaces;
using Facility_Feedback.Repository.Models;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace Facility_Feedback.Repository.Repositories;

public class CategoryRepository : ICategoryRepository
{
    private readonly FacilityFeedbackDbContext _store;
    private readonly IConfiguration _configuration;

    public CategoryRepository(FacilityFeedbackDbContext store, IConfiguration configuration)
    {
        _store = store;
        _configuration = configuration;
    }

    public IEnumerable<FeedbackCategory> GetAll()
    {
        var connectionString = _configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            // Fallback to in-memory if no connection string
            return _store.Categories;
        }

        var categories = new List<FeedbackCategory>();
        using var connection = new SqlConnection(connectionString);
        connection.Open();

        const string sql = @"
            SELECT Id, Name, Code, Description, DepartmentId, 
                   SlaResponseHours, SlaResolutionHours, DefaultPriority, IsActive,
                   CreatedAt, UpdatedAt
            FROM FeedbackCategories
            ORDER BY CreatedAt";

        using var command = new SqlCommand(sql, connection);
        using var reader = command.ExecuteReader();
        
        while (reader.Read())
        {
            categories.Add(new FeedbackCategory
            {
                Id = reader["Id"].ToString() ?? "",
                Name = reader["Name"]?.ToString() ?? "",
                Code = reader["Code"]?.ToString() ?? "",
                Description = reader["Description"]?.ToString(),
                DepartmentId = reader["DepartmentId"]?.ToString() ?? "",
                SlaResponseHours = reader["SlaResponseHours"] is int r ? r : Convert.ToInt32(reader["SlaResponseHours"] ?? 4),
                SlaResolutionHours = reader["SlaResolutionHours"] is int res ? res : Convert.ToInt32(reader["SlaResolutionHours"] ?? 24),
                PriorityDefault = Enum.TryParse<TicketPriority>(reader["DefaultPriority"]?.ToString(), true, out var p) ? p : TicketPriority.Medium,
                IsActive = reader["IsActive"] is bool a ? a : Convert.ToBoolean(reader["IsActive"] ?? true),
                CreatedAt = reader["CreatedAt"] is DateTime c ? c : DateTime.UtcNow,
                UpdatedAt = reader["UpdatedAt"] is DateTime u ? u : DateTime.UtcNow,
            });
        }

        return categories;
    }

    public FeedbackCategory? GetById(string id)
    {
        var connectionString = _configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return _store.Categories.FirstOrDefault(c => c.Id == id);
}

        if (!int.TryParse(id, out var categoryId))
        {
            return null;
        }

        using var connection = new SqlConnection(connectionString);
        connection.Open();

        const string sql = @"
            SELECT Id, Name, Code, Description, DepartmentId, 
                   SlaResponseHours, SlaResolutionHours, DefaultPriority, IsActive,
                   CreatedAt, UpdatedAt
            FROM FeedbackCategories
            WHERE Id = @Id";

        using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@Id", categoryId);
        using var reader = command.ExecuteReader();
        
        if (reader.Read())
        {
            var defaultPriorityStr = reader["DefaultPriority"]?.ToString();
            System.Diagnostics.Debug.WriteLine($"=== CategoryRepository.GetById: DefaultPriority from DB = '{defaultPriorityStr}' ===");
            var parsedOk = Enum.TryParse<TicketPriority>(defaultPriorityStr, true, out var p);
            System.Diagnostics.Debug.WriteLine($"=== Parsed OK: {parsedOk}, Value: {p} ===");
            
            return new FeedbackCategory
            {
                Id = reader["Id"].ToString() ?? "",
                Name = reader["Name"]?.ToString() ?? "",
                Code = reader["Code"]?.ToString() ?? "",
                Description = reader["Description"]?.ToString(),
                DepartmentId = reader["DepartmentId"]?.ToString() ?? "",
                SlaResponseHours = reader["SlaResponseHours"] is int r ? r : Convert.ToInt32(reader["SlaResponseHours"] ?? 4),
                SlaResolutionHours = reader["SlaResolutionHours"] is int res ? res : Convert.ToInt32(reader["SlaResolutionHours"] ?? 24),
                PriorityDefault = parsedOk ? p : TicketPriority.Medium,
                IsActive = reader["IsActive"] is bool a ? a : Convert.ToBoolean(reader["IsActive"] ?? true),
                CreatedAt = reader["CreatedAt"] is DateTime c ? c : DateTime.UtcNow,
                UpdatedAt = reader["UpdatedAt"] is DateTime u ? u : DateTime.UtcNow,
            };
        }

        return null;
    }

    public FeedbackCategory? Update(string id, string name, string code, string? description, string? departmentId, int slaResponseHours, int slaResolutionHours, string defaultPriority, bool isActive)
    {
        var connectionString = _configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString) || !int.TryParse(id, out var categoryId))
            return null;

        using var connection = new SqlConnection(connectionString);
        connection.Open();

        const string sql = @"
            UPDATE FeedbackCategories 
            SET Name = @Name, Code = @Code, Description = @Description, DepartmentId = @DepartmentId,
                SlaResponseHours = @SlaResponseHours, SlaResolutionHours = @SlaResolutionHours,
                DefaultPriority = @DefaultPriority, IsActive = @IsActive, UpdatedAt = @UpdatedAt
            WHERE Id = @Id";

        using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@Id", categoryId);
        command.Parameters.AddWithValue("@Name", name);
        command.Parameters.AddWithValue("@Code", code);
        command.Parameters.AddWithValue("@Description", (object?)description ?? DBNull.Value);
        command.Parameters.AddWithValue("@DepartmentId", (object?)departmentId ?? DBNull.Value);
        command.Parameters.AddWithValue("@SlaResponseHours", slaResponseHours);
        command.Parameters.AddWithValue("@SlaResolutionHours", slaResolutionHours);
        command.Parameters.AddWithValue("@DefaultPriority", defaultPriority);
        command.Parameters.AddWithValue("@IsActive", isActive);
        command.Parameters.AddWithValue("@UpdatedAt", DateTime.UtcNow);

        var rows = command.ExecuteNonQuery();
        return rows > 0 ? GetById(id) : null;
    }

    public FeedbackCategory Create(string name, string code, string? description, string? departmentId, int slaResponseHours, int slaResolutionHours, string defaultPriority, bool isActive)
    {
        var connectionString = _configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new InvalidOperationException("No connection string");

        using var connection = new SqlConnection(connectionString);
        connection.Open();

        const string sql = @"
            INSERT INTO FeedbackCategories (Name, Code, Description, DepartmentId, SlaResponseHours, SlaResolutionHours, DefaultPriority, IsActive, CreatedAt, UpdatedAt)
            OUTPUT INSERTED.Id
            VALUES (@Name, @Code, @Description, @DepartmentId, @SlaResponseHours, @SlaResolutionHours, @DefaultPriority, @IsActive, @CreatedAt, @UpdatedAt)";

        using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@Name", name);
        command.Parameters.AddWithValue("@Code", code);
        command.Parameters.AddWithValue("@Description", (object?)description ?? DBNull.Value);
        command.Parameters.AddWithValue("@DepartmentId", (object?)departmentId ?? DBNull.Value);
        command.Parameters.AddWithValue("@SlaResponseHours", slaResponseHours);
        command.Parameters.AddWithValue("@SlaResolutionHours", slaResolutionHours);
        command.Parameters.AddWithValue("@DefaultPriority", defaultPriority);
        command.Parameters.AddWithValue("@IsActive", isActive);
        command.Parameters.AddWithValue("@CreatedAt", DateTime.UtcNow);
        command.Parameters.AddWithValue("@UpdatedAt", DateTime.UtcNow);

        var newId = command.ExecuteScalar()?.ToString() ?? "";
        return GetById(newId) ?? throw new InvalidOperationException("Failed to create category");
    }

    public bool Delete(string id)
    {
        var connectionString = _configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString) || !int.TryParse(id, out var categoryId))
            return false;

        using var connection = new SqlConnection(connectionString);
        connection.Open();

        // Delete related tickets first
        const string deleteTicketsSql = "DELETE FROM Tickets WHERE CategoryId = @Id";
        using var deleteTicketsCmd = new SqlCommand(deleteTicketsSql, connection);
        deleteTicketsCmd.Parameters.AddWithValue("@Id", categoryId);
        deleteTicketsCmd.ExecuteNonQuery();

        // Delete category
        const string sql = "DELETE FROM FeedbackCategories WHERE Id = @Id";
        using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@Id", categoryId);
        return command.ExecuteNonQuery() > 0;
    }
}
