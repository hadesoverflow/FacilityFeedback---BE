using Facility_Feedback.Repository.Interfaces;
using Facility_Feedback.Repository.Models;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace Facility_Feedback.Repository.Repositories;

public class NotificationRepository : INotificationRepository
{
    private readonly IConfiguration _configuration;

    public NotificationRepository(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public IEnumerable<Notification> GetByUserId(string userId, bool? isRead = null)
    {
        var connectionString = _configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return new List<Notification>();
        }

        if (!int.TryParse(userId, out var userIdInt))
        {
            return new List<Notification>();
        }

        var notifications = new List<Notification>();
        using var connection = new SqlConnection(connectionString);
        connection.Open();

        var sql = @"
            SELECT Id, UserId, TicketId, Title, Message, Type, IsRead, CreatedAt, ReadAt
            FROM Notifications
            WHERE UserId = @UserId";

        if (isRead.HasValue)
        {
            sql += " AND IsRead = @IsRead";
        }

        sql += " ORDER BY CreatedAt DESC";

        using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@UserId", userIdInt);
        if (isRead.HasValue)
        {
            command.Parameters.AddWithValue("@IsRead", isRead.Value);
        }

        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            notifications.Add(new Notification
            {
                Id = reader["Id"].ToString() ?? "",
                UserId = reader["UserId"].ToString() ?? "",
                TicketId = reader["TicketId"] is DBNull ? null : reader["TicketId"].ToString(),
                Title = reader["Title"]?.ToString() ?? "",
                Message = reader["Message"]?.ToString() ?? "",
                Type = reader["Type"]?.ToString() ?? "info",
                IsRead = reader["IsRead"] is bool isReadBool ? isReadBool : Convert.ToBoolean(reader["IsRead"]),
                CreatedAt = reader["CreatedAt"] is DateTime createdAt ? createdAt : DateTime.UtcNow,
                ReadAt = reader["ReadAt"] is DBNull ? null : (reader["ReadAt"] is DateTime readAt ? readAt : (DateTime?)null),
            });
        }

        return notifications;
    }

    public Notification? GetById(string id)
    {
        var connectionString = _configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return null;
        }

        if (!int.TryParse(id, out var notificationId))
        {
            return null;
        }

        using var connection = new SqlConnection(connectionString);
        connection.Open();

        const string sql = @"
            SELECT Id, UserId, TicketId, Title, Message, Type, IsRead, CreatedAt, ReadAt
            FROM Notifications
            WHERE Id = @Id";

        using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@Id", notificationId);

        using var reader = command.ExecuteReader();
        if (reader.Read())
        {
            return new Notification
            {
                Id = reader["Id"].ToString() ?? "",
                UserId = reader["UserId"].ToString() ?? "",
                TicketId = reader["TicketId"] is DBNull ? null : reader["TicketId"].ToString(),
                Title = reader["Title"]?.ToString() ?? "",
                Message = reader["Message"]?.ToString() ?? "",
                Type = reader["Type"]?.ToString() ?? "info",
                IsRead = reader["IsRead"] is bool isReadBool ? isReadBool : Convert.ToBoolean(reader["IsRead"]),
                CreatedAt = reader["CreatedAt"] is DateTime createdAt ? createdAt : DateTime.UtcNow,
                ReadAt = reader["ReadAt"] is DBNull ? null : (reader["ReadAt"] is DateTime readAt ? readAt : (DateTime?)null),
            };
        }

        return null;
    }

    public Notification Create(Notification notification)
    {
        var connectionString = _configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new Exception("Database connection string is not configured");
        }

        if (!int.TryParse(notification.UserId, out var userIdInt))
        {
            throw new ArgumentException("Invalid UserId");
        }

        int? ticketIdInt = null;
        if (!string.IsNullOrWhiteSpace(notification.TicketId) && int.TryParse(notification.TicketId, out var tid))
        {
            ticketIdInt = tid;
        }

        using var connection = new SqlConnection(connectionString);
        connection.Open();

        const string insertSql = @"
            INSERT INTO Notifications (UserId, TicketId, Title, Message, Type, IsRead, CreatedAt, ReadAt)
            OUTPUT INSERTED.Id, INSERTED.UserId, INSERTED.TicketId, INSERTED.Title, INSERTED.Message, INSERTED.Type, INSERTED.IsRead, INSERTED.CreatedAt, INSERTED.ReadAt
            VALUES (@UserId, @TicketId, @Title, @Message, @Type, 0, SYSUTCDATETIME(), NULL);";

        using var command = new SqlCommand(insertSql, connection);
        command.Parameters.AddWithValue("@UserId", userIdInt);
        command.Parameters.AddWithValue("@TicketId", ticketIdInt.HasValue ? (object)ticketIdInt.Value : DBNull.Value);
        command.Parameters.AddWithValue("@Title", notification.Title);
        command.Parameters.AddWithValue("@Message", notification.Message);
        command.Parameters.AddWithValue("@Type", notification.Type);

        using var reader = command.ExecuteReader();
        if (reader.Read())
        {
            return new Notification
            {
                Id = reader["Id"].ToString() ?? "",
                UserId = reader["UserId"].ToString() ?? "",
                TicketId = reader["TicketId"] is DBNull ? null : reader["TicketId"].ToString(),
                Title = reader["Title"]?.ToString() ?? "",
                Message = reader["Message"]?.ToString() ?? "",
                Type = reader["Type"]?.ToString() ?? "info",
                IsRead = reader["IsRead"] is bool isReadBool ? isReadBool : Convert.ToBoolean(reader["IsRead"]),
                CreatedAt = reader["CreatedAt"] is DateTime createdAt ? createdAt : DateTime.UtcNow,
                ReadAt = reader["ReadAt"] is DBNull ? null : (reader["ReadAt"] is DateTime readAt ? readAt : (DateTime?)null),
            };
        }

        throw new Exception("Failed to create notification");
    }

    public Notification? MarkAsRead(string id)
    {
        var connectionString = _configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return null;
        }

        if (!int.TryParse(id, out var notificationId))
        {
            return null;
        }

        using var connection = new SqlConnection(connectionString);
        connection.Open();

        const string updateSql = @"
            UPDATE Notifications
            SET IsRead = 1, ReadAt = SYSUTCDATETIME()
            WHERE Id = @Id;
            
            SELECT Id, UserId, TicketId, Title, Message, Type, IsRead, CreatedAt, ReadAt
            FROM Notifications
            WHERE Id = @Id;";

        using var command = new SqlCommand(updateSql, connection);
        command.Parameters.AddWithValue("@Id", notificationId);

        using var reader = command.ExecuteReader();
        if (reader.Read())
        {
            return new Notification
            {
                Id = reader["Id"].ToString() ?? "",
                UserId = reader["UserId"].ToString() ?? "",
                TicketId = reader["TicketId"] is DBNull ? null : reader["TicketId"].ToString(),
                Title = reader["Title"]?.ToString() ?? "",
                Message = reader["Message"]?.ToString() ?? "",
                Type = reader["Type"]?.ToString() ?? "info",
                IsRead = reader["IsRead"] is bool isReadBool ? isReadBool : Convert.ToBoolean(reader["IsRead"]),
                CreatedAt = reader["CreatedAt"] is DateTime createdAt ? createdAt : DateTime.UtcNow,
                ReadAt = reader["ReadAt"] is DBNull ? null : (reader["ReadAt"] is DateTime readAt ? readAt : (DateTime?)null),
            };
        }

        return null;
    }

    public int GetUnreadCount(string userId)
    {
        var connectionString = _configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return 0;
        }

        if (!int.TryParse(userId, out var userIdInt))
        {
            return 0;
        }

        using var connection = new SqlConnection(connectionString);
        connection.Open();

        const string sql = @"
            SELECT COUNT(*) 
            FROM Notifications
            WHERE UserId = @UserId AND IsRead = 0";

        using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@UserId", userIdInt);

        var count = command.ExecuteScalar();
        return count is int c ? c : Convert.ToInt32(count);
    }

    public bool Delete(string id)
    {
        var connectionString = _configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return false;
        }

        if (!int.TryParse(id, out var notificationId))
        {
            return false;
        }

        using var connection = new SqlConnection(connectionString);
        connection.Open();

        const string sql = "DELETE FROM Notifications WHERE Id = @Id";

        using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@Id", notificationId);

        var rowsAffected = command.ExecuteNonQuery();
        return rowsAffected > 0;
    }
}

