using Facility_Feedback.Repository.Models;

namespace Facility_Feedback.Repository.Interfaces;

public interface IRoomRepository
{
    IEnumerable<Room> GetAll();
    Room? GetById(string id);
    Room? Create(Room room);
    Room? Update(string id, Room room);
    bool Delete(string id);
}

