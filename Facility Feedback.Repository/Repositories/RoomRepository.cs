using Facility_Feedback.Repository.Interfaces;
using Facility_Feedback.Repository.Models;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;

namespace Facility_Feedback.Repository.Repositories;

public class RoomRepository : IRoomRepository
{
    private readonly IConfiguration _configuration;

    public RoomRepository(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public IEnumerable<Room> GetAll()
    {
        var connectionString = _configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return new List<Room>();
        }

        var rooms = new List<Room>();
        using var connection = new SqlConnection(connectionString);
        connection.Open();

        const string sql = @"
SELECT Id, DepartmentId, Name, Code, Building, Floor, CreatedAt, UpdatedAt
FROM Rooms
ORDER BY Building, Floor, Code";

        using var command = new SqlCommand(sql, connection);
        using var reader = command.ExecuteReader();
        
        while (reader.Read())
        {
            var floorInt = Convert.ToInt32(reader["Floor"]);
            rooms.Add(new Room
            {
                Id = reader["Id"].ToString() ?? "",
                DepartmentId = reader["DepartmentId"].ToString() ?? "",
                Name = reader["Name"]?.ToString() ?? "",
                Code = reader["Code"]?.ToString() ?? "",
                Building = reader["Building"]?.ToString() ?? "",
                Floor = $"Tầng {floorInt}",
                CreatedAt = reader["CreatedAt"] is DateTime c ? c : DateTime.UtcNow,
                UpdatedAt = reader["UpdatedAt"] is DateTime u ? u : DateTime.UtcNow
            });
        }

        return rooms;
    }

    public Room? GetById(string id)
    {
        if (!int.TryParse(id, out var roomId))
        {
            return null;
        }

        var connectionString = _configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return null;
        }

        using var connection = new SqlConnection(connectionString);
        connection.Open();

        const string sql = @"
SELECT Id, DepartmentId, Name, Code, Building, Floor, CreatedAt, UpdatedAt
FROM Rooms
WHERE Id = @Id";

        using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@Id", roomId);
        
        using var reader = command.ExecuteReader();
        if (reader.Read())
        {
            var floorInt = Convert.ToInt32(reader["Floor"]);
            return new Room
            {
                Id = reader["Id"].ToString() ?? "",
                DepartmentId = reader["DepartmentId"].ToString() ?? "",
                Name = reader["Name"]?.ToString() ?? "",
                Code = reader["Code"]?.ToString() ?? "",
                Building = reader["Building"]?.ToString() ?? "",
                Floor = $"Tầng {floorInt}",
                CreatedAt = reader["CreatedAt"] is DateTime c ? c : DateTime.UtcNow,
                UpdatedAt = reader["UpdatedAt"] is DateTime u ? u : DateTime.UtcNow
            };
        }

        return null;
    }

    public Room? Create(Room room)
    {
        var connectionString = _configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return null;
        }

        using var connection = new SqlConnection(connectionString);
        connection.Open();

        const string sql = @"
INSERT INTO Rooms (DepartmentId, Name, Code, Building, Floor, CreatedAt, UpdatedAt)
OUTPUT INSERTED.Id
VALUES (@DepartmentId, @Name, @Code, @Building, @Floor, @CreatedAt, @UpdatedAt)";

        using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@DepartmentId", 1); // Default department
        command.Parameters.AddWithValue("@Name", room.Name ?? "");
        command.Parameters.AddWithValue("@Code", room.Code ?? "");
        command.Parameters.AddWithValue("@Building", room.Building ?? "");
        // Parse Floor to int (extract number from string like "Tầng 1" -> 1)
        var floorStr = room.Floor ?? "1";
        var floorNum = 1;
        var match = System.Text.RegularExpressions.Regex.Match(floorStr, @"\d+");
        if (match.Success) int.TryParse(match.Value, out floorNum);
        command.Parameters.AddWithValue("@Floor", floorNum);
        command.Parameters.AddWithValue("@CreatedAt", DateTime.UtcNow);
        command.Parameters.AddWithValue("@UpdatedAt", DateTime.UtcNow);

        var newId = command.ExecuteScalar();
        if (newId != null)
        {
            room.Id = newId.ToString() ?? "";
            room.CreatedAt = DateTime.UtcNow;
            room.UpdatedAt = DateTime.UtcNow;
            return room;
        }

        return null;
    }

    public Room? Update(string id, Room room)
    {
        if (!int.TryParse(id, out var roomId))
        {
            return null;
        }

        var connectionString = _configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return null;
        }

        using var connection = new SqlConnection(connectionString);
        connection.Open();

        const string sql = @"
UPDATE Rooms 
SET Name = @Name, Code = @Code, Building = @Building, Floor = @Floor, UpdatedAt = @UpdatedAt
WHERE Id = @Id";

        using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@Id", roomId);
        command.Parameters.AddWithValue("@Name", room.Name ?? "");
        command.Parameters.AddWithValue("@Code", room.Code ?? "");
        command.Parameters.AddWithValue("@Building", room.Building ?? "");
        // Parse Floor to int
        var floorStr = room.Floor ?? "1";
        var floorNum = 1;
        var match = System.Text.RegularExpressions.Regex.Match(floorStr, @"\d+");
        if (match.Success) int.TryParse(match.Value, out floorNum);
        command.Parameters.AddWithValue("@Floor", floorNum);
        command.Parameters.AddWithValue("@UpdatedAt", DateTime.UtcNow);

        var rowsAffected = command.ExecuteNonQuery();
        if (rowsAffected > 0)
        {
            room.Id = id;
            room.UpdatedAt = DateTime.UtcNow;
            return room;
        }

        return null;
    }

    public bool Delete(string id)
    {
        if (!int.TryParse(id, out var roomId))
        {
            return false;
        }

        var connectionString = _configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return false;
        }

        using var connection = new SqlConnection(connectionString);
        connection.Open();

        const string sql = "DELETE FROM Rooms WHERE Id = @Id";

        using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@Id", roomId);

        return command.ExecuteNonQuery() > 0;
    }
}

