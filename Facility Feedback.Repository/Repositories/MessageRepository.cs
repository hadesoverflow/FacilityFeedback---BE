using Facility_Feedback.Repository.Interfaces;
using Facility_Feedback.Repository.Models;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace Facility_Feedback.Repository.Repositories;

public class MessageRepository : IMessageRepository
{
    private readonly IConfiguration _configuration;

    public MessageRepository(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public IEnumerable<Message> GetByTicketId(string ticketId)
    {
        var connectionString = _configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return new List<Message>();
        }

        if (!int.TryParse(ticketId, out var ticketIdInt))
        {
            return new List<Message>();
        }

        var messages = new List<Message>();
        using var connection = new SqlConnection(connectionString);
        connection.Open();

        const string sql = @"
            SELECT Id, TicketId, SenderId, ReceiverId, Content, IsRead, CreatedAt, ReadAt
            FROM Messages
            WHERE TicketId = @TicketId
            ORDER BY CreatedAt ASC";

        using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@TicketId", ticketIdInt);

        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            messages.Add(new Message
            {
                Id = reader["Id"].ToString() ?? "",
                TicketId = reader["TicketId"].ToString() ?? "",
                SenderId = reader["SenderId"].ToString() ?? "",
                ReceiverId = reader["ReceiverId"].ToString() ?? "",
                Content = reader["Content"]?.ToString() ?? "",
                IsRead = reader["IsRead"] is bool isRead && isRead,
                CreatedAt = reader["CreatedAt"] is DateTime createdAt ? createdAt : DateTime.UtcNow,
                ReadAt = reader["ReadAt"] != DBNull.Value && reader["ReadAt"] is DateTime readAt ? readAt : null,
            });
        }

        return messages;
    }

    public IEnumerable<Message> GetByTicketIdAndUsers(string ticketId, string userId1, string userId2)
    {
        var connectionString = _configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return new List<Message>();
        }

        if (!int.TryParse(ticketId, out var ticketIdInt) || 
            !int.TryParse(userId1, out var userId1Int) || 
            !int.TryParse(userId2, out var userId2Int))
        {
            return new List<Message>();
        }

        var messages = new List<Message>();
        using var connection = new SqlConnection(connectionString);
        connection.Open();

        const string sql = @"
            SELECT Id, TicketId, SenderId, ReceiverId, Content, IsRead, CreatedAt, ReadAt
            FROM Messages
            WHERE TicketId = @TicketId
              AND ((SenderId = @UserId1 AND ReceiverId = @UserId2) OR (SenderId = @UserId2 AND ReceiverId = @UserId1))
            ORDER BY CreatedAt ASC";

        using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@TicketId", ticketIdInt);
        command.Parameters.AddWithValue("@UserId1", userId1Int);
        command.Parameters.AddWithValue("@UserId2", userId2Int);

        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            messages.Add(new Message
            {
                Id = reader["Id"].ToString() ?? "",
                TicketId = reader["TicketId"].ToString() ?? "",
                SenderId = reader["SenderId"].ToString() ?? "",
                ReceiverId = reader["ReceiverId"].ToString() ?? "",
                Content = reader["Content"]?.ToString() ?? "",
                IsRead = reader["IsRead"] is bool isRead && isRead,
                CreatedAt = reader["CreatedAt"] is DateTime createdAt ? createdAt : DateTime.UtcNow,
                ReadAt = reader["ReadAt"] != DBNull.Value && reader["ReadAt"] is DateTime readAt ? readAt : null,
            });
        }

        return messages;
    }

    public Message Create(Message message)
    {
        var connectionString = _configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException("Database connection is required for messages");
        }

        if (!int.TryParse(message.SenderId, out var senderIdInt) ||
            !int.TryParse(message.ReceiverId, out var receiverIdInt))
        {
            throw new ArgumentException("Invalid senderId or receiverId format");
        }

        // TicketId is optional for direct messages
        int? ticketIdInt = null;
        if (!string.IsNullOrWhiteSpace(message.TicketId) && int.TryParse(message.TicketId, out var parsedTicketId))
        {
            ticketIdInt = parsedTicketId;
        }

        using var connection = new SqlConnection(connectionString);
        connection.Open();

        const string sql = @"
            INSERT INTO Messages (TicketId, SenderId, ReceiverId, Content, IsRead, CreatedAt)
            OUTPUT INSERTED.Id, INSERTED.TicketId, INSERTED.SenderId, INSERTED.ReceiverId, 
                   INSERTED.Content, INSERTED.IsRead, INSERTED.CreatedAt, INSERTED.ReadAt
            VALUES (@TicketId, @SenderId, @ReceiverId, @Content, @IsRead, @CreatedAt)";

        using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@TicketId", ticketIdInt.HasValue ? ticketIdInt.Value : DBNull.Value);
        command.Parameters.AddWithValue("@SenderId", senderIdInt);
        command.Parameters.AddWithValue("@ReceiverId", receiverIdInt);
        command.Parameters.AddWithValue("@Content", message.Content);
        command.Parameters.AddWithValue("@IsRead", message.IsRead);
        command.Parameters.AddWithValue("@CreatedAt", message.CreatedAt);

        using var reader = command.ExecuteReader();
        if (reader.Read())
        {
            return new Message
            {
                Id = reader["Id"].ToString() ?? "",
                TicketId = reader["TicketId"]?.ToString(),
                SenderId = reader["SenderId"].ToString() ?? "",
                ReceiverId = reader["ReceiverId"].ToString() ?? "",
                Content = reader["Content"]?.ToString() ?? "",
                IsRead = reader["IsRead"] is bool isRead && isRead,
                CreatedAt = reader["CreatedAt"] is DateTime createdAt ? createdAt : DateTime.UtcNow,
                ReadAt = reader["ReadAt"] != DBNull.Value && reader["ReadAt"] is DateTime readAt ? readAt : null,
            };
        }

        throw new InvalidOperationException("Failed to create message");
    }

    public Message? MarkAsRead(string id)
    {
        var connectionString = _configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return null;
        }

        if (!int.TryParse(id, out var idInt))
        {
            return null;
        }

        using var connection = new SqlConnection(connectionString);
        connection.Open();

        const string sql = @"
            UPDATE Messages
            SET IsRead = 1, ReadAt = @ReadAt
            OUTPUT INSERTED.Id, INSERTED.TicketId, INSERTED.SenderId, INSERTED.ReceiverId, 
                   INSERTED.Content, INSERTED.IsRead, INSERTED.CreatedAt, INSERTED.ReadAt
            WHERE Id = @Id AND IsRead = 0";

        using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@Id", idInt);
        command.Parameters.AddWithValue("@ReadAt", DateTime.UtcNow);

        using var reader = command.ExecuteReader();
        if (reader.Read())
        {
            return new Message
            {
                Id = reader["Id"].ToString() ?? "",
                TicketId = reader["TicketId"].ToString() ?? "",
                SenderId = reader["SenderId"].ToString() ?? "",
                ReceiverId = reader["ReceiverId"].ToString() ?? "",
                Content = reader["Content"]?.ToString() ?? "",
                IsRead = reader["IsRead"] is bool isRead && isRead,
                CreatedAt = reader["CreatedAt"] is DateTime createdAt ? createdAt : DateTime.UtcNow,
                ReadAt = reader["ReadAt"] != DBNull.Value && reader["ReadAt"] is DateTime readAt ? readAt : null,
            };
        }

        return null;
    }

    public int GetUnreadCount(string userId, string? ticketId = null)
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

        var sql = @"
            SELECT COUNT(*)
            FROM Messages
            WHERE ReceiverId = @UserId AND IsRead = 0";

        if (!string.IsNullOrWhiteSpace(ticketId) && int.TryParse(ticketId, out var ticketIdInt))
        {
            sql += " AND TicketId = @TicketId";
        }

        using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@UserId", userIdInt);
        if (!string.IsNullOrWhiteSpace(ticketId) && int.TryParse(ticketId, out var ticketIdIntParam))
        {
            command.Parameters.AddWithValue("@TicketId", ticketIdIntParam);
        }

        var result = command.ExecuteScalar();
        return result != null && result != DBNull.Value ? Convert.ToInt32(result) : 0;
    }

    public IEnumerable<Message> GetByUserId(string userId)
    {
        var connectionString = _configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return new List<Message>();
        }

        if (!int.TryParse(userId, out var userIdInt))
        {
            return new List<Message>();
        }

        var messages = new List<Message>();
        using var connection = new SqlConnection(connectionString);
        connection.Open();

        const string sql = @"
            SELECT Id, TicketId, SenderId, ReceiverId, Content, IsRead, CreatedAt, ReadAt
            FROM Messages
            WHERE SenderId = @UserId OR ReceiverId = @UserId
            ORDER BY CreatedAt DESC";

        using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@UserId", userIdInt);

        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            messages.Add(new Message
            {
                Id = reader["Id"].ToString() ?? "",
                TicketId = reader["TicketId"]?.ToString(),
                SenderId = reader["SenderId"].ToString() ?? "",
                ReceiverId = reader["ReceiverId"].ToString() ?? "",
                Content = reader["Content"]?.ToString() ?? "",
                IsRead = reader["IsRead"] is bool isRead && isRead,
                CreatedAt = reader["CreatedAt"] is DateTime createdAt ? createdAt : DateTime.UtcNow,
                ReadAt = reader["ReadAt"] != DBNull.Value && reader["ReadAt"] is DateTime readAt ? readAt : null,
            });
        }

        return messages;
    }

    public IEnumerable<Message> GetDirectConversation(string userId1, string userId2)
    {
        var connectionString = _configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return new List<Message>();
        }

        if (!int.TryParse(userId1, out var userId1Int) || 
            !int.TryParse(userId2, out var userId2Int))
        {
            return new List<Message>();
        }

        var messages = new List<Message>();
        using var connection = new SqlConnection(connectionString);
        connection.Open();

        const string sql = @"
            SELECT Id, TicketId, SenderId, ReceiverId, Content, IsRead, CreatedAt, ReadAt
            FROM Messages
            WHERE (SenderId = @UserId1 AND ReceiverId = @UserId2) 
               OR (SenderId = @UserId2 AND ReceiverId = @UserId1)
            ORDER BY CreatedAt ASC";

        using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@UserId1", userId1Int);
        command.Parameters.AddWithValue("@UserId2", userId2Int);

        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            messages.Add(new Message
            {
                Id = reader["Id"].ToString() ?? "",
                TicketId = reader["TicketId"]?.ToString(),
                SenderId = reader["SenderId"].ToString() ?? "",
                ReceiverId = reader["ReceiverId"].ToString() ?? "",
                Content = reader["Content"]?.ToString() ?? "",
                IsRead = reader["IsRead"] is bool isRead && isRead,
                CreatedAt = reader["CreatedAt"] is DateTime createdAt ? createdAt : DateTime.UtcNow,
                ReadAt = reader["ReadAt"] != DBNull.Value && reader["ReadAt"] is DateTime readAt ? readAt : null,
            });
        }

        return messages;
    }
}

