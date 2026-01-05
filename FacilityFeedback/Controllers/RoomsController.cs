using Facility_Feedback.Repository.Models;
using Facility_Feedback.Service.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace FacilityFeedback.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class RoomsController : ControllerBase
    {
        private readonly IRoomService _roomService;

        public RoomsController(IRoomService roomService)
        {
            _roomService = roomService;
        }

        [HttpGet]
        public ActionResult<IEnumerable<Room>> GetAll() => Ok(_roomService.GetAll());

        [HttpGet("{id}")]
        public ActionResult<Room> GetById(string id)
        {
            var room = _roomService.GetById(id);
            return room is null ? NotFound() : Ok(room);
        }

        [HttpPost]
        public ActionResult<Room> Create([FromBody] Room room)
        {
            var created = _roomService.Create(room);
            return created is null ? BadRequest() : CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
        }

        [HttpPut("{id}")]
        public ActionResult<Room> Update(string id, [FromBody] Room room)
        {
            var updated = _roomService.Update(id, room);
            return updated is null ? NotFound() : Ok(updated);
        }

        [HttpDelete("{id}")]
        public ActionResult Delete(string id)
        {
            var deleted = _roomService.Delete(id);
            return deleted ? NoContent() : NotFound();
        }
    }
}

