using Facility_Feedback.Repository.Interfaces;
using Facility_Feedback.Repository.Models;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace Facility_Feedback.Repository.Repositories;

public class ShiftRepository : IShiftRepository
{
    private readonly IConfiguration _configuration;

    public ShiftRepository(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    private ShiftStatus ParseStatus(string? status)
    {
        return status?.ToLower() switch
        {
            "on_call" or "oncall" => ShiftStatus.OnCall,
            "leave" => ShiftStatus.Leave,
            _ => ShiftStatus.Scheduled
        };
    }

    private string StatusToString(ShiftStatus status)
    {
        return status switch
        {
            ShiftStatus.OnCall => "on_call",
            ShiftStatus.Leave => "leave",
            _ => "scheduled"
        };
    }

    public IEnumerable<Shift> GetAll()
    {
        var connectionString = _configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString)) return new List<Shift>();

        var shifts = new List<Shift>();
        using var connection = new SqlConnection(connectionString);
        connection.Open();

        const string sql = @"
SELECT Id, Date, StartTime, EndTime, DepartmentId, StaffUserId, Location, Status, Note, CreatedAt, UpdatedAt
FROM Shifts
ORDER BY Date DESC, StartTime";

        using var command = new SqlCommand(sql, connection);
        using var reader = command.ExecuteReader();

        while (reader.Read())
        {
            shifts.Add(MapShift(reader));
        }

        return shifts;
    }

    public IEnumerable<Shift> GetByDate(DateTime date)
    {
        var connectionString = _configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString)) return new List<Shift>();

        var shifts = new List<Shift>();
        using var connection = new SqlConnection(connectionString);
        connection.Open();

        const string sql = @"
SELECT Id, Date, StartTime, EndTime, DepartmentId, StaffUserId, Location, Status, Note, CreatedAt, UpdatedAt
FROM Shifts
WHERE Date = @Date
ORDER BY StartTime";

        using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@Date", date.Date);
        using var reader = command.ExecuteReader();

        while (reader.Read())
        {
            shifts.Add(MapShift(reader));
        }

        return shifts;
    }

    public IEnumerable<Shift> GetByStaffUserId(string staffUserId)
    {
        if (!int.TryParse(staffUserId, out var userId)) return new List<Shift>();

        var connectionString = _configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString)) return new List<Shift>();

        var shifts = new List<Shift>();
        using var connection = new SqlConnection(connectionString);
        connection.Open();

        const string sql = @"
SELECT Id, Date, StartTime, EndTime, DepartmentId, StaffUserId, Location, Status, Note, CreatedAt, UpdatedAt
FROM Shifts
WHERE StaffUserId = @StaffUserId
ORDER BY Date DESC, StartTime";

        using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@StaffUserId", userId);
        using var reader = command.ExecuteReader();

        while (reader.Read())
        {
            shifts.Add(MapShift(reader));
        }

        return shifts;
    }

    public IEnumerable<Shift> GetByDepartmentId(string departmentId)
    {
        if (!int.TryParse(departmentId, out var deptId)) return new List<Shift>();

        var connectionString = _configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString)) return new List<Shift>();

        var shifts = new List<Shift>();
        using var connection = new SqlConnection(connectionString);
        connection.Open();

        const string sql = @"
SELECT Id, Date, StartTime, EndTime, DepartmentId, StaffUserId, Location, Status, Note, CreatedAt, UpdatedAt
FROM Shifts
WHERE DepartmentId = @DepartmentId
ORDER BY Date DESC, StartTime";

        using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@DepartmentId", deptId);
        using var reader = command.ExecuteReader();

        while (reader.Read())
        {
            shifts.Add(MapShift(reader));
        }

        return shifts;
    }

    public Shift? GetById(string id)
    {
        if (!int.TryParse(id, out var shiftId)) return null;

        var connectionString = _configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString)) return null;

        using var connection = new SqlConnection(connectionString);
        connection.Open();

        const string sql = @"
SELECT Id, Date, StartTime, EndTime, DepartmentId, StaffUserId, Location, Status, Note, CreatedAt, UpdatedAt
FROM Shifts
WHERE Id = @Id";

        using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@Id", shiftId);
        using var reader = command.ExecuteReader();

        if (reader.Read())
        {
            return MapShift(reader);
        }

        return null;
    }

    public Shift? Create(Shift shift)
    {
        var connectionString = _configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString)) return null;

        if (!int.TryParse(shift.DepartmentId, out var deptId)) return null;
        if (!int.TryParse(shift.StaffUserId, out var staffId)) return null;

        using var connection = new SqlConnection(connectionString);
        connection.Open();

        const string sql = @"
INSERT INTO Shifts (Date, StartTime, EndTime, DepartmentId, StaffUserId, Location, Status, Note, CreatedAt, UpdatedAt)
OUTPUT INSERTED.Id
VALUES (@Date, @StartTime, @EndTime, @DepartmentId, @StaffUserId, @Location, @Status, @Note, @CreatedAt, @UpdatedAt)";

        using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@Date", shift.Date.Date);
        command.Parameters.AddWithValue("@StartTime", shift.StartTime);
        command.Parameters.AddWithValue("@EndTime", shift.EndTime);
        command.Parameters.AddWithValue("@DepartmentId", deptId);
        command.Parameters.AddWithValue("@StaffUserId", staffId);
        command.Parameters.AddWithValue("@Location", (object?)shift.Location ?? DBNull.Value);
        command.Parameters.AddWithValue("@Status", StatusToString(shift.Status));
        command.Parameters.AddWithValue("@Note", (object?)shift.Note ?? DBNull.Value);
        command.Parameters.AddWithValue("@CreatedAt", DateTime.UtcNow);
        command.Parameters.AddWithValue("@UpdatedAt", DateTime.UtcNow);

        var newId = command.ExecuteScalar();
        if (newId != null)
        {
            shift.Id = newId.ToString() ?? "";
            shift.CreatedAt = DateTime.UtcNow;
            shift.UpdatedAt = DateTime.UtcNow;
            return shift;
        }

        return null;
    }

    public Shift? Update(string id, Shift shift)
    {
        if (!int.TryParse(id, out var shiftId)) return null;

        var connectionString = _configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString)) return null;

        if (!int.TryParse(shift.DepartmentId, out var deptId)) return null;
        if (!int.TryParse(shift.StaffUserId, out var staffId)) return null;

        using var connection = new SqlConnection(connectionString);
        connection.Open();

        const string sql = @"
UPDATE Shifts
SET Date = @Date, StartTime = @StartTime, EndTime = @EndTime, DepartmentId = @DepartmentId,
    StaffUserId = @StaffUserId, Location = @Location, Status = @Status, Note = @Note, UpdatedAt = @UpdatedAt
WHERE Id = @Id";

        using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@Id", shiftId);
        command.Parameters.AddWithValue("@Date", shift.Date.Date);
        command.Parameters.AddWithValue("@StartTime", shift.StartTime);
        command.Parameters.AddWithValue("@EndTime", shift.EndTime);
        command.Parameters.AddWithValue("@DepartmentId", deptId);
        command.Parameters.AddWithValue("@StaffUserId", staffId);
        command.Parameters.AddWithValue("@Location", (object?)shift.Location ?? DBNull.Value);
        command.Parameters.AddWithValue("@Status", StatusToString(shift.Status));
        command.Parameters.AddWithValue("@Note", (object?)shift.Note ?? DBNull.Value);
        command.Parameters.AddWithValue("@UpdatedAt", DateTime.UtcNow);

        var rows = command.ExecuteNonQuery();
        if (rows > 0)
        {
            shift.Id = id;
            shift.UpdatedAt = DateTime.UtcNow;
            return shift;
        }

        return null;
    }

    public bool Delete(string id)
    {
        if (!int.TryParse(id, out var shiftId)) return false;

        var connectionString = _configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString)) return false;

        using var connection = new SqlConnection(connectionString);
        connection.Open();

        const string sql = "DELETE FROM Shifts WHERE Id = @Id";

        using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@Id", shiftId);

        return command.ExecuteNonQuery() > 0;
    }

    private Shift MapShift(SqlDataReader reader)
    {
        return new Shift
        {
            Id = reader["Id"].ToString() ?? "",
            Date = reader["Date"] is DateTime d ? d : DateTime.UtcNow,
            StartTime = reader["StartTime"] is TimeSpan st ? st : TimeSpan.Zero,
            EndTime = reader["EndTime"] is TimeSpan et ? et : TimeSpan.Zero,
            DepartmentId = reader["DepartmentId"].ToString() ?? "",
            StaffUserId = reader["StaffUserId"].ToString() ?? "",
            Location = reader["Location"]?.ToString(),
            Status = ParseStatus(reader["Status"]?.ToString()),
            Note = reader["Note"]?.ToString(),
            CreatedAt = reader["CreatedAt"] is DateTime c ? c : DateTime.UtcNow,
            UpdatedAt = reader["UpdatedAt"] is DateTime u ? u : DateTime.UtcNow
        };
    }
}

