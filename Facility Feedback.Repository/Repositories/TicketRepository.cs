using Facility_Feedback.Repository.Data;
using Facility_Feedback.Repository.Interfaces;
using Facility_Feedback.Repository.Models;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using System.Text.RegularExpressions;
using System;

namespace Facility_Feedback.Repository.Repositories;

public class TicketRepository : ITicketRepository
{
    private readonly IConfiguration _configuration;
    private readonly FacilityFeedbackDbContext _store;

    public TicketRepository(IConfiguration configuration, FacilityFeedbackDbContext store)
    {
        _configuration = configuration;
        _store = store;
    }

    public IEnumerable<Ticket> GetAll(string? status, string? departmentId, string? reporterId = null, string? assigneeId = null)
    {
        System.Diagnostics.Debug.WriteLine("=== TicketRepository.GetAll ===");
        System.Diagnostics.Debug.WriteLine($"Status: {status}, DepartmentId: {departmentId}, ReporterId: {reporterId}, AssigneeId: {assigneeId}");

        var connectionString = _configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            // Fallback to in-memory if no connection string
            var query = _store.Tickets.AsEnumerable();
            if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<TicketStatus>(status, true, out var parsedStatus))
            {
                query = query.Where(t => t.Status == parsedStatus);
            }
            if (!string.IsNullOrWhiteSpace(departmentId))
            {
                query = query.Where(t => t.DepartmentId == departmentId);
            }
            if (!string.IsNullOrWhiteSpace(reporterId))
            {
                query = query.Where(t => t.ReporterId == reporterId);
            }
            if (!string.IsNullOrWhiteSpace(assigneeId))
            {
                query = query.Where(t => t.AssigneeId == assigneeId);
            }
            return query.ToList();
        }

        var tickets = new List<Ticket>();
        using var connection = new SqlConnection(connectionString);
        connection.Open();
        System.Diagnostics.Debug.WriteLine("Database connection opened successfully");

        var sql = @"
SELECT Id, TicketNumber, Title, Description, CategoryId, DepartmentId, RoomId,
       Status, Priority, ReporterId, CurrentAssigneeId,
       SlaResponseDue, SlaResolutionDue, FirstResponseAt, ResolvedAt, ClosedAt,
       IsSlaResponseBreached, IsSlaResolutionBreached,
       CreatedAt, UpdatedAt
FROM Tickets
WHERE 1=1";

        if (!string.IsNullOrWhiteSpace(status))
        {
            sql += " AND Status = @Status";
        }
        if (!string.IsNullOrWhiteSpace(departmentId))
        {
            sql += " AND DepartmentId = @DepartmentId";
        }
        if (!string.IsNullOrWhiteSpace(reporterId))
        {
            sql += " AND ReporterId = @ReporterId";
        }
        if (!string.IsNullOrWhiteSpace(assigneeId))
        {
            sql += " AND CurrentAssigneeId = @AssigneeId";
        }
        sql += " ORDER BY CreatedAt DESC";

        System.Diagnostics.Debug.WriteLine($"SQL Query: {sql}");

        using var command = new SqlCommand(sql, connection);
        if (!string.IsNullOrWhiteSpace(status))
        {
            command.Parameters.AddWithValue("@Status", status);
        }
        if (!string.IsNullOrWhiteSpace(departmentId))
        {
            if (int.TryParse(departmentId, out var deptId))
            {
                command.Parameters.AddWithValue("@DepartmentId", deptId);
                System.Diagnostics.Debug.WriteLine($"Added DepartmentId parameter: {deptId}");
            }
            else
            {
                System.Diagnostics.Debug.WriteLine($"WARNING: Could not parse DepartmentId: {departmentId}");
            }
        }
        if (!string.IsNullOrWhiteSpace(reporterId))
        {
            if (int.TryParse(reporterId, out var repId))
            {
                command.Parameters.AddWithValue("@ReporterId", repId);
                System.Diagnostics.Debug.WriteLine($"Added ReporterId parameter: {repId}");
            }
            else
            {
                System.Diagnostics.Debug.WriteLine($"WARNING: Could not parse ReporterId: {reporterId}");
            }
        }
        if (!string.IsNullOrWhiteSpace(assigneeId))
        {
            if (int.TryParse(assigneeId, out var assId))
            {
                command.Parameters.AddWithValue("@AssigneeId", assId);
                System.Diagnostics.Debug.WriteLine($"Added AssigneeId parameter: {assId}");
            }
            else
            {
                System.Diagnostics.Debug.WriteLine($"WARNING: Could not parse AssigneeId: {assigneeId}");
            }
        }

        using var reader = command.ExecuteReader();
        int count = 0;
        while (reader.Read())
        {
            tickets.Add(MapTicketFromReader(reader));
            count++;
        }
        System.Diagnostics.Debug.WriteLine($"Retrieved {count} tickets from database");

        return tickets;
    }

    public Ticket? GetById(string id)
    {
        var connectionString = _configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return _store.Tickets.FirstOrDefault(t => t.Id == id);
        }

        using var connection = new SqlConnection(connectionString);
        connection.Open();

        const string sql = @"
SELECT Id, TicketNumber, Title, Description, CategoryId, DepartmentId, RoomId,
       Status, Priority, ReporterId, CurrentAssigneeId,
       SlaResponseDue, SlaResolutionDue, FirstResponseAt, ResolvedAt, ClosedAt,
       IsSlaResponseBreached, IsSlaResolutionBreached,
       CreatedAt, UpdatedAt
FROM Tickets
WHERE Id = @Id";

        using var command = new SqlCommand(sql, connection);
        if (!int.TryParse(id, out var ticketId))
        {
            System.Diagnostics.Debug.WriteLine($"Invalid ticket ID format: {id}");
            return null;
        }
        command.Parameters.AddWithValue("@Id", ticketId);

        using var reader = command.ExecuteReader();
        if (reader.Read())
        {
            return MapTicketFromReader(reader);
        }

        return null;
    }

    public Ticket Add(Ticket ticket)
    {
        System.Diagnostics.Debug.WriteLine("=== TicketRepository.Add ===");
        System.Diagnostics.Debug.WriteLine($"Ticket Title: {ticket.Title}");
        System.Diagnostics.Debug.WriteLine($"CategoryId: {ticket.CategoryId}, DepartmentId: {ticket.DepartmentId}");
        System.Diagnostics.Debug.WriteLine($"ReporterId: {ticket.ReporterId}");
        
        var connectionString = _configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            System.Diagnostics.Debug.WriteLine("WARNING: No connection string found, using in-memory storage");
            // Fallback to in-memory
            _store.Tickets.Insert(0, ticket);
            return ticket;
        }

        System.Diagnostics.Debug.WriteLine($"Connection string found, connecting to database...");
        try
        {
            using var connection = new SqlConnection(connectionString);
            connection.Open();
            System.Diagnostics.Debug.WriteLine("Database connection opened successfully");

            // Generate ticket number if not provided
            if (string.IsNullOrWhiteSpace(ticket.TicketNumber))
            {
                var year = DateTime.UtcNow.Year;
                var maxNumber = GetMaxTicketNumber(connection, year);
                ticket.TicketNumber = $"TKT-{year}-{(maxNumber + 1):D4}";
                System.Diagnostics.Debug.WriteLine($"Generated ticket number: {ticket.TicketNumber}");
            }

        const string sql = @"
INSERT INTO Tickets (
    TicketNumber, Title, Description, CategoryId, DepartmentId, RoomId,
    Status, Priority, ReporterId, CurrentAssigneeId,
    SlaResponseDue, SlaResolutionDue, FirstResponseAt, ResolvedAt, ClosedAt,
    IsSlaResponseBreached, IsSlaResolutionBreached,
    CreatedAt, UpdatedAt
)
OUTPUT INSERTED.Id
VALUES (
    @TicketNumber, @Title, @Description, @CategoryId, @DepartmentId, @RoomId,
    @Status, @Priority, @ReporterId, @CurrentAssigneeId,
    @SlaResponseDue, @SlaResolutionDue, @FirstResponseAt, @ResolvedAt, @ClosedAt,
    @IsSlaResponseBreached, @IsSlaResolutionBreached,
    @CreatedAt, @UpdatedAt
)";

            using var command = new SqlCommand(sql, connection);
            
            // Parse IDs with error handling
            if (!int.TryParse(ticket.CategoryId, out var categoryId))
            {
                throw new ArgumentException($"Invalid CategoryId: {ticket.CategoryId}");
            }
            if (!int.TryParse(ticket.DepartmentId, out var departmentId))
            {
                throw new ArgumentException($"Invalid DepartmentId: {ticket.DepartmentId}");
            }
            if (!int.TryParse(ticket.ReporterId, out var reporterId))
            {
                throw new ArgumentException($"Invalid ReporterId: {ticket.ReporterId}");
            }
            
            System.Diagnostics.Debug.WriteLine($"Parsed IDs - CategoryId: {categoryId}, DepartmentId: {departmentId}, ReporterId: {reporterId}");
            System.Diagnostics.Debug.WriteLine($"Original string IDs - CategoryId: '{ticket.CategoryId}', DepartmentId: '{ticket.DepartmentId}', ReporterId: '{ticket.ReporterId}'");
            
            // Validate foreign keys exist
            System.Diagnostics.Debug.WriteLine("Validating foreign keys...");
            ValidateForeignKey(connection, "FeedbackCategories", categoryId, "CategoryId");
            ValidateForeignKey(connection, "Departments", departmentId, "DepartmentId");
            ValidateForeignKey(connection, "Users", reporterId, "ReporterId");
            System.Diagnostics.Debug.WriteLine("All foreign keys validated successfully");
            
            command.Parameters.AddWithValue("@TicketNumber", ticket.TicketNumber);
            command.Parameters.AddWithValue("@Title", ticket.Title);
            command.Parameters.AddWithValue("@Description", ticket.Description);
            command.Parameters.AddWithValue("@CategoryId", categoryId);
            command.Parameters.AddWithValue("@DepartmentId", departmentId);
            
            // Try to find RoomId from Location text (e.g., "Phòng A101" -> find room with code "A101")
            int? roomId = null;
            if (!string.IsNullOrWhiteSpace(ticket.Location))
            {
                var roomCodeMatch = Regex.Match(ticket.Location, @"([A-Z]\d{3})");
                if (roomCodeMatch.Success)
                {
                    var roomCode = roomCodeMatch.Groups[1].Value;
                    roomId = GetRoomIdByCode(connection, roomCode);
                }
            }
            command.Parameters.AddWithValue("@RoomId", roomId.HasValue ? (object?)roomId.Value : DBNull.Value);
            
            // Convert enum to database format: InProgress -> in_progress
            var statusValue = ticket.Status.ToString().ToLower();
            if (statusValue == "inprogress") statusValue = "in_progress";
            
            command.Parameters.AddWithValue("@Status", statusValue);
            command.Parameters.AddWithValue("@Priority", ticket.Priority.ToString().ToLower());
            command.Parameters.AddWithValue("@ReporterId", reporterId);
            command.Parameters.AddWithValue("@CurrentAssigneeId", ticket.AssigneeId != null && int.TryParse(ticket.AssigneeId, out var assigneeId) ? (object?)assigneeId : DBNull.Value);
            command.Parameters.AddWithValue("@SlaResponseDue", ticket.SlaResponseDue);
            command.Parameters.AddWithValue("@SlaResolutionDue", ticket.SlaResolutionDue);
            command.Parameters.AddWithValue("@FirstResponseAt", ticket.FirstResponseAt.HasValue ? (object?)ticket.FirstResponseAt.Value : DBNull.Value);
            command.Parameters.AddWithValue("@ResolvedAt", ticket.ResolvedAt.HasValue ? (object?)ticket.ResolvedAt.Value : DBNull.Value);
            command.Parameters.AddWithValue("@ClosedAt", ticket.ClosedAt.HasValue ? (object?)ticket.ClosedAt.Value : DBNull.Value);
            command.Parameters.AddWithValue("@IsSlaResponseBreached", ticket.IsSlaResponseBreached);
            command.Parameters.AddWithValue("@IsSlaResolutionBreached", ticket.IsSlaResolutionBreached);
            command.Parameters.AddWithValue("@CreatedAt", ticket.CreatedAt);
            command.Parameters.AddWithValue("@UpdatedAt", ticket.UpdatedAt);

            System.Diagnostics.Debug.WriteLine("Executing INSERT command...");
            var newId = command.ExecuteScalar();
            
            if (newId == null || newId == DBNull.Value)
            {
                throw new InvalidOperationException("Failed to insert ticket: No ID returned from database");
            }
            
            ticket.Id = newId.ToString() ?? "0";
            System.Diagnostics.Debug.WriteLine($"Ticket inserted with ID: {ticket.Id}");

            // Also add to status history
            try
            {
                System.Diagnostics.Debug.WriteLine("Adding status history...");
                AddStatusHistory(connection, ticket.Id, null, "open", ticket.ReporterId, ticket.CreatedAt);
                System.Diagnostics.Debug.WriteLine("Status history added successfully");
            }
            catch (Exception historyEx)
            {
                // Log but don't fail the ticket creation
                System.Diagnostics.Debug.WriteLine($"WARNING: Failed to add status history: {historyEx.Message}");
            }

            return ticket;
        }
            catch (Exception ex)
            {
                // Log error and rethrow (don't fallback silently)
                System.Diagnostics.Debug.WriteLine($"ERROR inserting ticket to database: {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"Stack trace: {ex.StackTrace}");
                if (ex.InnerException != null)
                {
                    System.Diagnostics.Debug.WriteLine($"Inner exception: {ex.InnerException.Message}");
                }
                
                // Re-throw to let controller handle it
                throw;
            }
    }

    public Ticket? Update(Ticket ticket)
    {
        var connectionString = _configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            var existing = _store.Tickets.FirstOrDefault(t => t.Id == ticket.Id);
            return existing == null ? null : ticket;
        }

        using var connection = new SqlConnection(connectionString);
        connection.Open();

        const string sql = @"
UPDATE Tickets
SET Title = @Title, Description = @Description, CategoryId = @CategoryId, DepartmentId = @DepartmentId, RoomId = @RoomId,
    Status = @Status, Priority = @Priority, CurrentAssigneeId = @CurrentAssigneeId,
    SlaResponseDue = @SlaResponseDue, SlaResolutionDue = @SlaResolutionDue,
    FirstResponseAt = @FirstResponseAt, ResolvedAt = @ResolvedAt, ClosedAt = @ClosedAt,
    IsSlaResponseBreached = @IsSlaResponseBreached, IsSlaResolutionBreached = @IsSlaResolutionBreached,
    UpdatedAt = @UpdatedAt
WHERE Id = @Id";

        using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@Id", int.Parse(ticket.Id));
        command.Parameters.AddWithValue("@Title", ticket.Title);
        command.Parameters.AddWithValue("@Description", ticket.Description);
        command.Parameters.AddWithValue("@CategoryId", int.Parse(ticket.CategoryId));
        command.Parameters.AddWithValue("@DepartmentId", int.Parse(ticket.DepartmentId));
        
        // Try to find RoomId from Location text
        int? roomId = null;
        if (!string.IsNullOrWhiteSpace(ticket.Location))
        {
            var roomCodeMatch = Regex.Match(ticket.Location, @"([A-Z]\d{3})");
            if (roomCodeMatch.Success)
            {
                var roomCode = roomCodeMatch.Groups[1].Value;
                roomId = GetRoomIdByCode(connection, roomCode);
            }
        }
        command.Parameters.AddWithValue("@RoomId", roomId.HasValue ? (object?)roomId.Value : DBNull.Value);
        
        // Convert enum to database format: InProgress -> in_progress
        var statusValue = ticket.Status.ToString().ToLower();
        if (statusValue == "inprogress") statusValue = "in_progress";
        
        command.Parameters.AddWithValue("@Status", statusValue);
        command.Parameters.AddWithValue("@Priority", ticket.Priority.ToString().ToLower());
        command.Parameters.AddWithValue("@CurrentAssigneeId", ticket.AssigneeId != null ? (object?)int.Parse(ticket.AssigneeId) : DBNull.Value);
        command.Parameters.AddWithValue("@SlaResponseDue", ticket.SlaResponseDue);
        command.Parameters.AddWithValue("@SlaResolutionDue", ticket.SlaResolutionDue);
        command.Parameters.AddWithValue("@FirstResponseAt", ticket.FirstResponseAt.HasValue ? (object?)ticket.FirstResponseAt.Value : DBNull.Value);
        command.Parameters.AddWithValue("@ResolvedAt", ticket.ResolvedAt.HasValue ? (object?)ticket.ResolvedAt.Value : DBNull.Value);
        command.Parameters.AddWithValue("@ClosedAt", ticket.ClosedAt.HasValue ? (object?)ticket.ClosedAt.Value : DBNull.Value);
        command.Parameters.AddWithValue("@IsSlaResponseBreached", ticket.IsSlaResponseBreached);
        command.Parameters.AddWithValue("@IsSlaResolutionBreached", ticket.IsSlaResolutionBreached);
        command.Parameters.AddWithValue("@UpdatedAt", ticket.UpdatedAt);

        var rowsAffected = command.ExecuteNonQuery();
        return rowsAffected > 0 ? ticket : null;
    }

    public IEnumerable<TicketHistory> GetHistory(string ticketId)
    {
        var connectionString = _configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return _store.History.Where(h => h.TicketId == ticketId).OrderByDescending(h => h.CreatedAt).ToList();
        }

        var history = new List<TicketHistory>();
        using var connection = new SqlConnection(connectionString);
        connection.Open();

        const string sql = @"
SELECT Id, TicketId, OldStatus, NewStatus, ChangedById, ChangedAt
FROM TicketStatusHistory
WHERE TicketId = @TicketId
ORDER BY ChangedAt DESC";

        using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@TicketId", int.Parse(ticketId));

        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            history.Add(new TicketHistory
            {
                Id = reader["Id"].ToString() ?? "",
                TicketId = reader["TicketId"].ToString() ?? "",
                UserId = reader["ChangedById"].ToString() ?? "",
                Action = reader["NewStatus"]?.ToString() == "open" && reader["OldStatus"] == DBNull.Value ? "created" : "status_changed",
                OldValue = reader["OldStatus"]?.ToString(),
                NewValue = reader["NewStatus"]?.ToString() ?? "",
                CreatedAt = reader["ChangedAt"] is DateTime dt ? dt : DateTime.UtcNow
            });
        }

        return history;
    }

    private Ticket MapTicketFromReader(SqlDataReader reader)
    {
        return new Ticket
        {
            Id = reader["Id"].ToString() ?? "",
            TicketNumber = reader["TicketNumber"]?.ToString() ?? "",
            Title = reader["Title"]?.ToString() ?? "",
            Description = reader["Description"]?.ToString() ?? "",
            CategoryId = reader["CategoryId"].ToString() ?? "",
            DepartmentId = reader["DepartmentId"].ToString() ?? "",
            Status = ParseTicketStatus(reader["Status"]?.ToString()),
            Priority = Enum.TryParse<TicketPriority>(reader["Priority"]?.ToString(), true, out var priority) ? priority : TicketPriority.Medium,
            ReporterId = reader["ReporterId"].ToString() ?? "",
            AssigneeId = reader["CurrentAssigneeId"] != DBNull.Value ? reader["CurrentAssigneeId"].ToString() : null,
            Location = reader["RoomId"] != DBNull.Value ? reader["RoomId"].ToString() : null,
            SlaResponseDue = reader["SlaResponseDue"] is DateTime r ? r : DateTime.UtcNow,
            SlaResolutionDue = reader["SlaResolutionDue"] is DateTime res ? res : DateTime.UtcNow,
            FirstResponseAt = reader["FirstResponseAt"] != DBNull.Value && reader["FirstResponseAt"] is DateTime fr ? fr : null,
            ResolvedAt = reader["ResolvedAt"] != DBNull.Value && reader["ResolvedAt"] is DateTime rs ? rs : null,
            ClosedAt = reader["ClosedAt"] != DBNull.Value && reader["ClosedAt"] is DateTime cl ? cl : null,
            IsSlaResponseBreached = reader["IsSlaResponseBreached"] is bool rb && rb,
            IsSlaResolutionBreached = reader["IsSlaResolutionBreached"] is bool resb && resb,
            CreatedAt = reader["CreatedAt"] is DateTime c ? c : DateTime.UtcNow,
            UpdatedAt = reader["UpdatedAt"] is DateTime u ? u : DateTime.UtcNow
        };
    }

    private int GetMaxTicketNumber(SqlConnection connection, int year)
    {
        const string sql = @"
SELECT ISNULL(MAX(CAST(SUBSTRING(TicketNumber, LEN(TicketNumber) - 3, 4) AS INT)), 0)
FROM Tickets
WHERE TicketNumber LIKE @Pattern";

        using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@Pattern", $"TKT-{year}-%");

        var result = command.ExecuteScalar();
        return result != null && result != DBNull.Value ? Convert.ToInt32(result) : 0;
    }

    private void AddStatusHistory(SqlConnection connection, string ticketId, string? oldStatus, string newStatus, string userId, DateTime createdAt)
    {
        if (!int.TryParse(ticketId, out var ticketIdInt))
        {
            throw new ArgumentException($"Invalid ticketId format: {ticketId}");
        }
        if (!int.TryParse(userId, out var userIdInt))
        {
            throw new ArgumentException($"Invalid userId format: {userId}");
        }
        
        const string sql = @"
INSERT INTO TicketStatusHistory (TicketId, OldStatus, NewStatus, ChangedById, ChangedAt)
VALUES (@TicketId, @OldStatus, @NewStatus, @ChangedById, @ChangedAt)";

        using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@TicketId", ticketIdInt);
        command.Parameters.AddWithValue("@OldStatus", oldStatus ?? (object?)DBNull.Value);
        command.Parameters.AddWithValue("@NewStatus", newStatus);
        command.Parameters.AddWithValue("@ChangedById", userIdInt);
        command.Parameters.AddWithValue("@ChangedAt", createdAt);

        var rowsAffected = command.ExecuteNonQuery();
        if (rowsAffected == 0)
        {
            throw new InvalidOperationException("Failed to insert status history");
        }
    }

    private int? GetRoomIdByCode(SqlConnection connection, string roomCode)
    {
        const string sql = "SELECT TOP 1 Id FROM Rooms WHERE Code = @Code";
        using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@Code", roomCode);
        var result = command.ExecuteScalar();
        return result != null && result != DBNull.Value ? Convert.ToInt32(result) : null;
    }

    private TicketStatus ParseTicketStatus(string? statusValue)
    {
        if (string.IsNullOrWhiteSpace(statusValue))
            return TicketStatus.Open;

        // Convert database format to enum: "in_progress" -> "InProgress"
        var normalizedStatus = statusValue.Replace("_", "");
        if (Enum.TryParse<TicketStatus>(normalizedStatus, true, out var status))
        {
            return status;
        }

        return TicketStatus.Open;
    }

    public Ticket? UpdateStatus(string id, TicketStatus status, string? assigneeId)
    {
        var connectionString = _configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            // Fallback to in-memory
            return _store.UpdateTicketStatus(id, status, assigneeId);
        }

        if (!int.TryParse(id, out var ticketId))
        {
            System.Diagnostics.Debug.WriteLine($"Invalid ticket ID format: {id}");
            return null;
        }

        using var connection = new SqlConnection(connectionString);
        connection.Open();

        // Convert enum to database format: InProgress -> in_progress
        var statusValue = status.ToString().ToLower();
        if (statusValue == "inprogress") statusValue = "in_progress";

        var now = DateTime.UtcNow;
        var updateFields = new List<string>();
        var parameters = new List<SqlParameter>();

        updateFields.Add("Status = @Status");
        parameters.Add(new SqlParameter("@Status", statusValue));

        updateFields.Add("UpdatedAt = @UpdatedAt");
        parameters.Add(new SqlParameter("@UpdatedAt", now));

        if (assigneeId != null)
        {
            if (int.TryParse(assigneeId, out var assId))
            {
                updateFields.Add("CurrentAssigneeId = @AssigneeId");
                parameters.Add(new SqlParameter("@AssigneeId", assId));
            }
        }

        // Set ResolvedAt if status is Resolved
        if (status == TicketStatus.Resolved)
        {
            updateFields.Add("ResolvedAt = @ResolvedAt");
            parameters.Add(new SqlParameter("@ResolvedAt", now));
        }

        // Set ClosedAt if status is Closed
        if (status == TicketStatus.Closed)
        {
            updateFields.Add("ClosedAt = @ClosedAt");
            parameters.Add(new SqlParameter("@ClosedAt", now));
        }

        var sql = $@"
UPDATE Tickets
SET {string.Join(", ", updateFields)}
WHERE Id = @Id";

        using var command = new SqlCommand(sql, connection);
        command.Parameters.Add(new SqlParameter("@Id", ticketId));
        foreach (var param in parameters)
        {
            command.Parameters.Add(param);
        }

        var rowsAffected = command.ExecuteNonQuery();
        if (rowsAffected > 0)
        {
            // Return updated ticket
            return GetById(id);
        }

        return null;
    }

    public Ticket? Assign(string ticketId, string assigneeId)
    {
        var connectionString = _configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            var ticket = _store.Tickets.FirstOrDefault(t => t.Id == ticketId);
            if (ticket == null) return null;
            
            var oldAssigneeId = ticket.AssigneeId;
            ticket.AssigneeId = assigneeId;
            ticket.UpdatedAt = DateTime.UtcNow;
            
            return ticket;
        }

        using var connection = new SqlConnection(connectionString);
        connection.Open();

        // Get current ticket to check old assignee
        var currentTicket = GetById(ticketId);
        if (currentTicket == null) return null;

        if (!int.TryParse(ticketId, out var ticketIdInt) || !int.TryParse(assigneeId, out var assigneeIdInt))
        {
            throw new ArgumentException("Invalid ticketId or assigneeId format");
        }

        // Validate assignee exists
        ValidateForeignKey(connection, "Users", assigneeIdInt, "AssigneeId");

        const string sql = @"
UPDATE Tickets
SET CurrentAssigneeId = @AssigneeId, UpdatedAt = @UpdatedAt
WHERE Id = @Id";

        using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@Id", ticketIdInt);
        command.Parameters.AddWithValue("@AssigneeId", assigneeIdInt);
        command.Parameters.AddWithValue("@UpdatedAt", DateTime.UtcNow);

        var rowsAffected = command.ExecuteNonQuery();
        if (rowsAffected == 0) return null;

        // Add history entry if assignee changed
        if (currentTicket.AssigneeId != assigneeId)
        {
            var oldStatus = currentTicket.Status.ToString().ToLower();
            if (oldStatus == "inprogress") oldStatus = "in_progress";
            AddStatusHistory(connection, ticketId, oldStatus, oldStatus, assigneeId, DateTime.UtcNow);
        }

        return GetById(ticketId);
    }

    private void ValidateForeignKey(SqlConnection connection, string tableName, int id, string fieldName)
    {
        var sql = $"SELECT COUNT(*) FROM {tableName} WHERE Id = @Id";
        using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@Id", id);
        
        var count = (int)command.ExecuteScalar();
        if (count == 0)
        {
            throw new ArgumentException($"{fieldName} ({id}) does not exist in {tableName} table. Please check that the ID is correct.");
        }
        
        System.Diagnostics.Debug.WriteLine($"Validated {fieldName}: {id} exists in {tableName}");
    }

    public IEnumerable<TicketComment> GetComments(string ticketId)
    {
        var connectionString = _configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return _store.Comments.Where(c => c.TicketId == ticketId).OrderByDescending(c => c.CreatedAt).ToList();
        }

        var comments = new List<TicketComment>();
        if (!int.TryParse(ticketId, out var ticketIdInt))
        {
            return comments;
        }

        using var connection = new SqlConnection(connectionString);
        connection.Open();

        const string sql = @"
SELECT Id, TicketId, UserId, Content, IsInternal, CreatedAt
FROM TicketComments
WHERE TicketId = @TicketId
ORDER BY CreatedAt DESC";

        using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@TicketId", ticketIdInt);

        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            comments.Add(new TicketComment
            {
                Id = reader["Id"].ToString() ?? "",
                TicketId = reader["TicketId"].ToString() ?? "",
                UserId = reader["UserId"].ToString() ?? "",
                Content = reader["Content"]?.ToString() ?? "",
                IsInternal = reader["IsInternal"] is bool b && b,
                CreatedAt = reader["CreatedAt"] is DateTime dt ? dt : DateTime.UtcNow
            });
        }

        return comments;
    }

    public TicketComment? AddComment(string ticketId, string userId, string content, bool isInternal)
    {
        var connectionString = _configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return _store.AddComment(ticketId, userId, content, isInternal);
        }

        if (!int.TryParse(ticketId, out var ticketIdInt) || !int.TryParse(userId, out var userIdInt))
        {
            System.Diagnostics.Debug.WriteLine($"Invalid ticketId ({ticketId}) or userId ({userId}) format");
            return null;
        }

        // Verify ticket exists
        var ticket = GetById(ticketId);
        if (ticket == null)
        {
            System.Diagnostics.Debug.WriteLine($"Ticket {ticketId} not found");
            return null;
        }

        using var connection = new SqlConnection(connectionString);
        connection.Open();

        const string sql = @"
INSERT INTO TicketComments (TicketId, UserId, Content, IsInternal, CreatedAt)
OUTPUT INSERTED.Id
VALUES (@TicketId, @UserId, @Content, @IsInternal, @CreatedAt)";

        using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@TicketId", ticketIdInt);
        command.Parameters.AddWithValue("@UserId", userIdInt);
        command.Parameters.AddWithValue("@Content", content);
        command.Parameters.AddWithValue("@IsInternal", isInternal);
        command.Parameters.AddWithValue("@CreatedAt", DateTime.UtcNow);

        var newId = command.ExecuteScalar();
        if (newId == null || newId == DBNull.Value)
        {
            return null;
        }

        return new TicketComment
        {
            Id = newId.ToString() ?? "",
            TicketId = ticketId,
            UserId = userId,
            Content = content,
            IsInternal = isInternal,
            CreatedAt = DateTime.UtcNow
        };
    }
}


